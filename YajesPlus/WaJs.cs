using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace YajesPlus;

/// <summary>
/// Number check and text sending for contact campaigns through WPPConnect wa-js (wa\wppconnect-wa.js, Apache-2.0) and
/// the small page script wa\wa-bridge.js, injected into the WhatsApp Web page of the account that sends.
///
/// Why: the vendor script (chatTemplate.csv, "FMARK") answers "false" for every number when anything goes wrong, and the
/// old check turned that "false" into "Not on WhatsApp". Since WhatsApp Web 2.3000.106x its number query throws
/// ("withStatusProtocol is not a function"), so every recipient failed at once. wa-js is maintained against current
/// WhatsApp Web and tells "no account" apart from "could not ask". Only a real "no" is reported as "Not on WhatsApp";
/// when wa-js cannot load the campaign falls back to the old sending path without the check.
/// </summary>
internal static class WaJs
{
	private const string ConfigScript = "window.WPPConfig = window.WPPConfig || { deviceName: false, poweredBy: null, disableGoogleAnalytics: true, googleAnalyticsId: null, linkPreviewApiServers: null, sendStatusToDevice: false, syncAllStatus: false };";

	/// <summary>The version of wa\wa-bridge.js this build needs (its VERSION).</summary>
	internal const int BridgeVersion = 2;

	private static string library;

	private static string bridge;

	private static string ReadFile(string name)
	{
		try
		{
			string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wa", name);
			return File.Exists(path) ? File.ReadAllText(path) : null;
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Read", ex);
			return null;
		}
	}

	private static bool Usable(WebView2 view)
	{
		return view != null && !view.IsDisposed && view.CoreWebView2 != null;
	}

	/// <summary>Runs a script on the view's thread and returns its JSON-encoded result.</summary>
	private static async Task<string> Exec(WebView2 view, string script)
	{
		if (view.InvokeRequired)
		{
			Task<string> task = (Task<string>)view.Invoke(new Func<Task<string>>(() => view.ExecuteScriptAsync(script)));
			return await task;
		}
		return await view.ExecuteScriptAsync(script);
	}

	private static async Task<string> ExecString(WebView2 view, string script)
	{
		string json = await Exec(view, script);
		if (string.IsNullOrEmpty(json) || json == "null")
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<string>(json);
		}
		catch (Exception)
		{
			return null;
		}
	}

	/// <summary>"missing", "nobridge", "loading", "logged_out" or "ready".</summary>
	private static async Task<string> State(WebView2 view)
	{
		// A page that still has an older bridge (version 1, 1.0.15) gets the current one injected ("nobridge").
		return await ExecString(view, "(function(){ try { if (window.__yajesWa && window.__yajesWa.version >= " + BridgeVersion + ") return window.__yajesWa.state(); return window.WPP ? 'nobridge' : 'missing'; } catch (e) { return 'loading'; } })()") ?? "loading";
	}

	/// <summary>Loads wa-js and the bridge into the page when needed and waits until WhatsApp Web is signed in and
	/// wa-js is ready. False when that does not happen within the time (the caller then uses the old path).</summary>
	internal static async Task<bool> EnsureAsync(WebView2 view, int timeoutMs = 20000)
	{
		if (!Usable(view))
		{
			return false;
		}
		try
		{
			DateTime until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
			while (true)
			{
				string state = await State(view);
				if (state == "ready")
				{
					return true;
				}
				if (state == "missing")
				{
					library ??= ReadFile("wppconnect-wa.js");
					if (library == null)
					{
						return false;
					}
					await Exec(view, ConfigScript);
					await Exec(view, "if (!window.WPP) {\n" + library + "\n}\n;'ok'");
					state = "nobridge";
				}
				if (state == "nobridge")
				{
					bridge ??= ReadFile("wa-bridge.js");
					if (bridge == null)
					{
						return false;
					}
					await Exec(view, bridge + "\n;'ok'");
				}
				if (DateTime.UtcNow > until)
				{
					Utils.LogError("WaJs.Ensure", new TimeoutException("wa-js not ready: " + state));
					return false;
				}
				await Task.Delay(250);
				if (!Usable(view))
				{
					return false;
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Ensure", ex);
			return false;
		}
	}

	/// <summary>Runs one bridge call (a JS expression returning a promise) and waits for its JSON answer. Returns
	/// <see cref="WaJsResult.NotStarted"/> when the call never reached the page, null when no answer came in time.</summary>
	private static async Task<string> Call(WebView2 view, string expression, int timeoutMs)
	{
		string key = "k" + Guid.NewGuid().ToString("N");
		string started = await ExecString(view, "(function(){ if (!window.__yajesWa) return 'gone'; return window.__yajesWa.run('" + key + "', function(){ return " + expression + "; }); })()");
		if (started != "started")
		{
			return WaJsResult.NotStarted;
		}
		DateTime until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		while (DateTime.UtcNow < until)
		{
			await Task.Delay(150);
			if (!Usable(view))
			{
				return null;
			}
			string answer = await ExecString(view, "(function(){ return window.__yajesWa ? window.__yajesWa.take('" + key + "') : '{\"ok\":false,\"why\":\"page reloaded\"}'; })()");
			if (answer != null)
			{
				return answer;
			}
		}
		return null;
	}

	/// <summary>Asks WhatsApp whether the number has an account. Never throws.</summary>
	internal static async Task<WaJsResult.Check> CheckAsync(WebView2 view, string number, int timeoutMs = 15000)
	{
		try
		{
			string expression = "window.__yajesWa.check(" + JsonConvert.SerializeObject(number ?? "") + ", " + timeoutMs + ")";
			string answer = await Call(view, expression, timeoutMs + 5000);
			return WaJsResult.ParseCheck(answer);
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Check", ex);
			return WaJsResult.ParseCheck(null);
		}
	}

	/// <summary>Sends one text message and reports what happened: Sent only when WhatsApp's server confirmed it (ack 1
	/// or more), Pending when it still shows the clock after <paramref name="ackMs"/>. Never throws.</summary>
	internal static async Task<WaJsResult.Send> SendTextAsync(WebView2 view, string number, string text, bool linkPreview, int ackMs = 20000)
	{
		try
		{
			string options = "{ checkMs: 15000, sendMs: 60000, ackMs: " + ackMs + (linkPreview ? "" : ", linkPreview: false") + " }";
			string expression = "window.__yajesWa.sendText(" + JsonConvert.SerializeObject(number ?? "") + ", " + JsonConvert.SerializeObject(text ?? "") + ", " + options + ")";
			string answer = await Call(view, expression, 60000 + 15000 + ackMs + 15000);
			return WaJsResult.ParseSend(answer);
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Send", ex);
			// The call may have reached the page: treat it as "may have been sent", never send it again.
			return new WaJsResult.Send { State = WaJsResult.SendState.FailedWhileSending, Why = ex.Message };
		}
	}

	/// <summary>Looks in the chat itself for a message sent to this number through the old (vendor) path since
	/// <paramref name="sinceUnix"/> (seconds), with this text (any message when the text is empty, for media), and reads
	/// its ack. Never throws; Unknown when the helper is not ready.</summary>
	internal static async Task<WaJsResult.Confirm> ConfirmAsync(WebView2 view, string number, string text, long sinceUnix, int timeoutMs = 20000)
	{
		try
		{
			if (!await EnsureAsync(view, 10000))
			{
				return new WaJsResult.Confirm { State = WaJsResult.ConfirmState.Unknown, Why = "helper not ready" };
			}
			string expression = "window.__yajesWa.confirm(" + JsonConvert.SerializeObject(number ?? "") + ", " + JsonConvert.SerializeObject(text ?? "") + ", " + sinceUnix + ", { ms: " + timeoutMs + " })";
			string answer = await Call(view, expression, timeoutMs + 20000);
			return WaJsResult.ParseConfirm(answer);
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Confirm", ex);
			return new WaJsResult.Confirm { State = WaJsResult.ConfirmState.Unknown, Why = ex.Message };
		}
	}
}
