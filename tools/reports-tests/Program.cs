using System;
using System.Collections.Generic;
using System.Linq;
using YajesPlus.Reports;

// Plain test runner (the repository has no test framework): exits 1 when any check fails.
internal static class Program
{
	private static int failures;

	private static int checks;

	private static void Check(bool condition, string name)
	{
		checks++;
		if (!condition)
		{
			failures++;
			Console.WriteLine("FAIL " + name);
		}
	}

	private static void Equal<T>(T expected, T actual, string name)
	{
		Check(EqualityComparer<T>.Default.Equals(expected, actual), name + " (expected " + expected + ", got " + actual + ")");
	}

	private static ReportMessage Sent(long ts)
	{
		return new ReportMessage { Outcome = ReportsMath.OutcomeSent, SentTs = ts, ChatId = "966500000000@c.us" };
	}

	private static int Main()
	{
		const long t0 = 1_766_000_000;

		// Engine status mapping.
		ReportsMath.MapEngineStatus("Success", out string outcome, out string reason);
		Equal("sent", outcome, "success is sent");
		Equal("", reason, "success has no reason");
		ReportsMath.MapEngineStatus("ContactNotFound", out outcome, out reason);
		Equal("skipped", outcome, "not found is skipped");
		Equal(ReportsMath.ReasonNotOnWhatsApp, reason, "not found reason");
		ReportsMath.MapEngineStatus("Failed", out outcome, out reason);
		Equal("failed", outcome, "failed is failed");
		ReportsMath.MapEngineStatus("SomethingNew", out outcome, out reason);
		Equal("failed", outcome, "unknown engine status is failed");
		Check(reason.StartsWith("send_error:"), "unknown engine status keeps its name");

		// Reason text in both languages.
		Equal("Number is not on WhatsApp", ReportsMath.ReasonText("not_on_whatsapp", false), "reason en");
		Equal("الرقم غير موجود على واتساب", ReportsMath.ReasonText("not_on_whatsapp", true), "reason ar");
		Equal("Send error (timeout)", ReportsMath.ReasonText("send_error:timeout", false), "reason with detail");
		Equal("free text", ReportsMath.ReasonText("free text", false), "unknown reason passes through");

		// Chat ids.
		Equal("966501234567@c.us", ReportsMath.ChatIdFor("+966 50 123 4567", false), "number chat id");
		Equal("966501234567@c.us", ReportsMath.ChatIdFor("00966501234567", false), "00 prefix");
		Equal("1203630@g.us", ReportsMath.ChatIdFor("1203630", true), "group chat id");
		Equal("1203630@g.us", ReportsMath.ChatIdFor("1203630@g.us", true), "group id kept");
		Equal("", ReportsMath.ChatIdFor("  ", false), "empty target");

		// Ack progression: one tick, two ticks, blue ticks.
		ReportMessage row = Sent(t0);
		Check(ReportsMath.ApplyLookup(row, true, 1, "true_1@c.us_ABC", 0, "", t0 + 60), "first lookup changes the row");
		Equal(ReportsMath.AckFound, row.AckState, "ack found");
		Equal("sent", ReportsMath.DisplayStatus(row), "one tick is sent");
		ReportsMath.ApplyLookup(row, true, 2, "", 0, "", t0 + 120);
		Equal("delivered", ReportsMath.DisplayStatus(row), "two ticks is delivered");
		Equal(t0 + 120, row.DeliveredTs, "delivered time is when first seen");
		ReportsMath.ApplyLookup(row, true, 3, "", 0, "", t0 + 300);
		Equal("read", ReportsMath.DisplayStatus(row), "blue ticks is read");
		Equal(t0 + 120, row.DeliveredTs, "delivered time kept");
		Equal("true_1@c.us_ABC", row.MsgId, "message id kept");

		// Read jumps straight from one tick: delivered is filled too.
		ReportMessage jump = Sent(t0);
		ReportsMath.ApplyLookup(jump, true, 3, "", 0, "", t0 + 90);
		Check(jump.DeliveredTs > 0 && jump.ReadTs > 0, "read implies delivered");

		// Reply inside the window.
		ReportsMath.ApplyLookup(row, true, 3, "", t0 + 600, "Thanks!\nSee you", t0 + 700);
		Equal("replied", ReportsMath.DisplayStatus(row), "reply wins");
		Equal("Thanks! See you", row.ReplyText, "reply text is one line");
		Equal(ReportsMath.TrackingDone, row.Tracking, "read and replied ends tracking");

		// Reply outside the window is ignored.
		ReportMessage late = Sent(t0);
		ReportsMath.ApplyLookup(late, true, 2, "", t0 + ReportsMath.ReplyWindowSeconds + 10, "late", t0 + ReportsMath.ReplyWindowSeconds + 20);
		Equal(0L, late.RepliedTs, "late reply ignored");

		// A reply proves delivery even when the message itself was never found.
		ReportMessage replyOnly = Sent(t0);
		ReportsMath.ApplyLookup(replyOnly, false, null, "", t0 + 50, "ok", t0 + 60);
		Equal("replied", ReportsMath.DisplayStatus(replyOnly), "reply without ack");
		Check(replyOnly.DeliveredTs > 0, "reply marks delivered");

		// Never found: unknown only after enough checks and time.
		ReportMessage hidden = Sent(t0);
		for (int index = 0; index < ReportsMath.UnknownAfterChecks; index++)
		{
			ReportsMath.ApplyLookup(hidden, false, null, "", 0, "", t0 + 60 + index);
		}
		Equal(ReportsMath.AckPending, hidden.AckState, "not unknown too early");
		ReportsMath.ApplyLookup(hidden, false, null, "", 0, "", t0 + ReportsMath.UnknownAfterSeconds + 1);
		Equal(ReportsMath.AckUnknown, hidden.AckState, "unknown after checks and time");
		Equal("unknown", ReportsMath.DisplayStatus(hidden), "unknown shown");

		// WhatsApp error ack turns the row into a failure.
		ReportMessage error = Sent(t0);
		ReportsMath.ApplyLookup(error, true, -1, "", 0, "", t0 + 60);
		Equal("failed", ReportsMath.DisplayStatus(error), "ack -1 is failed");
		Equal(ReportsMath.ReasonWhatsAppError, error.Reason, "ack -1 reason");

		// Failed and skipped rows are never looked up.
		ReportMessage failed = new ReportMessage { Outcome = "failed", SentTs = t0 };
		Check(!ReportsMath.ApplyLookup(failed, true, 3, "", 0, "", t0 + 60), "failed rows unchanged");
		Check(!ReportsMath.IsDueForCheck(failed, t0 + 999), "failed rows not due");

		// Check schedule.
		ReportMessage fresh = Sent(t0);
		Check(!ReportsMath.IsDueForCheck(fresh, t0 + 5), "not due right after sending");
		Check(ReportsMath.IsDueForCheck(fresh, t0 + 30), "due after 20 seconds");
		fresh.CheckedTs = t0 + 30;
		Check(!ReportsMath.IsDueForCheck(fresh, t0 + 60), "waits a minute between checks");
		Check(ReportsMath.IsDueForCheck(fresh, t0 + 95), "due again after a minute");
		Equal(3600L, ReportsMath.NextCheckDelaySeconds(fresh, t0 + 3 * 86400), "hourly when days old");
		Check(ReportsMath.IsTrackingFinished(fresh, t0 + ReportsMath.TrackingWindowSeconds), "tracking ends after a week");

		// Totals and rates.
		List<ReportMessage> rows = new List<ReportMessage>
		{
			new ReportMessage { Outcome = "sent", SentTs = t0, DeliveredTs = t0 + 1 },
			new ReportMessage { Outcome = "sent", SentTs = t0, DeliveredTs = t0 + 1, ReadTs = t0 + 2 },
			new ReportMessage { Outcome = "sent", SentTs = t0, DeliveredTs = t0 + 1, ReadTs = t0 + 2, RepliedTs = t0 + 3 },
			new ReportMessage { Outcome = "sent", SentTs = t0, AckState = ReportsMath.AckUnknown },
			new ReportMessage { Outcome = "sent", SentTs = t0 },
			new ReportMessage { Outcome = "failed", SentTs = t0, Reason = "not_accepted" },
			new ReportMessage { Outcome = "skipped", SentTs = t0, Reason = "not_on_whatsapp" },
			new ReportMessage { Outcome = "skipped", SentTs = t0, Reason = "block_list" }
		};
		ReportTotals totals = ReportsMath.Totals(rows);
		Equal(8, totals.Total, "total");
		Equal(5, totals.Sent, "sent");
		Equal(3, totals.Delivered, "delivered");
		Equal(2, totals.Read, "read");
		Equal(1, totals.Replied, "replied");
		Equal(1, totals.Failed, "failed");
		Equal(2, totals.Skipped, "skipped");
		Equal(1, totals.Unknown, "unknown");
		Equal(1, totals.Pending, "pending");
		Equal(60, totals.DeliveredRate, "delivered rate");
		Equal(40, totals.ReadRate, "read rate");
		Equal(20, totals.RepliedRate, "replied rate");
		Equal(13, totals.FailedRate, "failed rate");
		Equal(25, totals.SkippedRate, "skipped rate");
		Equal(0, ReportsMath.Percent(3, 0), "no division by zero");

		// Filters and search.
		Equal(3, rows.Count(item => ReportsMath.MatchesFilter(item, "delivered", "")), "delivered filter includes read and replied");
		Equal(2, rows.Count(item => ReportsMath.MatchesFilter(item, "read", "")), "read filter includes replied that was read");
		Equal(2, rows.Count(item => ReportsMath.MatchesFilter(item, "skipped", "")), "skipped filter");
		Equal(8, rows.Count(item => ReportsMath.MatchesFilter(item, "all", "")), "all");
		ReportMessage named = new ReportMessage { Outcome = "failed", Target = "+966 50 123 4567", Name = "Sara", Reason = "not_accepted" };
		Check(ReportsMath.MatchesFilter(named, "all", "501234"), "search by digits");
		Check(ReportsMath.MatchesFilter(named, "failed", "sara"), "search by name, any case");
		Check(ReportsMath.MatchesFilter(named, "all", "لم يقبل"), "search by Arabic reason");
		Check(!ReportsMath.MatchesFilter(named, "sent", "sara"), "status filter applies with search");

		// Chart buckets.
		List<ReportMessage> chart = new List<ReportMessage>
		{
			new ReportMessage { Outcome = "sent", SentTs = t0, DeliveredTs = t0 + 4000, ReadTs = t0 + 8000 },
			new ReportMessage { Outcome = "sent", SentTs = t0 + 10 },
			new ReportMessage { Outcome = "failed", SentTs = t0 + 20 },
			new ReportMessage { Outcome = "skipped", SentTs = t0 + 30 }
		};
		List<ReportBucket> buckets = ReportsMath.Series(chart, TimeSpan.FromHours(3), out string unit);
		Equal("hour", unit, "short runs are hourly");
		Equal(2, buckets.Sum(bucket => bucket.Sent), "chart sent");
		Equal(1, buckets.Sum(bucket => bucket.Failed), "chart failed");
		Equal(1, buckets.Sum(bucket => bucket.Delivered), "chart delivered");
		Equal(1, buckets.Sum(bucket => bucket.Read), "chart read");
		Check(buckets.Count >= 3, "chart spans until the last read");
		Check(buckets.All(bucket => (bucket.Start + 3 * 3600) % 3600 == 0), "buckets start on the local hour");
		chart.Add(new ReportMessage { Outcome = "sent", SentTs = t0 + 5 * 86400 });
		ReportsMath.Series(chart, TimeSpan.Zero, out unit);
		Equal("day", unit, "long runs are daily");
		Equal(0, ReportsMath.Series(new List<ReportMessage>(), TimeSpan.Zero, out unit).Count, "empty chart");

		// CSV cells.
		Equal("plain", ReportsMath.Csv("plain"), "plain cell");
		Equal("\"a,b\"", ReportsMath.Csv("a,b"), "comma quoted");
		Equal("\"say \"\"hi\"\"\"", ReportsMath.Csv("say \"hi\""), "quotes doubled");
		Equal("'=SUM(A1)", ReportsMath.Csv("=SUM(A1)"), "formula neutralised");
		Equal("+966501234567", ReportsMath.Csv("+966501234567"), "phone number kept");
		Equal("x,\"y\nz\"", ReportsMath.CsvLine(new[] { "x", "y\nz" }), "csv line");

		// Misc.
		Equal("abc…", ReportsMath.Clip("abcdef", 4), "clip");
		Equal("", ReportsMath.FormatLocal(0, TimeSpan.Zero), "no time");
		Equal(DateTimeOffset.FromUnixTimeSeconds(t0).ToOffset(TimeSpan.FromHours(3)).ToString("yyyy-MM-dd HH:mm"), ReportsMath.FormatLocal(t0, TimeSpan.FromHours(3)), "local time format");
		Check(ReportsMath.NewRunId().StartsWith("run-"), "run id");
		Check(ReportsMath.NewRunId() != ReportsMath.NewRunId(), "run ids differ");

		Console.WriteLine(checks + " checks, " + failures + " failed");
		return failures == 0 ? 0 : 1;
	}
}
