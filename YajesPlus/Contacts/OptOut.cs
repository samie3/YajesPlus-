using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace YajesPlus.Contacts;

// 1.0.28 (compliance): customers who asked to stop getting messages. Pure logic, no storage, no WhatsApp, no UI, so it is
// unit tested in CI (tools/tests/opt-out):
//   * OptOutKeywords: is an incoming WhatsApp reply a request to stop (STOP, UNSUBSCRIBE, إلغاء, إيقاف, توقف, لا ترسل)?
//   * OptOutKeys: one key per person ("966501234567" for any way the number is written, "lid:<digits>" for a WhatsApp
//     linked id), so 05.., +966.., 9665..@c.us and the list all mean the same person.
//   * SendExclusions: the block list (BlockList.txt) and the opt-out list together; every send path asks it.
//   * OptOutLine: the "للإيقاف أرسل: إلغاء" / "To stop these messages, reply STOP" line added to campaign messages.

/// <summary>Finds a request to stop in an incoming message. Conservative on purpose: the message must be short and made
/// only of a stop keyword plus polite filler ("please", "me", "الاشتراك", "الرسائل", "لو سمحت"...). "الغاء الطلب" (cancel
/// the order), "don't stop", "stop by our shop" and any normal sentence never match.</summary>
public static class OptOutKeywords
{
	/// <summary>The keywords, as shown to the user (Settings, the template line).</summary>
	public static readonly string[] Shown = { "STOP", "UNSUBSCRIBE", "إلغاء", "إيقاف", "توقف", "لا ترسل" };

	/// <summary>Longest message (after normalising) that can still be a request to stop.</summary>
	public const int MaxLength = 80;

	/// <summary>Most words a request to stop can have ("please stop sending me these messages" = 6).</summary>
	public const int MaxWords = 8;

	// Single words that ask to stop (normalised: lower case, Arabic letters folded, no diacritics).
	private static readonly Dictionary<string, string> Keywords = Folded(new Dictionary<string, string>(StringComparer.Ordinal)
	{
		{ "stop", "STOP" },
		{ "unsubscribe", "UNSUBSCRIBE" },
		{ "unsub", "UNSUBSCRIBE" },
		{ "الغاء", "إلغاء" },
		{ "ايقاف", "إيقاف" },
		{ "توقف", "توقف" },
		{ "توقفو", "توقف" },
		{ "توقفوا", "توقف" },
		{ "لاترسل", "لا ترسل" },
		{ "لاترسلو", "لا ترسل" },
		{ "لاترسلوا", "لا ترسل" }
	});

	// "لا" + one of these is the two-word keyword "لا ترسل" (don't send). "لا" alone is "no" and never matches.
	private static readonly HashSet<string> SendVerbs = Folded(new[] { "ترسل", "ترسلو", "ترسلوا", "ترسلي", "ترسلون", "تراسلني", "تراسلوني" });

	// Words that may stand next to a keyword without changing its meaning. Anything else (an order, a product, a
	// question) means the customer is talking about something else, so the message is not a request to stop.
	private static readonly HashSet<string> Filler = Folded(new[]
	{
		"please", "pls", "plz", "me", "now", "thanks", "thank", "you", "thx", "ok", "okay", "it", "all", "these", "this", "the",
		"my", "from", "list", "messages", "message", "msgs", "msg", "sms", "texts", "text", "sending", "subscription", "number",
		"الاشتراك", "اشتراك", "الرسائل", "رسائل", "الرساله", "رساله", "الارسال", "ارسال", "لي", "لنا", "عن", "من", "فضلك", "فضلكم",
		"لو", "سمحت", "سمحتو", "سمحتوا", "رجاء", "رجاءا", "شكرا", "ارجو", "الرقم", "رقمي", "هذا", "هذه", "القائمه", "ارسل", "يا",
		"الحين", "الان", "اخي", "تكفى", "تكفون", "خلاص"
	});

	// The word lists are written as people type them; they are compared after the same folding as the messages.
	private static HashSet<string> Folded(IEnumerable<string> words) => new HashSet<string>(words.Select(Normalize), StringComparer.Ordinal);

	private static Dictionary<string, string> Folded(Dictionary<string, string> words)
	{
		Dictionary<string, string> folded = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, string> pair in words)
		{
			folded[Normalize(pair.Key)] = pair.Value;
		}
		return folded;
	}

	/// <summary>The keyword the message asks with (as in <see cref="Shown"/>), or null when it is not a request to stop.</summary>
	public static string Match(string message)
	{
		string text = Normalize(message);
		if (text.Length == 0 || text.Length > MaxLength)
		{
			return null;
		}
		List<string> words = Words(text);
		if (words.Count == 0 || words.Count > MaxWords)
		{
			return null;
		}
		string found = null;
		for (int i = 0; i < words.Count; i++)
		{
			string word = words[i];
			if (Keywords.TryGetValue(word, out string keyword))
			{
				found = found ?? keyword;
				continue;
			}
			if (word == "لا" && i + 1 < words.Count && SendVerbs.Contains(words[i + 1]))
			{
				found = found ?? "لا ترسل";
				i++;
				continue;
			}
			if (Filler.Contains(word))
			{
				continue;
			}
			return null;
		}
		return found;
	}

	public static bool IsOptOut(string message) => Match(message) != null;

	/// <summary>True when the text names a stop keyword anywhere (used to check a custom stop line).</summary>
	public static bool Mentions(string text)
	{
		List<string> words = Words(Normalize(text));
		for (int i = 0; i < words.Count; i++)
		{
			if (Keywords.ContainsKey(words[i]) || (words[i] == "لا" && i + 1 < words.Count && SendVerbs.Contains(words[i + 1])))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Lower case, Arabic-Indic digits to ASCII, diacritics / tatweel / direction marks removed, alef, yaa,
	/// taa marbuta and hamza forms folded, spaces collapsed.</summary>
	public static string Normalize(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		bool space = false;
		foreach (char raw in value)
		{
			char c = raw;
			if (PhoneNormalizer.IsFormatMark(c) || c == '\u0640' || (c >= '\u064B' && c <= '\u065F') || c == '\u0670' || (c >= '\u06D6' && c <= '\u06ED'))
			{
				continue;
			}
			switch (c)
			{
			case '\u0623':
			case '\u0625':
			case '\u0622':
			case '\u0671':
				c = '\u0627';
				break;
			case '\u0649':
			case '\u06CC':
			case '\u0626':
				c = '\u064A';
				break;
			case '\u0629':
				c = '\u0647';
				break;
			case '\u0624':
				c = '\u0648';
				break;
			case '\u06A9':
				c = '\u0643';
				break;
			}
			if (char.IsDigit(c))
			{
				char ascii = PhoneNormalizer.AsciiDigit(c);
				c = ascii == '\0' ? c : ascii;
			}
			if (char.IsWhiteSpace(c))
			{
				space = builder.Length > 0;
				continue;
			}
			if (space)
			{
				builder.Append(' ');
				space = false;
			}
			builder.Append(char.ToLowerInvariant(c));
		}
		return builder.ToString();
	}

	/// <summary>Letter / digit runs of normalised text (punctuation, emoji and symbols split words and are dropped).</summary>
	public static List<string> Words(string normalized)
	{
		List<string> words = new List<string>();
		StringBuilder word = new StringBuilder();
		foreach (char c in normalized ?? "")
		{
			if (char.IsLetterOrDigit(c))
			{
				word.Append(c);
			}
			else if (word.Length > 0)
			{
				words.Add(word.ToString());
				word.Clear();
			}
		}
		if (word.Length > 0)
		{
			words.Add(word.ToString());
		}
		return words;
	}
}

/// <summary>One key per person for the opt-out list and the block list.</summary>
public static class OptOutKeys
{
	/// <summary>"966501234567" for a phone number however it is written (05.., 5.., +966.., 00966.., 9665..@c.us,
	/// Arabic digits), "lid:&lt;digits&gt;" for a WhatsApp linked id, "" for a group, a channel, a broadcast list or text
	/// that is not a number.</summary>
	public static string Key(string raw, string countryCode = PhoneNormalizer.DefaultCountryCode, bool autoPrefix = true)
	{
		string text = (raw ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		WaJidKind kind = WaJid.Kind(text);
		if (kind == WaJidKind.Lid)
		{
			return WaJid.LidKey(text);
		}
		if (kind != WaJidKind.Phone)
		{
			return "";
		}
		string phone = text.IndexOf('@') >= 0 ? WaJid.Phone(text) : text;
		if (phone.Length == 0)
		{
			return "";
		}
		string e164 = PhoneNormalizer.Normalize(phone, countryCode, autoPrefix);
		if (e164.Length > 0)
		{
			return e164;
		}
		string digits = PhoneNormalizer.Digits(phone);
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		return digits.Length >= 6 && digits.Length <= 15 ? digits : "";
	}

	/// <summary>Every key a number can be found under: its normal key, plus its digits as written (the block list has
	/// always matched the digits exactly; that keeps working).</summary>
	public static IEnumerable<string> Candidates(string raw, string countryCode = PhoneNormalizer.DefaultCountryCode, bool autoPrefix = true)
	{
		string key = Key(raw, countryCode, autoPrefix);
		if (key.Length > 0)
		{
			yield return key;
		}
		string text = (raw ?? "").Trim();
		if (text.Length == 0 || WaJid.Kind(text) != WaJidKind.Phone)
		{
			yield break;
		}
		string digits = PhoneNormalizer.Digits(text.IndexOf('@') >= 0 ? WaJid.Phone(text) : text);
		if (digits.Length > 0 && digits != key)
		{
			yield return digits;
		}
	}

	/// <summary>How a key is shown: "+966501234567", or the linked id as it is.</summary>
	public static string Display(string key)
	{
		string value = key ?? "";
		return value.Length == 0 || value.StartsWith(WaJid.LidPrefix, StringComparison.OrdinalIgnoreCase) ? value : "+" + value;
	}
}

/// <summary>Who a campaign must not message: the block list and the opt-out list. Built once per run; lookups are
/// in memory.</summary>
public sealed class SendExclusions
{
	public const string OptOutReason = "opt-out";

	public const string BlockListReason = "block-list";

	private readonly HashSet<string> optedOut = new HashSet<string>(StringComparer.Ordinal);

	private readonly HashSet<string> blocked = new HashSet<string>(StringComparer.Ordinal);

	private readonly string countryCode;

	private readonly bool autoPrefix;

	public SendExclusions(IEnumerable<string> blockList, IEnumerable<string> optOutKeys, string countryCode = PhoneNormalizer.DefaultCountryCode, bool autoPrefix = true)
	{
		this.countryCode = string.IsNullOrWhiteSpace(countryCode) ? PhoneNormalizer.DefaultCountryCode : countryCode;
		this.autoPrefix = autoPrefix;
		foreach (string line in blockList ?? Enumerable.Empty<string>())
		{
			foreach (string key in OptOutKeys.Candidates(line, this.countryCode, autoPrefix))
			{
				blocked.Add(key);
			}
		}
		foreach (string value in optOutKeys ?? Enumerable.Empty<string>())
		{
			string text = (value ?? "").Trim();
			if (text.Length == 0)
			{
				continue;
			}
			optedOut.Add(text);
			foreach (string key in OptOutKeys.Candidates(text, this.countryCode, autoPrefix))
			{
				optedOut.Add(key);
			}
		}
	}

	public static SendExclusions Empty { get; } = new SendExclusions(null, null);

	public int OptOutCount => optedOut.Count;

	public int BlockedCount => blocked.Count;

	/// <summary><see cref="OptOutReason"/>, <see cref="BlockListReason"/>, or "" when the number may be messaged.</summary>
	public string Reason(string number)
	{
		if (optedOut.Count == 0 && blocked.Count == 0)
		{
			return "";
		}
		bool isBlocked = false;
		foreach (string key in OptOutKeys.Candidates(number, countryCode, autoPrefix))
		{
			if (optedOut.Contains(key))
			{
				return OptOutReason;
			}
			isBlocked |= blocked.Contains(key);
		}
		return isBlocked ? BlockListReason : "";
	}

	public bool Excludes(string number) => Reason(number).Length > 0;

	public bool IsOptedOut(string number) => Reason(number) == OptOutReason;
}

/// <summary>The line that tells customers how to stop the messages.</summary>
public static class OptOutLine
{
	public const string Arabic = "للإيقاف أرسل: إلغاء";

	public const string English = "To stop these messages, reply STOP";

	public const int MaxCustomLength = 200;

	/// <summary>The line for a message: Arabic when the message has Arabic letters, English otherwise; a custom line
	/// (Settings) when the user wrote one.</summary>
	public static string For(string message, string custom = null)
	{
		string line = (custom ?? "").Trim();
		if (line.Length > 0)
		{
			return line.Length > MaxCustomLength ? line.Substring(0, MaxCustomLength).Trim() : line;
		}
		return HasArabic(message) ? Arabic : English;
	}

	/// <summary>True when the message already tells the reader how to stop (either default line, the custom line, or a
	/// line of its own that names a stop keyword after "reply" / "أرسل" / "ارسل").</summary>
	public static bool Has(string message, string custom = null)
	{
		string text = OptOutKeywords.Normalize(message);
		if (text.Length == 0)
		{
			return false;
		}
		foreach (string line in new[] { Arabic, English, custom })
		{
			string folded = OptOutKeywords.Normalize(line);
			if (folded.Length > 0 && text.Contains(folded))
			{
				return true;
			}
		}
		foreach (string line in (message ?? "").Split('\n'))
		{
			List<string> words = OptOutKeywords.Words(OptOutKeywords.Normalize(line));
			int reply = words.FindIndex(word => word == "reply" || word == "ارسل" || word == "اكتب" || word == "send" || word == "text");
			if (reply >= 0 && words.Skip(reply + 1).Any(word => word == "stop" || word == "unsubscribe" || word == "الغاء" || word == "ايقاف" || word == "توقف"))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The message with the line added on its own paragraph; unchanged when switched off, when the message is
	/// empty (attachment only) or when it already has a line.</summary>
	public static string Append(string message, bool enabled, string custom = null)
	{
		if (!enabled || string.IsNullOrWhiteSpace(message) || Has(message, custom))
		{
			return message;
		}
		return message.TrimEnd() + "\n\n" + For(message, custom);
	}

	public static bool HasArabic(string text)
	{
		foreach (char c in text ?? "")
		{
			if (c >= '\u0600' && c <= '\u06FF')
			{
				return true;
			}
		}
		return false;
	}
}
