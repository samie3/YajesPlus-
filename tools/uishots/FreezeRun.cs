// 1.0.27 CI freeze test (CI only, never shipped). Reproduces the owner's PC on 24 Dec 2026, where Windows showed
// "Yajes Plus is not responding" on Contacts: an empty Contacts list, a WhatsApp contacts cache of many people, about
// 600 recent chats, a few hundred Google Maps leads with a daily "add new leads automatically" search, a contacts store
// with many saved people, and an inbox "saved numbers" file that holds WhatsApp LIDs (bug 2). It then opens Contacts
// and the other audience pages while a second thread asks the main window every 50 ms whether it still answers
// (SendMessageTimeout WM_NULL). Writes freeze.json: the longest time the window did not answer, every stall over
// 700 ms with the page open at the time, the app's own watchdog note (UiWatchdog) and, for stalls over 1.5 s, the
// window thread's stack. ui-evidence.ps1 fails the build when the window stopped answering for 3 s or more.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

internal static class FreezeRun
{
	private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

	[DllImport("user32.dll")]
	private static extern bool IsHungAppWindow(IntPtr hWnd);

	private static string outDir;
	private static StreamWriter log;
	private static Form main;
	private static IntPtr mainHandle;
	private static Thread uiThread;
	private static volatile string page = "start";
	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private static readonly List<string> Stalls = new List<string>();
	private static long maxStallMs;
	private static string maxStallPage = "";
	private static bool everHung;
	private static int contactsCount = -1;

	public static int Run(string dir, int contacts)
	{
		outDir = dir;
		Directory.CreateDirectory(outDir);
		log = new StreamWriter(Path.Combine(outDir, "freeze.log"), false, Encoding.UTF8) { AutoFlush = true };
		AppDomain.CurrentDomain.UnhandledException += (s, e) => Log("unhandled: " + e.ExceptionObject);
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		Application.ThreadException += (s, e) => Log("thread exception: " + e.Exception);
		Assembly app = typeof(YajesPlus.YajesForm).Assembly;
		Type program = app.GetType("YajesPlus.Program");
		Call(program, null, "PrepareSysFiles");
		Call(program, null, "PrepareDataFolders");
		YajesPlus.Strings.ReloadLanguage("Arabic");
		app.GetType("YajesPlus.LicenseSession").GetField("active", Any).SetValue(null, 1);
		try { Seed(app, contacts); } catch (Exception ex) { Log("seed failed: " + ex); }
		uiThread = Thread.CurrentThread;
		new Thread(() =>
		{
			Thread.Sleep(230000);
			Log("watchdog: still running after 230 s");
			Finish("watchdog");
			Environment.Exit(3);
		}) { IsBackground = true }.Start();
		main = new YajesPlus.YajesForm(new string[0]);
		main.Shown += async (s, e) =>
		{
			mainHandle = main.Handle;
			StartProbe();
			try { await Script(); }
			catch (Exception ex) { Log("script failed: " + ex); }
			Finish("done");
			Environment.Exit(0);
		};
		Application.Run(main);
		return 0;
	}

	// ---- Data like the owner's PC ----------------------------------------------------------------------------------

	private static void Seed(Assembly app, int contacts)
	{
		string sys = WASender.Config.GetSysFolderPath();
		Directory.CreateDirectory(sys);
		var rnd = new Random(27);
		// WhatsApp contacts cache (the Contacts page loads it when the list is empty).
		var rows = new JArray();
		for (int i = 0; i < contacts; i++) rows.Add(new JObject { ["number"] = "+9665" + (10000000 + i).ToString(), ["name"] = "جهة اتصال " + i });
		File.WriteAllText(Path.Combine(sys, "whatsapp-contacts.json"), new JObject { ["savedAt"] = DateTime.UtcNow.ToString("o"), ["rows"] = rows }.ToString(), new UTF8Encoding(false));
		// About 600 recent chats.
		var recent = new JArray();
		for (int i = 0; i < 600; i++) recent.Add(new JObject { ["Name"] = i % 7 == 0 ? "مجموعة " + i : "محادثة " + i, ["Phone"] = i % 7 == 0 ? "1203630" + i + "@g.us" : "+9665" + (20000000 + i), ["IsGroup"] = i % 7 == 0 });
		File.WriteAllText(Path.Combine(sys, "whatsapp-recent.json"), new JObject { ["savedAt"] = DateTime.UtcNow.ToString("o"), ["rows"] = recent }.ToString(), new UTF8Encoding(false));
		// Inbox saved numbers as 1.0.26 wrote them on the owner's PC: LIDs stored as "+<lid digits>", the phone in the
		// label, "[in]" and "<group>-in" labels, a name repeated by WhatsApp, and real Saudi numbers.
		var numbers = new JArray();
		string[] lids = { "136322379415602", "152093432217803", "62547659120775", "252793252249852", "22853638463708", "18524345000130", "242666424025108", "168216722694345" };
		string[] labels = { "+966 55 326 5524", "+1 (205) 249-5785", "[in]", "مجتمع رف الثقا-in", "أنس النجار TM (أنتيك) TM (أنتيك) TM (أنت", "[in]", "Sara", "+966 50 111 2233" };
		for (int i = 0; i < lids.Length; i++)
			numbers.Add(new JObject { ["number"] = "+" + lids[i], ["name"] = labels[i].StartsWith("[") ? "" : labels[i], ["direction"] = "in", ["count"] = 2, ["inCount"] = 2, ["outCount"] = 0, ["label"] = labels[i], ["firstSeen"] = DateTime.UtcNow.AddDays(-3).ToString("o"), ["lastSeen"] = DateTime.UtcNow.AddMinutes(-i * 7).ToString("o") });
		numbers.Add(new JObject { ["number"] = "+966571251400", ["name"] = "عميل", ["direction"] = "in", ["count"] = 1, ["inCount"] = 1, ["outCount"] = 0, ["label"] = "عميل", ["firstSeen"] = DateTime.UtcNow.AddDays(-1).ToString("o"), ["lastSeen"] = DateTime.UtcNow.AddMinutes(-3).ToString("o") });
		for (int i = 0; i < 400; i++)
			numbers.Add(new JObject { ["number"] = "+9665" + (30000000 + i), ["name"] = "رقم " + i, ["direction"] = i % 3 == 0 ? "out" : "in", ["count"] = 1, ["inCount"] = i % 3 == 0 ? 0 : 1, ["outCount"] = i % 3 == 0 ? 1 : 0, ["label"] = "رقم " + i, ["firstSeen"] = DateTime.UtcNow.AddDays(-5).ToString("o"), ["lastSeen"] = DateTime.UtcNow.AddHours(-i).ToString("o") });
		File.WriteAllText(Path.Combine(sys, "auto-numbers.json"), new JObject { ["numbers"] = numbers }.ToString(), new UTF8Encoding(false));
		// Contacts store: many people known to the store but not in the Contacts list (the list itself is empty).
		var store = new YajesPlus.Contacts.ContactStore(Path.Combine(sys, "contacts.db"));
		var people = new List<KeyValuePair<string, string>>();
		for (int i = 0; i < contacts; i++) people.Add(new KeyValuePair<string, string>("+9665" + (40000000 + i), "محفوظ " + i));
		Log("store seeded: " + store.SeedOutsideList(people, "list"));
		// Google Maps: 300 leads and one daily search with "add new leads automatically" that has not run for days.
		Type mapsType = app.GetType("YajesPlus.GoogleMaps.MapsStore");
		object maps = Activator.CreateInstance(mapsType, true);
		var places = new List<JObject>();
		for (int i = 0; i < 300; i++)
			places.Add(new JObject { ["title"] = "عيادة أسنان " + i, ["place_id"] = "freeze-" + i, ["category"] = "عيادة أسنان", ["address"] = "شارع " + i + "، العليا، الرياض 12211، السعودية", ["phone"] = i % 5 == 0 ? "" : "+966 11 " + (2000000 + i), ["review_rating"] = "4." + (i % 10), ["review_count"] = (i * 3).ToString() });
		Type jobType = app.GetType("YajesPlus.GoogleMaps.MapsJob");
		object job = Activator.CreateInstance(jobType, true);
		jobType.GetProperty("Id").SetValue(job, "freeze-job");
		jobType.GetProperty("Name").SetValue(job, "عيادات أسنان في الرياض");
		jobType.GetProperty("Queries").SetValue(job, new List<string> { "عيادات أسنان في الرياض" });
		jobType.GetProperty("Daily").SetValue(job, true);
		jobType.GetProperty("LastRunAt").SetValue(job, DateTime.UtcNow.AddDays(-3).ToString("o"));
		mapsType.GetMethod("SaveJob", Any).Invoke(maps, new[] { job });
		mapsType.GetMethod("UpsertPlaces", Any).Invoke(maps, new object[] { "freeze-job", "1", places });
		File.WriteAllText(Path.Combine(sys, "maps-autosync.json"), new JObject { ["jobs"] = new JObject { ["freeze-job"] = new JObject { ["on"] = true, ["list"] = "عيادات" } } }.ToString(), new UTF8Encoding(false));
		Log("seeded " + contacts + " cached WhatsApp contacts, 600 recent chats, " + numbers.Count + " saved numbers, " + contacts + " store contacts, 300 leads");
	}

	// ---- Responsiveness probe --------------------------------------------------------------------------------------

	private static void StartProbe()
	{
		new Thread(() =>
		{
			long lastOk = Clock.ElapsedMilliseconds;
			bool inStall = false;
			bool stackTaken = false;
			while (true)
			{
				IntPtr result;
				long before = Clock.ElapsedMilliseconds;
				IntPtr ok = SendMessageTimeout(mainHandle, 0 /* WM_NULL */, IntPtr.Zero, IntPtr.Zero, 0x0002 /* SMTO_ABORTIFHUNG */, 100, out result);
				long now = Clock.ElapsedMilliseconds;
				if (ok != IntPtr.Zero)
				{
					long gap = now - lastOk;
					if (inStall && gap >= 700)
					{
						lock (Stalls) Stalls.Add("{\"atMs\":" + (lastOk) + ",\"ms\":" + gap + ",\"page\":" + Str(page) + "}");
						Log("stall " + gap + " ms on " + page);
					}
					if (gap > maxStallMs) { maxStallMs = gap; maxStallPage = page; }
					lastOk = now;
					inStall = false;
					stackTaken = false;
				}
				else
				{
					inStall = true;
					long gap = now - lastOk;
					if (gap > maxStallMs) { maxStallMs = gap; maxStallPage = page; }
					if (IsHungAppWindow(mainHandle)) everHung = true;
					if (!stackTaken && gap >= 1500)
					{
						stackTaken = true;
						Log("window not answering for " + gap + " ms on " + page + "; app watchdog: " + YajesPlus.UiWatchdog.Current + "\n" + UiStack());
					}
				}
				Thread.Sleep(50);
			}
		}) { IsBackground = true, Name = "freeze probe" }.Start();
	}

#pragma warning disable 618
	private static string UiStack()
	{
		string text = "(stack not available)";
		var reader = new Thread(() =>
		{
			try
			{
				uiThread.Suspend();
				// Suspend only asks; a thread busy in native code reaches the suspended state a moment later.
				var wait = Stopwatch.StartNew();
				while ((uiThread.ThreadState & System.Threading.ThreadState.Suspended) == 0 && wait.ElapsedMilliseconds < 1500) Thread.Sleep(5);
				try { text = new StackTrace(uiThread, false).ToString(); }
				finally { uiThread.Resume(); }
			}
			catch (Exception ex) { text = "(stack: " + ex.Message + ")"; }
		}) { IsBackground = true };
		reader.Start();
		if (!reader.Join(3000)) text = "(stack timed out)";
		return text;
	}
#pragma warning restore 618

	// ---- Pages -----------------------------------------------------------------------------------------------------

	private static async Task Script()
	{
		object shell = Field(main, "webShell");
		await Until(() => shell != null && (bool)(Field(shell, "pageResponded") ?? false), 60000);
		Log(Clock.ElapsedMilliseconds + " ms workspace ready");
		await Js("try{localStorage.setItem('yajes.onboarding.v1','skipped-evidence');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}var b=document.querySelector('#modal-layer .modal-close, #modal-layer [data-modal-close]');if(b)b.click();");
		await Wait("home", 3000);
		await Open("contacts", 25000);
		Capture("freeze-contacts");
		await Open("recent-chats", 4000);
		Capture("freeze-recent");
		await Open("groups", 3000);
		await Open("leads", 6000);
		Capture("freeze-leads");
		await Open("saved-numbers", 5000);
		Capture("freeze-saved-numbers");
		await Open("contacts", 15000);
		Capture("freeze-contacts-again");
		object count = Call(main.GetType(), main, "ContactRowCount");
		contactsCount = count is int n ? n : -1;
		// Bug 2 evidence: what the saved numbers table holds now (numbers and labels as the page shows them).
		string table = await Js("(function(){var r=[];document.querySelectorAll('table tbody tr').forEach(function(tr){r.push(tr.innerText.replace(/\\s+/g,' ').trim())});return r.slice(0,20)})()");
		await Open("saved-numbers", 3000);
		table = await Js("(function(){var r=[];document.querySelectorAll('table tbody tr').forEach(function(tr){r.push(tr.innerText.replace(/\\s+/g,' ').trim())});return r.slice(0,20)})()");
		File.WriteAllText(Path.Combine(outDir, "freeze-saved-numbers.json"), string.IsNullOrEmpty(table) ? "[]" : table, new UTF8Encoding(false));
		Capture("freeze-saved-numbers-final");
	}

	private static async Task Open(string route, int waitMs)
	{
		page = route;
		Log(Clock.ElapsedMilliseconds + " ms open " + route);
		Call(main.GetType(), main, "OpenWebPage", route);
		await Wait(route, waitMs);
	}

	private static async Task Wait(string what, int ms)
	{
		page = what;
		await Task.Delay(ms);
	}

	private static void Finish(string how)
	{
		try
		{
			string stalls;
			lock (Stalls) stalls = string.Join(",", Stalls);
			string watchLog = "";
			try { if (File.Exists(YajesPlus.UiWatchdog.LogFile)) { watchLog = File.ReadAllText(YajesPlus.UiWatchdog.LogFile); File.Copy(YajesPlus.UiWatchdog.LogFile, Path.Combine(outDir, "freeze-ui-stalls.log"), true); } } catch { }
			string json = "{\"how\":" + Str(how) + ",\"maxStallMs\":" + maxStallMs + ",\"maxStallPage\":" + Str(maxStallPage) + ",\"hung\":" + (everHung ? "true" : "false")
				+ ",\"contactsInList\":" + contactsCount + ",\"longestTrackedMs\":" + YajesPlus.UiWatchdog.LongestMs + ",\"longestTracked\":" + Str(YajesPlus.UiWatchdog.LongestName)
				+ ",\"stalls\":[" + stalls + "]}";
			File.WriteAllText(Path.Combine(outDir, "freeze.json"), json);
			Log("freeze: " + json);
			if (watchLog.Length > 0) Log("ui-stalls.log:\n" + watchLog);
		}
		catch (Exception ex) { Log("finish failed: " + ex); }
	}

	// ---- Helpers ---------------------------------------------------------------------------------------------------

	private static void Capture(string name)
	{
		try
		{
			int pid = Process.GetCurrentProcess().Id;
			foreach (IntPtr h in Native.TopWindows(pid)) Shot.Save(h, outDir, name);
		}
		catch (Exception ex) { Log("capture: " + ex.Message); }
	}

	private static string Str(string s) { return Json.Str(s); }

	private static void Log(string s) { try { lock (log) log.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + s); Console.WriteLine(s); } catch { } }

	private static object Call(Type type, object target, string method, params object[] args)
	{
		try
		{
			MethodInfo m = type.GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length);
			return m.Invoke(target, args);
		}
		catch (Exception ex)
		{
			Log(method + " failed: " + (ex.InnerException ?? ex).Message);
			return null;
		}
	}

	private static object Field(object target, string name)
	{
		Type t = target.GetType();
		while (t != null)
		{
			FieldInfo f = t.GetField(name, Any);
			if (f != null) return f.GetValue(target);
			t = t.BaseType;
		}
		return null;
	}

	private static async Task Until(Func<bool> condition, int timeoutMs)
	{
		var w = Stopwatch.StartNew();
		while (!condition() && w.ElapsedMilliseconds < timeoutMs) await Task.Delay(100);
	}

	private static async Task<string> Js(string script)
	{
		try
		{
			object shell = Field(main, "webShell");
			object view = shell == null ? null : Field(shell, "webView");
			object core = view == null ? null : view.GetType().GetProperty("CoreWebView2").GetValue(view);
			if (core == null) return "";
			var task = (Task<string>)core.GetType().GetMethod("ExecuteScriptAsync").Invoke(core, new object[] { script });
			return await task ?? "";
		}
		catch (Exception ex)
		{
			Log("script: " + (ex.InnerException ?? ex).Message);
			return "";
		}
	}
}
