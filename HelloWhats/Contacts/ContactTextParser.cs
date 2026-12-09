using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HelloWhats.Contacts;

public sealed class ParsedContact
{
	public string Number { get; set; } = "";

	public string Name { get; set; } = "";

	public string Key { get; set; } = "";
}

public sealed class ContactParseResult
{
	public List<ParsedContact> Contacts { get; } = new List<ParsedContact>();

	public int Invalid { get; set; }

	public int Duplicates { get; set; }
}

public static class ContactTextParser
{
	public static ContactParseResult Parse(string text, IEnumerable<string> existingNumbers = null, int maxRows = 50000)
	{
		ContactParseResult result = new ContactParseResult();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (existingNumbers != null)
		{
			foreach (string existing in existingNumbers)
			{
				string key = NormalizeKey(existing);
				if (key.Length > 0)
				{
					seen.Add(key);
				}
			}
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			return result;
		}
		string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
		foreach (string rawLine in normalized.Split('\n'))
		{
			if (result.Contacts.Count >= maxRows)
			{
				break;
			}
			string line = (rawLine ?? "").Trim();
			if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
			{
				continue;
			}
			string numberPart;
			string namePart = "";
			int tab = line.IndexOf('\t');
			if (tab >= 0)
			{
				numberPart = line.Substring(0, tab);
				namePart = line.Substring(tab + 1);
			}
			else
			{
				int separator = line.IndexOfAny(new[] { ',', ';' });
				if (separator >= 0)
				{
					numberPart = line.Substring(0, separator);
					namePart = line.Substring(separator + 1);
				}
				else
				{
					int letter = IndexOfLetter(line);
					if (letter > 0)
					{
						numberPart = line.Substring(0, letter);
						namePart = line.Substring(letter);
					}
					else
					{
						numberPart = line;
					}
				}
			}
			string number = NormalizeNumber(numberPart);
			if (number.Length == 0)
			{
				result.Invalid++;
				continue;
			}
			string key = NormalizeKey(number);
			if (key.Length == 0 || !seen.Add(key))
			{
				result.Duplicates++;
				continue;
			}
			result.Contacts.Add(new ParsedContact
			{
				Number = number,
				Name = CleanName(namePart),
				Key = key
			});
		}
		return result;
	}

	public static string NormalizeNumber(string value)
	{
		string input = (value ?? "").Trim();
		if (input.Length == 0)
		{
			return "";
		}
		bool plus = input.StartsWith("+", StringComparison.Ordinal);
		string digits = new string(input.Where(char.IsDigit).ToArray());
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		if (digits.Length < 6 || digits.Length > 20)
		{
			return "";
		}
		return plus ? "+" + digits : digits;
	}

	public static string NormalizeKey(string value)
	{
		string digits = new string((value ?? "").Where(char.IsDigit).ToArray());
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		return digits;
	}

	private static int IndexOfLetter(string value)
	{
		for (int index = 0; index < value.Length; index++)
		{
			if (char.IsLetter(value[index]))
			{
				return index;
			}
		}
		return -1;
	}

	private static string CleanName(string value)
	{
		string name = (value ?? "").Trim();
		if (name.Length == 0)
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(name.Length);
		bool space = false;
		foreach (char character in name)
		{
			if (char.IsWhiteSpace(character))
			{
				space = builder.Length > 0;
				continue;
			}
			if (space)
			{
				builder.Append(' ');
				space = false;
			}
			builder.Append(character);
		}
		string cleaned = builder.ToString();
		return cleaned.Length > 120 ? cleaned.Substring(0, 120) : cleaned;
	}
}
