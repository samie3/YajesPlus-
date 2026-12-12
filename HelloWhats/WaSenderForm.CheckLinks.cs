using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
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

		public string Kind = "";

		public string Name = "";

		public int Members;

		public string Description = "";

		public bool Announcement;

		public bool CanSend;

		public List<string> Participants = new List<string>();

		public string Error = "";

		public int Attempts;
	}

	private sealed class CheckLinkProbe
	{
		public bool Handled;

		public bool Ok;

		public string Name = "";

		public string Description = "";

		public int Members;

		public bool Approval;

		public int StatusCode;

		public string Message = "";
	}

	private const string CheckLinkKindValid = "valid";

	private const string CheckLinkKindFull = "full";

	private const string CheckLinkKindInvalid = "invalid";

	private const string CheckLinkKindApproval = "approval";

	private const string CheckLinkKindTimeout = "timeout";

	private const string CheckLinkKindError = "error";

	private static readonly bool checkLinksRegistered = RegisterToolCommands("check-links.", (form, type, payload) => form.ExecuteCheckLinksCommand(type, payload));

	private static readonly Regex checkLinksLinkRegex = new Regex("(?:https?://)?(?:www\\.)?chat\\.whatsapp\\.com/(?:invite/)?([A-Za-z0-9_-]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex checkLinksBareCodeRegex = new Regex("^[A-Za-z0-9_-]{16,64}$", RegexOptions.Compiled);

	private const int CheckLinksMaxRows = 5000;

	private readonly List<CheckLinkEntry> checkLinksEntries = new List<CheckLinkEntry>();

	private bool checkLinksRunning;

	private bool checkLinksPaused;

	private CancellationTokenSource checkLinksCancellation;

	private Task checkLinksTask;

	private int checkLinksDelayEvery = 1;

	private int checkLinksDelayFrom = 1;

	private int checkLinksDelayTo = 3;

	private int checkLinksCurrent;

	private string checkLinksError = "";

	private string checkLinksNotice = "";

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
			using OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
			{
				Title = CheckLinksText("Choose an Excel file with group links", "اختر ملف Excel يحتوي روابط المجموعات"),
				Filter = CheckLinksText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				DefaultExt = "xlsx",
				CheckFileExists = true,
				Multiselect = false,
				RestoreDirectory = true
			});
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, state = CheckLinksSnapshot() } };
			}
			incoming.AddRange(ReadCheckLinksExcel(dialog.FileName));
		}
		HashSet<string> seen = new HashSet<string>(checkLinksEntries.Select(entry => entry.Link), StringComparer.Ordinal);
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
		checkLinksPaused = false;
		checkLinksNotice = "";
		checkLinksCurrent = 0;
		foreach (CheckLinkEntry entry in checkLinksEntries)
		{
			entry.Done = false;
			entry.Status = "";
			entry.Kind = "";
			entry.Name = "";
			entry.Members = 0;
			entry.Description = "";
			entry.Announcement = false;
			entry.CanSend = false;
			entry.Participants = new List<string>();
			entry.Error = "";
			entry.Attempts = 0;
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
		checkLinksPaused = false;
		checkLinksNotice = "";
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
		checkLinksPaused = false;
		checkLinksNotice = "";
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
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = CheckLinksText("Export verified group links", "تصدير روابط المجموعات التي تم فحصها"),
				Filter = CheckLinksText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "VerifiedGroupLinks.xlsx",
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			});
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
			sheet.Cells[1, 11].Value = CheckLinksText("Classification", "التصنيف");
			sheet.Cells[1, 12].Value = CheckLinksText("Attempts", "المحاولات");
			sheet.Cells[1, 1, 1, 12].Style.Font.Bold = true;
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
				sheet.Cells[index + 2, 11].Value = CheckLinksKindLabel(CheckLinkKindOf(entry));
				sheet.Cells[index + 2, 12].Value = entry.Attempts;
			}
			sheet.Column(1).Width = 5;
			sheet.Column(2).Width = 42;
			sheet.Column(3).Width = 24;
			sheet.Column(4).Width = 26;
			sheet.Column(5).Width = 10;
			sheet.Column(6).Width = 36;
			sheet.Column(7).Width = 30;
			sheet.Column(8).Width = 12;
			sheet.Column(9).Width = 14;
			sheet.Column(10).Width = 30;
			sheet.Column(11).Width = 22;
			sheet.Column(12).Width = 10;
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
					view = await CheckLinksProcessEntryAsync(view, entry, token);
					if (entry.Kind == CheckLinkKindError || entry.Kind == CheckLinkKindTimeout)
					{
						consecutiveErrors++;
					}
					else
					{
						consecutiveErrors = 0;
					}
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
			checkLinksPaused = false;
			checkLinksNotice = "";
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

	private async Task<WebView2> CheckLinksProcessEntryAsync(WebView2 view, CheckLinkEntry entry, CancellationToken token)
	{
		entry.Done = false;
		entry.Status = "";
		entry.Kind = "";
		entry.Error = "";
		entry.Attempts = 0;
		const int maxAttempts = 2;
		for (int attempt = 1; attempt <= maxAttempts; attempt++)
		{
			view = await CheckLinksWaitForConnectionAsync(view, token, attempt > 1);
			entry.Attempts = attempt;
			bool transient = false;
			try
			{
				CheckLinkProbe probe = await CheckLinksProbeAsync(view, entry.Link, token);
				if (probe.Handled)
				{
					ApplyCheckLinkProbe(entry, probe);
					transient = entry.Kind == CheckLinkKindError || entry.Kind == CheckLinkKindTimeout;
				}
				else
				{
					List<GroupInfoModel> infos = await CheckLinksTimeout(WPPHelper.getGroupInfoByLink(view, entry.Link), 120, token);
					token.ThrowIfCancellationRequested();
					if (infos == null || infos.Count == 0)
					{
						entry.Status = "Invalid";
						entry.Kind = CheckLinkKindInvalid;
						entry.CanSend = false;
						entry.Error = CheckLinksText("No group information was returned.", "لم تُرجع أي معلومات عن المجموعة.");
						transient = true;
					}
					else
					{
						ApplyCheckLinkInfo(entry, infos);
						transient = entry.Kind == CheckLinkKindError;
					}
				}
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (TimeoutException ex)
			{
				entry.Status = "Timeout";
				entry.Kind = CheckLinkKindTimeout;
				entry.CanSend = false;
				entry.Error = ex.Message;
				transient = true;
			}
			catch (Exception ex)
			{
				entry.Status = "Error";
				entry.Kind = CheckLinkKindError;
				entry.CanSend = false;
				entry.Error = ex.Message;
				transient = true;
			}
			if (transient && attempt < maxAttempts)
			{
				await Task.Delay(TimeSpan.FromSeconds(3), token);
				continue;
			}
			entry.Done = true;
			return view;
		}
		entry.Done = true;
		return view;
	}

	private async Task<WebView2> CheckLinksWaitForConnectionAsync(WebView2 view, CancellationToken token, bool verifyPage)
	{
		bool paused = false;
		int waited = 0;
		while (true)
		{
			token.ThrowIfCancellationRequested();
			bool ready = CheckLinksConnectionReady();
			if (ready && verifyPage)
			{
				ready = await CheckLinksPageReadyAsync(view, token);
				if (!ready && waited >= 30)
				{
					ready = true;
				}
			}
			if (ready)
			{
				if (paused)
				{
					checkLinksPaused = false;
					checkLinksNotice = "";
					try
					{
						if (!await WPPHelper.isWPPinjected(view))
						{
							await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
							await Task.Delay(750, token);
						}
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception)
					{
					}
				}
				return view;
			}
			if (!paused)
			{
				paused = true;
				checkLinksPaused = true;
				checkLinksNotice = CheckLinksText("WhatsApp is not ready. Checking resumes automatically when it reconnects.", "واتساب غير جاهز. سيستأنف الفحص تلقائيًا عند إعادة الاتصال.");
			}
			await Task.Delay(1000, token);
			waited++;
			if (CheckLinksConnectionReady())
			{
				try
				{
					view = RequireCheckLinksView();
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private bool CheckLinksConnectionReady()
	{
		if (!string.Equals(webConnection, "connected", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		try
		{
			WaSenderBrowser browser = Utils.waSenderBrowser;
			if (browser == null || browser.IsDisposed)
			{
				return false;
			}
			WebView2 view = Utils.GetActiveWebView(browser);
			return view != null && !view.IsDisposed && view.CoreWebView2 != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private async Task<bool> CheckLinksPageReadyAsync(WebView2 view, CancellationToken token)
	{
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			return false;
		}
		const string script = "(function(){try{" +
			"if(document.body&&document.body.contains(document.getElementById('side')))return true;" +
			"if(document.querySelector('#pane-side')||document.querySelector('[data-testid=\"chat-list\"]')||document.querySelector('[aria-label=\"Chat list\"]'))return true;" +
			"return false;}catch(e){return false;}})()";
		try
		{
			string raw = await CheckLinksTimeout(view.ExecuteScriptAsync(script), 15, token);
			return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private async Task<CheckLinkProbe> CheckLinksProbeAsync(WebView2 view, string link, CancellationToken token)
	{
		CheckLinkProbe probe = new CheckLinkProbe();
		string code = CheckLinksCodeFromLink(link);
		if (code.Length == 0 || view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			return probe;
		}
		string variable = "_checkLinksProbe" + Guid.NewGuid().ToString("N");
		string script = "(async () => { try {" +
			"if (!window.Store || !window.Store.QueryGroupInvite || !window.Store.QueryGroupInvite.sendQueryGroupInvite) { window." + variable + " = JSON.stringify({ handled: false }); return; }" +
			"const g = await window.Store.QueryGroupInvite.sendQueryGroupInvite('" + CheckLinksJsString(code) + "');" +
			"if (!g) { window." + variable + " = JSON.stringify({ handled: true, ok: false, code: 404, message: 'not-found' }); return; }" +
			"const m = g.joinApprovalMode;" +
			"const ms = (m === undefined || m === null) ? '' : String(m).toLowerCase();" +
			"const approval = m === 1 || m === true || ms === 'on' || ms === '1' || ms === 'true' || ms === 'approval' || ms === 'admin_approval' || !!g.approvalRequired || !!g.requiresApproval || !!g.isApprovalRequired || !!g.joinApprovalRequired || !!g.adminApproval;" +
			"window." + variable + " = JSON.stringify({ handled: true, ok: true, name: g.name || g.subject || '', desc: g.description || g.desc || '', size: g.participantsSize ?? g.participantsCount ?? g.size ?? 0, approval: approval });" +
			"} catch (e) { var sc = e && e.statusCode; window." + variable + " = JSON.stringify({ handled: true, ok: false, code: sc || 0, message: (e && e.message) ? String(e.message) : 'error' }); } })()";
		try
		{
			await CheckLinksTimeout(view.ExecuteScriptAsync(script), 20, token);
			for (int attempt = 0; attempt < 50; attempt++)
			{
				token.ThrowIfCancellationRequested();
				await Task.Delay(200, token);
				string raw = await CheckLinksTimeout(view.ExecuteScriptAsync("window." + variable), 15, token);
				string json = CheckLinksUnwrapScript(raw);
				if (string.IsNullOrWhiteSpace(json) || json == "null")
				{
					continue;
				}
				JObject data = JObject.Parse(json);
				probe.Handled = data.Value<bool?>("handled") ?? false;
				probe.Ok = data.Value<bool?>("ok") ?? false;
				probe.Name = data.Value<string>("name") ?? "";
				probe.Description = data.Value<string>("desc") ?? "";
				probe.Members = data.Value<int?>("size") ?? 0;
				probe.Approval = data.Value<bool?>("approval") ?? false;
				probe.StatusCode = data.Value<int?>("code") ?? 0;
				probe.Message = data.Value<string>("message") ?? "";
				return probe;
			}
			probe.Handled = true;
			probe.Ok = false;
			probe.Message = "timeout";
			return probe;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			return probe;
		}
		finally
		{
			try
			{
				if (!token.IsCancellationRequested)
				{
					await CheckLinksTimeout(view.ExecuteScriptAsync("try { delete window." + variable + "; } catch (e) {}"), 5, CancellationToken.None);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private static string CheckLinksUnwrapScript(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "";
		}
		try
		{
			return JsonConvert.DeserializeObject<string>(raw) ?? "";
		}
		catch (Exception)
		{
			return raw.Trim();
		}
	}

	private static string CheckLinksJsString(string value)
	{
		return (value ?? "").Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "")
			.Replace("\n", "");
	}

	private static string CheckLinksCodeFromLink(string link)
	{
		Match match = checkLinksLinkRegex.Match(link ?? "");
		return match.Success ? match.Groups[1].Value : "";
	}

	private static void ApplyCheckLinkProbe(CheckLinkEntry entry, CheckLinkProbe probe)
	{
		entry.Name = probe.Name ?? "";
		entry.Members = probe.Members;
		entry.Description = probe.Description ?? "";
		entry.Participants = new List<string>();
		entry.Announcement = false;
		if (probe.Ok)
		{
			entry.Status = "Valid";
			if (probe.Approval)
			{
				entry.Kind = CheckLinkKindApproval;
			}
			else if (probe.Members >= 1024)
			{
				entry.Kind = CheckLinkKindFull;
			}
			else
			{
				entry.Kind = CheckLinkKindValid;
			}
			entry.CanSend = entry.Kind == CheckLinkKindValid;
			return;
		}
		string message = (probe.Message ?? "").Trim();
		string text = message.ToLowerInvariant();
		entry.Error = message;
		if (text.Contains("timeout") || text.Contains("timed out"))
		{
			entry.Status = "Timeout";
			entry.Kind = CheckLinkKindTimeout;
		}
		else if (text.Contains("full"))
		{
			entry.Status = "Full";
			entry.Kind = CheckLinkKindFull;
		}
		else if (text.Contains("approval") || text.Contains("approve"))
		{
			entry.Status = "Approval required";
			entry.Kind = CheckLinkKindApproval;
		}
		else if (probe.StatusCode == 400 || probe.StatusCode == 404 || probe.StatusCode == 410 || text.Contains("not-found") || text.Contains("invalid") || text.Contains("revoked") || text.Contains("gone"))
		{
			entry.Status = string.IsNullOrWhiteSpace(message) ? "Invalid" : "Invalid (" + message + ")";
			entry.Kind = CheckLinkKindInvalid;
		}
		else if (probe.StatusCode == 429 || probe.StatusCode == 436 || text.Contains("growth") || text.Contains("rate"))
		{
			entry.Status = string.IsNullOrWhiteSpace(message) ? "Rate limited" : "Rate limited (" + message + ")";
			entry.Kind = CheckLinkKindError;
		}
		else
		{
			entry.Status = string.IsNullOrWhiteSpace(message) ? "Error" : "Error (" + message + ")";
			entry.Kind = CheckLinkKindError;
		}
		entry.CanSend = false;
	}

	private static void ApplyCheckLinkInfo(CheckLinkEntry entry, List<GroupInfoModel> infos)
	{
		GroupInfoModel info = infos != null && infos.Count > 0 ? infos[0] : null;
		if (info == null)
		{
			entry.Status = "Invalid";
			entry.Kind = CheckLinkKindInvalid;
			entry.CanSend = false;
			return;
		}
		string status = (info.status ?? "").Trim();
		entry.Status = string.IsNullOrWhiteSpace(status) ? "Invalid" : status;
		entry.Name = info.subject ?? "";
		entry.Members = info.size;
		entry.Description = info.desc ?? "";
		entry.Announcement = info.announce;
		entry.Participants = info.participants == null
			? new List<string>()
			: info.participants.Select(participant => (participant ?? "").Replace("@c.us", "")).ToList();
		entry.Kind = CheckLinksClassify(entry.Status, entry.Description, info.size);
		entry.CanSend = string.Equals(status, "Valid", StringComparison.OrdinalIgnoreCase) && entry.Kind == CheckLinkKindValid;
	}

	private static string CheckLinksClassify(string status, string description, int members)
	{
		if (string.Equals(status, "Valid", StringComparison.OrdinalIgnoreCase))
		{
			return members >= 1024 ? CheckLinkKindFull : CheckLinkKindValid;
		}
		string text = ((status ?? "") + " " + (description ?? "")).ToLowerInvariant();
		if (text.Contains("approval") || text.Contains("approve") || text.Contains("request to join") || text.Contains("waiting for admin"))
		{
			return CheckLinkKindApproval;
		}
		if (text.Contains("full") || members >= 1024)
		{
			return CheckLinkKindFull;
		}
		if (text.Contains("growth") || text.Contains("rate") || text.Contains("too many") || text.Contains("429") || text.Contains("436"))
		{
			return CheckLinkKindError;
		}
		if (text.Contains("timeout") || text.Contains("timed out") || text.Contains("timed-out"))
		{
			return CheckLinkKindTimeout;
		}
		if (text.Contains("bad-request") || text.Contains("invalid") || text.Contains("revoked") || text.Contains("not found") || text.Contains("not-found") || text.Contains("gone") || text.Contains("404") || text.Contains("410"))
		{
			return CheckLinkKindInvalid;
		}
		return CheckLinkKindError;
	}

	private static async Task<T> CheckLinksTimeout<T>(Task<T> task, int seconds, CancellationToken token)
	{
		using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
		Task delay = Task.Delay(TimeSpan.FromSeconds(seconds), timeout.Token);
		Task completed = await Task.WhenAny(task, delay);
		if (completed != task)
		{
			token.ThrowIfCancellationRequested();
			_ = task.ContinueWith(finished => { _ = finished.Exception; }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
			throw new TimeoutException(CheckLinksText("Checking this link timed out.", "انتهت مهلة فحص هذا الرابط."));
		}
		timeout.Cancel();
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

	private static string CheckLinkKindOf(CheckLinkEntry entry)
	{
		if (!string.IsNullOrWhiteSpace(entry.Kind))
		{
			return entry.Kind;
		}
		return entry.CanSend ? CheckLinkKindValid : CheckLinkKindInvalid;
	}

	private static string CheckLinksKindLabel(string kind)
	{
		switch (kind)
		{
		case CheckLinkKindValid:
			return CheckLinksText("Valid / joinable", "صالحة / قابلة للانضمام");
		case CheckLinkKindFull:
			return CheckLinksText("Group full", "المجموعة ممتلئة");
		case CheckLinkKindApproval:
			return CheckLinksText("Needs admin approval", "تحتاج موافقة المشرف");
		case CheckLinkKindTimeout:
			return CheckLinksText("Timed out", "انتهت المهلة");
		case CheckLinkKindError:
			return CheckLinksText("Error", "خطأ");
		default:
			return CheckLinksText("Invalid / revoked", "غير صالحة / ملغاة");
		}
	}

	private object CheckLinksSnapshot()
	{
		int total = checkLinksEntries.Count;
		int done = checkLinksEntries.Count(entry => entry.Done);
		int valid = checkLinksEntries.Count(entry => entry.Done && CheckLinkKindOf(entry) == CheckLinkKindValid);
		int full = checkLinksEntries.Count(entry => entry.Done && CheckLinkKindOf(entry) == CheckLinkKindFull);
		int approval = checkLinksEntries.Count(entry => entry.Done && CheckLinkKindOf(entry) == CheckLinkKindApproval);
		int invalid = checkLinksEntries.Count(entry => entry.Done && CheckLinkKindOf(entry) == CheckLinkKindInvalid);
		int timeout = checkLinksEntries.Count(entry => entry.Done && CheckLinkKindOf(entry) == CheckLinkKindTimeout);
		int errors = checkLinksEntries.Count(entry => entry.Done && CheckLinkKindOf(entry) == CheckLinkKindError);
		return new
		{
			rows = checkLinksEntries.Take(CheckLinksMaxRows).Select((entry, index) => new
			{
				index = index + 1,
				link = entry.Link,
				done = entry.Done,
				status = entry.Done ? (string.IsNullOrWhiteSpace(entry.Status) ? (entry.CanSend ? "Valid" : "Invalid") : entry.Status) : "pending",
				kind = entry.Done ? CheckLinkKindOf(entry) : "",
				attempts = entry.Attempts,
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
			paused = checkLinksPaused,
			done,
			valid,
			full,
			approval,
			invalid,
			timeout,
			errors,
			failed = done - valid,
			total,
			truncated = total > CheckLinksMaxRows,
			percent = total == 0 ? 0 : (int)Math.Round(100.0 * done / total),
			current = checkLinksCurrent,
			error = checkLinksError,
			notice = checkLinksNotice,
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
		foreach (string rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
		{
			string line = rawLine.Trim();
			if (line.Length == 0)
			{
				continue;
			}
			foreach (string part in line.Split(new[] { ' ', '\t', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
			{
				result.Add(part);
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
			int columns = Math.Min(sheet.Dimension.Columns, 5);
			for (int column = 1; column <= columns; column++)
			{
				string value = Convert.ToString(sheet.Cells[row, column].Value) ?? "";
				value = value.Trim();
				if (value.Length == 0)
				{
					continue;
				}
				if (row == 1 && !LooksLikeCheckLink(value))
				{
					continue;
				}
				if (NormalizeCheckLink(value).Length == 0)
				{
					continue;
				}
				if (column != 1 && !IsExplicitCheckLink(value))
				{
					continue;
				}
				result.Add(value);
				break;
			}
		}
		return result;
	}

	private static bool LooksLikeCheckLink(string value)
	{
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			return false;
		}
		string lower = text.ToLowerInvariant();
		if (lower == "link" || lower == "links" || lower == "group link" || lower == "group links" || lower == "invite code" || lower == "invitecode" || lower == "code" || lower == "url" || lower == "group" || lower == "group name" || lower == "الرابط" || lower == "الروابط" || lower == "كود الدعوة" || lower == "رابط المجموعة")
		{
			return false;
		}
		return NormalizeCheckLink(text).Length > 0;
	}

	private static bool IsExplicitCheckLink(string value)
	{
		string text = (value ?? "").Trim();
		return text.IndexOf("whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0
			|| text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
			|| text.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
			|| text.StartsWith("www.", StringComparison.OrdinalIgnoreCase);
	}

	private static string NormalizeCheckLink(string value)
	{
		string link = (value ?? "").Trim();
		if (link.Length == 0)
		{
			return "";
		}
		link = link.Trim('"', '\'', ',', ';', '(', ')', '[', ']', '{', '}', '<', '>', '|');
		if (link.Length == 0)
		{
			return "";
		}
		Match match = checkLinksLinkRegex.Match(link);
		if (match.Success)
		{
			string code = match.Groups[1].Value.TrimEnd('.', ',', ';', ':', '!', '?');
			return code.Length == 0 ? "" : "https://chat.whatsapp.com/" + code;
		}
		if (link.IndexOf("whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "";
		}
		string bare = link.TrimEnd('.', ',', ';', ':', '!', '?');
		return checkLinksBareCodeRegex.IsMatch(bare) ? "https://chat.whatsapp.com/" + bare : "";
	}
}
