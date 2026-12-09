using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;

namespace HelloWhats;

public partial class WaSenderForm
{
	private sealed class GroupLinksEntry
	{
		public string Link = "";

		public string Text = "";

		public string PageUrl = "";

		public string PageTitle = "";
	}

	private static readonly bool groupLinksRegistered = RegisterToolCommands("group-links.", (form, type, payload) => form.ExecuteGroupLinksCommand(type, payload));

	private readonly object groupLinksLock = new object();

	private readonly List<GroupLinksEntry> groupLinksEntries = new List<GroupLinksEntry>();

	private bool groupLinksRunning;

	private bool groupLinksStopRequested;

	private string groupLinksStatus = "idle";

	private string groupLinksQuery = "";

	private string groupLinksPageUrl = "";

	private string groupLinksPageTitle = "";

	private string groupLinksError = "";

	private string groupLinksTarget = "";

	private static string GroupLinksText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteGroupLinksCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "group-links.state":
			return new WebCommandResult { Data = new { state = GroupLinksSnapshot() } };
		case "group-links.search":
			return SearchGroupLinks(payload);
		case "group-links.stop":
			return StopGroupLinks();
		case "group-links.export":
			return ExportGroupLinks(payload);
		case "group-links.clear":
			return ClearGroupLinks();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult SearchGroupLinks(JObject payload)
	{
		string query = (payload.Value<string>("query") ?? "").Trim();
		if (query.Length == 0)
		{
			throw new InvalidOperationException(GroupLinksText("Enter a keyword or page URL first.", "أدخل كلمة مفتاحية أو رابط صفحة أولًا."));
		}
		if (groupJoinerRunning)
		{
			throw new InvalidOperationException(GroupLinksText("A group join is running. Stop it before browsing away from WhatsApp.", "هناك عملية انضمام للمجموعات قيد التشغيل. أوقفها قبل الانتقال بعيدًا عن واتساب."));
		}
		lock (groupLinksLock)
		{
			if (groupLinksRunning)
			{
				throw new InvalidOperationException(GroupLinksText("A search is already running.", "هناك بحث قيد التشغيل بالفعل."));
			}
			groupLinksRunning = true;
			groupLinksStopRequested = false;
			groupLinksStatus = "running";
			groupLinksQuery = query;
			groupLinksError = "";
			groupLinksTarget = GroupLinksTargetUrl(query);
			groupLinksPageUrl = groupLinksTarget;
			groupLinksPageTitle = "";
		}
		return new WebCommandResult
		{
			Async = async delegate
			{
				try
				{
					return await RunGroupLinksSearchAsync();
				}
				finally
				{
					lock (groupLinksLock)
					{
						groupLinksRunning = false;
						groupLinksStopRequested = false;
					}
				}
			}
		};
	}

	private async Task<object> RunGroupLinksSearchAsync()
	{
		WebView2 view = RequireGroupLinksView();
		string originalUrl = "";
		try
		{
			originalUrl = view.Source == null ? "" : view.Source.ToString();
		}
		catch (Exception)
		{
		}
		try
		{
			view.CoreWebView2.Navigate(groupLinksTarget);
			await WaitForGroupLinksAsync(view, 60000);
			if (GroupLinksStopRequested())
			{
				lock (groupLinksLock)
				{
					groupLinksStatus = "stopped";
				}
				return GroupLinksSnapshot();
			}
			JObject page = await ReadGroupLinksPageAsync(view);
			int found = ApplyGroupLinksPage(page);
			lock (groupLinksLock)
			{
				groupLinksStatus = found > 0 ? "done" : "empty";
			}
			return GroupLinksSnapshot();
		}
		catch (Exception ex)
		{
			lock (groupLinksLock)
			{
				groupLinksStatus = "failed";
				groupLinksError = ex.Message;
			}
			throw;
		}
		finally
		{
			try
			{
				if (view.CoreWebView2 != null && originalUrl.IndexOf("whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					view.CoreWebView2.Navigate("https://web.whatsapp.com/");
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private static string GroupLinksTargetUrl(string query)
	{
		if (query.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || query.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return query;
		}
		return "https://www.google.com/search?q=" + Uri.EscapeDataString(query);
	}

	private async Task WaitForGroupLinksAsync(WebView2 view, int timeoutMs)
	{
		DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		bool ready = false;
		while (DateTime.UtcNow < deadline)
		{
			if (GroupLinksStopRequested())
			{
				return;
			}
			try
			{
				string raw = await view.ExecuteScriptAsync("document.readyState");
				string documentState = "";
				try
				{
					documentState = JsonConvert.DeserializeObject<string>(raw) ?? "";
				}
				catch (Exception)
				{
					documentState = (raw ?? "").Trim('"');
				}
				if (documentState == "interactive" || documentState == "complete")
				{
					ready = true;
					break;
				}
			}
			catch (Exception)
			{
			}
			await Task.Delay(400);
		}
		if (!ready)
		{
			if (GroupLinksStopRequested())
			{
				return;
			}
			throw new TimeoutException(GroupLinksText("The page did not finish loading. Try again or use a simpler page.", "لم تنتهِ الصفحة من التحميل. أعد المحاولة أو استخدم صفحة أبسط."));
		}
		for (int index = 0; index < 6; index++)
		{
			if (GroupLinksStopRequested())
			{
				return;
			}
			await Task.Delay(250);
		}
	}

	private async Task<JObject> ReadGroupLinksPageAsync(WebView2 view)
	{
		string script = "(function(){var out=[];var nodes=document.querySelectorAll('a[href]');for(var i=0;i<nodes.length;i++){var a=nodes[i];out.push({href:a.href||a.getAttribute('href')||'',text:(a.textContent||'').replace(/\\s+/g,' ').trim()});}return JSON.stringify({url:location.href,title:document.title,links:out});})()";
		string raw = await view.ExecuteScriptAsync(script);
		string json = "";
		try
		{
			json = JsonConvert.DeserializeObject<string>(raw) ?? "";
		}
		catch (Exception)
		{
			json = raw ?? "";
		}
		if (string.IsNullOrWhiteSpace(json) || json == "null")
		{
			return new JObject();
		}
		return JObject.Parse(json);
	}

	private int ApplyGroupLinksPage(JObject page)
	{
		string pageUrl = page.Value<string>("url") ?? "";
		string pageTitle = page.Value<string>("title") ?? "";
		List<GroupLinksEntry> found = new List<GroupLinksEntry>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		JArray links = page["links"] as JArray ?? new JArray();
		foreach (JToken token in links)
		{
			string href = ResolveGroupLinkHref(token.Value<string>("href") ?? "");
			string canonical = CanonicalGroupLink(href);
			if (canonical.Length == 0 || !seen.Add(canonical))
			{
				continue;
			}
			found.Add(new GroupLinksEntry
			{
				Link = canonical,
				Text = (token.Value<string>("text") ?? "").Trim(),
				PageUrl = pageUrl,
				PageTitle = pageTitle
			});
		}
		lock (groupLinksLock)
		{
			groupLinksEntries.Clear();
			groupLinksEntries.AddRange(found);
			groupLinksPageUrl = pageUrl;
			groupLinksPageTitle = pageTitle;
		}
		return found.Count;
	}

	private static string ResolveGroupLinkHref(string href)
	{
		if (string.IsNullOrWhiteSpace(href))
		{
			return "";
		}
		href = href.Trim();
		try
		{
			if (Uri.TryCreate(href, UriKind.Absolute, out Uri uri))
			{
				string host = uri.Host ?? "";
				bool redirect = host.IndexOf("google.", StringComparison.OrdinalIgnoreCase) >= 0
					|| host.IndexOf("bing.com", StringComparison.OrdinalIgnoreCase) >= 0
					|| host.IndexOf("duckduckgo", StringComparison.OrdinalIgnoreCase) >= 0
					|| host.IndexOf("yahoo.", StringComparison.OrdinalIgnoreCase) >= 0;
				if (redirect && uri.Query.Length > 1)
				{
					foreach (string pair in uri.Query.TrimStart('?').Split('&'))
					{
						int equals = pair.IndexOf('=');
						if (equals <= 0)
						{
							continue;
						}
						string key = pair.Substring(0, equals);
						if (key == "q" || key == "url" || key == "uddg" || key == "u")
						{
							string value = Uri.UnescapeDataString(pair.Substring(equals + 1));
							if (value.IndexOf("chat.whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0)
							{
								return value;
							}
						}
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return href;
	}

	private static string CanonicalGroupLink(string href)
	{
		if (string.IsNullOrWhiteSpace(href))
		{
			return "";
		}
		int index = href.IndexOf("chat.whatsapp.com/", StringComparison.OrdinalIgnoreCase);
		if (index < 0)
		{
			return "";
		}
		string rest = href.Substring(index + "chat.whatsapp.com/".Length);
		if (rest.StartsWith("invite/", StringComparison.OrdinalIgnoreCase))
		{
			rest = rest.Substring("invite/".Length);
		}
		int cut = rest.IndexOfAny(new[] { '?', '#', '&', '/', '"', '\'', ' ', '\t', '\r', '\n' });
		if (cut >= 0)
		{
			rest = rest.Substring(0, cut);
		}
		rest = rest.Trim();
		if (rest.Length == 0)
		{
			return "";
		}
		return "https://chat.whatsapp.com/" + rest;
	}

	private WebCommandResult StopGroupLinks()
	{
		lock (groupLinksLock)
		{
			if (groupLinksRunning)
			{
				groupLinksStopRequested = true;
				groupLinksStatus = "stopping";
			}
		}
		return new WebCommandResult { Data = new { state = GroupLinksSnapshot() } };
	}

	private WebCommandResult ExportGroupLinks(JObject payload)
	{
		List<GroupLinksEntry> entries;
		string query;
		lock (groupLinksLock)
		{
			entries = groupLinksEntries.ToList();
			query = groupLinksQuery;
		}
		if (entries.Count == 0)
		{
			throw new InvalidOperationException(GroupLinksText("Search the web and collect some links before exporting.", "ابحث في الويب واجمع بعض الروابط قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = GroupLinksText("Save group links", "حفظ روابط المجموعات"),
				Filter = GroupLinksText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "GroupLinks.xlsx",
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
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Group Links");
			sheet.Cells[1, 1].Value = "#";
			sheet.Cells[1, 2].Value = GroupLinksText("Group link", "رابط المجموعة");
			sheet.Cells[1, 3].Value = GroupLinksText("Link text", "نص الرابط");
			sheet.Cells[1, 4].Value = GroupLinksText("Found on", "وُجد في");
			sheet.Cells[1, 5].Value = GroupLinksText("Page title", "عنوان الصفحة");
			sheet.Cells[1, 6].Value = GroupLinksText("Keyword", "الكلمة المفتاحية");
			for (int index = 0; index < entries.Count; index++)
			{
				GroupLinksEntry entry = entries[index];
				sheet.Cells[index + 2, 1].Value = index + 1;
				sheet.Cells[index + 2, 2].Value = entry.Link;
				sheet.Cells[index + 2, 3].Value = entry.Text;
				sheet.Cells[index + 2, 4].Value = entry.PageUrl;
				sheet.Cells[index + 2, 5].Value = entry.PageTitle;
				sheet.Cells[index + 2, 6].Value = query;
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path, exported = entries.Count } };
	}

	private WebCommandResult ClearGroupLinks()
	{
		lock (groupLinksLock)
		{
			if (groupLinksRunning)
			{
				throw new InvalidOperationException(GroupLinksText("Stop the search before clearing the results.", "أوقف البحث قبل مسح النتائج."));
			}
			groupLinksEntries.Clear();
			groupLinksStatus = "idle";
			groupLinksQuery = "";
			groupLinksPageUrl = "";
			groupLinksPageTitle = "";
			groupLinksError = "";
			groupLinksTarget = "";
		}
		return new WebCommandResult { Data = new { state = GroupLinksSnapshot() } };
	}

	private bool GroupLinksStopRequested()
	{
		lock (groupLinksLock)
		{
			return groupLinksStopRequested;
		}
	}

	private WebView2 RequireGroupLinksView()
	{
		WaSenderBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			throw new InvalidOperationException(GroupLinksText("Open the WhatsApp browser first.", "افتح متصفح واتساب أولًا."));
		}
		WebView2 view = Utils.GetActiveWebView(browser);
		if (view == null || view.IsDisposed || view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(GroupLinksText("The browser is still starting. Try again in a moment.", "المتصفح ما زال يبدأ. أعد المحاولة بعد لحظات."));
		}
		return view;
	}

	private object GroupLinksSnapshot()
	{
		lock (groupLinksLock)
		{
			return new
			{
				status = groupLinksStatus,
				running = groupLinksRunning,
				query = groupLinksQuery,
				pageUrl = groupLinksPageUrl,
				pageTitle = groupLinksPageTitle,
				error = groupLinksError,
				count = groupLinksEntries.Count,
				results = groupLinksEntries.Take(1000).Select(entry => new
				{
					link = entry.Link,
					text = entry.Text,
					page = entry.PageUrl,
					pageTitle = entry.PageTitle
				}).ToList()
			};
		}
	}
}
