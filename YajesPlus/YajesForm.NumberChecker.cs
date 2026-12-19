using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using YajesPlus.Contacts;

namespace YajesPlus;

public partial class YajesForm
{
	private sealed class NumberCheckerEntry
	{
		public string Number { get; set; } = "";

		public string Normalized { get; set; } = "";

		public string Status { get; set; } = "pending";

		public bool Business { get; set; }

		public string Detail { get; set; } = "";
	}

	private sealed class NumberCheckerCheckResult
	{
		public bool Available { get; set; }

		public bool Business { get; set; }

		public bool Unverified { get; set; }

		public string Detail { get; set; } = "";
	}

	private const int NumberCheckerMaxEntries = 100000;

	private const int NumberCheckerMaxRows = 5000;

	private static readonly bool numberCheckerCommandsRegistered = RegisterToolCommands("number-checker.", (form, type, payload) => form.ExecuteNumberCheckerCommand(type, payload));

	private readonly object numberCheckerLock = new object();

	private readonly List<NumberCheckerEntry> numberCheckerEntries = new List<NumberCheckerEntry>();

	private CancellationTokenSource numberCheckerCancel;

	private bool numberCheckerRunning;

	private bool numberCheckerStopping;

	private bool numberCheckerPaused;

	private string numberCheckerPauseReason = "";

	private int numberCheckerDelay = 5;

	private string numberCheckerLastError = "";

	private static string NumberCheckerText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteNumberCheckerCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "number-checker.state":
			return new WebCommandResult { Data = NumberCheckerSnapshot() };
		case "number-checker.import":
			return NumberCheckerImport();
		case "number-checker.paste":
			return NumberCheckerPaste(payload);
		case "number-checker.start":
			return NumberCheckerStart(payload);
		case "number-checker.stop":
			return NumberCheckerStop();
		case "number-checker.clear":
			return NumberCheckerClear();
		case "number-checker.export":
			return NumberCheckerExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object NumberCheckerSnapshot()
	{
		lock (numberCheckerLock)
		{
			int checkedCount = 0;
			int available = 0;
			int unavailable = 0;
			foreach (NumberCheckerEntry entry in numberCheckerEntries)
			{
				switch (entry.Status)
				{
				case "available":
					checkedCount++;
					available++;
					break;
				case "unavailable":
					checkedCount++;
					unavailable++;
					break;
				case "invalid":
				case "error":
					checkedCount++;
					break;
				}
			}
			List<object> rows = numberCheckerEntries
				.Take(NumberCheckerMaxRows)
				.Select(entry => (object)new
				{
					number = entry.Number,
					normalized = string.IsNullOrEmpty(entry.Normalized) ? NumberCheckerNormalize(entry.Number) : entry.Normalized,
					status = entry.Status,
					business = entry.Business,
					detail = entry.Detail
				})
				.ToList();
			return new
			{
				running = numberCheckerRunning,
				stopping = numberCheckerRunning && numberCheckerStopping,
				paused = numberCheckerRunning && numberCheckerPaused,
				pauseReason = numberCheckerPauseReason,
				connected = webConnection == "connected",
				delay = numberCheckerDelay,
				total = numberCheckerEntries.Count,
				checkedCount = checkedCount,
				available = available,
				unavailable = unavailable,
				lastError = numberCheckerLastError,
				truncated = numberCheckerEntries.Count > NumberCheckerMaxRows,
				rows = rows
			};
		}
	}

	private WebCommandResult NumberCheckerImport()
	{
		string path;
		using (OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
		{
			Title = NumberCheckerText("Import numbers from Excel", "استيراد الأرقام من Excel"),
			Filter = NumberCheckerText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
			DefaultExt = "xlsx",
			CheckFileExists = true,
			Multiselect = false,
			RestoreDirectory = true
		}))
		{
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, added = 0, snapshot = NumberCheckerSnapshot() } };
			}
			path = dialog.FileName;
		}
		int added = NumberCheckerImportFile(path);
		return new WebCommandResult { Data = new { cancelled = false, added = added, snapshot = NumberCheckerSnapshot() } };
	}

	private int NumberCheckerImportFile(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			throw new InvalidOperationException(NumberCheckerText("Choose an Excel file first.", "اختر ملف Excel أولًا."));
		}
		if (!path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(NumberCheckerText("Only .xlsx Excel files are supported.", "تُدعم ملفات Excel بصيغة .xlsx فقط."));
		}
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		int added = 0;
		using (ExcelPackage package = new ExcelPackage(new FileInfo(path)))
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.FirstOrDefault();
			if (sheet == null || sheet.Dimension == null)
			{
				throw new InvalidOperationException(NumberCheckerText("That file has no numbers in its first sheet.", "لا يحتوي هذا الملف على أرقام في الورقة الأولى."));
			}
			for (int row = 1; row <= sheet.Dimension.Rows; row++)
			{
				object raw = sheet.Cells[row, 1].Value;
				string value;
				if (raw == null)
				{
					continue;
				}
				if (raw is double || raw is int || raw is long || raw is decimal)
				{
					value = Convert.ToDouble(raw, CultureInfo.InvariantCulture).ToString("0", CultureInfo.InvariantCulture);
				}
				else
				{
					value = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "";
				}
				value = value.Trim();
				if (value.Length == 0)
				{
					continue;
				}
				if (row == 1 && !NumberCheckerLooksNumeric(value))
				{
					continue;
				}
				if (NumberCheckerAppend(value))
				{
					added++;
				}
			}
		}
		return added;
	}

	private static bool NumberCheckerLooksNumeric(string value)
	{
		int digits = 0;
		foreach (char character in value)
		{
			if (char.IsDigit(character))
			{
				digits++;
			}
		}
		return digits >= 5;
	}

	private static string NumberCheckerDigitsOnly(string value)
	{
		StringBuilder builder = new StringBuilder((value ?? "").Length);
		foreach (char character in value ?? "")
		{
			if (character >= '0' && character <= '9')
			{
				builder.Append(character);
			}
			else if (character >= '\u0660' && character <= '\u0669')
			{
				builder.Append((char)('0' + (character - '\u0660')));
			}
			else if (character >= '\u06F0' && character <= '\u06F9')
			{
				builder.Append((char)('0' + (character - '\u06F0')));
			}
		}
		return builder.ToString();
	}

	private static string NumberCheckerNormalizeSaudiPhone(string digits)
	{
		if (string.IsNullOrEmpty(digits))
		{
			return digits;
		}
		if (digits.StartsWith("00", StringComparison.Ordinal))
		{
			digits = digits.Substring(2);
		}
		if (digits.StartsWith("966", StringComparison.Ordinal))
		{
			string rest = digits.Substring(3);
			if (rest.StartsWith("0", StringComparison.Ordinal))
			{
				rest = rest.Substring(1);
			}
			return rest.Length == 0 ? "966" : "966" + rest;
		}
		if (digits.StartsWith("05", StringComparison.Ordinal) && digits.Length == 10)
		{
			return "966" + digits.Substring(1);
		}
		if (digits.StartsWith("5", StringComparison.Ordinal) && digits.Length == 9)
		{
			return "966" + digits;
		}
		if (digits.StartsWith("01", StringComparison.Ordinal) && digits.Length == 10)
		{
			return "966" + digits.Substring(1);
		}
		return digits;
	}

	/// <summary>
	/// Cleans a number and turns Saudi local formats into international ones:
	/// 05xxxxxxxx, 5xxxxxxxx and +966/00966 forms all become 9665xxxxxxxx.
	/// A trailing @c.us, @lid, @uid or @g.us suffix is kept.
	/// </summary>
	private static string NumberCheckerNormalize(string raw)
	{
		string value = (raw ?? "").Trim();
		if (value.Length == 0)
		{
			return "";
		}
		string suffix = "";
		int at = value.LastIndexOf('@');
		if (at >= 0)
		{
			suffix = value.Substring(at).Trim().ToLowerInvariant();
			value = value.Substring(0, at);
			if (suffix == "@uid")
			{
				suffix = "@lid";
			}
		}
		string digits = NumberCheckerDigitsOnly(value);
		if (digits.Length == 0)
		{
			return (value.Trim() + suffix).Trim();
		}
		bool phoneLike = suffix.Length == 0 || suffix == "@c.us";
		string normalized = phoneLike ? NumberCheckerNormalizeSaudiPhone(digits) : digits;
		return normalized + suffix;
	}

	private static string NumberCheckerJid(string normalized)
	{
		string value = (normalized ?? "").Trim();
		if (value.Length == 0)
		{
			return "";
		}
		if (value.IndexOf('@') >= 0)
		{
			return value;
		}
		string digits = NumberCheckerDigitsOnly(value);
		if (digits.Length >= 18)
		{
			return value + "@g.us";
		}
		if (digits.Length == 15)
		{
			return value + "@lid";
		}
		return value + "@c.us";
	}

	private static string NumberCheckerShorten(string value, int max)
	{
		string text = (value ?? "").Trim();
		return text.Length > max ? text.Substring(0, max) : text;
	}

	private WebCommandResult NumberCheckerPaste(JObject payload)
	{
		ContactParseResult parsed;
		List<string> values = NumbersForTool(payload.Value<string>("text") ?? "", out parsed);
		HashSet<string> known;
		lock (numberCheckerLock)
		{
			known = new HashSet<string>(numberCheckerEntries.Select(entry => NumberCheckerNormalize(entry.Number)), StringComparer.OrdinalIgnoreCase);
		}
		int added = 0;
		int existing = 0;
		int full = 0;
		foreach (string value in values)
		{
			if (!known.Add(NumberCheckerNormalize(value)))
			{
				existing++;
			}
			else if (NumberCheckerAppend(value))
			{
				added++;
			}
			else
			{
				full++;
			}
		}
		return new WebCommandResult { Data = new { added = added, duplicates = parsed.Duplicates, existing = existing, invalid = parsed.Invalid, full = full, snapshot = NumberCheckerSnapshot() } };
	}

	private bool NumberCheckerAppend(string raw)
	{
		string number = (raw ?? "").Trim();
		if (number.Length == 0)
		{
			return false;
		}
		string normalized = NumberCheckerNormalize(number);
		if (normalized.Length == 0)
		{
			return false;
		}
		lock (numberCheckerLock)
		{
			if (numberCheckerEntries.Count >= NumberCheckerMaxEntries)
			{
				return false;
			}
			numberCheckerEntries.Add(new NumberCheckerEntry { Number = number, Normalized = normalized });
			return true;
		}
	}

	private WebCommandResult NumberCheckerStart(JObject payload)
	{
		int delay = Math.Max(0, Math.Min(300, payload.Value<int?>("delay") ?? numberCheckerDelay));
		lock (numberCheckerLock)
		{
			if (numberCheckerRunning)
			{
				throw new InvalidOperationException(NumberCheckerText("The checker is already running.", "الفاحص يعمل بالفعل."));
			}
			if (numberCheckerEntries.Count == 0)
			{
				throw new InvalidOperationException(NumberCheckerText("Add at least one number first.", "أضف رقمًا واحدًا على الأقل أولًا."));
			}
		}
		WebView2 view = NumberCheckerView();
		CancellationTokenSource cancel = new CancellationTokenSource();
		lock (numberCheckerLock)
		{
			foreach (NumberCheckerEntry entry in numberCheckerEntries)
			{
				if (string.IsNullOrEmpty(entry.Normalized))
				{
					entry.Normalized = NumberCheckerNormalize(entry.Number);
				}
				entry.Status = "pending";
				entry.Business = false;
				entry.Detail = "";
			}
			numberCheckerDelay = delay;
			numberCheckerLastError = "";
			numberCheckerStopping = false;
			numberCheckerPaused = false;
			numberCheckerPauseReason = "";
			numberCheckerCancel = cancel;
			numberCheckerRunning = true;
		}
		_ = NumberCheckerRunAsync(view, delay, cancel.Token);
		return new WebCommandResult { Data = NumberCheckerSnapshot() };
	}

	private WebCommandResult NumberCheckerStop()
	{
		lock (numberCheckerLock)
		{
			if (numberCheckerCancel != null)
			{
				numberCheckerStopping = true;
				try
				{
					numberCheckerCancel.Cancel();
				}
				catch (ObjectDisposedException)
				{
				}
			}
		}
		return new WebCommandResult { Data = NumberCheckerSnapshot() };
	}

	private WebCommandResult NumberCheckerClear()
	{
		lock (numberCheckerLock)
		{
			if (numberCheckerCancel != null)
			{
				numberCheckerStopping = true;
				try
				{
					numberCheckerCancel.Cancel();
				}
				catch (ObjectDisposedException)
				{
				}
			}
			numberCheckerEntries.Clear();
			numberCheckerLastError = "";
			numberCheckerPaused = false;
			numberCheckerPauseReason = "";
		}
		return new WebCommandResult { Data = NumberCheckerSnapshot() };
	}

	private WebCommandResult NumberCheckerExport(JObject payload)
	{
		string filter = (payload.Value<string>("filter") ?? "all").Trim().ToLowerInvariant();
		if (filter != "available" && filter != "unavailable")
		{
			filter = "all";
		}
		List<NumberCheckerEntry> all;
		lock (numberCheckerLock)
		{
			all = numberCheckerEntries.Select(entry => new NumberCheckerEntry
			{
				Number = entry.Number,
				Normalized = string.IsNullOrEmpty(entry.Normalized) ? NumberCheckerNormalize(entry.Number) : entry.Normalized,
				Status = entry.Status,
				Business = entry.Business,
				Detail = entry.Detail
			}).ToList();
		}
		if (all.Count == 0)
		{
			throw new InvalidOperationException(NumberCheckerText("Add numbers before exporting.", "أضف أرقامًا قبل التصدير."));
		}
		List<NumberCheckerEntry> rows;
		if (filter == "available")
		{
			rows = all.Where(entry => entry.Status == "available").ToList();
		}
		else if (filter == "unavailable")
		{
			rows = all.Where(entry => entry.Status == "unavailable").ToList();
		}
		else
		{
			rows = all;
		}
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(filter == "available"
				? NumberCheckerText("There are no available numbers to export yet.", "لا توجد أرقام متاحة للتصدير بعد.")
				: NumberCheckerText("There are no unavailable numbers to export yet.", "لا توجد أرقام غير متاحة للتصدير بعد."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = NumberCheckerText("Export number checker results", "تصدير نتائج فاحص الأرقام"),
				Filter = NumberCheckerText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "NumberChecker-" + (filter == "all" ? "" : filter + "-") + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".xlsx",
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
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Numbers");
			sheet.Cells[1, 1].Value = Strings.Number;
			sheet.Cells[1, 2].Value = NumberCheckerText("Normalized number", "الرقم الموحّد");
			sheet.Cells[1, 3].Value = Strings.Status;
			sheet.Cells[1, 4].Value = NumberCheckerText("Business", "نشاط تجاري");
			sheet.Cells[1, 5].Value = NumberCheckerText("Detail", "التفاصيل");
			for (int index = 0; index < rows.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = rows[index].Number;
				sheet.Cells[index + 2, 2].Value = rows[index].Normalized;
				sheet.Cells[index + 2, 3].Value = NumberCheckerStatusLabel(rows[index].Status);
				sheet.Cells[index + 2, 4].Value = rows[index].Business ? NumberCheckerText("Yes", "نعم") : NumberCheckerText("No", "لا");
				sheet.Cells[index + 2, 5].Value = rows[index].Detail;
			}
			sheet.Cells[1, 1, 1, 5].Style.Font.Bold = true;
			sheet.Cells[1, 1, rows.Count + 1, 2].Style.Numberformat.Format = "@";
			sheet.Column(1).Width = 22;
			sheet.Column(2).Width = 22;
			sheet.Column(3).Width = 14;
			sheet.Column(4).Width = 10;
			sheet.Column(5).Width = 40;
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = rows.Count, filter = filter } };
	}

	private static string NumberCheckerStatusLabel(string status)
	{
		switch (status)
		{
		case "available":
			return NumberCheckerText("Available", "متاح");
		case "unavailable":
			return NumberCheckerText("Not available", "غير متاح");
		case "checking":
			return NumberCheckerText("Checking", "جارٍ الفحص");
		case "invalid":
			return NumberCheckerText("Invalid", "غير صالح");
		case "error":
			return NumberCheckerText("Error", "خطأ");
		default:
			return NumberCheckerText("Pending", "بالانتظار");
		}
	}

	private WebView2 NumberCheckerView()
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(NumberCheckerText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(NumberCheckerText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		if (webConnection != "connected")
		{
			throw new InvalidOperationException(NumberCheckerText("Connect WhatsApp before checking numbers.", "اربط واتساب قبل فحص الأرقام."));
		}
		return view;
	}

	private async Task<string> NumberCheckerProbeConnectionAsync(WebView2 view)
	{
		try
		{
			string script = "(function(){try{" +
				"if(document.body&&document.body.contains(document.getElementById('side')))return 'connected';" +
				"if(document.querySelector('#pane-side')||document.querySelector('[data-testid=\"chat-list\"]')||document.querySelector('[aria-label=\"Chat list\"]'))return 'connected';" +
				"if(document.querySelector('canvas[aria-label*=\"Scan\"]')||document.querySelector('canvas[aria-label*=\"scan\"]')||document.querySelector('div[data-testid=\"qrcode\"]')||document.querySelector('[data-ref]'))return 'qr';" +
				"return 'connecting';}catch(e){return 'connecting';}})()";
			string raw = await view.ExecuteScriptAsync(script);
			string result = raw;
			try
			{
				result = JsonConvert.DeserializeObject<string>(raw) ?? raw;
			}
			catch (Exception)
			{
			}
			result = (result ?? "").Trim().ToLowerInvariant();
			return result == "connected" || result == "qr" ? result : "connecting";
		}
		catch (Exception)
		{
			return "connecting";
		}
	}

	private async Task<bool> NumberCheckerWaitForConnectionAsync(WebView2 view, CancellationToken token, bool verify = false)
	{
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(NumberCheckerText("The WhatsApp window is closed. Open WhatsApp and try again.", "أُغلق مربع واتساب. افتح واتساب وأعد المحاولة."));
		}
		if (verify && webConnection == "connected")
		{
			string probe = await NumberCheckerProbeConnectionAsync(view);
			if (probe != "connected")
			{
				SetWebConnection(probe);
			}
		}
		if (webConnection == "connected")
		{
			lock (numberCheckerLock)
			{
				numberCheckerPaused = false;
				numberCheckerPauseReason = "";
			}
			return true;
		}
		lock (numberCheckerLock)
		{
			numberCheckerPaused = true;
			numberCheckerPauseReason = NumberCheckerText("WhatsApp is disconnected. Waiting for it to reconnect...", "واتساب غير متصل. بانتظار إعادة الاتصال...");
		}
		int ticks = 0;
		while (!token.IsCancellationRequested)
		{
			if (view.IsDisposed || view.CoreWebView2 == null)
			{
				throw new InvalidOperationException(NumberCheckerText("The WhatsApp window is closed. Open WhatsApp and try again.", "أُغلق مربع واتساب. افتح واتساب وأعد المحاولة."));
			}
			if (webConnection == "connected")
			{
				break;
			}
			ticks++;
			if (ticks % 3 == 0)
			{
				string probe = await NumberCheckerProbeConnectionAsync(view);
				if (probe == "connected")
				{
					SetWebConnection("connected");
					break;
				}
			}
			try
			{
				await Task.Delay(1000, token);
			}
			catch (OperationCanceledException)
			{
				lock (numberCheckerLock)
				{
					numberCheckerPaused = false;
					numberCheckerPauseReason = "";
				}
				return false;
			}
		}
		lock (numberCheckerLock)
		{
			numberCheckerPaused = false;
			numberCheckerPauseReason = "";
		}
		return !token.IsCancellationRequested;
	}

	private async Task<NumberCheckerCheckResult> NumberCheckerCheckNumberAsync(WebView2 view, string number, CancellationToken token)
	{
		string jid = NumberCheckerJid(number);
		if (jid.Length == 0)
		{
			return null;
		}
		if (jid.EndsWith("@g.us", StringComparison.OrdinalIgnoreCase))
		{
			return new NumberCheckerCheckResult { Available = true, Detail = NumberCheckerText("Group link", "رابط مجموعة") };
		}
		int validation = 3;
		try
		{
			Task<int> validateTask = WPPHelper.validateNumberThreeInt(view, number);
			Task delayTask = Task.Delay(TimeSpan.FromSeconds(45), token);
			if (await Task.WhenAny(validateTask, delayTask) == validateTask)
			{
				validation = await validateTask;
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			validation = 3;
		}
		if (validation == 1)
		{
			return new NumberCheckerCheckResult { Available = true };
		}
		if (validation == 0)
		{
			return new NumberCheckerCheckResult { Available = false };
		}
		bool? chatExists = await NumberCheckerChatExistsAsync(view, number, token);
		if (chatExists.HasValue)
		{
			return new NumberCheckerCheckResult { Available = chatExists.Value };
		}
		return new NumberCheckerCheckResult
		{
			Unverified = true,
			Detail = NumberCheckerText("Could not verify - retry", "تعذر التحقق - أعد المحاولة")
		};
	}

	private async Task<bool?> NumberCheckerChatExistsAsync(WebView2 view, string number, CancellationToken token)
	{
		try
		{
			Task<bool> chatTask = WPPHelper.getChatSync(view, number);
			Task delayTask = Task.Delay(TimeSpan.FromSeconds(45), token);
			if (await Task.WhenAny(chatTask, delayTask) != chatTask)
			{
				return null;
			}
			return await chatTask;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private async Task<bool> NumberCheckerCheckEntryAsync(WebView2 view, NumberCheckerEntry entry, CancellationToken token)
	{
		string lastDetail = NumberCheckerText("No response from WhatsApp.", "لا يوجد رد من واتساب.");
		bool needInjectionCheck = false;
		for (int attempt = 1; attempt <= 2; attempt++)
		{
			if (!await NumberCheckerWaitForConnectionAsync(view, token, attempt > 1))
			{
				return false;
			}
			if (attempt > 1 && needInjectionCheck)
			{
				try
				{
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(1000, token);
					}
				}
				catch (OperationCanceledException)
				{
					return false;
				}
				catch (Exception)
				{
				}
			}
			try
			{
				NumberCheckerCheckResult result = await NumberCheckerCheckNumberAsync(view, entry.Normalized, token);
				if (result != null && !result.Unverified)
				{
					lock (numberCheckerLock)
					{
						entry.Status = result.Available ? "available" : "unavailable";
						entry.Business = result.Business;
						entry.Detail = result.Detail ?? "";
					}
					return true;
				}
				if (result != null)
				{
					lastDetail = string.IsNullOrEmpty(result.Detail)
						? NumberCheckerText("Could not verify - retry", "تعذر التحقق - أعد المحاولة")
						: result.Detail;
				}
				else
				{
					needInjectionCheck = true;
				}
			}
			catch (OperationCanceledException)
			{
				return false;
			}
			catch (Exception ex)
			{
				needInjectionCheck = true;
				lastDetail = NumberCheckerShorten(ex.Message, 300);
			}
			if (attempt < 2)
			{
				lock (numberCheckerLock)
				{
					entry.Detail = lastDetail;
				}
				try
				{
					await Task.Delay(1000, token);
				}
				catch (OperationCanceledException)
				{
					return false;
				}
			}
		}
		lock (numberCheckerLock)
		{
			entry.Status = "error";
			entry.Detail = lastDetail;
		}
		return true;
	}

	private async Task NumberCheckerRunAsync(WebView2 view, int delay, CancellationToken token)
	{
		string lastError = "";
		try
		{
			if (!await NumberCheckerWaitForConnectionAsync(view, token))
			{
				return;
			}
			try
			{
				if (!await WPPHelper.isWPPinjected(view))
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(1000, token);
				}
			}
			catch (OperationCanceledException)
			{
				return;
			}
			catch (Exception)
			{
				// The per-number retry re-injects once WhatsApp is connected again.
			}
			while (!token.IsCancellationRequested)
			{
				if (!await NumberCheckerWaitForConnectionAsync(view, token))
				{
					break;
				}
				NumberCheckerEntry entry;
				lock (numberCheckerLock)
				{
					entry = numberCheckerEntries.FirstOrDefault(item => item.Status == "pending");
					if (entry == null)
					{
						break;
					}
					if (string.IsNullOrEmpty(entry.Normalized))
					{
						entry.Normalized = NumberCheckerNormalize(entry.Number);
					}
					entry.Status = "checking";
					entry.Business = false;
					entry.Detail = "";
				}
				if (string.IsNullOrWhiteSpace(entry.Normalized) || !entry.Normalized.Any(char.IsDigit))
				{
					lock (numberCheckerLock)
					{
						entry.Status = "invalid";
						entry.Detail = NumberCheckerText("Not a usable phone number.", "ليس رقم هاتف صالحًا للاستخدام.");
					}
					continue;
				}
				if (!await NumberCheckerCheckEntryAsync(view, entry, token))
				{
					break;
				}
				if (token.IsCancellationRequested)
				{
					break;
				}
				if (delay > 0)
				{
					try
					{
						await Task.Delay(TimeSpan.FromSeconds(delay), token);
					}
					catch (OperationCanceledException)
					{
						break;
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			lastError = ex.Message ?? "";
		}
		finally
		{
			lock (numberCheckerLock)
			{
				foreach (NumberCheckerEntry entry in numberCheckerEntries)
				{
					if (entry.Status == "checking")
					{
						entry.Status = "pending";
						entry.Detail = "";
					}
				}
				numberCheckerRunning = false;
				numberCheckerStopping = false;
				numberCheckerPaused = false;
				numberCheckerPauseReason = "";
				numberCheckerCancel = null;
				numberCheckerLastError = lastError;
			}
		}
	}
}
