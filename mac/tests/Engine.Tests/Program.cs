using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YajesPlus.Mac.Bridge;
using YajesPlus.Mac.Sending;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Tests;

internal sealed class TestHost : IAppHost
{
	public readonly ConcurrentQueue<JObject> Posts = new ConcurrentQueue<JObject>();

	public string File = null;

	public string Clipboard = "";

	public void Post(string json) => Posts.Enqueue(JObject.Parse(json));

	public Task<string> PickFileAsync(string title, string[] extensions) => Task.FromResult(File);

	public string ReadClipboard() => Clipboard;

	public void Minimize() { }

	public void ToggleMaximize() { }

	public void Close() { }

	public void OpenExternal(string url) { }

	public void OpenFolder(string path) { }
}

internal static partial class Program
{
	private static int failures;

	private static int passed;

	private static readonly string RepoRoot = FindRepoRoot();

	private static string FindRepoRoot()
	{
		string dir = AppContext.BaseDirectory;
		while (dir != null && !File.Exists(Path.Combine(dir, "YajesPlus.csproj")))
		{
			dir = Path.GetDirectoryName(dir);
		}
		return dir ?? throw new InvalidOperationException("Repository root not found");
	}

	private static void Check(bool ok, string what)
	{
		if (ok)
		{
			passed++;
			Console.WriteLine("ok    " + what);
		}
		else
		{
			failures++;
			Console.WriteLine("FAIL  " + what);
		}
	}

	private static int counter;

	private static async Task<JObject> Call(Router router, TestHost host, string type, object payload = null, string page = "index.html")
	{
		string id = "t" + Interlocked.Increment(ref counter);
		await router.HandleAsync(JsonConvert.SerializeObject(new { id, type, payload = payload ?? new { }, page }));
		DateTime until = DateTime.UtcNow.AddSeconds(10);
		while (DateTime.UtcNow < until)
		{
			JObject found = host.Posts.FirstOrDefault(p => p.Value<string>("type") == "bridgeResponse" && p.Value<string>("id") == id);
			if (found != null)
			{
				return found;
			}
			await Task.Delay(20);
		}
		return null;
	}

	private static void FreshData(string name)
	{
		string folder = Path.Combine(Path.GetTempPath(), "yajes-mac-tests", name + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
		MacPaths.Override(folder);
		MacSettings.Reload();
		SentHistory.Reset();
	}

	private static async Task<int> Main()
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		CampaignRunner.ArabicText = () => false;
		try
		{
			PacePresetsMatchWindows();
			await NumbersParse();
			ImportFiles();
			ServerInjection();
			CdpValues();
			LicenceAnswers();
			await WhatsAppSessionStages();
			await FullRun();
			await PauseResume();
			await CancelWhileWaiting();
			await CrashRecovery();
			await ActivationPage();
			// 1.0.25 parity
			SqliteCompat();
			await ContactsDatabase();
			await AccountsCommands();
			await MultiAccountReroute();
			await MessageVersions();
			await Scheduling();
			await ScheduleSurvivesRestart();
			await WindowsOnlyAnswers();
			// 1.0.28: parity with Windows 1.0.26 / 1.0.27
			await SmartLists();
			await RemovedContactsRestore();
			await NoDoubleSend();
			await PlainErrors();
		}
		catch (Exception ex)
		{
			failures++;
			Console.WriteLine("FAIL  unexpected exception: " + ex);
		}
		Console.WriteLine();
		Console.WriteLine(failures == 0 ? "All " + passed + " Mac engine checks passed." : failures + " of " + (passed + failures) + " Mac engine checks FAILED.");
		string report = Environment.GetEnvironmentVariable("MAC_TEST_REPORT");
		if (!string.IsNullOrEmpty(report))
		{
			File.WriteAllText(report, "### Mac engine tests\n\n" + (failures == 0 ? "All " + passed + " checks passed.\n" : failures + " failed, " + passed + " passed.\n"));
		}
		return failures == 0 ? 0 : 1;
	}

	private static void PacePresetsMatchWindows()
	{
		string source = File.ReadAllText(Path.Combine(RepoRoot, "YajesPlus", "CampaignLogic.cs"));
		foreach (string preset in new[] { "Safe", "Normal", "Fast" })
		{
			Match m = Regex.Match(source, @"Preset = " + preset + @", WaitFrom = (\d+), WaitTo = (\d+), PauseEvery = (\d+), PauseFrom = (\d+), PauseTo = (\d+)");
			SendingPace mac = SendingPace.FromPreset(preset.ToLowerInvariant());
			Check(m.Success && int.Parse(m.Groups[1].Value) == mac.WaitFrom && int.Parse(m.Groups[2].Value) == mac.WaitTo && int.Parse(m.Groups[3].Value) == mac.PauseEvery && int.Parse(m.Groups[4].Value) == mac.PauseFrom && int.Parse(m.Groups[5].Value) == mac.PauseTo,
				"pace '" + preset + "' matches the Windows app (CampaignLogic.cs)");
		}
		Check(SendingPace.FromPreset("").Preset == SendingPace.Safe, "unknown pace falls back to Careful");
	}

	private static async Task NumbersParse()
	{
		FreshData("numbers");
		TestHost host = new TestHost();
		using Router router = new Router(host);
		JObject r = await Call(router, host, "numbers.parse", new { text = "0501234567 Ahmed\n+966 55 987 6543, Sara\n٠٥٠١٢٣٤٥٦٧\n00966501112233\n555-0100" });
		JObject data = r?["data"] as JObject;
		List<string> numbers = data?["numbers"]?.Select(n => n.Value<string>("number")).ToList() ?? new List<string>();
		Check(data != null && data.Value<int>("count") == 3, "numbers.parse counts 3 different numbers (got " + data?.Value<int>("count") + ")");
		Check(numbers.Contains("966501234567") && numbers.Contains("966559876543") && numbers.Contains("966501112233"), "local, spaced and 00-prefixed numbers get 966");
		Check(data != null && data.Value<int>("duplicates") == 1, "Arabic-digit copy counted as a repeat");
		Check(data?["numbers"]?.First(n => n.Value<string>("number") == "966501234567").Value<string>("name") == "Ahmed", "name next to the number kept");
		await Call(router, host, "save-advanced", new { countryCode = "971" });
		r = await Call(router, host, "numbers.parse", new { text = "0501234567" });
		Check(r?["data"]?["numbers"]?.First?.Value<string>("number") == "971501234567", "country code from settings (971)");
		JObject bad = await Call(router, host, "save-advanced", new { countryCode = "abc" });
		Check(bad?.Value<bool>("ok") == false, "invalid country code refused");
		host.Clipboard = "0501234567";
		r = await Call(router, host, "numbers.clipboard");
		Check(r?["data"]?.Value<string>("text") == "0501234567", "numbers.clipboard reads the clipboard");
		r = await Call(router, host, "something.unknown");
		Check(r?.Value<bool>("ok") == false && (r.Value<string>("error") ?? "").Contains("Mac version"), "unknown command answers 'not in the Mac version yet'");
	}

	private static void ImportFiles()
	{
		FreshData("import");
		string samples = Path.Combine(RepoRoot, "tools", "tests", "import-files", "samples");
		foreach (string file in new[] { "contacts.xlsx", "contacts.xls", "google.csv", "contacts.vcf", "numbers.txt", "contacts.json", "arabic-1256.csv" })
		{
			JObject result = JObject.FromObject(Router.ReadNumbersFile(Path.Combine(samples, file)));
			string text = result.Value<string>("text") ?? "";
			Check(result.Value<int>("count") > 0 && text.StartsWith("+", StringComparison.Ordinal), "import " + file + ": " + result.Value<int>("count") + " number(s)");
		}
	}

	private static void ServerInjection()
	{
		string web = Path.Combine(RepoRoot, "YajesPlus", "WebUI");
		using WebServer server = new WebServer(web, Path.Combine(RepoRoot, "mac", "web"));
		string html = server.Inject(File.ReadAllText(Path.Combine(web, "index.html")));
		Check(html.IndexOf("mac-shim.js", StringComparison.Ordinal) < html.IndexOf("app.js", StringComparison.Ordinal), "mac-shim.js is loaded before app.js");
		Check(html.IndexOf("mac.css", StringComparison.Ordinal) > html.IndexOf("send20.css", StringComparison.Ordinal), "mac.css comes after the page's styles");
		Check(html.Contains("token:null"), "no HTTP bridge token in app mode");
	}

	private static void CdpValues()
	{
		Check(ChromeWhatsApp.ReadValue(new Dictionary<string, object> { ["result"] = new Dictionary<string, object> { ["type"] = "string", ["value"] = "{\"dom\":\"qr\"}" } }) == "{\"dom\":\"qr\"}", "DevTools string value read as is");
		Check(ChromeWhatsApp.ReadValue(new Dictionary<string, object> { ["result"] = new Dictionary<string, object> { ["type"] = "undefined" } }) == null, "undefined is null");
		Check(ChromeWhatsApp.ReadValue("{\"result\":{\"type\":\"number\",\"value\":3}}") == "3", "number value as JSON");
		Check(ChromeWhatsApp.ReadValue(new Dictionary<string, object> { ["result"] = new Dictionary<string, object> { ["type"] = "object" }, ["exceptionDetails"] = new Dictionary<string, object>() }) == null, "script error is null");
	}

	private static void LicenceAnswers()
	{
		Check(MacLicense.FirstPartTrue("{\"status\":true,\"message\":\"ok\",\"data\":null,\"lic_response\":\"abc\"}"), "licence answer with status true accepted (Windows rule)");
		Check(!MacLicense.FirstPartTrue("{\"status\":false,\"message\":\"Invalid\"}"), "licence answer with status false refused");
	}

	private static async Task WhatsAppSessionStages()
	{
		FreshData("session");
		WaSession.Factory = _ => new FakeWhatsApp(TimeSpan.FromSeconds(1.5), 10);
		using WaSession session = new WaSession();
		List<string> stages = new List<string>();
		session.Changed += () => { lock (stages) { if (stages.LastOrDefault() != session.Stage) stages.Add(session.Stage); } };
		session.Start();
		bool sawQr = false;
		DateTime until = DateTime.UtcNow.AddSeconds(10);
		while (DateTime.UtcNow < until && !session.IsReady)
		{
			if (session.Stage == WaSession.Qr && session.QrImage != null)
			{
				sawQr = true;
			}
			await Task.Delay(50);
		}
		Check(sawQr, "QR code offered while WhatsApp is not linked");
		Check(session.IsReady && session.Connection == "connected", "linked: wa-js and the bridge loaded, ready to send");
		lock (stages)
		{
			Check(stages.Contains(WaSession.Starting) && stages.Contains(WaSession.Qr) && stages.IndexOf(WaSession.Qr) < stages.IndexOf(WaSession.Ready), "stages in order: " + string.Join(" > ", stages));
		}
		WaSession.Factory = _ => throw new InvalidOperationException("no Chrome");
		using WaSession broken = new WaSession();
		broken.Start();
		until = DateTime.UtcNow.AddSeconds(5);
		while (DateTime.UtcNow < until && broken.Stage != WaSession.Failed)
		{
			await Task.Delay(50);
		}
		Check(broken.Stage == WaSession.Failed && broken.ErrorCode == "chrome", "Chrome that cannot start is reported (error 'chrome')");
	}

	private static Router NewRouter(TestHost host, double qrSeconds = 0.3)
	{
		WaSession.Factory = _ => new FakeWhatsApp(TimeSpan.FromSeconds(qrSeconds), 20);
		return new Router(host) { LicenseCheck = Task.FromResult(true), PaceOverride = SendingPace.Custom(0, 0, 3, 1, 1) };
	}

	private static async Task<JObject> WaitRun(Router router, TestHost host, Func<JObject, bool> until, int seconds = 30)
	{
		DateTime end = DateTime.UtcNow.AddSeconds(seconds);
		JObject run = null;
		while (DateTime.UtcNow < end)
		{
			JObject state = await Call(router, host, "campaign-run.state");
			run = state?["data"]?["run"] as JObject;
			if (run != null && until(run))
			{
				return run;
			}
			await Task.Delay(100);
		}
		return run;
	}

	private static async Task FullRun()
	{
		FreshData("run");
		TestHost host = new TestHost();
		using Router router = NewRouter(host, qrSeconds: 2);
		JObject ready = await Call(router, host, "ready");
		Check(ready?["data"]?["state"]?.Value<string>("platform") == "mac", "ready answers the state (platform mac)");
		JObject noMessage = await Call(router, host, "campaign.start", new { recipients = new { text = "0501234567" } });
		Check(noMessage?.Value<bool>("ok") == false, "no message: start refused");
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hello [NAME|friend], {hi|hello}" });
		string box = "0501000001 Ahmed\n0501000000 Ghost\n0501000999 Flaky\n0501000998 Unsure\n0501000002\n0501000001";
		JObject review = await Call(router, host, "review.campaign", new { recipients = new { text = box } });
		JObject rd = review?["data"] as JObject;
		Check(rd != null && rd.Value<int>("sendable") == 5 && rd["skipped"].Value<int>("duplicate") == 1, "review: 5 will get it, 1 repeat skipped");
		Check(rd?["preview"]?.Value<string>("text")?.StartsWith("Hello Ahmed, ") == true, "review preview fills [NAME] and spintax: " + rd?["preview"]?.Value<string>("text"));
		JObject past = await Call(router, host, "campaign.start", new { recipients = new { text = box }, when = "later", at = "2020-01-01T10:00" });
		Check(past?.Value<bool>("ok") == false && (past.Value<string>("error") ?? "").Contains("later than now"), "a schedule in the past is refused with a plain message");
		JObject start = await Call(router, host, "campaign.start", new { recipients = new { text = box }, when = "now" });
		Check(start?.Value<bool>("ok") == true, "campaign.start accepted");
		JObject again = await Call(router, host, "campaign.start", new { recipients = new { text = box } });
		Check(again?.Value<bool>("ok") == false, "a second send while one runs is refused");
		JObject run = await WaitRun(router, host, r => r.Value<string>("state") == "finished");
		Check(run?.Value<string>("state") == "finished", "run finished");
		Check(run != null && run.Value<int>("sent") == 2 && run.Value<int>("failed") == 3 && run.Value<int>("total") == 5, "outcomes: 2 sent, 3 failed (got " + run?.Value<int>("sent") + "/" + run?.Value<int>("failed") + ")");
		Check(host.Posts.Any(p => p.Value<string>("type") == "campaign-run" && p["run"]?.Value<string>("state") == "running"), "progress pushed as campaign-run messages");
		Check(host.Posts.Any(p => p.Value<string>("type") == "mac-whatsapp" && p.Value<string>("stage") == "qr"), "QR stage pushed to the page");
		JObject notSent = await Call(router, host, "campaign-run.not-sent");
		List<string> targets = notSent?["data"]?["targets"]?.Select(t => t.Value<string>("target")).ToList() ?? new List<string>();
		Check(targets.Count == 1 && targets[0] == "966501000999", "send again: only the one that never reached WhatsApp (not 'not on WhatsApp', not 'unconfirmed') [" + string.Join(",", targets) + "]");
		JObject state = await Call(router, host, "campaign-run.state");
		JArray rows = state?["data"]?["rows"] as JArray;
		JToken ahmed = rows?.FirstOrDefault(r => r.Value<string>("target") == "966501000001");
		Check(ahmed != null && ahmed.Value<string>("outcome") == "sent" && ahmed.Value<string>("text").StartsWith("Hello Ahmed, "), "row: Ahmed sent with his name filled in");
		Check(rows?.FirstOrDefault(r => r.Value<string>("target") == "966501000000")?.Value<string>("reason") == "ContactNotFound", "row: not on WhatsApp");
		Check(rows?.FirstOrDefault(r => r.Value<string>("target") == "966501000998")?.Value<string>("reason") == "Failed", "row: unconfirmed send is 'Failed' (never resent) " + rows?.FirstOrDefault(r => r.Value<string>("target") == "966501000998"));
		JObject reports = await Call(router, host, "campaign-report.list");
		string reportId = reports?["data"]?["reports"]?.First?.Value<string>("id");
		JObject report = await Call(router, host, "campaign-report.get", new { id = reportId });
		Check(report?["data"]?["report"]?.Value<int>("sent") == 2 && (report["data"]["report"]["rows"] as JArray)?.Count == 5, "saved report readable (Full results)");
		await Call(router, host, "campaign-run.close");
		JObject second = await Call(router, host, "review.campaign", new { recipients = new { text = "0501000001\n0501000003" } });
		Check(second?["data"]?["skipped"]?.Value<int>("recent") == 1 && second["data"].Value<int>("sendable") == 1, "skip numbers already sent: Ahmed skipped the second time");
		await Call(router, host, "save-skip-sent", new { enabled = false });
		second = await Call(router, host, "review.campaign", new { recipients = new { text = "0501000001\n0501000003" } });
		Check(second?["data"]?.Value<int>("sendable") == 2, "skip turned off: both get it");
	}

	private static async Task PauseResume()
	{
		FreshData("pause");
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		router.PaceOverride = SendingPace.Custom(1, 1, 0, 0, 0);
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi" });
		await Call(router, host, "campaign.start", new { recipients = new { text = "0501000001\n0501000002\n0501000003\n0501000004" } });
		await WaitRun(router, host, r => r.Value<int>("sent") >= 1);
		await Call(router, host, "campaign-run.pause");
		JObject paused = await WaitRun(router, host, r => r.Value<string>("state") == "paused", 10);
		Check(paused?.Value<string>("state") == "paused", "pause takes effect");
		int sentAtPause = paused?.Value<int>("sent") ?? -1;
		await Task.Delay(2500);
		JObject still = await WaitRun(router, host, r => true, 2);
		Check(still?.Value<int>("sent") == sentAtPause, "nothing is sent while paused");
		await Call(router, host, "campaign-run.resume");
		JObject done = await WaitRun(router, host, r => r.Value<string>("state") == "finished", 20);
		Check(done?.Value<int>("sent") == 4, "resume: the rest is sent once each");
	}

	private static async Task CancelWhileWaiting()
	{
		FreshData("cancel");
		TestHost host = new TestHost();
		using Router router = NewRouter(host, qrSeconds: 60);
		await Call(router, host, "save-message", new { audience = "contacts", variant = 0, text = "Hi" });
		await Call(router, host, "campaign.start", new { recipients = new { text = "0501000001\n0501000002" } });
		JObject waiting = await WaitRun(router, host, r => r.Value<string>("state") == "waiting" && r.Value<string>("connection") == "signin", 10);
		Check(waiting?.Value<string>("connection") == "signin", "run waits for the QR scan (connection 'signin')");
		JObject stop = await Call(router, host, "campaign-run.stop");
		Check(stop?["data"]?.Value<bool>("cancelled") == true, "stop before anything was sent cancels the run");
		JObject after = await Call(router, host, "campaign-run.state");
		Check(after?["data"]?["run"]?.Value<bool>("active") == false, "no run left after cancelling");
		Check(Directory.GetFiles(MacPaths.RunsFolder).Length == 0, "a cancelled run leaves no report");
	}

	private static async Task CrashRecovery()
	{
		FreshData("crash");
		CampaignRun run = new CampaignRun { Id = CampaignRun.NewId(DateTime.Now), Name = "Crash", Message = "Hi", State = "running", StartedAt = DateTime.UtcNow };
		run.Targets.Add(new RunTarget { Index = 0, Target = "966501000001", State = RunTarget.Done, Outcome = "sent", Reason = "Success" });
		run.Targets.Add(new RunTarget { Index = 1, Target = "966501000002", State = RunTarget.Sending });
		run.Targets.Add(new RunTarget { Index = 2, Target = "966501000003", State = RunTarget.Pending });
		run.Save();
		TestHost host = new TestHost();
		using Router router = NewRouter(host);
		JObject state = await Call(router, host, "campaign-run.state");
		JObject info = state?["data"]?["run"] as JObject;
		Check(info?.Value<string>("state") == "stopped", "an interrupted run shows as stopped after a restart");
		JArray rows = state?["data"]?["rows"] as JArray;
		Check(rows?.FirstOrDefault(r => r.Value<string>("target") == "966501000002")?.Value<string>("reason") == "Interrupted", "the one being sent when the app stopped is 'Interrupted'");
		JObject notSent = await Call(router, host, "campaign-run.not-sent");
		List<string> targets = notSent?["data"]?["targets"]?.Select(t => t.Value<string>("target")).ToList() ?? new List<string>();
		Check(targets.SequenceEqual(new[] { "966501000003" }), "send again after a crash: never the interrupted one, never the sent one");
	}

	private static async Task ActivationPage()
	{
		FreshData("activation");
		TestHost host = new TestHost();
		using Router router = new Router(host) { LicenseCheck = Task.FromResult(false) };
		JObject ready = await Call(router, host, "ready", null, "activate.html");
		Check(ready?["data"]?["links"]?.Value<string>("site") == "https://yaajes.com", "activation page gets the links");
		JObject empty = await Call(router, host, "activate", new { key = "" }, "activate.html");
		Check(empty?["data"]?.Value<string>("code") == "invalid", "empty key: invalid");
		string id = "gate";
		await router.HandleAsync(JsonConvert.SerializeObject(new { id, type = "ready", payload = new { }, page = "index.html" }));
		await Task.Delay(200);
		Check(host.Posts.Any(p => p.Value<string>("type") == "mac-navigate" && p.Value<string>("url") == "activate.html") && !host.Posts.Any(p => p.Value<string>("id") == id), "main page without activation goes to the activation page (same gate as Windows)");
	}
}
