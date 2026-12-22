using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace YajesPlus.Reports;

/// <summary>One recipient of one campaign run, as kept in rpt_messages.</summary>
internal sealed class ReportMessage
{
	public long Id { get; set; }

	public string RunId { get; set; } = "";

	public string Target { get; set; } = "";

	public string ChatId { get; set; } = "";

	public string Name { get; set; } = "";

	public bool IsGroup { get; set; }

	/// <summary>What the sending engine did: sent, failed or skipped.</summary>
	public string Outcome { get; set; } = ReportsMath.OutcomeSent;

	public string Reason { get; set; } = "";

	/// <summary>Unix seconds (UTC). 0 means "not yet" for every timestamp below.</summary>
	public long SentTs { get; set; }

	public long DeliveredTs { get; set; }

	public long ReadTs { get; set; }

	public long RepliedTs { get; set; }

	public string ReplyText { get; set; } = "";

	public string MsgId { get; set; } = "";

	/// <summary>Last WhatsApp ack seen; null when the message was never found in WhatsApp Web.</summary>
	public int? Ack { get; set; }

	/// <summary>pending (not looked up yet), found (ack read from WhatsApp Web) or unknown (WhatsApp Web never showed the message).</summary>
	public string AckState { get; set; } = ReportsMath.AckPending;

	/// <summary>active while acknowledgements and replies are still checked, done afterwards.</summary>
	public string Tracking { get; set; } = ReportsMath.TrackingActive;

	public int Checks { get; set; }

	public long CheckedTs { get; set; }
}

/// <summary>One run of a campaign (Broadcast Studio, Campaigns page or a schedule), as kept in rpt_runs.</summary>
internal sealed class ReportRun
{
	public string Id { get; set; } = "";

	/// <summary>broadcast (Broadcast Studio), campaign (Campaigns page) or schedule (a scheduled Campaigns run).</summary>
	public string Source { get; set; } = "broadcast";

	public string CampaignId { get; set; } = "";

	public string Name { get; set; } = "";

	/// <summary>numbers or groups.</summary>
	public string Kind { get; set; } = "numbers";

	public string Message { get; set; } = "";

	public long StartedTs { get; set; }

	public long FinishedTs { get; set; }

	public string RetryOf { get; set; } = "";
}

internal sealed class ReportTotals
{
	public int Total { get; set; }

	public int Sent { get; set; }

	public int Delivered { get; set; }

	public int Read { get; set; }

	public int Replied { get; set; }

	public int Failed { get; set; }

	public int Skipped { get; set; }

	public int Unknown { get; set; }

	public int Pending { get; set; }

	/// <summary>Rates in whole percent. Delivered, read and replied are shares of sent; failed and skipped are shares of all recipients.</summary>
	public int DeliveredRate => ReportsMath.Percent(Delivered, Sent);

	public int ReadRate => ReportsMath.Percent(Read, Sent);

	public int RepliedRate => ReportsMath.Percent(Replied, Sent);

	public int FailedRate => ReportsMath.Percent(Failed, Total);

	public int SkippedRate => ReportsMath.Percent(Skipped, Total);
}

internal sealed class ReportBucket
{
	/// <summary>Start of the bucket, unix seconds (UTC).</summary>
	public long Start { get; set; }

	public int Sent { get; set; }

	public int Delivered { get; set; }

	public int Read { get; set; }

	public int Replied { get; set; }

	public int Failed { get; set; }
}

/// <summary>Pure rules behind delivery reports: no WhatsApp, database or UI here, so they can be tested on their own.</summary>
internal static class ReportsMath
{
	public const string OutcomeSent = "sent";

	public const string OutcomeFailed = "failed";

	public const string OutcomeSkipped = "skipped";

	public const string StatusSent = "sent";

	public const string StatusDelivered = "delivered";

	public const string StatusRead = "read";

	public const string StatusReplied = "replied";

	public const string StatusFailed = "failed";

	public const string StatusSkipped = "skipped";

	public const string StatusUnknown = "unknown";

	public const string AckPending = "pending";

	public const string AckFound = "found";

	public const string AckUnknown = "unknown";

	public const string TrackingActive = "active";

	public const string TrackingDone = "done";

	/// <summary>Replies are matched to a campaign message for this long after it was sent.</summary>
	public const long ReplyWindowSeconds = 72L * 3600L;

	/// <summary>Acknowledgements and replies are checked for this long, then the row is final.</summary>
	public const long TrackingWindowSeconds = 7L * 24L * 3600L;

	/// <summary>A message that WhatsApp Web still cannot show after this many lookups and this much time has an unknown delivery state.</summary>
	public const int UnknownAfterChecks = 6;

	public const long UnknownAfterSeconds = 30L * 60L;

	/// <summary>WhatsApp Web ack values (Store.Msg ack): -1 error, 0 pending (clock), 1 server (one tick), 2 device (two ticks), 3 read (blue), 4 played.</summary>
	public const int AckError = -1;

	public const int AckServer = 1;

	public const int AckDevice = 2;

	public const int AckRead = 3;

	public static int Percent(int part, int whole)
	{
		if (whole <= 0 || part <= 0)
		{
			return 0;
		}
		return (int)Math.Round(part * 100.0 / whole, MidpointRounding.AwayFromZero);
	}

	public static string NormalizeOutcome(string value)
	{
		switch ((value ?? "").Trim().ToLowerInvariant())
		{
		case OutcomeFailed:
			return OutcomeFailed;
		case OutcomeSkipped:
			return OutcomeSkipped;
		default:
			return OutcomeSent;
		}
	}

	public const string ReasonNotOnWhatsApp = "not_on_whatsapp";

	public const string ReasonBlockList = "block_list";

	public const string ReasonSafeMode = "safe_mode";

	public const string ReasonCooldown = "cooldown";

	public const string ReasonLoggedOut = "logged_out";

	public const string ReasonNotAccepted = "not_accepted";

	public const string ReasonSendError = "send_error";

	public const string ReasonWhatsAppError = "wa_error";

	public const string ReasonEmptyTarget = "empty_target";

	public const string ReasonGroupClosed = "group_closed";

	/// <summary>Maps the Campaigns-page engine's SendStatusEnum name to an outcome and a reason code.</summary>
	public static void MapEngineStatus(string statusName, out string outcome, out string reason)
	{
		switch ((statusName ?? "").Trim())
		{
		case "Success":
			outcome = OutcomeSent;
			reason = "";
			break;
		case "LoggedOut":
			outcome = OutcomeFailed;
			reason = ReasonLoggedOut;
			break;
		case "ContactNotFound":
		case "NotAvailable":
			outcome = OutcomeSkipped;
			reason = ReasonNotOnWhatsApp;
			break;
		case "BlockListed_Ignored":
			outcome = OutcomeSkipped;
			reason = ReasonBlockList;
			break;
		case "SafeMode_Ignored":
			outcome = OutcomeSkipped;
			reason = ReasonSafeMode;
			break;
		case "CantSend_Group_Admin_Only_Or_Removed":
			outcome = OutcomeFailed;
			reason = ReasonGroupClosed;
			break;
		case "Failed":
			outcome = OutcomeFailed;
			reason = ReasonNotAccepted;
			break;
		default:
			outcome = OutcomeFailed;
			reason = MakeReason(ReasonSendError, statusName);
			break;
		}
	}

	/// <summary>Stored reasons are a code, optionally followed by ':' and the engine's own words.</summary>
	public static string MakeReason(string code, string detail)
	{
		string text = Clip(detail, 200);
		return text.Length == 0 ? (code ?? "") : (code ?? "") + ":" + text;
	}

	/// <summary>The reason in plain words, in English or Arabic.</summary>
	public static string ReasonText(string reason, bool arabic)
	{
		string value = reason ?? "";
		if (value.Length == 0)
		{
			return "";
		}
		int colon = value.IndexOf(':');
		string code = colon > 0 ? value.Substring(0, colon) : value;
		string detail = colon > 0 ? value.Substring(colon + 1).Trim() : "";
		string text;
		switch (code)
		{
		case ReasonNotOnWhatsApp:
			text = arabic ? "الرقم غير موجود على واتساب" : "Number is not on WhatsApp";
			break;
		case ReasonBlockList:
			text = arabic ? "الرقم في قائمة الحظر" : "Number is on the block list";
			break;
		case ReasonSafeMode:
			text = arabic ? "تم تجاوزه بسبب الوضع الآمن أو فترة التهدئة" : "Skipped by safe mode or the send cooldown";
			break;
		case ReasonCooldown:
			text = arabic ? "تم تجاوزه بسبب مركز الأمان" : "Skipped by the Safety Center";
			break;
		case ReasonLoggedOut:
			text = arabic ? "تم تسجيل الخروج من واتساب" : "WhatsApp was logged out";
			break;
		case ReasonNotAccepted:
			text = arabic ? "لم يقبل واتساب الرسالة" : "WhatsApp did not accept the message";
			break;
		case ReasonWhatsAppError:
			text = arabic ? "أبلغ واتساب عن خطأ في إرسال الرسالة" : "WhatsApp reported an error sending this message";
			break;
		case ReasonEmptyTarget:
			text = arabic ? "هدف فارغ" : "Empty target";
			break;
		case ReasonGroupClosed:
			text = arabic ? "الإرسال للمشرفين فقط أو لم تعد عضوًا في المجموعة" : "Only admins can send, or you are no longer in the group";
			break;
		case ReasonSendError:
			text = arabic ? "خطأ في الإرسال" : "Send error";
			break;
		default:
			return value;
		}
		return detail.Length == 0 ? text : text + " (" + detail + ")";
	}

	/// <summary>The one status a row shows: the furthest step reached.</summary>
	public static string DisplayStatus(ReportMessage row)
	{
		if (row == null)
		{
			return StatusUnknown;
		}
		string outcome = NormalizeOutcome(row.Outcome);
		if (outcome == OutcomeFailed)
		{
			return StatusFailed;
		}
		if (outcome == OutcomeSkipped)
		{
			return StatusSkipped;
		}
		if (row.RepliedTs > 0)
		{
			return StatusReplied;
		}
		if (row.ReadTs > 0)
		{
			return StatusRead;
		}
		if (row.DeliveredTs > 0)
		{
			return StatusDelivered;
		}
		if (string.Equals(row.AckState, AckUnknown, StringComparison.Ordinal))
		{
			return StatusUnknown;
		}
		return StatusSent;
	}

	public static ReportTotals Totals(IEnumerable<ReportMessage> rows)
	{
		ReportTotals totals = new ReportTotals();
		foreach (ReportMessage row in rows ?? Enumerable.Empty<ReportMessage>())
		{
			if (row == null)
			{
				continue;
			}
			totals.Total++;
			string outcome = NormalizeOutcome(row.Outcome);
			if (outcome == OutcomeFailed)
			{
				totals.Failed++;
				continue;
			}
			if (outcome == OutcomeSkipped)
			{
				totals.Skipped++;
				continue;
			}
			totals.Sent++;
			bool delivered = row.DeliveredTs > 0 || row.ReadTs > 0;
			if (delivered)
			{
				totals.Delivered++;
			}
			if (row.ReadTs > 0)
			{
				totals.Read++;
			}
			if (row.RepliedTs > 0)
			{
				totals.Replied++;
			}
			if (!delivered && row.RepliedTs <= 0)
			{
				if (string.Equals(row.AckState, AckUnknown, StringComparison.Ordinal))
				{
					totals.Unknown++;
				}
				else
				{
					totals.Pending++;
				}
			}
		}
		return totals;
	}

	/// <summary>
	/// Applies one lookup result from WhatsApp Web to a row. <paramref name="found"/> says whether the sent message was found;
	/// <paramref name="ack"/> is its ack; <paramref name="replyTs"/> is the first matching incoming message (0 for none).
	/// Returns true when anything changed.
	/// </summary>
	public static bool ApplyLookup(ReportMessage row, bool found, int? ack, string msgId, long replyTs, string replyText, long now)
	{
		if (row == null || NormalizeOutcome(row.Outcome) != OutcomeSent)
		{
			return false;
		}
		bool changed = false;
		row.Checks++;
		row.CheckedTs = now;
		if (found)
		{
			if (!string.Equals(row.AckState, AckFound, StringComparison.Ordinal))
			{
				row.AckState = AckFound;
				changed = true;
			}
			if (!string.IsNullOrEmpty(msgId) && !string.Equals(row.MsgId, msgId, StringComparison.Ordinal))
			{
				row.MsgId = msgId;
				changed = true;
			}
			if (ack.HasValue && row.Ack != ack)
			{
				row.Ack = ack;
				changed = true;
			}
			if (ack.HasValue && ack.Value == AckError)
			{
				row.Outcome = OutcomeFailed;
				row.Reason = ReasonWhatsAppError;
				row.Tracking = TrackingDone;
				return true;
			}
			if (ack.HasValue && ack.Value >= AckDevice && row.DeliveredTs <= 0)
			{
				row.DeliveredTs = now;
				changed = true;
			}
			if (ack.HasValue && ack.Value >= AckRead && row.ReadTs <= 0)
			{
				row.ReadTs = now;
				if (row.DeliveredTs <= 0)
				{
					row.DeliveredTs = now;
				}
				changed = true;
			}
		}
		else if (string.Equals(row.AckState, AckPending, StringComparison.Ordinal) && row.Checks >= UnknownAfterChecks && now - row.SentTs >= UnknownAfterSeconds)
		{
			row.AckState = AckUnknown;
			changed = true;
		}
		if (replyTs > 0 && row.RepliedTs <= 0 && replyTs > row.SentTs - 5 && replyTs - row.SentTs <= ReplyWindowSeconds)
		{
			row.RepliedTs = replyTs;
			row.ReplyText = Clip(replyText, 140);
			if (row.DeliveredTs <= 0)
			{
				// A reply proves the message reached the phone, and the recipient almost certainly saw it.
				row.DeliveredTs = Math.Min(now, replyTs);
			}
			changed = true;
		}
		if (IsTrackingFinished(row, now))
		{
			row.Tracking = TrackingDone;
			changed = true;
		}
		return changed;
	}

	public static bool IsTrackingFinished(ReportMessage row, long now)
	{
		if (row == null || NormalizeOutcome(row.Outcome) != OutcomeSent)
		{
			return true;
		}
		if (now - row.SentTs >= TrackingWindowSeconds)
		{
			return true;
		}
		bool replyClosed = row.RepliedTs > 0 || now - row.SentTs >= ReplyWindowSeconds;
		bool ackClosed = row.ReadTs > 0 || string.Equals(row.AckState, AckUnknown, StringComparison.Ordinal);
		return replyClosed && ackClosed;
	}

	/// <summary>How long to wait before looking a row up again: often while it is fresh, rarely once it is days old.</summary>
	public static long NextCheckDelaySeconds(ReportMessage row, long now)
	{
		long age = Math.Max(0, now - (row == null ? now : row.SentTs));
		if (age < 3600)
		{
			return 60;
		}
		if (age < 6 * 3600)
		{
			return 5 * 60;
		}
		if (age < 24 * 3600)
		{
			return 15 * 60;
		}
		return 60 * 60;
	}

	public static bool IsDueForCheck(ReportMessage row, long now)
	{
		if (row == null || !string.Equals(row.Tracking, TrackingActive, StringComparison.Ordinal) || NormalizeOutcome(row.Outcome) != OutcomeSent)
		{
			return false;
		}
		if (row.CheckedTs <= 0)
		{
			return now - row.SentTs >= 20;
		}
		return now - row.CheckedTs >= NextCheckDelaySeconds(row, now);
	}

	/// <summary>The WhatsApp chat id for a target: numbers become digits@c.us, groups keep or gain @g.us.</summary>
	public static string ChatIdFor(string target, bool isGroup)
	{
		string text = (target ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		if (text.IndexOf('@') > 0)
		{
			return text;
		}
		if (isGroup)
		{
			return text + "@g.us";
		}
		string digits = new string(text.Where(char.IsDigit).ToArray());
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		return digits.Length == 0 ? "" : digits + "@c.us";
	}

	/// <summary>Chart buckets: hourly for runs shorter than two days, daily otherwise. Times are bucketed in the given UTC offset.</summary>
	public static List<ReportBucket> Series(IEnumerable<ReportMessage> rows, TimeSpan utcOffset, out string unit)
	{
		List<ReportMessage> list = (rows ?? Enumerable.Empty<ReportMessage>()).Where(row => row != null && row.SentTs > 0).ToList();
		unit = "hour";
		List<ReportBucket> buckets = new List<ReportBucket>();
		if (list.Count == 0)
		{
			return buckets;
		}
		long first = list.Min(row => row.SentTs);
		long last = list.Max(row => Math.Max(row.SentTs, Math.Max(row.ReadTs, Math.Max(row.DeliveredTs, row.RepliedTs))));
		long offset = (long)utcOffset.TotalSeconds;
		long size = last - first > 48L * 3600L ? 86400L : 3600L;
		unit = size == 86400L ? "day" : "hour";
		long start = Floor(first + offset, size) - offset;
		long end = Floor(last + offset, size) - offset;
		int count = (int)Math.Min(400, (end - start) / size + 1);
		for (int index = 0; index < count; index++)
		{
			buckets.Add(new ReportBucket { Start = start + index * size });
		}
		ReportBucket Pick(long ts)
		{
			if (ts <= 0)
			{
				return null;
			}
			long index = (ts - start) / size;
			if (index < 0)
			{
				index = 0;
			}
			if (index >= buckets.Count)
			{
				index = buckets.Count - 1;
			}
			return buckets[(int)index];
		}
		foreach (ReportMessage row in list)
		{
			string outcome = NormalizeOutcome(row.Outcome);
			if (outcome == OutcomeSkipped)
			{
				continue;
			}
			if (outcome == OutcomeFailed)
			{
				Pick(row.SentTs).Failed++;
				continue;
			}
			Pick(row.SentTs).Sent++;
			ReportBucket delivered = Pick(row.DeliveredTs > 0 ? row.DeliveredTs : row.ReadTs);
			if (delivered != null)
			{
				delivered.Delivered++;
			}
			ReportBucket read = Pick(row.ReadTs);
			if (read != null)
			{
				read.Read++;
			}
			ReportBucket replied = Pick(row.RepliedTs);
			if (replied != null)
			{
				replied.Replied++;
			}
		}
		return buckets;
	}

	private static long Floor(long value, long size)
	{
		long rest = value % size;
		if (rest < 0)
		{
			rest += size;
		}
		return value - rest;
	}

	public static bool MatchesFilter(ReportMessage row, string status, string query)
	{
		if (row == null)
		{
			return false;
		}
		string wanted = (status ?? "").Trim().ToLowerInvariant();
		if (wanted.Length > 0 && wanted != "all")
		{
			string shown = DisplayStatus(row);
			bool match = wanted == shown
				|| (wanted == StatusDelivered && (shown == StatusRead || shown == StatusReplied))
				|| (wanted == StatusRead && shown == StatusReplied && row.ReadTs > 0);
			if (!match)
			{
				return false;
			}
		}
		string q = (query ?? "").Trim();
		if (q.Length == 0)
		{
			return true;
		}
		string digits = new string(q.Where(char.IsDigit).ToArray());
		if (digits.Length >= 3 && new string((row.Target ?? "").Where(char.IsDigit).ToArray()).Contains(digits))
		{
			return true;
		}
		return Contains(row.Target, q) || Contains(row.Name, q) || Contains(ReasonText(row.Reason, false), q) || Contains(ReasonText(row.Reason, true), q) || Contains(row.ReplyText, q);
	}

	private static bool Contains(string haystack, string needle)
	{
		return !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	public static string Csv(string value)
	{
		string text = value ?? "";
		// Cells starting with these are run as formulas by Excel and Sheets.
		if (text.Length > 0 && "=+-@".IndexOf(text[0]) >= 0 && !IsPhoneLike(text))
		{
			text = "'" + text;
		}
		if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
		{
			return "\"" + text.Replace("\"", "\"\"") + "\"";
		}
		return text;
	}

	private static bool IsPhoneLike(string text)
	{
		return text.Length > 1 && text[0] == '+' && text.Skip(1).All(ch => char.IsDigit(ch) || ch == ' ' || ch == '-');
	}

	public static string CsvLine(IEnumerable<string> cells)
	{
		return string.Join(",", (cells ?? Enumerable.Empty<string>()).Select(Csv));
	}

	public static string Clip(string value, int max)
	{
		string text = (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
		if (text.Length <= max)
		{
			return text;
		}
		return text.Substring(0, Math.Max(0, max - 1)).TrimEnd() + "…";
	}

	public static string FormatLocal(long ts, TimeSpan utcOffset)
	{
		if (ts <= 0)
		{
			return "";
		}
		return DateTimeOffset.FromUnixTimeSeconds(ts).ToOffset(utcOffset).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
	}

	public static string NewRunId()
	{
		return "run-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
	}
}
