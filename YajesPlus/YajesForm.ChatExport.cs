using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using WASender.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private static readonly bool chatExportCommandsRegistered = RegisterToolCommands("chat-export.", (form, type, payload) => form.ExecuteChatExportCommand(type, payload));

	private readonly List<WAPI_ContactModel> chatExportRows = new List<WAPI_ContactModel>();

	private readonly List<LableModel> chatExportLabels = new List<LableModel>();

	private string chatExportLabel = "";

	private bool chatExportBusy;

	private bool chatExportReady;

	private string chatExportStage = "";

	private DateTime chatExportStarted;

	private CancellationTokenSource chatExportCancel;

	private static string ChatExportText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteChatExportCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "chat-export.state":
			return new WebCommandResult { Data = ChatExportSnapshot() };
		case "chat-export.connect":
			return ChatExportConnect();
		case "chat-export.labels":
			return ChatExportLoadLabels();
		case "chat-export.chats":
			return ChatExportChats(payload);
		case "chat-export.stop":
			return ChatExportStop();
		case "chat-export.clear":
			return ChatExportClear();
		case "chat-export.export":
			return ChatExportExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult ChatExportConnect()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				ChatExportBegin("connecting");
				try
				{
					CancellationToken token = chatExportCancel.Token;
					WebView2 view = await ChatExportWaitView(token);
					chatExportStage = "waiting";
					await ChatExportWaitLogin(view, token);
					chatExportReady = true;
					chatExportStage = "connected";
				}
				catch (OperationCanceledException)
				{
					chatExportStage = "stopped";
				}
				finally
				{
					ChatExportEnd();
				}
				return ChatExportSnapshot();
			}
		};
	}

	private WebCommandResult ChatExportLoadLabels()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				ChatExportBegin("connecting");
				try
				{
					CancellationToken token = chatExportCancel.Token;
					ChatExportRequireConnected();
					WebView2 view = await ChatExportPrepare(token);
					chatExportStage = "fetching";
					List<LableModel> labels = await ChatExportFetchWithRetry(view, () => WPPHelper.getAllLabels(view), 120, ChatExportText("Loading labels timed out.", "انتهت مهلة تحميل التصنيفات."), token);
					chatExportLabels.Clear();
					if (labels != null)
					{
						chatExportLabels.AddRange(labels.Where(label => label != null && !string.IsNullOrWhiteSpace(label.name)));
					}
					chatExportReady = true;
					chatExportStage = "done";
				}
				catch (OperationCanceledException)
				{
					chatExportStage = "stopped";
				}
				finally
				{
					ChatExportEnd();
				}
				return ChatExportSnapshot();
			}
		};
	}

	private WebCommandResult ChatExportChats(JObject payload)
	{
		string label = (payload.Value<string>("label") ?? "").Trim();
		return new WebCommandResult
		{
			Async = async delegate
			{
				ChatExportBegin("connecting");
				try
				{
					CancellationToken token = chatExportCancel.Token;
					ChatExportRequireConnected();
					chatExportLabel = label;
					chatExportRows.Clear();
					WebView2 view = await ChatExportPrepare(token);
					chatExportStage = "fetching";
					List<WAPI_ContactModel> chats = label.Length > 0
						? await ChatExportFetchWithRetry(view, () => WPPHelper.getAlChatsWithLabel(view, label), 120, ChatExportText("Loading chats timed out.", "انتهت مهلة تحميل المحادثات."), token)
						: await ChatExportFetchWithRetry(view, () => WPPHelper.getAllChats(view), 120, ChatExportText("Loading chats timed out.", "انتهت مهلة تحميل المحادثات."), token);
					chatExportRows.Clear();
					if (chats != null)
					{
						chatExportRows.AddRange(chats);
					}
					token.ThrowIfCancellationRequested();
					chatExportReady = true;
					chatExportStage = "done";
				}
				catch (OperationCanceledException)
				{
					chatExportStage = "stopped";
				}
				finally
				{
					ChatExportEnd();
				}
				return ChatExportSnapshot();
			}
		};
	}

	private WebCommandResult ChatExportStop()
	{
		CancellationTokenSource cancel = chatExportCancel;
		if (cancel == null)
		{
			return new WebCommandResult { Data = new { stopping = false } };
		}
		try
		{
			cancel.Cancel();
			return new WebCommandResult { Data = new { stopping = true } };
		}
		catch (Exception)
		{
			return new WebCommandResult { Data = new { stopping = false } };
		}
	}

	private WebCommandResult ChatExportClear()
	{
		if (chatExportBusy)
		{
			throw new InvalidOperationException(ChatExportText("Stop the current extraction before clearing the table.", "أوقف الاستخراج الحالي قبل مسح الجدول."));
		}
		chatExportRows.Clear();
		chatExportLabel = "";
		chatExportStage = "";
		return new WebCommandResult { Data = ChatExportSnapshot() };
	}

	private WebCommandResult ChatExportExport(JObject payload)
	{
		if (chatExportBusy)
		{
			throw new InvalidOperationException(ChatExportText("Wait for the current extraction to finish before exporting.", "انتظر انتهاء الاستخراج الحالي قبل التصدير."));
		}
		int total = chatExportRows.Count;
		if (total == 0)
		{
			throw new InvalidOperationException(ChatExportText("Collect chats before exporting.", "اجمع المحادثات قبل التصدير."));
		}
		HashSet<int> selected = ChatExportSelectedIndexes(payload, total);
		int exportCount = selected == null ? total : selected.Count;
		if (exportCount == 0)
		{
			throw new InvalidOperationException(ChatExportText("Choose at least one row to export.", "اختر صفًا واحدًا على الأقل للتصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			string suffix = chatExportLabel.Length > 0 ? "_" + Utils.sanitizeFileName(chatExportLabel) : "";
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = ChatExportText("Save the chat list as Excel", "حفظ قائمة المحادثات بصيغة Excel"),
				Filter = ChatExportText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "ChatList" + suffix + ".xlsx",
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
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Chats");
			sheet.Cells[1, 1].Value = "Number";
			sheet.Cells[1, 2].Value = "Name";
			sheet.Cells[1, 3].Value = "Labels";
			int row = 1;
			for (int index = 0; index < chatExportRows.Count; index++)
			{
				if (selected != null && !selected.Contains(index))
				{
					continue;
				}
				WAPI_ContactModel chat = chatExportRows[index];
				row++;
				ExcelRange numberCell = sheet.Cells[row, 1];
				numberCell.Value = ChatExportNormalizeNumber(chat.number);
				numberCell.Style.Numberformat.Format = "@";
				numberCell.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
				sheet.Cells[row, 2].Value = chat.Name;
				sheet.Cells[row, 3].Value = chat.Labels;
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = exportCount, label = chatExportLabel } };
	}

	private object ChatExportSnapshot()
	{
		bool browserOpen = Utils.waSenderBrowser != null && !Utils.waSenderBrowser.IsDisposed;
		return new
		{
			connected = browserOpen && (webConnection == "connected" || chatExportReady),
			connection = webConnection,
			browserOpen = browserOpen,
			busy = chatExportBusy,
			stage = chatExportStage,
			label = chatExportLabel,
			count = chatExportRows.Count,
			elapsed = chatExportBusy ? (int)Math.Max(0.0, (DateTime.UtcNow - chatExportStarted).TotalSeconds) : 0,
			labels = chatExportLabels.Select(label => new { name = label.name, count = label.count }).ToList(),
			rows = chatExportRows.Select(chat => new
			{
				number = ChatExportNormalizeNumber(chat.number),
				rawNumber = chat.number ?? "",
				name = chat.Name,
				labels = chat.Labels
			}).ToList()
		};
	}

	private void ChatExportBegin(string stage)
	{
		if (chatExportBusy)
		{
			throw new InvalidOperationException(ChatExportText("Another extraction is already running. Wait for it to finish.", "يوجد استخراج آخر قيد التشغيل. انتظر حتى ينتهي."));
		}
		chatExportBusy = true;
		chatExportStage = stage;
		chatExportStarted = DateTime.UtcNow;
		chatExportCancel = new CancellationTokenSource();
	}

	private void ChatExportEnd()
	{
		CancellationTokenSource cancel = chatExportCancel;
		chatExportCancel = null;
		chatExportBusy = false;
		if (cancel != null)
		{
			try
			{
				cancel.Dispose();
			}
			catch (Exception)
			{
			}
		}
	}

	private void ChatExportRequireConnected()
	{
		if (webConnection != "connected" && !chatExportReady && (Utils.waSenderBrowser == null || Utils.waSenderBrowser.IsDisposed))
		{
			throw new InvalidOperationException(ChatExportText("Connect WhatsApp first, then try again.", "اربط واتساب أولًا ثم أعد المحاولة."));
		}
	}

	private async Task<WebView2> ChatExportPrepare(CancellationToken token)
	{
		WebView2 view = await ChatExportWaitView(token);
		chatExportStage = "injecting";
		if (!await WPPHelper.isWPPinjected(view))
		{
			await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
			await Task.Delay(1000, token);
		}
		token.ThrowIfCancellationRequested();
		chatExportStage = "waiting";
		await ChatExportFetchWithRetry(view, () => WPPHelper.isListReady(view), 60, ChatExportText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."), token);
		token.ThrowIfCancellationRequested();
		return view;
	}

	private async Task<WebView2> ChatExportWaitView(CancellationToken token)
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(ChatExportText("Open WhatsApp first from the Tools page or the header, then connect.", "افتح واتساب أولًا من صفحة الأدوات أو الشريط العلوي، ثم اتصل."));
		}
		for (int attempt = 0; attempt < 120; attempt++)
		{
			token.ThrowIfCancellationRequested();
			if (browser.IsDisposed)
			{
				throw new InvalidOperationException(ChatExportBrowserClosedMessage());
			}
			WebView2 view = null;
			try
			{
				view = Utils.GetActiveWebView(browser);
			}
			catch (Exception)
			{
			}
			if (view != null && !view.IsDisposed && view.CoreWebView2 != null)
			{
				return view;
			}
			await Task.Delay(500, token);
		}
		throw new TimeoutException(ChatExportText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
	}

	private async Task ChatExportWaitLogin(WebView2 view, CancellationToken token)
	{
		for (int attempt = 0; attempt < 90; attempt++)
		{
			token.ThrowIfCancellationRequested();
			if (webConnection == "connected")
			{
				return;
			}
			if (view.IsDisposed || view.CoreWebView2 == null)
			{
				throw new InvalidOperationException(ChatExportBrowserClosedMessage());
			}
			try
			{
				if (await WPPHelper.isWaInited(view))
				{
					return;
				}
			}
			catch (Exception)
			{
			}
			await Task.Delay(1000, token);
		}
#if STORE_EDITION
		throw new TimeoutException(ChatExportText("WhatsApp is not connected. Link it from your phone, then try again.", "واتساب غير متصل. اربطه من هاتفك ثم أعد المحاولة."));
#else
		throw new TimeoutException(ChatExportText("WhatsApp did not finish connecting. Scan the QR code in the WhatsApp browser, then try again.", "لم يكتمل اتصال واتساب. امسح رمز QR في متصفح واتساب ثم أعد المحاولة."));
#endif
	}

	private static async Task<T> ChatExportTimeout<T>(Task<T> task, int seconds, string message, CancellationToken token)
	{
		Task delay = Task.Delay(TimeSpan.FromSeconds(seconds), token);
		Task completed = await Task.WhenAny(task, delay);
		if (completed != task)
		{
			_ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
			token.ThrowIfCancellationRequested();
			throw new TimeoutException(message);
		}
		return await task;
	}

	private async Task<T> ChatExportFetchWithRetry<T>(WebView2 view, Func<Task<T>> fetch, int seconds, string timeoutMessage, CancellationToken token)
	{
		for (int attempt = 0; attempt < 2; attempt++)
		{
			await ChatExportWaitForConnection(view, token);
			chatExportStage = "fetching";
			try
			{
				return await ChatExportTimeout(fetch(), seconds, timeoutMessage, token);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception exception)
			{
				if (attempt == 0)
				{
					chatExportStage = "paused";
					await ChatExportWaitForConnection(view, token);
					continue;
				}
				throw new InvalidOperationException(ChatExportText("WhatsApp disconnected or stopped responding while reading. Reconnect it, then try again.", "انقطع اتصال واتساب أو توقف عن الاستجابة أثناء القراءة. أعد الاتصال ثم حاول مرة أخرى."), exception);
			}
		}
		throw new InvalidOperationException(ChatExportText("WhatsApp disconnected. Reconnect it, then try again.", "انقطع اتصال واتساب. أعد الاتصال ثم حاول مرة أخرى."));
	}

	private async Task ChatExportWaitForConnection(WebView2 view, CancellationToken token)
	{
		for (int attempt = 0; attempt < 180; attempt++)
		{
			token.ThrowIfCancellationRequested();
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				chatExportReady = false;
				throw new InvalidOperationException(ChatExportBrowserClosedMessage());
			}
			bool connected;
			try
			{
				connected = await ChatExportTimeout(WPPHelper.isWaInited(view), 15, ChatExportText("Checking WhatsApp took too long.", "استغرق التحقق من واتساب وقتًا طويلًا."), token);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception)
			{
				connected = webConnection == "connected";
			}
			if (connected)
			{
				return;
			}
			chatExportStage = "paused";
			await Task.Delay(1000, token);
		}
		chatExportReady = false;
		throw new InvalidOperationException(ChatExportText("WhatsApp stayed disconnected. Reconnect it, then try again.", "بقي واتساب غير متصل. أعد الاتصال ثم حاول مرة أخرى."));
	}

	private static string ChatExportBrowserClosedMessage()
	{
		return ChatExportText("The WhatsApp browser was closed. Open WhatsApp again, then connect.", "أُغلق متصفح واتساب. افتح واتساب مرة أخرى ثم اتصل.");
	}

	private static HashSet<int> ChatExportSelectedIndexes(JObject payload, int count)
	{
		JArray indexes = payload == null ? null : payload["indexes"] as JArray;
		if (indexes == null || indexes.Count == 0)
		{
			return null;
		}
		HashSet<int> selected = new HashSet<int>();
		foreach (JToken token in indexes)
		{
			int index;
			if (int.TryParse(Convert.ToString(token), out index) && index >= 0 && index < count)
			{
				selected.Add(index);
			}
		}
		return selected;
	}

	private static string ChatExportNormalizeNumber(string value)
	{
		string text = ChatExportStripDirectionMarks(value);
		if (text.Length == 0 || text.IndexOf('@') >= 0)
		{
			return text;
		}
		bool international = false;
		StringBuilder digits = new StringBuilder(text.Length);
		foreach (char raw in text)
		{
			char c = raw;
			if (c >= '\u0660' && c <= '\u0669')
			{
				c = (char)('0' + (c - '\u0660'));
			}
			else if (c >= '\u06F0' && c <= '\u06F9')
			{
				c = (char)('0' + (c - '\u06F0'));
			}
			if (c >= '0' && c <= '9')
			{
				digits.Append(c);
			}
			else if (c == '+')
			{
				international = true;
			}
		}
		string number = digits.ToString();
		if (number.Length == 0)
		{
			return text;
		}
		if (number.StartsWith("00", StringComparison.Ordinal))
		{
			number = number.Substring(2);
			international = true;
		}
		if (number.Length == 10 && number.StartsWith("05", StringComparison.Ordinal))
		{
			number = "966" + number.Substring(1);
			international = true;
		}
		if (number.StartsWith("9660", StringComparison.Ordinal))
		{
			number = "966" + number.Substring(4);
		}
		if (number.StartsWith("966", StringComparison.Ordinal))
		{
			international = true;
		}
		if (number.Length == 0)
		{
			return text;
		}
		if (international && number.Length >= 7 && number.Length <= 15)
		{
			return "+" + number;
		}
		return number;
	}

	private static string ChatExportStripDirectionMarks(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder clean = new StringBuilder(value.Length);
		foreach (char c in value)
		{
			if (c == '\u200E' || c == '\u200F' || c == '\u061C' || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069'))
			{
				continue;
			}
			clean.Append(c);
		}
		return clean.ToString().Trim();
	}
}
