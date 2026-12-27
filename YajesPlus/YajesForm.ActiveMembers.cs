using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using WASender.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private const int ActiveMembersPreviewLimit = 500;

	private const int ActiveMembersReadTimeoutSeconds = 1800;

	private const int ActiveMembersPauseTimeoutSeconds = 600;

	private static readonly bool activeMembersToolRegistered = RegisterToolCommands("active-members.", (form, type, payload) => form.ExecuteActiveMembersCommand(type, payload));

	private List<WAPI_GroupModel> activeMembersGroups = new List<WAPI_GroupModel>();

	private List<ActiveMemberModel> activeMembersResults = new List<ActiveMemberModel>();

	private readonly Dictionary<string, ActiveMembersGroupState> activeMembersGroupStates = new Dictionary<string, ActiveMembersGroupState>(StringComparer.OrdinalIgnoreCase);

	private WAPI_GroupModel activeMembersSelectedGroup;

	private bool activeMembersRunning;

	private bool activeMembersStopRequested;

	private bool activeMembersPaused;

	private DateTime activeMembersPausedAt = DateTime.MinValue;

	private TimeSpan activeMembersPausedTotal = TimeSpan.Zero;

	private string activeMembersStatus = "idle";

	private string activeMembersStage = "idle";

	private int activeMembersProgress;

	private string activeMembersMessage = "";

	private DateTime activeMembersStartedAt = DateTime.MinValue;

	private string activeMembersExportedPath = "";

	private sealed class ActiveMembersGroupState
	{
		public string State { get; set; } = "pending";

		public int Members { get; set; }
	}

	private sealed class ActiveMembersRow
	{
		public string Number { get; set; } = "";

		public int Messages { get; set; }

		public int Reported { get; set; }
	}

	private static string ActiveMembersText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteActiveMembersCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "active-members.state":
			return new WebCommandResult { Data = ActiveMembersSnapshot(!(payload.Value<bool?>("light") ?? false)) };
		case "active-members.connect":
			return ActiveMembersConnect();
		case "active-members.groups":
			return ActiveMembersLoadGroups();
		case "active-members.extract":
			return ActiveMembersExtract(payload);
		case "active-members.stop":
			return ActiveMembersStop();
		case "active-members.clear":
			return ActiveMembersClear();
		case "active-members.export":
			return ActiveMembersExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult ActiveMembersConnect()
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return new WebCommandResult
			{
				Data = new { opened = true, state = ActiveMembersSnapshot(false) },
				After = delegate { OpenWebBrowser(); }
			};
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = ActiveMembersView();
				if (!await WPPHelper.isWPPinjected(view))
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(500);
				}
#if STORE_EDITION
				bool ready = await ActiveMembersTimeout(WPPHelper.isWaInited(view), 90, ActiveMembersText("WhatsApp did not finish loading. Try again.", "لم يكتمل تحميل واتساب. أعد المحاولة."));
#else
				bool ready = await ActiveMembersTimeout(WPPHelper.isWaInited(view), 90, ActiveMembersText("WhatsApp did not finish loading. Scan the QR code, then try again.", "لم يكتمل تحميل واتساب. امسح رمز QR ثم أعد المحاولة."));
#endif
				if (!ready)
				{
#if STORE_EDITION
					throw new InvalidOperationException(ActiveMembersText("WhatsApp is not ready yet. Try again.", "واتساب غير جاهز بعد. أعد المحاولة."));
#else
					throw new InvalidOperationException(ActiveMembersText("WhatsApp is not ready yet. Scan the QR code in the browser, then try again.", "واتساب غير جاهز بعد. امسح رمز QR في المتصفح ثم أعد المحاولة."));
#endif
				}
				if (!activeMembersRunning && (activeMembersStatus == "idle" || activeMembersStatus == "paused"))
				{
					activeMembersStatus = "connected";
					activeMembersStage = "idle";
					activeMembersProgress = 0;
					foreach (string key in activeMembersGroupStates.Where(pair => pair.Value.State == "paused").Select(pair => pair.Key).ToList())
					{
						activeMembersGroupStates.Remove(key);
					}
				}
				return ActiveMembersSnapshot(false);
			}
		};
	}

	private WebCommandResult ActiveMembersLoadGroups()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				if (activeMembersRunning)
				{
					throw new InvalidOperationException(ActiveMembersText("An extraction is already running.", "استخراج الأعضاء قيد التشغيل بالفعل."));
				}
				WebView2 view = ActiveMembersView();
				activeMembersStatus = "loading-groups";
				activeMembersStage = "loading-groups";
				activeMembersProgress = 0;
				activeMembersMessage = ActiveMembersText("Reading your WhatsApp groups…", "جارٍ قراءة مجموعات واتساب…");
				try
				{
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(500);
					}
					await ActiveMembersTimeout(WPPHelper.isListReady(view), 90, ActiveMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."));
					List<WAPI_GroupModel> groups = await ActiveMembersRetryOnce(async () => await ActiveMembersTimeout(WPPHelper.getMyGroups(view), 90, ActiveMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات.")));
					activeMembersGroups = groups ?? new List<WAPI_GroupModel>();
					activeMembersStatus = "groups-ready";
					activeMembersStage = "idle";
					activeMembersMessage = "";
					return ActiveMembersSnapshot();
				}
				catch (Exception ex)
				{
					activeMembersStatus = "error";
					activeMembersStage = "error";
					activeMembersMessage = ex.Message;
					throw;
				}
			}
		};
	}

	private WebCommandResult ActiveMembersExtract(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		WAPI_GroupModel group = activeMembersGroups.FirstOrDefault(item => string.Equals(item.GroupId, id, StringComparison.OrdinalIgnoreCase));
		if (group == null)
		{
			throw new InvalidOperationException(activeMembersGroups.Count == 0
				? ActiveMembersText("Load the group list first.", "حمّل قائمة المجموعات أولًا.")
				: ActiveMembersText("That group is no longer available. Reload the groups.", "هذه المجموعة لم تعد متاحة. أعد تحميل المجموعات."));
		}
		if (activeMembersRunning)
		{
			throw new InvalidOperationException(ActiveMembersText("An extraction is already running.", "استخراج الأعضاء قيد التشغيل بالفعل."));
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = ActiveMembersView();
				activeMembersRunning = true;
				activeMembersStopRequested = false;
				activeMembersPaused = false;
				activeMembersPausedAt = DateTime.MinValue;
				activeMembersPausedTotal = TimeSpan.Zero;
				activeMembersSelectedGroup = group;
				activeMembersStartedAt = DateTime.Now;
				activeMembersResults = new List<ActiveMemberModel>();
				activeMembersExportedPath = "";
				activeMembersStatus = "extracting";
				activeMembersStage = "connecting";
				activeMembersProgress = 5;
				activeMembersMessage = ActiveMembersText("Reading messages from the selected group…", "جارٍ قراءة الرسائل من المجموعة المحددة…");
				ActiveMembersSetGroupState(group.GroupId, "running", 0);
				try
				{
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(500);
					}
					await ActiveMembersTimeout(WPPHelper.isListReady(view), 90, ActiveMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."));
					activeMembersStage = "reading";
					activeMembersProgress = 20;
					List<ActiveMemberModel> members = await ActiveMembersReadGroup(view, group);
					if (activeMembersStopRequested)
					{
						activeMembersStatus = "stopped";
						activeMembersStage = "stopped";
						activeMembersMessage = ActiveMembersText("Stopped. The partial result was discarded.", "تم الإيقاف. تم تجاهل النتيجة الجزئية.");
						ActiveMembersSetGroupState(group.GroupId, "stopped", 0);
						return ActiveMembersSnapshot();
					}
					activeMembersResults = members ?? new List<ActiveMemberModel>();
					activeMembersProgress = 100;
					activeMembersStage = "done";
					activeMembersStatus = "done";
					activeMembersMessage = "";
					ActiveMembersSetGroupState(group.GroupId, "done", ActiveMembersRows(activeMembersResults).Count);
					return ActiveMembersSnapshot();
				}
				catch (Exception ex)
				{
					if (activeMembersStopRequested)
					{
						activeMembersStatus = "stopped";
						activeMembersStage = "stopped";
						activeMembersMessage = ActiveMembersText("Stopped. The partial result was discarded.", "تم الإيقاف. تم تجاهل النتيجة الجزئية.");
						ActiveMembersSetGroupState(group.GroupId, "stopped", 0);
						return ActiveMembersSnapshot();
					}
					if (activeMembersPaused && webConnection != "connected")
					{
						activeMembersStatus = "paused";
						activeMembersStage = "paused";
						activeMembersMessage = ActiveMembersText("WhatsApp disconnected. Reconnect, then extract again.", "انقطع اتصال واتساب. أعد الاتصال ثم استخرج مرة أخرى.");
						ActiveMembersSetGroupState(group.GroupId, "paused", 0);
						return ActiveMembersSnapshot();
					}
					activeMembersStatus = "error";
					activeMembersStage = "error";
					activeMembersMessage = ex.Message;
					ActiveMembersSetGroupState(group.GroupId, "failed", 0);
					throw;
				}
				finally
				{
					activeMembersRunning = false;
					activeMembersPaused = false;
					activeMembersPausedAt = DateTime.MinValue;
				}
			}
		};
	}

	private WebCommandResult ActiveMembersStop()
	{
		if (activeMembersRunning)
		{
			activeMembersStopRequested = true;
			activeMembersStatus = "stopping";
			activeMembersStage = "stopping";
			activeMembersMessage = ActiveMembersText("Stopping…", "جارٍ الإيقاف…");
		}
		return new WebCommandResult { Data = ActiveMembersSnapshot() };
	}

	private WebCommandResult ActiveMembersClear()
	{
		activeMembersStopRequested = activeMembersRunning;
		activeMembersGroups = new List<WAPI_GroupModel>();
		activeMembersResults = new List<ActiveMemberModel>();
		activeMembersGroupStates.Clear();
		activeMembersSelectedGroup = null;
		activeMembersExportedPath = "";
		activeMembersMessage = "";
		activeMembersProgress = 0;
		activeMembersStage = activeMembersRunning ? "stopping" : "idle";
		activeMembersPaused = false;
		activeMembersPausedAt = DateTime.MinValue;
		activeMembersStatus = activeMembersRunning ? "stopping" : "idle";
		return new WebCommandResult { Data = ActiveMembersSnapshot() };
	}

	private WebCommandResult ActiveMembersExport(JObject payload)
	{
		List<ActiveMemberModel> source = activeMembersResults ?? new List<ActiveMemberModel>();
		if (source.Count == 0)
		{
			throw new InvalidOperationException(ActiveMembersText("Nothing to export yet.", "لا يوجد شيء للتصدير بعد."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = ActiveMembersText("Export active members", "تصدير الأعضاء النشطين"),
				Filter = ActiveMembersText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "Multiple_Group_Active_Members.xlsx",
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			});
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "" } };
			}
			path = dialog.FileName;
		}
		if (!path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
		{
			path += ".xlsx";
		}
		string directory = Path.GetDirectoryName(Path.GetFullPath(path));
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}
		List<ActiveMembersRow> rows = ActiveMembersRows(source);
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Active Members");
			sheet.Cells[1, 1].Value = "Contact Name";
			sheet.Cells[1, 2].Value = "Total Messages";
			sheet.Cells[1, 1, 1, 2].Style.Font.Bold = true;
			for (int index = 0; index < rows.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = rows[index].Number;
				sheet.Cells[index + 2, 1].Style.Numberformat.Format = "@";
				sheet.Cells[index + 2, 2].Value = rows[index].Messages;
			}
			sheet.Column(1).Width = 32;
			sheet.Column(2).Width = 16;
			package.SaveAs(new FileInfo(path));
		}
		activeMembersExportedPath = path;
		return new WebCommandResult
		{
			Data = new
			{
				path = path,
				exported = rows.Count,
				entries = source.Count
			}
		};
	}

	private object ActiveMembersSnapshot(bool includeGroups = true)
	{
		List<ActiveMemberModel> source = activeMembersResults ?? new List<ActiveMemberModel>();
		List<ActiveMembersRow> rows = ActiveMembersRows(source);
		int totalMembers = rows.Count;
		bool truncated = rows.Count > ActiveMembersPreviewLimit;
		List<object> members = rows
			.Take(ActiveMembersPreviewLimit)
			.Select(row => (object)new { number = row.Number, messages = row.Messages, reported = row.Reported })
			.ToList();
		bool connected = false;
		try
		{
			YajesBrowser browser = Utils.waSenderBrowser;
			connected = browser != null && !browser.IsDisposed && webConnection == "connected";
		}
		catch (Exception)
		{
		}
		int elapsedSeconds = 0;
		if (activeMembersRunning && activeMembersStartedAt != DateTime.MinValue)
		{
			TimeSpan elapsed = DateTime.Now - activeMembersStartedAt - activeMembersPausedTotal;
			if (activeMembersPaused && activeMembersPausedAt != DateTime.MinValue)
			{
				elapsed -= DateTime.Now - activeMembersPausedAt;
			}
			elapsedSeconds = (int)Math.Max(0, elapsed.TotalSeconds);
		}
		WAPI_GroupModel selected = activeMembersSelectedGroup;
		List<WAPI_GroupModel> groups = activeMembersGroups;
		return new
		{
			status = activeMembersStatus,
			stage = activeMembersStage,
			progress = activeMembersProgress,
			message = activeMembersMessage,
			busy = activeMembersRunning,
			paused = activeMembersStatus == "paused",
			stopRequested = activeMembersStopRequested,
			connection = webConnection,
			connected = connected,
			elapsedSeconds = elapsedSeconds,
			selected = selected == null ? null : new { id = selected.GroupId, name = string.IsNullOrWhiteSpace(selected.GroupName) ? selected.GroupId : selected.GroupName },
			groups = includeGroups ? groups.Select(group => new { id = group.GroupId, name = string.IsNullOrWhiteSpace(group.GroupName) ? group.GroupId : group.GroupName, link = group.GroupLink, canSend = group.CanSend }).ToList() : null,
			groupProgress = activeMembersGroupStates.Select(pair => new { id = pair.Key, state = pair.Value.State, members = pair.Value.Members }).ToList(),
			totalMembers = totalMembers,
			totalEntries = source.Count,
			truncated = truncated,
			members = members,
			exportedPath = activeMembersExportedPath
		};
	}

	private WebView2 ActiveMembersView()
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(ActiveMembersText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(ActiveMembersText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		return view;
	}

	private static async Task<T> ActiveMembersTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}

	private async Task<T> ActiveMembersRetryOnce<T>(Func<Task<T>> action)
	{
		try
		{
			return await action();
		}
		catch (Exception ex)
		{
			if (activeMembersStopRequested || ex is TimeoutException || ex is OperationCanceledException)
			{
				throw;
			}
			activeMembersMessage = ActiveMembersText("A transient error occurred. Retrying once…", "حدث خطأ مؤقت. جارٍ إعادة المحاولة مرة واحدة…");
			await Task.Delay(1500);
			return await action();
		}
	}

	private async Task<List<ActiveMemberModel>> ActiveMembersReadGroup(WebView2 view, WAPI_GroupModel group)
	{
		int attempt = 0;
		while (true)
		{
			try
			{
				return await ActiveMembersReadOnce(view, group);
			}
			catch (Exception ex)
			{
				if (activeMembersStopRequested)
				{
					throw;
				}
				if (attempt >= 1 || !ActiveMembersCanRetry(ex))
				{
					throw;
				}
				attempt++;
				activeMembersMessage = ActiveMembersText("A transient error occurred. Retrying once…", "حدث خطأ مؤقت. جارٍ إعادة المحاولة مرة واحدة…");
				activeMembersStage = "retrying";
				await Task.Delay(1500);
				DateTime deadline = DateTime.Now.AddSeconds(180);
				while (webConnection != "connected" && !activeMembersStopRequested && DateTime.Now < deadline)
				{
					ActiveMembersMarkPaused();
					await Task.Delay(1500);
				}
				if (activeMembersStopRequested || webConnection != "connected")
				{
					throw;
				}
				ActiveMembersMarkResumed();
			}
		}
	}

	private async Task<List<ActiveMemberModel>> ActiveMembersReadOnce(WebView2 view, WAPI_GroupModel group)
	{
		Task<List<ActiveMemberModel>> readTask = Task.Run(async () => await WPPHelper.getChatAndCount(view, group.GroupId));
		DateTime deadline = DateTime.Now.AddSeconds(ActiveMembersReadTimeoutSeconds);
		DateTime pausedSince = DateTime.MinValue;
		int disconnectedChecks = 0;
		try
		{
			while (!readTask.IsCompleted)
			{
				Task finished = await Task.WhenAny(readTask, Task.Delay(3000));
				if (finished == readTask)
				{
					break;
				}
				if (activeMembersStopRequested)
				{
					throw new OperationCanceledException();
				}
				YajesBrowser browser = Utils.waSenderBrowser;
				if (browser == null || browser.IsDisposed)
				{
					throw new InvalidOperationException(ActiveMembersText("The WhatsApp browser was closed. Open it again and retry.", "تم إغلاق متصفح واتساب. افتحه مجددًا وأعد المحاولة."));
				}
				bool connected = webConnection == "connected";
				disconnectedChecks = connected ? 0 : disconnectedChecks + 1;
				if (disconnectedChecks >= 2)
				{
					ActiveMembersMarkPaused();
				}
				else if (connected && activeMembersPaused)
				{
					ActiveMembersMarkResumed();
				}
				if (activeMembersPaused)
				{
					if (pausedSince == DateTime.MinValue)
					{
						pausedSince = DateTime.Now;
					}
					if ((DateTime.Now - pausedSince).TotalSeconds > ActiveMembersPauseTimeoutSeconds)
					{
						throw new TimeoutException(ActiveMembersText("WhatsApp did not reconnect in time.", "لم يتم إعادة الاتصال بواتساب في الوقت المحدد."));
					}
				}
				else if (pausedSince != DateTime.MinValue)
				{
					deadline = deadline.Add(DateTime.Now - pausedSince);
					pausedSince = DateTime.MinValue;
				}
				if (DateTime.Now > deadline)
				{
					throw new TimeoutException(ActiveMembersText("Reading this group timed out.", "انتهت مهلة قراءة هذه المجموعة."));
				}
			}
			return await readTask;
		}
		catch
		{
			ActiveMembersObserve(readTask);
			throw;
		}
	}

	private bool ActiveMembersCanRetry(Exception ex)
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return false;
		}
		if (ex is TimeoutException || ex is OperationCanceledException)
		{
			return false;
		}
		return ex is AggregateException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException;
	}

	private void ActiveMembersMarkPaused()
	{
		if (activeMembersPaused)
		{
			return;
		}
		activeMembersPaused = true;
		activeMembersPausedAt = DateTime.Now;
		activeMembersStatus = "paused";
		activeMembersStage = "paused";
		activeMembersMessage = ActiveMembersText("WhatsApp disconnected. The extraction is paused and continues when you reconnect.", "انقطع اتصال واتساب. تم إيقاف الاستخراج مؤقتًا وسيكمل عند إعادة الاتصال.");
		WAPI_GroupModel group = activeMembersSelectedGroup;
		if (group != null)
		{
			ActiveMembersSetGroupState(group.GroupId, "paused", 0);
		}
	}

	private void ActiveMembersMarkResumed()
	{
		if (!activeMembersPaused)
		{
			return;
		}
		if (activeMembersPausedAt != DateTime.MinValue)
		{
			activeMembersPausedTotal += DateTime.Now - activeMembersPausedAt;
			activeMembersPausedAt = DateTime.MinValue;
		}
		activeMembersPaused = false;
		activeMembersStatus = "extracting";
		activeMembersStage = "reading";
		activeMembersMessage = ActiveMembersText("Connection restored. Resuming…", "تم استعادة الاتصال. جارٍ المتابعة…");
		WAPI_GroupModel group = activeMembersSelectedGroup;
		if (group != null)
		{
			ActiveMembersSetGroupState(group.GroupId, "running", 0);
		}
	}

	private static void ActiveMembersObserve(Task task)
	{
		if (task == null)
		{
			return;
		}
		_ = task.ContinueWith(done => { _ = done.Exception; }, TaskScheduler.Default);
	}

	private void ActiveMembersSetGroupState(string id, string state, int members)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return;
		}
		activeMembersGroupStates[id] = new ActiveMembersGroupState
		{
			State = state,
			Members = Math.Max(0, members)
		};
	}

	private static List<ActiveMembersRow> ActiveMembersRows(IEnumerable<ActiveMemberModel> source)
	{
		List<ActiveMembersRow> rows = new List<ActiveMembersRow>();
		if (source == null)
		{
			return rows;
		}
		foreach (var group in source
			.Where(member => member != null)
			.Select(member => new { key = ActiveMembersGroupKey(member.number), reported = member.count })
			.GroupBy(item => item.key))
		{
			rows.Add(new ActiveMembersRow
			{
				Number = group.Key,
				Messages = group.Count(),
				Reported = group.Max(item => item.reported)
			});
		}
		rows.Sort((left, right) =>
		{
			int byMessages = right.Messages.CompareTo(left.Messages);
			return byMessages != 0 ? byMessages : string.CompareOrdinal(left.Number, right.Number);
		});
		return rows;
	}

	private static string ActiveMembersGroupKey(string raw)
	{
		string display = ActiveMembersDisplayNumber(raw);
		return string.IsNullOrWhiteSpace(display) ? (raw ?? "").Trim() : display;
	}

	private static string ActiveMembersDisplayNumber(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw) || YajesPlus.Contacts.WaJid.IsLid(raw))
		{
			// 1.0.27: a member WhatsApp shows only by linked id has no number to show; the row keeps the id.
			return "";
		}
		string value = raw.Trim();
		int at = value.IndexOf('@');
		if (at >= 0)
		{
			value = value.Substring(0, at);
		}
		int colon = value.IndexOf(':');
		if (colon >= 0)
		{
			value = value.Substring(0, colon);
		}
		List<string> parts = new List<string>();
		foreach (string piece in value.Split(','))
		{
			string token = new string(piece.Where(ch => char.IsDigit(ch) || ch == '+').ToArray());
			if (token.Length == 0)
			{
				continue;
			}
			bool international = token.StartsWith("+", StringComparison.Ordinal) || token.StartsWith("00", StringComparison.Ordinal);
			string digits = token.TrimStart('+');
			if (digits.StartsWith("00", StringComparison.Ordinal))
			{
				digits = digits.Substring(2);
				international = true;
			}
			if (digits.StartsWith("966", StringComparison.Ordinal))
			{
				international = true;
			}
			else if (digits.Length == 10 && digits.StartsWith("05", StringComparison.Ordinal))
			{
				digits = "966" + digits.Substring(1);
				international = true;
			}
			else if (digits.Length == 9 && digits.StartsWith("5", StringComparison.Ordinal))
			{
				digits = "966" + digits;
				international = true;
			}
			string display = international ? "+" + digits : digits;
			if (!parts.Contains(display))
			{
				parts.Add(display);
			}
		}
		return string.Join(", ", parts);
	}
}
