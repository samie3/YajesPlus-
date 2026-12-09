using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
	private sealed class NumberCheckerEntry
	{
		public string Number { get; set; } = "";

		public string Status { get; set; } = "pending";

		public bool Business { get; set; }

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
					status = entry.Status,
					business = entry.Business,
					detail = entry.Detail
				})
				.ToList();
			return new
			{
				running = numberCheckerRunning,
				stopping = numberCheckerRunning && numberCheckerStopping,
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
		using (OpenFileDialog dialog = new OpenFileDialog
		{
			Title = NumberCheckerText("Import numbers from Excel", "استيراد الأرقام من Excel"),
			Filter = NumberCheckerText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
			DefaultExt = "xlsx",
			CheckFileExists = true,
			Multiselect = false,
			RestoreDirectory = true
		})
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

	private WebCommandResult NumberCheckerPaste(JObject payload)
	{
		string text = payload.Value<string>("text") ?? "";
		List<string> parts = new List<string>();
		foreach (string line in text.Split('\n'))
		{
			foreach (string piece in line.Split(','))
			{
				string value = piece.Replace("\r", "").Replace("\t", "").Replace("+", "").Replace(" ", "").Trim();
				if (value.Length > 0)
				{
					parts.Add(value);
				}
			}
		}
		int added = 0;
		foreach (string value in parts)
		{
			if (NumberCheckerAppend(value))
			{
				added++;
			}
		}
		return new WebCommandResult { Data = new { added = added, snapshot = NumberCheckerSnapshot() } };
	}

	private bool NumberCheckerAppend(string raw)
	{
		string number = (raw ?? "").Trim();
		if (number.Length == 0)
		{
			return false;
		}
		lock (numberCheckerLock)
		{
			if (numberCheckerEntries.Count >= NumberCheckerMaxEntries)
			{
				return false;
			}
			numberCheckerEntries.Add(new NumberCheckerEntry { Number = number });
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
				entry.Status = "pending";
				entry.Business = false;
				entry.Detail = "";
			}
			numberCheckerDelay = delay;
			numberCheckerLastError = "";
			numberCheckerStopping = false;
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
		}
		return new WebCommandResult { Data = NumberCheckerSnapshot() };
	}

	private WebCommandResult NumberCheckerExport(JObject payload)
	{
		List<NumberCheckerEntry> rows;
		lock (numberCheckerLock)
		{
			rows = numberCheckerEntries.Select(entry => new NumberCheckerEntry
			{
				Number = entry.Number,
				Status = entry.Status,
				Business = entry.Business,
				Detail = entry.Detail
			}).ToList();
		}
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(NumberCheckerText("Add numbers before exporting.", "أضف أرقامًا قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = NumberCheckerText("Export number checker results", "تصدير نتائج فاحص الأرقام"),
				Filter = NumberCheckerText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "NumberChecker-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".xlsx",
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
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Numbers");
			sheet.Cells[1, 1].Value = Strings.Number;
			sheet.Cells[1, 2].Value = Strings.Status;
			for (int index = 0; index < rows.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = rows[index].Number;
				sheet.Cells[index + 2, 2].Value = NumberCheckerStatusLabel(rows[index].Status);
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = rows.Count } };
	}

	private static string NumberCheckerStatusLabel(string status)
	{
		switch (status)
		{
		case "available":
			return "Available";
		case "unavailable":
			return "Not available";
		case "checking":
			return "Checking";
		case "invalid":
			return "Invalid";
		case "error":
			return "Error";
		default:
			return "Pending";
		}
	}

	private WebView2 NumberCheckerView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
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

	private async Task NumberCheckerRunAsync(WebView2 view, int delay, CancellationToken token)
	{
		string lastError = "";
		try
		{
			if (!await WPPHelper.isWPPinjected(view))
			{
				await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
				await Task.Delay(1000, token);
			}
			int consecutiveErrors = 0;
			while (!token.IsCancellationRequested)
			{
				NumberCheckerEntry entry;
				lock (numberCheckerLock)
				{
					entry = numberCheckerEntries.FirstOrDefault(item => item.Status == "pending");
					if (entry == null)
					{
						break;
					}
					entry.Status = "checking";
				}
				string number = (entry.Number ?? "").SanitizeNumber();
				if (string.IsNullOrWhiteSpace(number) || !number.Any(char.IsDigit))
				{
					lock (numberCheckerLock)
					{
						entry.Status = "invalid";
						entry.Detail = NumberCheckerText("Not a usable phone number.", "ليس رقم هاتف صالحًا للاستخدام.");
					}
					continue;
				}
				try
				{
					ContactModel contact = new ContactModel
					{
						number = number,
						sendStatusModel = new SendStatusModel { isDone = false }
					};
					List<ContactModel> batch = new List<ContactModel> { contact };
					var results = await WPPHelper.validateNumber3(batch, 0, 0, view);
					var result = results != null ? results.FirstOrDefault() : null;
					if (result == null)
					{
						lock (numberCheckerLock)
						{
							entry.Status = "error";
							entry.Detail = NumberCheckerText("No response from WhatsApp.", "لا يوجد رد من واتساب.");
						}
						consecutiveErrors++;
					}
					else
					{
						bool available = result.numberExists
							|| result.status == 999
							|| (!string.IsNullOrEmpty(result.id) && result.id.EndsWith("@g.us", StringComparison.OrdinalIgnoreCase));
						lock (numberCheckerLock)
						{
							entry.Status = available ? "available" : "unavailable";
							entry.Business = result.isBusiness;
							entry.Detail = "";
						}
						consecutiveErrors = 0;
					}
					if (consecutiveErrors >= 3)
					{
						lastError = NumberCheckerText("WhatsApp stopped responding. Open WhatsApp and try again.", "توقف واتساب عن الاستجابة. افتح واتساب وأعد المحاولة.");
						break;
					}
				}
				catch (Exception ex)
				{
					if (token.IsCancellationRequested)
					{
						break;
					}
					consecutiveErrors++;
					lock (numberCheckerLock)
					{
						entry.Status = "error";
						entry.Detail = (ex.Message ?? "").Length > 300 ? ex.Message.Substring(0, 300) : (ex.Message ?? "");
					}
					if (consecutiveErrors >= 3)
					{
						lastError = ex.Message ?? "";
						break;
					}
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
					}
				}
				numberCheckerRunning = false;
				numberCheckerStopping = false;
				numberCheckerCancel = null;
				numberCheckerLastError = lastError;
			}
		}
	}
}
