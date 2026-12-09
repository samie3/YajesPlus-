using System;
using System.Collections.Generic;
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
	private static readonly bool saveContactsCommandsRegistered = RegisterToolCommands("save-contacts.", (form, type, payload) => form.ExecuteSaveContactsCommand(type, payload));

	private readonly List<WAPI_ContactModel> saveContactsContactRows = new List<WAPI_ContactModel>();

	private readonly List<WAPI_GroupModel> saveContactsGroupRows = new List<WAPI_GroupModel>();

	private string saveContactsKind = "contacts";

	private bool saveContactsBusy;

	private bool saveContactsReady;

	private string saveContactsStage = "";

	private DateTime saveContactsStarted;

	private CancellationTokenSource saveContactsCancel;

	private static string SaveContactsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteSaveContactsCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "save-contacts.state":
			return new WebCommandResult { Data = SaveContactsSnapshot() };
		case "save-contacts.connect":
			return SaveContactsConnect();
		case "save-contacts.extract":
			return SaveContactsExtract(payload);
		case "save-contacts.stop":
			return SaveContactsStop();
		case "save-contacts.clear":
			return SaveContactsClear();
		case "save-contacts.export":
			return SaveContactsExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult SaveContactsConnect()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				SaveContactsBegin("connecting");
				try
				{
					CancellationToken token = saveContactsCancel.Token;
					WebView2 view = await SaveContactsWaitView(token);
					saveContactsStage = "waiting";
					await SaveContactsWaitLogin(view, token);
					saveContactsReady = true;
					saveContactsStage = "connected";
				}
				catch (OperationCanceledException)
				{
					saveContactsStage = "stopped";
				}
				finally
				{
					SaveContactsEnd();
				}
				return SaveContactsSnapshot();
			}
		};
	}

	private WebCommandResult SaveContactsExtract(JObject payload)
	{
		string kind = string.Equals(payload.Value<string>("kind"), "groups", StringComparison.OrdinalIgnoreCase) ? "groups" : "contacts";
		return new WebCommandResult
		{
			Async = async delegate
			{
				SaveContactsBegin("connecting");
				try
				{
					CancellationToken token = saveContactsCancel.Token;
					if (webConnection != "connected" && !saveContactsReady)
					{
						throw new InvalidOperationException(SaveContactsText("Connect WhatsApp first, then try again.", "اربط واتساب أولًا ثم أعد المحاولة."));
					}
					saveContactsKind = kind;
					saveContactsContactRows.Clear();
					saveContactsGroupRows.Clear();
					WebView2 view = await SaveContactsWaitView(token);
					saveContactsStage = "injecting";
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(1000);
					}
					token.ThrowIfCancellationRequested();
					saveContactsStage = "waiting";
					await SaveContactsTimeout(WPPHelper.isListReady(view), 60, SaveContactsText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."), token);
					token.ThrowIfCancellationRequested();
					saveContactsStage = "fetching";
					if (kind == "groups")
					{
						List<WAPI_GroupModel> groups = await SaveContactsTimeout(WPPHelper.getMyGroups(view), 120, SaveContactsText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."), token);
						if (groups != null && groups.Count == 0)
						{
							await Task.Delay(1000);
							groups = await SaveContactsTimeout(WPPHelper.getMyGroups(view), 120, SaveContactsText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."), token);
						}
						saveContactsGroupRows.Clear();
						if (groups != null)
						{
							saveContactsGroupRows.AddRange(groups);
						}
					}
					else
					{
						List<WAPI_ContactModel> contacts = await SaveContactsTimeout(WPPHelper.getMyContacts(view), 120, SaveContactsText("Loading contacts timed out.", "انتهت مهلة تحميل جهات الاتصال."), token);
						saveContactsContactRows.Clear();
						if (contacts != null)
						{
							saveContactsContactRows.AddRange(contacts);
						}
					}
					token.ThrowIfCancellationRequested();
					saveContactsReady = true;
					saveContactsStage = "done";
				}
				catch (OperationCanceledException)
				{
					saveContactsStage = "stopped";
				}
				finally
				{
					SaveContactsEnd();
				}
				return SaveContactsSnapshot();
			}
		};
	}

	private WebCommandResult SaveContactsStop()
	{
		CancellationTokenSource cancel = saveContactsCancel;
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

	private WebCommandResult SaveContactsClear()
	{
		if (saveContactsBusy)
		{
			throw new InvalidOperationException(SaveContactsText("Stop the current extraction before clearing the table.", "أوقف الاستخراج الحالي قبل مسح الجدول."));
		}
		saveContactsContactRows.Clear();
		saveContactsGroupRows.Clear();
		saveContactsKind = "contacts";
		saveContactsStage = "";
		return new WebCommandResult { Data = SaveContactsSnapshot() };
	}

	private WebCommandResult SaveContactsExport(JObject payload)
	{
		if (saveContactsBusy)
		{
			throw new InvalidOperationException(SaveContactsText("Wait for the current extraction to finish before exporting.", "انتظر انتهاء الاستخراج الحالي قبل التصدير."));
		}
		bool groups = saveContactsKind == "groups";
		int count = groups ? saveContactsGroupRows.Count : saveContactsContactRows.Count;
		if (count == 0)
		{
			throw new InvalidOperationException(SaveContactsText("Save contacts or groups before exporting.", "احفظ جهات الاتصال أو المجموعات قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = SaveContactsText("Save the list as Excel", "حفظ القائمة بصيغة Excel"),
				Filter = SaveContactsText("Excel workbook (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = groups ? "GroupList.xlsx" : "ContactList.xlsx",
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", exported = 0, kind = saveContactsKind } };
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
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add(groups ? "Groups" : "Contacts");
			if (groups)
			{
				sheet.Cells[1, 1].Value = "Group name";
				sheet.Cells[1, 2].Value = "Group ID";
				sheet.Cells[1, 3].Value = "Can send";
				sheet.Cells[1, 4].Value = "Group link";
				for (int index = 0; index < saveContactsGroupRows.Count; index++)
				{
					WAPI_GroupModel group = saveContactsGroupRows[index];
					sheet.Cells[index + 2, 1].Value = group.GroupName;
					sheet.Cells[index + 2, 2].Value = group.GroupId;
					sheet.Cells[index + 2, 3].Value = group.CanSend;
					sheet.Cells[index + 2, 4].Value = group.GroupLink;
				}
			}
			else
			{
				sheet.Cells[1, 1].Value = "Number";
				sheet.Cells[1, 2].Value = "Name";
				sheet.Cells[1, 3].Value = "Labels";
				sheet.Cells[1, 4].Value = "Country Short Code";
				for (int index = 0; index < saveContactsContactRows.Count; index++)
				{
					WAPI_ContactModel contact = saveContactsContactRows[index];
					sheet.Cells[index + 2, 1].Value = contact.number;
					sheet.Cells[index + 2, 2].Value = contact.Name;
					sheet.Cells[index + 2, 3].Value = contact.Labels;
					sheet.Cells[index + 2, 4].Value = contact.countryShortCode;
				}
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = count, kind = saveContactsKind } };
	}

	private object SaveContactsSnapshot()
	{
		bool groups = saveContactsKind == "groups";
		object rows;
		if (groups)
		{
			rows = saveContactsGroupRows.Select(group => new
			{
				name = group.GroupName,
				id = group.GroupId,
				canSend = group.CanSend,
				link = group.GroupLink
			}).ToList();
		}
		else
		{
			rows = saveContactsContactRows.Select(contact => new
			{
				number = contact.number,
				name = contact.Name,
				labels = contact.Labels,
				country = contact.countryShortCode
			}).ToList();
		}
		bool browserOpen = Utils.waSenderBrowser != null && !Utils.waSenderBrowser.IsDisposed;
		return new
		{
			connected = browserOpen && (webConnection == "connected" || saveContactsReady),
			connection = webConnection,
			browserOpen = browserOpen,
			busy = saveContactsBusy,
			stage = saveContactsStage,
			kind = saveContactsKind,
			count = groups ? saveContactsGroupRows.Count : saveContactsContactRows.Count,
			elapsed = saveContactsBusy ? (int)Math.Max(0.0, (DateTime.UtcNow - saveContactsStarted).TotalSeconds) : 0,
			rows = rows
		};
	}

	private void SaveContactsBegin(string stage)
	{
		if (saveContactsBusy)
		{
			throw new InvalidOperationException(SaveContactsText("Another extraction is already running. Wait for it to finish.", "يوجد استخراج آخر قيد التشغيل. انتظر حتى ينتهي."));
		}
		saveContactsBusy = true;
		saveContactsStage = stage;
		saveContactsStarted = DateTime.UtcNow;
		saveContactsCancel = new CancellationTokenSource();
	}

	private void SaveContactsEnd()
	{
		CancellationTokenSource cancel = saveContactsCancel;
		saveContactsCancel = null;
		saveContactsBusy = false;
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

	private async Task<WebView2> SaveContactsWaitView(CancellationToken token)
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(SaveContactsText("Open WhatsApp first from the Tools page or the header, then connect.", "افتح واتساب أولًا من صفحة الأدوات أو الشريط العلوي، ثم اتصل."));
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
		throw new TimeoutException(SaveContactsText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
	}

	private async Task SaveContactsWaitLogin(WebView2 view, CancellationToken token)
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
		throw new TimeoutException(SaveContactsText("WhatsApp did not finish connecting. Scan the QR code in the WhatsApp browser, then try again.", "لم يكتمل اتصال واتساب. امسح رمز QR في متصفح واتساب ثم أعد المحاولة."));
	}

	private static async Task<T> SaveContactsTimeout<T>(Task<T> task, int seconds, string message, CancellationToken token)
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
