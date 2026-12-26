// CI-only evidence tool (never packaged, never installed): captures real window screenshots of Yajes Plus.
//   UiShots.exe watch <pid> <outDir> <prefix> <seconds>
//       Watches the top-level windows of a running YajesPlus.exe, saves each one (PrintWindow, screen copy fallback)
//       when it first settles and again at the end, and writes <prefix>-windows.json with the time from process
//       start to the first visible window (first paint) and the process memory at the end.
//   UiShots.exe setlang <English|Arabic>
//       Sets the interface language in the user's general settings file, the way Settings does.
//   UiShots.exe gate <outDir>
//       Opens the main window in-process WITHOUT an activation (as anything other than the splash screen would) and
//       checks that it refuses to run: the activation screen appears, the workspace never loads or shows, and closing
//       the activation screen closes the main window. Writes gate.json; ui-evidence.ps1 fails the build when it did not pass.
//   UiShots.exe forms <outDir> <en|ar>
//       Runs from a COPY of the install folder (never the install folder itself): opens the main window in-process
//       and captures the workspace pages and every window a user can reach from it (campaign run screens, the
//       WhatsApp window, dialogs). The activation window is captured from the real exe with "watch"; this mode exists
//       because CI has no license key, and it lives only in this test tool (it marks this test process as activated
//       through reflection; the shipped app has no such switch).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Native
{
	public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

	[DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
	[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
	[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder text, int max);
	[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
	[DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
	[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
	[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr w, IntPtr l);
	[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
	[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out RECT rect, int size);

	[StructLayout(LayoutKind.Sequential)]
	public struct RECT { public int Left, Top, Right, Bottom; }

	public static string Text(IntPtr h) { var sb = new StringBuilder(512); GetWindowText(h, sb, 512); return sb.ToString(); }
	public static string Class(IntPtr h) { var sb = new StringBuilder(256); GetClassName(h, sb, 256); return sb.ToString(); }

	public static Rectangle Bounds(IntPtr h)
	{
		RECT r;
		if (DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT))) != 0) GetWindowRect(h, out r);
		return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
	}

	public static List<IntPtr> TopWindows(int pid)
	{
		var list = new List<IntPtr>();
		EnumWindows((h, l) =>
		{
			uint owner;
			GetWindowThreadProcessId(h, out owner);
			if (owner == pid && IsWindowVisible(h))
			{
				Rectangle b = Bounds(h);
				if (b.Width >= 80 && b.Height >= 40) list.Add(h);
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}
}

internal static class Shot
{
	public static string Save(IntPtr h, string dir, string name)
	{
		try
		{
			Rectangle b = Native.Bounds(h);
			if (b.Width <= 0 || b.Height <= 0) return null;
			Bitmap bmp = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
			using (Graphics g = Graphics.FromImage(bmp))
			{
				IntPtr hdc = g.GetHdc();
				Native.PrintWindow(h, hdc, 2);
				g.ReleaseHdc(hdc);
			}
			if (Blank(bmp))
			{
				Native.SetForegroundWindow(h);
				Thread.Sleep(500);
				b = Native.Bounds(h);
				bmp.Dispose();
				bmp = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
				using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
			}
			string file = Path.Combine(dir, Safe(name) + ".png");
			bmp.Save(file, ImageFormat.Png);
			bmp.Dispose();
			Console.WriteLine("saved " + file + " " + b.Width + "x" + b.Height);
			return file;
		}
		catch (Exception ex)
		{
			Console.WriteLine("capture failed " + name + ": " + ex.Message);
			return null;
		}
	}

	private static bool Blank(Bitmap bmp)
	{
		var colors = new HashSet<int>();
		for (int y = 0; y < 24; y++)
			for (int x = 0; x < 24; x++)
				colors.Add(bmp.GetPixel(bmp.Width * x / 24, bmp.Height * y / 24).ToArgb());
		return colors.Count <= 2;
	}

	public static string Safe(string s)
	{
		var sb = new StringBuilder();
		foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) && c < 128 || c == '-' || c == '_' ? c : '-');
		string r = sb.ToString().Trim('-');
		while (r.Contains("--")) r = r.Replace("--", "-");
		return r.Length > 80 ? r.Substring(0, 80) : r;
	}
}

internal static class Json
{
	public static string Str(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n") + "\""; }
}

internal static class Program
{
	[STAThread]
	private static int Main(string[] args)
	{
		Native.SetProcessDPIAware();
		try
		{
			switch (args.Length > 0 ? args[0] : "")
			{
				case "watch": return Watch(int.Parse(args[1]), args[2], args[3], int.Parse(args[4]));
				case "setlang": return SetLanguage(args[1]);
				case "forms": return FormsRun.Run(args[1], args[2]);
				case "gate": return GateRun.Run(args[1]);
				case "trial": return TrialRun.Run(args[1]);
				case "walive": return WaLiveRun.Run(args[1]);
				case "freeze": return FreezeRun.Run(args[1], args.Length > 2 ? int.Parse(args[2]) : 20000);
			}
			Console.WriteLine("usage: watch <pid> <outDir> <prefix> <seconds> | setlang <English|Arabic> | forms <outDir> <en|ar>");
			return 2;
		}
		catch (Exception ex)
		{
			Console.WriteLine(ex.ToString());
			return 1;
		}
	}

	private static int Watch(int pid, string outDir, string prefix, int seconds)
	{
		Directory.CreateDirectory(outDir);
		Process p = Process.GetProcessById(pid);
		DateTime started = p.StartTime;
		var firstSeen = new Dictionary<IntPtr, double>();
		var captured = new HashSet<IntPtr>();
		var early = new HashSet<IntPtr>();
		var titles = new Dictionary<IntPtr, string>();
		var rows = new List<string>();
		double firstWindowMs = -1;
		int n = 0;
		var watch = Stopwatch.StartNew();
		while (watch.Elapsed.TotalSeconds < seconds)
		{
			p.Refresh();
			if (p.HasExited) break;
			double now = (DateTime.Now - started).TotalMilliseconds;
			foreach (IntPtr h in Native.TopWindows(pid))
			{
				if (!firstSeen.ContainsKey(h))
				{
					firstSeen[h] = now;
					titles[h] = Native.Text(h);
					if (firstWindowMs < 0) firstWindowMs = now;
					Rectangle b = Native.Bounds(h);
					rows.Add("{\"title\":" + Json.Str(Native.Text(h)) + ",\"class\":" + Json.Str(Native.Class(h)) + ",\"firstSeenMs\":" + (int)now + ",\"width\":" + b.Width + ",\"height\":" + b.Height + "}");
					Console.WriteLine("window " + (int)now + " ms: '" + Native.Text(h) + "' " + Native.Class(h) + " " + b.Width + "x" + b.Height);
				}
				else if (!early.Contains(h) && now - firstSeen[h] > 250)
				{
					// What the user sees right away (the splash, a loading screen).
					early.Add(h);
					Shot.Save(h, outDir, prefix + "-" + (++n) + "-early-" + (Native.Text(h).Length > 0 ? Native.Text(h) : Native.Class(h)));
				}
				else if (!captured.Contains(h) && now - firstSeen[h] > 2500)
				{
					captured.Add(h);
					Shot.Save(h, outDir, prefix + "-" + (++n) + "-" + (Native.Text(h).Length > 0 ? Native.Text(h) : Native.Class(h)));
				}
			}
			Thread.Sleep(100);
		}
		p.Refresh();
		long workingSet = 0, privateBytes = 0;
		if (!p.HasExited)
		{
			workingSet = p.WorkingSet64; privateBytes = p.PrivateMemorySize64;
			foreach (IntPtr h in Native.TopWindows(pid))
				Shot.Save(h, outDir, prefix + "-final-" + (Native.Text(h).Length > 0 ? Native.Text(h) : Native.Class(h)));
		}
		long webviewBytes = 0;
		foreach (Process w in Process.GetProcessesByName("msedgewebview2"))
		{
			try { if (w.StartTime >= started.AddSeconds(-1)) webviewBytes += w.PrivateMemorySize64; } catch { }
		}
		File.WriteAllText(Path.Combine(outDir, prefix + "-windows.json"),
			"{\"firstWindowMs\":" + (int)firstWindowMs + ",\"workingSetMB\":" + (workingSet / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
			+ ",\"privateMB\":" + (privateBytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
			+ ",\"webview2PrivateMB\":" + (webviewBytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
			+ ",\"windows\":[" + string.Join(",", rows) + "]}");
		return 0;
	}

	private static int SetLanguage(string language)
	{
		string path = WASender.Config.GetGeneralSettingsFilePath();
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		Newtonsoft.Json.Linq.JObject settings = File.Exists(path) && new FileInfo(path).Length > 0 ? Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path)) : new Newtonsoft.Json.Linq.JObject();
		settings["selectedLanguage"] = language;
		File.WriteAllText(path, settings.ToString());
		Console.WriteLine("language " + language + " -> " + path);
		return 0;
	}
}

internal static class GateRun
{
	private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	public static int Run(string outDir)
	{
		Directory.CreateDirectory(outDir);
		var notes = new List<string>();
		Action<string> note = s => { notes.Add(s); Console.WriteLine(s); };
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		Assembly app = typeof(YajesPlus.YajesForm).Assembly;
		Type program = app.GetType("YajesPlus.Program");
		foreach (string m in new[] { "PrepareSysFiles", "PrepareDataFolders" })
		{
			try { program.GetMethods(Any).First(x => x.Name == m && x.GetParameters().Length == 0).Invoke(null, null); } catch (Exception ex) { note(m + ": " + (ex.InnerException ?? ex).Message); }
		}
		// 1.0.30: the free 3-day trial would open the workspace; "trial" (run first by ui-evidence.ps1) already ended it on
		// this runner, and it is ended here again so this check always tests the state after the trial.
		try { app.GetType("YajesPlus.TrialClock").GetMethod("EndForTests", Any).Invoke(null, null); } catch (Exception ex) { note("trial: " + (ex.InnerException ?? ex).Message); }
		bool activeBefore = (bool)app.GetType("YajesPlus.LicenseSession").GetProperty("IsActive", Any).GetValue(null);
		var main = new YajesPlus.YajesForm(new string[0]);
		bool shown = false, activationSeen = false, mainVisibleDuringActivation = false, workspaceLoaded = false;
		main.Shown += (s, e) => shown = true;
		int pid = Process.GetCurrentProcess().Id;
		var w = Stopwatch.StartNew();
		new Thread(() =>
		{
			// Wait for the activation screen opened by the main window, capture it, then close it like the user would.
			while (w.ElapsedMilliseconds < 30000)
			{
				Thread.Sleep(250);
				foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
				{
					if (f.GetType().Name == "ActivateOnline")
					{
						activationSeen = true;
					}
				}
				if (activationSeen) break;
			}
			Thread.Sleep(3000);
			// Whether the main window is really on screen (a window Windows shows), not just its Visible flag, which
			// WinForms already sets while the window is still loading.
			try
			{
				IntPtr mainHandle = (IntPtr)main.Invoke(new Func<IntPtr>(() => main.IsHandleCreated ? main.Handle : IntPtr.Zero));
				mainVisibleDuringActivation = mainHandle != IntPtr.Zero && Native.TopWindows(pid).Contains(mainHandle);
			}
			catch { }
			foreach (IntPtr h in Native.TopWindows(pid))
			{
				Shot.Save(h, outDir, "gate-activation-from-main-window");
			}
			foreach (IntPtr h in Native.TopWindows(pid))
			{
				Native.PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
			}
			Thread.Sleep(20000);
			note("main window still open 20 s after the activation screen closed");
			File.WriteAllText(Path.Combine(outDir, "gate.json"), "{\"passed\":false,\"reason\":\"main window did not close\"}");
			Environment.Exit(4);
		}) { IsBackground = true }.Start();
		Application.Run(main);
		object shell = null;
		try { FieldInfo f = typeof(YajesPlus.YajesForm).GetField("webShell", Any); shell = f == null ? null : f.GetValue(main); } catch { }
		if (shell != null)
		{
			FieldInfo responded = shell.GetType().GetField("pageResponded", Any);
			workspaceLoaded = responded != null && (bool)responded.GetValue(shell);
		}
		bool refused = (bool)typeof(YajesPlus.YajesForm).GetProperty("ActivationRefused", Any).GetValue(main);
		bool passed = !activeBefore && activationSeen && !shown && !workspaceLoaded && !mainVisibleDuringActivation && refused;
		string json = "{\"passed\":" + (passed ? "true" : "false") + ",\"activeBefore\":" + (activeBefore ? "true" : "false") + ",\"activationScreenShown\":" + (activationSeen ? "true" : "false")
			+ ",\"mainWindowShown\":" + (shown ? "true" : "false") + ",\"mainVisibleDuringActivation\":" + (mainVisibleDuringActivation ? "true" : "false")
			+ ",\"workspaceLoaded\":" + (workspaceLoaded ? "true" : "false") + ",\"closedAsRefused\":" + (refused ? "true" : "false") + ",\"ms\":" + w.ElapsedMilliseconds + "}";
		File.WriteAllText(Path.Combine(outDir, "gate.json"), json);
		Console.WriteLine("gate: " + json);
		return passed ? 0 : 5;
	}
}

/// <summary>
/// 1.0.30: the free 3-day trial on the CI runner. A device that has not ended its trial may open the workspace without a
/// key (days left 1 to 3, the record saved in the licence folder and in HKCU); after the trial ends (EndForTests, which
/// only takes trial time away) it may not, and the activation screen is what opens. Writes trial.json.
/// </summary>
internal static class TrialRun
{
	private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	public static int Run(string outDir)
	{
		Directory.CreateDirectory(outDir);
		Assembly app = typeof(YajesPlus.YajesForm).Assembly;
		Type clock = app.GetType("YajesPlus.TrialClock");
		Type session = app.GetType("YajesPlus.LicenseSession");
		Func<object> status = () => clock.GetProperty("Current", Any).GetValue(null);
		Func<object, string, object> prop = (o, name) => o.GetType().GetProperty(name, Any) != null ? o.GetType().GetProperty(name, Any).GetValue(o) : o.GetType().GetField(name, Any).GetValue(o);
		clock.GetMethod("Load", Any).Invoke(null, null);
		object before = status();
		bool activeBefore = (bool)prop(before, "Active");
		int daysBefore = (int)prop(before, "DaysLeft");
		string stateBefore = prop(before, "State").ToString();
		bool openBefore = (bool)session.GetProperty("CanOpenWorkspace", Any).GetValue(null);
		string licenseFolder = (string)typeof(LicenseConstants).GetField("licenseFolderPath", Any).GetValue(null);
		bool fileSaved = File.Exists(Path.Combine(licenseFolder, "trial.dat"));
		bool registrySaved;
		using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Yajes\Device"))
		{
			registrySaved = key != null && key.GetValue("t") is string;
		}
		clock.GetMethod("EndForTests", Any).Invoke(null, null);
		object after = status();
		bool activeAfter = (bool)prop(after, "Active");
		string stateAfter = prop(after, "State").ToString();
		bool openAfter = (bool)session.GetProperty("CanOpenWorkspace", Any).GetValue(null);
		bool passed = activeBefore && daysBefore >= 1 && daysBefore <= 3 && openBefore && fileSaved && registrySaved && !activeAfter && !openAfter;
		string json = "{\"passed\":" + (passed ? "true" : "false") + ",\"stateBefore\":" + Json.Str(stateBefore) + ",\"daysLeftBefore\":" + daysBefore
			+ ",\"workspaceAllowedDuringTrial\":" + (openBefore ? "true" : "false") + ",\"savedInFile\":" + (fileSaved ? "true" : "false") + ",\"savedInRegistry\":" + (registrySaved ? "true" : "false")
			+ ",\"stateAfter\":" + Json.Str(stateAfter) + ",\"workspaceAllowedAfterTrial\":" + (openAfter ? "true" : "false") + "}";
		File.WriteAllText(Path.Combine(outDir, "trial.json"), json);
		Console.WriteLine("trial: " + json);
		return passed ? 0 : 6;
	}
}

internal static class FormsRun
{
	private static string outDir;
	private static string lang;
	private static StreamWriter log;
	private static Form main;
	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private static readonly List<string> Timings = new List<string>();

	private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	public static int Run(string dir, string language)
	{
		outDir = dir;
		lang = language;
		Directory.CreateDirectory(outDir);
		log = new StreamWriter(Path.Combine(outDir, "forms-" + lang + ".log"), false, Encoding.UTF8) { AutoFlush = true };
		AppDomain.CurrentDomain.UnhandledException += (s, e) => Log("unhandled: " + e.ExceptionObject);
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		Application.ThreadException += (s, e) => Log("thread exception: " + e.Exception);
		Assembly app = typeof(YajesPlus.YajesForm).Assembly;
		Type program = app.GetType("YajesPlus.Program");
		Invoke(program, null, "PrepareSysFiles");
		Invoke(program, null, "PrepareDataFolders");
		YajesPlus.Strings.ReloadLanguage(lang == "ar" ? "Arabic" : "English");
		// CI has no license key: mark this test process as activated (test tool only), as a valid key would.
		typeof(YajesPlus.YajesForm).Assembly.GetType("YajesPlus.LicenseSession").GetField("active", Any).SetValue(null, 1);
		// Never hang CI: whatever happens, capture what is on screen and leave after 200 s.
		new Thread(() =>
		{
			Thread.Sleep(200000);
			Log("watchdog: still running after 200 s, capturing and exiting");
			try { CaptureAll("watchdog"); } catch { }
			try { File.WriteAllText(Path.Combine(outDir, "forms-" + lang + "-timings.json"), "{" + string.Join(",", Timings) + "," + Json.Str("watchdog") + ":1}"); } catch { }
			Environment.Exit(3);
		}) { IsBackground = true }.Start();
		SeedUnfinishedCampaign(app);
		Mark("before main window");
		main = new YajesPlus.YajesForm(new string[0]);
		Mark("main window constructed");
		main.Shown += async (s, e) =>
		{
			Mark("main window shown");
			try { await Script(); }
			catch (Exception ex) { Log("script failed: " + ex); }
			File.WriteAllText(Path.Combine(outDir, "forms-" + lang + "-timings.json"), "{" + string.Join(",", Timings) + "}");
			Log("done");
			Environment.Exit(0);
		};
		Application.Run(main);
		return 0;
	}

	// Evidence only: a campaign left unfinished (3 of 10 sent, one stopped mid-send) in this test user's sending queue,
	// so the "Resume campaign" card on Home and on the campaign page can be captured.
	private static void SeedUnfinishedCampaign(Assembly app)
	{
		try
		{
			Type queueType = app.GetType("YajesPlus.SendQueue");
			Type targetType = app.GetType("YajesPlus.SendTarget");
			object queue = queueType.GetProperty("Shared", Any).GetValue(null);
			System.Collections.IList targets = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(targetType));
			for (int i = 0; i < 10; i++) targets.Add(Activator.CreateInstance(targetType, "96650000000" + i, "Contact " + i));
			string id = "evidence-" + lang;
			string name = lang == "ar" ? "عرض نهاية الأسبوع" : "Weekend offer";
			object journal = queueType.GetMethod("Begin", Any).Invoke(queue, new object[] { id, "contacts", name, "{}", targets });
			Type journalType = journal.GetType();
			for (int i = 0; i < 4; i++)
			{
				journalType.GetMethod("BeforeSend", Any).Invoke(journal, new object[] { i });
				if (i < 3) journalType.GetMethod("After", Any).Invoke(journal, new object[] { i, "sent", "Success", "Hello" });
			}
			// Reopening it as the app does after a restart turns the one left in "sending" into "interrupted".
			queueType.GetMethod("Begin", Any).Invoke(queue, new object[] { id, "contacts", name, "", targets });
			Log("seeded unfinished campaign " + id);
		}
		catch (Exception ex)
		{
			Log("seed failed: " + (ex.InnerException ?? ex).Message);
		}
	}

	private static void Mark(string what)
	{
		Timings.Add(Json.Str(what) + ":" + Clock.ElapsedMilliseconds);
		Log(Clock.ElapsedMilliseconds + " ms " + what);
	}

	private static void Log(string s) { try { log.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + s); Console.WriteLine(s); } catch { } }

	private static object Invoke(Type type, object target, string method, params object[] args)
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

	private static void CaptureAll(string name)
	{
		int pid = Process.GetCurrentProcess().Id;
		int i = 0;
		foreach (IntPtr h in Native.TopWindows(pid))
		{
			string title = Native.Text(h);
			Shot.Save(h, outDir, lang + "-" + name + (i++ == 0 ? "" : "-" + i) + (title.Length > 0 ? "-" + title : ""));
		}
	}

	// Captures and closes any window other than the main one that appears within the time given (modal dialogs).
	private static void CloseExtraWindowsLater(string name, int delayMs)
	{
		IntPtr mainHandle = main.Handle;
		int pid = Process.GetCurrentProcess().Id;
		new Thread(() =>
		{
			Thread.Sleep(delayMs);
			int i = 0;
			foreach (IntPtr h in Native.TopWindows(pid))
			{
				if (h == mainHandle) continue;
				Shot.Save(h, outDir, lang + "-" + name + "-" + (++i) + "-" + Native.Text(h));
				Native.PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
			}
		}) { IsBackground = true }.Start();
	}

	private static async Task Script()
	{
		object shell = Field(main, "webShell");
		await Until(() => shell != null && (bool)(Field(shell, "pageResponded") ?? false), 60000);
		Mark("workspace ready (page responded)");
		await Task.Delay(2500);
		Mark("home settled");
		Process self = Process.GetCurrentProcess();
		self.Refresh();
		Timings.Add(Json.Str("workingSetMB") + ":" + (self.WorkingSet64 / 1048576));
		CaptureAll("main-home");
		// The first-run welcome card covers every page; close it (as Skip does) so the pages below are readable.
		await Js("try{localStorage.setItem('yajes.onboarding.v1','skipped-evidence');localStorage.setItem('yajes.tour.seen.v1','1');}catch(e){}var b=document.querySelector('#modal-layer .modal-close, #modal-layer [data-modal-close]');if(b)b.click();document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',bubbles:true}));");
		await Task.Delay(500);
		foreach (string route in new[] { "quick-send", "contacts", "composer", "campaigns", "campaign-run", "accounts", "settings", "tools", "leads", "warm-up", "schedules" })
		{
			Invoke(main.GetType(), main, "OpenWebPage", route);
			await Task.Delay(1500);
			CaptureAll("page-" + route);
		}
		// Settings tabs (Control center / General / Sending / Connections / Maps / Advanced / About).
		Invoke(main.GetType(), main, "OpenWebPage", "settings");
		await Task.Delay(800);
		foreach (string tab in new[] { "overview", "general", "sending", "integrations", "maps", "advanced", "about" })
		{
			await Js("var b=document.querySelector('[data-settings-tab=\"" + tab + "\"]');if(b)b.click();");
			await Task.Delay(700);
			CaptureAll("settings-" + tab);
		}
		Invoke(main.GetType(), main, "OpenWebPage", "home");
		await Task.Delay(800);
		// Sidebar collapsed (collapse control at the bottom, logo alone at the top), then back.
		await Js("var b=document.querySelector('.sidebar-collapse');if(b)b.click();");
		await Task.Delay(700);
		CaptureAll("sidebar-collapsed");
		await Js("var b=document.querySelector('.sidebar-collapse');if(b)b.click();");
		await Task.Delay(500);
		// Language switch from the top bar: must happen in place (same window handle, not minimized, page not reloaded).
		await Step("language-switch", async () =>
		{
			IntPtr before = main.Handle;
			await Js("window.__evidenceMarker='kept';");
			string other = lang == "ar" ? "en" : "ar";
			await Js("var b=document.querySelector('.lang-switch [data-lang=\"" + other + "\"]');if(b)b.click();");
			await Task.Delay(1500);
			string marker = await Js("window.__evidenceMarker||'reloaded'");
			string dir = await Js("document.documentElement.dir");
			bool sameHandle = main.Handle == before;
			bool minimized = main.WindowState == FormWindowState.Minimized;
			bool visible = main.Visible;
			Log("language switch to " + other + ": handle " + (sameHandle ? "same" : "CHANGED") + ", minimized " + minimized + ", visible " + visible + ", page " + marker + ", dir " + dir);
			Timings.Add(Json.Str("languageSwitchInPlace") + ":" + (sameHandle && !minimized && visible && marker.Contains("kept") ? 1 : 0));
			CaptureAll("language-switched-" + other);
			await Js("var b=document.querySelector('.lang-switch [data-lang=\"" + lang + "\"]');if(b)b.click();");
			await Task.Delay(1000);
		});

		// The campaign run screen a user sees after Launch (contacts and groups).
		await Step("run-single", async () =>
		{
			var model = new WASender.Models.WASenderSingleTransModel { CampaignName = lang == "ar" ? "حملة تجريبية" : "Test campaign" };
			Form run = (Form)Activator.CreateInstance(typeof(YajesPlus.YajesForm).Assembly.GetType("YajesPlus.RunSingle"), model, main, null, false);
			Invoke(main.GetType(), main, "OpenTool", run, run.Text);
			await Task.Delay(3000);
			CaptureAll("run-single");
			CloseTool();
		});
		await Step("run-group", async () =>
		{
			var model = new WASender.Models.WASenderGroupTransModel { CampaignName = lang == "ar" ? "حملة مجموعات" : "Group campaign" };
			Form run = (Form)Activator.CreateInstance(typeof(YajesPlus.YajesForm).Assembly.GetType("YajesPlus.RunGroup"), model, main, null, false);
			Invoke(main.GetType(), main, "OpenTool", run, run.Text);
			await Task.Delay(3000);
			CaptureAll("run-group");
			CloseTool();
		});
		// The WhatsApp window (Accounts > Open WhatsApp, the sidebar connection card).
		await Step("whatsapp", async () =>
		{
			Invoke(main.GetType(), main, "OpenWebBrowser", "");
			await Task.Delay(9000);
			CaptureAll("whatsapp");
			CloseTool();
		});
		// Error and notice surfaces.
		await Step("toast", async () =>
		{
			YajesPlus.Utils.showAlert(lang == "ar" ? "تم حفظ التغييرات." : "Changes saved.", YajesPlus.Alerts.Alert.enmType.Success);
			await Task.Delay(600);
			CaptureAll("toast");
		});
		await Step("error", async () =>
		{
			CloseExtraWindowsLater("error-dialog", 1500);
			YajesPlus.Utils.showError(lang == "ar" ? "تعذر إكمال العملية." : "The action could not be completed.");
			await Task.Delay(2500);
			CaptureAll("error");
		});
		// Ctrl+N (main window keyboard shortcut).
		await Step("ctrl-n", async () =>
		{
			CloseExtraWindowsLater("ctrl-n", 2000);
			main.Activate();
			SendKeys.SendWait("^n");
			await Task.Delay(3000);
		});
		await Step("dialogs", async () =>
		{
			foreach (string dialog in AppDialogs)
			{
				Type t = typeof(YajesPlus.YajesForm).Assembly.GetType(dialog);
				if (t == null) continue;
				CloseExtraWindowsLater("dialog-" + dialog.Substring(dialog.LastIndexOf('.') + 1), 1500);
				Form f = null;
				try { f = (Form)Activator.CreateInstance(t); } catch (Exception ex) { Log(dialog + " ctor: " + (ex.InnerException ?? ex).Message); continue; }
				f.Show(main);
				await Task.Delay(2200);
				try { if (!f.IsDisposed) f.Close(); } catch { }
			}
		});
	}

	// Parameterless dialogs that a hosted screen can open; captured to see their look in the real runtime.
	private static readonly string[] AppDialogs = { "YajesPlus.Progressbar", "YajesPlus.ManageAccounts" };

	private static void CloseTool()
	{
		object host = Field(main, "toolHost");
		if (host != null) Invoke(host.GetType(), host, "CloseCurrent");
	}

	// Runs a script in the workspace page and returns its JSON result ("" when the page is not there).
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

	private static async Task Step(string name, Func<Task> body)
	{
		Mark("step " + name);
		try { await body(); }
		catch (Exception ex) { Log(name + " failed: " + ex); }
	}
}

// 1.0.17 live check (CI only, warning when WhatsApp cannot be reached): a WhatsApp view started HIDDEN the way auto
// connect does it (MainUC.InitializeInBackground), loading the real web.whatsapp.com signed out. Passes when the QR page
// appears and wa-js + the bridge load by themselves (WaJs.Watch) and report "signed out". Writes walive.json and
// walive.png (the hidden page, captured with CapturePreviewAsync).
internal static class WaLiveRun
{
	public static int Run(string outDir)
	{
		Directory.CreateDirectory(outDir);
		Application.EnableVisualStyles();
		var steps = new List<string>();
		string verdict = "timeout";
		bool qr = false, wpp = false, bridge = false, signedOut = false;
		double qrAt = -1, readyAt = -1;
		var form = new Form { ShowInTaskbar = false, Size = new Size(1100, 760), StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
		var view = new YajesPlus.MainUC("ci-walive-" + Guid.NewGuid().ToString("N").Substring(0, 8), null) { Dock = DockStyle.Fill };
		// The view sits in a hidden panel: it is never visible, exactly like the parked window of auto connect.
		var hidden = new Panel { Dock = DockStyle.Fill, Visible = false };
		hidden.Controls.Add(view);
		form.Controls.Add(hidden);
		var w = Stopwatch.StartNew();
		var timer = new System.Windows.Forms.Timer { Interval = 1000 };
		bool busy = false;
		form.Load += (s, e) => { view.InitializeInBackground(); timer.Start(); };
		timer.Tick += async (s, e) =>
		{
			if (busy) return;
			busy = true;
			try
			{
				var probe = await YajesPlus.WaJs.ProbeAsync(view.webView21);
				string line = ((int)w.Elapsed.TotalSeconds) + "s " + probe;
				if (steps.Count == 0 || !steps[steps.Count - 1].EndsWith(probe.ToString())) { steps.Add(line); Console.WriteLine(line); }
				if (probe.Dom == "qr" && !qr) { qr = true; qrAt = w.Elapsed.TotalSeconds; }
				if (probe.Wpp == "ready") wpp = true;
				if (probe.Bridge >= YajesPlus.WaReadiness.BridgeVersion) bridge = true;
				if (probe.Auth == false) signedOut = true;
				if (qr && wpp && bridge && signedOut)
				{
					readyAt = w.Elapsed.TotalSeconds;
					verdict = "passed";
					timer.Stop();
					try
					{
						// A hidden view may never paint: the capture gets 10 s, the verdict does not depend on it.
						using (var ms = new MemoryStream())
						{
							Task capture = view.webView21.CoreWebView2.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Png, ms);
							if (await Task.WhenAny(capture, Task.Delay(10000)) == capture && ms.Length > 0) File.WriteAllBytes(Path.Combine(outDir, "walive.png"), ms.ToArray());
							else steps.Add("no capture of the hidden page");
						}
					}
					catch (Exception ex) { steps.Add("capture failed: " + ex.Message); }
					form.Close();
					Application.ExitThread();
				}
				else if (w.Elapsed.TotalSeconds > 120)
				{
					verdict = qr ? "qr-but-wa-js-not-ready" : "whatsapp-not-reached";
					timer.Stop();
					form.Close();
					Application.ExitThread();
				}
			}
			catch (Exception ex) { steps.Add("error " + ex.Message); }
			finally { busy = false; }
		};
		// Shown off screen only so the message loop runs; the WhatsApp view itself is started without being visible.
		form.Opacity = 0;
		Application.Run(form);
		string json = "{\"verdict\":" + Json.Str(verdict) + ",\"qrSeconds\":" + qrAt.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ",\"readySeconds\":" + readyAt.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
			+ ",\"steps\":[" + string.Join(",", steps.Select(Json.Str)) + "]}";
		File.WriteAllText(Path.Combine(outDir, "walive.json"), json);
		Console.WriteLine(json);
		return verdict == "passed" ? 0 : 3;
	}
}
