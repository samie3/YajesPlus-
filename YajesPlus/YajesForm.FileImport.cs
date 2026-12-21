using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using YajesPlus.Contacts;

namespace YajesPlus;

/// <summary>
/// One way to bring a file into the app: any file type (Excel .xlsx/.xls, CSV, text, vCard, JSON) through
/// <see cref="ContactFileReader"/> and <see cref="ContactFileImporter"/>, one dialog filter with "All files" first, and
/// errors returned to the web page (no old popup windows).
/// </summary>
public partial class YajesForm
{
	private static string FileImportText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	/// <summary>Shows the shared open-file dialog; null when the user cancels.</summary>
	private string PickImportFile(string titleEn, string titleAr)
	{
		using OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
		{
			Title = FileImportText(titleEn, titleAr),
			Filter = ContactFileReader.DialogFilter(Strings.IsRTL()),
			FilterIndex = 1,
			CheckFileExists = true,
			Multiselect = false,
			RestoreDirectory = true
		});
		return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
	}

	/// <summary>Reads any supported file; a file that cannot be read becomes a message in the user's language.</summary>
	private static ContactFileTable ReadImportFile(string path)
	{
		try
		{
			return ContactFileReader.Read(path);
		}
		catch (ContactFileException exception)
		{
			throw new InvalidOperationException(ImportFileErrorText(exception.Code));
		}
		catch (IOException)
		{
			throw new InvalidOperationException(FileImportText("The file could not be opened. Close it in Excel or any other program and try again.", "تعذر فتح الملف. أغلقه في Excel أو أي برنامج آخر ثم حاول مرة أخرى."));
		}
		catch (UnauthorizedAccessException)
		{
			throw new InvalidOperationException(FileImportText("Yajes Plus is not allowed to open that file. Copy it to Documents and try again.", "لا يُسمح لـ Yajes Plus بفتح هذا الملف. انسخه إلى المستندات ثم حاول مرة أخرى."));
		}
	}

	private static string ImportFileErrorText(string code)
	{
		switch (code)
		{
		case "notFound":
			return FileImportText("The file was not found.", "لم يتم العثور على الملف.");
		case "empty":
			return FileImportText("The file is empty.", "الملف فارغ.");
		case "tooLarge":
			return FileImportText("The file is too large (60 MB maximum).", "الملف كبير جدًا (الحد الأقصى 60 ميغابايت).");
		case "protected":
			return FileImportText("This Excel file is password protected. Remove the password in Excel and try again.", "ملف Excel هذا محمي بكلمة مرور. أزل كلمة المرور في Excel ثم حاول مرة أخرى.");
		case "damaged":
			return FileImportText("The file could not be read. It may be damaged or password protected.", "تعذرت قراءة الملف. قد يكون تالفًا أو محميًا بكلمة مرور.");
		default:
			return FileImportText("This file type is not supported. Use Excel, CSV, text, vCard (.vcf) or JSON.", "نوع الملف غير مدعوم. استخدم Excel أو CSV أو ملفًا نصيًا أو vCard (.vcf) أو JSON.");
		}
	}

	/// <summary>Contacts (numbers, names, extra columns) from any file, counted against the numbers already in a list.</summary>
	private static ContactFileImportResult ImportContactsFromFile(string path, IEnumerable<string> existing, int maxRows)
	{
		ContactFileTable table = ReadImportFile(path);
		return ContactFileImporter.Import(table, existing, maxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	/// <summary>Every non-empty cell of any file, for tools that import links rather than numbers.</summary>
	private static List<string> ReadImportFileCells(string path)
	{
		return ContactFileReader.Cells(ReadImportFile(path));
	}

	private static object ImportSummary(ContactFileImportResult result, int added, string path, int count)
	{
		return new
		{
			cancelled = false,
			fileName = Path.GetFileName(path ?? ""),
			kind = result.Kind,
			rows = result.Rows,
			count,
			added,
			duplicates = result.Duplicates,
			invalid = result.Invalid,
			existing = result.Existing,
			overLimit = result.OverLimit,
			truncated = result.Truncated
		};
	}

	/// <summary>Main contacts list: any file in, numbers normalised and de-duplicated, extra columns kept as variables.</summary>
	private WebCommandResult ImportWebContactsFile()
	{
		string path = PickImportFile("Import contacts from a file", "استيراد جهات الاتصال من ملف");
		if (path == null)
		{
			return new WebCommandResult { Data = new { cancelled = true, count = ContactRowCount(), added = 0 } };
		}
		List<string> existing = new List<string>();
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (!row.IsNewRow)
			{
				existing.Add(Convert.ToString(row.Cells[0].Value) ?? "");
			}
		}
		ContactFileImportResult result = ImportContactsFromFile(path, existing, 100000);
		int added = AddImportedContacts(result);
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult { Data = ImportSummary(result, added, path, ContactRowCount()) };
	}

	/// <summary>Adds an import's new contacts to the contacts list; extra columns (city, tags, order number...) become grid columns with their header, so they work as variables.</summary>
	private int AddImportedContacts(ContactFileImportResult result)
	{
		int added = 0;
		SuspendMainRefresh();
		try
		{
			// Extra columns (city, order number...) become grid columns with the file's header, so they work as variables.
			int[] targetColumns = new int[result.ExtraHeaders.Length];
			for (int index = 0; index < result.ExtraHeaders.Length; index++)
			{
				targetColumns[index] = -1;
				if (index >= 20)
				{
					continue;
				}
				string header = result.ExtraHeaders[index];
				DataGridViewColumn match = gridTargets.Columns.Cast<DataGridViewColumn>()
					.Skip(2)
					.FirstOrDefault(column => string.Equals((column.HeaderText ?? "").Trim(), header, StringComparison.OrdinalIgnoreCase));
				if (match == null && (header == ContactFileImporter.CityHeader || header == ContactFileImporter.TagsHeader))
				{
					// The wizard's City / Tags go into a city or tags column the list already has ("المدينة", "Town"...).
					bool city = header == ContactFileImporter.CityHeader;
					match = gridTargets.Columns.Cast<DataGridViewColumn>().Skip(2)
						.FirstOrDefault(column => city ? ContactFileImporter.IsCityHeader(column.HeaderText) : ContactFileImporter.IsTagsHeader(column.HeaderText));
				}
				if (match == null)
				{
					int created = gridTargets.Columns.Add("NewColumn" + (gridTargets.Columns.Count + 1), header);
					match = gridTargets.Columns[created];
				}
				targetColumns[index] = match.Index;
			}
			foreach (ImportedContact contact in result.Contacts)
			{
				int rowIndex = gridTargets.Rows.Add();
				DataGridViewRow row = gridTargets.Rows[rowIndex];
				row.Cells[0].Value = contact.Number;
				if (gridTargets.Columns.Count > 1)
				{
					row.Cells[1].Value = contact.Name;
				}
				for (int index = 0; index < targetColumns.Length && index < contact.Extra.Length; index++)
				{
					if (targetColumns[index] >= 0 && contact.Extra[index].Length > 0)
					{
						row.Cells[targetColumns[index]].Value = contact.Extra[index];
					}
				}
				added++;
			}
		}
		finally
		{
			ResumeMainRefresh();
		}
		return added;
	}

	/// <summary>Numbers already in the contacts list, as typed there.</summary>
	private List<string> ContactNumbersInGrid()
	{
		List<string> existing = new List<string>();
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (!row.IsNewRow)
			{
				existing.Add(Convert.ToString(row.Cells[0].Value) ?? "");
			}
		}
		return existing;
	}

	private static readonly Regex GroupIdPattern = new Regex("^\\s*\\d{10,25}(-\\d{6,12})?@g\\.us\\s*$|^\\s*\\d{15,25}\\s*$", RegexOptions.CultureInvariant);

	/// <summary>Groups list: any file with group ids (…@g.us) and names; duplicates and ids already in the list are skipped.</summary>
	private WebCommandResult ImportWebGroupsFile()
	{
		string path = PickImportFile("Import groups from a file", "استيراد المجموعات من ملف");
		if (path == null)
		{
			return new WebCommandResult { Data = new { cancelled = true, count = GroupRowCount(), added = 0 } };
		}
		ContactFileTable table = ReadImportFile(path);
		List<string[]> rows = table.Rows.Where(row => row.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
		int width = rows.Count == 0 ? 0 : rows.Max(row => row.Length);
		// The id column is the one whose cells look like group ids; old files keep the name in A and the id in B.
		int idColumn = -1;
		int bestHits = 0;
		for (int column = 0; column < width; column++)
		{
			int hits = rows.Take(400).Count(row => column < row.Length && GroupIdPattern.IsMatch(row[column] ?? ""));
			if (hits > bestHits)
			{
				bestHits = hits;
				idColumn = column;
			}
		}
		bool legacy = idColumn < 0;
		if (legacy)
		{
			idColumn = width > 1 ? 1 : 0;
		}
		int nameColumn = idColumn == 0 ? (width > 1 ? 1 : -1) : 0;
		int canSendColumn = width > 2 && idColumn != 2 && nameColumn != 2 ? 2 : -1;
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (DataGridViewRow row in gridTargetsGroup.Rows)
		{
			if (!row.IsNewRow)
			{
				string id = (Convert.ToString(row.Cells[1].Value) ?? "").Trim();
				if (id.Length > 0)
				{
					seen.Add(id);
				}
			}
		}
		int existing = 0;
		int duplicates = 0;
		int invalid = 0;
		int added = 0;
		HashSet<string> inFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		SuspendMainRefresh();
		try
		{
			for (int index = 0; index < rows.Count; index++)
			{
				string[] row = rows[index];
				string id = idColumn < row.Length ? (row[idColumn] ?? "").Trim() : "";
				string name = nameColumn >= 0 && nameColumn < row.Length ? (row[nameColumn] ?? "").Trim() : "";
				if (index == 0 && !GroupIdPattern.IsMatch(id) && (legacy || !id.Any(char.IsDigit)))
				{
					continue; // header row
				}
				if (id.Length == 0 && name.Length == 0)
				{
					continue;
				}
				if (!legacy && !GroupIdPattern.IsMatch(id))
				{
					invalid++;
					continue;
				}
				if (id.Length > 0 && !inFile.Add(id))
				{
					duplicates++;
					continue;
				}
				if (id.Length > 0 && seen.Contains(id))
				{
					existing++;
					continue;
				}
				int rowIndex = gridTargetsGroup.Rows.Add();
				gridTargetsGroup.Rows[rowIndex].Cells[0].Value = name;
				gridTargetsGroup.Rows[rowIndex].Cells[1].Value = id;
				if (canSendColumn >= 0 && canSendColumn < row.Length && gridTargetsGroup.Columns.Count > 2)
				{
					gridTargetsGroup.Rows[rowIndex].Cells[2].Value = (row[canSendColumn] ?? "").Trim();
				}
				added++;
			}
		}
		finally
		{
			ResumeMainRefresh();
		}
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult
		{
			Data = new
			{
				cancelled = false,
				fileName = Path.GetFileName(path),
				kind = table.Kind,
				rows = rows.Count,
				count = GroupRowCount(),
				added,
				duplicates,
				invalid,
				existing,
				overLimit = 0,
				truncated = table.Truncated
			}
		};
	}
}
