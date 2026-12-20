using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;

namespace YajesPlus.Contacts;

/// <summary>The first sheet (or the whole file) of a contacts file as rows of text cells.</summary>
public sealed class ContactFileTable
{
	/// <summary>What the file really is, read from its bytes: xlsx, xls, csv, text, vcf or json.</summary>
	public string Kind { get; set; } = "";

	public List<string[]> Rows { get; } = new List<string[]>();

	/// <summary>True when the reader stopped early because the file has more rows than the app can hold.</summary>
	public bool Truncated { get; set; }
}

/// <summary>The file could not be read as any supported format. Message is safe to show (English); Code tells the UI which text to use.</summary>
public sealed class ContactFileException : Exception
{
	public string Code { get; }

	public ContactFileException(string code, string message) : base(message)
	{
		Code = code;
	}
}

/// <summary>
/// Reads contacts out of any common file without extra libraries: the real type is taken from the file's bytes, not its
/// name, so a CSV saved as .xls or an Excel file saved as .csv still opens. Supports Excel (.xlsx, and old .xls BIFF8),
/// CSV/TXT in any separator and encoding (UTF-8/16 with or without BOM, Windows-1256 Arabic), vCard (.vcf, every
/// phone of a card) and JSON (a list of objects or of strings).
/// </summary>
public static class ContactFileReader
{
	public const int MaxRows = 200000;

	public const long MaxBytes = 60L * 1024L * 1024L;

	/// <summary>Open-file dialog filter: "All files" first so nothing is hidden, then the known contact types.</summary>
	public static string DialogFilter(bool arabic)
	{
		return arabic
			? "كل الملفات (*.*)|*.*|ملفات جهات الاتصال (*.xlsx;*.xls;*.csv;*.txt;*.vcf;*.json)|*.xlsx;*.xls;*.csv;*.txt;*.vcf;*.json"
			: "All files (*.*)|*.*|Contact files (*.xlsx;*.xls;*.csv;*.txt;*.vcf;*.json)|*.xlsx;*.xls;*.csv;*.txt;*.vcf;*.json";
	}

	public static ContactFileTable Read(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			throw new ContactFileException("notFound", "The file was not found.");
		}
		long size = new FileInfo(path).Length;
		if (size == 0)
		{
			throw new ContactFileException("empty", "The file is empty.");
		}
		if (size > MaxBytes)
		{
			throw new ContactFileException("tooLarge", "The file is too large (60 MB maximum).");
		}
		byte[] bytes;
		using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		{
			bytes = new byte[size];
			int offset = 0;
			while (offset < bytes.Length)
			{
				int read = stream.Read(bytes, offset, bytes.Length - offset);
				if (read <= 0)
				{
					break;
				}
				offset += read;
			}
		}
		return Read(bytes);
	}

	public static ContactFileTable Read(byte[] bytes)
	{
		if (bytes == null || bytes.Length == 0)
		{
			throw new ContactFileException("empty", "The file is empty.");
		}
		if (bytes.Length >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04)
		{
			return ReadXlsx(bytes);
		}
		if (bytes.Length >= 8 && bytes[0] == 0xD0 && bytes[1] == 0xCF && bytes[2] == 0x11 && bytes[3] == 0xE0 && bytes[4] == 0xA1 && bytes[5] == 0xB1 && bytes[6] == 0x1A && bytes[7] == 0xE1)
		{
			return ReadXls(bytes);
		}
		if (LooksBinary(bytes))
		{
			throw new ContactFileException("unsupported", "This file type is not supported. Use Excel, CSV, text, vCard or JSON.");
		}
		string text = DecodeText(bytes);
		string head = text.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
		if (head.StartsWith("BEGIN:VCARD", StringComparison.OrdinalIgnoreCase))
		{
			return ReadVcf(text);
		}
		if (head.StartsWith("{", StringComparison.Ordinal) || head.StartsWith("[", StringComparison.Ordinal))
		{
			ContactFileTable json = TryReadJson(head);
			if (json != null)
			{
				return json;
			}
		}
		if (head.StartsWith("<", StringComparison.Ordinal) && head.IndexOf("<table", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			// "Excel" files exported by some web systems are really an HTML table.
			return ReadHtmlTable(head);
		}
		return ReadDelimited(text);
	}

	/// <summary>Every non-empty cell, row by row (for lists of links).</summary>
	public static List<string> Cells(ContactFileTable table)
	{
		List<string> cells = new List<string>();
		foreach (string[] row in table.Rows)
		{
			foreach (string cell in row)
			{
				string value = (cell ?? "").Trim();
				if (value.Length > 0)
				{
					cells.Add(value);
				}
			}
		}
		return cells;
	}

	/// <summary>The table written back as CSV text (comma separated, quoted where needed).</summary>
	public static string ToCsv(ContactFileTable table)
	{
		StringBuilder builder = new StringBuilder();
		foreach (string[] row in table.Rows)
		{
			for (int index = 0; index < row.Length; index++)
			{
				if (index > 0)
				{
					builder.Append(',');
				}
				string value = row[index] ?? "";
				if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
				{
					builder.Append('"').Append(value.Replace("\"", "\"\"")).Append('"');
				}
				else
				{
					builder.Append(value);
				}
			}
			builder.Append("\r\n");
		}
		return builder.ToString();
	}

	private static bool LooksBinary(byte[] bytes)
	{
		if (bytes.Length >= 2 && ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF)))
		{
			return false;
		}
		int length = Math.Min(bytes.Length, 4096);
		int zeros = 0;
		int control = 0;
		for (int index = 0; index < length; index++)
		{
			byte value = bytes[index];
			if (value == 0)
			{
				zeros++;
			}
			else if (value < 9 || (value > 13 && value < 32 && value != 27))
			{
				control++;
			}
		}
		if (zeros > 0 && LooksUtf16(bytes, out _))
		{
			return false;
		}
		return zeros > 0 || control > length / 20;
	}

	private static bool LooksUtf16(byte[] bytes, out bool bigEndian)
	{
		bigEndian = false;
		int length = Math.Min(bytes.Length & ~1, 4096);
		if (length < 4)
		{
			return false;
		}
		int evenZeros = 0;
		int oddZeros = 0;
		for (int index = 0; index < length; index += 2)
		{
			if (bytes[index] == 0)
			{
				evenZeros++;
			}
			if (bytes[index + 1] == 0)
			{
				oddZeros++;
			}
		}
		int pairs = length / 2;
		if (oddZeros > pairs * 0.3 && evenZeros < pairs * 0.05)
		{
			return true;
		}
		if (evenZeros > pairs * 0.3 && oddZeros < pairs * 0.05)
		{
			bigEndian = true;
			return true;
		}
		return false;
	}

	// ----------------------------------------------------------------- text, CSV, encoding

	/// <summary>Decodes text by its BOM, then as UTF-8 when the bytes are valid UTF-8, else as Windows-1256 (Arabic Windows default).</summary>
	public static string DecodeText(byte[] bytes)
	{
		if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
		{
			return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
		}
		if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
		{
			return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
		}
		if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
		{
			return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
		}
		if (LooksUtf16(bytes, out bool bigEndian))
		{
			return (bigEndian ? Encoding.BigEndianUnicode : Encoding.Unicode).GetString(bytes);
		}
		try
		{
			return new UTF8Encoding(false, true).GetString(bytes);
		}
		catch (DecoderFallbackException)
		{
		}
		try
		{
			return Encoding.GetEncoding(1256).GetString(bytes);
		}
		catch (Exception)
		{
			return Encoding.GetEncoding(28591).GetString(bytes);
		}
	}

	private static readonly char[] Separators = { ',', ';', '\t', '|' };

	/// <summary>The separator used most consistently across the first lines (outside quotes), or '\0' for one value per line.</summary>
	public static char DetectSeparator(string text)
	{
		List<string> lines = new List<string>();
		using (StringReader reader = new StringReader(text))
		{
			string line;
			while ((line = reader.ReadLine()) != null && lines.Count < 30)
			{
				if (line.Trim().Length > 0)
				{
					lines.Add(line);
				}
			}
		}
		if (lines.Count == 0)
		{
			return '\0';
		}
		char best = '\0';
		double bestScore = 0;
		foreach (char separator in Separators)
		{
			List<int> counts = lines.Select(line => CountOutsideQuotes(line, separator)).ToList();
			int withSeparator = counts.Count(count => count > 0);
			if (withSeparator == 0)
			{
				continue;
			}
			int mode = counts.Where(count => count > 0).GroupBy(count => count).OrderByDescending(group => group.Count()).First().Key;
			int consistent = counts.Count(count => count == mode);
			double score = (double)consistent / lines.Count * 10 + (double)withSeparator / lines.Count * 5 + Math.Min(mode, 6) * 0.1;
			if (separator == '\t')
			{
				score += 0.5;
			}
			else if (separator == ',' && LooksLikeDecimalCommas(lines))
			{
				score -= 3;
			}
			if (score > bestScore)
			{
				bestScore = score;
				best = separator;
			}
		}
		return best;
	}

	private static bool LooksLikeDecimalCommas(List<string> lines)
	{
		// "1,5;2,5" style European numbers: commas only ever between digits and a semicolon present.
		return lines.All(line => line.IndexOf(';') >= 0);
	}

	private static int CountOutsideQuotes(string line, char separator)
	{
		int count = 0;
		bool quoted = false;
		foreach (char character in line)
		{
			if (character == '"')
			{
				quoted = !quoted;
			}
			else if (character == separator && !quoted)
			{
				count++;
			}
		}
		return count;
	}

	public static ContactFileTable ReadDelimited(string text)
	{
		text = (text ?? "").TrimStart('\uFEFF');
		char separator = DetectSeparator(text);
		ContactFileTable table = new ContactFileTable { Kind = separator == '\0' ? "text" : "csv" };
		if (separator == '\0')
		{
			using StringReader reader = new StringReader(text);
			string line;
			while ((line = reader.ReadLine()) != null)
			{
				if (line.Trim().Length == 0)
				{
					continue;
				}
				if (!AddRow(table, new[] { line.Trim() }))
				{
					break;
				}
			}
			return table;
		}
		List<string> cells = new List<string>();
		StringBuilder cell = new StringBuilder();
		bool inQuotes = false;
		bool cellStarted = false;
		for (int index = 0; index < text.Length; index++)
		{
			char character = text[index];
			if (inQuotes)
			{
				if (character == '"')
				{
					if (index + 1 < text.Length && text[index + 1] == '"')
					{
						cell.Append('"');
						index++;
					}
					else
					{
						inQuotes = false;
					}
				}
				else
				{
					cell.Append(character);
				}
				continue;
			}
			if (character == '"' && !cellStarted)
			{
				inQuotes = true;
				cellStarted = true;
			}
			else if (character == separator)
			{
				cells.Add(cell.ToString().Trim());
				cell.Clear();
				cellStarted = false;
			}
			else if (character == '\r' || character == '\n')
			{
				if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
				{
					index++;
				}
				cells.Add(cell.ToString().Trim());
				cell.Clear();
				cellStarted = false;
				if (cells.Any(value => value.Length > 0) && !AddRow(table, cells.ToArray()))
				{
					return table;
				}
				cells.Clear();
			}
			else
			{
				cell.Append(character);
				if (!char.IsWhiteSpace(character))
				{
					cellStarted = true;
				}
			}
		}
		cells.Add(cell.ToString().Trim());
		if (cells.Any(value => value.Length > 0))
		{
			AddRow(table, cells.ToArray());
		}
		return table;
	}

	private static bool AddRow(ContactFileTable table, string[] row)
	{
		if (table.Rows.Count >= MaxRows)
		{
			table.Truncated = true;
			return false;
		}
		table.Rows.Add(row);
		return true;
	}

	// ----------------------------------------------------------------- vCard

	public static ContactFileTable ReadVcf(string text)
	{
		ContactFileTable table = new ContactFileTable { Kind = "vcf" };
		table.Rows.Add(new[] { "Name", "Phone" });
		// Unfold continuation lines (RFC 6350: a line starting with a space or tab continues the previous one).
		List<string> lines = new List<string>();
		using (StringReader reader = new StringReader(text.TrimStart('\uFEFF')))
		{
			string line;
			while ((line = reader.ReadLine()) != null)
			{
				if ((line.StartsWith(" ", StringComparison.Ordinal) || line.StartsWith("\t", StringComparison.Ordinal)) && lines.Count > 0)
				{
					lines[lines.Count - 1] += line.Substring(1);
				}
				else if (lines.Count > 0 && lines[lines.Count - 1].EndsWith("=", StringComparison.Ordinal) && lines[lines.Count - 1].IndexOf("QUOTED-PRINTABLE", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					lines[lines.Count - 1] = lines[lines.Count - 1].Substring(0, lines[lines.Count - 1].Length - 1) + line;
				}
				else
				{
					lines.Add(line);
				}
			}
		}
		string formatted = "";
		string structured = "";
		string organisation = "";
		List<string> phones = new List<string>();
		foreach (string raw in lines)
		{
			int colon = IndexOfValueColon(raw);
			if (colon < 0)
			{
				continue;
			}
			string key = raw.Substring(0, colon);
			string value = raw.Substring(colon + 1);
			string[] parts = key.Split(';');
			string name = parts[0];
			int dot = name.LastIndexOf('.');
			if (dot >= 0)
			{
				name = name.Substring(dot + 1);
			}
			name = name.ToUpperInvariant();
			bool quoted = key.IndexOf("QUOTED-PRINTABLE", StringComparison.OrdinalIgnoreCase) >= 0;
			if (quoted)
			{
				value = DecodeQuotedPrintable(value, CharsetOf(parts));
			}
			if (name == "BEGIN")
			{
				formatted = "";
				structured = "";
				organisation = "";
				phones.Clear();
			}
			else if (name == "FN")
			{
				formatted = UnescapeVcf(value).Trim();
			}
			else if (name == "N")
			{
				string[] pieces = value.Split(';').Select(piece => UnescapeVcf(piece).Trim()).ToArray();
				// N:Family;Given;Additional;Prefix;Suffix
				string given = pieces.Length > 1 ? pieces[1] : "";
				string family = pieces.Length > 0 ? pieces[0] : "";
				structured = (given + " " + family).Trim();
			}
			else if (name == "ORG")
			{
				organisation = UnescapeVcf(value.Split(';')[0]).Trim();
			}
			else if (name == "TEL")
			{
				string phone = value.Trim();
				if (phone.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
				{
					phone = phone.Substring(4);
				}
				if (phone.Length > 0)
				{
					phones.Add(phone);
				}
			}
			else if (name == "END")
			{
				string display = formatted.Length > 0 ? formatted : structured.Length > 0 ? structured : organisation;
				foreach (string phone in phones)
				{
					if (!AddRow(table, new[] { display, phone }))
					{
						return table;
					}
				}
				phones.Clear();
			}
		}
		return table;
	}

	private static int IndexOfValueColon(string line)
	{
		bool quoted = false;
		for (int index = 0; index < line.Length; index++)
		{
			if (line[index] == '"')
			{
				quoted = !quoted;
			}
			else if (line[index] == ':' && !quoted)
			{
				return index;
			}
		}
		return -1;
	}

	private static string CharsetOf(string[] parts)
	{
		foreach (string part in parts)
		{
			if (part.StartsWith("CHARSET=", StringComparison.OrdinalIgnoreCase))
			{
				return part.Substring(8);
			}
		}
		return "UTF-8";
	}

	private static string DecodeQuotedPrintable(string value, string charset)
	{
		List<byte> bytes = new List<byte>();
		for (int index = 0; index < value.Length; index++)
		{
			if (value[index] == '=' && index + 2 < value.Length && IsHex(value[index + 1]) && IsHex(value[index + 2]))
			{
				bytes.Add(Convert.ToByte(value.Substring(index + 1, 2), 16));
				index += 2;
			}
			else
			{
				foreach (byte b in Encoding.UTF8.GetBytes(value[index].ToString()))
				{
					bytes.Add(b);
				}
			}
		}
		try
		{
			return Encoding.GetEncoding(charset).GetString(bytes.ToArray());
		}
		catch (Exception)
		{
			return Encoding.UTF8.GetString(bytes.ToArray());
		}
	}

	private static bool IsHex(char value)
	{
		return (value >= '0' && value <= '9') || (value >= 'A' && value <= 'F') || (value >= 'a' && value <= 'f');
	}

	private static string UnescapeVcf(string value)
	{
		return (value ?? "").Replace("\\,", ",").Replace("\\;", ";").Replace("\\n", " ").Replace("\\N", " ").Replace("\\\\", "\\");
	}

	// ----------------------------------------------------------------- JSON

	private static ContactFileTable TryReadJson(string text)
	{
		object root;
		try
		{
			int position = 0;
			root = MiniJson.Parse(text, ref position);
			MiniJson.SkipSpace(text, ref position);
			if (position < text.Length)
			{
				return null;
			}
		}
		catch (FormatException)
		{
			return null;
		}
		List<object> items = root as List<object>;
		if (items == null && root is Dictionary<string, object> map)
		{
			// {"contacts":[...]} or {"data":{"items":[...]}}: use the first list found.
			items = FirstList(map, 0);
			if (items == null)
			{
				items = new List<object> { map };
			}
		}
		if (items == null)
		{
			return null;
		}
		ContactFileTable table = new ContactFileTable { Kind = "json" };
		List<string> headers = new List<string>();
		List<Dictionary<string, string>> records = new List<Dictionary<string, string>>();
		foreach (object item in items)
		{
			Dictionary<string, string> record = new Dictionary<string, string>(StringComparer.Ordinal);
			if (item is Dictionary<string, object> obj)
			{
				Flatten(obj, "", record, 0);
			}
			else if (item is List<object> list)
			{
				for (int index = 0; index < list.Count; index++)
				{
					record["Column " + (index + 1)] = JsonText(list[index]);
				}
			}
			else if (item != null)
			{
				record["Value"] = JsonText(item);
			}
			foreach (string key in record.Keys)
			{
				if (!headers.Contains(key))
				{
					headers.Add(key);
				}
			}
			records.Add(record);
			if (records.Count >= MaxRows)
			{
				table.Truncated = items.Count > MaxRows;
				break;
			}
		}
		table.Rows.Add(headers.ToArray());
		foreach (Dictionary<string, string> record in records)
		{
			table.Rows.Add(headers.Select(header => record.TryGetValue(header, out string value) ? value : "").ToArray());
		}
		return table;
	}

	private static List<object> FirstList(Dictionary<string, object> map, int depth)
	{
		if (depth > 3)
		{
			return null;
		}
		foreach (object value in map.Values)
		{
			if (value is List<object> list && list.Count > 0)
			{
				return list;
			}
		}
		foreach (object value in map.Values)
		{
			if (value is Dictionary<string, object> child)
			{
				List<object> found = FirstList(child, depth + 1);
				if (found != null)
				{
					return found;
				}
			}
		}
		return null;
	}

	private static void Flatten(Dictionary<string, object> obj, string prefix, Dictionary<string, string> record, int depth)
	{
		foreach (KeyValuePair<string, object> pair in obj)
		{
			string key = prefix.Length > 0 ? prefix + "." + pair.Key : pair.Key;
			if (pair.Value is Dictionary<string, object> child && depth < 3)
			{
				Flatten(child, key, record, depth + 1);
			}
			else if (pair.Value is List<object> list)
			{
				// "phones": ["050...", "055..."] -> phones, phones 2, ...
				int index = 0;
				foreach (object entry in list)
				{
					string name = index == 0 ? key : key + " " + (index + 1);
					if (entry is Dictionary<string, object> entryMap)
					{
						Flatten(entryMap, name, record, depth + 1);
					}
					else
					{
						record[name] = JsonText(entry);
					}
					index++;
					if (index >= 10)
					{
						break;
					}
				}
			}
			else
			{
				record[key] = JsonText(pair.Value);
			}
		}
	}

	private static string JsonText(object value)
	{
		if (value == null)
		{
			return "";
		}
		if (value is double number)
		{
			return NumberText(number);
		}
		if (value is bool flag)
		{
			return flag ? "true" : "false";
		}
		return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
	}

	/// <summary>Numbers as Excel shows them: whole numbers without decimals or exponent (phone numbers are stored as numbers).</summary>
	public static string NumberText(double value)
	{
		if (double.IsNaN(value) || double.IsInfinity(value))
		{
			return "";
		}
		if (Math.Abs(value) < 1e17 && Math.Abs(value - Math.Round(value)) < 1e-9)
		{
			return ((decimal)Math.Round(value)).ToString("0", CultureInfo.InvariantCulture);
		}
		return value.ToString("0.##########", CultureInfo.InvariantCulture);
	}

	private static class MiniJson
	{
		public static void SkipSpace(string text, ref int position)
		{
			while (position < text.Length && char.IsWhiteSpace(text[position]))
			{
				position++;
			}
		}

		public static object Parse(string text, ref int position)
		{
			SkipSpace(text, ref position);
			if (position >= text.Length)
			{
				throw new FormatException();
			}
			char character = text[position];
			if (character == '{')
			{
				position++;
				Dictionary<string, object> map = new Dictionary<string, object>(StringComparer.Ordinal);
				SkipSpace(text, ref position);
				if (position < text.Length && text[position] == '}')
				{
					position++;
					return map;
				}
				while (true)
				{
					SkipSpace(text, ref position);
					if (position >= text.Length || text[position] != '"')
					{
						throw new FormatException();
					}
					string key = ParseString(text, ref position);
					SkipSpace(text, ref position);
					if (position >= text.Length || text[position] != ':')
					{
						throw new FormatException();
					}
					position++;
					map[key] = Parse(text, ref position);
					SkipSpace(text, ref position);
					if (position < text.Length && text[position] == ',')
					{
						position++;
						continue;
					}
					if (position < text.Length && text[position] == '}')
					{
						position++;
						return map;
					}
					throw new FormatException();
				}
			}
			if (character == '[')
			{
				position++;
				List<object> list = new List<object>();
				SkipSpace(text, ref position);
				if (position < text.Length && text[position] == ']')
				{
					position++;
					return list;
				}
				while (true)
				{
					list.Add(Parse(text, ref position));
					SkipSpace(text, ref position);
					if (position < text.Length && text[position] == ',')
					{
						position++;
						continue;
					}
					if (position < text.Length && text[position] == ']')
					{
						position++;
						return list;
					}
					throw new FormatException();
				}
			}
			if (character == '"')
			{
				return ParseString(text, ref position);
			}
			if (Matches(text, position, "true"))
			{
				position += 4;
				return true;
			}
			if (Matches(text, position, "false"))
			{
				position += 5;
				return false;
			}
			if (Matches(text, position, "null"))
			{
				position += 4;
				return null;
			}
			int start = position;
			while (position < text.Length && "+-0123456789.eE".IndexOf(text[position]) >= 0)
			{
				position++;
			}
			string raw = text.Substring(start, position - start);
			if (raw.Length == 0)
			{
				throw new FormatException();
			}
			// Keep long digit strings exact (a phone written as a bare number).
			if (raw.All(char.IsDigit))
			{
				return raw;
			}
			return double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
		}

		private static bool Matches(string text, int position, string word)
		{
			return string.CompareOrdinal(text, position, word, 0, word.Length) == 0;
		}

		private static string ParseString(string text, ref int position)
		{
			position++;
			StringBuilder builder = new StringBuilder();
			while (position < text.Length)
			{
				char character = text[position++];
				if (character == '"')
				{
					return builder.ToString();
				}
				if (character != '\\')
				{
					builder.Append(character);
					continue;
				}
				if (position >= text.Length)
				{
					break;
				}
				char escape = text[position++];
				switch (escape)
				{
				case 'n': builder.Append('\n'); break;
				case 'r': builder.Append('\r'); break;
				case 't': builder.Append('\t'); break;
				case 'b': builder.Append('\b'); break;
				case 'f': builder.Append('\f'); break;
				case 'u':
					if (position + 4 > text.Length)
					{
						throw new FormatException();
					}
					builder.Append((char)Convert.ToInt32(text.Substring(position, 4), 16));
					position += 4;
					break;
				default: builder.Append(escape); break;
				}
			}
			throw new FormatException();
		}
	}

	// ----------------------------------------------------------------- HTML table ("xls" exported by web systems)

	private static ContactFileTable ReadHtmlTable(string html)
	{
		ContactFileTable table = new ContactFileTable { Kind = "html" };
		int position = 0;
		while (true)
		{
			int rowStart = html.IndexOf("<tr", position, StringComparison.OrdinalIgnoreCase);
			if (rowStart < 0)
			{
				break;
			}
			int rowEnd = html.IndexOf("</tr", rowStart, StringComparison.OrdinalIgnoreCase);
			if (rowEnd < 0)
			{
				rowEnd = html.Length;
			}
			string rowHtml = html.Substring(rowStart, rowEnd - rowStart);
			List<string> cells = new List<string>();
			int cellPosition = 0;
			while (true)
			{
				int td = IndexOfCell(rowHtml, cellPosition);
				if (td < 0)
				{
					break;
				}
				int open = rowHtml.IndexOf('>', td);
				if (open < 0)
				{
					break;
				}
				int next = IndexOfCell(rowHtml, open);
				int close = next < 0 ? rowHtml.Length : next;
				cells.Add(StripTags(rowHtml.Substring(open + 1, close - open - 1)));
				cellPosition = close;
			}
			if (cells.Any(cell => cell.Length > 0) && !AddRow(table, cells.ToArray()))
			{
				break;
			}
			position = rowEnd + 1;
		}
		return table;
	}

	private static int IndexOfCell(string html, int start)
	{
		int td = html.IndexOf("<td", start, StringComparison.OrdinalIgnoreCase);
		int th = html.IndexOf("<th", start, StringComparison.OrdinalIgnoreCase);
		if (th >= 0 && (th + 3 >= html.Length || !char.IsLetter(html[th + 3])) && (td < 0 || th < td))
		{
			return th;
		}
		return td;
	}

	private static string StripTags(string html)
	{
		StringBuilder builder = new StringBuilder();
		bool inTag = false;
		foreach (char character in html)
		{
			if (character == '<')
			{
				inTag = true;
			}
			else if (character == '>')
			{
				inTag = false;
			}
			else if (!inTag)
			{
				builder.Append(character);
			}
		}
		return System.Net.WebUtility.HtmlDecode(builder.ToString()).Trim();
	}

	// ----------------------------------------------------------------- XLSX (zip + XML)

	private static ContactFileTable ReadXlsx(byte[] bytes)
	{
		try
		{
			using MemoryStream memory = new MemoryStream(bytes, false);
			using ZipArchive zip = new ZipArchive(memory, ZipArchiveMode.Read);
			ZipArchiveEntry workbook = Entry(zip, "xl/workbook.xml");
			if (workbook == null)
			{
				if (Entry(zip, "content.xml") != null)
				{
					throw new ContactFileException("unsupported", "OpenDocument spreadsheets are not supported. Save the file as .xlsx or .csv and try again.");
				}
				throw new ContactFileException("unsupported", "This file type is not supported. Use Excel, CSV, text, vCard or JSON.");
			}
			string sheetPath = FirstSheetPath(zip, workbook);
			ZipArchiveEntry sheet = sheetPath == null ? null : Entry(zip, sheetPath);
			if (sheet == null)
			{
				sheet = zip.Entries.Where(entry => entry.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase) && entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
					.OrderBy(entry => entry.FullName.Length).ThenBy(entry => entry.FullName, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
			}
			if (sheet == null)
			{
				throw new ContactFileException("empty", "The Excel file has no sheets.");
			}
			List<string> shared = SharedStrings(zip);
			return ReadSheet(sheet, shared);
		}
		catch (ContactFileException)
		{
			throw;
		}
		catch (Exception exception) when (exception is InvalidDataException || exception is XmlException || exception is IOException)
		{
			throw new ContactFileException("damaged", "The Excel file could not be read. It may be damaged or password protected.");
		}
	}

	private static ZipArchiveEntry Entry(ZipArchive zip, string path)
	{
		string wanted = path.TrimStart('/');
		return zip.Entries.FirstOrDefault(entry => string.Equals(entry.FullName.Replace('\\', '/'), wanted, StringComparison.OrdinalIgnoreCase));
	}

	private static XmlReader OpenXml(ZipArchiveEntry entry)
	{
		XmlReaderSettings settings = new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			IgnoreComments = true,
			IgnoreProcessingInstructions = true
		};
		return XmlReader.Create(entry.Open(), settings);
	}

	private static string FirstSheetPath(ZipArchive zip, ZipArchiveEntry workbook)
	{
		string relationId = null;
		using (XmlReader reader = OpenXml(workbook))
		{
			while (reader.Read())
			{
				if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "sheet")
				{
					string state = reader.GetAttribute("state") ?? "";
					string id = null;
					if (reader.MoveToFirstAttribute())
					{
						do
						{
							if (reader.LocalName == "id")
							{
								id = reader.Value;
							}
						}
						while (reader.MoveToNextAttribute());
						reader.MoveToElement();
					}
					if (relationId == null || (state.Length == 0 && relationId.StartsWith("hidden:", StringComparison.Ordinal)))
					{
						relationId = state.Length > 0 ? "hidden:" + id : id;
					}
					if (state.Length == 0)
					{
						break;
					}
				}
			}
		}
		if (relationId == null)
		{
			return null;
		}
		if (relationId.StartsWith("hidden:", StringComparison.Ordinal))
		{
			relationId = relationId.Substring(7);
		}
		ZipArchiveEntry rels = Entry(zip, "xl/_rels/workbook.xml.rels");
		if (rels == null)
		{
			return null;
		}
		using XmlReader relReader = OpenXml(rels);
		while (relReader.Read())
		{
			if (relReader.NodeType == XmlNodeType.Element && relReader.LocalName == "Relationship" && relReader.GetAttribute("Id") == relationId)
			{
				string target = (relReader.GetAttribute("Target") ?? "").Replace('\\', '/');
				if (target.StartsWith("/", StringComparison.Ordinal))
				{
					return target.TrimStart('/');
				}
				return "xl/" + target;
			}
		}
		return null;
	}

	private static List<string> SharedStrings(ZipArchive zip)
	{
		List<string> strings = new List<string>();
		ZipArchiveEntry entry = Entry(zip, "xl/sharedStrings.xml");
		if (entry == null)
		{
			return strings;
		}
		using XmlReader reader = OpenXml(entry);
		StringBuilder current = null;
		int phoneticDepth = -1;
		bool advance = true;
		while (!advance || reader.Read())
		{
			advance = true;
			if (reader.NodeType == XmlNodeType.Element)
			{
				if (reader.LocalName == "si")
				{
					if (reader.IsEmptyElement)
					{
						strings.Add("");
					}
					else
					{
						current = new StringBuilder();
					}
				}
				else if (reader.LocalName == "rPh" && !reader.IsEmptyElement)
				{
					phoneticDepth = reader.Depth;
				}
				else if (reader.LocalName == "t" && current != null && phoneticDepth < 0 && !reader.IsEmptyElement)
				{
					current.Append(reader.ReadElementContentAsString());
					advance = false;
				}
			}
			else if (reader.NodeType == XmlNodeType.EndElement)
			{
				if (reader.LocalName == "rPh" && reader.Depth == phoneticDepth)
				{
					phoneticDepth = -1;
				}
				else if (reader.LocalName == "si" && current != null)
				{
					strings.Add(current.ToString());
					current = null;
				}
			}
		}
		return strings;
	}

	private static ContactFileTable ReadSheet(ZipArchiveEntry sheet, List<string> shared)
	{
		ContactFileTable table = new ContactFileTable { Kind = "xlsx" };
		using XmlReader reader = OpenXml(sheet);
		List<string> row = null;
		int rowNumber = 0;
		int nextColumn = 0;
		while (reader.Read())
		{
			if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "row")
			{
				int number;
				string attribute = reader.GetAttribute("r");
				number = int.TryParse(attribute, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : rowNumber + 1;
				row = new List<string>();
				nextColumn = 0;
				rowNumber = number;
				if (reader.IsEmptyElement)
				{
					row = null;
				}
			}
			else if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName == "row")
			{
				if (row != null && row.Any(cell => cell.Length > 0))
				{
					if (!AddRow(table, row.ToArray()))
					{
						break;
					}
				}
				row = null;
			}
			else if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "c" && row != null)
			{
				string reference = reader.GetAttribute("r");
				string type = reader.GetAttribute("t") ?? "n";
				int column = reference == null ? nextColumn : ColumnIndex(reference);
				if (column < 0)
				{
					column = nextColumn;
				}
				nextColumn = column + 1;
				string value = "";
				string inline = null;
				if (!reader.IsEmptyElement)
				{
					int depth = reader.Depth;
					while (reader.Read() && !(reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth))
					{
						if (reader.NodeType != XmlNodeType.Element)
						{
							continue;
						}
						if (reader.LocalName == "v")
						{
							value = reader.ReadElementContentAsString();
							if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth)
							{
								break;
							}
						}
						else if (reader.LocalName == "t" && !reader.IsEmptyElement)
						{
							inline = (inline ?? "") + reader.ReadElementContentAsString();
							if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth)
							{
								break;
							}
						}
					}
				}
				string text;
				switch (type)
				{
				case "s":
					text = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) && index >= 0 && index < shared.Count ? shared[index] : "";
					break;
				case "inlineStr":
					text = inline ?? value;
					break;
				case "b":
					text = value == "1" ? "TRUE" : "FALSE";
					break;
				case "str":
				case "e":
					text = value;
					break;
				default:
					text = double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? NumberText(number) : value;
					break;
				}
				if (column > 16383)
				{
					continue;
				}
				while (row.Count <= column)
				{
					row.Add("");
				}
				row[column] = (text ?? "").Trim();
			}
		}
		return table;
	}

	private static int ColumnIndex(string reference)
	{
		int column = 0;
		int letters = 0;
		foreach (char character in reference)
		{
			char upper = char.ToUpperInvariant(character);
			if (upper >= 'A' && upper <= 'Z')
			{
				column = column * 26 + (upper - 'A' + 1);
				letters++;
			}
			else
			{
				break;
			}
		}
		return letters == 0 ? -1 : column - 1;
	}

	// ----------------------------------------------------------------- XLS (OLE2 compound file + BIFF8)

	private static ContactFileTable ReadXls(byte[] bytes)
	{
		byte[] stream;
		try
		{
			stream = CompoundStream(bytes, "Workbook") ?? CompoundStream(bytes, "Book");
		}
		catch (Exception exception) when (!(exception is ContactFileException))
		{
			throw new ContactFileException("damaged", "The Excel file could not be read. It may be damaged or password protected.");
		}
		if (stream == null)
		{
			throw new ContactFileException("unsupported", "This file type is not supported. Use Excel, CSV, text, vCard or JSON.");
		}
		try
		{
			return ReadBiff(stream);
		}
		catch (ContactFileException)
		{
			throw;
		}
		catch (Exception)
		{
			throw new ContactFileException("damaged", "The Excel file could not be read. It may be damaged or password protected.");
		}
	}

	private static int I16(byte[] data, int offset)
	{
		return data[offset] | (data[offset + 1] << 8);
	}

	private static int I32(byte[] data, int offset)
	{
		return data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24);
	}

	/// <summary>One named stream of an OLE2 compound file (the container of old .xls files).</summary>
	private static byte[] CompoundStream(byte[] file, string wanted)
	{
		if (file.Length < 512)
		{
			return null;
		}
		int sectorShift = I16(file, 0x1E);
		int miniShift = I16(file, 0x20);
		if (sectorShift < 7 || sectorShift > 16 || miniShift < 2 || miniShift > sectorShift)
		{
			return null;
		}
		int sectorSize = 1 << sectorShift;
		int miniSize = 1 << miniShift;
		int fatSectors = I32(file, 0x2C);
		int directoryStart = I32(file, 0x30);
		int miniCutoff = I32(file, 0x38);
		int miniFatStart = I32(file, 0x3C);
		int miniFatCount = I32(file, 0x40);
		int difatStart = I32(file, 0x44);
		int difatCount = I32(file, 0x48);
		int maxSectors = (file.Length - 512) / sectorSize + 2;
		Func<int, int> sectorOffset = sector => 512 + sector * sectorSize;
		// FAT sector list from the header DIFAT (109 entries) and the DIFAT chain.
		List<int> fatList = new List<int>();
		for (int index = 0; index < 109 && fatList.Count < fatSectors; index++)
		{
			int sector = I32(file, 0x4C + index * 4);
			if (sector >= 0)
			{
				fatList.Add(sector);
			}
		}
		int difat = difatStart;
		for (int guard = 0; guard < difatCount && difat >= 0 && fatList.Count < fatSectors && guard < maxSectors; guard++)
		{
			int offset = sectorOffset(difat);
			if (offset + sectorSize > file.Length)
			{
				break;
			}
			int perSector = sectorSize / 4 - 1;
			for (int index = 0; index < perSector && fatList.Count < fatSectors; index++)
			{
				int sector = I32(file, offset + index * 4);
				if (sector >= 0)
				{
					fatList.Add(sector);
				}
			}
			difat = I32(file, offset + perSector * 4);
		}
		int perFat = sectorSize / 4;
		int[] fat = new int[fatList.Count * perFat];
		for (int index = 0; index < fatList.Count; index++)
		{
			int offset = sectorOffset(fatList[index]);
			for (int entry = 0; entry < perFat && offset + entry * 4 + 4 <= file.Length; entry++)
			{
				fat[index * perFat + entry] = I32(file, offset + entry * 4);
			}
		}
		Func<int, long, byte[]> readChain = (start, length) =>
		{
			using MemoryStream output = new MemoryStream();
			int sector = start;
			int guard = 0;
			while (sector >= 0 && sector < fat.Length && guard++ < maxSectors && (length < 0 || output.Length < length))
			{
				int offset = sectorOffset(sector);
				if (offset >= file.Length)
				{
					break;
				}
				output.Write(file, offset, Math.Min(sectorSize, file.Length - offset));
				sector = fat[sector];
			}
			byte[] data = output.ToArray();
			if (length >= 0 && data.Length > length)
			{
				Array.Resize(ref data, (int)length);
			}
			return data;
		};
		byte[] directory = readChain(directoryStart, -1);
		int rootStart = -1;
		long rootSize = 0;
		int foundStart = -1;
		long foundSize = -1;
		for (int offset = 0; offset + 128 <= directory.Length; offset += 128)
		{
			int nameLength = I16(directory, offset + 0x40);
			int type = directory[offset + 0x42];
			if (nameLength < 2 || nameLength > 64)
			{
				continue;
			}
			string name = Encoding.Unicode.GetString(directory, offset, nameLength - 2);
			int start = I32(directory, offset + 0x74);
			long size = (uint)I32(directory, offset + 0x78);
			if (type == 5)
			{
				rootStart = start;
				rootSize = size;
			}
			else if (type == 2 && string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase))
			{
				foundStart = start;
				foundSize = size;
			}
		}
		if (foundStart < 0 && foundSize < 0)
		{
			return null;
		}
		if (foundSize >= miniCutoff)
		{
			return readChain(foundStart, foundSize);
		}
		// Small stream: stored in the mini stream (inside the root entry's chain).
		byte[] miniStream = readChain(rootStart, rootSize);
		byte[] miniFatBytes = miniFatCount > 0 ? readChain(miniFatStart, -1) : new byte[0];
		int[] miniFat = new int[miniFatBytes.Length / 4];
		for (int index = 0; index < miniFat.Length; index++)
		{
			miniFat[index] = I32(miniFatBytes, index * 4);
		}
		using MemoryStream small = new MemoryStream();
		int mini = foundStart;
		int miniGuard = 0;
		while (mini >= 0 && mini < miniFat.Length && small.Length < foundSize && miniGuard++ < 1000000)
		{
			int offset = mini * miniSize;
			if (offset >= miniStream.Length)
			{
				break;
			}
			small.Write(miniStream, offset, Math.Min(miniSize, miniStream.Length - offset));
			mini = miniFat[mini];
		}
		byte[] result = small.ToArray();
		if (result.Length > foundSize)
		{
			Array.Resize(ref result, (int)foundSize);
		}
		return result;
	}

	private sealed class BiffRecord
	{
		public int Type;
		public int Offset;
		public int Length;
	}

	private static ContactFileTable ReadBiff(byte[] data)
	{
		List<BiffRecord> records = new List<BiffRecord>();
		int position = 0;
		while (position + 4 <= data.Length)
		{
			int type = I16(data, position);
			int length = I16(data, position + 2);
			if (position + 4 + length > data.Length)
			{
				break;
			}
			records.Add(new BiffRecord { Type = type, Offset = position + 4, Length = length });
			position += 4 + length;
		}
		if (records.Count == 0 || records[0].Type != 0x0809)
		{
			throw new ContactFileException("unsupported", "This Excel file is too old to read. Open it in Excel and save it as .xlsx.");
		}
		int version = records[0].Length >= 2 ? I16(data, records[0].Offset) : 0;
		if (version != 0x0600)
		{
			throw new ContactFileException("unsupported", "This Excel file is too old to read. Open it in Excel and save it as .xlsx.");
		}
		if (records.Any(record => record.Type == 0x002F))
		{
			throw new ContactFileException("protected", "This Excel file is password protected. Remove the password and try again.");
		}
		List<string> shared = new List<string>();
		int sheetOffset = -1;
		int hiddenOffset = -1;
		for (int index = 0; index < records.Count; index++)
		{
			BiffRecord record = records[index];
			if (record.Type == 0x0085 && sheetOffset < 0 && record.Length >= 6)
			{
				int visibility = data[record.Offset + 4];
				int kind = data[record.Offset + 5];
				if (kind == 0 && (visibility & 3) == 0)
				{
					sheetOffset = I32(data, record.Offset);
				}
				else if (kind == 0 && hiddenOffset < 0)
				{
					hiddenOffset = I32(data, record.Offset);
				}
			}
			else if (record.Type == 0x00FC)
			{
				List<BiffRecord> segments = new List<BiffRecord> { record };
				for (int next = index + 1; next < records.Count && records[next].Type == 0x003C; next++)
				{
					segments.Add(records[next]);
				}
				shared = ReadSst(data, segments);
			}
			else if (record.Type == 0x000A)
			{
				break;
			}
		}
		if (sheetOffset < 0)
		{
			sheetOffset = hiddenOffset;
		}
		if (sheetOffset < 0)
		{
			throw new ContactFileException("empty", "The Excel file has no sheets.");
		}
		ContactFileTable table = new ContactFileTable { Kind = "xls" };
		SortedDictionary<int, SortedDictionary<int, string>> cells = new SortedDictionary<int, SortedDictionary<int, string>>();
		Action<int, int, string> put = (row, column, value) =>
		{
			if (row < 0 || column < 0 || column > 255 || string.IsNullOrEmpty(value))
			{
				return;
			}
			if (!cells.TryGetValue(row, out SortedDictionary<int, string> line))
			{
				if (cells.Count >= MaxRows)
				{
					table.Truncated = true;
					return;
				}
				line = new SortedDictionary<int, string>();
				cells[row] = line;
			}
			line[column] = value.Trim();
		};
		int start = records.FindIndex(record => record.Offset - 4 == sheetOffset);
		if (start < 0)
		{
			throw new ContactFileException("damaged", "The Excel file could not be read. It may be damaged or password protected.");
		}
		int pendingRow = -1;
		int pendingColumn = -1;
		for (int index = start + 1; index < records.Count; index++)
		{
			BiffRecord record = records[index];
			int offset = record.Offset;
			if (record.Type == 0x000A)
			{
				break;
			}
			switch (record.Type)
			{
			case 0x00FD: // LABELSST
				if (record.Length >= 10)
				{
					int sst = I32(data, offset + 6);
					put(I16(data, offset), I16(data, offset + 2), sst >= 0 && sst < shared.Count ? shared[sst] : "");
				}
				break;
			case 0x0204: // LABEL
				if (record.Length >= 8)
				{
					int length = I16(data, offset + 6);
					int cursor = offset + 8;
					put(I16(data, offset), I16(data, offset + 2), ReadBiffChars(data, ref cursor, length, record.Offset + record.Length));
				}
				break;
			case 0x0203: // NUMBER
				if (record.Length >= 14)
				{
					put(I16(data, offset), I16(data, offset + 2), NumberText(BitConverter.ToDouble(data, offset + 6)));
				}
				break;
			case 0x027E: // RK
				if (record.Length >= 10)
				{
					put(I16(data, offset), I16(data, offset + 2), NumberText(RkValue(I32(data, offset + 6))));
				}
				break;
			case 0x00BD: // MULRK
				if (record.Length >= 6)
				{
					int row = I16(data, offset);
					int first = I16(data, offset + 2);
					int count = (record.Length - 6) / 6;
					for (int item = 0; item < count; item++)
					{
						put(row, first + item, NumberText(RkValue(I32(data, offset + 4 + item * 6 + 2))));
					}
				}
				break;
			case 0x0006: // FORMULA (cached result)
				if (record.Length >= 20)
				{
					int row = I16(data, offset);
					int column = I16(data, offset + 2);
					if (data[offset + 12] == 0xFF && data[offset + 13] == 0xFF)
					{
						int kind = data[offset + 6];
						if (kind == 0)
						{
							pendingRow = row;
							pendingColumn = column;
						}
						else if (kind == 1)
						{
							put(row, column, data[offset + 8] != 0 ? "TRUE" : "FALSE");
						}
					}
					else
					{
						put(row, column, NumberText(BitConverter.ToDouble(data, offset + 6)));
					}
				}
				break;
			case 0x0207: // STRING (text result of the formula before it)
				if (pendingRow >= 0 && record.Length >= 3)
				{
					int length = I16(data, offset);
					int cursor = offset + 2;
					put(pendingRow, pendingColumn, ReadBiffChars(data, ref cursor, length, record.Offset + record.Length));
				}
				pendingRow = -1;
				break;
			case 0x0205: // BOOLERR
				if (record.Length >= 8 && data[offset + 7] == 0)
				{
					put(I16(data, offset), I16(data, offset + 2), data[offset + 6] != 0 ? "TRUE" : "FALSE");
				}
				break;
			}
		}
		foreach (KeyValuePair<int, SortedDictionary<int, string>> line in cells)
		{
			int width = line.Value.Keys.Max() + 1;
			string[] row = new string[width];
			for (int column = 0; column < width; column++)
			{
				row[column] = line.Value.TryGetValue(column, out string value) ? value : "";
			}
			table.Rows.Add(row);
		}
		return table;
	}

	private static double RkValue(int rk)
	{
		double value;
		if ((rk & 2) != 0)
		{
			value = rk >> 2;
		}
		else
		{
			long bits = (long)(uint)(rk & unchecked((int)0xFFFFFFFC)) << 32;
			value = BitConverter.Int64BitsToDouble(bits);
		}
		return (rk & 1) != 0 ? value / 100 : value;
	}

	/// <summary>A BIFF8 string body (option byte then characters) that does not cross a CONTINUE record.</summary>
	private static string ReadBiffChars(byte[] data, ref int cursor, int length, int end)
	{
		if (cursor >= end)
		{
			return "";
		}
		int options = data[cursor++];
		bool wide = (options & 1) != 0;
		int richRuns = 0;
		int extended = 0;
		if ((options & 8) != 0)
		{
			richRuns = I16(data, cursor);
			cursor += 2;
		}
		if ((options & 4) != 0)
		{
			extended = I32(data, cursor);
			cursor += 4;
		}
		int bytes = wide ? length * 2 : length;
		bytes = Math.Min(bytes, Math.Max(0, end - cursor));
		string text = wide ? Encoding.Unicode.GetString(data, cursor, bytes & ~1) : Encoding.GetEncoding(28591).GetString(data, cursor, bytes);
		cursor += bytes + richRuns * 4 + extended;
		return text;
	}

	/// <summary>Shared strings, following strings that continue into CONTINUE records (each continuation restates the width flag).</summary>
	private static List<string> ReadSst(byte[] data, List<BiffRecord> segments)
	{
		List<string> strings = new List<string>();
		int segment = 0;
		int cursor = segments[0].Offset;
		int end = segments[0].Offset + segments[0].Length;
		Func<bool> nextSegment = () =>
		{
			segment++;
			if (segment >= segments.Count)
			{
				return false;
			}
			cursor = segments[segment].Offset;
			end = cursor + segments[segment].Length;
			return true;
		};
		Func<int, byte[]> take = count =>
		{
			byte[] result = new byte[count];
			int filled = 0;
			while (filled < count)
			{
				if (cursor >= end && !nextSegment())
				{
					throw new ContactFileException("damaged", "The Excel file could not be read. It may be damaged or password protected.");
				}
				int chunk = Math.Min(count - filled, end - cursor);
				Buffer.BlockCopy(data, cursor, result, filled, chunk);
				filled += chunk;
				cursor += chunk;
			}
			return result;
		};
		Action<int> skip = count =>
		{
			while (count > 0)
			{
				if (cursor >= end && !nextSegment())
				{
					return;
				}
				int chunk = Math.Min(count, end - cursor);
				cursor += chunk;
				count -= chunk;
			}
		};
		byte[] header = take(8);
		int unique = I32(header, 4);
		for (int index = 0; index < unique; index++)
		{
			if (cursor >= end && !nextSegment())
			{
				break;
			}
			byte[] head = take(3);
			int length = I16(head, 0);
			int options = head[2];
			bool wide = (options & 1) != 0;
			int richRuns = 0;
			int extended = 0;
			if ((options & 8) != 0)
			{
				richRuns = I16(take(2), 0);
			}
			if ((options & 4) != 0)
			{
				extended = I32(take(4), 0);
			}
			StringBuilder builder = new StringBuilder(length);
			int remaining = length;
			while (remaining > 0)
			{
				if (cursor >= end)
				{
					if (!nextSegment())
					{
						break;
					}
					// A string split over a CONTINUE record restates its width in the first byte.
					wide = (data[cursor++] & 1) != 0;
				}
				int available = end - cursor;
				int chars = Math.Min(remaining, wide ? available / 2 : available);
				if (chars <= 0)
				{
					cursor = end;
					continue;
				}
				builder.Append(wide ? Encoding.Unicode.GetString(data, cursor, chars * 2) : Encoding.GetEncoding(28591).GetString(data, cursor, chars));
				cursor += wide ? chars * 2 : chars;
				remaining -= chars;
			}
			strings.Add(builder.ToString());
			skip(richRuns * 4 + extended);
		}
		return strings;
	}
}
