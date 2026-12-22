using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using YajesPlus.Mac.Bridge;

namespace YajesPlus.Mac.App;

/// <summary>
/// Starts Yajes Plus for Mac.
///   (no arguments)   the app window.
///   --serve [port]   developer mode: the interface in a browser at http://127.0.0.1:port, no window.
///   --smoke          checks the app's files and the local page server, then exits (0 = fine). Used by CI.
///   --smoke-window   opens the real window, waits until the page talks to the app through the bridge, exits (CI).
///   --version        prints the version.
/// </summary>
internal static class Program
{
	private static string Version => typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

	[STAThread]
	private static int Main(string[] args)
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		string mode = args.FirstOrDefault() ?? "";
		try
		{
			switch (mode)
			{
			case "--version":
				Console.WriteLine("Yajes Plus for Mac " + Version);
				return 0;
			case "--smoke":
				return Smoke().GetAwaiter().GetResult();
			case "--probe-whatsapp":
				return ProbeWhatsApp(args.Length > 1 && int.TryParse(args[1], out int seconds) ? seconds : 90).GetAwaiter().GetResult();
			case "--serve":
				return Serve(args.Length > 1 && int.TryParse(args[1], out int port) ? port : 0);
			default:
				return RunWindow(smoke: mode == "--smoke-window");
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("main", ex);
			Console.Error.WriteLine(ex);
			return 1;
		}
	}

	private static string WebRoot => Path.Combine(AppContext.BaseDirectory, "WebUI");

	private static string MacRoot => Path.Combine(AppContext.BaseDirectory, "mac-web");

	/// <summary>Checks the saved licence in the background while the window opens (the page waits for it).</summary>
	private static Task<bool> StartLicenseCheck()
	{
#if DEBUG
		if (Environment.GetEnvironmentVariable("YAJES_DEV_UNLOCK") == "1")
		{
			return Task.FromResult(true);
		}
#endif
		if (!MacLicense.HasSavedLicense)
		{
			return Task.FromResult(false);
		}
		return Task.Run(() => MacLicense.CheckSaved().Valid);
	}

	private static int RunWindow(bool smoke)
	{
		MacLog.Write("app", "Yajes Plus for Mac " + Version + " starting" + (smoke ? " (window smoke test)" : ""));
		using WebServer server = new WebServer(WebRoot, MacRoot);
		server.Start();
		PhotinoHost host = new PhotinoHost();
		using Router router = new Router(host) { Version = Version, LicenseCheck = smoke ? Task.FromResult(false) : StartLicenseCheck() };
		host.Router = router;
		int exitCode = 0;
		string start = !smoke && MacLicense.HasSavedLicense ? "index.html" : "activate.html";
		Photino.NET.PhotinoWindow window = host.Create(server.BaseUrl + start, Router.UiLanguage() == "ar" ? "ياجس بلس" : "Yajes Plus");
		if (smoke)
		{
			exitCode = 1;
			host.FirstMessage = message =>
			{
				Console.WriteLine("Page -> app: " + (message.Length > 160 ? message.Substring(0, 160) : message));
				_ = Task.Delay(500).ContinueWith(_ => router.Post(new { type = "mac-ping" }));
			};
			host.Pong = () =>
			{
				Console.WriteLine("App -> page -> app: the page answered the ping. The bridge works both ways.");
				exitCode = 0;
				_ = Task.Delay(Environment.GetEnvironmentVariable("YAJES_SMOKE_HOLD_MS") is string hold && int.TryParse(hold, out int ms) ? ms : 1500).ContinueWith(_ => host.Close());
			};
			_ = Task.Delay(TimeSpan.FromSeconds(90)).ContinueWith(_ =>
			{
				Console.Error.WriteLine("No message from the page within 90 s.");
				host.Close();
			});
		}
		window.WaitForClose();
		MacLog.Write("app", "window closed");
		return exitCode;
	}

	private static int Serve(int port)
	{
		using WebServer server = new WebServer(WebRoot, MacRoot);
		HttpHost host = new HttpHost(server);
		using Router router = new Router(host) { Version = Version, WebEngine = "browser", LicenseCheck = StartLicenseCheck() };
		server.HttpBridge = router;
#if DEBUG
		// Tests: a quick pace, "waitFrom,waitTo,pauseEvery,pauseFrom,pauseTo" in seconds.
		string testPace = Environment.GetEnvironmentVariable("YAJES_TEST_PACE");
		if (!string.IsNullOrEmpty(testPace))
		{
			int[] p = testPace.Split(',').Select(int.Parse).ToArray();
			router.PaceOverride = SendingPace.Custom(p[0], p[1], p[2], p[3], p[4]);
		}
#endif
		server.Start(port);
		string start = MacLicense.HasSavedLicense || Environment.GetEnvironmentVariable("YAJES_DEV_UNLOCK") == "1" ? "index.html" : "activate.html";
		Console.WriteLine("Yajes Plus for Mac " + Version + " (developer mode): " + server.BaseUrl + start);
		Console.Out.Flush();
		using ManualResetEventSlim done = new ManualResetEventSlim();
		Console.CancelKeyPress += (sender, e) =>
		{
			e.Cancel = true;
			done.Set();
		};
		AppDomain.CurrentDomain.ProcessExit += (sender, e) => done.Set();
		done.Wait();
		return 0;
	}

	/// <summary>Opens the real WhatsApp Web in Chrome (Selenium Manager finds Chrome and its driver) and reports what the
	/// page shows: proves the Chrome / DevTools / wa-probe.js / wa-js path on this machine without a phone. Exit 0 when the
	/// QR page (or a signed-in page) was reached.</summary>
	private static async Task<int> ProbeWhatsApp(int seconds)
	{
		using YajesPlus.Mac.WhatsApp.WaSession session = new YajesPlus.Mac.WhatsApp.WaSession();
		string last = "";
		session.Start();
		DateTime until = DateTime.UtcNow.AddSeconds(seconds);
		bool reached = false;
		bool qrImage = false;
		while (DateTime.UtcNow < until)
		{
			string now = session.Stage + " | " + session.LastProbe;
			if (now != last)
			{
				Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + now);
				last = now;
			}
			if (session.Stage == "failed")
			{
				Console.WriteLine("WhatsApp Web could not be opened: " + session.ErrorCode + " " + session.ErrorDetail);
				break;
			}
			qrImage |= session.QrImage != null;
			if ((session.Stage == "qr" && qrImage && session.LastProbe.Contains("wpp=ready") && session.LastProbe.Contains("bridge=3")) || session.Stage == "ready")
			{
				reached = true;
				break;
			}
			await Task.Delay(500);
		}
		Console.WriteLine(reached ? "WhatsApp Web reached: " + session.Stage + " (QR image " + (qrImage ? "read" : "not read") + ", WhatsApp Web " + session.WaVersion + ")" : "WhatsApp Web not reached in " + seconds + " s (last: " + last + ")");
		session.Stop();
		return reached ? 0 : 2;
	}

	/// <summary>Files present, page server serves the interface with the Mac bridge, the parser answers.</summary>
	private static async Task<int> Smoke()
	{
		int failures = 0;
		void Check(bool ok, string what)
		{
			Console.WriteLine((ok ? "ok    " : "FAIL  ") + what);
			if (!ok)
			{
				failures++;
			}
		}
		foreach (string file in new[] { "WebUI/index.html", "WebUI/activate.html", "WebUI/app.js", "WebUI/pages/quick-send.js", "wa/wppconnect-wa.js", "wa/wa-bridge.js", "wa/wa-probe.js", "mac-web/mac-shim.js", "mac-web/mac.css" })
		{
			Check(File.Exists(Path.Combine(AppContext.BaseDirectory, file)), "file " + file);
		}
		using WebServer server = new WebServer(WebRoot, MacRoot);
		server.Start();
		using HttpClient http = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10) };
		string index = await http.GetStringAsync(server.BaseUrl + "index.html");
		Check(index.Contains("/__mac/mac-shim.js") && index.IndexOf("/__mac/mac-shim.js", StringComparison.Ordinal) < index.IndexOf("app.js", StringComparison.Ordinal), "index.html has the Mac bridge before app.js");
		Check(index.Contains("/__mac/mac.css"), "index.html has the Mac styles");
		string shim = await http.GetStringAsync(server.BaseUrl + "__mac/mac-shim.js");
		Check(shim.Contains("chrome.webview"), "mac-shim.js served");
		HttpResponseMessage outside = await http.GetAsync(server.BaseUrl + "..%2f..%2fetc%2fpasswd");
		Check((int)outside.StatusCode == 404, "no files outside the interface folder");
		HttpResponseMessage bridge = await http.PostAsync(server.BaseUrl + "__bridge", new StringContent("{}"));
		Check((int)bridge.StatusCode == 403, "no HTTP bridge in the app");
		Check(YajesPlus.Contacts.ContactTextParser.Parse("0501234567, ٠٥٠١٢٣٤٥٦٨", null, 100, "966", true).Contacts.Select(c => c.Number).SequenceEqual(new[] { "966501234567", "966501234568" }), "Saudi numbers get +966");
		Console.WriteLine(failures == 0 ? "Smoke test passed (" + Version + ")" : failures + " smoke check(s) failed");
		return failures == 0 ? 0 : 1;
	}
}
