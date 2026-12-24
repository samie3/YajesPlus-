using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using YajesPlus;

// 1.0.23 (P0.6): the pure parts of the multi-number campaign engine. A "campaign" here is a loop over recipients that
// asks AccountRotation who sends, waits through RunControl, records through SendLedger and SendQueue, and "delivers"
// by adding to a list (standing in for WhatsApp).
internal static class Program
{
	private static int passed;

	private static readonly List<string> failures = new List<string>();

	private static readonly StringBuilder Report = new StringBuilder();

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			passed++;
			Report.AppendLine("- ok: " + name);
		}
		else
		{
			failures.Add(name + (detail.Length > 0 ? " -> " + detail : ""));
			Report.AppendLine("- FAILED: " + name + (detail.Length > 0 ? " -> " + detail : ""));
		}
	}

	private static string root;

	private static int Main()
	{
		root = Path.Combine(Path.GetTempPath(), "yajes-engine-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(root);
		try
		{
			Rotation();
			RotationCampaign();
			PendingPerAccount();
			PauseResumeStop().GetAwaiter().GetResult();
			BlockingWait();
			Cooldown();
			DailyCap();
			TemporaryFailures();
			AccountStatusRulesTests();
			QueueClaimAndPerAccount();
		}
		catch (Exception ex)
		{
			Check("no unexpected exception", false, ex.ToString());
		}
		string summary = (failures.Count == 0 ? "### Campaign engine tests PASSED (" + passed + ")" : "### Campaign engine tests FAILED (" + failures.Count + " of " + (passed + failures.Count) + ")") + "\n" + Report;
		Console.WriteLine(summary);
		string outFile = Environment.GetEnvironmentVariable("CAMPAIGN_ENGINE_TEST_REPORT");
		if (!string.IsNullOrEmpty(outFile))
		{
			File.WriteAllText(outFile, summary);
		}
		try { Directory.Delete(root, true); } catch { }
		return failures.Count == 0 ? 0 : 1;
	}

	private static List<RotationAccount> Accounts(params (string id, bool ready, int remaining)[] list)
	{
		return list.Select(a => new RotationAccount { Id = a.id, Name = "Account " + a.id, Ready = a.ready, Remaining = a.remaining }).ToList();
	}

	// ----- rotation ------------------------------------------------------------------------------------------------

	private static void Rotation()
	{
		List<string> plan = AccountRotation.Plan(new[] { "a", "b", "c" }, 7, 2);
		Check("plan: blocks of N per account in order", string.Join("", plan) == "aabbcca", string.Join("", plan));
		Check("plan: duplicate / empty account ids ignored", string.Join("", AccountRotation.Plan(new[] { "a", "", "a", "b" }, 4, 1)) == "abab");
		Check("plan: no accounts = no planned sender", AccountRotation.Plan(new string[0], 3, 5).All(x => x == ""));
		Check("plan: switch every 0 counts as 1", string.Join("", AccountRotation.Plan(new[] { "a", "b" }, 4, 0)) == "abab");

		List<RotationAccount> accounts = Accounts(("a", true, 10), ("b", true, 10), ("c", true, 10));
		Check("pick: planned account when usable", AccountRotation.Pick(accounts, "b").Id == "b");
		accounts[1].Ready = false;
		RotationAccount next = AccountRotation.Pick(accounts, "b");
		Check("pick: signed-out planned account is skipped", next != null && next.Id != "b");
		accounts[0].Used = 5;
		Check("pick: least used ready account takes over", AccountRotation.Pick(accounts, "b").Id == "c");
		accounts[2].Remaining = 0;
		Check("pick: account at its daily limit is skipped", AccountRotation.Pick(accounts, "c").Id == "a");
		accounts[0].Ready = false;
		Check("pick: nobody can send -> null (the run holds)", AccountRotation.Pick(accounts, "a") == null);
		Check("blocked: the only ready account is at its limit -> daily-limit", AccountRotation.Blocked(accounts) == "daily-limit");
		Check("blocked: every account signed out -> not-ready (hold, not stop)", AccountRotation.Blocked(Accounts(("a", false, 5), ("b", false, 0))) == "not-ready");
		List<RotationAccount> capped = Accounts(("a", true, 0), ("b", true, 0), ("c", false, 5));
		Check("blocked: every ready account at its limit -> daily-limit", AccountRotation.Blocked(capped) == "daily-limit");
		Check("blocked: no accounts -> not-ready", AccountRotation.Blocked(new List<RotationAccount>()) == "not-ready");
		RotationAccount one = new RotationAccount { Id = "x", Ready = true, Remaining = 2 };
		AccountRotation.Sent(one);
		AccountRotation.Sent(one);
		Check("sent: counts and uses up the day", one.Used == 2 && one.Remaining == 0 && !one.Usable);
		RotationAccount unlimited = new RotationAccount { Id = "u", Ready = true };
		AccountRotation.Sent(unlimited);
		Check("sent: no limit stays unlimited", unlimited.Remaining == int.MaxValue && unlimited.Used == 1);
	}

	/// <summary>A whole multi-number campaign: 30 recipients over 3 accounts, account b signs out after 4 of its sends,
	/// account c has 6 left today. Every recipient gets exactly one message, nobody from b after it signed out, c never
	/// over its limit, the rest stays pending when every account is used up.</summary>
	private static void RotationCampaign()
	{
		List<RotationAccount> accounts = Accounts(("a", true, 12), ("b", true, 100), ("c", true, 6));
		List<string> plan = AccountRotation.Plan(accounts.Select(a => a.Id).ToList(), 30, 3);
		Dictionary<int, string> sentBy = new Dictionary<int, string>();
		List<int> pending = new List<int>();
		for (int i = 0; i < 30; i++)
		{
			RotationAccount sender = AccountRotation.Pick(accounts, plan[i]);
			if (sender == null)
			{
				pending.Add(i);
				continue;
			}
			sentBy[i] = sender.Id;
			AccountRotation.Sent(sender);
			if (sender.Id == "b" && sender.Used == 4)
			{
				sender.Ready = false;
			}
		}
		Check("campaign: every recipient sent at most once", sentBy.Count + pending.Count == 30);
		Check("campaign: b sent exactly 4 (stopped when it signed out)", sentBy.Values.Count(v => v == "b") == 4);
		Check("campaign: c never over its 6 left today", sentBy.Values.Count(v => v == "c") == 6);
		Check("campaign: a never over its 12", sentBy.Values.Count(v => v == "a") == 12);
		Check("campaign: the rest stays pending (daily limit)", pending.Count == 8 && AccountRotation.Blocked(accounts) == "daily-limit", pending.Count + " " + AccountRotation.Blocked(accounts));
	}

	/// <summary>1.0.28: pending per account = recipients not yet done, by their (possibly moved) planned sender. The
	/// per-account pending always adds up to the campaign's not-done recipients that have a sender.</summary>
	private static void PendingPerAccount()
	{
		List<string> plan = AccountRotation.Plan(new[] { "a", "b", "c" }, 10, 2);
		List<KeyValuePair<string, bool>> recipients = plan.Select((id, i) => new KeyValuePair<string, bool>(id, i < 3)).ToList();
		Dictionary<string, int> pending = AccountRotation.PendingByAccount(recipients);
		Check("pending: done recipients are not counted", pending.Values.Sum() == 7, pending.Values.Sum().ToString());
		Check("pending: split by planned sender (aabbccaabb, first 3 done)", pending.TryGetValue("a", out int a) && a == 2 && pending["b"] == 3 && pending["c"] == 2, string.Join(",", pending.Select(p => p.Key + "=" + p.Value)));
		recipients[5] = new KeyValuePair<string, bool>("a", false);
		pending = AccountRotation.PendingByAccount(recipients);
		Check("pending: a recipient moved to another account counts there", pending["a"] == 3 && pending["c"] == 1);
		recipients.Add(new KeyValuePair<string, bool>("", false));
		recipients.Add(new KeyValuePair<string, bool>(null, false));
		Check("pending: no planned sender is not counted", AccountRotation.PendingByAccount(recipients).Values.Sum() == 7);
		Check("pending: everything done -> nothing pending", AccountRotation.PendingByAccount(plan.Select(id => new KeyValuePair<string, bool>(id, true))).Count == 0);
		Check("pending: null list -> empty", AccountRotation.PendingByAccount(null).Count == 0);
	}

	// ----- pause / resume / stop -----------------------------------------------------------------------------------

	private static async Task PauseResumeStop()
	{
		RunControl control = new RunControl { SliceMs = 20 };
		Stopwatch clock = Stopwatch.StartNew();
		Check("wait: runs its time", await control.WaitAsync(150) && clock.ElapsedMilliseconds >= 140, clock.ElapsedMilliseconds + "ms");

		control = new RunControl { SliceMs = 20 };
		List<string> holds = new List<string>();
		control.HoldChanged += hold => { lock (holds) holds.Add(hold ?? "none"); };
		clock.Restart();
		Task<bool> wait = control.WaitAsync(300);
		await Task.Delay(60);
		control.Pause();
		await Task.Delay(400);
		bool stillWaiting = !wait.IsCompleted;
		control.Resume();
		bool finished = await wait;
		long total = clock.ElapsedMilliseconds;
		Check("pause: time while paused does not count", stillWaiting && finished && total >= 680, total + "ms");
		Check("pause: announced paused, then continued", holds.Contains("paused") && holds.Last() == "none", string.Join(",", holds));

		control = new RunControl { SliceMs = 20 };
		clock.Restart();
		Task<bool> longWait = control.WaitAsync(5 * 60 * 1000);
		await Task.Delay(50);
		control.Stop();
		bool result = await longWait;
		Check("stop: a 5-minute batch pause ends at once", !result && clock.ElapsedMilliseconds < 1500, clock.ElapsedMilliseconds + "ms");
		control.Pause();
		Check("stop: stays stopped, Pause after Stop ignored", control.IsStopped && !control.IsPaused);

		control = new RunControl { SliceMs = 20 };
		control.Pause();
		clock.Restart();
		Task<bool> held = control.HoldWhilePausedAsync();
		await Task.Delay(100);
		control.Stop();
		Check("stop while paused ends the run", !await held && clock.ElapsedMilliseconds < 1500);

		bool safety = true;
		control = new RunControl { SliceMs = 20, ExternalHold = () => safety };
		Check("safety pause = a hold (reason safety)", control.HoldReason() == "safety");
		Task<bool> safetyWait = control.WaitAsync(50);
		await Task.Delay(200);
		Check("safety pause holds the wait", !safetyWait.IsCompleted);
		safety = false;
		Check("safety pause lifted: continues", await safetyWait);

		bool external = false;
		control = new RunControl { SliceMs = 20, ExternalStop = () => external };
		Task<bool> externalWait = control.WaitAsync(60000);
		await Task.Delay(50);
		external = true;
		Check("external stop (run flag / app closing) ends the wait", !await externalWait);
		control = new RunControl { SliceMs = 20, ExternalHold = () => throw new InvalidOperationException("boom") };
		Check("a throwing hold check never blocks the run", await control.WaitAsync(30));
	}

	private static void BlockingWait()
	{
		RunControl control = new RunControl { SliceMs = 20 };
		Stopwatch clock = Stopwatch.StartNew();
		Thread stopper = new Thread(() => { Thread.Sleep(80); control.Stop(); });
		stopper.Start();
		bool result = control.Wait(60000);
		Check("blocking wait (worker thread) stops at once", !result && clock.ElapsedMilliseconds < 1500, clock.ElapsedMilliseconds + "ms");
		control = new RunControl { SliceMs = 20 };
		Check("blocking wait runs its time", control.Wait(60));
	}

	// ----- cooldown / daily cap -------------------------------------------------------------------------------------

	private static void Cooldown()
	{
		JObject history = new JObject();
		DateTime now = new DateTime(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);
		Check("cooldown: never sent = may send", SendLedger.CooldownDaysLeft(history, "966500000001", 14, now) == 0);
		SendLedger.RecordCooldown(history, "966500000001", "Ahmed", now);
		Check("cooldown: 14 days after a confirmed send", SendLedger.CooldownDaysLeft(history, "966500000001", 14, now.AddHours(1)) == 14);
		Check("cooldown: one day left on day 13", SendLedger.CooldownDaysLeft(history, "966500000001", 14, now.AddDays(13).AddHours(1)) == 1);
		Check("cooldown: over after 14 days", SendLedger.CooldownDaysLeft(history, "966500000001", 14, now.AddDays(14).AddMinutes(1)) == 0);
		Check("cooldown: off (0 days)", SendLedger.CooldownDaysLeft(history, "966500000001", 0, now) == 0);
		SendLedger.RecordCooldown(history, "966500000001", "", now.AddDays(20));
		JObject entry = (JObject)history["numbers"]["966500000001"];
		Check("cooldown: second send counts, name kept", entry.Value<int>("count") == 2 && entry.Value<string>("name") == "Ahmed");
		// A failed send writes nothing (the caller only records after a confirmed send): the number is not blocked.
		Check("cooldown: a failed number is not blocked", SendLedger.CooldownDaysLeft(history, "966500000002", 14, now) == 0);
	}

	private static void DailyCap()
	{
		JObject history = new JObject();
		string today = SendLedger.Day(new DateTime(2026, 12, 23, 10, 0, 0));
		for (int i = 0; i < 5; i++) SendLedger.CountSend(history, today, "a");
		for (int i = 0; i < 3; i++) SendLedger.CountSend(history, today, "b");
		Check("cap: per account", SendLedger.AccountTodayCount(history, today, "a") == 5 && SendLedger.AccountTodayCount(history, today, "b") == 3);
		Check("cap: total for the day", SendLedger.TodayCount(history, today) == 8);
		Check("cap: remaining per account", SendLedger.Remaining(history, today, "a", 6) == 1 && SendLedger.Remaining(history, today, "b", 6) == 3);
		Check("cap: never negative", SendLedger.Remaining(history, today, "a", 2) == 0);
		// Sends of 1.0.22 (no account) count against every account: the limit is never looser than before.
		((JObject)history["daily"])[today] = 10;
		Check("cap: unattributed sends count against every account", SendLedger.AccountTodayCount(history, today, "a") == 7 && SendLedger.AccountTodayCount(history, today, "c") == 2);
		Check("cap: a new day starts at zero", SendLedger.AccountTodayCount(history, "2026-12-24", "a") == 0);
		JObject old = new JObject();
		for (int d = 1; d <= 45; d++) SendLedger.CountSend(old, "2026-11-" + d.ToString("00"), "a");
		Check("cap: per-account days trimmed to 40", ((JObject)old["daily_accounts"]).Count == 40);
	}

	private static void TemporaryFailures()
	{
		Check("retry: not on WhatsApp is permanent", !SendLedger.IsTemporaryFailure("ContactNotFound"));
		Check("retry: block list is permanent", !SendLedger.IsTemporaryFailure("Blocklisted"));
		Check("retry: cooldown skip is permanent", !SendLedger.IsTemporaryFailure("Skipped (cooldown)"));
		Check("retry: a timeout is temporary", SendLedger.IsTemporaryFailure("Timeout waiting for WhatsApp"));
		Check("retry: signed out is temporary", SendLedger.IsTemporaryFailure("logged out"));
		Check("retry: no reason = temporary", SendLedger.IsTemporaryFailure(""));
	}

	// ----- account status -------------------------------------------------------------------------------------------

	private static void AccountStatusRulesTests()
	{
		DateTime now = new DateTime(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);
		AccountState state = new AccountState { Id = "1", HasSession = true };
		AccountStatusRules.Apply(state, new AccountProbe { PageReady = false }, now);
		Check("status: not started + saved session = connecting, never connected", state.Status == AccountStatus.Connecting);
		Check("health: not started = idle", AccountStatusRules.Health(state, now) == "idle");
		state.Started = true;
		AccountStatusRules.Apply(state, new AccountProbe { PageReady = true, Stage = WaStage.Loading }, now);
		Check("status: page loading = connecting", state.Status == AccountStatus.Connecting && AccountStatusRules.Health(state, now) == "working");
		AccountStatusRules.Apply(state, new AccountProbe { PageReady = true, Stage = WaStage.Ready }, now.AddSeconds(5));
		Check("status: connected only from a probe that saw the chats", state.Status == AccountStatus.Connected && AccountStatusRules.CanSend(state.Status));
		Check("health: connected + checked recently = good", AccountStatusRules.Health(state, now.AddSeconds(10)) == "good");
		Check("health: no check for over a minute = stale", AccountStatusRules.Health(state, now.AddSeconds(80)) == "stale");
		state.Number = "966500000001";
		AccountStatusRules.Apply(state, new AccountProbe { PageReady = true, Stage = WaStage.QrCode }, now.AddSeconds(20));
		Check("status: QR code = signed out, identity cleared", state.Status == AccountStatus.LoggedOut && state.Number == "" && !AccountStatusRules.CanSend(state.Status));
		Check("health: signed out needs the user", AccountStatusRules.Health(state, now.AddSeconds(21)) == "action");
		AccountStatusRules.Apply(state, new AccountProbe { PageReady = true, Stage = WaStage.Ready }, now.AddSeconds(30));
		Check("failing checks: one or two keep the status", !AccountStatusRules.ProbeFailed(state, now.AddSeconds(31)) && !AccountStatusRules.ProbeFailed(state, now.AddSeconds(32)) && state.Status == AccountStatus.Connected);
		bool changed = AccountStatusRules.ProbeFailed(state, now.AddSeconds(33));
		Check("failing checks: the third is no longer connected (never a false connected)", changed && state.Status == AccountStatus.Error && state.Detail == "not responding");
		Check("health: failing checks = failing", AccountStatusRules.Health(state, now.AddSeconds(34)) == "failing");
		AccountStatusRules.Apply(state, new AccountProbe { PageReady = true, Stage = WaStage.Ready }, now.AddSeconds(40));
		Check("recovery: a good check resets the failures and reconnects", state.ProbeFailures == 0 && state.Status == AccountStatus.Connected);
		AccountState stuck = new AccountState { Id = "2", HasSession = true, Started = true, Since = now };
		AccountStatusRules.Apply(stuck, new AccountProbe { PageReady = true, Stage = WaStage.Unknown }, now);
		AccountStatusRules.Apply(stuck, new AccountProbe { PageReady = true, Stage = WaStage.Unknown }, now.AddSeconds(AccountStatusRules.StuckSeconds + 5));
		Check("stuck connecting -> error not responding (reloaded)", stuck.Status == AccountStatus.Error && stuck.Detail == "not responding" && AccountStatusRules.Health(stuck, now.AddSeconds(AccountStatusRules.StuckSeconds + 6)) == "recovering", stuck.Status + " " + stuck.Detail);
		AccountState other = new AccountState { Id = "3", HasSession = true, Started = true };
		AccountStatusRules.Apply(other, new AccountProbe { PageReady = true, Stage = WaStage.OtherWindow }, now);
		Check("open in another window = error, needs the user", other.Status == AccountStatus.Error && AccountStatusRules.Health(other, now) == "action");
		Check("number from a WhatsApp id", AccountStatusRules.NumberFromWid("966500000001@c.us") == "966500000001");
	}

	// ----- queue --------------------------------------------------------------------------------------------------

	private static void QueueClaimAndPerAccount()
	{
		SendQueue queue = new SendQueue(Path.Combine(root, "queue.db"));
		List<SendTarget> targets = Enumerable.Range(0, 6).Select(i => new SendTarget("+966 5" + (10000000 + i), "C" + i)).ToList();
		SendJournal journal = queue.Begin("camp1", "contacts", "Test", "{}", targets);
		Check("claim: first claim of a recipient succeeds", journal.BeforeSend(0, "a"));
		SendJournal second = queue.Begin("camp1", "contacts", "Test", "", targets);
		Check("claim: a second claim (another run, a resume) is refused: never twice", !second.BeforeSend(0, "b"));
		journal.After(0, SendQueue.Sent, "Success", "hi");
		journal.BeforeSend(1, "a"); journal.After(1, SendQueue.Sent, "Success", "hi");
		journal.BeforeSend(2, "b"); journal.After(2, SendQueue.Sent, "Success", "hi");
		journal.BeforeSend(3, "b"); journal.After(3, SendQueue.Failed, "Timeout", "");
		journal.BeforeSend(4, "c"); journal.After(4, SendQueue.Sent, "Success", "hi");
		// Ticks are kept under the run's own id (monitor id), keyed by digits only.
		queue.RecordMessage("run1", "966510000000", "k0", 1);
		queue.RecordMessage("run1", "966510000001", "k1", 1);
		queue.RecordMessage("run1", "966510000002", "k2", 1);
		queue.ApplyAcks(new[] { new KeyValuePair<string, int>("k0", 3), new KeyValuePair<string, int>("k2", 2) });
		Dictionary<string, AccountProgress> map = queue.ProgressByAccount("camp1", "run1");
		Check("per account: sent", map["a"].Sent == 2 && map["b"].Sent == 1 && map["c"].Sent == 1);
		Check("per account: failed", map["b"].Failed == 1 && map["a"].Failed == 0);
		Check("per account: delivered / read from WhatsApp's ticks", map["a"].Delivered == 1 && map["a"].Read == 1 && map["b"].Delivered == 1 && map["b"].Read == 0, map["a"].Delivered + "/" + map["a"].Read + " " + map["b"].Delivered);
		Check("per account: ticks not followed -> tracked 0", map["c"].Tracked == 0);
		Check("per account: pending recipients have no account", !map.ContainsKey(""));
		Dictionary<string, int[]> counts = queue.CountByAccount("camp1");
		Check("count by account agrees", counts["a"][0] == 2 && counts["b"][1] == 1);
		queue.SetPaused("camp1", true);
		Check("paused state persisted", new SendQueue(Path.Combine(root, "queue.db")).IsPaused("camp1"));
	}
}
