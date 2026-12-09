using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
	private sealed class CheckLinkEntry
	{
		public string Link = "";

		public bool Done;

		public string Status = "";

		public string Name = "";

		public int Members;

		public string Description = "";

		public bool Announcement;

		public bool CanSend;

		public List<string> Participants = new List<string>();

		public string Error = "";
	}

	private static readonly bool checkLinksRegistered = RegisterToolCommands("check-links.", (form, type, payload) => form.ExecuteCheckLinksCommand(type, payload));

	private static readonly Regex checkLinksUrlRegex = new Regex("\\b(?:https?://|www\\.)\\S+\\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private const int CheckLinksMaxRows = 5000;

	private readonly List<CheckLinkEntry> checkLinksEntries = new List<CheckLinkEntry>();

	private bool checkLinksRunning;

	private CancellationTokenSource checkLinksCancellation;

	private Task checkLinksTask;

	private int checkLinksDelayEvery = 1;

	private int checkLinksDelayFrom = 1;

	private int checkLinksDelayTo = 3;

	private int checkLinksCurrent;

	private string checkLinksError = "";

	private static string CheckLinksText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteCheckLinksCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "check-links.state":
			return new WebCommandResult { Data = new { state = CheckLinksSnapshot() } };
		case "check-links.import":
			return CheckLinksImport(payload);
		case "check-links.start":
			return CheckLinksStart(payload);
		case "check-links.stop":
			return CheckLinksStop();
		case "check-links.clear":
			return CheckLinksClear();
		case "check-links.export":
			return CheckLinksExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult CheckLinksImport(JObject payload)
	{
		if (checkLinksRunning)
		{
			throw new InvalidOperationException(CheckLinksText("Stop the running check before adding links.", "أوقف الفحص الجاري قبل إضافة الروابط."));
		}
		List<string> incoming = new List<string>();
		string text = payload.Value<string>("text") ?? "";
		string path = payload.Value<string>("path") ?? "";
		JArray links = payload["links"] as JArray;
		bool pick = payload.Value<bool?>("pick") ?? false;
		if (links != null)
		{
			incoming.AddRange(links.Values<string>().Where(value => !string.IsNullOrWhiteSpace(value)));
		}
		else if (!string.IsNullOrWhiteSpace(path))
		{
			incoming.AddRange(ReadCheckLinksExcel(path));
		}
		else if (!string.IsNullOrWhiteSpace(text))
		{
			incoming.AddRange(ParseCheckLinksText(text));
		}
		else if (pick)
		{
			using OpenFileDialog dialog = new OpenFileDialog
			{
				Title = CheckLinksText("Choose an Excel file with group links", "اختر ملف Excel يحتوي روابط المجموعات"),
				Filter = CheckLinksText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				DefaultExt = "xlsx",
				CheckFileExists = true,
				Multiselect = false,
				RestoreDirectory = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, state = CheckLinksSnapshot() } };
			}
			incoming.AddRange(ReadCheckLinksExcel(dialog.FileName));
		}
		HashSet<string> seen = new HashSet<string>(checkLinksEntries.Select(entry => entry.Link), StringComparer.OrdinalIgnoreCase);
		int added = 0;
		int duplicates = 0;
		int invalid = 0;
		foreach (string raw in incoming)
		{
			string link = NormalizeCheckLink(raw);
			if (link.Length == 0)
			{
				invalid++;
				continue;
			}
			if (!seen.Add(link))
			{
				duplicates++;
				continue;
			}
			checkLinksEntries.Add(new CheckLinkEntry { Link = link });
			added++;
		}
		return new WebCommandResult
		{
			Data = new
			{
				cancelled = false,
				added,
				duplicates,
				invalid,
				state = CheckLinksSnapshot()
			}
		};
	}

	private WebCommandResult CheckLinksStart(JObject payload)
	{
		if (checkLinksRunning || (checkLinksTask != null && !checkLinksTask.IsCompleted))
		{
			throw new InvalidOperationException(CheckLinksText("A link check is already running.", "هناك فحص روابط قيد التشغيل بالفعل."));
		}
		if (checkLinksEntries.Count == 0)
		{
			throw new InvalidOperationException(CheckLinksText("Add at least one group link first.", "أضف رابط مجموعة واحدًا على الأقل أولًا."));
		}
		RequireCheckLinksView();
		int every = Math.Max(1, Math.Min(1000, payload.Value<int?>("every") ?? checkLinksDelayEvery));
		ReadCheckLinksDelay(payload);
		checkLinksDelayEvery = every;
		checkLinksError = "";
		checkLinksCurrent = 0;
		foreach (CheckLinkEntry entry in checkLinksEntries)
		{
			entry.Done = false;
			entry.Status = "";
			entry.Name = "";
			entry.Members = 0;
			entry.Description = "";
			entry.Announcement = false;
			entry.CanSend = false;
			entry.Participants = new List<string>();
			entry.Error = "";
		}
		checkLinksRunning = true;
		checkLinksCancellation = new CancellationTokenSource();
		CancellationToken token = checkLinksCancellation.Token;
		checkLinksTask = RunCheckLinksAsync(every, checkLinksDelayFrom, checkLinksDelayTo, token);
		return new WebCommandResult { Data = new { state = CheckLinksSnapshot() } };
	}

	private WebCommandResult CheckLinksStop()
	{
		if (checkLinksRunning)
		{
			try
			{
				checkLinksCancellation?.Cancel();
			}
			catch (Exception)
			{
			}
		}
		return new WebCommandResult { Data = new { state = CheckLinksSnapshot() } };
	}

	private WebCommandResult CheckLinksClear()
	{
		if (checkLinksRunning)
		{
			try
			{
				checkLinksCancellation?.Cancel();
			}
			catch (Exception)
			{
			}
		}
		checkLinksEntries.Clear();
		checkLinksError = "";
		checkLinksCurrent = 0;
		return new WebCommandResult { Data = new { state = CheckLinksSnapshot() } };
	}

	private WebCommandResult CheckLinksExport(JObject payload)
	{
		List<CheckLinkEntry> done = checkLinksEntries.Where(entry => entry.Done).ToList();
		if (done.Count == 0)
		{
			throw new InvalidOperationException(CheckLinksText("Check some links before exporting.", "افحص بعض الروابط قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = CheckLinksText("Export verified group links", "تصدير روابط المجموعات التي تم فحصها"),
				Filter = CheckLinksText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "VerifiedGroupLinks.xlsx",
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", exported = 0 } };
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
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Verified Links");
			sheet.Cells[1, 1].Value = "#";
			sheet.Cells[1, 2].Value = Strings.GroupLink;
			sheet.Cells[1, 3].Value = Strings.Status;
			sheet.Cells[1, 4].Value = Strings.GroupName;
			sheet.Cells[1, 5].Value = Strings.MembersCount;
			sheet.Cells[1, 6].Value = Strings.Description;
			sheet.Cells[1, 7].Value = Strings.Participants;
			sheet.Cells[1, 8].Value = Strings.IsAnnouncementGroup;
			sheet.Cells[1, 9].Value = CheckLinksText("Can Send", "يمكن الإرسال");
			sheet.Cells[1, 10].Value = CheckLinksText("Error", "الخطأ");
			for (int index = 0; index < done.Count; index++)
			{
				CheckLinkEntry entry = done[index];
				sheet.Cells[index + 2, 1].Value = index + 1;
				sheet.Cells[index + 2, 2].Value = entry.Link;
				sheet.Cells[index + 2, 3].Value = entry.Status;
				sheet.Cells[index + 2, 4].Value = entry.Name;
				sheet.Cells[index + 2, 5].Value = entry.Members;
				sheet.Cells[index + 2, 6].Value = entry.Description;
				sheet.Cells[index + 2, 7].Value = string.Join(",", entry.Participants);
				sheet.Cells[index + 2, 8].Value = entry.Announcement ? CheckLinksText("Yes", "نعم") : CheckLinksText("No", "لا");
				sheet.Cells[index + 2, 9].Value = entry.CanSend ? CheckLinksText("Available", "متاح") : CheckLinksText("Not available", "غير متاح");
				sheet.Cells[index + 2, 10].Value = entry.Error;
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path, exported = done.Count } };
	}

	private async Task RunCheckLinksAsync(int every, int from, int to, CancellationToken token)
	{
		try
		{
			WebView2 view = RequireCheckLinksView();
			if (!await WPPHelper.isWPPinjected(view))
			{
				await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
				await Task.Delay(500, token);
			}
			List<CheckLinkEntry> entries = checkLinksEntries.ToList();
			int consecutiveErrors = 0;
			for (int offset = 0; offset < entries.Count; offset += every)
			{
				List<CheckLinkEntry> batch = entries.Skip(offset).Take(every).ToList();
				foreach (CheckLinkEntry entry in batch)
				{
					token.ThrowIfCancellationRequested();
					checkLinksCurrent++;
					try
					{
						List<GroupInfoModel> infos = await CheckLinksTimeout(WPPHelper.getGroupInfoByLink(view, entry.Link.Trim()), 120, token);
						token.ThrowIfCancellationRequested();
						ApplyCheckLinkInfo(entry, infos);
						consecutiveErrors = 0;
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception ex)
					{
						entry.Done = true;
						entry.Status = "Invalid";
						entry.CanSend = false;
						entry.Error = ex.Message;
						consecutiveErrors++;
					}
					entry.Done = true;
					if (consecutiveErrors >= 3)
					{
						checkLinksError = CheckLinksText("WhatsApp stopped responding. Open WhatsApp and try again.", "توقف واتساب عن الاستجابة. افتح واتساب وأعد المحاولة.");
						break;
					}
				}
				if (consecutiveErrors >= 3)
				{
					break;
				}
				if (offset + every < entries.Count)
				{
					int wait = Utils.getRandom(from, to);
					if (wait > 0)
					{
						await Task.Delay(TimeSpan.FromSeconds(wait), token);
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			checkLinksError = ex.Message;
		}
		finally
		{
			checkLinksRunning = false;
			checkLinksCurrent = checkLinksEntries.Count(entry => entry.Done);
			if (checkLinksCancellation != null)
			{
				try
				{
					checkLinksCancellation.Dispose();
				}
				catch (Exception)
				{
				}
				checkLinksCancellation = null;
			}
		}
	}

	private static void ApplyCheckLinkInfo(CheckLinkEntry entry, List<GroupInfoModel> infos)
	{
		GroupInfoModel info = infos != null && infos.Count > 0 ? infos[0] : null;
		if (info == null)
		{
			entry.Status = "Invalid";
			entry.CanSend = false;
			return;
		}
		entry.Status = string.IsNullOrWhiteSpace(info.status) ? "Invalid" : info.status;
		entry.CanSend = string.Equals(info.status, "Valid", StringComparison.OrdinalIgnoreCase);
		entry.Name = info.subject ?? "";
		entry.Members = info.size;
		entry.Description = info.desc ?? "";
		entry.Announcement = info.announce;
		entry.Participants = info.participants == null
			? new List<string>()
			: info.participants.Select(participant => (participant ?? "").Replace("@c.us", "")).ToList();
	}

	private static async Task<T> CheckLinksTimeout<T>(Task<T> task, int seconds, CancellationToken token)
	{
		Task delay = Task.Delay(TimeSpan.FromSeconds(seconds), token);
		Task completed = await Task.WhenAny(task, delay);
		if (completed != task)
		{
			token.ThrowIfCancellationRequested();
			throw new TimeoutException(CheckLinksText("Checking this link timed out.", "انتهت مهلة فحص هذا الرابط."));
		}
		return await task;
	}

	private WebView2 RequireCheckLinksView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(CheckLinksText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(CheckLinksText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		if (webConnection != "connected")
		{
			throw new InvalidOperationException(CheckLinksText("Connect WhatsApp before checking links.", "اربط واتساب قبل فحص الروابط."));
		}
		return view;
	}

	private object CheckLinksSnapshot()
	{
		int total = checkLinksEntries.Count;
		int done = checkLinksEntries.Count(entry => entry.Done);
		int valid = checkLinksEntries.Count(entry => entry.Done && entry.CanSend);
		return new
		{
			rows = checkLinksEntries.Take(CheckLinksMaxRows).Select((entry, index) => new
			{
				index = index + 1,
				link = entry.Link,
				done = entry.Done,
				status = entry.Done ? (string.IsNullOrWhiteSpace(entry.Status) ? (entry.CanSend ? "Valid" : "Invalid") : entry.Status) : "pending",
				name = entry.Name,
				members = entry.Members,
				canSend = entry.CanSend,
				announcement = entry.Announcement,
				description = entry.Description,
				participantsCount = entry.Participants.Count,
				participants = string.Join(",", entry.Participants.Take(50)),
				error = entry.Error
			}).ToList(),
			running = checkLinksRunning,
			done,
			valid,
			invalid = done - valid,
			total,
			truncated = total > CheckLinksMaxRows,
			percent = total == 0 ? 0 : (int)Math.Round(100.0 * done / total),
			current = checkLinksCurrent,
			error = checkLinksError,
			delay = new
			{
				every = checkLinksDelayEvery,
				from = checkLinksDelayFrom,
				to = checkLinksDelayTo
			}
		};
	}

	private void ReadCheckLinksDelay(JObject payload)
	{
		int from = checkLinksDelayFrom;
		int to = checkLinksDelayTo;
		JToken delay = payload["delay"];
		try
		{
			if (delay != null && delay.Type != JTokenType.Null)
			{
				if (delay is JArray range)
				{
					if (range.Count > 0)
					{
						from = range[0].Value<int>();
					}
					to = range.Count > 1 ? range[1].Value<int>() : from;
				}
				else if (delay is JObject settings)
				{
					from = settings.Value<int?>("from") ?? from;
					to = settings.Value<int?>("to") ?? from;
				}
				else
				{
					from = delay.Value<int>();
					to = from;
				}
			}
			else
			{
				from = payload.Value<int?>("delayFrom") ?? from;
				to = payload.Value<int?>("delayTo") ?? to;
			}
		}
		catch (Exception)
		{
		}
		checkLinksDelayFrom = Math.Max(0, Math.Min(86400, from));
		checkLinksDelayTo = Math.Max(0, Math.Min(86400, to));
		if (checkLinksDelayTo < checkLinksDelayFrom)
		{
			checkLinksDelayTo = checkLinksDelayFrom;
		}
	}

	private static List<string> ParseCheckLinksText(string text)
	{
		List<string> result = new List<string>();
		if (string.IsNullOrWhiteSpace(text))
		{
			return result;
		}
		MatchCollection matches = checkLinksUrlRegex.Matches(text);
		if (matches.Count > 0)
		{
			foreach (Match match in matches)
			{
				result.Add(match.Value);
			}
			return result;
		}
		foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
		{
			string line = raw.Trim();
			if (line.Length == 0)
			{
				continue;
			}
			if (line.IndexOf("whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0
				|| line.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
				|| line.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
				|| line.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
			{
				result.Add(line);
			}
		}
		return result;
	}

	private static List<string> ReadCheckLinksExcel(string path)
	{
		List<string> result = new List<string>();
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			throw new InvalidOperationException(CheckLinksText("That Excel file was not found.", "لم يتم العثور على ملف Excel."));
		}
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using ExcelPackage package = new ExcelPackage(new FileInfo(path));
		ExcelWorksheet sheet = package.Workbook.Worksheets.FirstOrDefault();
		if (sheet == null || sheet.Dimension == null)
		{
			return result;
		}
		for (int row = 1; row <= sheet.Dimension.Rows; row++)
		{
			string value = Convert.ToString(sheet.Cells[row, 1].Value) ?? "";
			value = value.Trim();
			if (value.Length == 0)
			{
				continue;
			}
			if (row == 1 && !LooksLikeCheckLink(value))
			{
				continue;
			}
			result.Add(value);
		}
		return result;
	}

	private static bool LooksLikeCheckLink(string value)
	{
		return value.IndexOf("whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0
			|| value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
			|| value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
			|| value.StartsWith("www.", StringComparison.OrdinalIgnoreCase);
	}

	private static string NormalizeCheckLink(string value)
	{
		string link = (value ?? "").Trim().Trim('"', '\'', ',', ';');
		return link;
	}
}
