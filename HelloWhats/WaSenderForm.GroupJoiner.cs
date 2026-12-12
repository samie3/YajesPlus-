using System;
using System.Collections.Generic;
using System.Globalization;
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

namespace HelloWhats;

public partial class WaSenderForm
{
	private sealed class GroupJoinerEntry
	{
		public string Link = "";

		public string Status = "queued";

		public string Reason = "";

		public int Retries;
	}

	private sealed class GroupJoinerLogLine
	{
		public int Number;

		public string Link = "";

		public string Status = "";

		public string Reason = "";

		public string Time = "";
	}

	private sealed class GroupJoinerSettings
	{
		public int Every = 10;

		public int PauseFrom = 10;

		public int PauseTo = 20;

		public int WaitFrom = 4;

		public int WaitTo = 8;
	}

	private static readonly bool groupJoinerRegistered = RegisterToolCommands("group-joiner.", (form, type, payload) => form.ExecuteGroupJoinerCommand(type, payload));

	private static readonly Random groupJoinerRandom = new Random();

	private readonly object groupJoinerLock = new object();

	private readonly List<GroupJoinerEntry> groupJoinerEntries = new List<GroupJoinerEntry>();

	private readonly List<GroupJoinerLogLine> groupJoinerLog = new List<GroupJoinerLogLine>();

	private bool groupJoinerRunning;

	private bool groupJoinerPaused;

	private bool groupJoinerWaitingForConnection;

	private string groupJoinerPauseReason = "";

	private int groupJoinerSuccess;

	private int groupJoinerFailed;

	private int groupJoinerInvalid;

	private string groupJoinerCurrent = "";

	private string groupJoinerError = "";

	private CancellationTokenSource groupJoinerCancellation;

	private static string GroupJoinerText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteGroupJoinerCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "group-joiner.state":
			return new WebCommandResult { Data = new { state = GroupJoinerSnapshot() } };
		case "group-joiner.paste":
			return PasteGroupJoinerLinks(payload);
		case "group-joiner.import":
			return ImportGroupJoinerLinks(payload);
		case "group-joiner.start":
			return StartGroupJoiner(payload);
		case "group-joiner.pause":
			return PauseGroupJoiner();
		case "group-joiner.stop":
			return StopGroupJoiner();
		case "group-joiner.clear":
			return ClearGroupJoiner();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult PasteGroupJoinerLinks(JObject payload)
	{
		EnsureGroupJoinerIdle();
		string text = payload.Value<string>("text") ?? "";
		List<string> incoming = ParseGroupJoinerLinks(text);
		AddGroupJoinerLinks(incoming, out int added, out int duplicates);
		return new WebCommandResult
		{
			Data = new { added, duplicates, state = GroupJoinerSnapshot() }
		};
	}

	private WebCommandResult ImportGroupJoinerLinks(JObject payload)
	{
		EnsureGroupJoinerIdle();
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
			{
				Title = GroupJoinerText("Import group links", "استيراد روابط المجموعات"),
				Filter = GroupJoinerText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				DefaultExt = "xlsx",
				CheckFileExists = true,
				Multiselect = false,
				RestoreDirectory = true
			});
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, added = 0, duplicates = 0, state = GroupJoinerSnapshot() } };
			}
			path = dialog.FileName;
		}
		List<string> incoming = ReadGroupJoinerExcel(path);
		AddGroupJoinerLinks(incoming, out int added, out int duplicates);
		return new WebCommandResult
		{
			Data = new { cancelled = false, added, duplicates, state = GroupJoinerSnapshot() }
		};
	}

	private WebCommandResult StartGroupJoiner(JObject payload)
	{
		if (groupLinksRunning)
		{
			throw new InvalidOperationException(GroupJoinerText("Finish the web search first: it is using the browser.", "أنهِ البحث في الويب أولًا: فهو يستخدم المتصفح."));
		}
		if (groupJoinerRunning)
		{
			if (groupJoinerPaused)
			{
				groupJoinerPaused = false;
				return new WebCommandResult { Data = new { resumed = true, state = GroupJoinerSnapshot() } };
			}
			throw new InvalidOperationException(GroupJoinerText("A run is already in progress.", "هناك تشغيل جارٍ بالفعل."));
		}
		lock (groupJoinerLock)
		{
			if (groupJoinerEntries.Count == 0)
			{
				throw new InvalidOperationException(GroupJoinerText("Add at least one group link first.", "أضف رابط مجموعة واحدًا على الأقل أولًا."));
			}
		}
		RequireGroupJoinerView();
		GroupJoinerSettings settings = GroupJoinerSettingsFromPayload(payload);
		lock (groupJoinerLock)
		{
			foreach (GroupJoinerEntry entry in groupJoinerEntries)
			{
				entry.Status = "queued";
				entry.Reason = "";
				entry.Retries = 0;
			}
			groupJoinerLog.Clear();
			groupJoinerSuccess = 0;
			groupJoinerFailed = 0;
			groupJoinerInvalid = 0;
			groupJoinerCurrent = "";
			groupJoinerError = "";
			groupJoinerPaused = false;
			groupJoinerWaitingForConnection = false;
			groupJoinerPauseReason = "";
			groupJoinerRunning = true;
			groupJoinerCancellation = new CancellationTokenSource();
			_ = RunGroupJoinerAsync(settings, groupJoinerCancellation.Token);
		}
		return new WebCommandResult { Data = new { started = true, state = GroupJoinerSnapshot() } };
	}

	private WebCommandResult PauseGroupJoiner()
	{
		if (!groupJoinerRunning)
		{
			throw new InvalidOperationException(GroupJoinerText("There is no run to pause.", "لا يوجد تشغيل لإيقافه مؤقتًا."));
		}
		if (groupJoinerWaitingForConnection)
		{
			throw new InvalidOperationException(GroupJoinerText("The run is already waiting for WhatsApp to reconnect.", "التشغيل بانتظار إعادة اتصال واتساب بالفعل."));
		}
		groupJoinerPaused = !groupJoinerPaused;
		return new WebCommandResult { Data = new { paused = groupJoinerPaused, state = GroupJoinerSnapshot() } };
	}

	private WebCommandResult StopGroupJoiner()
	{
		try
		{
			groupJoinerCancellation?.Cancel();
		}
		catch (Exception)
		{
		}
		groupJoinerPaused = false;
		return new WebCommandResult { Data = new { state = GroupJoinerSnapshot() } };
	}

	private WebCommandResult ClearGroupJoiner()
	{
		if (groupJoinerRunning)
		{
			throw new InvalidOperationException(GroupJoinerText("Stop the current run before clearing the list.", "أوقف التشغيل الحالي قبل مسح القائمة."));
		}
		lock (groupJoinerLock)
		{
			groupJoinerEntries.Clear();
			groupJoinerLog.Clear();
			groupJoinerSuccess = 0;
			groupJoinerFailed = 0;
			groupJoinerInvalid = 0;
			groupJoinerCurrent = "";
			groupJoinerError = "";
			groupJoinerWaitingForConnection = false;
			groupJoinerPauseReason = "";
		}
		return new WebCommandResult { Data = new { state = GroupJoinerSnapshot() } };
	}

	private void EnsureGroupJoinerIdle()
	{
		if (groupJoinerRunning)
		{
			throw new InvalidOperationException(GroupJoinerText("Stop the current run before changing the list.", "أوقف التشغيل الحالي قبل تغيير القائمة."));
		}
	}

	private void AddGroupJoinerLinks(IEnumerable<string> incoming, out int added, out int duplicates)
	{
		added = 0;
		duplicates = 0;
		lock (groupJoinerLock)
		{
			HashSet<string> seen = new HashSet<string>(groupJoinerEntries.Select(entry => entry.Link), StringComparer.Ordinal);
			foreach (string raw in incoming)
			{
				string link = NormalizeGroupJoinerLink(raw);
				if (link.Length == 0)
				{
					continue;
				}
				if (!seen.Add(link))
				{
					duplicates++;
					continue;
				}
				groupJoinerEntries.Add(new GroupJoinerEntry { Link = link });
				added++;
			}
		}
	}

	private static List<string> ParseGroupJoinerLinks(string text)
	{
		List<string> links = new List<string>();
		if (string.IsNullOrWhiteSpace(text))
		{
			return links;
		}
		Regex pattern = new Regex("(?<![\\w.-])(?:https?://)?(?:www\\.)?chat\\.whatsapp\\.com/[^\\s\"'<>]+", RegexOptions.IgnoreCase);
		foreach (string rawLine in text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None))
		{
			string line = rawLine.Trim();
			if (line.Length == 0)
			{
				continue;
			}
			MatchCollection matches = pattern.Matches(line);
			if (matches.Count == 0)
			{
				if (line.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || line.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
				{
					string normalized = NormalizeGroupJoinerLink(line);
					if (normalized.Length > 0)
					{
						links.Add(normalized);
					}
				}
				continue;
			}
			foreach (Match match in matches)
			{
				string normalized = NormalizeGroupJoinerLink(match.Value);
				if (normalized.Length > 0)
				{
					links.Add(normalized);
				}
			}
		}
		return links;
	}

	private static string NormalizeGroupJoinerLink(string raw)
	{
		string value = (raw ?? "").Trim();
		if (value.Length == 0)
		{
			return "";
		}
		value = value.Replace("\u200E", "").Replace("\u200F", "").Replace("\u061C", "");
		value = Regex.Replace(value, "[\u202A-\u202E]", "");
		value = value.Trim('"', '\'', '<', '>', '(', ')', '[', ']', '{', '}', ',', ';', '،', '؛', '!');
		if (value.Length == 0)
		{
			return "";
		}
		if (!value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			value = "https://" + value;
		}
		if (!Uri.TryCreate(value, UriKind.Absolute, out Uri uri))
		{
			return value;
		}
		string host = uri.Host.ToLowerInvariant();
		if (host == "www.chat.whatsapp.com")
		{
			host = "chat.whatsapp.com";
		}
		if (host != "chat.whatsapp.com")
		{
			return uri.AbsoluteUri;
		}
		string path = uri.AbsolutePath.Trim('/');
		if (path.StartsWith("invite/", StringComparison.OrdinalIgnoreCase))
		{
			path = path.Substring("invite/".Length);
		}
		int slash = path.IndexOf('/');
		if (slash >= 0)
		{
			path = path.Substring(0, slash);
		}
		string code = Uri.UnescapeDataString(path).Trim();
		code = code.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}', '\'', '"', '،', '؛', '؟');
		if (code.Length == 0)
		{
			return "";
		}
		return "https://chat.whatsapp.com/" + code;
	}

	private static List<string> ReadGroupJoinerExcel(string path)
	{
		if (!File.Exists(path))
		{
			throw new InvalidOperationException(GroupJoinerText("That Excel file was not found.", "لم يُعثر على ملف Excel هذا."));
		}
		List<string> links = new List<string>();
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using ExcelPackage package = new ExcelPackage(new FileInfo(path));
		ExcelWorksheet sheet = package.Workbook.Worksheets.FirstOrDefault();
		if (sheet == null || sheet.Dimension == null)
		{
			return links;
		}
		int firstRow = 1;
		string header = Convert.ToString(sheet.Cells[1, 1].Value) ?? "";
		if (header.Trim().Length > 0 && header.IndexOf("chat.whatsapp.com", StringComparison.OrdinalIgnoreCase) < 0)
		{
			firstRow = 2;
		}
		for (int row = firstRow; row <= sheet.Dimension.End.Row; row++)
		{
			string value = Convert.ToString(sheet.Cells[row, 1].Value) ?? "";
			links.AddRange(ParseGroupJoinerLinks(value));
		}
		return links;
	}

	private GroupJoinerSettings GroupJoinerSettingsFromPayload(JObject payload)
	{
		GroupJoinerSettings settings = new GroupJoinerSettings
		{
			Every = GroupJoinerReadSeconds(payload, "pauseEvery", 10, 1),
			PauseFrom = GroupJoinerReadSeconds(payload, "pauseFrom", 10, 0),
			PauseTo = GroupJoinerReadSeconds(payload, "pauseTo", 20, 0),
			WaitFrom = GroupJoinerReadSeconds(payload, "waitFrom", 4, 0),
			WaitTo = GroupJoinerReadSeconds(payload, "waitTo", 8, 0)
		};
		if (settings.PauseTo < settings.PauseFrom || settings.WaitTo < settings.WaitFrom)
		{
			throw new InvalidOperationException(GroupJoinerText("The end value must be greater than or equal to the start value.", "يجب أن تكون القيمة النهائية أكبر من أو تساوي قيمة البداية."));
		}
		return settings;
	}

	private static int GroupJoinerReadSeconds(JObject payload, string name, int fallback, int min)
	{
		int value = payload.Value<int?>(name) ?? fallback;
		if (value < min || value > 86400)
		{
			throw new InvalidOperationException(GroupJoinerText("Delays must be whole numbers between 0 and 86400 seconds.", "يجب أن تكون قيم التأخير أرقامًا صحيحة بين 0 و86400 ثانية."));
		}
		return value;
	}

	private static int GroupJoinerRandomMilliseconds(int minSeconds, int maxSeconds)
	{
		if (maxSeconds < minSeconds)
		{
			int swap = minSeconds;
			minSeconds = maxSeconds;
			maxSeconds = swap;
		}
		int min = Math.Max(0, minSeconds) * 1000;
		int max = Math.Max(0, maxSeconds) * 1000;
		if (max <= min)
		{
			return min;
		}
		lock (groupJoinerRandom)
		{
			return groupJoinerRandom.Next(min, max + 1);
		}
	}

	private async Task RunGroupJoinerAsync(GroupJoinerSettings settings, CancellationToken token)
	{
		try
		{
			WebView2 view = RequireGroupJoinerView();
			Uri source = null;
			try
			{
				source = view.Source;
			}
			catch (Exception)
			{
			}
			if (source != null && source.Host.IndexOf("whatsapp", StringComparison.OrdinalIgnoreCase) < 0)
			{
				view.CoreWebView2.Navigate("https://web.whatsapp.com/");
				await Task.Delay(3000, token);
			}
			bool injected = false;
			try
			{
				injected = await WPPHelper.isWPPinjected(view);
			}
			catch (Exception)
			{
			}
			if (!injected)
			{
				await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
				await Task.Delay(800, token);
				try
				{
					injected = await WPPHelper.isWPPinjected(view);
				}
				catch (Exception)
				{
				}
			}
			if (!injected)
			{
				throw new InvalidOperationException(GroupJoinerText("WhatsApp is not ready. Open the browser and scan the QR code first.", "واتساب غير جاهز. افتح المتصفح وامسح رمز QR أولًا."));
			}
			int sincePause = 0;
			while (true)
			{
				token.ThrowIfCancellationRequested();
				if (groupJoinerPaused)
				{
					await Task.Delay(300, token);
					continue;
				}
				view = await GroupJoinerWaitForConnectionAsync(view, token);
				GroupJoinerEntry entry;
				lock (groupJoinerLock)
				{
					entry = groupJoinerEntries.FirstOrDefault(item => item.Status == "queued");
					if (entry == null)
					{
						break;
					}
					entry.Status = "joining";
					entry.Reason = "";
					groupJoinerCurrent = entry.Link;
				}
				bool valid = TryGetGroupJoinCode(entry.Link, out string code);
				bool joined = false;
				string reason = "";
				if (!valid)
				{
					reason = GroupJoinerText("Not a valid WhatsApp group invite link", "رابط دعوة مجموعة واتساب غير صالح");
				}
				else
				{
					try
					{
						joined = await WPPHelper.JoinGroupAsync(view, code);
						if (!joined)
						{
							await Task.Delay(1000, token);
							joined = await WPPHelper.JoinGroupAsync(view, code);
							reason = WPPHelper.GroupJoinFaildReson ?? "";
						}
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception ex)
					{
						joined = false;
						reason = ex.Message;
					}
				}
				if (valid && !joined && GroupJoinerConnection() != "connected" && entry.Retries < 3)
				{
					lock (groupJoinerLock)
					{
						entry.Retries++;
						entry.Status = "queued";
						entry.Reason = GroupJoinerText("WhatsApp disconnected. This group will be retried after reconnecting.", "انقطع اتصال واتساب. ستُعاد محاولة هذه المجموعة بعد إعادة الاتصال.");
						groupJoinerCurrent = "";
					}
					view = await GroupJoinerWaitForConnectionAsync(view, token);
					continue;
				}
				ApplyGroupJoinerResult(entry, valid ? (joined ? "success" : "failed") : "invalid", reason);
				token.ThrowIfCancellationRequested();
				await GroupJoinerDelayAsync(GroupJoinerRandomMilliseconds(settings.WaitFrom, settings.WaitTo), token);
				if (joined)
				{
					sincePause++;
					if (sincePause >= settings.Every)
					{
						sincePause = 0;
						await GroupJoinerDelayAsync(GroupJoinerRandomMilliseconds(settings.PauseFrom, settings.PauseTo), token);
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Utils.LogError("GroupJoiner", ex);
			lock (groupJoinerLock)
			{
				groupJoinerError = ex.Message;
			}
		}
		finally
		{
			lock (groupJoinerLock)
			{
				foreach (GroupJoinerEntry entry in groupJoinerEntries)
				{
					if (entry.Status == "joining")
					{
						entry.Status = "queued";
					}
				}
				groupJoinerRunning = false;
				groupJoinerPaused = false;
				groupJoinerWaitingForConnection = false;
				groupJoinerPauseReason = "";
				groupJoinerCurrent = "";
			}
			if (groupJoinerCancellation != null)
			{
				try
				{
					groupJoinerCancellation.Dispose();
				}
				catch (Exception)
				{
				}
				groupJoinerCancellation = null;
			}
		}
	}

	private string GroupJoinerConnection()
	{
		try
		{
			WaSenderBrowser browser = Utils.waSenderBrowser;
			if (browser == null || browser.IsDisposed)
			{
				return "disconnected";
			}
			WebView2 view = Utils.GetActiveWebView(browser);
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				return "connecting";
			}
			if (webConnection == "connected")
			{
				return "connected";
			}
			return webConnection == "qr" ? "qr" : "connecting";
		}
		catch (Exception)
		{
			return "disconnected";
		}
	}

	private async Task<WebView2> GroupJoinerWaitForConnectionAsync(WebView2 view, CancellationToken token)
	{
		bool waiting = false;
		while (true)
		{
			token.ThrowIfCancellationRequested();
			view = GroupJoinerActiveView(view);
			if (GroupJoinerConnection() == "connected")
			{
				break;
			}
			if (!waiting)
			{
				waiting = true;
				lock (groupJoinerLock)
				{
					groupJoinerWaitingForConnection = true;
					groupJoinerPauseReason = GroupJoinerText("WhatsApp disconnected. Waiting for it to reconnect… Press Stop to end the run.", "انقطع اتصال واتساب. في انتظار إعادة الاتصال… اضغط إيقاف لإنهاء التشغيل.");
				}
			}
			await Task.Delay(2000, token);
		}
		if (waiting)
		{
			lock (groupJoinerLock)
			{
				groupJoinerWaitingForConnection = false;
				groupJoinerPauseReason = "";
			}
		}
		return view;
	}

	private static WebView2 GroupJoinerActiveView(WebView2 fallback)
	{
		try
		{
			WaSenderBrowser browser = Utils.waSenderBrowser;
			if (browser != null && !browser.IsDisposed)
			{
				WebView2 active = Utils.GetActiveWebView(browser);
				if (active != null && !active.IsDisposed && active.CoreWebView2 != null)
				{
					return active;
				}
			}
		}
		catch (Exception)
		{
		}
		return fallback;
	}

	private void ApplyGroupJoinerResult(GroupJoinerEntry entry, string status, string reason)
	{
		lock (groupJoinerLock)
		{
			entry.Status = status;
			entry.Reason = reason ?? "";
			if (status == "success")
			{
				groupJoinerSuccess++;
			}
			else if (status == "invalid")
			{
				groupJoinerInvalid++;
			}
			else
			{
				groupJoinerFailed++;
			}
			groupJoinerLog.Add(new GroupJoinerLogLine
			{
				Number = groupJoinerSuccess + groupJoinerFailed + groupJoinerInvalid,
				Link = entry.Link,
				Status = status,
				Reason = entry.Reason,
				Time = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
			});
			if (groupJoinerLog.Count > 2000)
			{
				groupJoinerLog.RemoveAt(0);
			}
		}
	}

	private async Task GroupJoinerDelayAsync(int milliseconds, CancellationToken token)
	{
		int remaining = Math.Max(0, milliseconds);
		while (remaining > 0)
		{
			token.ThrowIfCancellationRequested();
			if (groupJoinerPaused)
			{
				await Task.Delay(250, token);
				continue;
			}
			int slice = Math.Min(400, remaining);
			await Task.Delay(slice, token);
			remaining -= slice;
		}
	}

	private static bool TryGetGroupJoinCode(string link, out string code)
	{
		code = "";
		if (string.IsNullOrWhiteSpace(link))
		{
			return false;
		}
		link = link.Trim();
		if (!Uri.TryCreate(link, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			return false;
		}
		int index = link.IndexOf("chat.whatsapp.com/", StringComparison.OrdinalIgnoreCase);
		if (index < 0)
		{
			return false;
		}
		code = link.Substring(index + "chat.whatsapp.com/".Length);
		if (code.StartsWith("invite/", StringComparison.OrdinalIgnoreCase))
		{
			code = code.Substring("invite/".Length);
		}
		int cut = code.IndexOfAny(new[] { '?', '#', '&', '/', ' ' });
		if (cut >= 0)
		{
			code = code.Substring(0, cut);
		}
		code = code.Trim();
		return code.Length > 0;
	}

	private WebView2 RequireGroupJoinerView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(GroupJoinerText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(GroupJoinerText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		return view;
	}

	private object GroupJoinerSnapshot()
	{
		lock (groupJoinerLock)
		{
			int total = groupJoinerEntries.Count;
			int done = groupJoinerSuccess + groupJoinerFailed + groupJoinerInvalid;
			return new
			{
				running = groupJoinerRunning,
				paused = groupJoinerPaused || groupJoinerWaitingForConnection,
				pausedManual = groupJoinerPaused,
				waitingForConnection = groupJoinerWaitingForConnection,
				pauseReason = groupJoinerPauseReason,
				stopping = groupJoinerCancellation != null && groupJoinerCancellation.IsCancellationRequested,
				current = groupJoinerCurrent,
				error = groupJoinerError,
				total,
				done,
				success = groupJoinerSuccess,
				failed = groupJoinerFailed,
				invalid = groupJoinerInvalid,
				percent = total == 0 ? 0 : (int)Math.Round(100.0 * done / total),
				items = groupJoinerEntries.Take(1000).Select((entry, index) => new
				{
					index = index + 1,
					link = entry.Link,
					status = entry.Status,
					reason = entry.Reason
				}).ToList(),
				itemsTruncated = total > 1000,
				log = groupJoinerLog.Skip(Math.Max(0, groupJoinerLog.Count - 500)).Select(line => new
				{
					number = line.Number,
					link = line.Link,
					status = line.Status,
					reason = line.Reason,
					time = line.Time
				}).ToList(),
				logTruncated = groupJoinerLog.Count > 500
			};
		}
	}
}
