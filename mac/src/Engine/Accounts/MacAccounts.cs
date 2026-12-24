using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Accounts;

/// <summary>One WhatsApp number on this Mac (accounts.json). Each has its own Chrome profile, so each stays linked.</summary>
public sealed class MacAccount
{
	[JsonProperty("id")]
	public string Id { get; set; } = "";

	[JsonProperty("sessionId")]
	public string SessionId { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("isDefault")]
	public bool IsDefault { get; set; }

	/// <summary>The account's own number (digits), read from WhatsApp once it is signed in.</summary>
	[JsonProperty("number")]
	public string Number { get; set; } = "";

	/// <summary>Was signed in on this Mac before: connect it in the background when the app opens.</summary>
	[JsonProperty("linked")]
	public bool Linked { get; set; }
}

/// <summary>
/// 1.0.25: the WhatsApp accounts of the Mac app (Windows: the accounts table + WhatsAppAccounts.cs). Every account has its
/// own WhatsApp Web page in Chrome (its own profile folder), connects in the background and reports the same live status
/// names as Windows (AccountStatusRules, linked): connecting, connected, logged-out, error. The first account keeps the
/// Chrome profile of the 0.1 preview, so a Mac that was linked before stays linked.
/// </summary>
internal sealed class MacAccounts : IDisposable
{
	/// <summary>The session id of the first account: its profile is the 0.1 preview's (WhatsApp/Chrome).</summary>
	public const string LegacySession = "mac";

	public const int MaxAccounts = 20;

	private readonly object sync = new object();

	private readonly Dictionary<string, WaSession> sessions = new Dictionary<string, WaSession>(StringComparer.Ordinal);

	private readonly Dictionary<string, string> lastStage = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly Dictionary<string, DateTime> since = new Dictionary<string, DateTime>(StringComparer.Ordinal);

	private List<MacAccount> accounts;

	private bool disposed;

	/// <summary>Raised (background thread) when an account was added, removed, renamed or its status changed.</summary>
	public event Action Changed;

	/// <summary>Delivered / read ticks from one account's page (account id, message key, ack).</summary>
	public event Action<string, List<KeyValuePair<string, int>>> AcksReceived;

	public static string FilePath => Path.Combine(MacPaths.DataFolder, "accounts.json");

	private static bool Arabic => MacSettings.Current.Arabic;

	private static string T(string en, string ar) => Arabic ? ar : en;

	public MacAccounts()
	{
		Load();
	}

	private void Load()
	{
		List<MacAccount> loaded = null;
		try
		{
			if (File.Exists(FilePath))
			{
				loaded = JsonConvert.DeserializeObject<List<MacAccount>>(File.ReadAllText(FilePath));
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.load", ex);
			try
			{
				File.Copy(FilePath, FilePath + ".damaged-" + DateTime.Now.ToString("yyyyMMddHHmmss"), overwrite: true);
			}
			catch (Exception)
			{
			}
		}
		loaded = (loaded ?? new List<MacAccount>()).Where(a => a != null && a.Id.Length > 0 && SafeSession(a.SessionId)).GroupBy(a => a.Id).Select(g => g.First()).ToList();
		if (loaded.Count == 0)
		{
			// The 0.1 preview had one WhatsApp; it becomes the first account (same Chrome profile, same phone link).
			loaded.Add(new MacAccount { Id = "1", SessionId = LegacySession, Name = T("This Mac", "هذا الماك"), IsDefault = true, Linked = MacSettings.Current.WasLinked });
		}
		if (!loaded.Any(a => a.IsDefault))
		{
			loaded[0].IsDefault = true;
		}
		foreach (MacAccount extra in loaded.Where(a => a.IsDefault).Skip(1))
		{
			extra.IsDefault = false;
		}
		lock (sync)
		{
			accounts = loaded;
		}
		Save();
	}

	private void Save()
	{
		try
		{
			List<MacAccount> copy;
			lock (sync)
			{
				copy = accounts.ToList();
			}
			MacPaths.WriteAtomic(FilePath, JsonConvert.SerializeObject(copy, Formatting.Indented));
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.save", ex);
			throw new InvalidOperationException(T("The accounts could not be saved. Check that the data folder can be written to.", "تعذّر حفظ الحسابات. تأكد من إمكانية الكتابة في مجلد البيانات."));
		}
	}

	private static bool SafeSession(string sessionId)
	{
		return !string.IsNullOrEmpty(sessionId) && sessionId.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') && sessionId.Length <= 64;
	}

	public static string ProfileFor(string sessionId)
	{
		return sessionId == LegacySession ? MacPaths.ChromeProfile : Path.Combine(MacPaths.DataFolder, "WhatsApp", "Profiles", sessionId);
	}

	public List<MacAccount> List()
	{
		lock (sync)
		{
			return accounts.OrderByDescending(a => a.IsDefault).ThenBy(a => int.TryParse(a.Id, out int n) ? n : int.MaxValue).ToList();
		}
	}

	public MacAccount Default => List().FirstOrDefault();

	/// <summary>By account id or session id.</summary>
	public MacAccount Find(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		lock (sync)
		{
			return accounts.FirstOrDefault(a => a.Id == key) ?? accounts.FirstOrDefault(a => a.SessionId == key);
		}
	}

	public MacAccount Require(string key)
	{
		return Find(key) ?? throw new InvalidOperationException(T("That account no longer exists.", "هذا الحساب لم يعد موجودًا."));
	}

	/// <summary>The account's WhatsApp page (created on first use, not opened until Start).</summary>
	public WaSession Session(MacAccount account)
	{
		if (account == null)
		{
			return null;
		}
		lock (sync)
		{
			if (disposed)
			{
				throw new ObjectDisposedException(nameof(MacAccounts));
			}
			if (!sessions.TryGetValue(account.SessionId, out WaSession session))
			{
				string id = account.Id;
				session = new WaSession(ProfileFor(account.SessionId), "account " + id);
				session.Changed += () => OnSessionChanged(id);
				session.AcksReceived += acks => RaiseAcks(id, acks);
				sessions[account.SessionId] = session;
			}
			return session;
		}
	}

	public WaSession Session(string key) => Session(Find(key));

	/// <summary>The page of an account when it was already created (never creates one).</summary>
	public WaSession Existing(MacAccount account)
	{
		lock (sync)
		{
			return account != null && sessions.TryGetValue(account.SessionId, out WaSession session) ? session : null;
		}
	}

	public MacAccount Add(string name)
	{
		string clean = string.Join(" ", (name ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
		if (clean.Length == 0)
		{
			throw new InvalidOperationException(T("Enter an account name.", "اكتب اسمًا للحساب."));
		}
		if (clean.Length > 20)
		{
			clean = clean.Substring(0, 20).Trim();
		}
		MacAccount account;
		lock (sync)
		{
			if (accounts.Any(a => string.Equals(a.Name, clean, StringComparison.CurrentCultureIgnoreCase)))
			{
				throw new InvalidOperationException(T("An account with this name already exists.", "يوجد حساب بهذا الاسم."));
			}
			if (accounts.Count >= MaxAccounts)
			{
				throw new InvalidOperationException(T("You have the most WhatsApp accounts allowed on this Mac (" + MaxAccounts + "). Delete one first.", "وصلت إلى الحد الأقصى لحسابات واتساب على هذا الماك (" + MaxAccounts + "). احذف حسابًا أولًا."));
			}
			int next = accounts.Select(a => int.TryParse(a.Id, out int n) ? n : 0).DefaultIfEmpty(0).Max() + 1;
			account = new MacAccount { Id = next.ToString(System.Globalization.CultureInfo.InvariantCulture), SessionId = Guid.NewGuid().ToString("N"), Name = clean, IsDefault = accounts.Count == 0 };
			accounts.Add(account);
		}
		Save();
		Raise();
		return account;
	}

	public void Rename(string key, string name)
	{
		MacAccount account = Require(key);
		string clean = string.Join(" ", (name ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
		if (clean.Length == 0)
		{
			throw new InvalidOperationException(T("Enter an account name.", "اكتب اسمًا للحساب."));
		}
		lock (sync)
		{
			account.Name = clean.Length > 20 ? clean.Substring(0, 20).Trim() : clean;
		}
		Save();
		Raise();
	}

	public void SetDefault(string key)
	{
		if (string.IsNullOrWhiteSpace(key))
		{
			throw new InvalidOperationException(T("Choose an account first.", "اختر حسابًا أولًا."));
		}
		MacAccount chosen = Require(key);
		lock (sync)
		{
			foreach (MacAccount account in accounts)
			{
				account.IsDefault = account == chosen;
			}
		}
		Save();
		Raise();
	}

	/// <summary>Deletes an account: its WhatsApp page is closed and its Chrome profile (the phone link) removed.</summary>
	public void Remove(string sessionId)
	{
		if (string.IsNullOrWhiteSpace(sessionId))
		{
			throw new InvalidOperationException(T("Choose an account first.", "اختر حسابًا أولًا."));
		}
		MacAccount account = Find(sessionId);
		if (account == null || account.SessionId != sessionId && account.Id != sessionId)
		{
			throw new InvalidOperationException(T("That account no longer exists.", "هذا الحساب لم يعد موجودًا."));
		}
		if (account.IsDefault)
		{
			throw new InvalidOperationException(T("The default account cannot be deleted. Make another account the default first.", "لا يمكن حذف الحساب الافتراضي. اجعل حسابًا آخر افتراضيًا أولًا."));
		}
		WaSession session;
		lock (sync)
		{
			accounts.Remove(account);
			sessions.TryGetValue(account.SessionId, out session);
			sessions.Remove(account.SessionId);
		}
		Save();
		try
		{
			session?.Dispose();
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.remove", ex);
		}
		_ = Task.Run(async () =>
		{
			// Chrome needs a moment to let go of the profile.
			await Task.Delay(1500);
			try
			{
				string profile = Path.GetFullPath(ProfileFor(account.SessionId));
				string root = Path.GetFullPath(Path.Combine(MacPaths.DataFolder, "WhatsApp", "Profiles")) + Path.DirectorySeparatorChar;
				if (profile.StartsWith(root, StringComparison.Ordinal) && Directory.Exists(profile))
				{
					Directory.Delete(profile, recursive: true);
				}
			}
			catch (Exception ex)
			{
				MacLog.Error("accounts.profile", ex);
			}
		});
		Raise();
	}

	/// <summary>Connects every account that was signed in before (the app just opened).</summary>
	public void ConnectLinked()
	{
		foreach (MacAccount account in List().Where(a => a.Linked))
		{
			Session(account).Start();
		}
	}

	public void ConnectAll()
	{
		foreach (MacAccount account in List())
		{
			Session(account).Start();
		}
	}

	/// <summary>The status names of Windows (AccountStatusRules.Name) and the same detail keys (acc.detail.*).</summary>
	public AccountState State(MacAccount account)
	{
		WaSession session = Existing(account);
		AccountState state = new AccountState
		{
			Id = account.Id,
			SessionId = account.SessionId,
			Name = account.Name,
			IsDefault = account.IsDefault,
			HasSession = account.Linked,
			Number = account.Number ?? "",
			Started = session != null && session.Wanted,
			CheckedAt = session != null && session.Wanted ? session.LastLook : DateTime.MinValue
		};
		string stage = session?.Stage ?? WaSession.Off;
		lock (sync)
		{
			if (since.TryGetValue(account.Id, out DateTime at))
			{
				state.Since = at;
			}
		}
		switch (stage)
		{
		case WaSession.Ready:
			state.Status = AccountStatus.Connected;
			break;
		case WaSession.Qr:
			state.Status = AccountStatus.LoggedOut;
			state.Detail = account.Linked ? "scan the QR code" : "not linked yet";
			break;
		case WaSession.Elsewhere:
			state.Status = AccountStatus.LoggedOut;
			state.Detail = "open in another window";
			break;
		case WaSession.Failed:
			state.Status = AccountStatus.Error;
			state.Detail = session?.ErrorCode == "chrome" ? "chrome" : "";
			break;
		case WaSession.Off:
			// Not opened on this Mac yet in this session: what Windows shows for an account that is not started.
			state.Status = account.Linked ? AccountStatus.Connecting : AccountStatus.LoggedOut;
			state.Detail = account.Linked ? "waiting to start" : "not linked yet";
			break;
		default:
			state.Status = AccountStatus.Connecting;
			break;
		}
		return state;
	}

	/// <summary>The accounts as the page reads them (Windows WhatsAppAccounts.Snapshot, same names).</summary>
	public List<object> Snapshot(Func<string, int> sentToday)
	{
		List<object> list = new List<object>();
		foreach (MacAccount account in List())
		{
			AccountState state = State(account);
			int sent = 0;
			try
			{
				sent = sentToday != null ? sentToday(account.Id) : 0;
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
				// No daily limit per number on the Mac (Windows: Safety Center); -1 = not limited.
				remainingToday = -1,
				sentToday = sent,
				health = state.Started ? AccountStatusRules.Health(state, DateTime.UtcNow) : "idle",
				checkedAt = state.CheckedAt == DateTime.MinValue ? "" : state.CheckedAt.ToString("o"),
				recoveries = 0,
				proxy = ""
			});
		}
		return list;
	}

	private void OnSessionChanged(string accountId)
	{
		MacAccount account = Find(accountId);
		WaSession session = Existing(account);
		if (account == null || session == null)
		{
			return;
		}
		bool statusChanged;
		lock (sync)
		{
			statusChanged = !lastStage.TryGetValue(accountId, out string before) || before != session.Stage;
			lastStage[accountId] = session.Stage;
			if (statusChanged)
			{
				since[accountId] = DateTime.UtcNow;
			}
		}
		if (session.IsReady)
		{
			bool save = false;
			lock (sync)
			{
				if (!account.Linked)
				{
					account.Linked = true;
					save = true;
				}
			}
			if (account.SessionId == LegacySession && !MacSettings.Current.WasLinked)
			{
				MacSettings.Update(s => s.WasLinked = true);
			}
			if (save)
			{
				TrySave();
			}
			if (string.IsNullOrEmpty(account.Number))
			{
				_ = ReadNumberAsync(account, session);
			}
		}
		Raise();
	}

	private async Task ReadNumberAsync(MacAccount account, WaSession session)
	{
		try
		{
			string me = await session.Page.MyNumberAsync();
			if (!string.IsNullOrEmpty(me))
			{
				lock (sync)
				{
					account.Number = me;
				}
				TrySave();
				Raise();
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.number", ex);
		}
	}

	private void TrySave()
	{
		try
		{
			Save();
		}
		catch (Exception)
		{
		}
	}

	private void RaiseAcks(string accountId, List<KeyValuePair<string, int>> acks)
	{
		try
		{
			AcksReceived?.Invoke(accountId, acks);
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.acks", ex);
		}
	}

	private void Raise()
	{
		try
		{
			Changed?.Invoke();
		}
		catch (Exception ex)
		{
			MacLog.Error("accounts.changed", ex);
		}
	}

	public void Dispose()
	{
		List<WaSession> all;
		lock (sync)
		{
			disposed = true;
			all = sessions.Values.ToList();
			sessions.Clear();
		}
		foreach (WaSession session in all)
		{
			try
			{
				session.Dispose();
			}
			catch (Exception)
			{
			}
		}
	}
}
