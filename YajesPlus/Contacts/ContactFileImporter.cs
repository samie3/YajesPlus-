using System;
using System.Collections.Generic;
using System.Linq;

namespace YajesPlus.Contacts;

public sealed class ImportedContact
{
	/// <summary>International digits without a plus, for example 966501234567.</summary>
	public string Number { get; set; } = "";

	public string Name { get; set; } = "";

	/// <summary>The row's other cells, in the order of <see cref="ContactFileImportResult.ExtraHeaders"/>.</summary>
	public string[] Extra { get; set; } = new string[0];
}

public sealed class ContactFileImportResult
{
	/// <summary>What the file really is (xlsx, xls, csv, text, vcf, json, html).</summary>
	public string Kind { get; set; } = "";

	public List<ImportedContact> Contacts { get; } = new List<ImportedContact>();

	/// <summary>Headers of the columns kept next to the number and name (custom variables).</summary>
	public string[] ExtraHeaders { get; set; } = new string[0];

	/// <summary>Rows read from the file (header excluded).</summary>
	public int Rows { get; set; }

	public int Duplicates { get; set; }

	public int Invalid { get; set; }

	public int Existing { get; set; }

	public int OverLimit { get; set; }

	public bool Truncated { get; set; }

	/// <summary>Zero-based phone column, or -1 when numbers were read from the whole text.</summary>
	public int PhoneColumn { get; set; } = -1;

	public int NameColumn { get; set; } = -1;

	public bool HasHeader { get; set; }

	public string PhoneHeader { get; set; } = "";
}

/// <summary>
/// Turns any contacts file into clean, de-duplicated international numbers with names: finds the phone column by its
/// header or by how many of its cells are valid numbers, finds the name column, normalises each number with
/// <see cref="PhoneNormalizer"/> (through <see cref="ContactTextParser"/>, so a cell with two numbers gives two contacts)
/// and counts what was added, repeated, invalid or already in the list.
/// </summary>
public static class ContactFileImporter
{
	private static readonly string[] PhoneWords =
	{
		"phone", "mobile", "mob", "cell", "tel", "telephone", "number", "msisdn", "whatsapp", "wa", "contact number", "phone number",
		"mobile number", "phone 1 - value", "phones", "جوال", "الجوال", "رقم", "الرقم", "رقم الجوال", "رقم الهاتف", "هاتف", "الهاتف",
		"موبايل", "الموبايل", "واتساب", "واتس", "تلفون", "التلفون", "الواتساب"
	};

	private static readonly string[] NameWords =
	{
		"name", "full name", "fullname", "contact", "contact name", "display name", "customer", "customer name", "client", "client name",
		"الاسم", "اسم", "الاسم الكامل", "اسم العميل", "العميل", "الإسم", "إسم"
	};

	private static readonly string[] TypeWords = { "phone 1 type", "phone 2 type", "phone 3 type", "phone type", "type", "label" };

	private static readonly string[] FirstNameWords = { "first name", "firstname", "given name", "الاسم الأول" };

	private static readonly string[] LastNameWords = { "last name", "lastname", "family name", "surname", "اسم العائلة", "العائلة" };

	public static ContactFileImportResult Import(string path, IEnumerable<string> existingNumbers = null, int maxRows = 50000)
	{
		return Import(ContactFileReader.Read(path), existingNumbers, maxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	public static ContactFileImportResult Import(ContactFileTable table, IEnumerable<string> existingNumbers, int maxRows, string countryCode, bool autoPrefix)
	{
		ContactFileImportResult result = new ContactFileImportResult { Kind = table.Kind, Truncated = table.Truncated };
		HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
		if (existingNumbers != null)
		{
			foreach (string number in existingNumbers)
			{
				string key = PhoneNormalizer.Normalize(number ?? "", countryCode, autoPrefix);
				if (key.Length == 0)
				{
					key = ContactTextParser.NormalizeKey(number);
				}
				if (key.Length > 0)
				{
					existing.Add(key);
				}
			}
		}
		List<string[]> rows = table.Rows.Where(row => row != null && row.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
		if (rows.Count == 0)
		{
			return result;
		}
		int width = rows.Max(row => row.Length);
		string[] header = rows[0];
		bool hasHeader = LooksLikeHeader(header, countryCode, autoPrefix);
		result.HasHeader = hasHeader;
		int first = hasHeader ? 1 : 0;
		result.Rows = rows.Count - first;
		int phoneColumn = FindPhoneColumn(rows, first, width, hasHeader ? header : null, countryCode, autoPrefix);
		result.PhoneColumn = phoneColumn;
		Dictionary<string, ImportedContact> seen = new Dictionary<string, ImportedContact>(StringComparer.Ordinal);
		if (phoneColumn < 0)
		{
			// No column stands out (free text, one contact per line with the name in the same cell): read it as pasted text.
			string text = string.Join("\n", rows.Skip(first).Select(row => string.Join("\t", row)));
			ContactParseResult parsed = ContactTextParser.Parse(text, null, int.MaxValue, countryCode, autoPrefix);
			result.Invalid += parsed.Invalid;
			result.Duplicates += parsed.Duplicates;
			foreach (ParsedContact contact in parsed.Contacts)
			{
				Add(result, seen, existing, contact.Number, contact.Name, new string[0], maxRows);
			}
			return result;
		}
		result.PhoneHeader = hasHeader && phoneColumn < header.Length ? (header[phoneColumn] ?? "").Trim() : "";
		int nameColumn = FindNameColumn(rows, first, width, hasHeader ? header : null, phoneColumn, out int lastNameColumn);
		result.NameColumn = nameColumn;
		// Other phone columns ("Phone 2 - Value", "contact.mobile"): read too, so every number of a contact is kept.
		List<int> phoneColumns = new List<int> { phoneColumn };
		int givenColumn = -1;
		int familyColumn = -1;
		if (hasHeader)
		{
			for (int column = 0; column < header.Length; column++)
			{
				if (column != phoneColumn && column != nameColumn && HeaderMatches(header[column], PhoneWords) && !HeaderMatches(header[column], TypeWords))
				{
					phoneColumns.Add(column);
				}
				if (givenColumn < 0 && column != nameColumn && HeaderMatches(header[column], FirstNameWords))
				{
					givenColumn = column;
				}
				if (familyColumn < 0 && column != lastNameColumn && HeaderMatches(header[column], LastNameWords))
				{
					familyColumn = column;
				}
			}
		}
		List<int> extraColumns = new List<int>();
		List<string> extraHeaders = new List<string>();
		for (int column = 0; column < width; column++)
		{
			if (phoneColumns.Contains(column) || column == nameColumn || column == lastNameColumn || column == givenColumn || column == familyColumn)
			{
				continue;
			}
			bool used = rows.Skip(first).Any(row => column < row.Length && !string.IsNullOrWhiteSpace(row[column]));
			if (!used)
			{
				continue;
			}
			string title = hasHeader && column < header.Length ? (header[column] ?? "").Trim() : "";
			extraColumns.Add(column);
			extraHeaders.Add(title.Length > 0 ? title : "Column " + (column + 1));
		}
		result.ExtraHeaders = extraHeaders.ToArray();
		for (int index = first; index < rows.Count; index++)
		{
			string[] row = rows[index];
			string name = Cell(row, nameColumn);
			string last = Cell(row, lastNameColumn);
			if (last.Length > 0)
			{
				name = (name + " " + last).Trim();
			}
			if (name.Length == 0 && (givenColumn >= 0 || familyColumn >= 0))
			{
				name = (Cell(row, givenColumn) + " " + Cell(row, familyColumn)).Trim();
			}
			string[] extra = extraColumns.Select(column => Cell(row, column)).ToArray();
			bool any = false;
			foreach (int column in phoneColumns)
			{
				string cell = Cell(row, column);
				if (cell.Length == 0)
				{
					continue;
				}
				ContactParseResult parsed = ContactTextParser.Parse(cell, null, int.MaxValue, countryCode, autoPrefix);
				if (parsed.Contacts.Count == 0)
				{
					if (column == phoneColumn && cell.Any(char.IsDigit))
					{
						result.Invalid++;
					}
					continue;
				}
				any = true;
				result.Invalid += parsed.Invalid;
				result.Duplicates += parsed.Duplicates;
				foreach (ParsedContact contact in parsed.Contacts)
				{
					Add(result, seen, existing, contact.Number, name.Length > 0 ? name : contact.Name, extra, maxRows);
				}
			}
			if (!any)
			{
				continue;
			}
		}
		return result;
	}

	private static void Add(ContactFileImportResult result, Dictionary<string, ImportedContact> seen, HashSet<string> existing, string number, string name, string[] extra, int maxRows)
	{
		if (existing.Contains(number))
		{
			result.Existing++;
			return;
		}
		if (seen.TryGetValue(number, out ImportedContact earlier))
		{
			result.Duplicates++;
			if (earlier.Name.Length == 0 && name.Length > 0)
			{
				earlier.Name = name;
			}
			return;
		}
		if (result.Contacts.Count >= maxRows)
		{
			result.OverLimit++;
			return;
		}
		ImportedContact contact = new ImportedContact { Number = number, Name = (name ?? "").Trim(), Extra = extra };
		seen[number] = contact;
		result.Contacts.Add(contact);
	}

	private static string Cell(string[] row, int column)
	{
		return column >= 0 && column < row.Length ? (row[column] ?? "").Trim() : "";
	}

	private static string HeaderKey(string value)
	{
		string text = (value ?? "").Trim().Trim('\uFEFF', ':', '*', '#').Trim().ToLowerInvariant().Replace('_', ' ').Replace('-', ' ');
		while (text.Contains("  "))
		{
			text = text.Replace("  ", " ");
		}
		return text;
	}

	private static bool HeaderMatches(string value, string[] words)
	{
		string key = HeaderKey(value);
		if (key.Length == 0)
		{
			return false;
		}
		foreach (string word in words)
		{
			string wanted = word.Replace('-', ' ');
			while (wanted.Contains("  "))
			{
				wanted = wanted.Replace("  ", " ");
			}
			if (key == wanted)
			{
				return true;
			}
		}
		// "Phone 1 Value", "Mobile Phone", "رقم الجوال للعميل": a phone word inside a short header.
		if (words == PhoneWords && key.Length <= 40)
		{
			string[] parts = key.Split(new[] { ' ', '/', '.', '(', ')' }, StringSplitOptions.RemoveEmptyEntries);
			return parts.Any(part => part == "phone" || part == "mobile" || part == "tel" || part == "whatsapp" || part == "جوال" || part == "الجوال" || part == "هاتف" || part == "الهاتف" || part == "موبايل" || part == "واتساب" || part == "رقم");
		}
		return false;
	}

	private static bool IsPhone(string cell, string countryCode, bool autoPrefix)
	{
		if (string.IsNullOrWhiteSpace(cell) || !cell.Any(char.IsDigit))
		{
			return false;
		}
		return ContactTextParser.Parse(cell, null, 4, countryCode, autoPrefix).Contacts.Count > 0;
	}

	private static bool LooksLikeHeader(string[] row, string countryCode, bool autoPrefix)
	{
		bool anyText = false;
		foreach (string cell in row)
		{
			if (string.IsNullOrWhiteSpace(cell))
			{
				continue;
			}
			if (HeaderMatches(cell, PhoneWords) || HeaderMatches(cell, NameWords))
			{
				return true;
			}
			if (IsPhone(cell, countryCode, autoPrefix))
			{
				return false;
			}
			if (cell.Any(char.IsLetter))
			{
				anyText = true;
			}
		}
		return anyText && row.Count(cell => !string.IsNullOrWhiteSpace(cell)) > 1;
	}

	private static int FindPhoneColumn(List<string[]> rows, int first, int width, string[] header, string countryCode, bool autoPrefix)
	{
		int sample = Math.Min(rows.Count, first + 400);
		int best = -1;
		double bestScore = 0;
		for (int column = 0; column < width; column++)
		{
			int filled = 0;
			int valid = 0;
			for (int index = first; index < sample; index++)
			{
				string cell = Cell(rows[index], column);
				if (cell.Length == 0)
				{
					continue;
				}
				filled++;
				if (IsPhone(cell, countryCode, autoPrefix))
				{
					valid++;
				}
			}
			int total = sample - first;
			if (valid == 0 || total == 0)
			{
				continue;
			}
			double ratio = (double)valid / Math.Max(1, filled);
			double coverage = (double)valid / total;
			bool named = header != null && column < header.Length && HeaderMatches(header[column], PhoneWords);
			double score = ratio * 0.6 + coverage * 0.4 + (named ? 0.3 : 0);
			// A column of long ID numbers can look like phones; one with only a few valid numbers is not the phone column.
			if (!named && ratio < 0.3)
			{
				continue;
			}
			if (score > bestScore)
			{
				bestScore = score;
				best = column;
			}
		}
		return best;
	}

	private static int FindNameColumn(List<string[]> rows, int first, int width, string[] header, int phoneColumn, out int lastNameColumn)
	{
		lastNameColumn = -1;
		if (header != null)
		{
			for (int column = 0; column < header.Length; column++)
			{
				if (column != phoneColumn && HeaderMatches(header[column], NameWords))
				{
					return column;
				}
			}
			int firstName = -1;
			for (int column = 0; column < header.Length; column++)
			{
				if (column == phoneColumn)
				{
					continue;
				}
				if (firstName < 0 && HeaderMatches(header[column], FirstNameWords))
				{
					firstName = column;
				}
				else if (lastNameColumn < 0 && HeaderMatches(header[column], LastNameWords))
				{
					lastNameColumn = column;
				}
			}
			if (firstName >= 0)
			{
				return firstName;
			}
			lastNameColumn = -1;
			// A header row whose other columns are named something else (city, notes): no name column.
			bool anyNamed = header.Where((cell, column) => column != phoneColumn).Any(cell => !string.IsNullOrWhiteSpace(cell));
			if (anyNamed)
			{
				return -1;
			}
		}
		int sample = Math.Min(rows.Count, first + 200);
		int best = -1;
		double bestRatio = 0.5;
		for (int column = 0; column < width; column++)
		{
			if (column == phoneColumn)
			{
				continue;
			}
			int filled = 0;
			int names = 0;
			for (int index = first; index < sample; index++)
			{
				string cell = Cell(rows[index], column);
				if (cell.Length == 0)
				{
					continue;
				}
				filled++;
				int letters = cell.Count(char.IsLetter);
				int digits = cell.Count(char.IsDigit);
				if (letters > 0 && letters >= digits && cell.Length <= 80 && cell.IndexOf('@') < 0 && cell.IndexOf("://", StringComparison.Ordinal) < 0)
				{
					names++;
				}
			}
			if (filled == 0)
			{
				continue;
			}
			double ratio = (double)names / filled;
			if (ratio > bestRatio)
			{
				bestRatio = ratio;
				best = column;
			}
		}
		return best;
	}
}
