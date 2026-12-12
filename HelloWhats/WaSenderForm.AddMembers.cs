using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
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

		public bool Disconnected;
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

	private bool addMembersAutoPaused;

	private bool addMembersAutoResume = true;

	private const int AddMembersStepTimeoutSeconds = 20;

	private const int AddMembersNumberTimeoutSeconds = 150;

	private const int AddMembersRetryDelayMs = 1500;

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
		case "add-members.paste":
			return AddMembersPaste(payload);
		case "add-members.groups":
			return AddMembersLoadGroups();
		case "add-members.start":
			return AddMembersStart(payload);
		case "add-members.pause":
			return AddMembersPause();
		case "add-members.auto-resume":
			return AddMembersSetAutoResume(payload);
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
				autoPaused = addMembersAutoPaused,
				autoResume = addMembersAutoResume,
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
				skipped = addMembersAlready + addMembersInvalid,
				lastError = addMembersLastError,
				numbers = addMembersNumbers.Take(200).ToList(),
				logTotal = addMembersLog.Count,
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
		using OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
		{
			Title = AddMembersText("Select the Excel file with phone numbers", "اختر ملف Excel الذي يحتوي أرقام الهاتف"),
			DefaultExt = "xlsx",
			Filter = AddMembersText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
			Multiselect = false,
			CheckFileExists = true,
			RestoreDirectory = true
		});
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
		int invalid = 0;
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
				string result = AddMembersAddNumber(value);
				if (result == "added")
				{
					added++;
				}
				else if (result == "duplicate")
				{
					duplicates++;
				}
				else
				{
					invalid++;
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
				invalid,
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
			return ((long)d).ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		if (value is decimal m)
		{
			return ((long)m).ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		if (value is float f)
		{
			return ((long)f).ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		string text = (Convert.ToString(value) ?? "").Trim();
		if (text.IndexOf('E') >= 0 || text.IndexOf('e') >= 0)
		{
			// Excel sometimes hands phone numbers back as scientific notation text.
			if (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double scientific))
			{
				return ((long)scientific).ToString(System.Globalization.CultureInfo.InvariantCulture);
			}
		}
		return text;
	}

	private string AddMembersAddNumber(string number)
	{
		string normalized = AddMembersNormalizeNumber(number);
		if (normalized.Length == 0)
		{
			return "invalid";
		}
		string key = AddMembersNumberKey(normalized);
		lock (addMembersLock)
		{
			if (!addMembersNumberKeys.Add(key))
			{
				return "duplicate";
			}
			addMembersNumbers.Add(normalized);
		}
		return "added";
	}

	// Normalizes a phone number for display and de-duplication. Saudi numbers are
	// converted to the international 9665... form, while @lid/@c.us suffixes survive.
	private static string AddMembersNormalizeNumber(string number)
	{
		string value = (number ?? "").Trim();
		if (value.Length == 0)
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(value.Length);
		foreach (char character in value)
		{
			if (character >= '\u0660' && character <= '\u0669')
			{
				builder.Append((char)('0' + (character - '\u0660')));
			}
			else if (character >= '\u06F0' && character <= '\u06F9')
			{
				builder.Append((char)('0' + (character - '\u06F0')));
			}
			else
			{
				builder.Append(character);
			}
		}
		value = builder.ToString();
		string suffix = "";
		int at = value.IndexOf('@');
		if (at >= 0)
		{
			suffix = value.Substring(at).Trim().ToLowerInvariant();
			value = value.Substring(0, at);
		}
		string digits = new string(value.Where(char.IsDigit).ToArray());
		if (digits.Length == 0)
		{
			return "";
		}
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		// Real LID ids are long numeric ids, so the Saudi rules below leave them untouched;
		// a phone-shaped value keeps its @lid/@c.us suffix either way.
		digits = AddMembersNormalizeSaudiDigits(digits);
		return digits + suffix;
	}

	private static string AddMembersNormalizeSaudiDigits(string digits)
	{
		if (string.IsNullOrEmpty(digits))
		{
			return digits;
		}
		if (digits.StartsWith("966", StringComparison.Ordinal))
		{
			string rest = digits.Substring(3).TrimStart('0');
			return rest.Length == 0 ? digits : "966" + rest;
		}
		if (digits.Length == 10 && digits[0] == '0' && (digits[1] == '5' || digits[1] == '1'))
		{
			// Saudi local form: 05xxxxxxxx (mobile) or 01xxxxxxxx (landline).
			return "966" + digits.Substring(1);
		}
		if (digits.Length == 9 && digits[0] == '5')
		{
			// Saudi mobile without the leading zero or country code.
			return "966" + digits;
		}
		return digits;
	}

	private static string AddMembersNumberKey(string normalized)
	{
		string digits = new string((normalized ?? "").Where(char.IsDigit).ToArray());
		if (digits.StartsWith("00", StringComparison.Ordinal) && digits.Length > 8)
		{
			digits = digits.Substring(2);
		}
		if ((normalized ?? "").EndsWith("@lid", StringComparison.OrdinalIgnoreCase))
		{
			return "lid:" + digits;
		}
		return digits.Length == 0 ? (normalized ?? "").ToLowerInvariant() : digits;
	}

	private WebCommandResult AddMembersPaste(JObject payload)
	{
		lock (addMembersLock)
		{
			if (addMembersRunning)
			{
				throw new InvalidOperationException(AddMembersText("Stop the run before importing numbers.", "أوقف التشغيل قبل استيراد الأرقام."));
			}
		}
		List<string> candidates = AddMembersSplitPastedNumbers(payload == null ? null : payload.Value<string>("text"));
		int added = 0;
		int duplicates = 0;
		int invalid = 0;
		foreach (string candidate in candidates)
		{
			string result = AddMembersAddNumber(candidate);
			if (result == "added")
			{
				added++;
			}
			else if (result == "duplicate")
			{
				duplicates++;
			}
			else
			{
				invalid++;
			}
		}
		return new WebCommandResult
		{
			Data = new
			{
				read = candidates.Count,
				added,
				duplicates,
				invalid,
				snapshot = AddMembersSnapshot()
			}
		};
	}

	private static List<string> AddMembersSplitPastedNumbers(string text)
	{
		List<string> result = new List<string>();
		string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
		foreach (string rawLine in lines)
		{
			string line = rawLine.Trim();
			if (line.Length == 0)
			{
				continue;
			}
			if (line.IndexOfAny(new[] { ',', ';', '\t' }) >= 0)
			{
				foreach (string part in line.Split(new[] { ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries))
				{
					string item = part.Trim();
					if (item.Length > 0)
					{
						result.Add(item);
					}
				}
				continue;
			}
			string[] chunks = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			int digitCount = line.Count(char.IsDigit);
			if (chunks.Length == 1 || (digitCount >= 8 && digitCount <= 15))
			{
				// Spaces/dashes inside one number (e.g. "+966 55 123 4567").
				result.Add(line);
			}
			else
			{
				foreach (string chunk in chunks)
				{
					if (chunk.Any(char.IsDigit))
					{
						result.Add(chunk);
					}
				}
			}
		}
		return result;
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
		bool autoResume = payload.Value<bool?>("autoResume") ?? true;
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
			addMembersAutoPaused = false;
			addMembersAutoResume = autoResume;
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
			try
			{
				await AddMembersEnsureInjected(view);
				await AddMembersWait(WPPHelper.isListReady(view), 60, AddMembersText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."), token);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex) when (!token.IsCancellationRequested && (AddMembersIsDisconnect(ex) || !AddMembersConnected()))
			{
				// Hand over to the reconnect loop instead of failing the whole run.
				AddMembersEnterDisconnected(runId);
			}
			int counter = 0;
			int index = 0;
			while (index < numbers.Count)
			{
				token.ThrowIfCancellationRequested();
				bool afterDisconnect = await AddMembersWaitWhilePaused(runId, token);
				token.ThrowIfCancellationRequested();
				if (afterDisconnect)
				{
					if (!AddMembersConnected())
					{
						AddMembersEnterDisconnected(runId);
						continue;
					}
					view = AddMembersTryGetView();
					if (view == null)
					{
						AddMembersEnterDisconnected(runId);
						continue;
					}
					try
					{
						await AddMembersEnsureInjected(view);
						await AddMembersWait(WPPHelper.isListReady(view), 60, AddMembersText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."), token);
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception ex) when (!token.IsCancellationRequested && (AddMembersIsDisconnect(ex) || !AddMembersConnected()))
					{
						AddMembersEnterDisconnected(runId);
						continue;
					}
				}
				if (view.IsDisposed)
				{
					view = AddMembersTryGetView();
					if (view == null)
					{
						AddMembersEnterDisconnected(runId);
						continue;
					}
				}
				if (!AddMembersConnected())
				{
					AddMembersEnterDisconnected(runId);
					continue;
				}
				AddMembersLogEntry entry;
				Task<AddMembersLogEntry> work = AddMembersProcessNumber(view, numbers[index], groupId, invite, token);
				try
				{
					entry = await AddMembersTimeout(
						work,
						AddMembersNumberTimeoutSeconds,
						AddMembersText("This number timed out. It was skipped.", "انتهت مهلة هذا الرقم. تم تخطيه."),
						token);
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (TimeoutException ex)
				{
					entry = new AddMembersLogEntry { Number = numbers[index], Status = "failed", Message = ex.Message };
					// Let the abandoned WebView call settle briefly so it cannot overlap the next number.
					await Task.WhenAny(work, Task.Delay(3000, token));
					_ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
				}
				if (entry.Disconnected || (entry.Status != "added" && !AddMembersConnected()))
				{
					// Never count a number as skipped while WhatsApp is offline: it is retried after reconnect.
					AddMembersEnterDisconnected(runId);
					continue;
				}
				AddMembersRecord(entry, runId);
				index++;
				counter++;
				if (index < numbers.Count)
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
					addMembersAutoPaused = false;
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

	private static async Task<AddMembersLogEntry> AddMembersProcessNumber(WebView2 view, string raw, string groupId, bool invite, CancellationToken token)
	{
		string number = NormalizeGroupMemberNumber(raw);
		try
		{
			if (!string.IsNullOrEmpty(number) && number.EndsWith("@lid", StringComparison.OrdinalIgnoreCase))
			{
				number = await AddMembersRetry(() => WPPHelper.ResolveLidToNumber(view, number), token);
			}
			if (string.IsNullOrWhiteSpace(number))
			{
				return new AddMembersLogEntry { Number = raw, Status = "invalid", Message = "ContactNotFound" };
			}
			if (await AddMembersRetry(() => WPPHelper.validateNumberThreeInt(view, number), token) != 1)
			{
				return new AddMembersLogEntry { Number = number, Status = "invalid", Message = "ContactNotFound" };
			}
			if (await AddMembersRetry(() => WPPHelper.checkNumberPreswentInGroup(view, number, groupId), token))
			{
				return new AddMembersLogEntry { Number = number, Status = "already", Message = "Already_Present_In_Group" };
			}
			string message = await AddMembersRetry(() => Task.Run<string>(() => WPPHelper.addParticipants(view, groupId, number, invite, "Follow this link to join my WhatsApp group:")), token);
			return new AddMembersLogEntry { Number = number, Status = "added", Message = message ?? "" };
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			return new AddMembersLogEntry
			{
				Number = string.IsNullOrWhiteSpace(number) ? raw : number,
				Status = "failed",
				Message = ex.Message,
				Disconnected = AddMembersIsDisconnect(ex)
			};
		}
	}

	private static async Task<T> AddMembersRetry<T>(Func<Task<T>> action, CancellationToken token)
	{
		try
		{
			return await AddMembersTimeout(action(), AddMembersStepTimeoutSeconds, AddMembersText("WhatsApp did not respond in time.", "لم يستجب واتساب في الوقت المحدد."), token);
		}
		catch (Exception ex) when (!token.IsCancellationRequested && AddMembersIsTransient(ex))
		{
			await Task.Delay(AddMembersRetryDelayMs, token);
			return await AddMembersTimeout(action(), AddMembersStepTimeoutSeconds, AddMembersText("WhatsApp did not respond in time.", "لم يستجب واتساب في الوقت المحدد."), token);
		}
	}

	private static bool AddMembersIsTransient(Exception ex)
	{
		if (ex == null)
		{
			return false;
		}
		if (ex is TimeoutException)
		{
			return true;
		}
		if (ex is TaskCanceledException)
		{
			// A WebView call can cancel itself; the run token being cancelled is handled by the caller.
			return true;
		}
		if (ex is COMException)
		{
			return true;
		}
		if (ex is ObjectDisposedException)
		{
			return false;
		}
		string message = ex.Message ?? "";
		return message.IndexOf("WebView", StringComparison.OrdinalIgnoreCase) >= 0
			|| message.IndexOf("script", StringComparison.OrdinalIgnoreCase) >= 0
			|| message.IndexOf("JavaScript", StringComparison.OrdinalIgnoreCase) >= 0
			|| message.IndexOf("0x800", StringComparison.OrdinalIgnoreCase) >= 0
			|| message.IndexOf("COM", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static bool AddMembersIsDisconnect(Exception ex)
	{
		if (ex == null)
		{
			return false;
		}
		if (ex is ObjectDisposedException)
		{
			return true;
		}
		string message = (ex.Message ?? "").ToLowerInvariant();
		return (message.Contains("webview") && (message.Contains("disposed") || message.Contains("closed")))
			|| (message.Contains("browser") && (message.Contains("closed") || message.Contains("disposed") || message.Contains("process")))
			|| message.Contains("disconnected")
			|| message.Contains("not connected")
			|| message.Contains("target closed");
	}

	private bool AddMembersConnected()
	{
		return string.Equals(webConnection, "connected", StringComparison.Ordinal);
	}

	private WebView2 AddMembersTryGetView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return null;
		}
		try
		{
			WebView2 view = Utils.GetActiveWebView(browser);
			return view != null && !view.IsDisposed && view.CoreWebView2 != null ? view : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private WebCommandResult AddMembersSetAutoResume(JObject payload)
	{
		bool enabled = payload.Value<bool?>("enabled") ?? true;
		lock (addMembersLock)
		{
			addMembersAutoResume = enabled;
		}
		return new WebCommandResult { Data = AddMembersSnapshot() };
	}

	private void AddMembersEnterDisconnected(int runId)
	{
		lock (addMembersLock)
		{
			if (runId != addMembersRunId || !addMembersRunning)
			{
				return;
			}
			addMembersPaused = true;
			addMembersAutoPaused = true;
			addMembersStatus = "disconnected";
			addMembersLastError = addMembersAutoResume
				? AddMembersText("WhatsApp disconnected. The run is paused and will resume automatically after reconnecting.", "انقطع اتصال واتساب. تم إيقاف العملية مؤقتًا وستستأنف تلقائيًا بعد إعادة الاتصال.")
				: AddMembersText("WhatsApp disconnected. Reconnect, then press Resume.", "انقطع اتصال واتساب. أعد الاتصال ثم اضغط متابعة.");
		}
	}

	private async Task<bool> AddMembersWaitWhilePaused(int runId, CancellationToken token)
	{
		bool sawAutoPause = false;
		while (true)
		{
			bool paused;
			bool autoPaused;
			bool autoResume;
			lock (addMembersLock)
			{
				if (runId != addMembersRunId || !addMembersRunning)
				{
					return sawAutoPause;
				}
				paused = addMembersPaused;
				autoPaused = addMembersAutoPaused;
				autoResume = addMembersAutoResume;
			}
			if (!paused)
			{
				return sawAutoPause;
			}
			sawAutoPause = sawAutoPause || autoPaused;
			if (autoPaused && autoResume && AddMembersConnected() && AddMembersTryGetView() != null)
			{
				lock (addMembersLock)
				{
					if (runId == addMembersRunId && addMembersAutoPaused && addMembersPaused)
					{
						addMembersPaused = false;
						addMembersAutoPaused = false;
						addMembersStatus = "running";
						addMembersLastError = "";
					}
				}
				return true;
			}
			await Task.Delay(1000, token);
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
			addMembersAutoPaused = false;
			addMembersStatus = addMembersPaused ? "paused" : "running";
			if (!addMembersPaused)
			{
				addMembersLastError = "";
			}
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
			addMembersAutoPaused = false;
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
			addMembersAutoPaused = false;
			addMembersAutoResume = true;
		}
		return new WebCommandResult { Data = AddMembersSnapshot() };
	}

	private WebView2 AddMembersRequireView()
	{
		if (Utils.waSenderBrowser == null || Utils.waSenderBrowser.IsDisposed)
		{
			throw new InvalidOperationException(AddMembersText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = AddMembersTryGetView();
		if (view == null)
		{
			throw new InvalidOperationException(AddMembersText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		if (!AddMembersConnected())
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
		return await AddMembersTimeout(task, seconds, message, CancellationToken.None);
	}

	private static async Task<T> AddMembersTimeout<T>(Task<T> task, int seconds, string message, CancellationToken token)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds), token));
		if (completed != task)
		{
			// The abandoned task may fault later; observe it so it cannot crash the process.
			_ = task.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
			token.ThrowIfCancellationRequested();
			throw new TimeoutException(message);
		}
		return await task;
	}

	private static async Task AddMembersWait(Task task, int seconds, string message, CancellationToken token = default(CancellationToken))
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds), token));
		if (completed != task)
		{
			_ = task.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
			token.ThrowIfCancellationRequested();
			throw new TimeoutException(message);
		}
		await task;
	}
}
