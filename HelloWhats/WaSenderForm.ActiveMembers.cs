using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
	private const int ActiveMembersPreviewLimit = 500;

	private static readonly bool activeMembersToolRegistered = RegisterToolCommands("active-members.", (form, type, payload) => form.ExecuteActiveMembersCommand(type, payload));

	private List<WAPI_GroupModel> activeMembersGroups = new List<WAPI_GroupModel>();

	private List<ActiveMemberModel> activeMembersResults = new List<ActiveMemberModel>();

	private WAPI_GroupModel activeMembersSelectedGroup;

	private bool activeMembersRunning;

	private bool activeMembersStopRequested;

	private string activeMembersStatus = "idle";

	private string activeMembersMessage = "";

	private DateTime activeMembersStartedAt = DateTime.MinValue;

	private string activeMembersExportedPath = "";

	private static string ActiveMembersText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteActiveMembersCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "active-members.state":
			return new WebCommandResult { Data = ActiveMembersSnapshot(!(payload.Value<bool?>("light") ?? false)) };
		case "active-members.connect":
			return ActiveMembersConnect();
		case "active-members.groups":
			return ActiveMembersLoadGroups();
		case "active-members.extract":
			return ActiveMembersExtract(payload);
		case "active-members.stop":
			return ActiveMembersStop();
		case "active-members.clear":
			return ActiveMembersClear();
		case "active-members.export":
			return ActiveMembersExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult ActiveMembersConnect()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return new WebCommandResult
			{
				Data = new { opened = true, state = ActiveMembersSnapshot(false) },
				After = delegate { OpenWebBrowser(); }
			};
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = ActiveMembersView();
				if (!await WPPHelper.isWPPinjected(view))
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(500);
				}
				bool ready = await ActiveMembersTimeout(WPPHelper.isWaInited(view), 90, ActiveMembersText("WhatsApp did not finish loading. Scan the QR code, then try again.", "لم يكتمل تحميل واتساب. امسح رمز QR ثم أعد المحاولة."));
				if (!ready)
				{
					throw new InvalidOperationException(ActiveMembersText("WhatsApp is not ready yet. Scan the QR code in the browser, then try again.", "واتساب غير جاهز بعد. امسح رمز QR في المتصفح ثم أعد المحاولة."));
				}
				if (activeMembersStatus == "idle")
				{
					activeMembersStatus = "connected";
				}
				return ActiveMembersSnapshot(false);
			}
		};
	}

	private WebCommandResult ActiveMembersLoadGroups()
	{
		return new WebCommandResult
		{
			Async = async delegate
			{
				if (activeMembersRunning)
				{
					throw new InvalidOperationException(ActiveMembersText("An extraction is already running.", "استخراج الأعضاء قيد التشغيل بالفعل."));
				}
				WebView2 view = ActiveMembersView();
				activeMembersStatus = "loading-groups";
				activeMembersMessage = ActiveMembersText("Reading your WhatsApp groups…", "جارٍ قراءة مجموعات واتساب…");
				try
				{
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(500);
					}
					await ActiveMembersTimeout(WPPHelper.isListReady(view), 90, ActiveMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."));
					List<WAPI_GroupModel> groups = await ActiveMembersTimeout(WPPHelper.getMyGroups(view), 90, ActiveMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."));
					activeMembersGroups = groups ?? new List<WAPI_GroupModel>();
					activeMembersStatus = "groups-ready";
					activeMembersMessage = "";
					return ActiveMembersSnapshot();
				}
				catch (Exception ex)
				{
					activeMembersStatus = "error";
					activeMembersMessage = ex.Message;
					throw;
				}
			}
		};
	}

	private WebCommandResult ActiveMembersExtract(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		WAPI_GroupModel group = activeMembersGroups.FirstOrDefault(item => string.Equals(item.GroupId, id, StringComparison.OrdinalIgnoreCase));
		if (group == null)
		{
			throw new InvalidOperationException(activeMembersGroups.Count == 0
				? ActiveMembersText("Load the group list first.", "حمّل قائمة المجموعات أولًا.")
				: ActiveMembersText("That group is no longer available. Reload the groups.", "هذه المجموعة لم تعد متاحة. أعد تحميل المجموعات."));
		}
		if (activeMembersRunning)
		{
			throw new InvalidOperationException(ActiveMembersText("An extraction is already running.", "استخراج الأعضاء قيد التشغيل بالفعل."));
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = ActiveMembersView();
				activeMembersRunning = true;
				activeMembersStopRequested = false;
				activeMembersSelectedGroup = group;
				activeMembersStartedAt = DateTime.Now;
				activeMembersResults = new List<ActiveMemberModel>();
				activeMembersExportedPath = "";
				activeMembersStatus = "extracting";
				activeMembersMessage = ActiveMembersText("Reading messages from the selected group…", "جارٍ قراءة الرسائل من المجموعة المحددة…");
				try
				{
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(500);
					}
					Task<List<ActiveMemberModel>> readTask = Task.Run(async () => await WPPHelper.getChatAndCount(view, group.GroupId));
					List<ActiveMemberModel> members = await ActiveMembersTimeout(readTask, 1800, ActiveMembersText("Reading this group timed out.", "انتهت مهلة قراءة هذه المجموعة."));
					if (activeMembersStopRequested)
					{
						activeMembersStatus = "stopped";
						activeMembersMessage = ActiveMembersText("Stopped. The partial result was discarded.", "تم الإيقاف. تم تجاهل النتيجة الجزئية.");
						return ActiveMembersSnapshot();
					}
					activeMembersResults = members ?? new List<ActiveMemberModel>();
					activeMembersStatus = "done";
					activeMembersMessage = "";
					return ActiveMembersSnapshot();
				}
				catch (Exception ex)
				{
					if (activeMembersStopRequested)
					{
						activeMembersStatus = "stopped";
						activeMembersMessage = ActiveMembersText("Stopped. The partial result was discarded.", "تم الإيقاف. تم تجاهل النتيجة الجزئية.");
						return ActiveMembersSnapshot();
					}
					activeMembersStatus = "error";
					activeMembersMessage = ex.Message;
					throw;
				}
				finally
				{
					activeMembersRunning = false;
				}
			}
		};
	}

	private WebCommandResult ActiveMembersStop()
	{
		if (activeMembersRunning)
		{
			activeMembersStopRequested = true;
			activeMembersStatus = "stopping";
			activeMembersMessage = ActiveMembersText("Stopping…", "جارٍ الإيقاف…");
		}
		return new WebCommandResult { Data = ActiveMembersSnapshot() };
	}

	private WebCommandResult ActiveMembersClear()
	{
		activeMembersStopRequested = activeMembersRunning;
		activeMembersGroups = new List<WAPI_GroupModel>();
		activeMembersResults = new List<ActiveMemberModel>();
		activeMembersSelectedGroup = null;
		activeMembersExportedPath = "";
		activeMembersMessage = "";
		activeMembersStatus = activeMembersRunning ? "stopping" : "idle";
		return new WebCommandResult { Data = ActiveMembersSnapshot() };
	}

	private WebCommandResult ActiveMembersExport(JObject payload)
	{
		List<ActiveMemberModel> source = activeMembersResults ?? new List<ActiveMemberModel>();
		if (source.Count == 0)
		{
			throw new InvalidOperationException(ActiveMembersText("Nothing to export yet.", "لا يوجد شيء للتصدير بعد."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = ActiveMembersText("Export active members", "تصدير الأعضاء النشطين"),
				Filter = ActiveMembersText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "Multiple_Group_Active_Members.xlsx",
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "" } };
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
		var grouped = source
			.GroupBy(member => member.number ?? "")
			.Select(group => new { number = group.Key, messages = group.Count(), reported = group.First().count })
			.OrderByDescending(row => row.reported)
			.ToList();
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Active Members");
			sheet.Cells[1, 1].Value = "Contact Name";
			sheet.Cells[1, 2].Value = "Total Messages";
			sheet.Cells[1, 1, 1, 2].Style.Font.Bold = true;
			for (int index = 0; index < grouped.Count; index++)
			{
				string number = grouped[index].number ?? "";
				sheet.Cells[index + 2, 1].Value = string.IsNullOrWhiteSpace(number) ? "" : string.Join(", ", AutomationCommon.GetNumbers(number));
				sheet.Cells[index + 2, 2].Value = grouped[index].messages;
			}
			sheet.Column(1).Width = 32;
			sheet.Column(2).Width = 16;
			package.SaveAs(new FileInfo(path));
		}
		activeMembersExportedPath = path;
		return new WebCommandResult
		{
			Data = new
			{
				path = path,
				exported = grouped.Count,
				entries = source.Count
			}
		};
	}

	private object ActiveMembersSnapshot(bool includeGroups = true)
	{
		List<ActiveMemberModel> source = activeMembersResults ?? new List<ActiveMemberModel>();
		List<object> members = new List<object>();
		int totalMembers = 0;
		bool truncated = false;
		try
		{
			var grouped = source
				.GroupBy(member => member.number ?? "")
				.Select(group => new { number = group.Key, messages = group.Count(), reported = group.First().count })
				.OrderByDescending(row => row.reported)
				.ToList();
			totalMembers = grouped.Count;
			truncated = grouped.Count > ActiveMembersPreviewLimit;
			members = grouped
				.Take(ActiveMembersPreviewLimit)
				.Select(row => (object)new { number = row.number, messages = row.messages, reported = row.reported })
				.ToList();
		}
		catch (Exception)
		{
		}
		bool connected = false;
		try
		{
			WaSenderBrowser browser = Utils.waSenderBrowser;
			connected = browser != null && !browser.IsDisposed && webConnection == "connected";
		}
		catch (Exception)
		{
		}
		WAPI_GroupModel selected = activeMembersSelectedGroup;
		List<WAPI_GroupModel> groups = activeMembersGroups;
		return new
		{
			status = activeMembersStatus,
			message = activeMembersMessage,
			busy = activeMembersRunning,
			stopRequested = activeMembersStopRequested,
			connected = connected,
			elapsedSeconds = activeMembersRunning && activeMembersStartedAt != DateTime.MinValue ? (int)Math.Max(0, (DateTime.Now - activeMembersStartedAt).TotalSeconds) : 0,
			selected = selected == null ? null : new { id = selected.GroupId, name = string.IsNullOrWhiteSpace(selected.GroupName) ? selected.GroupId : selected.GroupName },
			groups = includeGroups ? groups.Select(group => new { id = group.GroupId, name = string.IsNullOrWhiteSpace(group.GroupName) ? group.GroupId : group.GroupName, link = group.GroupLink, canSend = group.CanSend }).ToList() : null,
			totalMembers = totalMembers,
			totalEntries = source.Count,
			truncated = truncated,
			members = members,
			exportedPath = activeMembersExportedPath
		};
	}

	private WebView2 ActiveMembersView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(ActiveMembersText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(ActiveMembersText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		return view;
	}

	private static async Task<T> ActiveMembersTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}
}
