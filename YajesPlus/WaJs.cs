using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace YajesPlus;

/// <summary>
/// Number check and sending for contact campaigns through WPPConnect wa-js (wa\wppconnect-wa.js, Apache-2.0) and
/// the small page script wa\wa-bridge.js, in the WhatsApp Web page of the account that sends.
///
/// Why: the vendor script (chatTemplate.csv, "FMARK") answers "false" for every number when anything goes wrong, its
/// sends are fire-and-forget (the campaign marked "Sent" without any answer from WhatsApp), and its "signed in" test
/// (FMARK.isLoggedIn) is true even on the QR page. wa-js is maintained against current WhatsApp Web, tells "no account"
/// apart from "could not ask", and waits for WhatsApp's acknowledgement of each message.
///
/// 1.0.17: one look at the page (wa\wa-probe.js, rules in WaReadiness) decides everything; wa-js is loaded as soon as
/// WhatsApp's loader is in the page (also on the QR page, so it is ready right after the scan) and loaded again after
/// every page load or reload (<see cref="Watch"/>); every step is written to the hidden send log (SendDiagnostics).
///
/// 1.0.19: delivered / read ticks. Every few seconds the ticks WhatsApp reported since the last look are read from the
/// bridge (takeAcks) and stored in the send queue database (SendQueue.ApplyAcks). Read-only: it never changes a send.
/// Optional "typing…" before a send (typingMs, Settings > Sending, off by default).
/// </summary>
internal static class WaJs
{
#if STORE_EDITION
	private const string ConfigScript = "";
#else
	private const string ConfigScript = "window.WPPConfig = window.WPPConfig || { deviceName: false, poweredBy: null, disableGoogleAnalytics: true, googleAnalyticsId: null, linkPreviewApiServers: null, sendStatusToDevice: false, syncAllStatus: false };";
#endif

#if STORE_EDITION
	private const string FallbackProbe = "";
#else
	private const string FallbackProbe = "(function(){try{var d=document;var dom=!d.body?'loading':(d.getElementById('side')||d.getElementById('pane-side'))?'chats':d.querySelector('[data-ref]')?'qr':'other';var w=window.WPP;return JSON.stringify({v:1,dom:dom,loader:!!(window.Debug&&window.Debug.VERSION&&(typeof window.require==='function'||typeof window.__d==='function')),wa:(window.Debug&&window.Debug.VERSION)||null,wpp:w?(w.isReady?'ready':'loading'):'missing',auth:(function(){try{return w&&w.isReady?!!w.conn.isAuthenticated():null}catch(e){return null}})(),bridge:(window.__yajesWa&&window.__yajesWa.version)||0,err:null});}catch(e){return JSON.stringify({err:String(e&&e.message||e)})}})()";
#endif

	private static string library;

	private static string bridge;

	private static string probe;

	private sealed class WatchState
	{
		public int Generation;

		public WaStage LastStage = WaStage.Unknown;

		public string LastWa;
	}

	private static readonly ConditionalWeakTable<WebView2, WatchState> Watched = new ConditionalWeakTable<WebView2, WatchState>();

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

	// ----- Looking at the page -----------------------------------------------------------------------------

	/// <summary>One look at the page. Never throws; a look that could not run is an invalid probe (stage Unknown).</summary>
	internal static async Task<WaProbe> ProbeAsync(WebView2 view)
	{
		if (!Usable(view))
		{
			return new WaProbe { Error = "no page" };
		}
		try
		{
			probe ??= ReadFile("wa-probe.js") ?? FallbackProbe;
			return WaProbe.Parse(await Exec(view, probe));
		}
		catch (Exception ex)
		{
			return new WaProbe { Error = ex.GetType().Name };
		}
	}

	internal static async Task<WaStage> StageAsync(WebView2 view)
	{
		return WaReadiness.Classify(await ProbeAsync(view));
	}

	/// <summary>Loads wa-js or the bridge into the page. False when the file is missing or the page refused it.</summary>
	private static async Task<bool> ActAsync(WebView2 view, WaAction action)
	{
		try
		{
			if (action == WaAction.InjectLibrary)
			{
#if STORE_EDITION
				library ??= null;
#else
				library ??= ReadFile("wppconnect-wa.js");
#endif
				if (library == null)
				{
#if STORE_EDITION
					SendDiagnostics.Write("page", "page library is missing from the install folder");
#else
					SendDiagnostics.Write("wa-js", "wa\\wppconnect-wa.js is missing from the install folder");
#endif
					return false;
				}
				await Exec(view, ConfigScript);
#if STORE_EDITION
				await Exec(view, library + "\n;'ok'");
#else
				await Exec(view, "if (!window.WPP) {\n" + library + "\n}\n;'ok'");
#endif
#if STORE_EDITION
				SendDiagnostics.Write("page", "page library loaded");
#else
				SendDiagnostics.Write("wa-js", "wa-js loaded into the page");
#endif
				return true;
			}
			if (action == WaAction.InjectBridge)
			{
				bridge ??= ReadFile("wa-bridge.js");
				if (bridge == null)
				{
#if STORE_EDITION
					SendDiagnostics.Write("page", "page bridge is missing from the install folder");
#else
					SendDiagnostics.Write("wa-js", "wa\\wa-bridge.js is missing from the install folder");
#endif
					return false;
				}
				await Exec(view, bridge + "\n;'ok'");
				return true;
			}
		}
		catch (Exception ex)
		{
#if STORE_EDITION
			SendDiagnostics.Write("page", "loading " + action + " failed: " + ex.GetType().Name + " " + ex.Message);
#else
			SendDiagnostics.Write("wa-js", "loading " + action + " failed: " + ex.GetType().Name + " " + ex.Message);
#endif
		}
		return false;
	}

	/// <summary>Result of <see cref="EnsureDetailedAsync"/>.</summary>
	internal sealed class Readiness
	{
		public bool Ready;

		public WaStage Stage;

		public WaReadiness.Waiter.Verdict Verdict;

		public string Detail;
	}

	/// <summary>Loads wa-js and the bridge when needed (again after a reload) and waits until the page is signed in and
	/// ready to send. Returns at once when the page shows the QR code. Never throws.</summary>
	internal static async Task<Readiness> EnsureDetailedAsync(WebView2 view, int timeoutMs = 20000)
	{
		Readiness result = new Readiness { Stage = WaStage.Unknown, Verdict = WaReadiness.Waiter.Verdict.TimedOut };
		if (!Usable(view))
		{
			result.Detail = "no WhatsApp page";
			return result;
		}
		WaReadiness.Waiter waiter = new WaReadiness.Waiter(DateTime.UtcNow, TimeSpan.FromMilliseconds(timeoutMs), waitForUser: false);
		try
		{
			while (true)
			{
				WaProbe look = await ProbeAsync(view);
				WaReadiness.Waiter.Verdict verdict = waiter.Feed(look, DateTime.UtcNow);
				result.Stage = waiter.Last;
				result.Verdict = verdict;
				result.Detail = look.ToString();
				if (verdict == WaReadiness.Waiter.Verdict.Act)
				{
					await ActAsync(view, waiter.Action);
					await Task.Delay(300);
				}
				else if (verdict == WaReadiness.Waiter.Verdict.Ready)
				{
					result.Ready = true;
					return result;
				}
				else if (verdict == WaReadiness.Waiter.Verdict.NeedsUser)
				{
					// Prepare wa-js on the QR page anyway, so it is ready right after the scan.
					WaAction pending = WaReadiness.NextAction(look);
					if (pending != WaAction.None)
					{
						await ActAsync(view, pending);
					}
					SendDiagnostics.Write("ready", "not signed in: " + look);
					return result;
				}
				else if (verdict != WaReadiness.Waiter.Verdict.Wait)
				{
					SendDiagnostics.Write("ready", "not ready after " + timeoutMs / 1000 + " s (" + verdict + ", " + waiter.Probes + " looks, " + waiter.FailedProbes + " failed): " + look);
					return result;
				}
				else
				{
					await Task.Delay(250);
				}
				if (!Usable(view))
				{
					result.Detail = "WhatsApp page closed";
					return result;
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Ensure", ex);
			result.Detail = ex.Message;
			return result;
		}
	}

	/// <summary>True when the page is ready to send through wa-js (see <see cref="EnsureDetailedAsync"/>).</summary>
	internal static async Task<bool> EnsureAsync(WebView2 view, int timeoutMs = 20000)
	{
		return (await EnsureDetailedAsync(view, timeoutMs)).Ready;
	}

	// ----- Watching the page (load wa-js after every page load) ----------------------------------------------

	/// <summary>Called once per WhatsApp view, right after its WebView2 is created: after every page load (first load,
	/// reload after sign-in or sign-out, crash recovery) wa-js and the bridge are loaded again as soon as WhatsApp's loader
	/// is there, and page changes (QR shown, signed in, signed out) go to the send log.</summary>
	internal static void Watch(WebView2 view)
	{
		if (!Usable(view))
		{
			return;
		}
		if (Watched.TryGetValue(view, out _))
		{
			return;
		}
		WatchState state = new WatchState();
		Watched.Add(view, state);
		_ = AckLoopAsync(view);
		view.CoreWebView2.NavigationCompleted += (sender, e) =>
		{
			int generation = ++state.Generation;
			SendDiagnostics.Write("page", "page loaded (" + (e.IsSuccess ? "ok" : "error " + e.WebErrorStatus) + ")");
			_ = PrewarmAsync(view, state, generation);
		};
	}

	private static async Task PrewarmAsync(WebView2 view, WatchState state, int generation)
	{
		DateTime until = DateTime.UtcNow.AddMinutes(10);
		int libraryLoads = 0;
		try
		{
			while (DateTime.UtcNow < until && generation == state.Generation && Usable(view))
			{
				WaProbe look = await ProbeAsync(view);
				WaStage stage = WaReadiness.Classify(look);
				if (stage != state.LastStage && stage != WaStage.Unknown)
				{
					SendDiagnostics.Write("page", state.LastStage + " -> " + stage + " (" + look + ")");
					state.LastStage = stage;
				}
				if (look.WaVersion != null && look.WaVersion != state.LastWa)
				{
					state.LastWa = look.WaVersion;
				}
				WaAction action = WaReadiness.NextAction(look);
				if (action == WaAction.InjectLibrary && libraryLoads >= WaReadiness.Waiter.MaxLibraryInjections)
				{
					action = WaAction.None;
				}
				if (action != WaAction.None)
				{
					if (action == WaAction.InjectLibrary)
					{
						libraryLoads++;
					}
					await ActAsync(view, action);
				}
				// Keep watching after wa-js is in: page changes (signed in, signed out) still go to the log, every few seconds.
				bool settled = look.Wpp != "missing" && look.Bridge >= WaReadiness.BridgeVersion;
				await Task.Delay(settled ? 5000 : 1000);
			}
		}
		catch (Exception ex)
		{
			SendDiagnostics.Write("page", "watch stopped: " + ex.GetType().Name + " " + ex.Message);
		}
	}

	// ----- Delivered / read ticks (1.0.19) ------------------------------------------------------------------

	private const string TakeAcksScript = "(function(){try{return window.__yajesWa&&window.__yajesWa.takeAcks?window.__yajesWa.takeAcks():null}catch(e){return null}})()";

	/// <summary>Reads the ticks the bridge collected every 8 seconds while the view lives and stores them. Never throws.</summary>
	private static async Task AckLoopAsync(WebView2 view)
	{
		int failures = 0;
		while (true)
		{
			await Task.Delay(8000);
			if (!Usable(view))
			{
				return;
			}
			try
			{
				string answer = await ExecString(view, TakeAcksScript);
				System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>> acks = WaJsResult.ParseAcks(answer);
				if (acks.Count > 0)
				{
					int changed = await Task.Run(() => SendQueue.Shared.ApplyAcks(acks));
					if (changed > 0)
					{
						SendDiagnostics.Write("ticks", changed + " message(s) delivered or read");
					}
				}
				failures = 0;
			}
			catch (Exception ex)
			{
				// A page that is navigating, or a database that cannot be written: try again later, quietly.
				if (++failures == 3)
				{
					SendDiagnostics.Write("ticks", "reading ticks failed: " + ex.GetType().Name + " " + ex.Message);
				}
			}
		}
	}

	/// <summary>Remembers a message sent to a campaign recipient so its later delivered / read ticks count. Never throws.</summary>
	internal static void RecordSent(string campaignId, string number, WaJsResult.Send result)
	{
		if (result == null || result.State != WaJsResult.SendState.Sent || string.IsNullOrEmpty(campaignId))
		{
			return;
		}
		try
		{
			string key = string.IsNullOrEmpty(result.Key) ? WaJsResult.KeyOf(result.MessageId) : result.Key;
			SendQueue.Shared.RecordMessage(campaignId, number, key, result.Ack ?? 1);
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.RecordSent", ex);
		}
	}

	// ----- Calls into the bridge -----------------------------------------------------------------------------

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
			WaJsResult.Check result = WaJsResult.ParseCheck(answer);
			SendDiagnostics.Write("check", SendDiagnostics.Mask(number) + " -> " + result.State + (string.IsNullOrEmpty(result.Why) ? "" : " (" + result.Why + ")"));
			return result;
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Check", ex);
			return WaJsResult.ParseCheck(null);
		}
	}

	private static async Task<WaJsResult.Send> SendAsync(WebView2 view, string what, string number, string expression, int timeoutMs)
	{
		try
		{
			string answer = await Call(view, expression, timeoutMs);
			WaJsResult.Send result = WaJsResult.ParseSend(answer);
			SendDiagnostics.Write("send", what + " to " + SendDiagnostics.Mask(number) + " -> " + result.State + (string.IsNullOrEmpty(result.Why) ? "" : " (" + result.Why + ")") + (string.IsNullOrEmpty(result.MessageId) ? "" : " id ok") + (result.Typed ? " typed" : ""));
			return result;
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Send", ex);
			SendDiagnostics.Write("send", what + " to " + SendDiagnostics.Mask(number) + " -> exception " + ex.GetType().Name);
			// The call may have reached the page: treat it as "may have been sent", never send it again.
			return new WaJsResult.Send { State = WaJsResult.SendState.FailedWhileSending, Why = ex.Message };
		}
	}

	/// <summary>Sends one text message and reports what happened (WhatsApp acknowledged it, no account, failed before or
	/// after the send started). Never throws.</summary>
	internal static Task<WaJsResult.Send> SendTextAsync(WebView2 view, string number, string text, bool linkPreview, int typingMs = 0)
	{
		typingMs = SendTyping.Clamp(typingMs);
		string options = "{ checkMs: 15000, sendMs: 60000" + (linkPreview ? "" : ", linkPreview: false") + (typingMs > 0 ? ", typingMs: " + typingMs : "") + " }";
		string expression = "window.__yajesWa.sendText(" + JsonConvert.SerializeObject(number ?? "") + ", " + JsonConvert.SerializeObject(text ?? "") + ", " + options + ")";
		return SendAsync(view, "text", number, expression, 90000 + typingMs);
	}

	/// <summary>Sends one file (image, video, voice note/audio, document) with its caption. Never throws.</summary>
	internal static Task<WaJsResult.Send> SendFileAsync(WebView2 view, string number, string dataUrl, string type, string caption, string fileName, string mimeType, bool ptt, int typingMs = 0)
	{
		typingMs = SendTyping.Clamp(typingMs);
		var file = new { data = dataUrl ?? "", type = type ?? "auto-detect", caption = caption ?? "", filename = fileName ?? "", mimetype = mimeType ?? "", ptt };
		string expression = "window.__yajesWa.sendFile(" + JsonConvert.SerializeObject(number ?? "") + ", " + JsonConvert.SerializeObject(file) + ", { checkMs: 15000, sendMs: 180000" + (typingMs > 0 ? ", typingMs: " + typingMs : "") + " })";
		return SendAsync(view, type + " file", number, expression, 210000 + typingMs);
	}

	/// <summary>Sends one poll. Never throws.</summary>
	internal static Task<WaJsResult.Send> SendPollAsync(WebView2 view, string number, string name, string[] choices, int selectableCount, int typingMs = 0)
	{
		typingMs = SendTyping.Clamp(typingMs);
		var poll = new { name = name ?? "", choices = choices ?? new string[0], selectableCount };
		string expression = "window.__yajesWa.sendPoll(" + JsonConvert.SerializeObject(number ?? "") + ", " + JsonConvert.SerializeObject(poll) + ", { checkMs: 15000, sendMs: 60000" + (typingMs > 0 ? ", typingMs: " + typingMs : "") + " })";
		return SendAsync(view, "poll", number, expression, 90000 + typingMs);
	}

	// ----- 1.0.27: linked ids (@lid) -------------------------------------------------------------------------

	/// <summary>Asks WhatsApp Web for the phone number behind a linked id ("1363...@lid" or "lid:1363..."). Returns
	/// "+9665..." or "" when WhatsApp does not say (the caller keeps the lid as an id, never as a number). Never throws.</summary>
	internal static async Task<string> LidToPhoneAsync(WebView2 view, string lid, int timeoutMs = 10000)
	{
		try
		{
			string jid = YajesPlus.Contacts.WaJid.LidJid(lid);
			if (jid.Length == 0 || !Usable(view))
			{
				return "";
			}
			string answer = await Call(view, "window.__yajesWa.lidToPhone ? window.__yajesWa.lidToPhone(" + JsonConvert.SerializeObject(jid) + ", " + timeoutMs + ") : { state: 'unknown', why: 'old bridge' }", timeoutMs + 3000);
			if (string.IsNullOrEmpty(answer) || answer == WaJsResult.NotStarted)
			{
				return "";
			}
			Newtonsoft.Json.Linq.JObject root = Newtonsoft.Json.Linq.JObject.Parse(answer);
			Newtonsoft.Json.Linq.JObject value = root["value"] as Newtonsoft.Json.Linq.JObject;
			if (root.Value<bool?>("ok") != true || value == null || value.Value<string>("state") != "phone")
			{
				return "";
			}
			return YajesPlus.Contacts.WaJid.Phone(value.Value<string>("phone") ?? "");
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.LidToPhone", ex);
			return "";
		}
	}

	/// <summary>The one name to show for a chat (saved name, then verified business name, then profile name), never a
	/// phone number. "" when WhatsApp has none. Never throws.</summary>
	internal static async Task<string> BestNameAsync(WebView2 view, string jid)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(jid) || !Usable(view))
			{
				return "";
			}
			string answer = await ExecString(view, "(function(){try{return window.__yajesWa&&window.__yajesWa.names?JSON.stringify(window.__yajesWa.names(" + JsonConvert.SerializeObject(jid) + ")):null}catch(e){return null}})()");
			if (string.IsNullOrEmpty(answer))
			{
				return "";
			}
			Newtonsoft.Json.Linq.JObject names = Newtonsoft.Json.Linq.JObject.Parse(answer);
			return YajesPlus.Contacts.WaJid.BestName(names.Value<string>("saved"), names.Value<string>("business"), names.Value<string>("push"));
		}
		catch (Exception ex)
		{
			Utils.LogError("WaJs.Names", ex);
			return "";
		}
	}
}
