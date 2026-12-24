using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using YajesPlus.Mac.Accounts;
using YajesPlus.Mac.Bridge;
using YajesPlus.Mac.Data;
using YajesPlus.Mac.Scheduling;
using YajesPlus.Mac.Sending;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Tests;

/// <summary>1.0.25 parity checks: contacts database and Saudi dedup, several accounts with reroute, message versions,
/// scheduling that survives a restart, and a plain answer for every Windows-only command.</summary>
internal static partial class Program
{
	private static bool Ok(JObject answer) => answer?.Value<bool>("ok") == true;

	private static string Error(JObject answer) => answer?.Value<string>("error") ?? "";

	private static void SqliteCompat()
	{
		Check(System.Data.SQLite.SQLiteConnection.Translate("Data Source=/x/contacts.db;Version=3;Pooling=False;") == "Data Source=/x/contacts.db;Pooling=False", "Windows SQLite connection string works with the Mac SQLite");
	}

	private static async Task ContactsDatabase()
	{
		FreshData("contacts");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		// One person written five ways (Saudi local, international, 00, spaced, Arabic digits) is one contact.
		JObject paste = await Call(router, host, "paste-contacts", new { text = "0501234567 Ali\n+966 50 123 4567\n00966501234567\n٠٥٠١٢٣٤٥٦٧\n966501234567\n0551112222 Sara\nhello" });
		Check(Ok(paste) && paste["data"].Value<int>("added") == 2, "paste: 0501234567 / +966 50 / 00966 / Arabic digits / 966 are one contact (2 added): " + paste?["data"]);
		Check(router.ContactBook.Count() == 2, "contacts.db holds 2 people");
		JObject again = await Call(router, host, "paste-contacts", new { text = "+966501234567" });
		Check(Ok(again) && again["data"].Value<int>("added") == 0, "pasting a saved number again adds nobody");
		JObject state = await Call(router, host, "get-state");
		JArray contacts = state?["data"]?["state"]?["contacts"] as JArray;
		Check(contacts != null && contacts.Count == 2 && contacts[0].Value<string>("phone") == "+966501234567" && contacts[0].Value<string>("name") == "Ali", "state lists the contacts (+E.164, name)");
		long row = contacts?[1]?.Value<long>("rowIndex") ?? -1;
		JObject clash = await Call(router, host, "contact-update", new { rowIndex = row, phone = "0501234567", name = "Sara" });
		Check(!Ok(clash) && Error(clash).Contains("already"), "editing a contact to a number that exists is refused: " + Error(clash));
		JObject rename = await Call(router, host, "contact-update", new { rowIndex = row, phone = "0551112222", name = "Sara K" });
		Check(Ok(rename) && router.ContactBook.All().Any(c => c.Name == "Sara K"), "contact renamed");
		JObject view = await Call(router, host, "contacts-view.rows");
		Check(view?["data"]?.Value<int>("total") == 2, "contacts-view.rows answers every contact");
		JObject list = await Call(router, host, "audience.list-from-text", new { name = "VIP", text = "0501234567\n0533334444 New" });
		Check(Ok(list) && list["data"].Value<int>("count") == 2 && list["data"].Value<int>("addedToContacts") == 1, "a pasted list is saved and its new number added to contacts");
		JObject review = await Call(router, host, "review.campaign", new { recipients = new { mode = "pick", lists = new[] { list?["data"]?.Value<string>("id") }, add = new string[0], remove = new string[0] } });
		Check(review?["data"]?.Value<int>("total") == 2, "a campaign to a saved list counts its members");
		JObject block = await Call(router, host, "blocklist.save", new { numbers = new[] { "+966 53 333 4444" } });
		JObject reviewAll = await Call(router, host, "review.campaign", new { recipients = new { mode = "all" } });
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi" });
		reviewAll = await Call(router, host, "review.campaign", new { recipients = new { mode = "all" } });
		Check(Ok(block) && reviewAll?["data"]?["skipped"]?.Value<int>("optedOut") == 1 && reviewAll["data"].Value<int>("sendable") == 2, "All contacts: the blocked number is skipped (opted out): " + reviewAll?["data"]?["skipped"]);
		string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
		JObject export = await Call(router, host, "export-contacts");
		string path = export?["data"]?.Value<string>("path") ?? "";
		Check(Ok(export) && File.Exists(path) && File.ReadAllText(path).Contains("+966501234567,Ali"), "export writes a CSV with every contact");
		try
		{
			if (File.Exists(path) && !path.StartsWith(MacPaths.DataFolder, StringComparison.Ordinal))
			{
				File.Delete(path);
			}
		}
		catch (Exception)
		{
		}
		JObject delete = await Call(router, host, "contact-delete", new { rowIndex = row });
		Check(Ok(delete) && router.ContactBook.Count() == 2, "contact deleted");
		JObject gone = await Call(router, host, "contact-delete", new { rowIndex = row });
		Check(!Ok(gone) && Error(gone).Length > 0, "deleting it again says it is no longer there");
		Check(File.Exists(Path.Combine(MacPaths.DataFolder, "contacts.db")), "contacts.db is in the data folder");
	}

	private static async Task AccountsCommands()
	{
		FreshData("accounts");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		JObject state = await Call(router, host, "accounts.state");
		JArray list = state?["data"]?["accounts"] as JArray;
		Check(list != null && list.Count == 1 && list[0].Value<bool>("isDefault") && list[0].Value<string>("sessionId") == MacAccounts.LegacySession, "one default account at first (the preview's WhatsApp, same Chrome profile)");
		JObject empty = await Call(router, host, "add-account", new { name = "  " });
		Check(!Ok(empty) && Error(empty).Length > 0, "an account needs a name");
		JObject added = await Call(router, host, "add-account", new { name = "Sales" });
		Check(Ok(added), "second account added");
		JObject dup = await Call(router, host, "add-account", new { name = "sales" });
		Check(!Ok(dup) && Error(dup).Contains("already"), "the same name twice is refused");
		string second = added?["data"]?.Value<string>("sessionId") ?? "";
		Check(host.Posts.Any(p => p.Value<string>("type") == "mac-whatsapp" && p.Value<bool>("open") && p.Value<string>("accountName") == "Sales"), "the new account's QR panel opens");
		await Task.Delay(500);
		Check(host.Posts.Any(p => p.Value<string>("type") == "accounts" && (p["accounts"] as JArray)?.Count == 2), "the live account list is pushed (accounts event)");
		JObject info = await Call(router, host, "campaign.launch-info", new { audience = "contacts" });
		Check(info?["data"]?.Value<bool>("multiAccount") == true && (info["data"]["accounts"] as JArray)?.Count == 2, "launch panel offers both accounts");
		JObject delDefault = await Call(router, host, "delete-account", new { sessionId = MacAccounts.LegacySession });
		Check(!Ok(delDefault) && Error(delDefault).Contains("default"), "the default account cannot be deleted");
		JObject makeDefault = await Call(router, host, "set-default-account", new { id = router.Accounts.Find(second).Id });
		Check(Ok(makeDefault) && router.Accounts.Default.SessionId == second, "another account made default");
		JObject delOld = await Call(router, host, "delete-account", new { sessionId = MacAccounts.LegacySession });
		Check(Ok(delOld) && router.Accounts.List().Count == 1, "the old account deleted");
		JObject proxy = await Call(router, host, "account-save-proxy", new { sessionId = second });
		Check(!Ok(proxy) && Error(proxy).Contains("Mac"), "proxy per account: plain 'not on Mac' answer");
	}

	private static async Task MultiAccountReroute()
	{
		FreshData("reroute");
		TestHost host = new TestHost();
		Dictionary<string, FakeWhatsApp> pages = new Dictionary<string, FakeWhatsApp>();
		// Account 1 is linked; account 2 never signs in (its QR code is never scanned).
		WaSession.Factory = profile =>
		{
			FakeWhatsApp page = profile.Contains("Profiles") ? new FakeWhatsApp(TimeSpan.FromHours(1), 10) : new FakeWhatsApp(TimeSpan.FromSeconds(0.3), 10);
			lock (pages)
			{
				pages[profile] = page;
			}
			return page;
		};
		using Router router = new Router(host) { LicenseCheck = Task.FromResult(true), PaceOverride = SendingPace.Custom(0, 0, 100, 0, 0) };
		await Call(router, host, "ready");
		JObject added = await Call(router, host, "add-account", new { name = "Second" });
		string second = added?["data"]?.Value<string>("sessionId") ?? "";
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hello [NAME|friend]" });
		string box = string.Join("\n", Enumerable.Range(1, 6).Select(i => "05010000" + (10 + i).ToString()));
		JObject start = await Call(router, host, "campaign.start", new { recipients = new { text = box }, accounts = new[] { MacAccounts.LegacySession, second }, switchEvery = 2, when = "now" });
		Check(Ok(start), "campaign from two accounts started");
		JObject run = await WaitRun(router, host, r => r.Value<string>("state") == "finished", 40);
		Check(run?.Value<string>("state") == "finished" && run.Value<int>("sent") == 6, "every recipient sent although one account is signed out (rerouted): " + run?.Value<int>("sent"));
		JArray accounts = run?["accounts"] as JArray;
		Check(accounts != null && accounts.Count == 2, "the run card lists both sending accounts");
		JToken first = accounts?.FirstOrDefault(a => a.Value<string>("id") == router.Accounts.Find(MacAccounts.LegacySession).Id);
		Check(first?.Value<int>("sent") == 6, "the ready account sent all 6 (sent per account)");
		JObject report = await Call(router, host, "campaign-report.get", new { id = run?.Value<string>("id") });
		JArray rows = report?["data"]?["report"]?["rows"] as JArray;
		Check(rows != null && rows.All(r => r.Value<string>("sender") == "This Mac"), "each result row names the account that sent it");
		Check(router.SentToday(router.Accounts.Find(MacAccounts.LegacySession).Id) == 6, "sent today counted per account (send ledger)");
		// Delivered ticks per account: the pretend page reports 'delivered' for every message (read every ~8 s).
		JObject ticked = null;
		DateTime until = DateTime.UtcNow.AddSeconds(15);
		while (DateTime.UtcNow < until)
		{
			JObject r = await Call(router, host, "campaign-report.get", new { id = run?.Value<string>("id") });
			ticked = r?["data"]?["report"] as JObject;
			if (ticked?.Value<int?>("delivered") == 6)
			{
				break;
			}
			await Task.Delay(500);
		}
		JToken tally = (ticked?["accounts"] as JArray)?.FirstOrDefault();
		Check(ticked?.Value<int?>("delivered") == 6 && tally?.Value<int>("delivered") == 6, "delivered counts per account: " + ticked?["accounts"]);
		JObject busy = await Call(router, host, "delete-account", new { sessionId = second });
		Check(Ok(busy), "an account can be deleted once its campaign finished");
	}

	private static async Task MessageVersions()
	{
		FreshData("versions");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		await Call(router, host, "ready");
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "One" });
		await Call(router, host, "save-message", new { audience = "contacts", variant = 1, text = "Two" });
		JObject start = await Call(router, host, "campaign.start", new { recipients = new { text = "0501000011\n0501000012\n0501000013" }, rotate = true });
		JObject run = await WaitRun(router, host, r => r.Value<string>("state") == "finished", 30);
		JObject report = await Call(router, host, "campaign-report.get", new { id = run?.Value<string>("id") });
		List<string> texts = (report?["data"]?["report"]?["rows"] as JArray)?.Select(r => r.Value<string>("text")).ToList() ?? new List<string>();
		Check(Ok(start) && texts.SequenceEqual(new[] { "One", "Two", "One" }), "message versions are sent in turn: " + string.Join(",", texts));
		await Call(router, host, "campaign-run.close");
		JObject quick = await Call(router, host, "campaign.start", new { recipients = new { text = "0501000014\n0501000015" }, firstMessageOnly = true });
		JObject run2 = await WaitRun(router, host, r => r.Value<string>("state") == "finished" && r.Value<string>("id") != run?.Value<string>("id"), 30);
		JObject report2 = await Call(router, host, "campaign-report.get", new { id = run2?.Value<string>("id") });
		List<string> texts2 = (report2?["data"]?["report"]?["rows"] as JArray)?.Select(r => r.Value<string>("text")).ToList() ?? new List<string>();
		Check(Ok(quick) && texts2.All(t => t == "One"), "Send page (first message only) sends the first version: " + string.Join(",", texts2));
	}

	private static async Task Scheduling()
	{
		FreshData("schedule");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		await Call(router, host, "ready");
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Later [NAME|you]" });
		string at = DateTime.Now.AddDays(1).ToString("yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture);
		JObject scheduled = await Call(router, host, "campaign.start", new { recipients = new { text = "0501000021 Huda\n0501000022" }, when = "later", at, repeat = "daily", name = "Morning" });
		Check(Ok(scheduled) && scheduled["data"].Value<bool>("scheduled") && scheduled["data"].Value<string>("repeat") == "daily", "campaign scheduled (daily)");
		string id = scheduled?["data"]?.Value<string>("id") ?? "";
		JObject list = await Call(router, host, "schedules.list");
		JToken item = (list?["data"]?["schedules"] as JArray)?.FirstOrDefault(s => s.Value<string>("id") == id);
		Check(item?.Value<string>("status") == "PENDING" && item.Value<string>("name") == "Morning" && item.Value<string>("repeat") == "daily", "Scheduled list shows it (pending, daily)");
		Check((await router.SchedulerTickAsync()) == null, "not started before its time");
		// Its time comes while the app is open.
		ScheduleEntry entry = router.Schedules.Book.Find(id);
		router.Schedules.Book.Upsert(id, entry.Name, entry.Type, DateTime.UtcNow.AddSeconds(-5), entry.TimeZone, entry.Repeat, DateTime.Now, DateTime.UtcNow);
		string started = await router.SchedulerTickAsync();
		Check(started == id, "due schedule starts by itself");
		Check((await router.SchedulerTickAsync()) == null, "it never starts twice (claimed before it starts)");
		JObject run = await WaitRun(router, host, r => r.Value<string>("state") == "finished", 30);
		Check(run?.Value<int>("sent") == 2 && run.Value<bool>("scheduled"), "the scheduled campaign sent to both");
		JObject after = await Call(router, host, "schedules.list");
		JArray rows = after?["data"]?["schedules"] as JArray;
		Check(rows?.FirstOrDefault(s => s.Value<string>("id") == id)?.Value<string>("status") == "COMPLETED", "it shows as completed");
		Check(rows?.Count(s => s.Value<string>("status") == "PENDING" && s.Value<string>("repeat") == "daily") == 1, "a daily schedule queued its next run");
		JObject reportAnswer = await Call(router, host, "schedules.report", new { id });
		Check(Ok(reportAnswer) && (reportAnswer["data"].Value<string>("result") ?? "").Contains("Huda"), "the schedule's report lists who got it");
		string next = rows?.First(s => s.Value<string>("status") == "PENDING").Value<string>("id");
		JObject edit = await Call(router, host, "schedules.save", new { id = next, name = "Morning 2", date = DateTime.Now.AddDays(3).ToString("yyyy-MM-ddTHH:mm"), repeat = "once" });
		Check(Ok(edit) && router.Schedules.Book.Find(next).Repeat == "once", "a pending schedule can be edited");
		JObject del = await Call(router, host, "schedules.delete", new { id = next });
		Check(Ok(del) && router.Schedules.Load(next) == null, "a schedule can be deleted");
	}

	private static async Task ScheduleSurvivesRestart()
	{
		FreshData("restart");
		string id;
		{
			TestHost host = new TestHost();
			using Router router = NewRouter(host);
			await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi" });
			string at = DateTime.Now.AddHours(2).ToString("yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture);
			JObject scheduled = await Call(router, host, "campaign.start", new { recipients = new { text = "0501000031" }, when = "later", at });
			id = scheduled?["data"]?.Value<string>("id") ?? "";
			// The Mac was off when it came due.
			ScheduleEntry entry = router.Schedules.Book.Find(id);
			router.Schedules.Book.Upsert(id, entry.Name, entry.Type, DateTime.UtcNow.AddMinutes(-30), entry.TimeZone, entry.Repeat, DateTime.Now.AddMinutes(-30), DateTime.UtcNow);
		}
		{
			TestHost host = new TestHost();
			using Router router = NewRouter(host);
			Check(router.Schedules.Load(id) != null, "the schedule is still there after a restart");
			Check((await router.SchedulerTickAsync()) == null, "one missed while the app was closed does not start by surprise");
			JObject missed = await Call(router, host, "schedules.missed");
			Check((missed?["data"]?["missed"] as JArray)?.Any(m => m.Value<string>("id") == id) == true, "it is offered by the catch-up prompt");
			JObject listed = await Call(router, host, "schedules.list");
			Check((listed?["data"]?["schedules"] as JArray)?.FirstOrDefault(s => s.Value<string>("id") == id)?.Value<string>("status") == "MISSED", "it shows as missed");
			JObject catchup = await Call(router, host, "schedules.catchup", new { run = new[] { id }, skip = new string[0] });
			Check(catchup?["data"]?.Value<int>("queued") == 1, "Send now queues it");
			await Task.Delay(400);
			string started = router.Schedules.Book.Find(id)?.State == ScheduleEntry.Started ? id : await router.SchedulerTickAsync();
			Check(started == id, "and it starts");
			JObject run = await WaitRun(router, host, r => r.Value<string>("state") == "finished", 30);
			Check(run?.Value<int>("sent") == 1, "the missed campaign was sent once");
		}
	}

	private static async Task WindowsOnlyAnswers()
	{
		FreshData("winonly");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		JObject maps = await Call(router, host, "maps-state");
		Check(Ok(maps) && maps["data"]["engine"].Value<bool>("available") == false, "Leads page: the Maps engine is reported not available on the Mac (not faked)");
		JObject search = await Call(router, host, "maps-start", new { id = "x" });
		Check(!Ok(search) && Error(search).Contains("Windows"), "Maps search: a plain 'Windows app only' answer: " + Error(search));
		foreach (string type in new[] { "auto-reply.list", "broadcast.state", "warm-up.state", "google.connect", "group-finder.search", "whatsapp-sync.contacts", "save-buttons" })
		{
			JObject answer = await Call(router, host, type);
			Check(!Ok(answer) && Error(answer).Contains("Windows"), type + ": plain answer (" + Error(answer) + ")");
		}
		JObject warmOpen = await Call(router, host, "warm-up.accounts");
		Check(Ok(warmOpen) && warmOpen["data"]["accounts"] is JArray w && w.Count == 0, "accounts page: warm-up.accounts answers an empty list");
		JObject unknown = await Call(router, host, "something.new");
		Check(!Ok(unknown) && Error(unknown).Contains("Mac"), "an unknown command gets the 'not in the Mac version yet' answer");
		JObject groups = await Call(router, host, "campaign.start", new { audience = "groups" });
		Check(!Ok(groups) && Error(groups).Contains("groups"), "group campaigns: plain answer");
	}
}
