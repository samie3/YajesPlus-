using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using YajesPlus;
using YajesPlus.StoreApp;

// 1.0.30: free 3-day trial on every device. Pure rules (TrialLogic) with the Store allowance (StoreLogic), and source
// checks of where the app uses them.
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
			failures.Add(name);
			Report.AppendLine("- FAILED: " + name + (detail.Length > 0 ? " -> " + detail : ""));
		}
	}

	private static string Root()
	{
		string dir = AppContext.BaseDirectory;
		while (dir != null && !File.Exists(Path.Combine(dir, "YajesPlus.csproj")))
		{
			dir = Path.GetDirectoryName(dir);
		}
		return dir ?? Directory.GetCurrentDirectory();
	}

	private static string Read(string relative)
	{
		string path = Path.Combine(Root(), relative.Replace('/', Path.DirectorySeparatorChar));
		return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
	}

	// What a user of each edition gets at a moment: full app opens the workspace? Store messages left today?
	private static bool FullAppOpens(bool key, TrialLogic.Status trial) => TrialLogic.WorkspaceAllowed(key, false, trial.Active);

	private static int StoreRemaining(bool key, TrialLogic.Status trial, int usedToday) => StoreLogic.Remaining(TrialLogic.StoreNoDailyCap(key, trial.Active), usedToday);

	private static int Main()
	{
		const string device = "3f1d2c9a0b8e7d6c5b4a39281706f5e4d3c2b1a0";
		DateTime day0 = new DateTime(2026, 12, 27, 9, 0, 0, DateTimeKind.Utc);

		// ---- day 0: first start on a new device ------------------------------------------------------------------
		TrialLogic.Status fresh = TrialLogic.Evaluate(new string[] { null, "" }, device, day0);
		Check("day 0: no record anywhere starts the trial", fresh.State == TrialLogic.State.Fresh && fresh.Active, fresh.State.ToString());
		Check("day 0: 3 days left", fresh.DaysLeft == 3 && TrialLogic.TrialDays == 3, fresh.DaysLeft.ToString());
		Check("day 0: the trial is at least 3 days", TrialLogic.Length >= TimeSpan.FromDays(3));
		Check("day 0: full app opens without a key", FullAppOpens(false, fresh));
		Check("day 0: Store edition has no daily cap", StoreRemaining(false, fresh, 500) == int.MaxValue);
		string saved = TrialLogic.Format(fresh.StartUtc, day0, device);
		TrialLogic.Status again = TrialLogic.Evaluate(new[] { saved, saved }, device, day0.AddMinutes(5));
		Check("day 0: the saved record is read back as the same trial", again.State == TrialLogic.State.Active && again.StartUtc == day0, again.State + " " + again.StartUtc.ToString("o"));

		// ---- day 2.9 ---------------------------------------------------------------------------------------------
		DateTime d29 = day0.AddDays(2.9);
		TrialLogic.Status mid = TrialLogic.Evaluate(new[] { saved, TrialLogic.Format(day0, day0.AddDays(2), device) }, device, d29);
		Check("day 2.9: still active", mid.Active && mid.State == TrialLogic.State.Active, mid.State.ToString());
		Check("day 2.9: 1 day left, about 3 hours", mid.DaysLeft == 1 && mid.HoursLeft == 3, mid.DaysLeft + " / " + mid.HoursLeft);
		Check("day 2.9: full app opens without a key", FullAppOpens(false, mid));
		Check("day 2.9: Store edition has no daily cap (100 sent today)", StoreRemaining(false, mid, 100) == int.MaxValue);
		Check("day 2.1: 1 day left rounds up to 1", TrialLogic.Evaluate(new[] { saved }, device, day0.AddDays(2.1)).DaysLeft == 1);
		Check("day 0.9: 3 days left (2.1 rounded up)", TrialLogic.Evaluate(new[] { saved }, device, day0.AddDays(0.9)).DaysLeft == 3);
		Check("day 1.5: 2 days left", TrialLogic.Evaluate(new[] { saved }, device, day0.AddDays(1.5)).DaysLeft == 2);

		// ---- day 3 and later: the full app asks for a key; the Store edition locks sending (owner, 27 Dec 2026: nothing free after the trial)
		foreach (double days in new[] { 3.0, 3.0001, 4, 30 })
		{
			TrialLogic.Status over = TrialLogic.Evaluate(new[] { saved }, device, day0.AddDays(days));
			string at = "day " + days.ToString(System.Globalization.CultureInfo.InvariantCulture);
			Check(at + ": trial ended", !over.Active && over.State == TrialLogic.State.Ended && over.DaysLeft == 0, over.State.ToString());
			Check(at + ": full app asks for a key", !FullAppOpens(false, over));
			Check(at + ": Store edition sending is locked (nothing sent today yet)", StoreRemaining(false, over, 0) == 0);
			Check(at + ": Store edition sending is locked (7 sent today)", StoreRemaining(false, over, 7) == 0);
			Check(at + ": Store edition is locked, not a daily allowance", !TrialLogic.StoreNoDailyCap(false, over.Active));
		}
		TrialLogic.Status ended = TrialLogic.StatusAt(day0, day0, day0.AddDays(3).AddSeconds(1));
		Check("a trial that ends while the app is open ends on time (StatusAt)", !ended.Active);
		Check("the Store edition still opens after the trial (contacts, templates, history, backup stay; sending locked)", TrialLogic.WorkspaceAllowed(false, true, false));
		Check("Store edition has nothing free after the trial after the trial", StoreLogic.FreeDailyMessages == 0);

		// ---- key entered --------------------------------------------------------------------------------------------
		Check("key entered during the trial: full app opens", FullAppOpens(true, mid));
		Check("key entered after the trial: full app opens", FullAppOpens(true, ended));
		Check("key entered after the trial: Store edition has no daily cap", StoreRemaining(true, ended, 999) == int.MaxValue);
		Check("key entered on day 0: Store edition has no daily cap", StoreRemaining(true, fresh, 0) == int.MaxValue);
		Check("key entered on day 30: Store edition sending unlocked", StoreRemaining(true, TrialLogic.Evaluate(new[] { saved }, device, day0.AddDays(30)), 0) == int.MaxValue);

		// ---- tampering ------------------------------------------------------------------------------------------------
		string edited = saved.Replace(day0.Ticks.ToString(), day0.AddDays(10).Ticks.ToString());
		TrialLogic.Status tampered = TrialLogic.Evaluate(new[] { edited }, device, day0.AddDays(5));
		Check("an edited start date gives no new trial", !tampered.Active && tampered.State == TrialLogic.State.Tampered, tampered.State.ToString());
		Check("a record from another PC gives no new trial", !TrialLogic.Evaluate(new[] { saved }, "another-device", day0).Active);
		Check("garbage instead of the record gives no new trial", !TrialLogic.Evaluate(new[] { "hello" }, device, day0).Active);
		Check("deleting one of the two copies keeps the start", TrialLogic.Evaluate(new[] { null, saved }, device, day0.AddDays(3.5)).State == TrialLogic.State.Ended);
		string later = TrialLogic.Format(day0.AddDays(5), day0.AddDays(5), device);
		Check("the earliest valid start wins (a newer copy does not restart it)", TrialLogic.Evaluate(new[] { later, saved }, device, day0.AddDays(5.5)).State == TrialLogic.State.Ended);
		Check("an edited copy next to a valid one: the valid one counts", TrialLogic.Evaluate(new[] { edited, saved }, device, day0.AddDays(1)).State == TrialLogic.State.Active);
		string seenLate = TrialLogic.Format(day0, day0.AddDays(6), device);
		TrialLogic.Status back = TrialLogic.Evaluate(new[] { seenLate }, device, day0.AddDays(1));
		Check("the clock set back after the trial gives no new trial", !back.Active && back.State == TrialLogic.State.ClockBack, back.State.ToString());
		Check("the clock set before the start gives no trial", TrialLogic.Evaluate(new[] { saved }, device, day0.AddDays(-2)).State == TrialLogic.State.ClockBack);
		TrialLogic.Status slack = TrialLogic.Evaluate(new[] { saved }, device, day0.AddHours(-2));
		Check("a clock a little behind (time zone fix) keeps the trial, never longer than 3 days", slack.Active && slack.Left <= TrialLogic.Length);
		Check("records are signed (not plain dates)", saved.Split('|').Length == 4 && saved.Split('|')[3].Length == 64);

		// ---- where the app uses it --------------------------------------------------------------------------------------
		string session = Read("YajesPlus/LicenseSession.cs");
		Check("full app: the workspace opens during the trial (LicenseSession.CanOpenWorkspace)", session.Contains("TrialClock.Active") && session.Contains("TrialLogic.WorkspaceAllowed"));
		string splash = Read("YajesPlus.Forms/FrmSplash.cs");
		Check("full app: the splash opens the workspace during the trial instead of the activation screen", Regex.IsMatch(splash, @"valid \|\| Edition\.Store \|\| trial"));
		string program = Read("YajesPlus/Program.cs");
		Check("the trial is read in the start-up background task (before the licence check)", program.IndexOf("TrialClock.Load()", StringComparison.Ordinal) > 0 && program.IndexOf("TrialClock.Load()", StringComparison.Ordinal) < program.IndexOf("return LicenseControl.CheckLicenseFile()", StringComparison.Ordinal));
		string store = Read("YajesPlus/YajesForm.StoreEdition.cs");
		Check("Store edition: no daily cap during the trial (StoreUnlocked)", store.Contains("TrialLogic.StoreNoDailyCap(StoreKeyActive, TrialClock.Active)"));
		Check("Store edition: the state says key vs trial", store.Contains("unlocked = StoreKeyActive") && store.Contains("trial = TrialClock.ForWeb()"));
		Check("Store edition: the state says sending is locked after the trial", store.Contains("locked = !StoreUnlocked"));
		Check("Store edition: a send after the trial is refused with the trial-ended text and the contact info", Regex.IsMatch(store, @"Your free trial has ended\. To keep using Yajes Plus, get an activation key from us\. Contact us: "" \+ StoreLogic\.SupportSite \+ "" or "" \+ StoreLogic\.SupportEmail") && store.Contains("انتهت التجربة المجانية. لمتابعة استخدام ياجس بلس احصل على مفتاح تفعيل منّا. تواصل معنا: "));
		// Every send path is locked after the trial (owner, 27 Dec 2026): a new send (also a reminder / scheduled send,
		// which starts through StoreSessionStart), Resume, the assisted wa.me step and the Cloud API loop.
		Check("Store edition: one lock rule (no key and no trial = locked)", store.Contains("private static bool StoreSendLocked => !StoreUnlocked && StoreLogic.FreeDailyMessages == 0;"));
		Check("Store edition: a new send is refused after the trial", Regex.IsMatch(store, @"private object StoreSessionStart\(JObject payload\)[\s\S]{0,600}StoreThrowIfSendLocked\(\);"));
		Check("Store edition: reminders / scheduled sends start only through StoreSessionStart", Regex.Matches(store, @"StoreSessionStart\(reminder\.Draft").Count == 2);
		Check("Store edition: Resume is refused after the trial", Regex.IsMatch(store, @"private WebCommandResult StoreSessionResume\(\)\s*\{\s*StoreSession session = StoreCurrentSession\(\);\s*StoreThrowIfSendLocked\(\);"));
		Check("Store edition: the assisted wa.me step is refused after the trial (also for a person already opened)", store.Contains("if (StoreSendLocked || (!item.Counted && StoreLogic.Remaining(StoreUnlocked, db.UsedToday()) <= 0))"));
		Check("Store edition: the Cloud API loop stops after the trial before each message", Regex.IsMatch(store, @"session\.Index = index;\s*if \(StoreSendLocked\)\s*\{\s*session\.Status = ""limit"";\s*session\.Problem = StoreFreeLimitText\(\);\s*break;"));
		string storeTexts = store + Read("YajesPlus/WebUI/store.js") + Read("YajesPlus/WebUI/activate.js");
		Check("Store edition: no buy / free tier / daily allowance wording", !Regex.IsMatch(storeTexts, @"\bbuy\b|اشترِ|اشتر مفتاح|25 ?/ ?day|25 a day|25 messages|free mode|25 رسالة", RegexOptions.IgnoreCase), string.Join(", ", Regex.Matches(storeTexts, @"\bbuy\b|اشترِ|25 ?/ ?day|25 a day|free mode", RegexOptions.IgnoreCase).Cast<Match>().Select(m => m.Value)));
		string clock = Read("YajesPlus/TrialClock.cs");
		Check("the trial makes no network call", !Regex.IsMatch(clock, @"WebRequest|HttpClient|WebClient|GetMyIP|CheckLicense"));
		Check("the trial is kept in two places (licence folder and HKCU)", clock.Contains("licenseFolderPath") && clock.Contains("Registry.CurrentUser") && clock.Contains("MachineGuid"));
		Check("the test helper can only end the trial", clock.Contains("internal static void EndForTests") && !Regex.IsMatch(clock, @"Reset|Extend", RegexOptions.IgnoreCase));
		string maps = Read("YajesPlus/GoogleMaps/MapsCommands.cs");
		Check("full app: the Maps helper works during the trial", maps.Contains("TrialClock.Active"));

		// ---- pages: days left in Arabic and English ---------------------------------------------------------------------
		string i18n = Read("YajesPlus/WebUI/i18n-ux26.js");
		foreach (string key in new[] { "trial.chip", "trial.chipEnded", "trial.tip", "trial.tipEnded", "trial.enterKey" })
		{
			Check("workspace text " + key + " in English and Arabic", Regex.Matches(i18n, Regex.Escape("\"" + key + "\":")).Count == 2);
		}
		string app = Read("YajesPlus/WebUI/app.js");
		Check("workspace top bar shows the days left and opens the activation screen", app.Contains("function renderTrialChip") && app.Contains("\"license.activate\""));
		string bridge = Read("YajesPlus/YajesForm.WebBridge.cs");
		Check("workspace state carries the trial and the activation command exists", bridge.Contains("trial = TrialClock.ForWeb()") && bridge.Contains("case \"license.activate\":"));
		string activate = Read("YajesPlus/WebUI/activate.js");
		Check("activation screen: days left, continue, and ended texts in both languages", Regex.Matches(activate, "trialActive:").Count == 2 && Regex.Matches(activate, "trialEnded:").Count == 2 && Regex.Matches(activate, "trialEndedStore:").Count == 2);
		string storeJs = Read("YajesPlus/WebUI/store.js");
		Check("Store page: trial texts", storeJs.Contains("\"trial.active\"") && storeJs.Contains("\"trial.ended\"") && storeJs.Contains("\"trial.about\""));
		string words = string.Join("\n", new[] { i18n, activate, storeJs }.Select(s => string.Join("\n", Regex.Matches(s, "trial[A-Za-z.]*\"?:\\s*(\\{[^}]*\\}|\"[^\"]*\")").Cast<Match>().Select(m => m.Value))));
		Check("trial wording never says bulk / spam / mass / blast / unlimited", !Regex.IsMatch(words, @"\b(bulk|spam|mass|blast|unlimited)\b|جماعي|سبام|غير محدود", RegexOptions.IgnoreCase), words.Length.ToString());
		Check("trial wording found to check", words.Length > 400, words.Length.ToString());

		Console.WriteLine(Report.ToString());
		string title = failures.Count == 0 ? "### Free 3-day trial PASSED (" + passed + ")" : "### Free 3-day trial FAILED (" + failures.Count + " of " + (passed + failures.Count) + ")";
		Console.WriteLine(title);
		string report = Environment.GetEnvironmentVariable("TRIAL_TEST_REPORT");
		if (!string.IsNullOrEmpty(report))
		{
			File.WriteAllText(report, title + "\n\n" + Report, Encoding.UTF8);
		}
		return failures.Count == 0 ? 0 : 1;
	}
}
