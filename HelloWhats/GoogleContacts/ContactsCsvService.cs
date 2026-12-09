using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HelloWhats;
using OfficeOpenXml;

namespace HelloWhats.GoogleContacts;

public sealed class ContactCsvRow
{
	public string Number { get; set; } = "";

	public string Name { get; set; } = "";
}

public sealed class ContactCsvImport
{
	public List<ContactCsvRow> Rows { get; } = new List<ContactCsvRow>();

	public int Skipped { get; set; }

	public bool Truncated { get; set; }
}

public static class ContactsCsvService
{
	public const int MaxRows = 50000;

	private static readonly string[] Header =
	{
		"Name", "Given Name", "Additional Name", "Family Name", "Yomi Name",
		"Given Name Yomi", "Additional Name Yomi", "Family Name Yomi", "Name Prefix", "Name Suffix",
		"Initials", "Nickname", "Short Name", "Maiden Name", "Birthday",
		"Gender", "Location", "Billing Information", "Directory Server", "Mileage",
		"Occupation", "Hobby", "Sensitivity", "Priority", "Subject",
		"Notes", "Language", "Photo", "Group Membership", "Phone 1 - Type",
		"Phone 1 - Value"
	};

	private static readonly string[] NumberHeaders = { "number", "phone", "phone number", "mobile", "msisdn", "whatsapp", "رقم", "الهاتف", "الجوال", "رقم الهاتف", "رقم الجوال" };

	private static readonly string[] NameHeaders = { "name", "full name", "contact name", "الاسم", "الاسم الكامل" };

	private static string Text(string en, string ar)
	{
		return HelloWhats.Strings.IsRTL() ? ar : en;
	}

	public static ContactCsvImport Load(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			throw new InvalidOperationException(Text("Choose an Excel file first.", "اختر ملف Excel أولًا."));
		}
		if (!File.Exists(path))
		{
			throw new FileNotFoundException(Text("The Excel file was not found.", "لم يتم العثور على ملف Excel."), path);
		}
		if (!string.Equals(Path.GetExtension(path), ".xlsx", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(Text("Choose an .xlsx Excel file.", "اختر ملف Excel بصيغة .xlsx."));
		}

		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		ContactCsvImport result = new ContactCsvImport();
		using ExcelPackage package = new ExcelPackage(new FileInfo(path));
		ExcelWorksheet sheet = package.Workbook.Worksheets.FirstOrDefault();
		if (sheet?.Dimension == null)
		{
			throw new InvalidOperationException(Text("The Excel file has no data.", "ملف Excel لا يحتوي على بيانات."));
		}

		int firstRow = 1;
		int lastRow = sheet.Dimension.End.Row;
		string firstNumber = ReadCell(sheet, 1, 1);
		string firstName = ReadCell(sheet, 1, 2);
		if (LooksLikeHeader(firstNumber, firstName))
		{
			firstRow = 2;
		}

		for (int row = firstRow; row <= lastRow; row++)
		{
			string number = ReadCell(sheet, row, 1);
			if (string.IsNullOrWhiteSpace(number))
			{
				result.Skipped++;
				continue;
			}
			if (result.Rows.Count >= MaxRows)
			{
				result.Truncated = true;
				break;
			}
			result.Rows.Add(new ContactCsvRow
			{
				Number = number,
				Name = ReadCell(sheet, row, 2)
			});
		}

		if (result.Rows.Count == 0)
		{
			throw new InvalidOperationException(Text("No phone numbers were found in column A.", "لم يتم العثور على أرقام هواتف في العمود A."));
		}
		return result;
	}

	public static int GenerateNames(IList<ContactCsvRow> rows, string prefix, int increment, string suffix)
	{
		if (rows == null)
		{
			return 0;
		}
		int step = Math.Max(1, Math.Min(100000, increment));
		int ordinal = 1;
		int generated = 0;
		foreach (ContactCsvRow row in rows)
		{
			if (row == null || string.IsNullOrWhiteSpace(row.Number) || !string.IsNullOrWhiteSpace(row.Name))
			{
				continue;
			}
			row.Name = (prefix ?? "") + ordinal.ToString(CultureInfo.InvariantCulture) + (suffix ?? "");
			ordinal += step;
			generated++;
		}
		return generated;
	}

	public static int Export(string path, IEnumerable<ContactCsvRow> rows, out int skipped)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			throw new InvalidOperationException(Text("Choose where to save the CSV file.", "اختر مكان حفظ ملف CSV."));
		}
		skipped = 0;
		int exported = 0;
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(string.Join(",", Header.Select(Escape)));
		foreach (ContactCsvRow row in rows ?? Enumerable.Empty<ContactCsvRow>())
		{
			if (row == null || string.IsNullOrWhiteSpace(row.Number))
			{
				continue;
			}
			if (string.IsNullOrWhiteSpace(row.Name))
			{
				skipped++;
				continue;
			}
			string[] fields = new string[Header.Length];
			fields[0] = row.Name.Trim();
			fields[1] = row.Name.Trim();
			fields[29] = "Mobile";
			fields[30] = row.Number.Trim();
			builder.AppendLine(string.Join(",", fields.Select(Escape)));
			exported++;
		}
		if (exported == 0)
		{
			throw new InvalidOperationException(Text("Add names to the contacts before exporting.", "أضف أسماء لجهات الاتصال قبل التصدير."));
		}
		string directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		return exported;
	}

	private static string ReadCell(ExcelWorksheet sheet, int row, int column)
	{
		ExcelRange cell = sheet.Cells[row, column];
		object raw = cell.Value;
		if (raw == null)
		{
			return "";
		}
		string text = cell.Text;
		if (string.IsNullOrWhiteSpace(text) || text.IndexOf("E+", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			if (raw is double number)
			{
				text = number == Math.Floor(number)
					? number.ToString("0", CultureInfo.InvariantCulture)
					: number.ToString("0.############", CultureInfo.InvariantCulture);
			}
			else if (raw is decimal money)
			{
				text = money.ToString("0.############", CultureInfo.InvariantCulture);
			}
			else
			{
				text = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "";
			}
		}
		return (text ?? "").Trim();
	}

	private static bool LooksLikeHeader(string number, string name)
	{
		string first = (number ?? "").Trim().ToLowerInvariant();
		string second = (name ?? "").Trim().ToLowerInvariant();
		if (first.Length == 0)
		{
			return false;
		}
		return NumberHeaders.Contains(first) || NameHeaders.Contains(second) || NameHeaders.Contains(first);
	}

	private static string Escape(string value)
	{
		string text = value ?? "";
		if (text.Contains(",") || text.Contains("\"") || text.Contains("\r") || text.Contains("\n"))
		{
			return "\"" + text.Replace("\"", "\"\"") + "\"";
		}
		return text;
	}
}
