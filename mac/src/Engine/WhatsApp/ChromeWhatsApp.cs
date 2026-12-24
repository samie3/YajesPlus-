using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace YajesPlus.Mac.WhatsApp;

/// <summary>
/// WhatsApp Web in Google Chrome, driven by Selenium. Selenium Manager (shipped inside Selenium.WebDriver) finds the
/// installed Chrome and downloads the matching chromedriver into ~/.cache/selenium; when Chrome is not installed it
/// downloads Chrome for Testing. The page scripts run through the DevTools protocol (Runtime.evaluate), which runs
/// them in the page's own global scope and is not blocked by WhatsApp's content security policy: the same thing the
/// Windows app does with WebView2 ExecuteScriptAsync (YajesPlus/WaJs.cs), so the same wa-js / wa-bridge.js / wa-probe.js
/// files are used unchanged. The Chrome profile (and with it the phone link) lives in
/// ~/Library/Application Support/YajesPlus/WhatsApp/Chrome.
/// </summary>
internal sealed class ChromeWhatsApp : IWhatsApp
{
	private const string WhatsAppUrl = "https://web.whatsapp.com/";

	// A current desktop Chrome on macOS; only used in headless mode (WhatsApp Web refuses "HeadlessChrome").
	private const string DesktopUserAgent = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

	private const string FallbackProbe = "(function(){try{var d=document;var dom=!d.body?'loading':(d.getElementById('side')||d.getElementById('pane-side'))?'chats':d.querySelector('[data-ref]')?'qr':'other';var w=window.WPP;return JSON.stringify({v:1,dom:dom,loader:!!(window.Debug&&window.Debug.VERSION&&(typeof window.require==='function'||typeof window.__d==='function')),wa:(window.Debug&&window.Debug.VERSION)||null,wpp:w?(w.isReady?'ready':'loading'):'missing',auth:(function(){try{return w&&w.isReady?!!w.conn.isAuthenticated():null}catch(e){return null}})(),bridge:(window.__yajesWa&&window.__yajesWa.version)||0,err:null});}catch(e){return JSON.stringify({err:String(e&&e.message||e)})}})()";

	private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

	private readonly bool headless;

	private ChromeDriver driver;

	private volatile bool dead;

	private readonly string profile;

	public ChromeWhatsApp(string profile = null, bool? headless = null)
	{
		this.profile = string.IsNullOrEmpty(profile) ? MacPaths.ChromeProfile : profile;
		this.headless = headless ?? Environment.GetEnvironmentVariable("YAJES_WA_HEADLESS") == "1";
	}

	public bool Alive => driver != null && !dead;

	public Task StartAsync()
	{
		return Task.Run(() =>
		{
			try
			{
				driver = Create();
			}
			catch (Exception first) when (LooksLikeProfileInUse(first))
			{
				// A Chrome left over from an earlier run (crash, force quit) still holds the profile: end it, try once more.
				MacLog.Write("chrome", "profile in use, closing the old Chrome: " + first.Message);
				KillStaleChrome();
				Thread.Sleep(1500);
				driver = Create();
			}
			dead = false;
			try
			{
				driver.ExecuteCdpCommand("Page.addScriptToEvaluateOnNewDocument", new Dictionary<string, object> { ["source"] = WaScripts.ConfigScript });
			}
			catch (Exception ex)
			{
				MacLog.Error("chrome.config", ex);
			}
			driver.Navigate().GoToUrl(WhatsAppUrl);
			MacLog.Write("chrome", "WhatsApp Web opened (" + (headless ? "headless" : "window") + ", Chrome " + BrowserVersion() + ")");
			if (!headless && Environment.GetEnvironmentVariable("YAJES_WA_SHOW") != "1")
			{
				// The QR code is shown in the app; Chrome stays out of the way (Show WhatsApp brings it back).
				try
				{
					driver.Manage().Window.Minimize();
				}
				catch (Exception)
				{
				}
			}
		});
	}

	private ChromeDriver Create()
	{
		ChromeOptions options = new ChromeOptions();
		options.AddArgument("--user-data-dir=" + profile);
		options.AddArgument("--profile-directory=Default");
		options.AddArgument("--no-first-run");
		options.AddArgument("--no-default-browser-check");
		options.AddArgument("--disable-background-timer-throttling");
		options.AddArgument("--disable-backgrounding-occluded-windows");
		options.AddArgument("--disable-renderer-backgrounding");
		options.AddArgument("--window-size=1100,860");
		options.AddArgument("--lang=en-US");
		options.AddExcludedArgument("enable-automation");
		if (headless)
		{
			options.AddArgument("--headless=new");
			options.AddArgument("--user-agent=" + DesktopUserAgent);
		}
		string chromePath = Environment.GetEnvironmentVariable("YAJES_CHROME");
		if (!string.IsNullOrWhiteSpace(chromePath))
		{
			options.BinaryLocation = chromePath;
		}
		ChromeDriverService service = ChromeDriverService.CreateDefaultService();
		service.HideCommandPromptWindow = true;
		service.SuppressInitialDiagnosticInformation = true;
		return new ChromeDriver(service, options, TimeSpan.FromSeconds(120));
	}

	private string BrowserVersion()
	{
		try
		{
			return Convert.ToString(driver.Capabilities.GetCapability("browserVersion")) ?? "?";
		}
		catch (Exception)
		{
			return "?";
		}
	}

	private static bool LooksLikeProfileInUse(Exception ex)
	{
		string text = ex.Message ?? "";
		return text.IndexOf("user data directory is already in use", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.IndexOf("DevToolsActivePort", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.IndexOf("Chrome failed to start", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private void KillStaleChrome()
	{
		try
		{
			using Process kill = Process.Start(new ProcessStartInfo("pkill", "-f \"user-data-dir=" + profile + "\"") { UseShellExecute = false, CreateNoWindow = true });
			kill?.WaitForExit(5000);
		}
		catch (Exception ex)
		{
			MacLog.Error("chrome.kill", ex);
		}
	}

	/// <summary>Runs a script in the page (global scope) and returns its value: a string as it is, anything else as JSON,
	/// null for null / undefined. Throws when the page or Chrome is gone.</summary>
	internal async Task<string> EvalAsync(string expression)
	{
		if (!Alive)
		{
			throw new InvalidOperationException("WhatsApp is not open");
		}
		await gate.WaitAsync();
		try
		{
			return await Task.Run(() =>
			{
				object raw;
				try
				{
					raw = driver.ExecuteCdpCommand("Runtime.evaluate", new Dictionary<string, object>
					{
						["expression"] = expression,
						["returnByValue"] = true,
						["awaitPromise"] = false
					});
				}
				catch (WebDriverException ex) when (IsGone(ex))
				{
					dead = true;
					throw;
				}
				return ReadValue(raw);
			});
		}
		finally
		{
			gate.Release();
		}
	}

	private static bool IsGone(Exception ex)
	{
		string text = ex.Message ?? "";
		return text.IndexOf("invalid session id", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.IndexOf("no such window", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.IndexOf("disconnected", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.IndexOf("chrome not reachable", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.IndexOf("target window already closed", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	internal static string ReadValue(object raw)
	{
		if (raw == null)
		{
			return null;
		}
		JToken token = raw is string s ? JToken.Parse(s) : JToken.FromObject(raw);
		JToken result = token["result"];
		if (result == null || token["exceptionDetails"] != null)
		{
			return null;
		}
		JToken value = result["value"];
		if (value == null || value.Type == JTokenType.Null || value.Type == JTokenType.Undefined)
		{
			return null;
		}
		return value.Type == JTokenType.String ? value.Value<string>() : value.ToString(Formatting.None);
	}

	public async Task<WaProbe> ProbeAsync()
	{
		try
		{
			string answer = await EvalAsync(WaScripts.Probe ?? FallbackProbe);
			return WaProbe.Parse(answer);
		}
		catch (Exception ex)
		{
			return new WaProbe { Error = ex.GetType().Name };
		}
	}

	public async Task<bool> ActAsync(WaAction action)
	{
		try
		{
			if (action == WaAction.InjectLibrary)
			{
				if (WaScripts.Library == null)
				{
					MacLog.Write("wa-js", "wa/wppconnect-wa.js is missing from the app");
					return false;
				}
				await EvalAsync(WaScripts.ConfigScript);
				await EvalAsync("if (!window.WPP) {\n" + WaScripts.Library + "\n}\n;'ok'");
				MacLog.Write("wa-js", "wa-js loaded into the page");
				return true;
			}
			if (action == WaAction.InjectBridge)
			{
				if (WaScripts.Bridge == null)
				{
					MacLog.Write("wa-js", "wa/wa-bridge.js is missing from the app");
					return false;
				}
				await EvalAsync(WaScripts.Bridge + "\n;'ok'");
				return true;
			}
		}
		catch (Exception ex)
		{
			MacLog.Write("wa-js", "loading " + action + " failed: " + ex.GetType().Name + " " + ex.Message);
		}
		return false;
	}

	public async Task<string> QrImageAsync()
	{
		try
		{
			string answer = await EvalAsync(WaScripts.QrScript);
			if (string.IsNullOrEmpty(answer))
			{
				return null;
			}
			JObject o = JObject.Parse(answer);
			return o.Value<string>("img");
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<string> MyNumberAsync()
	{
		try
		{
			return Contacts.PhoneNormalizer.Digits(await EvalAsync(WaScripts.MyNumberScript) ?? "");
		}
		catch (Exception)
		{
			return "";
		}
	}

	/// <summary>One bridge call (a JS expression returning a promise) and its JSON answer; same protocol as WaJs.Call.</summary>
	private async Task<string> Call(string expression, int timeoutMs)
	{
		string key = "k" + Guid.NewGuid().ToString("N");
		string started = await EvalAsync("(function(){ if (!window.__yajesWa) return 'gone'; return window.__yajesWa.run('" + key + "', function(){ return " + expression + "; }); })()");
		if (started != "started")
		{
			return WaJsResult.NotStarted;
		}
		DateTime until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		while (DateTime.UtcNow < until)
		{
			await Task.Delay(150);
			string answer = await EvalAsync("(function(){ return window.__yajesWa ? window.__yajesWa.take('" + key + "') : '{\"ok\":false,\"why\":\"page reloaded\"}'; })()");
			if (answer != null)
			{
				return answer;
			}
		}
		return null;
	}

	public async Task<WaJsResult.Send> SendTextAsync(string number, string text, bool linkPreview)
	{
		string options = "{ checkMs: 15000, sendMs: 60000" + (linkPreview ? "" : ", linkPreview: false") + " }";
		string expression = "window.__yajesWa.sendText(" + JsonConvert.SerializeObject(number ?? "") + ", " + JsonConvert.SerializeObject(text ?? "") + ", " + options + ")";
		try
		{
			string answer = await Call(expression, 90000);
			WaJsResult.Send result = WaJsResult.ParseSend(answer);
			MacLog.Write("send", "text to " + MacLog.Mask(number) + " -> " + result.State + (string.IsNullOrEmpty(result.Why) ? "" : " (" + result.Why + ")"));
			return result;
		}
		catch (Exception ex)
		{
			MacLog.Write("send", "text to " + MacLog.Mask(number) + " -> exception " + ex.GetType().Name);
			// The call may have reached the page: "may have been sent", never sent again.
			return new WaJsResult.Send { State = WaJsResult.SendState.FailedWhileSending, Why = ex.Message };
		}
	}

	public async Task<List<KeyValuePair<string, int>>> TakeAcksAsync()
	{
		try
		{
			return WaJsResult.ParseAcks(await EvalAsync(WaScripts.TakeAcksScript));
		}
		catch (Exception)
		{
			return new List<KeyValuePair<string, int>>();
		}
	}

	public void Show()
	{
		if (!Alive)
		{
			return;
		}
		Task.Run(async () =>
		{
			await gate.WaitAsync();
			try
			{
				driver.SwitchTo().Window(driver.CurrentWindowHandle);
				driver.Manage().Window.Position = new Point(60, 60);
				driver.Manage().Window.Size = new Size(1100, 860);
				try
				{
					driver.ExecuteCdpCommand("Page.bringToFront", new Dictionary<string, object>());
				}
				catch (Exception)
				{
				}
			}
			catch (Exception ex)
			{
				MacLog.Error("chrome.show", ex);
			}
			finally
			{
				gate.Release();
			}
		});
	}

	public void Dispose()
	{
		dead = true;
		try
		{
			driver?.Quit();
		}
		catch (Exception)
		{
		}
		try
		{
			driver?.Dispose();
		}
		catch (Exception)
		{
		}
		driver = null;
	}
}
