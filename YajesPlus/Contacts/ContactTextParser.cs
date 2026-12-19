using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace YajesPlus.Contacts;

public sealed class ParsedContact
{
	/// <summary>International digits without a plus, for example 966501234567.</summary>
	public string Number { get; set; } = "";

	public string Name { get; set; } = "";

	public string Key { get; set; } = "";
}

public sealed class ContactParseResult
{
	public List<ParsedContact> Contacts { get; } = new List<ParsedContact>();

	/// <summary>Pieces that look like a phone number but are not one (too short, too long, wrong country length).</summary>
	public int Invalid { get; set; }

	/// <summary>Numbers repeated inside the pasted text.</summary>
	public int Duplicates { get; set; }

	/// <summary>Numbers that are already in the list being added to.</summary>
	public int Existing { get; set; }

	/// <summary>Numbers left out because the list is full.</summary>
	public int OverLimit { get; set; }
}

/// <summary>
/// Reads phone numbers (and the names written next to them) out of any pasted text: one per line or many per line,
/// separated by commas, semicolons, tabs, pipes, slashes or spaces, copied from Excel, WhatsApp, a CSV file or a
/// message. Local Saudi formats (05x, 5x, 9665x, 009665x, +966, +966 0) and Arabic-Indic digits are understood.
/// </summary>
public static class ContactTextParser
{
	private const int MaxNameLength = 120;

	private static readonly char[] CellSeparators = { '\t', ',', ';', '|', '\u060C', '\u061B' };

	private static readonly HashSet<string> LabelWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"tel", "tel.", "phone", "mobile", "mob", "mob.", "cell", "whatsapp", "wa", "number", "no", "no.", "name", "contact",
		"جوال", "الجوال", "رقم", "الرقم", "هاتف", "الهاتف", "موبايل", "واتساب", "واتس", "الاسم", "اسم", "تلفون", "تليفون", "ت", "ج", "you", "أنت"
	};

	private sealed class DigitRun
	{
		public int Start;
		public int End;
		public string Digits = "";
		public bool Plus;
		public bool HardGapBefore;
	}

	private sealed class Found
	{
		public int Start;
		public int End;
		public string Number = "";
	}

	public static ContactParseResult Parse(string text, IEnumerable<string> existingNumbers = null, int maxRows = 50000)
	{
		return Parse(text, existingNumbers, maxRows, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	public static ContactParseResult Parse(string text, IEnumerable<string> existingNumbers, int maxRows, string countryCode, bool autoPrefix)
	{
		ContactParseResult result = new ContactParseResult();
		HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
		if (existingNumbers != null)
		{
			foreach (string number in existingNumbers)
			{
				string key = PhoneNormalizer.Normalize(number ?? "", countryCode, autoPrefix);
				existing.Add(key.Length > 0 ? key : NormalizeKey(number));
			}
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			return result;
		}
		Dictionary<string, ParsedContact> seen = new Dictionary<string, ParsedContact>(StringComparer.Ordinal);
		string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\u2028', '\n').Replace('\u2029', '\n');
		foreach (string rawLine in normalized.Split('\n'))
		{
			string line = CleanLine(rawLine);
			if (line.Length == 0)
			{
				continue;
			}
			int invalidInLine;
			List<Found> found = FindNumbers(line, countryCode, autoPrefix, out invalidInLine);
			result.Invalid += invalidInLine;
			if (found.Count == 0)
			{
				continue;
			}
			List<string> names = NamesFor(line, found);
			for (int index = 0; index < found.Count; index++)
			{
				string number = found[index].Number;
				string name = names[index];
				if (existing.Contains(number))
				{
					result.Existing++;
					continue;
				}
				ParsedContact earlier;
				if (seen.TryGetValue(number, out earlier))
				{
					result.Duplicates++;
					if (earlier.Name.Length == 0 && name.Length > 0)
					{
						earlier.Name = name;
					}
					continue;
				}
				if (result.Contacts.Count >= maxRows)
				{
					result.OverLimit++;
					continue;
				}
				ParsedContact contact = new ParsedContact { Number = number, Name = name, Key = number };
				seen[number] = contact;
				result.Contacts.Add(contact);
			}
		}
		return result;
	}

	/// <summary>International digits for one written number, keeping a leading plus when it was written ("" when invalid).</summary>
	public static string NormalizeNumber(string value)
	{
		return PhoneRules.NormalizeNumber(value);
	}

	/// <summary>Digits used to compare two numbers (00 prefix removed, any digit script).</summary>
	public static string NormalizeKey(string value)
	{
		string digits = PhoneNormalizer.Digits(value);
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		return digits;
	}

	private static string CleanLine(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char character in value)
		{
			if (PhoneNormalizer.IsFormatMark(character))
			{
				continue;
			}
			builder.Append(character == '\u00A0' || character == '\u202F' || character == '\u2007' ? ' ' : character);
		}
		return builder.ToString().Trim();
	}

	/// <summary>Finds every phone number in one line, joining digit groups written with spaces, dashes, dots or brackets.</summary>
	private static List<Found> FindNumbers(string line, string countryCode, bool autoPrefix, out int invalid)
	{
		invalid = 0;
		List<DigitRun> runs = new List<DigitRun>();
		int position = 0;
		bool hardSinceLast = true;
		bool plusPending = false;
		while (position < line.Length)
		{
			char character = line[position];
			if (PhoneNormalizer.AsciiDigit(character) != '\0')
			{
				int start = position;
				StringBuilder digits = new StringBuilder();
				while (position < line.Length && PhoneNormalizer.AsciiDigit(line[position]) != '\0')
				{
					digits.Append(PhoneNormalizer.AsciiDigit(line[position]));
					position++;
				}
				runs.Add(new DigitRun { Start = start, End = position, Digits = digits.ToString(), Plus = plusPending, HardGapBefore = hardSinceLast || plusPending });
				hardSinceLast = false;
				plusPending = false;
				continue;
			}
			if (character == '+' || character == '\uFF0B')
			{
				plusPending = true;
			}
			else if (character == ' ' || character == '-' || character == '.' || character == '(' || character == ')' || character == '\u2010' || character == '\u2011' || character == '\u2012' || character == '\u2013')
			{
				// Soft gap: digit groups on either side may belong to one number.
			}
			else
			{
				hardSinceLast = true;
				plusPending = false;
			}
			position++;
		}
		List<Found> found = new List<Found>();
		bool[] used = new bool[runs.Count];
		int index = 0;
		while (index < runs.Count)
		{
			int best = -1;
			string bestNumber = "";
			StringBuilder joined = new StringBuilder();
			for (int last = index; last < runs.Count && last < index + 6; last++)
			{
				if (last > index && (runs[last].HardGapBefore || runs[last].Plus))
				{
					break;
				}
				joined.Append(runs[last].Digits);
				if (joined.Length > PhoneNormalizer.MaxDigits + 3)
				{
					break;
				}
				if (best >= 0 && runs[last].Digits.Length > 4)
				{
					break;
				}
				string number = PhoneNormalizer.Normalize(joined.ToString(), runs[index].Plus, countryCode, autoPrefix);
				if (number.Length == 0)
				{
					continue;
				}
				best = last;
				bestNumber = number;
				if (PhoneNormalizer.HasFixedLength(number))
				{
					break;
				}
			}
			if (best < 0)
			{
				index++;
				continue;
			}
			found.Add(new Found { Start = runs[index].Start, End = runs[best].End, Number = bestNumber });
			for (int mark = index; mark <= best; mark++)
			{
				used[mark] = true;
			}
			index = best + 1;
		}
		// Anything left that is long enough to be meant as a phone number is reported as not valid.
		int leftover = 0;
		for (int run = 0; run < runs.Count; run++)
		{
			if (used[run])
			{
				if (leftover >= 7)
				{
					invalid++;
				}
				leftover = 0;
				continue;
			}
			if (runs[run].HardGapBefore || runs[run].Plus)
			{
				if (leftover >= 7)
				{
					invalid++;
				}
				leftover = 0;
			}
			leftover += runs[run].Digits.Length;
		}
		if (leftover >= 7)
		{
			invalid++;
		}
		// Make the first found number's span include a "+" written right before it.
		foreach (Found item in found)
		{
			int before = item.Start - 1;
			while (before >= 0 && line[before] == ' ')
			{
				before--;
			}
			if (before >= 0 && (line[before] == '+' || line[before] == '\uFF0B'))
			{
				item.Start = before;
			}
			if (item.Start > 0 && line[item.Start - 1] == '(')
			{
				item.Start--;
			}
		}
		return found;
	}

	/// <summary>The name written next to each number: the cell or text before it, or after it when nothing is before.</summary>
	private static List<string> NamesFor(string line, List<Found> found)
	{
		List<string> names = new List<string>();
		if (found.Count == 1)
		{
			string rest = line.Substring(0, found[0].Start) + "\t" + line.Substring(found[0].End);
			string name = "";
			if (line.IndexOfAny(CellSeparators) >= 0)
			{
				foreach (string cell in rest.Split(CellSeparators))
				{
					name = CleanName(cell);
					if (name.Length > 0)
					{
						break;
					}
				}
			}
			else
			{
				name = CleanName(line.Substring(0, found[0].Start));
				if (name.Length == 0)
				{
					name = CleanName(line.Substring(found[0].End));
				}
			}
			names.Add(name);
			return names;
		}
		List<string> segments = new List<string>();
		int cursor = 0;
		foreach (Found item in found)
		{
			segments.Add(line.Substring(cursor, Math.Max(0, item.Start - cursor)));
			cursor = item.End;
		}
		segments.Add(cursor < line.Length ? line.Substring(cursor) : "");
		bool namesBefore = CleanName(segments[0]).Length > 0;
		for (int index = 0; index < found.Count; index++)
		{
			names.Add(CleanName(namesBefore ? segments[index] : segments[index + 1]));
		}
		return names;
	}

	private static string CleanName(string value)
	{
		if (string.IsNullOrEmpty(value) || !value.Any(char.IsLetter))
		{
			return "";
		}
		List<string> words = new List<string>();
		foreach (string raw in value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
		{
			string word = raw.Trim(TrimCharacters);
			if (word.Any(char.IsLetter) && !LooksLikeAddress(word))
			{
				words.Add(word);
			}
		}
		while (words.Count > 0 && LabelWords.Contains(words[0]))
		{
			words.RemoveAt(0);
		}
		while (words.Count > 0 && LabelWords.Contains(words[words.Count - 1]))
		{
			words.RemoveAt(words.Count - 1);
		}
		string name = string.Join(" ", words);
		return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength).Trim() : name;
	}

	/// <summary>Links, domains and email addresses written next to a number are not part of the name.</summary>
	private static bool LooksLikeAddress(string word)
	{
		return word.Contains("://") || word.Contains('@') || word.Contains('=') || word[0] == '?' || WebAddress.IsMatch(word);
	}

	private static readonly Regex WebAddress = new Regex("^(www\\.)?[a-z0-9-]+(\\.[a-z0-9-]+)*\\.[a-z]{2,6}([/?].*)?$", RegexOptions.CultureInvariant);

	private static readonly char[] TrimCharacters = " \t,;:|-_*•·/\\\"'()[]{}<>\u060C\u061B=#~.\u2013\u2014".ToCharArray();
}
