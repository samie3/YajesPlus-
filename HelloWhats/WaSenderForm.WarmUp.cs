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
using WASender.Models;

namespace HelloWhats;

public partial class WaSenderForm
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

	private static readonly bool warmUpCommandsRegistered = RegisterToolCommands("warm-up.", (form, type, payload) => form.ExecuteWarmUpCommand(type, payload));

	private readonly List<WarmUpLogEntry> warmUpLog = new List<WarmUpLogEntry>();

	private readonly List<WarmUpParticipant> warmUpParticipants = new List<WarmUpParticipant>();

	private readonly List<string> warmUpMessages = new List<string>();

	private readonly Random warmUpRandom = new Random();

	private bool warmUpRunning;

	private bool warmUpStarting;

	private bool warmUpPaused;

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

	private static string WarmUpText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteWarmUpCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "warm-up.state":
			return new WebCommandResult { Data = WarmUpSnapshot(payload.Value<bool?>("isGroup") ?? false) };
		case "warm-up.accounts":
			return new WebCommandResult { Data = new { accounts = WarmUpAccountsForWeb(), connected = webConnection == "connected" } };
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
		int pauseFrom = WarmUpClamp(payload.Value<int?>("pauseFrom") ?? 0, 0, 86400);
		int pauseTo = WarmUpClamp(payload.Value<int?>("pauseTo") ?? 0, 0, 86400);
		int waitFrom = WarmUpClamp(payload.Value<int?>("waitFrom") ?? 5, 0, 86400);
		int waitTo = WarmUpClamp(payload.Value<int?>("waitTo") ?? 10, 0, 86400);
		if (pauseTo < pauseFrom)
		{
			pauseTo = pauseFrom;
		}
		if (waitTo < waitFrom)
		{
			waitTo = waitFrom;
		}
		string groupId = payload.Value<string>("groupId") ?? "";
		int generation = ++warmUpGeneration;
		warmUpLog.Clear();
		warmUpParticipants.Clear();
		warmUpMessages.Clear();
		warmUpMessages.AddRange(lines);
		warmUpStarting = true;
		warmUpRunning = false;
		warmUpPaused = false;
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
					await WarmUpPrepareAsync(ids, isGroup, groupId, generation);
					if (generation != warmUpGeneration)
					{
						return WarmUpSnapshot(isGroup);
					}
					warmUpStarting = false;
					warmUpRunning = true;
					warmUpStartedAt = DateTime.Now;
					WarmUpLog("info", "", "", WarmUpText("Warm-up started.", "بدأت التهيئة."));
					_ = WarmUpLoopAsync(generation);
					return WarmUpSnapshot(isGroup);
				}
				catch (Exception ex)
				{
					if (generation == warmUpGeneration)
					{
						warmUpStarting = false;
						warmUpRunning = false;
						WarmUpLog("error", "", "", ex.Message);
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
		warmUpPaused = requested ?? !warmUpPaused;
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
		warmUpGeneration++;
		warmUpCurrentFrom = "";
		warmUpCurrentTo = "";
		warmUpCurrentMessage = "";
		if (wasActive)
		{
			WarmUpLog("stopped", "", "", WarmUpText("Warm-up stopped.", "تم إيقاف التهيئة."));
		}
		return new WebCommandResult { Data = WarmUpSnapshot(warmUpGroupMode) };
	}

	private async Task WarmUpPrepareAsync(List<string> ids, bool isGroup, string groupId, int generation)
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(WarmUpText("Open the WhatsApp browser first, then connect your accounts.", "افتح متصفح واتساب أولًا ثم اربط حساباتك."));
		}
		if (webConnection != "connected")
		{
			throw new InvalidOperationException(WarmUpText("WhatsApp is not connected. Open the browser and scan the QR code first.", "واتساب غير متصل. افتح المتصفح وامسح رمز QR أولًا."));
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
			if (!open.TryGetValue(id, out view) || view == null || view.IsDisposed)
			{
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
			throw new InvalidOperationException(WarmUpText("Open these accounts in the WhatsApp browser first: ", "افتح هذه الحسابات في متصفح واتساب أولًا: ") + string.Join(", ", missing));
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
			if (generation != warmUpGeneration)
			{
				return;
			}
			await WarmUpReadyViewAsync(participant, generation);
			await WarmUpEnsureInjectedAsync(participant.View);
		}
		if (isGroup)
		{
			await WarmUpPrepareGroupAsync(prepared, groupId);
		}
		else
		{
			foreach (WarmUpParticipant participant in prepared)
			{
				if (generation != warmUpGeneration)
				{
					return;
				}
				string number = await WarmUpTimeout(WPPHelper.getMyUserId(participant.View), 60, WarmUpText("Reading the account number timed out.", "انتهت مهلة قراءة رقم الحساب."));
				if (string.IsNullOrWhiteSpace(number))
				{
					throw new InvalidOperationException(WarmUpText("This account is not signed in: ", "هذا الحساب غير مسجل الدخول: ") + participant.Name);
				}
				participant.Number = number;
			}
			WarmUpShuffle(prepared);
		}
		if (generation != warmUpGeneration)
		{
			return;
		}
		warmUpParticipants.Clear();
		warmUpParticipants.AddRange(prepared);
	}

	private async Task WarmUpPrepareGroupAsync(List<WarmUpParticipant> prepared, string groupId)
	{
		HashSet<string> common = null;
		Dictionary<string, WAPI_GroupModel> catalog = new Dictionary<string, WAPI_GroupModel>(StringComparer.OrdinalIgnoreCase);
		List<string> order = new List<string>();
		foreach (WarmUpParticipant participant in prepared)
		{
			List<WAPI_GroupModel> groups = await WarmUpTimeout(WPPHelper.getMyGroupsShort(participant.View), 90, WarmUpText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."));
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

	private async Task WarmUpReadyViewAsync(WarmUpParticipant participant, int generation)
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
		DateTime end = DateTime.Now.AddSeconds(25);
		while (participant.View != null && !participant.View.IsDisposed && participant.View.CoreWebView2 == null && DateTime.Now < end && generation == warmUpGeneration)
		{
			await Task.Delay(250);
		}
		if (owner != null && previous != null && previous != tab && !previous.IsDisposed)
		{
			owner.SelectedTab = previous;
		}
		if (participant.View == null || participant.View.IsDisposed || participant.View.CoreWebView2 == null)
		{
			throw new InvalidOperationException(WarmUpText("The WhatsApp browser is still starting. Try again in a moment.", "متصفح واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
	}

	private async Task WarmUpActivateAsync(WarmUpParticipant participant)
	{
		TabPage tab = WarmUpFindTabPage(participant.View);
		if (tab == null || !(tab.Parent is TabControl owner) || owner.SelectedTab == tab)
		{
			return;
		}
		owner.SelectedTab = tab;
		await Task.Delay(250);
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

	private static async Task<T> WarmUpTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}

	private async Task WarmUpLoopAsync(int generation)
	{
		try
		{
			while (warmUpRunning && generation == warmUpGeneration)
			{
				if (warmUpPaused)
				{
					await Task.Delay(300);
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
						if (!await WarmUpWaitWhilePausedAsync(generation))
						{
							break;
						}
						await WarmUpSendGroupAsync(from, generation);
						await WarmUpDelayAsync(WarmUpNextWait(), generation);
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
							if (!await WarmUpWaitWhilePausedAsync(generation))
							{
								break;
							}
							await WarmUpSendAsync(participants[i], participants[j], generation);
							await WarmUpDelayAsync(WarmUpNextWait(), generation);
							if (!await WarmUpWaitWhilePausedAsync(generation))
							{
								break;
							}
							await WarmUpSendAsync(participants[j], participants[i], generation);
							await WarmUpDelayAsync(WarmUpNextWait(), generation);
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
						if (!await WarmUpWaitWhilePausedAsync(generation))
						{
							break;
						}
						WarmUpParticipant from2 = participants[k];
						WarmUpParticipant to = participants[(k + 1) % participants.Count];
						await WarmUpSendAsync(from2, to, generation);
						await WarmUpDelayAsync(WarmUpNextWait(), generation);
					}
				}
				if (!warmUpRunning || generation != warmUpGeneration)
				{
					break;
				}
				warmUpRounds++;
				if (warmUpPauseTo > 0)
				{
					await WarmUpDelayAsync(WarmUpNextPause(), generation);
				}
			}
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
				warmUpCurrentFrom = "";
				warmUpCurrentTo = "";
				warmUpCurrentMessage = "";
				WarmUpLog("done", "", "", WarmUpText("Warm-up finished.", "انتهت التهيئة."));
			}
		}
	}

	private async Task<bool> WarmUpWaitWhilePausedAsync(int generation)
	{
		while (warmUpRunning && generation == warmUpGeneration && warmUpPaused)
		{
			await Task.Delay(300);
		}
		return warmUpRunning && generation == warmUpGeneration;
	}

	private async Task WarmUpDelayAsync(int seconds, int generation)
	{
		DateTime end = DateTime.Now.AddSeconds(Math.Max(0, seconds));
		while (warmUpRunning && generation == warmUpGeneration && DateTime.Now < end)
		{
			await Task.Delay(250);
		}
	}

	private async Task WarmUpSendAsync(WarmUpParticipant from, WarmUpParticipant to, int generation)
	{
		string message = WarmUpPickMessage();
		int delayMs = WarmUpNextDelayMs();
		await WarmUpActivateAsync(from);
		warmUpCurrentFrom = from.Name;
		warmUpCurrentTo = to.Name;
		warmUpCurrentMessage = message;
		try
		{
			await WPPHelper.SendMessageFull(from.View, to.Number, delayMs, message);
			if (generation == warmUpGeneration)
			{
				warmUpSent++;
			}
			WarmUpLog("sent", from.Name, to.Name, message);
		}
		catch (Exception ex)
		{
			if (generation == warmUpGeneration)
			{
				warmUpFailed++;
			}
			WarmUpLog("error", from.Name, to.Name, ex.Message);
		}
	}

	private async Task WarmUpSendGroupAsync(WarmUpParticipant from, int generation)
	{
		string message = WarmUpPickMessage();
		int delayMs = WarmUpNextDelayMs();
		await WarmUpActivateAsync(from);
		warmUpCurrentFrom = from.Name;
		warmUpCurrentTo = warmUpGroupName;
		warmUpCurrentMessage = message;
		try
		{
			await WPPHelper.SendMessageFullGroupRT(from.View, warmUpGroupId, delayMs, message, "");
			if (generation == warmUpGeneration)
			{
				warmUpSent++;
			}
			WarmUpLog("sent", from.Name, warmUpGroupName, message);
		}
		catch (Exception ex)
		{
			if (generation == warmUpGeneration)
			{
				warmUpFailed++;
			}
			WarmUpLog("error", from.Name, warmUpGroupName, ex.Message);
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
		if (warmUpLog.Count > 200)
		{
			warmUpLog.RemoveRange(0, warmUpLog.Count - 200);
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
		foreach (DataRow row in table.Rows)
		{
			string id = Convert.ToString(row["ID"]);
			list.Add(new
			{
				id = id,
				sessionId = Convert.ToString(row["sesionID"]),
				name = Convert.ToString(row["sessionName"]),
				isDefault = Convert.ToString(row["isDefault"]) == "1",
				open = open.ContainsKey(id)
			});
		}
		return list;
	}

	private Dictionary<string, WebView2> WarmUpOpenViews(WaSenderBrowser browser, DataTable table)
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

	private static int WarmUpClamp(int value, int min, int max)
	{
		return Math.Max(min, Math.Min(max, value));
	}
}
