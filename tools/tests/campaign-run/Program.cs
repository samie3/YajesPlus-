using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using YajesPlus;

// Regression tests for the owner's 1.0.15 report (20 Dec 2026, two recipients 966559577588 and 966561707319): the run
// page said "completed in 0 s" with both recipients "skipped", the second number never appeared, the filter chips said 0
// while the table showed a row, the first number showed "Sent" but nothing arrived, and the text read "Ramadan Kareem,.".
//
// The pieces under test are the app's own files (CampaignOutcome.cs: outcome rules, run ledger, one-loop gate;
// SendQueue.cs; MessageVariables.cs). SimRun below follows RunSingle.doStartWork step by step (number check answers,
// Safety Center cooldown, write "sending" before the message, asynchronous wa-js send answering later, result after),
// and SimHost/SimPage follow YajesForm.CampaignRun.cs and campaign-run.js (a ticker collecting rows every few ms while
// the loop runs, rows handed over with their index, reload when the page misses one). The real WinForms loop and the
// WhatsApp page cannot run here; what they call is what is tested.
internal static class Program
{
	private static int failures;

	private static int passes;

	private static readonly StringBuilder Report = new StringBuilder();

	private static readonly string[] Owner = { "966559577588", "966561707319" };

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			passes++;
			Report.AppendLine("- pass: " + name);
		}
		else
		{
			failures++;
			Report.AppendLine("- FAIL: " + name + (detail.Length > 0 ? " -> " + detail : ""));
		}
	}

	/// <summary>False on a machine without the native SQLite library (e.g. an ARM Linux dev box); CI on Windows always
	/// has it and then the real SendQueue is used.</summary>
	internal static bool RealQueue = true;

	private static int Main()
	{
		try
		{
			new SendQueue(Path.Combine(Path.GetTempPath(), "yajes-probe-" + Guid.NewGuid().ToString("N") + ".db"));
		}
		catch (Exception ex) when (ex is DllNotFoundException || ex is BadImageFormatException || ex.InnerException is DllNotFoundException)
		{
			if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")))
			{
				Console.WriteLine("SQLite is not available on the CI machine: " + ex.Message);
				return 3;
			}
			RealQueue = false;
			Report.AppendLine("- note: native SQLite not available on this machine; an in-memory journal with the same rules stands in for SendQueue (CI uses the real one).");
		}
		string root = Path.Combine(Path.GetTempPath(), "yajes-campaign-run-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(root);
		try
		{
			OutcomeRules();
			TwoRecipientsAsyncSends(root).GetAwaiter().GetResult();
			UnknownCheckAnswersAreSent(root).GetAwaiter().GetResult();
			SecondStartIsIgnored(root).GetAwaiter().GetResult();
			NoSecondCampaignWhileSending(root).GetAwaiter().GetResult();
			CooldownOnlyAfterRealSend(root).GetAwaiter().GetResult();
			PendingAckIsNotSent(root).GetAwaiter().GetResult();
			LastRowReachesThePage(root).GetAwaiter().GetResult();
			EmptyVariablePunctuation();
		}
		catch (Exception ex)
		{
			Check("unexpected exception", false, ex.ToString());
		}
		string text = "## Campaign run tests (counters, rows, results and queue from one source)\n\n" + passes + " of " + (passes + failures) + " passed\n\n" + Report;
		Console.WriteLine(text);
		string outFile = Environment.GetEnvironmentVariable("CAMPAIGN_RUN_TEST_REPORT");
		if (!string.IsNullOrEmpty(outFile))
		{
			File.WriteAllText(outFile, text);
		}
		try { Directory.Delete(root, true); } catch { }
		return failures == 0 ? 0 : 1;
	}

	// ----- outcome rules -------------------------------------------------------------------------------------------

	private static void OutcomeRules()
	{
		Check("Success with a message -> sent", CampaignOutcome.Classify("Success", 1).Outcome == "sent");
		Check("Success with nothing prepared -> failed (NotSent)", CampaignOutcome.Classify("Success", 0) == ("failed", "NotSent"));
		Check("Pending (ack 0) -> pending, not sent", CampaignOutcome.Classify("Pending", 1).Outcome == "pending");
		Check("Unconfirmed (old path, cannot check) -> pending", CampaignOutcome.Classify("Unconfirmed", 1).Outcome == "pending");
		Check("NotInChat -> failed", CampaignOutcome.Classify("NotInChat", 1).Outcome == "failed");
		Check("Cooldown -> skipped with its own reason", CampaignOutcome.Classify("Cooldown", 0) == ("skipped", "Cooldown"));
		Check("SafetyPaused -> skipped", CampaignOutcome.Classify("SafetyPaused", 0).Outcome == "skipped");
		Check("Interrupted -> skipped", CampaignOutcome.Classify("Interrupted", 0).Outcome == "skipped");
		Check("ContactNotFound -> failed (Not on WhatsApp)", CampaignOutcome.Classify("ContactNotFound", 0) == ("failed", "ContactNotFound"));
		Check("Available (checked, not yet sent) is not skipped", CampaignOutcome.Classify("Available", 0).Outcome != "skipped");
		Check("Stopped -> not sent", CampaignOutcome.Classify("Stopped", 0).Outcome == "notSent");
		Check("pending may have gone out (never sent again, counts for cooldown)", CampaignOutcome.MayHaveGoneOut("pending") && !CampaignOutcome.MayHaveGoneOut("failed") && !CampaignOutcome.MayHaveGoneOut("skipped"));
	}

	// ----- scenarios -----------------------------------------------------------------------------------------------

	private static async Task TwoRecipientsAsyncSends(string root)
	{
		// The owner's campaign: two numbers, number check on, wa-js answering asynchronously (each send takes a while and
		// is confirmed by WhatsApp's server).
		SimSafety safety = new SimSafety();
		SimHost host = new SimHost();
		SimRun run = new SimRun(Path.Combine(root, "a.db"), Owner, safety)
		{
			CheckAnswer = n => "yes",
			SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1, DelayMs = 120 }
		};
		host.Start(run);
		bool sawFinishedWhileSending = false;
		Task sending = run.StartSending();
		while (!sending.IsCompleted)
		{
			host.Tick();
			if (host.State(run) == "finished" && run.Sending)
			{
				sawFinishedWhileSending = true;
			}
			await Task.Delay(5);
		}
		await sending;
		host.SaveReport(run);
		host.Tick();
		SimCounts c = host.Counts();
		Check("2 recipients: both rows on the page", host.Page.Rows.Count == 2, string.Join(",", host.Page.Rows.Select(r => r.Target)));
		Check("2 recipients: second number appears", host.Page.Rows.Any(r => r.Target == Owner[1]));
		Check("2 recipients: counters sent 2, skipped 0", c.Sent == 2 && c.Skipped == 0 && c.Failed == 0, c.ToString());
		Check("2 recipients: page chips equal the counters", host.Page.Chips().Equals(c), host.Page.Chips() + " vs " + c);
		Check("2 recipients: never 'finished' while the loop was sending", !sawFinishedWhileSending);
		Check("2 recipients: elapsed time is the real sending time (>= 0.2 s)", run.ActiveSeconds >= 0.2, run.ActiveSeconds.ToString("0.00"));
		Check("2 recipients: report counts equal the page", host.LastReport != null && host.LastReport.Sent == 2 && host.LastReport.Rows.Count == 2);
		Check("2 recipients: queue has both as sent", run.QueueStates().All(s => s == SendQueue.Sent), string.Join(",", run.QueueStates()));
	}

	private static async Task UnknownCheckAnswersAreSent(string root)
	{
		// The check could not ask WhatsApp (helper not ready, timeout): "unknown" must be sent to, never skipped.
		SimHost host = new SimHost();
		SimRun run = new SimRun(Path.Combine(root, "b.db"), Owner, new SimSafety())
		{
			CheckAnswer = n => "unknown",
			SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1, DelayMs = 30 }
		};
		host.Start(run);
		await host.RunToEnd(run);
		SimCounts c = host.Counts();
		Check("unknown check answers: both sent, none skipped", c.Sent == 2 && c.Skipped == 0, c.ToString());
		Check("unknown check answers: no 'Not on WhatsApp'", host.Page.Rows.All(r => r.Reason != "ContactNotFound"));
	}

	private static async Task SecondStartIsIgnored(string root)
	{
		SimHost host = new SimHost();
		SimRun run = new SimRun(Path.Combine(root, "c.db"), Owner, new SimSafety())
		{
			CheckAnswer = n => "yes",
			SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1, DelayMs = 100 }
		};
		host.Start(run);
		Task first = run.StartSending();
		await Task.Delay(20);
		Task second = run.StartSending();
		await second;
		Check("second start while sending: ignored, campaign not finished", !run.Finished && run.Sending);
		while (!first.IsCompleted)
		{
			host.Tick();
			await Task.Delay(5);
		}
		host.SaveReport(run);
		host.Tick();
		Check("second start while sending: one loop sent each number once", run.Delivered.Count == 2 && run.Delivered.Distinct().Count() == 2, string.Join(",", run.Delivered));
		Check("second start while sending: page shows 2 sent", host.Counts().Sent == 2 && host.Page.Rows.Count == 2);
	}

	private static async Task NoSecondCampaignWhileSending(string root)
	{
		// A second campaign (a new run) while the first one is still sending is refused; the first keeps all its rows.
		SimSafety safety = new SimSafety();
		SimHost host = new SimHost();
		SimRun first = new SimRun(Path.Combine(root, "d.db"), Owner, safety)
		{
			CheckAnswer = n => "yes",
			SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1, DelayMs = 80 }
		};
		host.Start(first);
		Task sending = first.StartSending();
		await Task.Delay(30);
		SimRun second = new SimRun(Path.Combine(root, "d.db"), Owner, safety) { CheckAnswer = n => "yes", SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1 } };
		bool started = host.Start(second);
		Check("second campaign while the first is sending: refused", !started);
		while (!sending.IsCompleted)
		{
			host.Tick();
			await Task.Delay(5);
		}
		host.SaveReport(first);
		host.Tick();
		Check("second campaign refused: first campaign keeps both rows", host.Page.Rows.Count == 2 && host.Counts().Sent == 2);
	}

	private static async Task CooldownOnlyAfterRealSend(string root)
	{
		SimSafety safety = new SimSafety();
		// Run 1: nothing reached WhatsApp (send failed before anything went out).
		SimHost host = new SimHost();
		SimRun failedRun = new SimRun(Path.Combine(root, "e.db"), Owner, safety)
		{
			CheckAnswer = n => "yes",
			SendAnswer = (n, i) => new SimSend { State = "failedBefore" }
		};
		host.Start(failedRun);
		await host.RunToEnd(failedRun);
		Check("failed sends do not start the 14-day cooldown", !safety.IsBlocked(Owner[0]) && !safety.IsBlocked(Owner[1]));
		// Run 2: sends for real.
		host = new SimHost();
		SimRun sentRun = new SimRun(Path.Combine(root, "e.db"), Owner, safety) { CheckAnswer = n => "yes", SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1 } };
		host.Start(sentRun);
		await host.RunToEnd(sentRun);
		Check("after a failed run the same numbers are sent again", host.Counts().Sent == 2, host.Counts().ToString());
		// Run 3: within the cooldown -> skipped, with the reason shown on the page.
		host = new SimHost();
		SimRun cooled = new SimRun(Path.Combine(root, "e.db"), Owner, safety) { CheckAnswer = n => "yes", SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1 } };
		host.Start(cooled);
		await host.RunToEnd(cooled);
		SimCounts c = host.Counts();
		Check("within the cooldown: both skipped", c.Skipped == 2 && c.Done == 2, c.ToString());
		Check("within the cooldown: reason is 'Cooldown', not the generic safe-mode text", host.Page.Rows.All(r => r.Reason == "Cooldown"), string.Join(",", host.Page.Rows.Select(r => r.Reason)));
		Check("within the cooldown: both rows reach the page (the loop ends in the same tick)", host.Page.Rows.Count == 2 && host.Page.Chips().Equals(c), host.Page.Chips() + " vs " + c);
		Check("within the cooldown: nothing was sent", cooled.Delivered.Count == 0);
	}

	private static async Task PendingAckIsNotSent(string root)
	{
		// wa-js handed the message over but WhatsApp's server never confirmed it (clock icon): pending, not "Sent".
		SimSafety safety = new SimSafety();
		SimHost host = new SimHost();
		string db = Path.Combine(root, "f.db");
		SimRun run = new SimRun(db, Owner, safety)
		{
			CheckAnswer = n => "yes",
			SendAnswer = (n, i) => i == 0 ? new SimSend { State = "pending", Ack = 0, DelayMs = 20 } : new SimSend { State = "sent", Ack = 2, DelayMs = 20 }
		};
		host.Start(run);
		await host.RunToEnd(run);
		SimCounts c = host.Counts();
		Check("ack 0: first number pending, second sent", c.Pending == 1 && c.Sent == 1, c.ToString());
		Check("ack 0: pending row has reason Pending", host.Page.Rows.First(r => r.Target == Owner[0]).Outcome == "pending" && host.Page.Rows.First(r => r.Target == Owner[0]).Reason == "Pending");
		Check("ack 0: pending counts for the cooldown (it may still arrive)", safety.IsBlocked(Owner[0]));
		SendItem item = Journals.Begin(db, run.Id, Owner.ToList()).Item(0);
		Check("ack 0: queue keeps it settled (never sent again) with reason Pending", item.State == SendQueue.Sent && item.Reason == "Pending", item.State + "/" + item.Reason);
		Check("send failing after the send started -> failed, counts for the cooldown", await FailedWhileSendingCountsForCooldown(root));
	}

	private static async Task<bool> FailedWhileSendingCountsForCooldown(string root)
	{
		SimSafety safety = new SimSafety();
		SimHost host = new SimHost();
		SimRun run = new SimRun(Path.Combine(root, "g.db"), new[] { Owner[0] }, safety) { CheckAnswer = n => "yes", SendAnswer = (n, i) => new SimSend { State = "failedWhile" } };
		host.Start(run);
		await host.RunToEnd(run);
		return host.Counts().Failed == 1 && safety.IsBlocked(Owner[0]);
	}

	private static async Task LastRowReachesThePage(string root)
	{
		// The page is busy (cannot take messages) at the moment the last recipient finishes and the campaign ends. The
		// row must still arrive later, and the counters must never be ahead of the table.
		SimHost host = new SimHost();
		SimRun run = new SimRun(Path.Combine(root, "h.db"), Owner, new SimSafety()) { CheckAnswer = n => "yes", SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1, DelayMs = 10 } };
		host.Start(run);
		host.Page.Busy = true;
		await run.StartSending();
		host.SaveReport(run);
		host.Tick();
		Check("page busy at the end: nothing posted yet", host.Page.Rows.Count == 0);
		host.Page.Busy = false;
		host.Tick();
		Check("page ready again: both rows arrive", host.Page.Rows.Count == 2);
		Check("page ready again: chips equal counters", host.Page.Chips().Equals(host.Counts()), host.Page.Chips() + " vs " + host.Counts());
		// A new campaign replaces the page rows (table included).
		SimRun next = new SimRun(Path.Combine(root, "h2.db"), new[] { "966500000001" }, new SimSafety()) { CheckAnswer = n => "yes", SendAnswer = (n, i) => new SimSend { State = "sent", Ack = 1 } };
		host.Start(next);
		host.Tick();
		Check("new campaign: old rows cleared from the page", host.Page.Rows.Count == 0 && host.Page.RunId == next.Id);
	}

	private static void EmptyVariablePunctuation()
	{
		DateTime at = new DateTime(2026, 12, 20, 22, 34, 0);
		Check("'Ramadan Kareem, [NAME]. Our offer' with no name -> 'Ramadan Kareem. Our offer'",
			MessageVariables.Fill("Ramadan Kareem, [NAME]. Our Ramadan offer is here", "", "966559577588", null, 1, at) == "Ramadan Kareem. Our Ramadan offer is here",
			MessageVariables.Fill("Ramadan Kareem, [NAME]. Our Ramadan offer is here", "", "966559577588", null, 1, at));
		Check("with a name the text is unchanged", MessageVariables.Fill("Ramadan Kareem, [NAME]. Our offer", "Sara", "1", null, 1, at) == "Ramadan Kareem, Sara. Our offer");
		Check("'Hello [NAME], welcome' -> 'Hello, welcome'", MessageVariables.Fill("Hello [NAME], welcome", "", "1", null, 1, at) == "Hello, welcome");
		Check("'Hi [NAME]!' -> 'Hi!'", MessageVariables.Fill("Hi [NAME]!", "", "1", null, 1, at) == "Hi!");
		Check("Arabic: 'رمضان كريم، [الاسم]. عرضنا' -> 'رمضان كريم. عرضنا'", MessageVariables.Fill("رمضان كريم، [الاسم]. عرضنا", "", "1", null, 1, at) == "رمضان كريم. عرضنا",
			MessageVariables.Fill("رمضان كريم، [الاسم]. عرضنا", "", "1", null, 1, at));
		Check("variable at line start: '[NAME], your order' -> 'your order'", MessageVariables.Fill("[NAME], your order is ready", "", "1", null, 1, at) == "your order is ready",
			MessageVariables.Fill("[NAME], your order is ready", "", "1", null, 1, at));
		Check("empty brackets removed: 'Hi ([NAME])' -> 'Hi'", MessageVariables.Fill("Hi ([NAME])", "", "1", null, 1, at) == "Hi", MessageVariables.Fill("Hi ([NAME])", "", "1", null, 1, at));
		Check("ellipsis kept: 'Wait... [NAME]' -> 'Wait...'", MessageVariables.Fill("Wait... [NAME]", "", "1", null, 1, at) == "Wait...", MessageVariables.Fill("Wait... [NAME]", "", "1", null, 1, at));
		Check("no variable removed: punctuation untouched ('a,. b')", MessageVariables.Fill("a,. b", "", "1", null, 1, at) == "a,. b");
		Check("line breaks kept", MessageVariables.Fill("Hello [NAME],\n\nOffer.", "", "1", null, 1, at) == "Hello,\n\nOffer.", MessageVariables.Fill("Hello [NAME],\n\nOffer.", "", "1", null, 1, at).Replace("\n", "\\n"));
	}
}

// ----- simulation: the parts of RunSingle, YajesForm.CampaignRun.cs and campaign-run.js that decide what is shown ----

internal sealed class SimSend
{
	public string State; // sent | pending | failedBefore | failedWhile | no
	public int Ack;
	public int DelayMs;
}

internal sealed class SimSafety
{
	private readonly Dictionary<string, DateTime> last = new Dictionary<string, DateTime>();

	public bool IsBlocked(string number) => last.TryGetValue(number, out DateTime at) && DateTime.UtcNow - at < TimeSpan.FromDays(14);

	public void Record(string number) => last[number] = DateTime.UtcNow;
}

internal sealed class SimContact
{
	public string Number;
	public bool Done;
	public string Status = "NotStarted";
	public List<string> Texts = new List<string>();
}

/// <summary>Follows RunSingle.doStartWork (+ btnStartClick, StartPrecheck, SendTextWithWaJs) for one campaign.</summary>
internal sealed class SimRun
{
	private readonly string db;
	private readonly SimSafety safety;
	private readonly SendLoopGate gate = new SendLoopGate();
	private IJournal journal;
	private DateTime? startedAt;
	private DateTime? finishedAt;

	public readonly List<SimContact> Contacts;
	public readonly List<string> Delivered = new List<string>();
	public readonly string Id = "sim-" + Guid.NewGuid().ToString("N").Substring(0, 8);
	public Func<string, string> CheckAnswer;
	public Func<string, int, SimSend> SendAnswer;

	public SimRun(string db, IEnumerable<string> numbers, SimSafety safety)
	{
		this.db = db;
		this.safety = safety;
		Contacts = numbers.Select(n => new SimContact { Number = n }).ToList();
	}

	public bool Sending => gate.IsActive;

	public bool Finished => !gate.IsActive && finishedAt.HasValue;

	public double ActiveSeconds => startedAt.HasValue ? ((finishedAt ?? DateTime.Now) - startedAt.Value).TotalSeconds : 0;

	public List<string> QueueStates() => Enumerable.Range(0, Contacts.Count).Select(i => journal.Item(i).State).ToList();

	public List<RunTargetSnapshot> Targets() => Contacts.Select(c => new RunTargetSnapshot { Key = c, Target = c.Number, Done = c.Done, Status = c.Status, Texts = c.Texts.ToList() }).ToList();

	public async Task StartSending()
	{
		if (finishedAt.HasValue || !gate.TryEnter())
		{
			return; // second start of the same campaign: ignored
		}
		try
		{
			journal ??= Journals.Begin(db, Id, Contacts.Select(c => c.Number).ToList());
			// Number check (wa-js): only a clear "no" is Not on WhatsApp.
			Dictionary<SimContact, string> check = new Dictionary<SimContact, string>();
			foreach (SimContact c in Contacts)
			{
				await Task.Yield();
				check[c] = CheckAnswer(c.Number);
			}
			for (int i = 0; i < Contacts.Count; i++)
			{
				SimContact c = Contacts[i];
				if (journal.IsSettled(i))
				{
					continue;
				}
				startedAt ??= DateTime.Now;
				if (check[c] == "no")
				{
					Settle(i, c, "ContactNotFound");
					continue;
				}
				if (safety.IsBlocked(c.Number))
				{
					Settle(i, c, CampaignOutcome.StatusCooldown);
					continue;
				}
				journal.BeforeSend(i);
				string text = "Ramadan Kareem. Our Ramadan offer is here";
				c.Texts.Add(text);
				SimSend answer = SendAnswer(c.Number, i);
				if (answer.DelayMs > 0)
				{
					await Task.Delay(answer.DelayMs); // the wa-js answer arrives later (run/take polling)
				}
				else
				{
					await Task.Yield();
				}
				string status;
				bool mayHaveGoneOut = false;
				switch (answer.State)
				{
				case "sent":
					status = answer.Ack >= 1 ? "Success" : CampaignOutcome.StatusPending;
					Delivered.Add(c.Number);
					break;
				case "pending":
					status = CampaignOutcome.StatusPending;
					break;
				case "no":
					status = "ContactNotFound";
					break;
				case "failedWhile":
					status = "Failed";
					mayHaveGoneOut = true;
					break;
				default:
					status = "Failed";
					break;
				}
				Settle(i, c, status);
				(string outcome, _) = CampaignOutcome.Classify(status, c.Texts.Count);
				if (CampaignOutcome.MayHaveGoneOut(outcome) || mayHaveGoneOut)
				{
					safety.Record(c.Number);
				}
			}
		}
		finally
		{
			gate.Exit();
		}
		finishedAt = DateTime.Now;
		journal.Finish(stopped: false);
	}

	private void Settle(int index, SimContact c, string status)
	{
		c.Status = status;
		c.Done = true;
		(string outcome, string reason) = CampaignOutcome.Classify(status, c.Texts.Count);
		journal.After(index, CampaignOutcome.MayHaveGoneOut(outcome) ? SendQueue.Sent : outcome == CampaignOutcome.Skipped ? SendQueue.Skipped : SendQueue.Failed, reason, string.Join("\u001e", c.Texts));
	}
}

internal interface IJournal
{
	SendItem Item(int index);
	bool IsSettled(int index);
	void BeforeSend(int index);
	void After(int index, string state, string reason, string texts);
	void Finish(bool stopped);
}

/// <summary>The real SendQueue (CI), or an in-memory journal with the same rules where native SQLite is missing.</summary>
internal static class Journals
{
	private static readonly Dictionary<string, Dictionary<int, SendItem>> Memory = new Dictionary<string, Dictionary<int, SendItem>>();

	public static IJournal Begin(string db, string id, List<string> numbers)
	{
		if (Program.RealQueue)
		{
			return new Real(new SendQueue(db).Begin(id, "contacts", "Sim", "{}", numbers.Select(n => new SendTarget(n, "")).ToList()));
		}
		string key = db + "|" + id;
		if (!Memory.TryGetValue(key, out Dictionary<int, SendItem> items))
		{
			items = new Dictionary<int, SendItem>();
			for (int i = 0; i < numbers.Count; i++)
			{
				items[i] = new SendItem { Index = i, Target = numbers[i], State = SendQueue.Pending, Reason = "", Texts = "" };
			}
			Memory[key] = items;
		}
		else
		{
			foreach (SendItem item in items.Values.Where(x => x.State == SendQueue.Sending))
			{
				item.State = SendQueue.Interrupted;
				item.Reason = "Interrupted";
			}
		}
		return new Fake(items);
	}

	private sealed class Real : IJournal
	{
		private readonly SendJournal j;
		public Real(SendJournal j) { this.j = j; }
		public SendItem Item(int index) => j.Item(index);
		public bool IsSettled(int index) => j.IsSettled(index);
		public void BeforeSend(int index) => j.BeforeSend(index);
		public void After(int index, string state, string reason, string texts) => j.After(index, state, reason, texts);
		public void Finish(bool stopped) => j.Finish(stopped);
	}

	private sealed class Fake : IJournal
	{
		private readonly Dictionary<int, SendItem> items;
		public Fake(Dictionary<int, SendItem> items) { this.items = items; }
		public SendItem Item(int index) => items[index];
		public bool IsSettled(int index) => items[index].State != SendQueue.Pending;
		public void BeforeSend(int index) { items[index].State = SendQueue.Sending; items[index].Attempts++; }
		public void After(int index, string state, string reason, string texts) { items[index].State = state; items[index].Reason = reason; items[index].Texts = texts; }
		public void Finish(bool stopped) { }
	}
}

internal sealed class SimCounts : IEquatable<SimCounts>
{
	public int Done, Sent, Pending, Failed, Skipped;

	public bool Equals(SimCounts o) => o != null && Done == o.Done && Sent == o.Sent && Pending == o.Pending && Failed == o.Failed && Skipped == o.Skipped;

	public override bool Equals(object obj) => Equals(obj as SimCounts);

	public override int GetHashCode() => Done;

	public override string ToString() => "done " + Done + ", sent " + Sent + ", pending " + Pending + ", failed " + Failed + ", skipped " + Skipped;
}

/// <summary>Follows YajesForm.CampaignRun.cs: one ledger, rows posted with their index, counters from the same rows.</summary>
internal sealed class SimHost
{
	private readonly CampaignRunLedger ledger = new CampaignRunLedger();
	private SimRun active;
	public readonly SimPage Page = new SimPage();
	public SimReport LastReport;

	public bool Start(SimRun run)
	{
		if (active != null && active != run && active.Sending)
		{
			return false; // StartRunInApp: never replace a run that is still sending
		}
		active = run;
		ledger.Clear();
		Page.NewRun(run.Id);
		return true;
	}

	public string State(SimRun run) => run.Sending ? "running" : run.Finished ? "finished" : "waiting";

	public SimCounts Counts()
	{
		RunCounts c = ledger.Counts();
		return new SimCounts { Done = c.Done, Sent = c.Sent, Pending = c.Pending, Failed = c.Failed, Skipped = c.Skipped };
	}

	public void Tick()
	{
		ledger.Collect(active.Targets(), DateTime.Now);
		List<RunLedgerRow> fresh = ledger.Unposted(out int rowBase);
		if (Page.Receive(active.Id, Counts(), fresh, rowBase, this))
		{
			ledger.MarkPosted(rowBase, fresh.Count);
		}
	}

	public List<RunLedgerRow> AllRows() => ledger.All();

	public void SaveReport(SimRun run)
	{
		List<RunTargetSnapshot> snapshots = run.Targets();
		ledger.Collect(snapshots, DateTime.Now);
		LastReport = new SimReport();
		foreach (RunTargetSnapshot t in snapshots)
		{
			LastReport.Rows.Add(ledger.RowFor(t.Key) ?? CampaignRunLedger.BuildRow(t, t.Done, false));
		}
		LastReport.Sent = LastReport.Rows.Count(r => r.Outcome == "sent");
	}

	public async Task RunToEnd(SimRun run)
	{
		Task sending = run.StartSending();
		while (!sending.IsCompleted)
		{
			Tick();
			await Task.Delay(3);
		}
		await sending;
		SaveReport(run);
		Tick();
	}
}

internal sealed class SimReport
{
	public int Sent;
	public List<RunLedgerRow> Rows = new List<RunLedgerRow>();
}

/// <summary>Follows campaign-run.js onRunEvent: rows appended by index; a gap or a count that does not match the
/// counters makes the page read everything again.</summary>
internal sealed class SimPage
{
	public readonly List<RunLedgerRow> Rows = new List<RunLedgerRow>();
	public string RunId;
	public bool Busy;

	public void NewRun(string id)
	{
		RunId = id;
		Rows.Clear();
	}

	public bool Receive(string id, SimCounts counts, List<RunLedgerRow> rows, int rowBase, SimHost host)
	{
		if (Busy)
		{
			return false;
		}
		if (id != RunId)
		{
			NewRun(id);
		}
		if (rows.Count > 0)
		{
			if (rowBase != Rows.Count)
			{
				Reload(host);
				return true;
			}
			Rows.AddRange(rows);
		}
		if (counts.Done != Rows.Count)
		{
			Reload(host);
		}
		return true;
	}

	private void Reload(SimHost host)
	{
		Rows.Clear();
		Rows.AddRange(host.AllRows());
	}

	public SimCounts Chips() => new SimCounts
	{
		Done = Rows.Count,
		Sent = Rows.Count(r => r.Outcome == "sent"),
		Pending = Rows.Count(r => r.Outcome == "pending"),
		Failed = Rows.Count(r => r.Outcome == "failed"),
		Skipped = Rows.Count(r => r.Outcome == "skipped")
	};
}
