using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HelloWhats.Contacts;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using WASender.Models;

namespace HelloWhats;

public partial class WaSenderForm
{
	private sealed class AddMembersLogEntry
	{
		public string Number;

		public string Status;

		public string Message;
	}

	private static readonly bool addMembersCommandsRegistered = RegisterToolCommands("add-members.", (form, type, payload) => form.ExecuteAddMembersCommand(type, payload));

	private readonly object addMembersLock = new object();

	private readonly List<string> addMembersNumbers = new List<string>();

	private readonly HashSet<string> addMembersNumberKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly List<AddMembersLogEntry> addMembersLog = new List<AddMembersLogEntry>();

	private readonly List<WAPI_GroupModel> addMembersGroups = new List<WAPI_GroupModel>();

	private CancellationTokenSource addMembersCancellation;

	private int addMembersRunId;

	private string addMembersGroupId = "";

	private string addMembersGroupName = "";

	private string addMembersStatus = "idle";

	private string addMembersLastError = "";

	private bool addMembersRunning;

	private bool addMembersPaused;

	private int addMembersProcessed;

	private int addMembersAdded;

	private int addMembersAlready;

	private int addMembersInvalid;

	private int addMembersFailed;

	private static string AddMembersText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteAddMembersCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "add-members.state":
			return new WebCommandResult { Data = AddMembersSnapshot() };
		case "add-members.import":
			return AddMembersImport();
		case "add-members.groups":
			return AddMembersLoadGroups();
		case "add-members.start":
			return AddMembersStart(payload);
		case "add-members.pause":
			return AddMembersPause();
		case "add-members.stop":
			return AddMembersStop();
		case "add-members.clear":
			return AddMembersClear();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object AddMembersSnapshot()
	{
		lock (addMembersLock)
		{
			int total = addMembersNumbers.Count;
			int percent = total == 0 ? 0 : Math.Max(0, Math.Min(100, addMembersProcessed * 100 / total));
			return new
			{
				running = addMembersRunning,
				paused = addMembersPaused,
				status = addMembersStatus,
				groupId = addMembersGroupId,
				groupName = addMembersGroupName,
				total,
				processed = addMembersProcessed,
				remaining = Math.Max(0, total - addMembersProcessed),
				percent,
				added = addMembersAdded,
				already = addMembersAlready,
				invalid = addMembersInvalid,
				failed = addMembersFailed,
				lastError = addMembersLastError,
				numbers = addMembersNumbers.Take(200).ToList(),
				log = addMembersLog.Skip(Math.Max(0, addMembersLog.Count - 200)).Select(entry => new
				{
					number = entry.Number,
					status = entry.Status,
					message = entry.Message
				}).ToList()
			};
		}
	}

	private WebCommandResult AddMembersImport()
	{
		lock (addMembersLock)
		{
			if (addMembersRunning)
			{
				throw new InvalidOperationException(AddMembersText("Stop the run before importing numbers.", "أوقف التشغيل قبل استيراد الأرقام."));
			}
		}
		using OpenFileDialog dialog = new OpenFileDialog
		{
			Title = AddMembersText("Select the Excel file with phone numbers", "اختر ملف Excel الذي يحتوي أرقام الهاتف"),
			DefaultExt = "xlsx",
			Filter = AddMembersText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
			Multiselect = false,
			CheckFileExists = true,
			RestoreDirectory = true
		};
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return new WebCommandResult { Data = new { cancelled = true, snapshot = AddMembersSnapshot() } };
		}
		string path = dialog.FileName;
		if (!path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(AddMembersText("Select an Excel file in .xlsx format.", "اختر ملف Excel بصيغة .xlsx."));
		}
		int read = 0;
		int added = 0;
		int duplicates = 0;
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage(new FileInfo(path)))
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.FirstOrDefault();
			if (sheet == null || sheet.Dimension == null)
			{
				throw new InvalidOperationException(AddMembersText("The Excel file is empty.", "ملف Excel فارغ."));
			}
			for (int row = 1; row <= sheet.Dimension.Rows; row++)
			{
				string value = AddMembersCellText(sheet.Cells[row, 1].Value);
				if (row == 1 && value.Length > 0 && !value.Any(char.IsDigit))
				{
					continue;
				}
				if (string.IsNullOrWhiteSpace(value))
				{
					continue;
				}
				read++;
				if (AddMembersAddNumber(value))
				{
					added++;
				}
				else
				{
					duplicates++;
				}
			}
		}
		return new WebCommandResult
		{
			Data = new
			{
				cancelled = false,
				fileName = Path.GetFileName(path),
				read,
				added,
				duplicates,
				snapshot = AddMembersSnapshot()
			}
		};
	}

	private static string AddMembersCellText(object value)
	{
		if (value == null)
		{
			return "";
		}
		if (value is double d)
		{
			return ((long)d).ToString();
		}
		if (value is decimal m)
		{
			return ((long)m).ToString();
		}
		if (value is float f)
		{
			return ((long)f).ToString();
		}
		return (Convert.ToString(value) ?? "").Trim();
	}

	private bool AddMembersAddNumber(string number)
	{
		number = (number ?? "").Trim();
		if (number.Length == 0)
		{
			return false;
		}
		string key = ContactTextParser.NormalizeKey(number);
		if (key.Length == 0)
		{
			key = number.ToLowerInvariant();
		}
		lock (addMembersLock)
		{
			if (!addMembersNumberKeys.Add(key))
			{
				return false;
			}
			addMembersNumbers.Add(number);
		}
		return true;
	}

	private WebCommandResult AddMembersLoadGroups()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = AddMembersRequireView();
				await AddMembersEnsureInjected(view);
				await AddMembersWait(WPPHelper.isListReady(view), 60, AddMembersText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."));
				List<WAPI_GroupModel> groups = await AddMembersTimeout(WPPHelper.getMyOwnedGroups(view), 60, AddMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات.")) ?? new List<WAPI_GroupModel>();
				lock (addMembersLock)
				{
					addMembersGroups.Clear();
					addMembersGroups.AddRange(groups);
				}
				return new
				{
					groups = groups.Select(group => new
					{
						id = group.GroupId,
						name = string.IsNullOrWhiteSpace(group.GroupName) ? group.GroupId : group.GroupName,
						link = group.GroupLink,
						canSend = group.CanSend
					}).ToList()
				};
			}
		};
	}

	private WebCommandResult AddMembersStart(JObject payload)
	{
		string groupId = (payload.Value<string>("groupId") ?? "").Trim();
		if (groupId.Length == 0)
		{
			throw new InvalidOperationException(AddMembersText("Choose a target group.", "اختر المجموعة المستهدفة."));
		}
		List<string> numbers;
		string groupName = "";
		lock (addMembersLock)
		{
			if (addMembersRunning)
			{
				throw new InvalidOperationException(AddMembersText("A run is already in progress.", "توجد عملية إضافة قيد التشغيل."));
			}
			numbers = addMembersNumbers.ToList();
			if (numbers.Count == 0)
			{
				throw new InvalidOperationException(AddMembersText("Import at least one phone number first.", "استورد رقم هاتف واحدًا على الأقل أولًا."));
			}
			WAPI_GroupModel group = addMembersGroups.FirstOrDefault(item => string.Equals(item.GroupId, groupId, StringComparison.OrdinalIgnoreCase));
			if (group != null && !string.IsNullOrWhiteSpace(group.GroupName))
			{
				groupName = group.GroupName;
			}
		}
		AddMembersRange(payload["delay"], 4, 8, out int delayFrom, out int delayTo);
		AddMembersCheckEvery(payload["checkEvery"], out int checkEvery, out int pauseFrom, out int pauseTo);
		bool invite = payload.Value<bool?>("invite") ?? true;
		WebView2 view = AddMembersRequireView();
		CancellationTokenSource cancellation = new CancellationTokenSource();
		int runId;
		lock (addMembersLock)
		{
			addMembersRunId++;
			runId = addMembersRunId;
			addMembersCancellation = cancellation;
			addMembersGroupId = groupId;
			addMembersGroupName = groupName;
			addMembersProcessed = 0;
			addMembersAdded = 0;
			addMembersAlready = 0;
			addMembersInvalid = 0;
			addMembersFailed = 0;
			addMembersLog.Clear();
			addMembersRunning = true;
			addMembersPaused = false;
			addMembersStatus = "running";
			addMembersLastError = "";
		}
		_ = Task.Run(() => AddMembersRunAsync(view, numbers, groupId, delayFrom, delayTo, checkEvery, pauseFrom, pauseTo, invite, runId, cancellation));
		return new WebCommandResult { Data = new { started = true, snapshot = AddMembersSnapshot() } };
	}

	private async Task AddMembersRunAsync(WebView2 view, List<string> numbers, string groupId, int delayFrom, int delayTo, int checkEvery, int pauseFrom, int pauseTo, bool invite, int runId, CancellationTokenSource cancellation)
	{
		CancellationToken token = cancellation.Token;
		string finalStatus = "finished";
		try
		{
			await AddMembersEnsureInjected(view);
			await AddMembersWait(WPPHelper.isListReady(view), 60, AddMembersText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."), token);
			int counter = 0;
			for (int index = 0; index < numbers.Count; index++)
			{
				token.ThrowIfCancellationRequested();
				while (AddMembersIsPaused(runId))
				{
					await Task.Delay(250, token);
				}
				token.ThrowIfCancellationRequested();
				if (view.IsDisposed)
				{
					throw new InvalidOperationException(AddMembersText("The WhatsApp browser was closed. Reconnect and try again.", "تم إغلاق متصفح واتساب. أعد الاتصال ثم حاول مجددًا."));
				}
				AddMembersLogEntry entry = await AddMembersProcessNumber(view, numbers[index], groupId, invite);
				AddMembersRecord(entry, runId);
				counter++;
				if (index < numbers.Count - 1)
				{
					await Task.Delay(AddMembersDelayMs(delayFrom, delayTo), token);
					if (checkEvery > 0 && counter >= checkEvery)
					{
						counter = 0;
						await Task.Delay(AddMembersDelayMs(pauseFrom, pauseTo), token);
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
			finalStatus = "stopped";
		}
		catch (Exception ex)
		{
			finalStatus = "failed";
			lock (addMembersLock)
			{
				if (runId == addMembersRunId)
				{
					addMembersLastError = ex.Message;
				}
			}
		}
		finally
		{
			lock (addMembersLock)
			{
				if (runId == addMembersRunId)
				{
					addMembersRunning = false;
					addMembersPaused = false;
					addMembersStatus = finalStatus;
				}
				if (addMembersCancellation == cancellation)
				{
					addMembersCancellation = null;
				}
			}
			cancellation.Dispose();
		}
	}

	private static async Task<AddMembersLogEntry> AddMembersProcessNumber(WebView2 view, string raw, string groupId, bool invite)
	{
		string number = NormalizeGroupMemberNumber(raw);
		try
		{
			if (!string.IsNullOrEmpty(number) && number.EndsWith("@lid", StringComparison.OrdinalIgnoreCase))
			{
				number = await WPPHelper.ResolveLidToNumber(view, number);
			}
			if (string.IsNullOrWhiteSpace(number))
			{
				return new AddMembersLogEntry { Number = raw, Status = "invalid", Message = "ContactNotFound" };
			}
			if (await WPPHelper.validateNumberThreeInt(view, number) != 1)
			{
				return new AddMembersLogEntry { Number = number, Status = "invalid", Message = "ContactNotFound" };
			}
			if (await WPPHelper.checkNumberPreswentInGroup(view, number, groupId))
			{
				return new AddMembersLogEntry { Number = number, Status = "already", Message = "Already_Present_In_Group" };
			}
			string message = WPPHelper.addParticipants(view, groupId, number, invite, "Follow this link to join my WhatsApp group:");
			return new AddMembersLogEntry { Number = number, Status = "added", Message = message ?? "" };
		}
		catch (Exception ex)
		{
			return new AddMembersLogEntry { Number = string.IsNullOrWhiteSpace(number) ? raw : number, Status = "failed", Message = ex.Message };
		}
	}

	private void AddMembersRecord(AddMembersLogEntry entry, int runId)
	{
		lock (addMembersLock)
		{
			if (runId != addMembersRunId)
			{
				return;
			}
			addMembersProcessed++;
			switch (entry.Status)
			{
			case "added":
				addMembersAdded++;
				break;
			case "already":
				addMembersAlready++;
				break;
			case "invalid":
				addMembersInvalid++;
				break;
			case "failed":
				addMembersFailed++;
				break;
			}
			addMembersLog.Add(entry);
			if (addMembersLog.Count > 2000)
			{
				addMembersLog.RemoveRange(0, addMembersLog.Count - 2000);
			}
		}
	}

	private WebCommandResult AddMembersPause()
	{
		lock (addMembersLock)
		{
			if (!addMembersRunning)
			{
				throw new InvalidOperationException(AddMembersText("Nothing is running.", "لا توجد عملية قيد التشغيل."));
			}
			if (addMembersStatus == "stopping")
			{
				throw new InvalidOperationException(AddMembersText("The run is stopping.", "العملية تتوقف الآن."));
			}
			// One command toggles between pause and resume; the page shows the current label.
			addMembersPaused = !addMembersPaused;
			addMembersStatus = addMembersPaused ? "paused" : "running";
		}
		return new WebCommandResult { Data = AddMembersSnapshot() };
	}

	private WebCommandResult AddMembersStop()
	{
		CancellationTokenSource cancellation;
		lock (addMembersLock)
		{
			if (!addMembersRunning)
			{
				return new WebCommandResult { Data = AddMembersSnapshot() };
			}
			addMembersPaused = false;
			addMembersStatus = "stopping";
			cancellation = addMembersCancellation;
		}
		try
		{
			cancellation?.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
		return new WebCommandResult { Data = AddMembersSnapshot() };
	}

	private WebCommandResult AddMembersClear()
	{
		lock (addMembersLock)
		{
			if (addMembersRunning)
			{
				throw new InvalidOperationException(AddMembersText("Stop the run before clearing the list.", "أوقف التشغيل قبل مسح القائمة."));
			}
			addMembersRunId++;
			addMembersNumbers.Clear();
			addMembersNumberKeys.Clear();
			addMembersLog.Clear();
			addMembersProcessed = 0;
			addMembersAdded = 0;
			addMembersAlready = 0;
			addMembersInvalid = 0;
			addMembersFailed = 0;
			addMembersGroupId = "";
			addMembersGroupName = "";
			addMembersStatus = "idle";
			addMembersLastError = "";
		}
		return new WebCommandResult { Data = AddMembersSnapshot() };
	}

	private bool AddMembersIsPaused(int runId)
	{
		lock (addMembersLock)
		{
			return runId == addMembersRunId && addMembersRunning && addMembersPaused;
		}
	}

	private WebView2 AddMembersRequireView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(AddMembersText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(AddMembersText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		if (webConnection != "connected")
		{
			throw new InvalidOperationException(AddMembersText("Connect WhatsApp before using this tool.", "اربط واتساب قبل استخدام هذه الأداة."));
		}
		return view;
	}

	private static async Task AddMembersEnsureInjected(WebView2 view)
	{
		if (!await WPPHelper.isWPPinjected(view))
		{
			await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
			await Task.Delay(800);
		}
	}

	private static int AddMembersDelayMs(int from, int to)
	{
		int min = Math.Max(0, from) * 1000;
		int max = Math.Max(Math.Max(0, from), Math.Max(0, to)) * 1000;
		return Utils.getRandom(min, max + 1);
	}

	private static int AddMembersSeconds(JToken token, int fallback)
	{
		int value = fallback;
		if (token != null && token.Type != JTokenType.Null && token.Type != JTokenType.Object && token.Type != JTokenType.Array)
		{
			value = token.Value<int?>() ?? fallback;
		}
		return Math.Max(0, Math.Min(86400, value));
	}

	private static void AddMembersRange(JToken token, int defaultFrom, int defaultTo, out int from, out int to)
	{
		if (token is JObject settings)
		{
			from = AddMembersSeconds(settings["from"], defaultFrom);
			to = AddMembersSeconds(settings["to"], defaultTo);
		}
		else
		{
			from = AddMembersSeconds(token, defaultFrom);
			to = from;
		}
		if (to < from)
		{
			to = from;
		}
	}

	private static void AddMembersCheckEvery(JToken token, out int every, out int pauseFrom, out int pauseTo)
	{
		every = 10;
		pauseFrom = 10;
		pauseTo = 20;
		if (token is JObject settings)
		{
			every = Math.Max(1, Math.Min(100000, settings.Value<int?>("every") ?? 10));
			pauseFrom = AddMembersSeconds(settings["from"], 10);
			pauseTo = AddMembersSeconds(settings["to"], 20);
		}
		else if (token != null && token.Type != JTokenType.Null)
		{
			every = Math.Max(1, Math.Min(100000, token.Value<int?>() ?? 10));
		}
		if (pauseTo < pauseFrom)
		{
			pauseTo = pauseFrom;
		}
	}

	private static async Task<T> AddMembersTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}

	private static async Task AddMembersWait(Task task, int seconds, string message, CancellationToken token = default(CancellationToken))
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds), token));
		if (completed != task)
		{
			token.ThrowIfCancellationRequested();
			throw new TimeoutException(message);
		}
		await task;
	}
}
