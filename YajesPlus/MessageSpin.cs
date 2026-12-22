using System;
using System.Collections.Generic;
using System.Text;

namespace YajesPlus;

/// <summary>
/// Spintax and WhatsApp button values. Pure text logic with no app dependencies, so tools/tests/composer can
/// test it on its own. Mirrored rule for rule in WebUI/message-variables.js (spin, countVariations,
/// validatePhone, validateUrl).
///
/// Spintax: {مساء الخير|مساء النور|أهلاً} picks one option per recipient. Groups can be nested
/// ({Hi|Hello} {there|{dear|my} friend}) and an option can be empty ({!|}). Braces with no | inside
/// stay as written, so {{column}} markers and ordinary braces are never touched. A [token] inside a group is
/// kept whole, so {Hi [NAME|friend]|Hello} splits into two options, not three.
/// </summary>
public static class MessageSpin
{
	private const int MaxDepth = 12;

	private abstract class Node
	{
	}

	private sealed class Literal : Node
	{
		public string Text;
	}

	private sealed class Choice : Node
	{
		public List<List<Node>> Options = new List<List<Node>>();
	}

	/// <summary>True when the text has at least one {a|b} group.</summary>
	public static bool HasSpintax(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0 || text.IndexOf('|') < 0)
		{
			return false;
		}
		return ContainsChoice(Parse(text));
	}

	/// <summary>Picks one option of every {a|b} group, nested groups included.</summary>
	public static string Spin(string text, Random random)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0 || text.IndexOf('|') < 0)
		{
			return text ?? "";
		}
		Random rng = random ?? new Random();
		StringBuilder output = new StringBuilder(text.Length);
		Render(Parse(text), rng, output);
		return output.ToString();
	}

	/// <summary>How many different texts the spintax can produce (capped at long.MaxValue / 2).</summary>
	public static long CountVariations(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
		{
			return 1;
		}
		return Count(Parse(text));
	}

	private static List<Node> Parse(string text)
	{
		int index = 0;
		return ParseSequence(text, ref index, 0, inGroup: false);
	}

	// Reads until the end of the text, or (inside a group) until a | or } that belongs to this group.
	private static List<Node> ParseSequence(string text, ref int index, int depth, bool inGroup)
	{
		List<Node> nodes = new List<Node>();
		StringBuilder literal = new StringBuilder();
		void Flush()
		{
			if (literal.Length > 0)
			{
				nodes.Add(new Literal { Text = literal.ToString() });
				literal.Clear();
			}
		}
		while (index < text.Length)
		{
			char c = text[index];
			if (inGroup && (c == '|' || c == '}'))
			{
				break;
			}
			if (c == '[')
			{
				int close = TokenEnd(text, index);
				if (close > index)
				{
					literal.Append(text, index, close - index + 1);
					index = close + 1;
					continue;
				}
			}
			if (c == '{' && depth < MaxDepth)
			{
				int start = index;
				int probe = index + 1;
				Choice choice = new Choice();
				bool closed = false;
				while (true)
				{
					List<Node> option = ParseSequence(text, ref probe, depth + 1, inGroup: true);
					choice.Options.Add(option);
					if (probe >= text.Length)
					{
						break;
					}
					if (text[probe] == '|')
					{
						probe++;
						continue;
					}
					// text[probe] == '}'
					probe++;
					closed = true;
					break;
				}
				if (!closed)
				{
					// No matching }: the { is ordinary text.
					literal.Append('{');
					index = start + 1;
					continue;
				}
				Flush();
				if (choice.Options.Count == 1)
				{
					// {x} with no | is not spintax: keep the braces, but still spin what is inside.
					nodes.Add(new Literal { Text = "{" });
					nodes.AddRange(choice.Options[0]);
					nodes.Add(new Literal { Text = "}" });
				}
				else
				{
					nodes.Add(choice);
				}
				index = probe;
				continue;
			}
			literal.Append(c);
			index++;
		}
		Flush();
		return nodes;
	}

	// A [token] is at most 40 characters on one line with no brackets inside (same as MessageVariables).
	private static int TokenEnd(string text, int open)
	{
		int limit = Math.Min(text.Length, open + 42);
		for (int i = open + 1; i < limit; i++)
		{
			char c = text[i];
			if (c == ']')
			{
				return i - open - 1 >= 1 ? i : -1;
			}
			if (c == '[' || c == '\r' || c == '\n')
			{
				return -1;
			}
		}
		return -1;
	}

	private static void Render(List<Node> nodes, Random rng, StringBuilder output)
	{
		foreach (Node node in nodes)
		{
			if (node is Literal literal)
			{
				output.Append(literal.Text);
			}
			else if (node is Choice choice)
			{
				int pick;
				lock (rng)
				{
					pick = rng.Next(choice.Options.Count);
				}
				Render(choice.Options[pick], rng, output);
			}
		}
	}

	private static long Count(List<Node> nodes)
	{
		const long cap = long.MaxValue / 2;
		long total = 1;
		foreach (Node node in nodes)
		{
			if (node is Choice choice)
			{
				long sum = 0;
				foreach (List<Node> option in choice.Options)
				{
					sum = Math.Min(cap, sum + Count(option));
				}
				total = sum == 0 ? total : (total > cap / sum ? cap : total * sum);
			}
		}
		return total;
	}

	private static bool ContainsChoice(List<Node> nodes)
	{
		foreach (Node node in nodes)
		{
			if (node is Choice)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Cleans a call-button number: Arabic digits become Latin, spaces, dashes, dots and brackets go, a leading
	/// 00 or tel: becomes +. Only digits and one leading + are allowed; 7 to 15 digits (E.164).
	/// Returns the cleaned number, or "" with error set to empty / chars / short / long.
	/// </summary>
	public static string CleanButtonPhone(string value, out string error)
	{
		error = "";
		string text = LatinDigits((value ?? "").Trim());
		if (text.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(4);
		}
		StringBuilder kept = new StringBuilder();
		foreach (char c in text)
		{
			if (c == ' ' || c == '-' || c == '.' || c == '(' || c == ')' || c == '\u00a0' || c == '\u200e' || c == '\u200f' || c == '\t')
			{
				continue;
			}
			kept.Append(c);
		}
		string cleaned = kept.ToString();
		if (cleaned.Length == 0)
		{
			error = "empty";
			return "";
		}
		bool plus = cleaned[0] == '+';
		string digits = plus ? cleaned.Substring(1) : cleaned;
		if (!plus && digits.StartsWith("00", StringComparison.Ordinal))
		{
			plus = true;
			digits = digits.Substring(2);
		}
		foreach (char c in digits)
		{
			if (c < '0' || c > '9')
			{
				error = "chars";
				return "";
			}
		}
		if (digits.Length < 7)
		{
			error = "short";
			return "";
		}
		if (digits.Length > 15)
		{
			error = "long";
			return "";
		}
		return (plus ? "+" : "") + digits;
	}

	/// <summary>
	/// Checks a link-button address. A bare domain (example.com/offer) gets https:// in front. Only http and
	/// https with a real host name are accepted; no spaces. Returns the address, or "" with error = empty / url.
	/// </summary>
	public static string CleanButtonUrl(string value, out string error)
	{
		error = "";
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			error = "empty";
			return "";
		}
		foreach (char c in text)
		{
			if (char.IsWhiteSpace(c))
			{
				error = "url";
				return "";
			}
		}
		if (text.IndexOf("://", StringComparison.Ordinal) < 0)
		{
			text = "https://" + text;
		}
		if (!Uri.TryCreate(text, UriKind.Absolute, out Uri uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
		{
			error = "url";
			return "";
		}
		string host = uri.Host ?? "";
		int dot = host.LastIndexOf('.');
		if (dot <= 0 || dot >= host.Length - 2 || host.StartsWith("-", StringComparison.Ordinal))
		{
			error = "url";
			return "";
		}
		return text;
	}

	public static string LatinDigits(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text ?? "";
		}
		StringBuilder output = new StringBuilder(text.Length);
		foreach (char c in text)
		{
			if (c >= '\u0660' && c <= '\u0669')
			{
				output.Append((char)('0' + (c - '\u0660')));
			}
			else if (c >= '\u06f0' && c <= '\u06f9')
			{
				output.Append((char)('0' + (c - '\u06f0')));
			}
			else if (c == '\uff0b')
			{
				output.Append('+');
			}
			else
			{
				output.Append(c);
			}
		}
		return output.ToString();
	}

	/// <summary>A stable seed for one recipient of one campaign, so the same text can be produced again.</summary>
	public static int SeedFor(string campaignId, string number)
	{
		unchecked
		{
			int hash = (int)2166136261;
			foreach (char c in (campaignId ?? "") + "\u0001" + (number ?? ""))
			{
				hash = (hash ^ c) * 16777619;
			}
			return hash & 0x7fffffff;
		}
	}
}
