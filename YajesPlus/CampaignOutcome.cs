using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace YajesPlus;

/// <summary>
/// THE one place that turns a recipient's send status into what the user sees (sent, pending, failed, skipped, not
/// sent). The live run page (counters, filter chips and table), the saved campaign results and the crash-safe sending
/// queue all call <see cref="Classify"/>, so they can never disagree. No WinForms, WebView2 or vendor types here, so it
/// is unit tested in tools/tests/campaign-run.
/// </summary>
internal static class CampaignOutcome
{
	public const string Sent = "sent";
	public const string Pending = "pending";
	public const string Failed = "failed";
	public const string Skipped = "skipped";
	public const string NotSent = "notSent";

	// Statuses the app sets itself, next to the vendor's SendStatusEnum names ("Success", "Failed", "ContactNotFound"...).

	/// <summary>The app stopped in the middle of this one send (crash, power loss): it may have gone out, never sent again.</summary>
	public const string StatusInterrupted = "Interrupted";
	/// <summary>Handed to WhatsApp but WhatsApp's server has not confirmed it yet (clock icon in the chat).</summary>
	public const string StatusPending = "Pending";
	/// <summary>Sent through the old (vendor) path and nothing could check that it reached the chat.</summary>
	public const string StatusUnconfirmed = "Unconfirmed";
	/// <summary>Sent through the old (vendor) path, but the message never appeared in the WhatsApp Web chat.</summary>
	public const string StatusNotInChat = "NotInChat";
	/// <summary>The number was messaged within the Safety Center cooldown (14 days by default).</summary>
	public const string StatusCooldown = "Cooldown";
	/// <summary>All automation is paused in the Safety Center.</summary>
	public const string StatusSafetyPaused = "SafetyPaused";
	/// <summary>The old loop marked it "Success" although no message was prepared for it.</summary>
	public const string StatusNotSent = "NotSent";

	/// <summary>Outcome and reason for one recipient. <paramref name="textCount"/> is how many messages were prepared
	/// for them: a "Success" with nothing prepared was not sent (WhatsApp logged out before the message was built).</summary>
	public static (string Outcome, string Reason) Classify(string status, int textCount)
	{
		string reason = status ?? "";
		switch (reason)
		{
		case "Success":
			return textCount > 0 ? (Sent, reason) : (Failed, StatusNotSent);
		case StatusPending:
		case StatusUnconfirmed:
			return (Pending, reason);
		case "BlockListed_Ignored":
		case "SafeMode_Ignored":
		case StatusInterrupted:
		case StatusCooldown:
		case StatusSafetyPaused:
			return (Skipped, reason);
		case "Stopped":
		case "NotReached":
			return (NotSent, reason);
		default:
			return (Failed, reason.Length == 0 ? "Failed" : reason);
		}
	}

	/// <summary>True for an outcome where the message may have reached WhatsApp (counts for the cooldown and is never
	/// sent again).</summary>
	public static bool MayHaveGoneOut(string outcome) => outcome == Sent || outcome == Pending;
}

/// <summary>A recipient as the run engine sees it right now.</summary>
internal sealed class RunTargetSnapshot
{
	public object Key;
	public string Target;
	public string Name;
	public string Sender;
	public bool Done;
	public string Status;
	public List<string> Texts = new List<string>();
}

/// <summary>One row of the live table and of the saved results.</summary>
internal sealed class RunLedgerRow
{
	public object Key;
	public string Target;
	public string Name;
	public string Sender;
	public string Outcome;
	public string Reason;
	public DateTime? At;
	public List<string> Texts = new List<string>();
}

/// <summary>The counters shown on the run page, always computed from the same rows as the table.</summary>
internal sealed class RunCounts
{
	public int Total;
	public int Done;
	public int Sent;
	public int Pending;
	public int Failed;
	public int Skipped;
	public int NotSent;
	public int Remaining;
	public int Percent;
}

/// <summary>
/// The live record of one campaign run: a row for every recipient that is done, in the order they finished, and how
/// many of those rows the page already has. Counters are computed from these rows only, and rows are handed to the page
/// in order with their index, so the counters, the filter chips and the table always show the same thing, also for a
/// recipient that finished in the same second the campaign ended (before 1.0.16 those rows were added when the results
/// were saved and never reached the page).
/// </summary>
internal sealed class CampaignRunLedger
{
	private sealed class ByReference : IEqualityComparer<object>
	{
		public new bool Equals(object x, object y) => ReferenceEquals(x, y);

		public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
	}

	private readonly object gate = new object();

	private readonly List<RunLedgerRow> rows = new List<RunLedgerRow>();

	private readonly HashSet<object> logged = new HashSet<object>(new ByReference());

	private int posted;

	private int total;

	public int Total
	{
		get { lock (gate) { return total; } }
	}

	public void Clear()
	{
		lock (gate)
		{
			rows.Clear();
			logged.Clear();
			posted = 0;
			total = 0;
		}
	}

	/// <summary>Adds a row for every recipient that became done since the last call.</summary>
	public void Collect(IList<RunTargetSnapshot> targets, DateTime now)
	{
		lock (gate)
		{
			total = targets.Count;
			foreach (RunTargetSnapshot target in targets)
			{
				if (target == null || !target.Done || target.Key == null || logged.Contains(target.Key))
				{
					continue;
				}
				logged.Add(target.Key);
				RunLedgerRow row = BuildRow(target, done: true, stopped: false);
				row.At = now;
				rows.Add(row);
			}
		}
	}

	/// <summary>Row for a recipient (also one that is not done: not reached or stopped before it).</summary>
	public static RunLedgerRow BuildRow(RunTargetSnapshot target, bool done, bool stopped)
	{
		string status = done ? target.Status : (stopped ? "Stopped" : "NotReached");
		(string outcome, string reason) = CampaignOutcome.Classify(status, target.Texts?.Count ?? 0);
		return new RunLedgerRow
		{
			Key = target.Key,
			Target = target.Target ?? "",
			Name = target.Name ?? "",
			Sender = target.Sender ?? "",
			Outcome = outcome,
			Reason = reason,
			Texts = target.Texts ?? new List<string>()
		};
	}

	/// <summary>Rows the page does not have yet, with the index of the first one. Call <see cref="MarkPosted"/> with
	/// the returned count once they were handed over.</summary>
	public List<RunLedgerRow> Unposted(out int rowBase)
	{
		lock (gate)
		{
			rowBase = posted;
			return rows.Skip(posted).ToList();
		}
	}

	public void MarkPosted(int rowBase, int count)
	{
		lock (gate)
		{
			if (rowBase == posted)
			{
				posted = Math.Min(rows.Count, posted + count);
			}
		}
	}

	/// <summary>The page asked for everything again (it reloads the whole list).</summary>
	public List<RunLedgerRow> All()
	{
		lock (gate)
		{
			posted = rows.Count;
			return rows.ToList();
		}
	}

	public List<RunLedgerRow> Snapshot()
	{
		lock (gate)
		{
			return rows.ToList();
		}
	}

	public RunLedgerRow RowFor(object key)
	{
		lock (gate)
		{
			return rows.FirstOrDefault(r => ReferenceEquals(r.Key, key));
		}
	}

	public RunCounts Counts()
	{
		lock (gate)
		{
			RunCounts counts = new RunCounts
			{
				Total = total,
				Done = rows.Count,
				Sent = rows.Count(r => r.Outcome == CampaignOutcome.Sent),
				Pending = rows.Count(r => r.Outcome == CampaignOutcome.Pending),
				Failed = rows.Count(r => r.Outcome == CampaignOutcome.Failed),
				Skipped = rows.Count(r => r.Outcome == CampaignOutcome.Skipped),
				NotSent = rows.Count(r => r.Outcome == CampaignOutcome.NotSent)
			};
			counts.Remaining = Math.Max(0, counts.Total - counts.Done);
			counts.Percent = counts.Total > 0 ? (int)Math.Floor(counts.Done * 100.0 / counts.Total) : 0;
			return counts;
		}
	}
}

/// <summary>
/// Makes sure one campaign run has exactly one sending loop. Before 1.0.16 nothing stopped a second start of the same
/// campaign (a second "WhatsApp is ready" tick put the campaign back to "not started", which showed the Start button
/// again): a second loop then skipped the recipients the first one had taken, ended early and marked the campaign
/// finished while the first loop was still sending.
/// </summary>
internal sealed class SendLoopGate
{
	private int active;

	public bool IsActive => System.Threading.Volatile.Read(ref active) == 1;

	public bool TryEnter() => System.Threading.Interlocked.CompareExchange(ref active, 1, 0) == 0;

	public void Exit() => System.Threading.Interlocked.Exchange(ref active, 0);
}
