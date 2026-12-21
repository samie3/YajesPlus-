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

	/// <summary>Rows skipped because the number is on the opt-out (block) list.</summary>
	public int OptedOut { get; set; }

	/// <summary>Every valid, non opted-out number of the file once, including those already in the list (for saving the file as a list).</summary>
	public List<ImportedContact> All { get; } = new List<ImportedContact>();
}

/// <summary>Which column holds what, as chosen in the import wizard. -1 = none (for <see cref="Phone"/>: read the whole row as text).</summary>
public sealed class ContactImportMapping
{
	public bool HasHeader { get; set; }

	public int Phone { get; set; } = -1;

	public int Name { get; set; } = -1;

	public int City { get; set; } = -1;

	public int Tags { get; set; } = -1;
}

/// <summary>The app's first guess of the columns, shown in the wizard so the user only fixes what is wrong.</summary>
public sealed class ContactImportGuess
{
	public ContactImportMapping Mapping { get; set; } = new ContactImportMapping();

	/// <summary>One title per column: the header cell, or "" when the file has no header (the page shows "Column N").</summary>
	public string[] Headers { get; set; } = new string[0];

	/// <summary>The first data rows, for the preview.</summary>
	public List<string[]> Sample { get; } = new List<string[]>();

	/// <summary>Rows with any content, header included.</summary>
	public int Rows { get; set; }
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

	/// <summary>1.0.19: the shop / business name of a lead file (Yaajes Data and Google Maps exports: "Business Name" /
	/// "اسم النشاط"). Used for {NAME} when the file has no person name column (a person name or First name wins, so an
	/// Outlook file's "Company" column never replaces the contact's name).</summary>
	private static readonly string[] BusinessNameWords =
	{
		"business name", "business", "company name", "company", "shop name", "store name", "place name", "organization name",
		"اسم النشاط", "النشاط التجاري", "اسم المحل", "المحل", "اسم المتجر", "المتجر", "اسم الشركة", "الشركة", "اسم المنشأة", "المنشأة"
	};

	private static readonly string[] CityWords = { "city", "town", "city name", "المدينة", "مدينة", "المدينه", "مدينه", "البلدة" };

	private static readonly string[] TagWords =
	{
		"tags", "tag", "labels", "segment", "segments", "group", "groups", "category", "categories", "الوسوم", "وسوم", "وسم", "الوسم",
		"تصنيف", "التصنيف", "الفئة", "فئة", "المجموعة", "مجموعة", "التاغ"
	};

	/// <summary>Header text that names a city / tags column (wizard guess, and the contacts views' City and Tags filters).</summary>
	public static bool IsCityHeader(string value)
	{
		return HeaderMatches(value, CityWords);
	}

	public static bool IsTagsHeader(string value)
	{
		return HeaderMatches(value, TagWords);
	}

	/// <summary>Grid column titles used for the city and tags a wizard import maps (they also work as {City} / {Tags} variables).</summary>
	public const string CityHeader = "City";

	public const string TagsHeader = "Tags";

	private static readonly string[] TypeWords = { "phone 1 type", "phone 2 type", "phone 3 type", "phone type", "type", "label" };

	private static readonly string[] FirstNameWords = { "first name", "firstname", "given name", "الاسم الأول" };

	private static readonly string[] LastNameWords = { "last name", "lastname", "family name", "surname", "اسم العائلة", "العائلة" };

	public static ContactFileImportResult Import(string path, IEnumerable<string> existingNumbers = null, int maxRows = 50000)
	{
		return Import(ContactFileReader.Read(path), existingNumbers, maxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	public static ContactFileImportResult Import(ContactFileTable table, IEnumerable<string> existingNumbers, int maxRows, string countryCode, bool autoPrefix)
	{
		return Import(table, existingNumbers, maxRows, countryCode, autoPrefix, null, null);
	}

	/// <summary>
	/// Same import with the wizard's choices: <paramref name="mapping"/> (null = the automatic guess, as before) fixes the
	/// header row and the phone, name, city and tags columns; numbers in <paramref name="optedOutNumbers"/> are skipped and
	/// counted. With a mapping, a row without any valid number counts as invalid, so every row is in one of the counts.
	/// </summary>
	public static ContactFileImportResult Import(ContactFileTable table, IEnumerable<string> existingNumbers, int maxRows, string countryCode, bool autoPrefix, ContactImportMapping mapping, IEnumerable<string> optedOutNumbers)
	{
		ContactFileImportResult result = new ContactFileImportResult { Kind = table.Kind, Truncated = table.Truncated };
		HashSet<string> existing = NumberSet(existingNumbers, countryCode, autoPrefix);
		HashSet<string> optedOut = NumberSet(optedOutNumbers, countryCode, autoPrefix);
		List<string[]> rows = table.Rows.Where(row => row != null && row.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
		if (rows.Count == 0)
		{
			return result;
		}
		int width = rows.Max(row => row.Length);
		string[] header = rows[0];
		bool hasHeader = mapping != null ? mapping.HasHeader : LooksLikeHeader(header, countryCode, autoPrefix);
		result.HasHeader = hasHeader;
		int first = hasHeader ? 1 : 0;
		result.Rows = rows.Count - first;
		int phoneColumn = mapping != null ? (mapping.Phone < width ? mapping.Phone : -1) : FindPhoneColumn(rows, first, width, hasHeader ? header : null, countryCode, autoPrefix);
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
				Add(result, seen, existing, optedOut, contact.Number, contact.Name, new string[0], maxRows);
			}
			return result;
		}
		result.PhoneHeader = hasHeader && phoneColumn < header.Length ? (header[phoneColumn] ?? "").Trim() : "";
		int autoName = FindNameColumn(rows, first, width, hasHeader ? header : null, phoneColumn, out int lastNameColumn);
		int nameColumn = autoName;
		int cityColumn = -1;
		int tagsColumn = -1;
		if (mapping != null)
		{
			nameColumn = mapping.Name >= 0 && mapping.Name < width && mapping.Name != phoneColumn ? mapping.Name : -1;
			cityColumn = mapping.City >= 0 && mapping.City < width && mapping.City != phoneColumn && mapping.City != nameColumn ? mapping.City : -1;
			tagsColumn = mapping.Tags >= 0 && mapping.Tags < width && mapping.Tags != phoneColumn && mapping.Tags != nameColumn && mapping.Tags != cityColumn ? mapping.Tags : -1;
			if (nameColumn != autoName || lastNameColumn == cityColumn || lastNameColumn == tagsColumn)
			{
				lastNameColumn = -1; // "First name" + "Last name" are joined only for the column the app found itself.
			}
		}
		result.NameColumn = nameColumn;
		// Other phone columns ("Phone 2 - Value", "contact.mobile"): read too, so every number of a contact is kept.
		List<int> phoneColumns = new List<int> { phoneColumn };
		int givenColumn = -1;
		int familyColumn = -1;
		if (hasHeader)
		{
			for (int column = 0; column < header.Length; column++)
			{
				if (column == cityColumn || column == tagsColumn)
				{
					continue;
				}
				if (column != phoneColumn && column != nameColumn && HeaderMatches(header[column], PhoneWords) && !HeaderMatches(header[column], TypeWords) && !IsLinkColumn(rows, first, column))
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
			if (column == cityColumn)
			{
				title = CityHeader;
			}
			else if (column == tagsColumn)
			{
				title = TagsHeader;
			}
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
			bool counted = false;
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
						counted = true;
					}
					continue;
				}
				any = true;
				result.Invalid += parsed.Invalid;
				result.Duplicates += parsed.Duplicates;
				foreach (ParsedContact contact in parsed.Contacts)
				{
					Add(result, seen, existing, optedOut, contact.Number, name.Length > 0 ? name : contact.Name, extra, maxRows);
				}
			}
			if (!any && !counted && mapping != null)
			{
				result.Invalid++; // wizard: a row with no number at all is shown as invalid, so the counts add up
			}
		}
		return result;
	}

	/// <summary>The wizard's first guess: header row, phone, name, city and tags columns, the column titles and a few rows.</summary>
	public static ContactImportGuess Guess(ContactFileTable table, string countryCode, bool autoPrefix, int sampleRows = 5)
	{
		ContactImportGuess guess = new ContactImportGuess();
		List<string[]> rows = table.Rows.Where(row => row != null && row.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
		guess.Rows = rows.Count;
		if (rows.Count == 0)
		{
			return guess;
		}
		int width = Math.Min(rows.Max(row => row.Length), 200);
		string[] header = rows[0];
		bool hasHeader = LooksLikeHeader(header, countryCode, autoPrefix);
		int first = hasHeader ? 1 : 0;
		ContactImportMapping mapping = guess.Mapping;
		mapping.HasHeader = hasHeader;
		mapping.Phone = FindPhoneColumn(rows, first, width, hasHeader ? header : null, countryCode, autoPrefix);
		mapping.Name = mapping.Phone < 0 ? -1 : FindNameColumn(rows, first, width, hasHeader ? header : null, mapping.Phone, out int _);
		if (hasHeader)
		{
			for (int column = 0; column < width && column < header.Length; column++)
			{
				if (column == mapping.Phone || column == mapping.Name)
				{
					continue;
				}
				if (mapping.City < 0 && HeaderMatches(header[column], CityWords))
				{
					mapping.City = column;
				}
				else if (mapping.Tags < 0 && HeaderMatches(header[column], TagWords))
				{
					mapping.Tags = column;
				}
			}
		}
		guess.Headers = Enumerable.Range(0, width).Select(column => hasHeader && column < header.Length ? (header[column] ?? "").Trim() : "").ToArray();
		foreach (string[] row in rows.Skip(1).Take(sampleRows))
		{
			guess.Sample.Add(Enumerable.Range(0, width).Select(column => Cell(row, column)).ToArray());
		}
		if (!hasHeader)
		{
			guess.Sample.Insert(0, Enumerable.Range(0, width).Select(column => Cell(rows[0], column)).ToArray());
			if (guess.Sample.Count > sampleRows)
			{
				guess.Sample.RemoveAt(guess.Sample.Count - 1);
			}
		}
		return guess;
	}

	private static HashSet<string> NumberSet(IEnumerable<string> numbers, string countryCode, bool autoPrefix)
	{
		HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
		if (numbers == null)
		{
			return set;
		}
		foreach (string number in numbers)
		{
			string key = PhoneNormalizer.Normalize(number ?? "", countryCode, autoPrefix);
			if (key.Length == 0)
			{
				key = ContactTextParser.NormalizeKey(number);
			}
			if (key.Length > 0)
			{
				set.Add(key);
			}
		}
		return set;
	}

	private static void Add(ContactFileImportResult result, Dictionary<string, ImportedContact> seen, HashSet<string> existing, HashSet<string> optedOut, string number, string name, string[] extra, int maxRows)
	{
		if (optedOut.Contains(number))
		{
			result.OptedOut++;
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
		ImportedContact contact = new ImportedContact { Number = number, Name = (name ?? "").Trim(), Extra = extra };
		if (existing.Contains(number))
		{
			result.Existing++;
			seen[number] = contact;
			result.All.Add(contact);
			return;
		}
		if (result.Contacts.Count >= maxRows)
		{
			result.OverLimit++;
			return;
		}
		seen[number] = contact;
		result.Contacts.Add(contact);
		result.All.Add(contact);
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

	/// <summary>1.0.19: a column whose filled cells are mostly web links (wa.me/..., api.whatsapp.com/send?phone=..., Google
	/// Maps links): not a phone column, even when its header says "WhatsApp" and the link holds digits.</summary>
	private static bool IsLinkColumn(List<string[]> rows, int first, int column)
	{
		int sample = Math.Min(rows.Count, first + 200);
		int filled = 0;
		int links = 0;
		for (int index = first; index < sample; index++)
		{
			string cell = Cell(rows[index], column);
			if (cell.Length == 0)
			{
				continue;
			}
			filled++;
			string lower = cell.ToLowerInvariant();
			if (lower.Contains("://") || lower.Contains("wa.me/") || lower.Contains("whatsapp.com/") || lower.StartsWith("www."))
			{
				links++;
			}
		}
		return filled > 0 && links * 2 >= filled;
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
			if (HeaderMatches(cell, PhoneWords) || HeaderMatches(cell, NameWords) || HeaderMatches(cell, BusinessNameWords))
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
		int bestLink = -1;
		double bestLinkScore = 0;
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
			// 1.0.19: a WhatsApp link column (wa.me/...) holds the same number as the phone column; it is only used when
			// nothing else in the file has phone numbers.
			if (IsLinkColumn(rows, first, column))
			{
				if (score > bestLinkScore)
				{
					bestLinkScore = score;
					bestLink = column;
				}
				continue;
			}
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
		return best >= 0 ? best : bestLink;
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
			for (int column = 0; column < header.Length; column++)
			{
				if (column != phoneColumn && HeaderMatches(header[column], BusinessNameWords))
				{
					return column;
				}
			}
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
