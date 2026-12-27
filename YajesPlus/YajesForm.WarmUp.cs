using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private sealed class WarmUpLogEntry
	{
		public string Time { get; set; }

		public string Kind { get; set; }

		public string From { get; set; }

		public string To { get; set; }

		public string Message { get; set; }
	}

	private sealed class WarmUpParticipant
	{
		public string Id { get; set; }

		public string Name { get; set; }

		public string Number { get; set; }

		public WebView2 View { get; set; }
	}

	private const int WarmUpMinSeconds = 0;

	private const int WarmUpMaxSeconds = 600;

	private const int WarmUpLogLimit = 200;

	private static readonly bool warmUpCommandsRegistered = RegisterToolCommands("warm-up.", (form, type, payload) => form.ExecuteWarmUpCommand(type, payload));

	private readonly List<WarmUpLogEntry> warmUpLog = new List<WarmUpLogEntry>();

	private readonly List<WarmUpParticipant> warmUpParticipants = new List<WarmUpParticipant>();

	private readonly List<string> warmUpMessages = new List<string>();

	private readonly Random warmUpRandom = new Random();

	private bool warmUpRunning;

	private bool warmUpStarting;

	private bool warmUpPaused;

	private bool warmUpConnectionPaused;

	private bool warmUpReconnectNotified;

	private bool warmUpGroupMode;

	private int warmUpGeneration;

	private int warmUpSent;

	private int warmUpFailed;

	private int warmUpRounds;

	private int warmUpMethod = 1;

	private int warmUpPauseFrom;

	private int warmUpPauseTo;

	private int warmUpWaitFrom = 5;

	private int warmUpWaitTo = 10;

	private int warmUpElapsedSeconds;

	private DateTime warmUpStartedAt;

	private string warmUpCurrentFrom = "";

	private string warmUpCurrentTo = "";

	private string warmUpCurrentMessage = "";

	private string warmUpGroupId = "";

	private string warmUpGroupName = "";

	private string warmUpDefaultMessage;

	private CancellationTokenSource warmUpCts;

	private static string WarmUpText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteWarmUpCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "warm-up.state":
			RefreshConnectionQuietly();
			return new WebCommandResult { Data = WarmUpSnapshot(payload.Value<bool?>("isGroup") ?? false) };
		case "warm-up.accounts":
			RefreshConnectionQuietly();
			return new WebCommandResult { Data = new { accounts = WarmUpAccountsForWeb(), connected = webConnection == "connected", connection = webConnection } };
		case "warm-up.start":
			return WarmUpStart(payload);
		case "warm-up.pause":
			return WarmUpPause(payload);
		case "warm-up.stop":
			return WarmUpStop();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private void RefreshConnectionQuietly()
	{
		try
		{
			RefreshWebConnection();
		}
		catch (Exception)
		{
		}
	}

	private WebCommandResult WarmUpStart(JObject payload)
	{
		if (warmUpRunning || warmUpStarting)
		{
			throw new InvalidOperationException(WarmUpText("A warm-up session is already running. Stop it first.", "هناك جلسة تهيئة قيد التشغيل. أوقفها أولًا."));
		}
		bool isGroup = payload.Value<bool?>("isGroup") ?? false;
		List<string> ids = WarmUpReadIds(payload);
		if (ids.Count == 0)
		{
			throw new InvalidOperationException(WarmUpText("Choose at least one account.", "اختر حسابًا واحدًا على الأقل."));
		}
		if (!isGroup && ids.Count < 2)
		{
			throw new InvalidOperationException(WarmUpText("Choose at least two accounts for Account Warm-up.", "اختر حسابين على الأقل لتهيئة الحساب."));
		}
		string text = payload.Value<string>("message") ?? "";
		List<string> lines = text.Split('\n')
			.Select(line => line.Trim())
			.Where(line => line.Length > 0)
			.ToList();
		if (lines.Count == 0)
		{
			throw new InvalidOperationException(WarmUpText("Write at least one conversation line.", "اكتب سطر محادثة واحدًا على الأقل."));
		}
		int waitFrom = WarmUpRangeValue(payload, "waitFrom", 5);
		int waitTo = WarmUpRangeValue(payload, "waitTo", 10);
		int pauseFrom = WarmUpRangeValue(payload, "pauseFrom", 0);
		int pauseTo = WarmUpRangeValue(payload, "pauseTo", 0);
		if (waitTo < waitFrom)
		{
			waitTo = waitFrom;
		}
		if (pauseTo < pauseFrom)
		{
			pauseTo = pauseFrom;
		}
		string groupId = payload.Value<string>("groupId") ?? "";
		int generation = ++warmUpGeneration;
		warmUpCts = new CancellationTokenSource();
		CancellationToken token = warmUpCts.Token;
		warmUpLog.Clear();
		warmUpParticipants.Clear();
		warmUpMessages.Clear();
		warmUpMessages.AddRange(lines);
		warmUpStarting = true;
		warmUpRunning = false;
		warmUpPaused = false;
		warmUpConnectionPaused = false;
		warmUpReconnectNotified = false;
		warmUpGroupMode = isGroup;
		warmUpMethod = WarmUpClamp(payload.Value<int?>("method") ?? 1, 1, 2);
		warmUpPauseFrom = pauseFrom;
		warmUpPauseTo = pauseTo;
		warmUpWaitFrom = waitFrom;
		warmUpWaitTo = waitTo;
		warmUpSent = 0;
		warmUpFailed = 0;
		warmUpRounds = 0;
		warmUpElapsedSeconds = 0;
		warmUpGroupId = "";
		warmUpGroupName = "";
		warmUpCurrentFrom = "";
		warmUpCurrentTo = "";
		warmUpCurrentMessage = "";
		warmUpStartedAt = DateTime.Now;
		WarmUpLog("info", "", "", WarmUpText("Preparing accounts...", "جارٍ تجهيز الحسابات..."));
		return new WebCommandResult
		{
			Async = async delegate
			{
				try
				{
					await WarmUpPrepareAsync(ids, isGroup, groupId, generation, token);
					if (generation != warmUpGeneration || token.IsCancellationRequested)
					{
						return WarmUpSnapshot(isGroup);
					}
					warmUpStarting = false;
					warmUpRunning = true;
					WarmUpLog("info", "", "", WarmUpText("Warm-up started.", "بدأت التهيئة."));
					_ = WarmUpLoopAsync(generation, token);
					return WarmUpSnapshot(isGroup);
				}
				catch (OperationCanceledException)
				{
					return WarmUpSnapshot(isGroup);
				}
				catch (Exception ex)
				{
					if (generation == warmUpGeneration)
					{
						warmUpStarting = false;
						warmUpRunning = false;
						WarmUpLog("error", "", "", ex.Message);
						try
						{
							warmUpCts?.Cancel();
						}
						catch (Exception)
						{
						}
					}
					throw;
				}
			}
		};
	}

	private WebCommandResult WarmUpPause(JObject payload)
	{
		if (!warmUpRunning && !warmUpStarting)
		{
			throw new InvalidOperationException(WarmUpText("No warm-up is running.", "لا توجد تهيئة قيد التشغيل."));
		}
		bool? requested = payload.Value<bool?>("paused");
		bool next = requested ?? !warmUpPaused;
		if (!next && webConnection != "connected")
		{
			warmUpPaused = true;
			warmUpConnectionPaused = true;
			warmUpReconnectNotified = false;
			WarmUpLog("info", "", "", WarmUpText("WhatsApp is still disconnected. Warm-up stays paused.", "واتساب ما زال غير متصل. تبقى التهيئة متوقفة مؤقتًا."));
			return new WebCommandResult { Data = WarmUpSnapshot(warmUpGroupMode) };
		}
		warmUpPaused = next;
		if (!next)
		{
			warmUpConnectionPaused = false;
			warmUpReconnectNotified = false;
		}
		WarmUpLog(warmUpPaused ? "paused" : "resumed", "", "", warmUpPaused ? WarmUpText("Warm-up paused.", "تم إيقاف التهيئة مؤقتًا.") : WarmUpText("Warm-up resumed.", "تم استئناف التهيئة."));
		return new WebCommandResult { Data = WarmUpSnapshot(warmUpGroupMode) };
	}

	private WebCommandResult WarmUpStop()
	{
		bool wasActive = warmUpRunning || warmUpStarting;
		if (wasActive)
		{
			warmUpElapsedSeconds = (int)Math.Max(0, (DateTime.Now - warmUpStartedAt).TotalSeconds);
		}
		warmUpRunning = false;
		warmUpStarting = false;
		warmUpPaused = false;
		warmUpConnectionPaused = false;
		warmUpReconnectNotified = false;
		warmUpGeneration++;
		if (warmUpCts != null)
		{
			try
			{
				warmUpCts.Cancel();
			}
			catch (Exception)
			{
			}
		}
		warmUpCurrentFrom = "";
		warmUpCurrentTo = "";
		warmUpCurrentMessage = "";
		if (wasActive)
		{
			WarmUpLog("stopped", "", "", WarmUpText("Warm-up stopped.", "تم إيقاف التهيئة."));
		}
		return new WebCommandResult { Data = WarmUpSnapshot(warmUpGroupMode) };
	}

	private async Task WarmUpPrepareAsync(List<string> ids, bool isGroup, string groupId, int generation, CancellationToken token)
	{
		EnsureAccountsRegistry();
		if (WhatsAppAccounts.Container != null)
		{
			// 1.0.23: every chosen account is started (if it is not yet) and must be confirmed connected by its own
			// probe; no window has to be opened by hand.
			foreach (string id in ids)
			{
				if (WhatsAppAccounts.StateOf(id) != null && !WhatsAppAccounts.StateOf(id).Started)
				{
					WhatsAppAccounts.Connect(id);
				}
			}
			for (int wait = 0; wait < 120 && ids.Any(id => WhatsAppAccounts.StateOf(id) != null && WhatsAppAccounts.StateOf(id).Status == AccountStatus.Connecting); wait++)
			{
				await Task.Delay(500, token);
			}
			foreach (string id in ids)
			{
				if (WhatsAppAccounts.StateOf(id) != null)
				{
					await WhatsAppAccounts.CheckNowAsync(id);
				}
			}
		}
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(WarmUpText("Open the WhatsApp browser first, then connect your accounts.", "افتح متصفح واتساب أولًا ثم اربط حساباتك."));
		}
		if (webConnection != "connected" && WhatsAppAccounts.Container == null)
		{
			for (int attempt = 0; attempt < 6 && webConnection != "connected"; attempt++)
			{
				RefreshConnectionQuietly();
				await Task.Delay(500, token);
			}
		}
		if (webConnection != "connected" && WhatsAppAccounts.Container == null)
		{
#if STORE_EDITION
			throw new InvalidOperationException(WarmUpText("WhatsApp is not connected. Link it from your phone, then try again.", "واتساب غير متصل. اربطه من هاتفك ثم أعد المحاولة."));
#else
			throw new InvalidOperationException(WarmUpText("WhatsApp is not connected. Open the browser and scan the QR code first.", "واتساب غير متصل. افتح المتصفح وامسح رمز QR أولًا."));
#endif
		}
		DataTable table = new SqLiteBaseRepository().ReadData();
		Dictionary<string, DataRow> byId = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
		foreach (DataRow row in table.Rows)
		{
			byId[Convert.ToString(row["ID"])] = row;
		}
		Dictionary<string, WebView2> open = WarmUpOpenViews(browser, table);
		List<string> missing = new List<string>();
		List<WarmUpParticipant> prepared = new List<WarmUpParticipant>();
		foreach (string id in ids)
		{
			DataRow row;
			if (!byId.TryGetValue(id, out row))
			{
				continue;
			}
			WebView2 view;
			if (!open.TryGetValue(id, out view) || view == null || view.IsDisposed || (WhatsAppAccounts.IsContainer(browser) && !WhatsAppAccounts.IsConnected(id)))
			{
				// 1.0.23: with the account registry an account counts only once its own probe confirmed it is signed in.
				missing.Add(Convert.ToString(row["sessionName"]));
				continue;
			}
			prepared.Add(new WarmUpParticipant
			{
				Id = id,
				Name = Convert.ToString(row["sessionName"]),
				View = view
			});
		}
		if (missing.Count > 0)
		{
			throw new InvalidOperationException(WhatsAppAccounts.Container != null
#if STORE_EDITION
				? WarmUpText("These accounts are not connected: ", "هذه الحسابات غير متصلة: ") + string.Join(", ", missing)
#else
				? WarmUpText("These accounts are not connected (open them and scan the QR code): ", "هذه الحسابات غير متصلة (افتحها وامسح رمز QR): ") + string.Join(", ", missing)
#endif
				: WarmUpText("Open these accounts in the WhatsApp browser first: ", "افتح هذه الحسابات في متصفح واتساب أولًا: ") + string.Join(", ", missing));
		}
		if (!isGroup && prepared.Count < 2)
		{
			throw new InvalidOperationException(WarmUpText("Choose at least two accounts for Account Warm-up.", "اختر حسابين على الأقل لتهيئة الحساب."));
		}
		if (isGroup && prepared.Count < 1)
		{
			throw new InvalidOperationException(WarmUpText("Choose at least one account.", "اختر حسابًا واحدًا على الأقل."));
		}
		foreach (WarmUpParticipant participant in prepared)
		{
			token.ThrowIfCancellationRequested();
			if (generation != warmUpGeneration)
			{
				return;
			}
			await WarmUpReadyViewAsync(participant, generation, token);
			await WarmUpEnsureInjectedAsync(participant.View);
		}
		if (isGroup)
		{
			await WarmUpPrepareGroupAsync(prepared, groupId, token);
		}
		else
		{
			foreach (WarmUpParticipant participant in prepared)
			{
				token.ThrowIfCancellationRequested();
				if (generation != warmUpGeneration)
				{
					return;
				}
				string number = await WarmUpTimeout(WPPHelper.getMyUserId(participant.View), 60, WarmUpText("Reading the account number timed out.", "انتهت مهلة قراءة رقم الحساب."), token);
				if (string.IsNullOrWhiteSpace(number))
				{
					throw new InvalidOperationException(WarmUpText("This account is not signed in: ", "هذا الحساب غير مسجل الدخول: ") + participant.Name);
				}
				participant.Number = number;
			}
			WarmUpShuffle(prepared);
		}
		token.ThrowIfCancellationRequested();
		if (generation != warmUpGeneration)
		{
			return;
		}
		warmUpParticipants.Clear();
		warmUpParticipants.AddRange(prepared);
	}

	private async Task WarmUpPrepareGroupAsync(List<WarmUpParticipant> prepared, string groupId, CancellationToken token)
	{
		HashSet<string> common = null;
		Dictionary<string, WAPI_GroupModel> catalog = new Dictionary<string, WAPI_GroupModel>(StringComparer.OrdinalIgnoreCase);
		List<string> order = new List<string>();
		foreach (WarmUpParticipant participant in prepared)
		{
			token.ThrowIfCancellationRequested();
			List<WAPI_GroupModel> groups = await WarmUpTimeout(WPPHelper.getMyGroupsShort(participant.View), 90, WarmUpText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."), token);
			if (groups == null)
			{
				groups = new List<WAPI_GroupModel>();
			}
			HashSet<string> ids = new HashSet<string>(groups.Select(group => group.GroupId), StringComparer.OrdinalIgnoreCase);
			if (common == null)
			{
				common = ids;
				foreach (WAPI_GroupModel group in groups)
				{
					if (!string.IsNullOrEmpty(group.GroupId) && !catalog.ContainsKey(group.GroupId))
					{
						catalog[group.GroupId] = group;
						order.Add(group.GroupId);
					}
				}
			}
			else
			{
				common.IntersectWith(ids);
			}
		}
		if (common == null)
		{
			common = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		}
		string chosen;
		if (!string.IsNullOrWhiteSpace(groupId))
		{
			if (!common.Contains(groupId))
			{
				throw new InvalidOperationException(WarmUpText("The chosen group is not shared by all selected accounts.", "المجموعة المختارة غير مشتركة بين كل الحسابات المحددة."));
			}
			chosen = groupId;
		}
		else
		{
			chosen = order.FirstOrDefault(id => common.Contains(id)) ?? common.FirstOrDefault();
		}
		if (string.IsNullOrWhiteSpace(chosen))
		{
			throw new InvalidOperationException(WarmUpText("The selected accounts do not share any group.", "لا تشترك الحسابات المحددة في أي مجموعة."));
		}
		warmUpGroupId = chosen;
		WAPI_GroupModel model;
		warmUpGroupName = catalog.TryGetValue(chosen, out model) && model != null && !string.IsNullOrWhiteSpace(model.GroupName) ? model.GroupName : chosen;
	}

	private static async Task WarmUpEnsureInjectedAsync(WebView2 view)
	{
		if (await WPPHelper.isWPPinjected(view))
		{
			return;
		}
		await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
		await Task.Delay(500);
	}

	private async Task WarmUpReadyViewAsync(WarmUpParticipant participant, int generation, CancellationToken token)
	{
		TabPage tab = WarmUpFindTabPage(participant.View);
		TabControl owner = tab == null ? null : tab.Parent as TabControl;
		TabPage previous = owner == null ? null : owner.SelectedTab;
		if (owner != null && previous != tab)
		{
			owner.SelectedTab = tab;
		}
		if (participant.View.Parent is MainUC main)
		{
			main.EnsureInitialized();
		}
		try
		{
			DateTime end = DateTime.Now.AddSeconds(25);
			while (participant.View != null && !participant.View.IsDisposed && participant.View.CoreWebView2 == null && DateTime.Now < end && generation == warmUpGeneration)
			{
				await Task.Delay(250, token);
			}
		}
		finally
		{
			if (owner != null && previous != null && previous != tab && !previous.IsDisposed)
			{
				owner.SelectedTab = previous;
			}
		}
		if (participant.View == null || participant.View.IsDisposed || participant.View.CoreWebView2 == null)
		{
			throw new InvalidOperationException(WarmUpText("The WhatsApp browser is still starting. Try again in a moment.", "متصفح واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
	}

	private async Task WarmUpActivateAsync(WarmUpParticipant participant, CancellationToken token)
	{
		TabPage tab = WarmUpFindTabPage(participant.View);
		if (tab == null || !(tab.Parent is TabControl owner) || owner.SelectedTab == tab)
		{
			return;
		}
		owner.SelectedTab = tab;
		await Task.Delay(250, token);
	}

	private static TabPage WarmUpFindTabPage(Control control)
	{
		Control current = control;
		while (current != null)
		{
			if (current is TabPage page)
			{
				return page;
			}
			current = current.Parent;
		}
		return null;
	}

	private static async Task<T> WarmUpTimeout<T>(Task<T> task, int seconds, string message, CancellationToken token)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds), token));
		if (completed != task)
		{
			_ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
			token.ThrowIfCancellationRequested();
			throw new TimeoutException(message);
		}
		return await task;
	}

	private static async Task WarmUpAwaitOrCancel(Task task, CancellationToken token)
	{
		if (!token.CanBeCanceled)
		{
			await task;
			return;
		}
		TaskCompletionSource<bool> cancelled = new TaskCompletionSource<bool>();
		using (token.Register(delegate { cancelled.TrySetResult(true); }))
		{
			Task completed = await Task.WhenAny(task, cancelled.Task);
			if (completed != task)
			{
				_ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
				throw new OperationCanceledException(token);
			}
		}
		await task;
	}

	private async Task WarmUpLoopAsync(int generation, CancellationToken token)
	{
		try
		{
			while (warmUpRunning && generation == warmUpGeneration)
			{
				if (!await WarmUpWaitWhilePausedAsync(generation, token))
				{
					break;
				}
				if (!await WarmUpConnectionReadyAsync(generation, token))
				{
					continue;
				}
				List<WarmUpParticipant> participants = warmUpParticipants.ToList();
				if (warmUpGroupMode)
				{
					if (participants.Count == 0)
					{
						break;
					}
					foreach (WarmUpParticipant from in participants)
					{
						if (!await WarmUpWaitWhilePausedAsync(generation, token))
						{
							break;
						}
						if (!await WarmUpConnectionReadyAsync(generation, token))
						{
							break;
						}
						await WarmUpSendGroupAsync(from, generation, token);
						await WarmUpDelayAsync(WarmUpNextWait(), token);
					}
				}
				else if (warmUpMethod == 2)
				{
					if (participants.Count < 2)
					{
						break;
					}
					for (int i = 0; i < participants.Count - 1 && warmUpRunning; i++)
					{
						for (int j = i + 1; j < participants.Count && warmUpRunning; j++)
						{
							if (!await WarmUpWaitWhilePausedAsync(generation, token))
							{
								break;
							}
							if (!await WarmUpConnectionReadyAsync(generation, token))
							{
								break;
							}
							await WarmUpSendAsync(participants[i], participants[j], generation, token);
							await WarmUpDelayAsync(WarmUpNextWait(), token);
							if (!await WarmUpWaitWhilePausedAsync(generation, token))
							{
								break;
							}
							if (!await WarmUpConnectionReadyAsync(generation, token))
							{
								break;
							}
							await WarmUpSendAsync(participants[j], participants[i], generation, token);
							await WarmUpDelayAsync(WarmUpNextWait(), token);
						}
					}
				}
				else
				{
					if (participants.Count < 2)
					{
						break;
					}
					for (int k = 0; k < participants.Count && warmUpRunning; k++)
					{
						if (!await WarmUpWaitWhilePausedAsync(generation, token))
						{
							break;
						}
						if (!await WarmUpConnectionReadyAsync(generation, token))
						{
							break;
						}
						WarmUpParticipant from2 = participants[k];
						WarmUpParticipant to = participants[(k + 1) % participants.Count];
						await WarmUpSendAsync(from2, to, generation, token);
						await WarmUpDelayAsync(WarmUpNextWait(), token);
					}
				}
				if (warmUpPaused)
				{
					continue;
				}
				if (!warmUpRunning || generation != warmUpGeneration)
				{
					break;
				}
				warmUpRounds++;
				if (warmUpPauseTo > 0)
				{
					await WarmUpDelayAsync(WarmUpNextPause(), token);
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			WarmUpLog("error", "", "", ex.Message);
			Utils.LogError("WarmUp", ex);
		}
		finally
		{
			if (generation == warmUpGeneration)
			{
				warmUpElapsedSeconds = (int)Math.Max(0, (DateTime.Now - warmUpStartedAt).TotalSeconds);
				warmUpRunning = false;
				warmUpPaused = false;
				warmUpConnectionPaused = false;
				warmUpReconnectNotified = false;
				warmUpCurrentFrom = "";
				warmUpCurrentTo = "";
				warmUpCurrentMessage = "";
				WarmUpLog("done", "", "", WarmUpText("Warm-up finished.", "انتهت التهيئة."));
			}
		}
	}

	private async Task<bool> WarmUpConnectionReadyAsync(int generation, CancellationToken token)
	{
		for (int attempt = 0; attempt < 3; attempt++)
		{
			if (webConnection == "connected")
			{
				return true;
			}
			await Task.Delay(1000, token);
		}
		if (generation != warmUpGeneration)
		{
			return false;
		}
		if (!warmUpPaused)
		{
			warmUpPaused = true;
			warmUpConnectionPaused = true;
			warmUpReconnectNotified = false;
			WarmUpLog("paused", "", "", WarmUpText("WhatsApp disconnected. Warm-up paused automatically.", "انقطع الاتصال بواتساب. تم إيقاف التهيئة مؤقتًا تلقائيًا."));
		}
		else if (!warmUpConnectionPaused)
		{
			warmUpConnectionPaused = true;
			warmUpReconnectNotified = false;
		}
		return false;
	}

	private async Task<bool> WarmUpWaitWhilePausedAsync(int generation, CancellationToken token)
	{
		while (warmUpRunning && generation == warmUpGeneration && warmUpPaused)
		{
			if (warmUpConnectionPaused && !warmUpReconnectNotified && webConnection == "connected")
			{
				warmUpReconnectNotified = true;
				WarmUpLog("info", "", "", WarmUpText("WhatsApp reconnected. Press Resume to continue.", "تمت إعادة الاتصال بواتساب. اضغط استئناف للمتابعة."));
			}
			await Task.Delay(400, token);
		}
		return warmUpRunning && generation == warmUpGeneration;
	}

	private static async Task WarmUpDelayAsync(int seconds, CancellationToken token)
	{
		int milliseconds = Math.Max(0, seconds) * 1000;
		if (milliseconds <= 0)
		{
			token.ThrowIfCancellationRequested();
			return;
		}
		await Task.Delay(milliseconds, token);
	}

	private string WarmUpGuardSkipReason(string number)
	{
		if (SendGuardIsPaused())
		{
			string pausedReason = SendGuardReason(number);
			return pausedReason.Length > 0 ? pausedReason : WarmUpText("Sending is paused in the Safety Center.", "الإرسال متوقف في مركز الأمان.");
		}
		if (SendGuardIsBlocked(number))
		{
			string blockedReason = SendGuardReason(number);
			return blockedReason.Length > 0 ? blockedReason : WarmUpText("This number is in cooldown.", "هذا الرقم ضمن فترة التهدئة.");
		}
		if (SendGuardDailyCapReached())
		{
			return WarmUpText("Daily send cap reached. Warm-up send skipped.", "تم بلوغ الحد اليومي للإرسال. تم تجاوز إرسال التهيئة.");
		}
		return "";
	}

	private async Task WarmUpSendAsync(WarmUpParticipant from, WarmUpParticipant to, int generation, CancellationToken token)
	{
		token.ThrowIfCancellationRequested();
		string guardReason = WarmUpGuardSkipReason(to.Number);
		if (guardReason.Length > 0)
		{
			if (generation == warmUpGeneration)
			{
				WarmUpLog("info", from.Name, to.Name, guardReason);
			}
			return;
		}
		string message = WarmUpPickMessage();
		int delayMs = WarmUpNextDelayMs();
		await WarmUpActivateAsync(from, token);
		token.ThrowIfCancellationRequested();
		warmUpCurrentFrom = from.Name;
		warmUpCurrentTo = to.Name;
		warmUpCurrentMessage = message;
		try
		{
			await WarmUpAwaitOrCancel(WPPHelper.SendMessageFull(from.View, to.Number, delayMs, message), token);
			if (generation == warmUpGeneration)
			{
				warmUpSent++;
				WarmUpLog("sent", from.Name, to.Name, message);
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex)
		{
			if (generation == warmUpGeneration)
			{
				warmUpFailed++;
				WarmUpLog("error", from.Name, to.Name, ex.Message);
			}
		}
	}

	private async Task WarmUpSendGroupAsync(WarmUpParticipant from, int generation, CancellationToken token)
	{
		token.ThrowIfCancellationRequested();
		string guardReason = WarmUpGuardSkipReason(warmUpGroupId);
		if (guardReason.Length > 0)
		{
			if (generation == warmUpGeneration)
			{
				WarmUpLog("info", from.Name, warmUpGroupName, guardReason);
			}
			return;
		}
		string message = WarmUpPickMessage();
		int delayMs = WarmUpNextDelayMs();
		await WarmUpActivateAsync(from, token);
		token.ThrowIfCancellationRequested();
		warmUpCurrentFrom = from.Name;
		warmUpCurrentTo = warmUpGroupName;
		warmUpCurrentMessage = message;
		try
		{
			await WarmUpAwaitOrCancel(WPPHelper.SendMessageFullGroupRT(from.View, warmUpGroupId, delayMs, message, ""), token);
			if (generation == warmUpGeneration)
			{
				warmUpSent++;
				WarmUpLog("sent", from.Name, warmUpGroupName, message);
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex)
		{
			if (generation == warmUpGeneration)
			{
				warmUpFailed++;
				WarmUpLog("error", from.Name, warmUpGroupName, ex.Message);
			}
		}
	}

	private string WarmUpPickMessage()
	{
		if (warmUpMessages.Count == 0)
		{
			return "";
		}
		return warmUpMessages[warmUpRandom.Next(0, warmUpMessages.Count)];
	}

	private int WarmUpNextWait()
	{
		int min = Math.Min(warmUpWaitFrom, warmUpWaitTo);
		int max = Math.Max(warmUpWaitFrom, warmUpWaitTo);
		return min == max ? min : warmUpRandom.Next(min, max + 1);
	}

	private int WarmUpNextPause()
	{
		int min = Math.Min(warmUpPauseFrom, warmUpPauseTo);
		int max = Math.Max(warmUpPauseFrom, warmUpPauseTo);
		return min == max ? min : warmUpRandom.Next(min, max + 1);
	}

	private int WarmUpNextDelayMs()
	{
		int min = Math.Min(warmUpWaitFrom, warmUpWaitTo) * 1000;
		int max = Math.Max(warmUpWaitFrom, warmUpWaitTo) * 1000 + 1000;
		return warmUpRandom.Next(min, max);
	}

	private void WarmUpShuffle(List<WarmUpParticipant> list)
	{
		for (int i = list.Count - 1; i > 0; i--)
		{
			int j = warmUpRandom.Next(0, i + 1);
			WarmUpParticipant value = list[i];
			list[i] = list[j];
			list[j] = value;
		}
	}

	private void WarmUpLog(string kind, string from, string to, string message)
	{
		warmUpLog.Add(new WarmUpLogEntry
		{
			Time = DateTime.Now.ToString("HH:mm:ss"),
			Kind = kind ?? "",
			From = from ?? "",
			To = to ?? "",
			Message = message ?? ""
		});
		if (warmUpLog.Count > WarmUpLogLimit)
		{
			warmUpLog.RemoveRange(0, warmUpLog.Count - WarmUpLogLimit);
		}
	}

	private object WarmUpSnapshot(bool isGroup)
	{
		bool active = warmUpRunning || warmUpStarting;
		int elapsed = active && warmUpStartedAt != default(DateTime)
			? (int)Math.Max(0, (DateTime.Now - warmUpStartedAt).TotalSeconds)
			: warmUpElapsedSeconds;
		return new
		{
			running = warmUpRunning,
			starting = warmUpStarting,
			paused = warmUpPaused,
			connectionPaused = warmUpConnectionPaused,
			connection = webConnection,
			isGroup = active ? warmUpGroupMode : isGroup,
			connected = webConnection == "connected",
			method = warmUpMethod,
			sent = warmUpSent,
			failed = warmUpFailed,
			rounds = warmUpRounds,
			elapsedSeconds = elapsed,
			group = new
			{
				id = warmUpGroupId,
				name = warmUpGroupName
			},
			current = new
			{
				from = warmUpCurrentFrom,
				to = warmUpCurrentTo,
				message = warmUpCurrentMessage
			},
			participants = warmUpParticipants.Select(participant => new
			{
				id = participant.Id,
				name = participant.Name
			}).ToList(),
			log = warmUpLog.Select(entry => new
			{
				time = entry.Time,
				kind = entry.Kind,
				from = entry.From,
				to = entry.To,
				message = entry.Message
			}).ToList(),
			defaultMessage = WarmUpDefaultMessage()
		};
	}

	private string WarmUpDefaultMessage()
	{
		if (warmUpDefaultMessage != null)
		{
			return warmUpDefaultMessage;
		}
		try
		{
			string path = Path.Combine(AppContext.BaseDirectory, "dataset.txt");
			warmUpDefaultMessage = File.Exists(path)
				? File.ReadAllText(path).Replace("\r\n", "\n").Replace("\r", "\n").Trim()
				: "";
		}
		catch (Exception)
		{
			warmUpDefaultMessage = "";
		}
		return warmUpDefaultMessage;
	}

	private List<object> WarmUpAccountsForWeb()
	{
		List<object> list = new List<object>();
		DataTable table = new SqLiteBaseRepository().ReadData();
		Dictionary<string, WebView2> open = WarmUpOpenViews(Utils.waSenderBrowser, table);
		bool registry = WhatsAppAccounts.Container != null;
		foreach (DataRow row in table.Rows)
		{
			string id = Convert.ToString(row["ID"]);
			AccountState live = WhatsAppAccounts.StateOf(id);
			list.Add(new
			{
				id = id,
				sessionId = Convert.ToString(row["sesionID"]),
				name = Convert.ToString(row["sessionName"]),
				isDefault = Convert.ToString(row["isDefault"]) == "1",
				// 1.0.23: every account of the registry, "open" = confirmed connected by its own probe.
				open = registry ? WhatsAppAccounts.IsConnected(id) : open.ContainsKey(id),
				status = live != null ? live.StatusName : (open.ContainsKey(id) ? "connecting" : "logged-out"),
				detail = live != null ? live.Detail : "",
				number = live != null ? live.Number : "",
				profileName = live != null ? live.ProfileName : "",
				canStart = live != null && (live.HasSession || live.Started)
			});
		}
		return list;
	}

	private Dictionary<string, WebView2> WarmUpOpenViews(YajesBrowser browser, DataTable table)
	{
		Dictionary<string, WebView2> map = new Dictionary<string, WebView2>(StringComparer.OrdinalIgnoreCase);
		if (browser == null || browser.IsDisposed || table == null)
		{
			return map;
		}
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			WebView2 view = browser.singleMainUC.webView21;
			if (view != null && !view.IsDisposed)
			{
				DataRow match = null;
				string sessionId = browser.sessionId ?? "";
				foreach (DataRow row in table.Rows)
				{
					if (!string.IsNullOrEmpty(sessionId))
					{
						if (string.Equals(Convert.ToString(row["sesionID"]), sessionId, StringComparison.OrdinalIgnoreCase))
						{
							match = row;
							break;
						}
					}
					else if (Convert.ToString(row["isDefault"]) == "1")
					{
						match = row;
					}
				}
				if (match == null && string.IsNullOrEmpty(sessionId) && table.Rows.Count > 0)
				{
					match = table.Rows[0];
				}
				if (match != null)
				{
					map[Convert.ToString(match["ID"])] = view;
				}
			}
		}
		if (browser.tabControl1 != null)
		{
			foreach (TabPage tab in browser.tabControl1.TabPages)
			{
				DataRow tag = tab.Tag as DataRow;
				if (tag == null)
				{
					continue;
				}
				WebView2 view = WarmUpFindWebView(tab);
				if (view != null && !view.IsDisposed)
				{
					map[Convert.ToString(tag["ID"])] = view;
				}
			}
		}
		return map;
	}

	private static WebView2 WarmUpFindWebView(Control parent)
	{
		if (parent == null)
		{
			return null;
		}
		Control[] found = parent.Controls.Find("webView21", searchAllChildren: true);
		return found.Length > 0 ? found[0] as WebView2 : null;
	}

	private static List<string> WarmUpReadIds(JObject payload)
	{
		List<string> ids = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Action<string> add = delegate(string value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return;
			}
			string id = value.Trim();
			if (seen.Add(id))
			{
				ids.Add(id);
			}
		};
		if (payload["accountIds"] is JArray array)
		{
			foreach (JToken token in array)
			{
				add(Convert.ToString(token));
			}
		}
		string single = payload.Value<string>("accountId") ?? "";
		foreach (string part in single.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
		{
			add(part);
		}
		return ids;
	}

	private static int WarmUpRangeValue(JObject payload, string name, int fallback)
	{
		JToken token = payload[name];
		if (token == null || token.Type == JTokenType.Null)
		{
			return fallback;
		}
		int value;
		try
		{
			value = token.Value<int>();
		}
		catch (Exception)
		{
			throw new InvalidOperationException(WarmUpText("Enter whole numbers between 0 and 600 seconds.", "أدخل أرقامًا صحيحة بين 0 و600 ثانية."));
		}
		if (value < WarmUpMinSeconds || value > WarmUpMaxSeconds)
		{
			throw new InvalidOperationException(WarmUpText("Enter whole numbers between 0 and 600 seconds.", "أدخل أرقامًا صحيحة بين 0 و600 ثانية."));
		}
		return value;
	}

	private static int WarmUpClamp(int value, int min, int max)
	{
		return Math.Max(min, Math.Min(max, value));
	}
}
