using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;

// Group Finder web tool: runs site:chat.whatsapp.com dork searches on a hidden
// WebView2 instance and exposes the deduped invite links to the WebView page
// through the group-finder.* bridge commands.
namespace YajesPlus;

public partial class YajesForm
{
	private static readonly bool toolGroupFinderRegistered = RegisterToolCommands("group-finder.", (form, type, payload) => form.ExecuteGroupFinderCommand(type, payload));

	private const int GroupFinderMaxResults = 2000;

	private const int GroupFinderMaxLog = 120;

	private const int GroupFinderMaxDorks = 100;

	// Search engines, tried in this order. When one shows a consent, captcha or
	// block page the next engine takes over after a backoff.
	private static readonly string[] GroupFinderEngines = { "google.com.sa", "google.com", "bing.com", "duckduckgo.com" };

	// Realistic desktop user agents, rotated per query and per retry so the
	// engines do not see the exact same client fingerprint every time. All are
	// Windows Chromium variants to stay consistent with the client hints that
	// WebView2 sends on this machine.
	private static readonly string[] GroupFinderUserAgents =
	{
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/129.0.0.0 Safari/537.36",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/129.0.0.0 Safari/537.36 Edg/129.0.0.0",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36 Edg/130.0.0.0",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36 OPR/114.0.0.0"
	};

	// Collects chat.whatsapp.com invite codes from the rendered result page.
	// Works for Google (/url?q=... anchors), Bing (/ck/a?...&u=a1<base64>),
	// DuckDuckGo (/l/?uddg=...) and plain anchors. Only invite codes are
	// returned; everything else is ignored.
	private const string GroupFinderExtractScript = @"
(function () {
  var seen = {};
  var out = [];
  function clean(value) {
    return String(value || '').replace(/\s+/g, ' ').trim();
  }
  function add(href, title) {
    if (!href) return;
    var text = String(href);
    try { text = decodeURIComponent(text); } catch (e) { }
    var match = text.match(/chat\.whatsapp\.com\/(?:invite\/)?([A-Za-z0-9]{8,40})/);
    if (!match) return;
    var code = match[1];
    if (seen[code]) return;
    seen[code] = true;
    out.push({ code: code, title: clean(title) });
  }
  function anchorTitle(anchor) {
    var heading = anchor.querySelector('h3, h2');
    if (heading) return heading.textContent;
    try {
      var parent = anchor.closest ? anchor.closest('h2, h3') : null;
      if (parent) return parent.textContent;
    } catch (e) { }
    return anchor.textContent;
  }
  var anchors = document.querySelectorAll('a[href]');
  for (var i = 0; i < anchors.length; i++) {
    var anchor = anchors[i];
    var href = '';
    try { href = anchor.href || ''; } catch (e) { href = ''; }
    if (!href) href = anchor.getAttribute('href') || '';
    var title = anchorTitle(anchor);
    add(href, title);
    try {
      var parsed = new URL(anchor.href, location.href);
      // Bing wraps results in /ck/a?...&u=a1<base64>.
      var wrapped = parsed.searchParams.get('u');
      if (wrapped && wrapped.indexOf('a1') === 0) {
        try {
          var b64 = wrapped.substring(2).replace(/-/g, '+').replace(/_/g, '/');
          while (b64.length % 4) b64 += '=';
          add(atob(b64), title);
        } catch (e3) { }
      }
      // DuckDuckGo wraps results in /l/?uddg=<encoded url>.
      var uddg = parsed.searchParams.get('uddg');
      if (uddg) add(uddg, title);
      // Google wraps results in /url?q=<encoded url>.
      var q = parsed.searchParams.get('q');
      if (q) add(q, title);
    } catch (e2) { }
  }
  var bodyText = document.body ? document.body.innerText : '';
  var pattern = /chat\.whatsapp\.com\/(?:invite\/)?([A-Za-z0-9]{8,40})/g;
  var found;
  while ((found = pattern.exec(bodyText)) !== null) {
    if (!seen[found[1]]) {
      seen[found[1]] = true;
      out.push({ code: found[1], title: '' });
    }
  }
  return out;
})();
";

	private sealed class GroupFinderEntry
	{
		public string Name = "";

		public string Link = "";

		public string Code = "";

		public string Source = "";
	}

	private sealed class GroupFinderLogItem
	{
		public int Index;

		public string Dork = "";

		public string Engine = "";

		public int Found;

		public int Added;

		public string Status = "ok";

		public string Message = "";

		public int RetryIn;

		public string RetryEngine = "";
	}

	private readonly List<GroupFinderEntry> groupFinderResults = new List<GroupFinderEntry>();

	private readonly HashSet<string> groupFinderCodes = new HashSet<string>(StringComparer.Ordinal);

	private readonly List<GroupFinderLogItem> groupFinderLog = new List<GroupFinderLogItem>();

	private List<string> groupFinderDorks = new List<string>();

	private string groupFinderKeyword = "";

	private string groupFinderStatus = "idle";

	private string groupFinderError = "";

	private int groupFinderDorkIndex;

	private int groupFinderEngineIndex;

	private string groupFinderEngine = "google.com.sa";

	private int groupFinderRunId;

	private bool groupFinderRunning;

	private bool groupFinderLoopActive;

	private bool groupFinderPendingDispose;

	private CancellationTokenSource groupFinderCancel;

	private BrowserForm groupFinderBrowser;

	private Panel groupFinderHost;

	private CoreWebView2Environment groupFinderEnvironment;

	private static string GroupFinderLabel(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteGroupFinderCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "group-finder.state":
			return new WebCommandResult { Data = GroupFinderSnapshot() };
		case "group-finder.search":
			return GroupFinderStart(payload);
		case "group-finder.stop":
			return GroupFinderStop();
		case "group-finder.clear":
			return GroupFinderClear();
		case "group-finder.export":
			return GroupFinderExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult GroupFinderStart(JObject payload)
	{
		if (groupFinderRunning || groupFinderLoopActive)
		{
			throw new InvalidOperationException(GroupFinderLabel("Stop the current search first.", "أوقف البحث الحالي أولًا."));
		}
		List<string> dorks = GroupFinderReadDorks(payload);
		if (dorks.Count == 0)
		{
			throw new InvalidOperationException(GroupFinderLabel("Add at least one keyword or city first.", "أضف كلمة مفتاحية واحدة على الأقل أو اختر مدينة."));
		}
		string label = (payload.Value<string>("label") ?? "").Trim();
		if (label.Length == 0)
		{
			label = dorks[0];
		}
		groupFinderKeyword = label.Length > 120 ? label.Substring(0, 120) : label;
		groupFinderResults.Clear();
		groupFinderCodes.Clear();
		groupFinderLog.Clear();
		groupFinderDorks = dorks;
		groupFinderDorkIndex = 0;
		groupFinderEngineIndex = 0;
		groupFinderEngine = GroupFinderEngines[0];
		groupFinderError = "";
		groupFinderStatus = "running";
		groupFinderRunning = true;
		groupFinderRunId++;
		groupFinderCancel = new CancellationTokenSource();
		int runId = groupFinderRunId;
		CancellationToken token = groupFinderCancel.Token;
		_ = RunGroupFinderAsync(runId, dorks, token);
		return new WebCommandResult { Data = GroupFinderSnapshot() };
	}

	private static List<string> GroupFinderReadDorks(JObject payload)
	{
		List<string> dorks = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		JArray array = payload["dorks"] as JArray;
		if (array != null)
		{
			foreach (JToken item in array)
			{
				GroupFinderAddDork(dorks, seen, item.Type == JTokenType.String ? item.Value<string>() : Convert.ToString(item));
				if (dorks.Count >= GroupFinderMaxDorks)
				{
					break;
				}
			}
		}
		else
		{
			string keyword = (payload.Value<string>("keyword") ?? "").Trim();
			if (keyword.Length > 0)
			{
				GroupFinderAddDork(dorks, seen, "site:chat.whatsapp.com \"" + keyword + "\"");
			}
		}
		return dorks;
	}

	private static void GroupFinderAddDork(List<string> dorks, HashSet<string> seen, string raw)
	{
		string dork = (raw ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
		while (dork.Contains("  "))
		{
			dork = dork.Replace("  ", " ");
		}
		if (dork.Length == 0)
		{
			return;
		}
		if (dork.Length > 200)
		{
			dork = dork.Substring(0, 200).Trim();
		}
		if (seen.Add(dork))
		{
			dorks.Add(dork);
		}
	}

	private WebCommandResult GroupFinderStop()
	{
		if (groupFinderRunning)
		{
			groupFinderStatus = "stopping";
			CancellationTokenSource cancel = groupFinderCancel;
			if (cancel != null)
			{
				try
				{
					cancel.Cancel();
				}
				catch (ObjectDisposedException)
				{
				}
				catch (Exception)
				{
				}
			}
		}
		return new WebCommandResult { Data = GroupFinderSnapshot() };
	}

	private WebCommandResult GroupFinderClear()
	{
		groupFinderRunId++;
		CancellationTokenSource cancel = groupFinderCancel;
		groupFinderCancel = null;
		if (cancel != null)
		{
			try
			{
				cancel.Cancel();
			}
			catch (Exception)
			{
			}
			try
			{
				cancel.Dispose();
			}
			catch (Exception)
			{
			}
		}
		groupFinderRunning = false;
		groupFinderStatus = "idle";
		groupFinderError = "";
		groupFinderResults.Clear();
		groupFinderCodes.Clear();
		groupFinderLog.Clear();
		groupFinderDorks = new List<string>();
		groupFinderKeyword = "";
		groupFinderDorkIndex = 0;
		groupFinderEngineIndex = 0;
		groupFinderEngine = GroupFinderEngines[0];
		if (groupFinderLoopActive)
		{
			groupFinderPendingDispose = true;
		}
		else
		{
			GroupFinderDisposeBrowser();
		}
		return new WebCommandResult { Data = GroupFinderSnapshot() };
	}

	private WebCommandResult GroupFinderExport(JObject payload)
	{
		if (groupFinderResults.Count == 0)
		{
			throw new InvalidOperationException(GroupFinderLabel("Search for groups first.", "ابحث عن المجموعات أولًا."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = GroupFinderLabel("Save group links", "حفظ روابط المجموعات"),
				Filter = GroupFinderLabel("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = GroupFinderExcelName(groupFinderKeyword),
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
		List<GroupFinderEntry> rows = groupFinderResults;
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Sheet1");
			sheet.Cells[1, 1].Value = Strings.GroupName;
			sheet.Cells[1, 2].Value = Strings.Link;
			for (int index = 0; index < rows.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = rows[index].Name;
				sheet.Cells[index + 2, 2].Value = rows[index].Link;
			}
			sheet.Column(1).AutoFit();
			sheet.Column(2).AutoFit();
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path, exported = rows.Count } };
	}

	private static string GroupFinderExcelName(string keyword)
	{
		string name = string.IsNullOrWhiteSpace(keyword) ? "GroupFinder" : keyword.Trim();
		foreach (char invalid in Path.GetInvalidFileNameChars())
		{
			name = name.Replace(invalid, '_');
		}
		if (name.Length > 80)
		{
			name = name.Substring(0, 80);
		}
		return name + "_Group_Links.xlsx";
	}

	private async Task RunGroupFinderAsync(int runId, List<string> dorks, CancellationToken token)
	{
		groupFinderLoopActive = true;
		Random random = new Random();
		try
		{
			WebView2 view = await EnsureGroupFinderBrowserAsync();
			for (int index = 0; index < dorks.Count; index++)
			{
				token.ThrowIfCancellationRequested();
				if (runId != groupFinderRunId)
				{
					return;
				}
				groupFinderDorkIndex = index + 1;
				GroupFinderApplyUserAgent(view, random);
				GroupFinderLogItem entry = new GroupFinderLogItem
				{
					Index = index + 1,
					Dork = dorks[index],
					Engine = groupFinderEngine
				};
				groupFinderLog.Add(entry);
				if (groupFinderLog.Count > GroupFinderMaxLog)
				{
					groupFinderLog.RemoveAt(0);
				}
				bool blocked = await GroupFinderRunDorkAsync(view, entry, runId, token);
				// Blocked or consent pages are retried on the next engine with a
				// 5s then 15s backoff, up to three retries per query.
				for (int retry = 1; blocked && retry <= 3; retry++)
				{
					token.ThrowIfCancellationRequested();
					if (runId != groupFinderRunId)
					{
						return;
					}
					int seconds = retry == 1 ? 5 : 15;
					string nextEngine = GroupFinderEngines[(groupFinderEngineIndex + 1) % GroupFinderEngines.Length];
					entry.Status = "retrying";
					entry.RetryIn = seconds;
					entry.RetryEngine = nextEngine;
					entry.Message = GroupFinderLabel(
						"Blocked on " + GroupFinderEngineName(entry.Engine) + ". Retrying in " + seconds + "s with " + GroupFinderEngineName(nextEngine) + ".",
						"تم الحجب على " + GroupFinderEngineName(entry.Engine) + ". إعادة المحاولة خلال " + seconds + " ثانية باستخدام " + GroupFinderEngineName(nextEngine) + ".");
					await Task.Delay(seconds * 1000, token);
					if (runId != groupFinderRunId)
					{
						return;
					}
					groupFinderEngineIndex = (groupFinderEngineIndex + 1) % GroupFinderEngines.Length;
					groupFinderEngine = GroupFinderEngines[groupFinderEngineIndex];
					entry.Engine = groupFinderEngine;
					await GroupFinderResetSessionAsync(view, token);
					GroupFinderApplyUserAgent(view, random);
					blocked = await GroupFinderRunDorkAsync(view, entry, runId, token);
					if (!blocked && entry.Status != "error")
					{
						entry.Status = "switched";
						entry.RetryIn = 0;
						entry.RetryEngine = "";
						entry.Message = GroupFinderLabel("Switched to " + GroupFinderEngineName(entry.Engine) + ".", "تم التبديل إلى " + GroupFinderEngineName(entry.Engine) + ".");
					}
				}
				if (blocked)
				{
					entry.Status = "blocked";
					if (runId == groupFinderRunId)
					{
						groupFinderStatus = "blocked";
						groupFinderError = GroupFinderLabel("Every search engine blocked the search. Wait a few minutes and try again.", "حجبت جميع محركات البحث البحث. انتظر بضع دقائق ثم أعد المحاولة.");
					}
					return;
				}
				if (runId != groupFinderRunId)
				{
					return;
				}
				int delay = random.Next(1600, 3400);
				await Task.Delay(delay, token);
			}
			if (runId == groupFinderRunId)
			{
				groupFinderStatus = "finished";
			}
		}
		catch (OperationCanceledException)
		{
			if (runId == groupFinderRunId)
			{
				groupFinderStatus = "stopped";
			}
		}
		catch (Exception ex)
		{
			if (runId == groupFinderRunId)
			{
				groupFinderStatus = "error";
				groupFinderError = ex.Message;
			}
			Utils.LogError("GroupFinder", ex);
		}
		finally
		{
			groupFinderLoopActive = false;
			if (runId == groupFinderRunId)
			{
				groupFinderRunning = false;
				if (groupFinderStatus == "running" || groupFinderStatus == "stopping")
				{
					groupFinderStatus = "stopped";
				}
				CancellationTokenSource cancel = groupFinderCancel;
				groupFinderCancel = null;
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
			if (groupFinderPendingDispose)
			{
				groupFinderPendingDispose = false;
				GroupFinderDisposeBrowser();
			}
			else if (!groupFinderRunning && groupFinderBrowser != null && !groupFinderBrowser.IsDisposed)
			{
				// 1.0.19: no search running, so the off-screen browser sleeps until the next one.
				_ = global::YajesPlus.UI.ToolBrowserIdle.ParkAsync(groupFinderBrowser.webView2Configured);
			}
		}
	}

	// One search attempt on the engine stored in the entry. Returns true when a
	// consent, captcha or block page was detected so the caller can retry.
	private async Task<bool> GroupFinderRunDorkAsync(WebView2 view, GroupFinderLogItem entry, int runId, CancellationToken token)
	{
		string url = GroupFinderSearchUrl(entry.Engine, entry.Dork);
		if (!await GroupFinderNavigateAsync(view, url, token))
		{
			entry.Status = "error";
			entry.Message = GroupFinderLabel("The search page could not be loaded.", "تعذر تحميل صفحة البحث.");
			return false;
		}
		await GroupFinderWaitReadyAsync(view, token);
		if (entry.Engine == "duckduckgo.com")
		{
			// DuckDuckGo renders its result list after the document is ready.
			await Task.Delay(800, token);
		}
		if (runId != groupFinderRunId)
		{
			return false;
		}
		string source = "";
		try
		{
			CoreWebView2 core = view.CoreWebView2;
			if (core != null)
			{
				source = core.Source ?? "";
			}
		}
		catch (Exception)
		{
		}
		if (GroupFinderUrlLooksBlocked(source))
		{
			entry.Status = "blocked";
			entry.Message = GroupFinderLabel("The search engine asked for a human check.", "طلب محرك البحث تحققًا بشريًا.");
			return true;
		}
		JArray items = await GroupFinderExtractAsync(view, token);
		if (runId != groupFinderRunId)
		{
			return false;
		}
		int found = 0;
		int added = 0;
		foreach (JToken item in items)
		{
			JObject itemObject = item as JObject;
			if (itemObject == null)
			{
				continue;
			}
			string code = GroupFinderNormalizeCode(itemObject.Value<string>("code"));
			if (code.Length == 0)
			{
				continue;
			}
			found++;
			if (!groupFinderCodes.Add(code))
			{
				continue;
			}
			string name = GroupFinderCleanTitle(itemObject.Value<string>("title"));
			if (name.Length == 0)
			{
				name = GroupFinderLabel("WhatsApp Group", "مجموعة واتساب");
			}
			groupFinderResults.Add(new GroupFinderEntry
			{
				Name = name,
				Link = "https://chat.whatsapp.com/" + code,
				Code = code,
				Source = entry.Dork
			});
			added++;
		}
		entry.Found = found;
		entry.Added += added;
		if (found > 0)
		{
			entry.Status = "ok";
			entry.Message = "";
			return false;
		}
		string html = await GroupFinderGetHtmlAsync(view, token);
		if (GroupFinderLooksBlocked(html))
		{
			entry.Status = "blocked";
			entry.Message = GroupFinderLabel("The search engine asked for a human check.", "طلب محرك البحث تحققًا بشريًا.");
			return true;
		}
		entry.Status = "ok";
		entry.Message = GroupFinderLabel("No results on this page.", "لا نتائج في هذه الصفحة.");
		return false;
	}

	private static string GroupFinderSearchUrl(string engine, string dork)
	{
		string query = Uri.EscapeDataString(dork ?? "");
		string language = Strings.IsRTL() ? "ar" : "en";
		switch (engine)
		{
		case "google.com.sa":
			return "https://www.google.com.sa/search?q=" + query + "&num=20&filter=0&hl=" + language + "&gl=sa";
		case "google.com":
			return "https://www.google.com/search?q=" + query + "&num=20&filter=0&hl=" + language;
		case "bing.com":
			return "https://www.bing.com/search?q=" + query + "&count=30&setlang=" + language;
		case "duckduckgo.com":
			return "https://duckduckgo.com/?q=" + query + "&kl=" + (Strings.IsRTL() ? "xa-ar" : "us-en") + "&ia=web";
		default:
			return "https://www.google.com/search?q=" + query + "&num=20&filter=0&hl=" + language;
		}
	}

	private static string GroupFinderEngineName(string engine)
	{
		switch (engine)
		{
		case "google.com.sa":
			return "Google SA";
		case "google.com":
			return "Google";
		case "bing.com":
			return "Bing";
		case "duckduckgo.com":
			return "DuckDuckGo";
		default:
			return string.IsNullOrEmpty(engine) ? "Google SA" : engine;
		}
	}

	private static bool GroupFinderUrlLooksBlocked(string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return false;
		}
		try
		{
			Uri uri = new Uri(url);
			string host = uri.Host.ToLowerInvariant();
			string path = uri.AbsolutePath.ToLowerInvariant();
			// Query text is ignored so a dork that mentions a captcha never
			// looks like a block page by itself.
			return host.Contains("consent.google.")
				|| path.Contains("/sorry/")
				|| path.Contains("captcha");
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void GroupFinderApplyUserAgent(WebView2 view, Random random)
	{
		if (view == null || random == null)
		{
			return;
		}
		CoreWebView2 core = view.CoreWebView2;
		if (core == null)
		{
			return;
		}
		try
		{
			core.Settings.UserAgent = GroupFinderUserAgents[random.Next(GroupFinderUserAgents.Length)];
		}
		catch (Exception)
		{
		}
	}

	// The GroupFinder WebView2 has its own profile, so wiping cookies and the
	// cache here never touches the WhatsApp session.
	private static async Task GroupFinderResetSessionAsync(WebView2 view, CancellationToken token)
	{
		if (view == null)
		{
			return;
		}
		CoreWebView2 core = view.CoreWebView2;
		if (core == null)
		{
			return;
		}
		try
		{
			core.Stop();
		}
		catch (Exception)
		{
		}
		try
		{
			core.CookieManager.DeleteAllCookies();
		}
		catch (Exception)
		{
		}
		try
		{
			Task clear = core.Profile.ClearBrowsingDataAsync(
				CoreWebView2BrowsingDataKinds.DiskCache |
				CoreWebView2BrowsingDataKinds.CacheStorage |
				CoreWebView2BrowsingDataKinds.ServiceWorkers);
			Task completed = await Task.WhenAny(clear, Task.Delay(TimeSpan.FromSeconds(20), token));
			token.ThrowIfCancellationRequested();
			if (completed == clear)
			{
				await clear;
			}
			else
			{
				_ = clear.ContinueWith(t => { _ = t.Exception; }, TaskScheduler.Default);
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

	private static string GroupFinderNormalizeCode(string raw)
	{
		string code = (raw ?? "").Trim();
		int cut = code.IndexOfAny(new[] { '?', '#', '/', '&', ' ' });
		if (cut >= 0)
		{
			code = code.Substring(0, cut);
		}
		if (code.Length < 8 || code.Length > 40)
		{
			return "";
		}
		foreach (char ch in code)
		{
			if (!((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')))
			{
				return "";
			}
		}
		switch (code.ToLowerInvariant())
		{
		case "invite":
		case "join":
		case "accept":
		case "download":
		case "abuse":
		case "help":
		case "privacy":
		case "terms":
		case "legal":
		case "static":
		case "assets":
		case "login":
		case "signup":
			return "";
		}
		return code;
	}

	private static string GroupFinderCleanTitle(string raw)
	{
		string title = (raw ?? "").Replace("\u200e", "").Replace("\u200f", "").Replace("\u00a0", " ").Replace("\r", " ").Replace("\n", " ").Trim();
		while (title.Contains("  "))
		{
			title = title.Replace("  ", " ");
		}
		if (title.Length > 160)
		{
			title = title.Substring(0, 160).Trim();
		}
		string lower = title.ToLowerInvariant();
		if (lower == "whatsapp group invite" || lower == "whatsapp group" || lower == "whatsapp")
		{
			return "";
		}
		return title;
	}

	private static bool GroupFinderLooksBlocked(string html)
	{
		if (string.IsNullOrEmpty(html))
		{
			return false;
		}
		string lower = html.ToLowerInvariant();
		return lower.Contains("unusual traffic")
			|| lower.Contains("our systems have detected")
			|| lower.Contains("/sorry/")
			|| lower.Contains("before you continue")
			|| lower.Contains("consent.google.com")
			|| lower.Contains("are you a robot")
			|| lower.Contains("verify you are human")
			|| lower.Contains("challenge-platform")
			|| lower.Contains("checking your browser")
			|| lower.Contains("access denied")
			|| lower.Contains("captcha-form")
			|| lower.Contains("g-recaptcha")
			|| lower.Contains("b_captcha")
			|| lower.Contains("anomaly-modal")
			|| lower.Contains("bots use duckduckgo")
			|| lower.Contains("enable javascript and cookies to continue");
	}

	private async Task<JArray> GroupFinderExtractAsync(WebView2 view, CancellationToken token)
	{
		string raw = await GroupFinderScriptAsync(view, GroupFinderExtractScript, token);
		if (string.IsNullOrWhiteSpace(raw) || raw == "null")
		{
			return new JArray();
		}
		try
		{
			return JArray.Parse(raw);
		}
		catch (Exception)
		{
			return new JArray();
		}
	}

	private async Task<string> GroupFinderGetHtmlAsync(WebView2 view, CancellationToken token)
	{
		try
		{
			return await GroupFinderScriptAsync(view, "document.documentElement.outerHTML", token);
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static async Task<string> GroupFinderScriptAsync(WebView2 view, string script, CancellationToken token)
	{
		CoreWebView2 core = view.CoreWebView2;
		if (core == null)
		{
			return "";
		}
		Task<string> task = core.ExecuteScriptAsync(script);
		Task completed = await Task.WhenAny(task, Task.Delay(20000, token));
		token.ThrowIfCancellationRequested();
		if (completed != task)
		{
			_ = task.ContinueWith(t => { _ = t.Exception; }, TaskScheduler.Default);
			return "";
		}
		return await task;
	}

	private async Task GroupFinderWaitReadyAsync(WebView2 view, CancellationToken token)
	{
		for (int attempt = 0; attempt < 20; attempt++)
		{
			token.ThrowIfCancellationRequested();
			string ready = "";
			try
			{
				ready = await GroupFinderScriptAsync(view, "document.readyState", token);
			}
			catch (Exception)
			{
			}
			if (ready.IndexOf("complete", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				break;
			}
			await Task.Delay(400, token);
		}
		await Task.Delay(1200, token);
	}

	private static async Task<bool> GroupFinderNavigateAsync(WebView2 view, string url, CancellationToken token)
	{
		CoreWebView2 core = view.CoreWebView2;
		if (core == null)
		{
			return false;
		}
		TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		EventHandler<CoreWebView2NavigationCompletedEventArgs> handler = delegate(object sender, CoreWebView2NavigationCompletedEventArgs args)
		{
			tcs.TrySetResult(args.IsSuccess);
		};
		core.NavigationCompleted += handler;
		try
		{
			core.Navigate(url);
			Task completed = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(45), token));
			token.ThrowIfCancellationRequested();
			if (completed != tcs.Task)
			{
				return false;
			}
			return await tcs.Task;
		}
		finally
		{
			try
			{
				core.NavigationCompleted -= handler;
			}
			catch (Exception)
			{
			}
		}
	}

	private async Task<WebView2> EnsureGroupFinderBrowserAsync()
	{
		if (groupFinderBrowser != null && !groupFinderBrowser.IsDisposed)
		{
			WebView2 existing = groupFinderBrowser.webView2Configured;
			if (existing != null && !existing.IsDisposed && existing.CoreWebView2 != null)
			{
				// 1.0.19: parked (suspended) after the last search.
				global::YajesPlus.UI.ToolBrowserIdle.Wake(existing);
				return existing;
			}
		}
		string runtimeVersion = "";
		try
		{
			runtimeVersion = CoreWebView2Environment.GetAvailableBrowserVersionString() ?? "";
		}
		catch (Exception)
		{
		}
		if (string.IsNullOrEmpty(runtimeVersion))
		{
			throw new InvalidOperationException(GroupFinderLabel("Microsoft Edge WebView2 is required to run this tool.", "تتطلب هذه الأداة Microsoft Edge WebView2."));
		}
		if (groupFinderHost == null || groupFinderHost.IsDisposed)
		{
			// The host stays off-screen: the embedded browser runs without any visible window.
			groupFinderHost = new Panel
			{
				Size = new Size(1280, 900),
				Location = new Point(-4000, -4000)
			};
			Controls.Add(groupFinderHost);
		}
		if (groupFinderBrowser == null || groupFinderBrowser.IsDisposed)
		{
			groupFinderBrowser = new BrowserForm
			{
				TopLevel = false,
				FormBorderStyle = FormBorderStyle.None,
				Dock = DockStyle.Fill
			};
			groupFinderHost.Controls.Add(groupFinderBrowser);
			groupFinderBrowser.Show();
		}
		WebView2 view = groupFinderBrowser.webView2Configured;
		if (view.CoreWebView2 == null)
		{
			if (groupFinderEnvironment == null)
			{
				string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "WebView2-GroupFinder");
				Directory.CreateDirectory(userData);
				groupFinderEnvironment = await CoreWebView2Environment.CreateAsync(null, userData, null);
			}
			await view.EnsureCoreWebView2Async(groupFinderEnvironment);
		}
		if (view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(GroupFinderLabel("The embedded browser could not start. Reinstall the WebView2 runtime and try again.", "تعذر تشغيل المتصفح المضمن. أعد تثبيت WebView2 ثم حاول مجددًا."));
		}
		view.TabStop = false;
		view.CoreWebView2.Settings.AreDevToolsEnabled = false;
		view.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
		view.CoreWebView2.Settings.IsStatusBarEnabled = false;
		return view;
	}

	private void GroupFinderDisposeBrowser()
	{
		if (groupFinderBrowser != null)
		{
			try
			{
				CoreWebView2 core = groupFinderBrowser.webView2Configured?.CoreWebView2;
				if (core != null)
				{
					core.Stop();
				}
			}
			catch (Exception)
			{
			}
			try
			{
				groupFinderBrowser.Dispose();
			}
			catch (Exception)
			{
			}
			groupFinderBrowser = null;
		}
		if (groupFinderHost != null)
		{
			try
			{
				Controls.Remove(groupFinderHost);
			}
			catch (Exception)
			{
			}
			try
			{
				groupFinderHost.Dispose();
			}
			catch (Exception)
			{
			}
			groupFinderHost = null;
		}
	}

	private object GroupFinderSnapshot()
	{
		return new
		{
			running = groupFinderRunning,
			status = groupFinderStatus,
			error = groupFinderError,
			engine = groupFinderEngine,
			engineLabel = GroupFinderEngineName(groupFinderEngine),
			keyword = groupFinderKeyword,
			progress = new
			{
				index = groupFinderDorkIndex,
				total = groupFinderDorks.Count
			},
			count = groupFinderResults.Count,
			dorks = groupFinderDorks,
			log = groupFinderLog.Select(item => new
			{
				index = item.Index,
				dork = item.Dork,
				engine = item.Engine,
				found = item.Found,
				added = item.Added,
				status = item.Status,
				message = item.Message,
				retryIn = item.RetryIn,
				retryEngine = item.RetryEngine
			}).ToList(),
			rows = groupFinderResults.Take(GroupFinderMaxResults).Select(row => new
			{
				name = row.Name,
				link = row.Link
			}).ToList()
		};
	}
}
