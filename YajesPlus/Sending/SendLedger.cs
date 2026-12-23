using System;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

/// <summary>
/// 1.0.23: the Safety Center's send history (send-history.json) rules that every sending path shares: the 14-day
/// cooldown per recipient and the daily limit per WhatsApp number. Pure logic over the JSON, unit tested
/// (tools/tests/campaign-engine).
///
/// - A recipient enters cooldown only when a message was confirmed sent (before 1.0.23 it was written before the send,
///   so a failed number was blocked for 14 days).
/// - The daily limit counts per sending account ("daily_accounts": {"yyyy-MM-dd": {"accountId": n}}). Sends of the day
///   that have no account (written by 1.0.22 or older, or by a path without an account) count against every account, so
///   the limit is never looser than before.
/// </summary>
internal static class SendLedger
{
	public const string NoAccount = "";

	public static string Day(DateTime local)
	{
		return local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
	}

	private static int Int(JToken token)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return 0;
		}
		return int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? Math.Max(0, value) : 0;
	}

	private static JObject Child(JObject parent, string name)
	{
		if (!(parent[name] is JObject child))
		{
			child = new JObject();
			parent[name] = child;
		}
		return child;
	}

	/// <summary>Counts one confirmed send for the day and the account (cooldown entry is written by the caller with
	/// <see cref="RecordCooldown"/>).</summary>
	public static void CountSend(JObject history, string today, string accountId)
	{
		JObject daily = Child(history, "daily");
		daily[today] = Int(daily[today]) + 1;
		if (!string.IsNullOrEmpty(accountId))
		{
			JObject accounts = Child(Child(history, "daily_accounts"), today);
			accounts[accountId] = Int(accounts[accountId]) + 1;
		}
		Trim(history);
	}

	/// <summary>Writes the recipient's cooldown entry (last sent now, one more send).</summary>
	public static void RecordCooldown(JObject history, string key, string name, DateTime utcNow)
	{
		if (string.IsNullOrEmpty(key))
		{
			return;
		}
		JObject numbers = Child(history, "numbers");
		if (!(numbers[key] is JObject entry))
		{
			entry = new JObject { ["lastSent"] = "", ["count"] = 0, ["name"] = "" };
		}
		entry["lastSent"] = utcNow.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
		entry["count"] = Int(entry["count"]) + 1;
		string clean = (name ?? "").Trim();
		if (clean.Length > 0)
		{
			entry["name"] = clean.Length > 120 ? clean.Substring(0, 120) : clean;
		}
		else if (entry["name"] == null)
		{
			entry["name"] = "";
		}
		numbers[key] = entry;
	}

	public static int TodayCount(JObject history, string today)
	{
		return Int((history?["daily"] as JObject)?[today]);
	}

	/// <summary>Sends that count against this account today: its own plus every send of the day without an account.</summary>
	public static int AccountTodayCount(JObject history, string today, string accountId)
	{
		int total = TodayCount(history, today);
		JObject accounts = (history?["daily_accounts"] as JObject)?[today] as JObject;
		int attributed = accounts == null ? 0 : accounts.Properties().Sum(p => Int(p.Value));
		int unattributed = Math.Max(0, total - attributed);
		if (string.IsNullOrEmpty(accountId))
		{
			return total;
		}
		return Int(accounts?[accountId]) + unattributed;
	}

	/// <summary>How many more messages the account may send today under the daily limit.</summary>
	public static int Remaining(JObject history, string today, string accountId, int dailyCap)
	{
		return Math.Max(0, dailyCap - AccountTodayCount(history, today, accountId));
	}

	/// <summary>Days left in the recipient's cooldown (0 = may be sent to).</summary>
	public static int CooldownDaysLeft(JObject history, string key, int days, DateTime utcNow)
	{
		if (days <= 0 || string.IsNullOrEmpty(key))
		{
			return 0;
		}
		string stamp = ((history?["numbers"] as JObject)?[key] as JObject)?.Value<string>("lastSent");
		if (!DateTime.TryParse(stamp, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime last))
		{
			return 0;
		}
		double remaining = (last.AddDays(days) - utcNow.ToUniversalTime()).TotalDays;
		return remaining <= 0 ? 0 : (int)Math.Ceiling(remaining);
	}

	/// <summary>Keeps the per-account day counters for the last 40 days only.</summary>
	private static void Trim(JObject history)
	{
		if (!(history["daily_accounts"] is JObject days) || days.Count <= 40)
		{
			return;
		}
		foreach (string old in days.Properties().Select(p => p.Name).OrderByDescending(n => n, StringComparer.Ordinal).Skip(40).ToList())
		{
			days.Remove(old);
		}
	}

	/// <summary>Whether a failed send is worth trying again later (temporary: the account was signed out, WhatsApp did
	/// not answer in time, the page reloaded) or not (the number is not on WhatsApp, blocked, invalid). Reasons are the
	/// queue's reason texts / send status names.</summary>
	public static bool IsTemporaryFailure(string reason)
	{
		string r = (reason ?? "").Trim().ToLowerInvariant();
		if (r.Length == 0)
		{
			return true;
		}
		string[] permanent = { "contactnotfound", "notavailable", "not on whatsapp", "blocklisted", "block list", "invalid", "safemode_ignored", "cooldown", "skipped" };
		if (permanent.Any(p => r.Contains(p)))
		{
			return false;
		}
		return true;
	}
}
