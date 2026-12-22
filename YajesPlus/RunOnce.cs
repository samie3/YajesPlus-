using System;
using System.Collections.Generic;

namespace YajesPlus;

/// <summary>
/// 1.0.18: "never send twice within the same campaign run", independent of the "Skip numbers already sent" setting.
/// With that setting off, a number that appears twice in one list (for example 0501234567 and +966501234567 after the
/// prefix rules, or the same row pasted twice) must still get the message once. Each run keeps the targets it started
/// sending to; on a resume the targets already handled before the restart are added first.
/// </summary>
public sealed class RunOnce
{
	private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

	/// <summary>Phone numbers: digits only (Arabic-Indic digits too, so "+966 50..." and "96650..." match). Group and
	/// other WhatsApp ids ("...@g.us", "...@lid"): trimmed and lower-case.</summary>
	public static string Key(string target)
	{
		string text = (target ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		if (text.IndexOf('@') >= 0)
		{
			return text.ToLowerInvariant();
		}
		string key = YajesPlus.Contacts.ContactTextParser.NormalizeKey(text);
		return key.Length > 0 ? key : text.ToLowerInvariant();
	}

	/// <summary>Remembers a target (call right before its message goes out, or for a target handled before a restart).
	/// Returns false when it was already there.</summary>
	public bool Add(string target)
	{
		string key = Key(target);
		return key.Length == 0 || seen.Add(key);
	}

	/// <summary>True when this run already started sending to this target.</summary>
	public bool Seen(string target)
	{
		string key = Key(target);
		return key.Length > 0 && seen.Contains(key);
	}

	public int Count => seen.Count;
}
