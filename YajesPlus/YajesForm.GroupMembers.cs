using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus.Contacts;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using WASender.Models;

namespace YajesPlus;

public partial class YajesForm
{
	private readonly List<WAPI_GroupModel> groupMembersGroups = new List<WAPI_GroupModel>();

	private readonly List<GroupMembersModel> groupMembersMembers = new List<GroupMembersModel>();

	private static string GroupMembersText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult GroupMembersList(JObject payload)
	{
		bool communities = string.Equals(payload.Value<string>("type"), "community", StringComparison.OrdinalIgnoreCase);
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = RequireWhatsAppView();
				if (!await WPPHelper.isWPPinjected(view))
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(500);
				}
				await GroupMembersTimeout(WPPHelper.isListReady(view), 60, GroupMembersText("WhatsApp is not ready. Open a chat and try again.", "واتساب غير جاهز. افتح محادثة ثم أعد المحاولة."));
				List<WAPI_GroupModel> groups = communities
					? await GroupMembersTimeout(WPPHelper.getMyCommunities(view), 60, GroupMembersText("Loading communities timed out.", "انتهت مهلة تحميل المجتمعات."))
					: await GroupMembersTimeout(WPPHelper.getMyGroups(view), 60, GroupMembersText("Loading groups timed out.", "انتهت مهلة تحميل المجموعات."));
				groups = groups ?? new List<WAPI_GroupModel>();
				groupMembersGroups.Clear();
				groupMembersGroups.AddRange(groups);
				return new
				{
					type = communities ? "community" : "group",
					groups = groupMembersGroups.Select(group => new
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

	private WebCommandResult GroupMembersExtract(JObject payload)
	{
		List<string> ids = payload["ids"]?.ToObject<List<string>>() ?? new List<string>();
		HashSet<string> wanted = new HashSet<string>(ids.Where(id => !string.IsNullOrWhiteSpace(id)), StringComparer.OrdinalIgnoreCase);
		List<WAPI_GroupModel> selected = groupMembersGroups.Where(group => wanted.Contains(group.GroupId)).ToList();
		if (selected.Count == 0)
		{
			throw new InvalidOperationException(GroupMembersText("Choose at least one group.", "اختر مجموعة واحدة على الأقل."));
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				WebView2 view = RequireWhatsAppView();
				List<GroupMembersModel> all = new List<GroupMembersModel>();
				List<object> errors = new List<object>();
				foreach (WAPI_GroupModel group in selected)
				{
					try
					{
						List<GroupMembersModel> members = await GroupMembersTimeout(WPPHelper.GetGroupMembers(group, view), 120, GroupMembersText("Reading this group timed out.", "انتهت مهلة قراءة هذه المجموعة."));
						if (members != null)
						{
							all.AddRange(members);
						}
					}
					catch (Exception ex)
					{
						Utils.LogError("GroupMembersExtract", ex);
						errors.Add(new
						{
							group = string.IsNullOrWhiteSpace(group.GroupName) ? group.GroupId : group.GroupName,
							message = GroupMembersText("Could not read this group's members.", "تعذر قراءة أعضاء هذه المجموعة.")
						});
					}
				}
				groupMembersMembers.Clear();
				HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (GroupMembersModel member in all)
				{
					string number = NormalizeGroupMemberNumber(member.number);
					if (string.IsNullOrWhiteSpace(number))
					{
						continue;
					}
					string key = ContactTextParser.NormalizeKey(number);
					if (key.Length == 0 || !seen.Add(key))
					{
						continue;
					}
					groupMembersMembers.Add(new GroupMembersModel
					{
						number = number,
						CountryShortCode = member.CountryShortCode
					});
				}
				return new
				{
					groups = selected.Count,
					count = groupMembersMembers.Count,
					duplicates = Math.Max(0, all.Count - groupMembersMembers.Count),
					errors = errors,
					members = groupMembersMembers.Take(200).Select(member => new
					{
						number = member.number,
						country = member.CountryShortCode
					}).ToList()
				};
			}
		};
	}

	private WebCommandResult GroupMembersSave(JObject payload)
	{
		if (groupMembersMembers.Count == 0)
		{
			throw new InvalidOperationException(GroupMembersText("Extract the members first.", "استخرج الأعضاء أولًا."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = GroupMembersText("Save group members", "حفظ أعضاء المجموعة"),
				Filter = GroupMembersText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "GroupMembers.xlsx",
				DefaultExt = "xlsx",
				AddExtension = true,
				OverwritePrompt = true
			});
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
		ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Members");
			sheet.Cells[1, 1].Value = Strings.Number;
			sheet.Cells[1, 2].Value = Strings.CountryShortCode;
			for (int index = 0; index < groupMembersMembers.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = groupMembersMembers[index].number;
				sheet.Cells[index + 2, 2].Value = groupMembersMembers[index].CountryShortCode;
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult
		{
			Data = new
			{
				path = path,
				exported = groupMembersMembers.Count
			}
		};
	}

	private WebView2 RequireWhatsAppView()
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(GroupMembersText("Open WhatsApp first, then keep it connected.", "افتح واتساب أولًا واتركه متصلًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(GroupMembersText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		if (webConnection != "connected")
		{
			throw new InvalidOperationException(GroupMembersText("Connect WhatsApp before loading groups.", "اربط واتساب قبل تحميل المجموعات."));
		}
		return view;
	}

	private static async Task<T> GroupMembersTimeout<T>(Task<T> task, int seconds, string message)
	{
		Task completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
		if (completed != task)
		{
			throw new TimeoutException(message);
		}
		return await task;
	}

	internal static string NormalizeGroupMemberNumber(string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return number;
		}
		number = number.Trim();
		int at = number.IndexOf('@');
		if (at >= 0)
		{
			if (!number.EndsWith("@c.us", StringComparison.OrdinalIgnoreCase))
			{
				if (number.EndsWith("@uid", StringComparison.OrdinalIgnoreCase))
				{
					return number.Replace("@uid", "@lid");
				}
				return number;
			}
			number = number.Substring(0, at);
		}
		string digits = new string(number.Where(char.IsDigit).ToArray());
		if (digits.Length >= 14 && YajesPlus.Contacts.WaJid.LooksLikeLidDigits(digits))
		{
			// 1.0.27: same rule as everywhere else (WaJid): 14-15 digits no numbering plan uses are a linked id.
			return digits + "@lid";
		}
		return string.IsNullOrEmpty(digits) ? number : digits;
	}
}
