using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

/// <summary>
/// 1.0.23: the account registry. Every saved WhatsApp account stays open at the same time, each in its own WhatsApp
/// Web view (own WebView2 profile, as before), as one tab of a single hidden window (the "accounts container", a
/// multi-account <see cref="YajesBrowser"/>). Before 1.0.23 the app kept one "current" window
/// (<c>Utils.waSenderBrowser</c>): opening account 2 made account 1 invisible to warm-up, sending, auto reply and the
/// tools, and a campaign closed and reopened windows to regroup accounts.
///
/// - On start every account with a saved session is connected in the background, one after the other (a few seconds
///   apart). An account that was never linked shows "logged-out" until the user opens it and scans its QR code.
/// - Each account has its own status (connecting / connected / logged-out / error), its WhatsApp number and profile
///   name. "connected" is only ever reported after a probe of that account's page saw its chats.
/// - <see cref="Changed"/> fires whenever a status, number or the list of accounts changes; the main window pushes an
///   "accounts" event to the Web UI so every page shows the same live list.
/// - <c>Utils.waSenderBrowser</c> falls back to the container, so the old code paths (campaign runs, tools) use the
///   container and pick an account by its tab (<c>Utils.GetWebViewById</c>). Closing it from old code only hides it.
/// </summary>
internal static class WhatsAppAccounts
{
	private static YajesBrowser container;

	private static readonly Dictionary<string, AccountState> states = new Dictionary<string, AccountState>(StringComparer.Ordinal);

	private static readonly List<string> order = new List<string>();

	private static readonly Queue<string> startQueue = new Queue<string>();

	private static readonly Dictionary<string, DateTime> lastReload = new Dictionary<string, DateTime>(StringComparer.Ordinal);

	private static Timer timer;

	private static bool probing;

	private static DateTime lastStart = DateTime.MinValue;

	/// <summary>Seconds between two accounts starting (each start is a browser process and a WhatsApp Web load).</summary>
	private const int StartGapSeconds = 4;

	/// <summary>Hosts the container hidden inside the main window. Set by YajesForm.</summary>
	internal static Func<YajesBrowser, bool> Park;

	/// <summary>Shows the container inside the main window. Set by YajesForm.</summary>
	internal static Action<YajesBrowser> Present;

	/// <summary>Fires on the UI thread when anything the pages show changed.</summary>
	internal static event Action Changed;

	internal static bool ShuttingDown { get; private set; }

	/// <summary>The container when it is open, else null.</summary>
	internal static YajesBrowser Container
	{
		get
		{
			YajesBrowser browser = container;
			return browser != null && !browser.IsDisposed && !browser.Disposing ? browser : null;
		}
	}

	internal static bool IsContainer(YajesBrowser browser)
	{
		return browser != null && ReferenceEquals(browser, Container);
	}

	/// <summary>Opens the container (if needed) and queues every account with a saved session to connect.</summary>
	internal static void Start(bool connectSaved)
	{
		if (ShuttingDown)
		{
			return;
		}
		YajesBrowser browser = EnsureContainer();
		if (browser == null)
		{
			return;
		}
		Sync();
		if (connectSaved)
		{
			foreach (string id in order.ToList())
			{
				if (states.TryGetValue(id, out AccountState state) && state.HasSession && !state.Started)
				{
					Enqueue(id);
				}
			}
		}
		EnsureTimer();
	}

	private static YajesBrowser EnsureContainer()
	{
		YajesBrowser browser = Container;
		if (browser != null)
		{
			return browser;
		}
		browser = new YajesBrowser(true) { IsAccountsContainer = true, sessionId = "" };
		container = browser;
		bool parked = false;
		try
		{
			parked = Park != null && Park(browser);
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppAccounts.Park", ex);
		}
		if (!parked)
		{
			// The host could not take it (another WhatsApp window is parked): create it hidden on its own.
			try
			{
				browser.ShowInTaskbar = false;
				browser.Opacity = 0;
				browser.Show();
				browser.Hide();
				browser.Opacity = 1;
			}
			catch (Exception ex)
			{
				Utils.LogError("WhatsAppAccounts.Create", ex);
			}
		}
		foreach (AccountState state in states.Values)
		{
			state.Started = false;
		}
		SendDiagnostics.Write("accounts", "accounts window created");
		return browser;
	}

	private static void EnsureTimer()
	{
		if (timer != null)
		{
			return;
		}
		timer = new Timer { Interval = 2000 };
		timer.Tick += async delegate { await TickAsync(); };
		timer.Start();
	}

	private static bool HasSavedSession(string sessionId)
	{
		if (string.IsNullOrWhiteSpace(sessionId))
		{
			return false;
		}
		try
		{
			string folder = Path.Combine(Config.GetProfilesFolderPath(), sessionId, "EBWebView");
			return Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any();
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool proxyPasswordsChecked;

	/// <summary>1.0.28: proxy passwords saved in plain text by an older version are protected (DPAPI, current Windows user)
	/// once per start, the same way a proxy saved today is stored. A password that is already protected is left alone.</summary>
	private static void ProtectOldProxyPasswords(DataTable table)
	{
		if (proxyPasswordsChecked || table == null || !table.Columns.Contains("Proxy_Password"))
		{
			return;
		}
		proxyPasswordsChecked = true;
		foreach (DataRow row in table.Rows)
		{
			string password = Convert.ToString(row["Proxy_Password"]) ?? "";
			string session = Convert.ToString(row["sesionID"]) ?? "";
			if (password.Length == 0 || session.Length == 0 || password.StartsWith("dpapi:", StringComparison.Ordinal))
			{
				continue;
			}
			string protectedPassword = Utils.ProtectSecret(password);
			if (protectedPassword == password)
			{
				continue;
			}
			try
			{
				int enabled = Convert.ToString(row["Proxy_Enabled"]) == "1" ? 1 : 0;
				new SqLiteBaseRepository().setProxyDetails(session, Convert.ToString(row["Proxy_Server"]) ?? "", Convert.ToString(row["Proxy_Port"]) ?? "", Convert.ToString(row["Proxy_UserName"]) ?? "", protectedPassword, enabled);
			}
			catch (Exception ex)
			{
				Utils.LogError("WhatsAppAccounts.ProtectProxy", ex);
			}
		}
	}

	/// <summary>Reads the saved accounts again (added, deleted, renamed, new primary) and updates the tabs and states.</summary>
	internal static void Sync()
	{
		YajesBrowser browser = Container;
		bool changed = false;
		try
		{
			if (browser != null && browser.SyncAccountTabs())
			{
				changed = true;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppAccounts.Sync", ex);
		}
		DataTable table;
		try
		{
			table = new SqLiteBaseRepository().ReadData();
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppAccounts.Read", ex);
			return;
		}
		ProtectOldProxyPasswords(table);
		List<string> ids = new List<string>();
		DateTime now = DateTime.UtcNow;
		foreach (DataRow row in table.Rows)
		{
			string id = Convert.ToString(row["ID"]) ?? "";
			if (id.Length == 0)
			{
				continue;
			}
			ids.Add(id);
			string session = Convert.ToString(row["sesionID"]) ?? "";
			string name = Convert.ToString(row["sessionName"]) ?? "";
			bool isDefault = Convert.ToString(row["isDefault"]) == "1";
			if (!states.TryGetValue(id, out AccountState state))
			{
				state = new AccountState { Id = id };
				states[id] = state;
				changed = true;
			}
			bool hadSession = state.HasSession;
			state.HasSession = HasSavedSession(session);
			if (state.SessionId != session || state.Name != name || state.IsDefault != isDefault || hadSession != state.HasSession)
			{
				changed = true;
			}
			state.SessionId = session;
			state.Name = name;
			state.IsDefault = isDefault;
			if (!state.Started)
			{
				AccountStatusRules.Initial(state, now);
			}
		}
		foreach (string gone in states.Keys.Where(k => !ids.Contains(k)).ToList())
		{
			states.Remove(gone);
			changed = true;
		}
		ids = ids.OrderByDescending(id => states[id].IsDefault).ToList();
		if (!order.SequenceEqual(ids))
		{
			order.Clear();
			order.AddRange(ids);
			changed = true;
		}
		if (changed)
		{
			SelectDefaultWhenIdle();
			RaiseChanged();
		}
	}

	private static void Enqueue(string id)
	{
		if (!startQueue.Contains(id))
		{
			startQueue.Enqueue(id);
		}
	}

	/// <summary>Starts one account now (user asked: open it, or a campaign / tool needs it).</summary>
	internal static void Connect(string id)
	{
		Start(connectSaved: false);
		StartNow(id);
	}

	/// <summary>Connects every saved account that is not running yet (also the ones without a saved session, which then
	/// show their QR code).</summary>
	internal static void ConnectAll()
	{
		Start(connectSaved: false);
		foreach (string id in order.ToList())
		{
			if (states.TryGetValue(id, out AccountState state) && !state.Started)
			{
				Enqueue(id);
			}
		}
	}

	private static void StartNow(string id)
	{
		if (string.IsNullOrEmpty(id) || !states.TryGetValue(id, out AccountState state))
		{
			return;
		}
		MainUC view = MainUCFor(id);
		if (view == null || view.IsDisposed)
		{
			return;
		}
		if (!state.Started)
		{
			state.Started = true;
			state.Since = DateTime.UtcNow;
			state.Status = AccountStatus.Connecting;
#if STORE_EDITION
			state.Detail = "connecting";
#else
			state.Detail = "starting WhatsApp Web";
#endif
			lastStart = DateTime.UtcNow;
			try
			{
				view.InitializeInBackground();
			}
			catch (Exception ex)
			{
				Utils.LogError("WhatsAppAccounts.Start", ex);
				state.Status = AccountStatus.Error;
				state.Detail = "could not start";
			}
			SendDiagnostics.Write("accounts", "starting account " + id + (state.HasSession ? " (saved session)" : " (not linked yet)"));
			RaiseChanged();
		}
	}

	/// <summary>Shows one account's WhatsApp page inside the main window (to scan its QR code or look at it).</summary>
	internal static void Show(string id)
	{
		Start(connectSaved: false);
		YajesBrowser browser = Container;
		if (browser == null)
		{
			return;
		}
		string target = string.IsNullOrEmpty(id) ? DefaultId() : id;
		Select(target);
		StartNow(target);
		try
		{
			Present?.Invoke(browser);
			MainUCFor(target)?.EnsureInitialized();
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppAccounts.Show", ex);
		}
	}

	internal static string DefaultId()
	{
		foreach (string id in order)
		{
			if (states.TryGetValue(id, out AccountState state) && state.IsDefault)
			{
				return id;
			}
		}
		return order.FirstOrDefault() ?? "";
	}

	internal static string IdForSession(string sessionId)
	{
		foreach (AccountState state in states.Values)
		{
			if (string.Equals(state.SessionId, sessionId, StringComparison.OrdinalIgnoreCase))
			{
				return state.Id;
			}
		}
		return "";
	}

	internal static MainUC MainUCFor(string id)
	{
		YajesBrowser browser = Container;
		if (browser == null || string.IsNullOrEmpty(id))
		{
			return null;
		}
		return browser.AccountTabs().FirstOrDefault(t => t.Item1 == id)?.Item3;
	}

	/// <summary>The account's WhatsApp Web view, or null when it is not open.</summary>
	internal static WebView2 ViewFor(string id)
	{
		MainUC main = MainUCFor(id);
		WebView2 view = main?.webView21;
		return view != null && !view.IsDisposed ? view : null;
	}

	/// <summary>Makes this account the selected tab, so old code that reads "the active WhatsApp view" works on it.</summary>
	internal static bool Select(string id)
	{
		YajesBrowser browser = Container;
		if (browser == null || string.IsNullOrEmpty(id))
		{
			return false;
		}
		TabPage page = browser.AccountTabs().FirstOrDefault(t => t.Item1 == id)?.Item2;
		if (page == null)
		{
			return false;
		}
		try
		{
			if (!ReferenceEquals(browser.tabControl1.SelectedTab, page))
			{
				browser.tabControl1.SelectedTab = page;
			}
			return true;
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppAccounts.Select", ex);
			return false;
		}
	}

	/// <summary>When the user is not looking at the container, keep the primary account selected (the account the
	/// single-account tools use unless a page picks another).</summary>
	private static void SelectDefaultWhenIdle()
	{
		YajesBrowser browser = Container;
		if (browser != null && !browser.Visible)
		{
			Select(DefaultId());
		}
	}

	internal static AccountState StateOf(string id)
	{
		return !string.IsNullOrEmpty(id) && states.TryGetValue(id, out AccountState state) ? state : null;
	}

	internal static bool IsConnected(string id)
	{
		AccountState state = StateOf(id);
		return state != null && AccountStatusRules.CanSend(state.Status);
	}

	/// <summary>Every account in display order (primary first).</summary>
	internal static List<AccountState> List()
	{
		return order.Where(states.ContainsKey).Select(id => states[id]).ToList();
	}

	/// <summary>Checks one account at once (for example right before a campaign uses it). Returns its status.</summary>
	internal static async Task<AccountStatus> CheckNowAsync(string id)
	{
		AccountState state = StateOf(id);
		if (state == null)
		{
			return AccountStatus.Error;
		}
		if (await ProbeAsync(state))
		{
			RaiseChanged();
		}
		return state.Status;
	}

	private static async Task TickAsync()
	{
		if (probing || ShuttingDown)
		{
			return;
		}
		probing = true;
		try
		{
			if (Container == null)
			{
				return;
			}
			if (startQueue.Count > 0 && (DateTime.UtcNow - lastStart).TotalSeconds >= StartGapSeconds)
			{
				StartNow(startQueue.Dequeue());
			}
			bool changed = false;
			DateTime now = DateTime.UtcNow;
			foreach (AccountState state in List())
			{
				double age = (now - state.CheckedAt).TotalSeconds;
				double every = state.Status == AccountStatus.Connected ? 15 : state.Status == AccountStatus.Error ? 8 : 3;
				if (age < every)
				{
					continue;
				}
				// 1.0.23: one account whose check throws never stops the others from being checked; it is retried on
				// the next tick and, after a few failures in a row, no longer shown as connected.
				try
				{
					if (await ProbeAsync(state))
					{
						changed = true;
					}
				}
				catch (Exception ex)
				{
					if (AccountStatusRules.ProbeFailed(state, DateTime.UtcNow))
					{
						changed = true;
					}
					if (state.ProbeFailures == AccountStatusRules.MaxProbeFailures)
					{
						SendDiagnostics.Write("accounts", "account " + state.Id + " check failing: " + ex.GetType().Name + " " + ex.Message);
						changed = true;
					}
				}
			}
			if (changed)
			{
				RaiseChanged();
			}
		}
		catch (Exception ex)
		{
			SendDiagnostics.Write("accounts", "check failed: " + ex.GetType().Name + " " + ex.Message);
		}
		finally
		{
			probing = false;
		}
	}

	private static async Task<bool> ProbeAsync(AccountState state)
	{
		WebView2 view = ViewFor(state.Id);
		if (!state.Started && view != null && view.CoreWebView2 != null)
		{
			// Started by showing its tab (the user opened it) rather than by the registry.
			state.Started = true;
			state.Since = DateTime.UtcNow;
		}
		if (!state.Started)
		{
			view = null;
		}
		bool pageReady = view != null && view.CoreWebView2 != null;
		WaStage stage = WaStage.Unknown;
		if (pageReady)
		{
			try
			{
				stage = await WaJs.StageAsync(view);
			}
			catch (Exception)
			{
				stage = WaStage.Unknown;
			}
		}
		AccountStatus before = state.Status;
		bool changed = AccountStatusRules.Apply(state, new AccountProbe { PageReady = pageReady, Stage = stage }, DateTime.UtcNow);
		if (before != state.Status)
		{
			SendDiagnostics.Write("accounts", "account " + state.Id + ": " + AccountStatusRules.Name(before) + " -> " + state.StatusName + " (" + state.Detail + ")");
		}
		if (state.Status == AccountStatus.Connected && state.Number.Length == 0 && view != null)
		{
			if (await ReadIdentityAsync(state, view))
			{
				changed = true;
			}
		}
		if (state.Status == AccountStatus.Error && state.Detail == "not responding" && pageReady)
		{
			// WhatsApp Web keeps the session: reload a stuck page, at most every 3 minutes.
			lastReload.TryGetValue(state.Id, out DateTime last);
			if ((DateTime.UtcNow - last).TotalMinutes >= 3 && System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
			{
				lastReload[state.Id] = DateTime.UtcNow;
				state.Recoveries++;
				SendDiagnostics.Write("accounts", "account " + state.Id + " not responding: reloading its page (" + state.Recoveries + ")");
				try
				{
					view.Reload();
				}
				catch (Exception)
				{
				}
			}
		}
		return changed;
	}

#if STORE_EDITION
	private const string IdentityScript = "";
#else
	private const string IdentityScript = "(function(){try{var W=window.WPP;if(!W||!W.conn||!W.conn.getMyUserId)return '';var id=W.conn.getMyUserId();var wid=id?(id._serialized||String(id)):'';var name='';try{if(W.profile&&W.profile.getMyProfileName){name=W.profile.getMyProfileName()||'';}}catch(e){}return JSON.stringify({wid:wid,name:String(name||'')});}catch(e){return '';}})()";
#endif

	private static async Task<bool> ReadIdentityAsync(AccountState state, WebView2 view)
	{
		try
		{
			string raw = await view.ExecuteScriptAsync(IdentityScript);
			string text = raw == null || raw == "null" ? "" : JToken.Parse(raw).Value<string>() ?? "";
			if (text.Length == 0)
			{
				return false;
			}
			JObject identity = JObject.Parse(text);
			string number = AccountStatusRules.NumberFromWid(identity.Value<string>("wid"));
			string name = (identity.Value<string>("name") ?? "").Trim();
			if (number.Length == 0)
			{
				return false;
			}
			bool changed = number != state.Number || name != state.ProfileName;
			state.Number = number;
			state.ProfileName = name.Length > 60 ? name.Substring(0, 60) : name;
			return changed;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void RaiseChanged()
	{
		try
		{
			Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppAccounts.Changed", ex);
		}
	}

	/// <summary>App exit: lets the container close for real.</summary>
	internal static void Shutdown()
	{
		ShuttingDown = true;
		try
		{
			timer?.Stop();
		}
		catch (Exception)
		{
		}
		YajesBrowser browser = Container;
		if (browser != null)
		{
			browser.AllowClose = true;
		}
	}

	/// <summary>What the pages get: one row per account.</summary>
	internal static List<object> Snapshot(Func<string, int> remainingToday = null, Func<string, int> sentToday = null)
	{
		List<object> list = new List<object>();
		foreach (AccountState state in List())
		{
			int remaining = -1;
			int sent = 0;
			try
			{
				remaining = remainingToday != null ? remainingToday(state.Id) : -1;
				sent = sentToday != null ? sentToday(state.Id) : 0;
			}
			catch (Exception)
			{
			}
			list.Add(new
			{
				id = state.Id,
				sessionId = state.SessionId,
				name = state.Name,
				isDefault = state.IsDefault,
				status = state.StatusName,
				detail = state.Detail,
				number = state.Number,
				profileName = state.ProfileName,
				linked = state.HasSession,
				started = state.Started,
				since = state.Since.ToString("o"),
				remainingToday = remaining,
				sentToday = sent,
				// 1.0.23: connection health (AccountStatusRules.Health), when it was last checked, recoveries so far.
				health = AccountStatusRules.Health(state, DateTime.UtcNow),
				checkedAt = state.CheckedAt == DateTime.MinValue ? "" : state.CheckedAt.ToString("o"),
				recoveries = state.Recoveries
			});
		}
		return list;
	}
}
