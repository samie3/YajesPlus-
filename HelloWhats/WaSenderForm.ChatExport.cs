using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using WASender.Models;

namespace HelloWhats;

public partial class WaSenderForm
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
					List<LableModel> labels = await ChatExportTimeout(WPPHelper.getAllLabels(view), 120, ChatExportText("Loading labels timed out.", "انتهت مهلة تحميل التصنيفات."), token);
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
						? await ChatExportTimeout(WPPHelper.getAlChatsWithLabel(view, label), 120, ChatExportText("Loading chats timed out.", "انتهت مهلة تحميل المحادثات."), token)
						: await ChatExportTimeout(WPPHelper.getAllChats(view), 120, ChatExportText("Loading chats timed out.", "انتهت مهلة تحميل المحادثات."), token);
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
		if (chatExportRows.Count == 0)
		{
			throw new InvalidOperationException(ChatExportText("Collect chats before exporting.", "اجمع المحادثات قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			string suffix = chatExportLabel.Length > 0 ? "_" + Utils.sanitizeFileName(chatExportLabel) : "";
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = ChatExportText("Save the chat list as Excel", "حفظ قائمة المحادثات بصيغة Excel"),
				Filter = ChatExportText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "ChatList" + suffix + ".xlsx",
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
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Chats");
			sheet.Cells[1, 1].Value = "Number";
			sheet.Cells[1, 2].Value = "Name";
			sheet.Cells[1, 3].Value = "Labels";
			for (int index = 0; index < chatExportRows.Count; index++)
			{
				WAPI_ContactModel chat = chatExportRows[index];
				sheet.Cells[index + 2, 1].Value = chat.number;
				sheet.Cells[index + 2, 2].Value = chat.Name;
				sheet.Cells[index + 2, 3].Value = chat.Labels;
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = chatExportRows.Count, label = chatExportLabel } };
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
				number = chat.number,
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
		if (webConnection != "connected" && !chatExportReady)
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
			await Task.Delay(1000);
		}
		token.ThrowIfCancellationRequested();
		chatExportStage = "waiting";
		await ChatExportTimeout(WPPHelper.isListReady(view), 60, ChatExportText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."), token);
		token.ThrowIfCancellationRequested();
		return view;
	}

	private async Task<WebView2> ChatExportWaitView(CancellationToken token)
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(ChatExportText("Open WhatsApp first from the Tools page or the header, then connect.", "افتح واتساب أولًا من صفحة الأدوات أو الشريط العلوي، ثم اتصل."));
		}
		for (int attempt = 0; attempt < 120; attempt++)
		{
			token.ThrowIfCancellationRequested();
			WebView2 view = Utils.GetActiveWebView(browser);
			if (view != null && !view.IsDisposed && view.CoreWebView2 != null)
			{
				return view;
			}
			await Task.Delay(500);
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
			await Task.Delay(1000);
		}
		throw new TimeoutException(ChatExportText("WhatsApp did not finish connecting. Scan the QR code in the WhatsApp browser, then try again.", "لم يكتمل اتصال واتساب. امسح رمز QR في متصفح واتساب ثم أعد المحاولة."));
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
}
