using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace YajesPlus.Contacts;

/// <summary>What a WhatsApp id ("jid") points at.</summary>
public enum WaJidKind
{
	/// <summary>Nothing usable.</summary>
	Empty,
	/// <summary>A phone number: "9665...@c.us", "9665...@s.whatsapp.net" (a device suffix "...:12@" is allowed).</summary>
	Phone,
	/// <summary>A linked id ("1363...@lid", or "lid:1363..." as the app keeps it): NOT a phone number. WhatsApp uses it to
	/// hide the number (groups, communities, privacy); it can only be turned into a number by WhatsApp itself.</summary>
	Lid,
	/// <summary>A group ("1203...@g.us", or the older "9665...-1600000000@g.us").</summary>
	Group,
	/// <summary>A broadcast list ("...@broadcast").</summary>
	Broadcast,
	/// <summary>Status updates ("status@broadcast").</summary>
	Status,
	/// <summary>A channel ("...@newsletter").</summary>
	Newsletter,
	/// <summary>Another server, or text that is not an id.</summary>
	Other
}

/// <summary>
/// 1.0.27: one place that tells WhatsApp ids apart. Up to 1.0.26 several readers cut everything after "@" and kept the
/// digits, so a linked id (@lid, 14-15 random digits) became "+136322379415602" in Saved numbers, recent chats and
/// contacts, and could be sent to as if it were a phone number. Rules:
///   * only @c.us / @s.whatsapp.net (and a bare number typed by the user) are phone numbers;
///   * a @lid is kept as "lid:&lt;digits&gt;" (an id, shown as "unknown number") until WhatsApp gives its number;
///   * names: the saved name, then the verified business name, then the WhatsApp profile name (pushname); never a
///     phone number, never the "[in]" / "-in" direction markers of 1.0.26, never a name repeated by WhatsApp.
/// Pure functions, unit tested in tools/tests/wa-jid.
/// </summary>
public static class WaJid
{
	public const string LidPrefix = "lid:";

	/// <summary>Country calling codes whose numbers can have 14 or 15 digits with the code (from the ITU plans:
	/// Austria, Germany, Indonesia mobiles, Italy, Finland, international networks). Any other 14-15 digit "number"
	/// that WhatsApp gave the app is a linked id.</summary>
	private static readonly string[] LongNumberCodes = { "43", "49", "39", "358", "882", "883", "870" };

	public static WaJidKind Kind(string raw)
	{
		string text = (raw ?? "").Trim();
		if (text.Length == 0)
		{
			return WaJidKind.Empty;
		}
		if (text.StartsWith(LidPrefix, StringComparison.OrdinalIgnoreCase))
		{
			return Digits(text.Substring(LidPrefix.Length)).Length > 0 ? WaJidKind.Lid : WaJidKind.Empty;
		}
		int at = text.LastIndexOf('@');
		if (at < 0)
		{
			return Digits(text).Length > 0 ? WaJidKind.Phone : WaJidKind.Other;
		}
		string server = text.Substring(at + 1).Trim().ToLowerInvariant();
		string user = text.Substring(0, at);
		switch (server)
		{
		case "c.us":
		case "s.whatsapp.net":
			return Digits(StripDevice(user)).Length > 0 ? WaJidKind.Phone : WaJidKind.Empty;
		case "lid":
			return Digits(StripDevice(user)).Length > 0 ? WaJidKind.Lid : WaJidKind.Empty;
		case "g.us":
			return WaJidKind.Group;
		case "broadcast":
			return string.Equals(user, "status", StringComparison.OrdinalIgnoreCase) ? WaJidKind.Status : WaJidKind.Broadcast;
		case "newsletter":
			return WaJidKind.Newsletter;
		default:
			return WaJidKind.Other;
		}
	}

	public static bool IsLid(string raw) => Kind(raw) == WaJidKind.Lid;

	/// <summary>1.0.28: true only for a page on https://web.whatsapp.com. Messages that a WhatsApp view posts to the app
	/// (the inbox hook saves numbers from them) are accepted only from WhatsApp Web itself, never from another page the
	/// view may have been sent to (a link in a chat, a redirect).</summary>
	public static bool IsWaPageOrigin(string source)
	{
		return Uri.TryCreate((source ?? "").Trim(), UriKind.Absolute, out Uri uri)
			&& uri.Scheme == Uri.UriSchemeHttps
#if STORE_EDITION
			&& string.Equals(uri.Host, "\u0000", StringComparison.OrdinalIgnoreCase)
#else
			&& string.Equals(uri.Host, "web.whatsapp.com", StringComparison.OrdinalIgnoreCase)
#endif
			&& uri.IsDefaultPort
			&& string.IsNullOrEmpty(uri.UserInfo);
	}

	/// <summary>"+9665..." for a phone id or a bare number (6 to 15 digits), "" for anything else (a @lid, a group, a
	/// "lid:" key, a channel). Device suffixes ("966...:12@c.us") are dropped.</summary>
	public static string Phone(string raw)
	{
		if (Kind(raw) != WaJidKind.Phone)
		{
			return "";
		}
		string text = (raw ?? "").Trim();
		int at = text.LastIndexOf('@');
		string user = at >= 0 ? StripDevice(text.Substring(0, at)) : text;
		string digits = Digits(user);
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		return digits.Length >= 6 && digits.Length <= 15 ? "+" + digits : "";
	}

	/// <summary>"lid:1363..." for a linked id ("1363...@lid", "1363...:4@lid", "lid:1363..."), "" for anything else.</summary>
	public static string LidKey(string raw)
	{
		if (Kind(raw) != WaJidKind.Lid)
		{
			return "";
		}
		string text = (raw ?? "").Trim();
		string user = text.StartsWith(LidPrefix, StringComparison.OrdinalIgnoreCase) ? text.Substring(LidPrefix.Length) : StripDevice(text.Substring(0, text.LastIndexOf('@')));
		string digits = Digits(user);
		return digits.Length > 0 ? LidPrefix + digits : "";
	}

	/// <summary>"1363...@lid" for a "lid:" key or a @lid id (what WhatsApp Web needs to look it up).</summary>
	public static string LidJid(string raw)
	{
		string key = LidKey(raw);
		return key.Length == 0 ? "" : key.Substring(LidPrefix.Length) + "@lid";
	}

	/// <summary>True when digits that WhatsApp gave the app as a "number" are really a linked id: 14 or 15 digits that
	/// no numbering plan uses (NANP "+1" numbers have 11 digits, Saudi 12, and so on). Used to clean data saved by
	/// 1.0.26 and older, which turned "1363...@lid" into "+1363...". 16 digits or more is never a phone number.</summary>
	public static bool LooksLikeLidDigits(string raw)
	{
		string text = (raw ?? "").Trim();
		if (text.StartsWith(LidPrefix, StringComparison.OrdinalIgnoreCase) || text.EndsWith("@lid", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string digits = Digits(text.Contains("@") ? text.Substring(0, text.IndexOf('@')) : text);
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		if (digits.Length >= 16)
		{
			return true;
		}
		if (digits.Length < 14)
		{
			return false;
		}
		if (digits.StartsWith("62", StringComparison.Ordinal))
		{
			// Indonesia: only mobile numbers (62 8...) reach 14 digits.
			return digits.Length > 14 || digits[2] != '8';
		}
		return !LongNumberCodes.Any(code => digits.StartsWith(code, StringComparison.Ordinal));
	}

	/// <summary>A phone number written in a label or name ("+966 55 326 5524", "+1 (205) 249-5785"), as "+digits"; ""
	/// when the text is not just a phone number. Used to recover the real number of a linked id that 1.0.26 saved with
	/// WhatsApp's formatted number as its label.</summary>
	public static string PhoneInText(string text)
	{
		string value = (text ?? "").Trim();
		if (value.Length == 0 || !LooksLikePhoneText(value))
		{
			return "";
		}
		string digits = Digits(value);
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		if (digits.Length < 8 || digits.Length > 15 || LooksLikeLidDigits(digits))
		{
			return "";
		}
		return "+" + digits;
	}

	/// <summary>True when the text is only a phone number with its usual punctuation (no letters).</summary>
	public static bool LooksLikePhoneText(string text)
	{
		string value = (text ?? "").Trim();
		if (value.Length == 0)
		{
			return false;
		}
		int digits = 0;
		foreach (char c in value)
		{
			if (c >= '0' && c <= '9' || c >= '\u0660' && c <= '\u0669')
			{
				digits++;
			}
			else if (" +-().\u00a0\u200e\u200f\u2066\u2067\u2068\u2069\u202a\u202b\u202c".IndexOf(c) < 0)
			{
				return false;
			}
		}
		return digits >= 6;
	}

	/// <summary>Cleans a saved label or a WhatsApp name: drops the "[in]" / "[out]" placeholders and the "-in" / "-out"
	/// suffix that 1.0.26 added, a label that is only a phone number, repeated words ("A TM (x) TM (x) TM (x" becomes
	/// "A TM (x)"), extra spaces and invisible marks. Returns "" when nothing real is left.</summary>
	public static string CleanName(string text)
	{
		string value = (text ?? "").Replace('\u00a0', ' ').Replace("\r", " ").Replace("\n", " ").Trim();
		value = new string(value.Where(c => c != '\u200e' && c != '\u200f' && (c < '\u2066' || c > '\u2069') && (c < '\u202a' || c > '\u202e')).ToArray()).Trim();
		if (value.Length == 0)
		{
			return "";
		}
		string lower = value.ToLowerInvariant();
		if (lower == "[in]" || lower == "[out]" || lower == "[both]" || lower == "in" || lower == "out")
		{
			return "";
		}
		foreach (string suffix in new[] { "-in", "-out", " [in]", " [out]", "[in]", "[out]" })
		{
			if (lower.EndsWith(suffix, StringComparison.Ordinal) && value.Length > suffix.Length)
			{
				value = value.Substring(0, value.Length - suffix.Length).Trim().TrimEnd('-').Trim();
				lower = value.ToLowerInvariant();
				break;
			}
		}
		if (LooksLikePhoneText(value))
		{
			return "";
		}
		List<string> words = value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).ToList();
		bool repeated = false;
		// One word three times or more in a row ("TM TM TM") is a repeat; twice can be a real name ("Ali Ali").
		for (int i = 0; i + 2 < words.Count; i++)
		{
			while (i + 2 < words.Count && words[i] == words[i + 1] && words[i] == words[i + 2])
			{
				words.RemoveAt(i + 1);
				repeated = true;
			}
			if (i + 1 < words.Count && repeated && words[i] == words[i + 1])
			{
				words.RemoveAt(i + 1);
			}
		}
		bool changed = true;
		while (changed)
		{
			changed = false;
			for (int start = 0; start < words.Count && !changed; start++)
			{
				for (int length = 2; start + 2 * length <= words.Count && !changed; length++)
				{
					if (SameWords(words, start, start + length, length))
					{
						words.RemoveRange(start + length, length);
						changed = true;
						repeated = true;
					}
				}
			}
		}
		// A repeat that was cut off at the end ("... TM (أنتيك) TM (أنت"): drop the cut copy. Only when the name had
		// repeats, so a real short last word ("Mohammed Mo") is never touched.
		bool trimmed = !repeated;
		for (int length = 1; !trimmed && length < words.Count; length++)
		{
			for (int rest = Math.Min(length, words.Count - length); rest >= 1; rest--)
			{
				string chunk = string.Join(" ", words.Skip(words.Count - rest - length).Take(length));
				string tail = string.Join(" ", words.Skip(words.Count - rest));
				if (tail.Length >= 2 && chunk.Length > tail.Length && chunk.StartsWith(tail, StringComparison.Ordinal))
				{
					words.RemoveRange(words.Count - rest, rest);
					trimmed = true;
					break;
				}
			}
		}
		return string.Join(" ", words).Trim();
	}

	/// <summary>The one name the app shows for a WhatsApp chat: the name saved in the phone, then the verified business
	/// name, then the WhatsApp profile name (pushname), each cleaned with <see cref="CleanName"/>.</summary>
	public static string BestName(string saved, string verifiedBusiness, string pushname)
	{
		foreach (string candidate in new[] { saved, verifiedBusiness, pushname })
		{
			string clean = CleanName(candidate);
			if (clean.Length > 0)
			{
				return clean;
			}
		}
		return "";
	}

	private static bool SameWords(List<string> words, int a, int b, int length)
	{
		for (int i = 0; i < length; i++)
		{
			if (!string.Equals(words[a + i], words[b + i], StringComparison.Ordinal))
			{
				return false;
			}
		}
		return true;
	}

	private static string StripDevice(string user)
	{
		int colon = (user ?? "").IndexOf(':');
		return colon >= 0 ? user.Substring(0, colon) : user ?? "";
	}

	private static string Digits(string value)
	{
		StringBuilder builder = new StringBuilder();
		foreach (char c in value ?? "")
		{
			if (c >= '0' && c <= '9')
			{
				builder.Append(c);
			}
			else if (c >= '\u0660' && c <= '\u0669')
			{
				builder.Append((char)('0' + (c - '\u0660')));
			}
		}
		return builder.ToString();
	}
}
