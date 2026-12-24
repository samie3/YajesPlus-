using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;
using YajesPlus.Mac.Bridge;

namespace YajesPlus.Mac.Tests;

/// <summary>1.0.28 parity with Windows 1.0.26/1.0.27: smart lists (audience.rule-*), removed contacts kept and restored
/// (contacts-store.*), one message per person (no double send by the Saudi number), plain error messages, and an answer
/// for every command the shared pages send.</summary>
internal static partial class Program
{
	private const string NotOnMacText = "not in the Mac version yet";

	private static KeyValuePair<string, string> Person(string phone, string name) => new KeyValuePair<string, string>(phone, name);

	private static async Task SmartLists()
	{
		FreshData("smart");
		TestHost host = new TestHost();
		using (Router router = NewRouter(host))
		{
			string[] cities = { "Riyadh", "Jeddah", "riyadh " };
			router.ContactBook.Add(new[] { Person("0501234567", "Ali"), Person("0551112222", "Sara"), Person("0533334444", "Omar") }, "file", "test", i => cities[i]);
			JObject facets = await Call(router, host, "audience.rule-facets");
			JToken riyadh = (facets?["data"]?["cities"] as JArray)?.FirstOrDefault(c => c.Value<string>("value").Trim().Equals("Riyadh", StringComparison.OrdinalIgnoreCase));
			Check(Ok(facets) && riyadh?.Value<int>("count") == 2 && facets["data"].Value<int>("total") == 3, "smart lists: rule-facets lists the cities with counts (Riyadh / riyadh folded: 2): " + facets?["data"]?["cities"]);
			JObject preview = await Call(router, host, "audience.rule-preview", new { rule = new { city = "Riyadh" } });
			Check(Ok(preview) && preview["data"].Value<int>("count") == 2 && (preview["data"]["sample"] as JArray)?.Count == 2, "smart lists: rule-preview counts who matches now (2)");
			JObject empty = await Call(router, host, "audience.rule-preview", new { rule = new { } });
			Check(!Ok(empty) && Error(empty).Contains("at least one condition"), "smart lists: no condition gets a plain answer: " + Error(empty));
			JObject saved = await Call(router, host, "audience.rule-save", new { id = "", name = "Riyadh", rule = new { city = "Riyadh" } });
			string id = saved?["data"]?.Value<string>("id") ?? "";
			JToken listState = (saved?["data"]?["state"]?["lists"] as JArray)?.FirstOrDefault(l => l.Value<string>("id") == id);
			Check(Ok(saved) && saved["data"].Value<int>("count") == 2 && listState?["rule"]?.Value<string>("city") == "Riyadh", "smart lists: rule-save saves the list with its conditions (audience.state shows the rule)");
			JObject handAdd = await Call(router, host, "audience.list-add", new { id, phones = new[] { "0599999999" } });
			Check(!Ok(handAdd) && Error(handAdd).Contains("smart list"), "smart lists: adding people by hand is refused with a plain answer");
			JObject handRemove = await Call(router, host, "audience.list-remove", new { id, phones = new[] { "0501234567" } });
			Check(!Ok(handRemove) && Error(handRemove).Contains("smart list"), "smart lists: taking people out by hand is refused too");
			JObject clash = await Call(router, host, "audience.rule-save", new { id = "", name = "riyadh", rule = new { city = "Jeddah" } });
			Check(!Ok(clash) && Error(clash).Contains("already exists"), "smart lists: a taken name is refused");
			// A new contact that matches joins the list by itself, right before a send.
			router.ContactBook.Add(new[] { Person("0544445555", "Huda") }, "file", "test", _ => "Riyadh");
			await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi" });
			JObject review = await Call(router, host, "review.campaign", new { recipients = new { mode = "pick", lists = new[] { id }, add = new string[0], remove = new string[0] } });
			Check(review?["data"]?.Value<int>("sendable") == 3, "smart lists: a new matching contact is in the list at send time (3): " + review?["data"]);
			JObject edited = await Call(router, host, "audience.rule-save", new { id, name = "Jeddah people", rule = new { city = "Jeddah" } });
			Check(Ok(edited) && edited["data"].Value<string>("id") == id && edited["data"].Value<int>("count") == 1, "smart lists: editing the conditions and the name keeps the same list");
			JObject words = await Call(router, host, "audience.rule-preview", new { rule = new { text = "huda" } });
			Check(words?["data"]?.Value<int>("count") == 1, "smart lists: words match the name");
		}
		using (Router reopened = NewRouter(host))
		{
			ContactList list = reopened.ContactBook.Lists().Lists.FirstOrDefault(l => l.Name == "Jeddah people");
			Check(list?.Rule != null && list.Rule.City == "Jeddah", "smart lists: the conditions are kept after a restart (contact-lists.json)");
		}
	}

	private static async Task RemovedContactsRestore()
	{
		FreshData("restore");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		await Call(router, host, "paste-contacts", new { text = "0501234567 Ali\n0551112222 Sara\n0533334444 Omar" });
		long ali = router.ContactBook.All().First(c => c.Name == "Ali").Row;
		long sara = router.ContactBook.All().First(c => c.Name == "Sara").Row;
		JObject delete = await Call(router, host, "contact-delete", new { rowIndex = ali });
		JObject store = await Call(router, host, "contacts-store.state");
		Check(Ok(delete) && store?["data"]?.Value<int>("removed") == 1 && store["data"].Value<int>("inList") == 2 && store["data"].Value<bool>("saving") && store["data"].Value<string>("error") == "",
			"restore: a removed contact is kept (contacts-store.state: 2 in the list, 1 removed): " + store?["data"]);
		JObject view = await Call(router, host, "contacts-view.rows");
		Check(view?["data"]?.Value<int>("total") == 2, "restore: the removed contact is not in the Contacts table");
		JObject all = await Call(router, host, "review.campaign", new { recipients = new { mode = "all" } });
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi" });
		all = await Call(router, host, "review.campaign", new { recipients = new { mode = "all" } });
		Check(all?["data"]?.Value<int>("sendable") == 2, "restore: All contacts does not include the removed one");
		JObject clear = await Call(router, host, "clear-contacts");
		store = await Call(router, host, "contacts-store.state");
		Check(Ok(clear) && router.ContactBook.Count() == 0 && store?["data"]?.Value<int>("removed") == 3, "restore: Clear keeps every contact as removed (3)");
		JObject restore = await Call(router, host, "contacts-store.restore");
		Check(Ok(restore) && restore["data"].Value<int>("restored") == 3 && restore["data"].Value<int>("count") == 3 && router.ContactBook.All().Any(c => c.Name == "Ali"), "restore: Restore removed brings all 3 back with their names");
		JObject none = await Call(router, host, "contacts-store.restore");
		Check(Ok(none) && none["data"].Value<int>("restored") == 0, "restore: nothing removed, nothing restored");
		await Call(router, host, "contact-delete", new { rowIndex = ali });
		JObject paste = await Call(router, host, "paste-contacts", new { text = "+966 50 123 4567" });
		Check(Ok(paste) && paste["data"].Value<int>("added") == 1 && router.ContactBook.Count() == 3 && router.ContactBook.RemovedCount() == 0, "restore: pasting a removed number puts it back in the list");
		await Call(router, host, "contact-delete", new { rowIndex = ali });
		JObject edit = await Call(router, host, "contact-update", new { rowIndex = sara, phone = "0501234567", name = "Sara" });
		Check(Ok(edit) && router.ContactBook.RemovedCount() == 0 && router.ContactBook.All().Any(c => c.E164 == "966501234567" && c.Name == "Sara"), "restore: a contact edited to a removed number takes its place: " + Error(edit));
		JObject inList = await Call(router, host, "contact-update", new { rowIndex = sara, phone = "0533334444", name = "Sara" });
		Check(!Ok(inList) && Error(inList).Contains("already"), "restore: editing to a number still in the list is refused");
		// Opted out stays opted out after removal.
		await Call(router, host, "blocklist.save", new { numbers = new string[0] });
		router.ContactBook.Store.SetOptOut("966533334444", true);
		long omar = router.ContactBook.All().First(c => c.Name == "Omar").Row;
		await Call(router, host, "contact-delete", new { rowIndex = omar });
		Check(router.ContactBook.DoNotSend().Contains("966533334444"), "restore: an opted-out contact removed from the list is still never sent to");
	}

	private static async Task NoDoubleSend()
	{
		FreshData("dedupe");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		await Call(router, host, "ready");
		Check(Router.SendKey("0501234567") == "966501234567" && new[] { "501234567", "966501234567", "+966 50 123 4567", "00966501234567", "٠٥٠١٢٣٤٥٦٧" }.All(n => Router.SendKey(n) == "966501234567"),
			"no double send: 05.., 5.., 966.., +966, 00966 and Arabic digits are one number");
		router.ContactBook.Add(new[] { Person("0501234567", "Ali"), Person("0502222222", "Badr") }, "file", "test", _ => "Riyadh");
		JObject manual = await Call(router, host, "audience.list-create", new { name = "Manual", phones = new[] { "0501234567", "0503333333" } });
		JObject smart = await Call(router, host, "audience.rule-save", new { id = "", name = "Riyadh", rule = new { city = "Riyadh" } });
		string manualId = manual?["data"]?.Value<string>("id");
		string smartId = smart?["data"]?.Value<string>("id");
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi [NAME|there]" });
		object recipients = new { mode = "pick", lists = new[] { manualId, smartId }, add = new[] { "00966501234567", "+966 50 333 3333", "966502222222" }, remove = new string[0] };
		JObject review = await Call(router, host, "review.campaign", new { recipients });
		Check(review?["data"]?.Value<int>("sendable") == 3, "no double send: manual list + smart list + typed numbers, each person once (3): " + review?["data"]);
		JObject box = await Call(router, host, "review.campaign", new { recipients = new { text = "0501234567\n966501234567\n+966 50 123 4567\n00966501234567\n0502222222" } });
		Check(box?["data"]?.Value<int>("sendable") == 2, "no double send: the numbers box sends each person once (2)");
		JObject start = await Call(router, host, "campaign.start", new { recipients, when = "now" });
		JObject run = await WaitRun(router, host, r => r.Value<string>("state") == "finished");
		Check(Ok(start) && run?.Value<int>("sent") == 3 && run.Value<int>("total") == 3, "no double send: the run sent 3 messages to 3 people (got " + run?.Value<int>("sent") + "/" + run?.Value<int>("total") + ")");
		JObject rows = await Call(router, host, "campaign-run.state");
		List<string> targets = (rows?["data"]?["rows"] as JArray)?.Select(r => r.Value<string>("target")).ToList() ?? new List<string>();
		Check(targets.Count == targets.Distinct().Count() && targets.Count(t => t == "966501234567") == 1, "no double send: 966501234567 got exactly one message");

		// Campaign report export (Windows campaign-report.export): CSV on the Mac.
		JObject reports = await Call(router, host, "campaign-report.list");
		string reportId = reports?["data"]?["reports"]?.First?.Value<string>("id");
		JObject excel = await Call(router, host, "campaign-report.export", new { id = reportId, format = "xlsx" });
		Check(!Ok(excel) && Error(excel).Contains("CSV"), "report export: Excel asks for CSV in plain words: " + Error(excel));
		JObject csv = await Call(router, host, "campaign-report.export", new { id = reportId, format = "csv" });
		string path = csv?["data"]?.Value<string>("path") ?? "";
		string[] lines = File.Exists(path) ? File.ReadAllLines(path) : new string[0];
		Check(Ok(csv) && lines.Length == 4 && lines.Skip(1).All(l => l.StartsWith("+9665", StringComparison.Ordinal)) && lines.Any(l => l.Contains(",Ali,") && l.Contains("Sent")), "report export: CSV with a line per recipient: " + string.Join(" | ", lines));
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception)
		{
		}
		Check(Router.CsvCell("=HYPERLINK(1)") == "'=HYPERLINK(1)" && Router.CsvCell("+966501234567") == "+966501234567" && Router.CsvCell("a,b") == "\"a,b\"", "report export: formula cells are written as text, numbers keep their +");
	}

	private static async Task PlainErrors()
	{
		FreshData("errors");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		string generic = Router.GenericError;
		Check(Router.PlainError(new InvalidOperationException("Give the list a name.")) == "Give the list a name.", "plain errors: the app's own message is shown as it is");
		Check(Router.PlainError(new InvalidOperationException("Sequence contains no elements")) == generic, "plain errors: a .NET message is replaced by the plain one");
		Check(Router.PlainError(new ArgumentException("Value cannot be null.", "payload")) == generic, "plain errors: '(Parameter ...)' text is replaced");
		Check(Router.PlainError(new NullReferenceException()) == generic, "plain errors: a crash says try again / restart");
		Check(Router.PlainError(new System.Net.Http.HttpRequestException("No such host is known.")).Contains("internet"), "plain errors: no internet is said plainly");
		Check(Router.PlainError(new TimeoutException()).Contains("isn't answering"), "plain errors: a time-out says the app isn't answering");
		Check(Router.PlainError(new SqliteException("database is locked", 5)).Contains("busy"), "plain errors: a locked contacts database says try again in a few seconds");
		Check(Router.PlainError(new IOException("Disk full")).Contains("free space"), "plain errors: a file that can't be written says so");
		Check(Router.PlainError(new InvalidOperationException(new string('x', 300))) == generic, "plain errors: very long text is replaced");
		await Call(router, host, "set-language", new { language = "ar" });
		Check(Router.PlainError(new NullReferenceException()) == "لم تنجح العملية. حاول مرة أخرى، وإذا تكرر ذلك أعد تشغيل يجيس بلس.", "plain errors: Arabic wording is the shared helper's (err.generic)");
		await Call(router, host, "set-language", new { language = "en" });

		// Every command the shared pages send gets an answer from the Mac, and a failure is in plain words.
		Regex technical = new Regex(@"exception|stack ?trace|object reference|nullreference|sqlite|hresult|system\.[a-z]|\bat [A-Z][\w.]+\(|0x[0-9a-f]{6,}|is not a function|cannot read propert|undefined|unexpected token|json|socket|webview2?|\(parameter '", RegexOptions.IgnoreCase);
		HashSet<string> skip = new HashSet<string>(StringComparer.Ordinal) { "ready", "open-whatsapp", "campaign-run.connect", "campaign-run.show-whatsapp", "testsend.send", "campaign.start", "accounts.connect-all", "accounts.connect", "accounts.add" };
		List<string> commands = WebUiCommands().Where(c => !skip.Contains(c) && !c.StartsWith("store.", StringComparison.Ordinal)).ToList();
		List<string> silent = new List<string>();
		List<string> technicalAnswers = new List<string>();
		foreach (string command in commands)
		{
			JObject answer = await Call(router, host, command);
			if (answer == null)
			{
				silent.Add(command);
			}
			else if (!Ok(answer) && (technical.IsMatch(Error(answer)) || Error(answer).Length == 0))
			{
				technicalAnswers.Add(command + ": " + Error(answer));
			}
		}
		Check(commands.Count > 150 && silent.Count == 0, "every command of the shared pages gets an answer (" + commands.Count + " checked; silent: " + string.Join(", ", silent) + ")");
		Check(technicalAnswers.Count == 0, "no command answers with technical text: " + string.Join(" | ", technicalAnswers));
		foreach (string command in new[] { "audience.rule-facets", "audience.rule-preview", "audience.rule-save", "contacts-store.state", "contacts-store.restore", "campaign-report.export" })
		{
			JObject answer = await Call(router, host, command);
			Check(answer != null && !Error(answer).Contains(NotOnMacText), command + " is served on the Mac (not 'not in the Mac version yet')");
		}
	}

	/// <summary>The bridge commands the shared web interface sends (YajesPlus/WebUI/*.js, pages/*.js).</summary>
	private static List<string> WebUiCommands()
	{
		string web = Path.Combine(RepoRoot, "YajesPlus", "WebUI");
		HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
		Regex send = new Regex(@"(?:bridge\.send|bridge\.request|sendBridge|\.send)\(\s*""([a-z][a-z0-9.-]+)""");
		foreach (string file in Directory.GetFiles(web, "*.js", SearchOption.AllDirectories))
		{
			foreach (Match match in send.Matches(File.ReadAllText(file)))
			{
				found.Add(match.Groups[1].Value);
			}
		}
		return found.OrderBy(c => c, StringComparer.Ordinal).ToList();
	}
}
