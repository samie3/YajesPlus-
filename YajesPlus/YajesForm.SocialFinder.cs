using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;

namespace YajesPlus;

public partial class YajesForm
{
	private static readonly bool socialFinderCommandsRegistered = RegisterToolCommands("social-finder.", (form, type, payload) => form.ExecuteSocialFinderCommand(type, payload));

	private const int SocialFinderMaxPages = 100;

	private const int SocialFinderMaxPagesPerQuery = 10;

	private const int SocialFinderPageTimeoutSeconds = 75;

	private const int SocialFinderMaxWebRows = 2000;

	private const int SocialFinderMaxRetriesPerQuery = 3;

	private static readonly int[] SocialFinderBackoffSeconds = new int[] { 5, 15, 30 };

	// Same DOM extraction used by the legacy SocialMediaExtractor form, with minimal
	// Bing (li.b_algo) and DuckDuckGo (a.result__a) variants selected by host name.
	private const string SocialFinderExtractScript = @"
(function() {
    var results = [];
    var host = (location.hostname || '').toLowerCase();
    function push(title, info, link) {
        if (title && link) results.push({ title: title, info: info || '', link: link });
    }
    if (host.indexOf('bing') >= 0) {
        document.querySelectorAll('li.b_algo').forEach(function(item) {
            var linkParams = item.querySelector('h2 a') || item.querySelector('a');
            var titleParams = item.querySelector('h2') || linkParams;
            if (titleParams && linkParams) push(titleParams.innerText, item.innerText, linkParams.href);
        });
        return JSON.stringify(results);
    }
    if (host.indexOf('duckduckgo') >= 0) {
        document.querySelectorAll('a.result__a').forEach(function(linkParams) {
            var item = linkParams.closest('.result') || linkParams.closest('.result__body') || linkParams.parentElement;
            push(linkParams.innerText, item ? item.innerText : linkParams.innerText, linkParams.href);
        });
        return JSON.stringify(results);
    }
    var items = document.querySelectorAll('div.g');
    if (items.length === 0) items = document.querySelectorAll('div[data-hveid]');
    if (items.length === 0) items = document.querySelectorAll('div.Gx5Zad');
    items.forEach(function(item) {
        var titleParams = item.querySelector('h3');
        var linkParams = item.querySelector('a');
        if (titleParams && linkParams) push(titleParams.innerText, item.innerText, linkParams.href);
    });
    return JSON.stringify(results);
})();
";

	private static readonly Regex SocialFinderMobilePattern = new Regex("(?:\\+)[0-9\\s.\\/-]{10,17}", RegexOptions.Compiled);

	private static readonly Regex SocialFinderEmailPattern = new Regex("(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*|\"(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21\\x23-\\x5b\\x5d-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])*\")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?|\\[(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?|[a-z0-9-]*[a-z0-9]:(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21-\\x5a\\x53-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])+)\\])", RegexOptions.Compiled);

	private sealed class SocialFinderEngineInfo
	{
		public string Key;

		public string Label;

		public string Host;
	}

	private static readonly SocialFinderEngineInfo[] SocialFinderEngines = new SocialFinderEngineInfo[]
	{
		new SocialFinderEngineInfo { Key = "google-sa", Label = "Google Saudi", Host = "https://www.google.com.sa" },
		new SocialFinderEngineInfo { Key = "google", Label = "Google", Host = "https://www.google.com" },
		new SocialFinderEngineInfo { Key = "bing", Label = "Bing", Host = "https://www.bing.com" },
		new SocialFinderEngineInfo { Key = "duckduckgo", Label = "DuckDuckGo", Host = "https://duckduckgo.com" }
	};

	private static readonly string[] SocialFinderUserAgents = new string[]
	{
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36 Edg/125.0.0.0",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36",
		"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/127.0.0.0 Safari/537.36 Edg/127.0.0.0"
	};

	private readonly List<DataResultModel> socialFinderResults = new List<DataResultModel>();

	private BrowserForm socialFinderBrowser;

	private Panel socialFinderHost;

	private CoreWebView2Environment socialFinderEnvironment;

	private CancellationTokenSource socialFinderCancel;

	private int socialFinderRunId;

	private bool socialFinderRunning;

	private string socialFinderStatus = "idle";

	private string socialFinderError = "";

	private int socialFinderPages;

	private string socialFinderEngine = "";

	private string socialFinderEngineKey = "";

	private bool socialFinderRetrying;

	private int socialFinderRetryIn;

	private int socialFinderRetryAttempt;

	private int socialFinderBlockedQueries;

	private int socialFinderPauseFrom = 7;

	private int socialFinderPauseTo = 14;

	private readonly List<string> socialFinderQueries = new List<string>();

	private int socialFinderQueryIndex;

	private JObject socialFinderConfig;

	private sealed class SocialFinderPageResult
	{
		public int Items;

		public List<DataResultModel> Rows = new List<DataResultModel>();

		public string Html = "";

		public bool Blocked;
	}

	private static string SocialFinderText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteSocialFinderCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "social-finder.state":
			return new WebCommandResult { Data = SocialFinderState() };
		case "social-finder.start":
			return SocialFinderStart(payload);
		case "social-finder.stop":
			return SocialFinderStop();
		case "social-finder.clear":
			return SocialFinderClear();
		case "social-finder.export":
			return SocialFinderExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object SocialFinderState()
	{
		int count = socialFinderResults.Count;
		return new
		{
			running = socialFinderRunning,
			status = socialFinderStatus,
			error = socialFinderError,
			pages = socialFinderPages,
			count = count,
			truncated = count > SocialFinderMaxWebRows,
			results = socialFinderResults.Take(SocialFinderMaxWebRows).Select((row, index) => new
			{
				index = index + 1,
				title = row.title ?? "",
				email = row.email ?? "",
				mobile = row.mobileNumber ?? "",
				link = row.link ?? ""
			}).ToList(),
			queries = socialFinderQueries.ToList(),
			queryIndex = socialFinderQueryIndex,
			queryCount = socialFinderQueries.Count,
			currentQuery = socialFinderQueries.Count == 0 ? "" : socialFinderQueries[Math.Min(socialFinderQueryIndex, socialFinderQueries.Count - 1)],
			config = socialFinderConfig ?? new JObject(),
			engine = socialFinderEngine,
			engineKey = socialFinderEngineKey,
			retrying = socialFinderRetrying,
			retryIn = socialFinderRetryIn,
			retryAttempt = socialFinderRetryAttempt,
			retryMax = SocialFinderMaxRetriesPerQuery,
			blockedQueries = socialFinderBlockedQueries
		};
	}

	private WebCommandResult SocialFinderStart(JObject payload)
	{
		if (socialFinderRunning)
		{
			throw new InvalidOperationException(SocialFinderText("A search is already running.", "يوجد بحث قيد التشغيل بالفعل."));
		}
		string keywords = payload.Value<string>("keywords") ?? "";
		string mobile = payload.Value<string>("mobile") ?? "";
		string location = payload.Value<string>("location") ?? "";
		string source = (payload.Value<string>("source") ?? "").Trim();
		string emails = payload.Value<string>("emails") ?? "";
		List<string> sites = SocialFinderReadSites(payload);
		int pauseFrom = Clamp(payload.Value<int?>("pauseFrom") ?? 7, 0, 3600);
		int pauseTo = Clamp(payload.Value<int?>("pauseTo") ?? 14, 0, 3600);
		if (pauseTo < pauseFrom)
		{
			pauseTo = pauseFrom;
		}

		List<string> queries = SocialFinderBuildQueries(keywords, mobile, emails, location, source, sites);
		if (queries.Count == 0)
		{
			throw new InvalidOperationException(SocialFinderText("Add at least one keyword.", "أضف كلمة مفتاحية واحدة على الأقل."));
		}

		socialFinderQueries.Clear();
		socialFinderQueries.AddRange(queries);
		socialFinderQueryIndex = 0;
		socialFinderPauseFrom = pauseFrom;
		socialFinderPauseTo = pauseTo;
		socialFinderConfig = new JObject
		{
			["keywords"] = keywords,
			["mobile"] = mobile,
			["location"] = location,
			["source"] = source,
			["sites"] = JArray.FromObject(sites),
			["emails"] = emails,
			["pauseFrom"] = pauseFrom,
			["pauseTo"] = pauseTo
		};
		socialFinderResults.Clear();
		socialFinderPages = 0;
		socialFinderError = "";
		socialFinderEngine = "";
		socialFinderEngineKey = "";
		socialFinderRetrying = false;
		socialFinderRetryIn = 0;
		socialFinderRetryAttempt = 0;
		socialFinderBlockedQueries = 0;
		socialFinderStatus = "running";
		socialFinderRunning = true;
		socialFinderRunId++;
		socialFinderCancel = new CancellationTokenSource();
		int runId = socialFinderRunId;
		_ = RunSocialFinderAsync(runId, socialFinderCancel.Token);
		return new WebCommandResult { Data = SocialFinderState() };
	}

	private WebCommandResult SocialFinderStop()
	{
		if (socialFinderRunning)
		{
			socialFinderStatus = "stopping";
			try
			{
				socialFinderBrowser?.webView2Configured?.CoreWebView2?.Stop();
			}
			catch (Exception)
			{
			}
			CancellationTokenSource cancel = socialFinderCancel;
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
		return new WebCommandResult { Data = SocialFinderState() };
	}

	private WebCommandResult SocialFinderClear()
	{
		if (socialFinderRunning)
		{
			throw new InvalidOperationException(SocialFinderText("Stop the search before clearing.", "أوقف البحث قبل المسح."));
		}
		socialFinderRunId++;
		socialFinderResults.Clear();
		socialFinderPages = 0;
		socialFinderError = "";
		socialFinderEngine = "";
		socialFinderEngineKey = "";
		socialFinderRetrying = false;
		socialFinderRetryIn = 0;
		socialFinderRetryAttempt = 0;
		socialFinderBlockedQueries = 0;
		socialFinderStatus = "idle";
		socialFinderConfig = null;
		socialFinderQueries.Clear();
		socialFinderQueryIndex = 0;
		SocialFinderDisposeBrowser();
		return new WebCommandResult { Data = SocialFinderState() };
	}

	private WebCommandResult SocialFinderExport(JObject payload)
	{
		if (socialFinderResults.Count == 0)
		{
			throw new InvalidOperationException(SocialFinderText("There is nothing to export yet.", "لا يوجد شيء لتصديره بعد."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = SocialFinderText("Export social media results", "تصدير نتائج البحث"),
				Filter = SocialFinderText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "SocialMediaData.xlsx",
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
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage package = new ExcelPackage())
		{
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Results");
			sheet.Cells[1, 1].Value = "#";
			sheet.Cells[1, 2].Value = Strings.Title;
			sheet.Cells[1, 3].Value = Strings.EmailId;
			sheet.Cells[1, 4].Value = Strings.MobileNumber;
			for (int index = 0; index < socialFinderResults.Count; index++)
			{
				DataResultModel row = socialFinderResults[index];
				sheet.Cells[index + 2, 1].Value = index + 1;
				sheet.Cells[index + 2, 2].Value = row.title ?? "";
				sheet.Cells[index + 2, 3].Value = row.email ?? "";
				sheet.Cells[index + 2, 4].Value = row.mobileNumber ?? "";
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult
		{
			Data = new
			{
				cancelled = false,
				path = path,
				exported = socialFinderResults.Count
			}
		};
	}

	private static List<string> SocialFinderReadSites(JObject payload)
	{
		List<string> sites = new List<string>();
		if (payload != null && payload["sites"] is JArray array)
		{
			foreach (JToken item in array)
			{
				SocialFinderAddSite(sites, item == null ? "" : item.ToString());
			}
		}
		return sites;
	}

	private static void SocialFinderAddSite(List<string> sites, string value)
	{
		string site = SocialFinderNormalizeSite(value);
		if (site.Length == 0)
		{
			return;
		}
		if (sites.Any(existing => string.Equals(existing, site, StringComparison.OrdinalIgnoreCase)))
		{
			return;
		}
		sites.Add(site);
	}

	private static string SocialFinderNormalizeSite(string value)
	{
		string site = (value ?? "").Trim().ToLowerInvariant();
		if (site.Length == 0)
		{
			return "";
		}
		int scheme = site.IndexOf("://", StringComparison.Ordinal);
		if (scheme >= 0)
		{
			site = site.Substring(scheme + 3);
		}
		int slash = site.IndexOf('/');
		if (slash >= 0)
		{
			site = site.Substring(0, slash);
		}
		int at = site.LastIndexOf('@');
		if (at >= 0)
		{
			site = site.Substring(at + 1);
		}
		if (site.StartsWith("www."))
		{
			site = site.Substring(4);
		}
		return Regex.IsMatch(site, "^([a-z0-9-]+\\.)+[a-z]{2,}$") ? site : "";
	}

	private static IEnumerable<string> SocialFinderExpandSite(string site)
	{
		yield return site;
		if (string.Equals(site, "twitter.com", StringComparison.OrdinalIgnoreCase))
		{
			yield return "x.com";
		}
		else if (string.Equals(site, "x.com", StringComparison.OrdinalIgnoreCase))
		{
			yield return "twitter.com";
		}
	}

	private static List<string> SocialFinderBuildQueries(string keywords, string mobile, string emails, string location, string source, List<string> sites)
	{
		List<string> queries = new List<string>();
		List<string> siteList = new List<string>(sites ?? new List<string>());
		SocialFinderAddSite(siteList, source);
		string siteFilter = SocialFinderSiteFilter(siteList);
		string contactFilter = SocialFinderContactFilter(mobile, emails);
		string place = SocialFinderCleanTerm(location);
		foreach (string line in (keywords ?? "").Split('\n'))
		{
			string keyword = SocialFinderCleanTerm(line);
			if (keyword.Length == 0)
			{
				continue;
			}
			string quoted = "\"" + keyword + "\"";
			List<string> variants = new List<string>();
			variants.Add(quoted);
			if (!SocialFinderHasPhrase(keyword, "السعودية"))
			{
				variants.Add(quoted + " السعودية");
			}
			if (place.Length > 0 && !SocialFinderHasPhrase(keyword, place))
			{
				variants.Add(quoted + " " + place);
			}
			foreach (string variant in variants)
			{
				string query = variant;
				if (siteFilter.Length > 0)
				{
					query += " " + siteFilter;
				}
				if (contactFilter.Length > 0)
				{
					query += " " + contactFilter;
				}
				query = Regex.Replace(query, "\\s+", " ").Trim();
				if (query.Length > 0 && !queries.Contains(query))
				{
					queries.Add(query);
				}
			}
		}
		return queries;
	}

	private static string SocialFinderSiteFilter(List<string> sites)
	{
		List<string> parts = new List<string>();
		foreach (string site in sites ?? new List<string>())
		{
			string normalized = SocialFinderNormalizeSite(site);
			if (normalized.Length == 0)
			{
				continue;
			}
			foreach (string expanded in SocialFinderExpandSite(normalized))
			{
				string part = "site:" + expanded;
				if (!parts.Contains(part, StringComparer.OrdinalIgnoreCase))
				{
					parts.Add(part);
				}
			}
		}
		if (parts.Count == 0)
		{
			return "";
		}
		return parts.Count == 1 ? parts[0] : "(" + string.Join(" OR ", parts) + ")";
	}

	private static string SocialFinderContactFilter(string mobile, string emails)
	{
		List<string> groups = new List<string>();
		string mobileGroup = SocialFinderOrGroup(SocialFinderTerms(mobile));
		if (mobileGroup.Length > 0)
		{
			groups.Add(mobileGroup);
		}
		string emailGroup = SocialFinderOrGroup(SocialFinderTerms(emails));
		if (emailGroup.Length > 0)
		{
			groups.Add(emailGroup);
		}
		return string.Join(" ", groups);
	}

	private static List<string> SocialFinderTerms(string text)
	{
		List<string> terms = new List<string>();
		foreach (string line in (text ?? "").Split('\n'))
		{
			string term = SocialFinderCleanTerm(line);
			if (term.Length == 0)
			{
				continue;
			}
			string quoted = "\"" + term + "\"";
			if (!terms.Contains(quoted))
			{
				terms.Add(quoted);
			}
		}
		return terms;
	}

	private static string SocialFinderOrGroup(List<string> terms)
	{
		if (terms == null || terms.Count == 0)
		{
			return "";
		}
		if (terms.Count == 1)
		{
			return terms[0];
		}
		return "(" + string.Join(" OR ", terms) + ")";
	}

	private static string SocialFinderCleanTerm(string value)
	{
		string text = (value ?? "").Replace("\r", " ").Replace("\n", " ").Replace("\"", " ");
		return Regex.Replace(text, "\\s+", " ").Trim();
	}

	private static bool SocialFinderHasPhrase(string text, string phrase)
	{
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(phrase))
		{
			return false;
		}
		return text.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private async Task RunSocialFinderAsync(int runId, CancellationToken token)
	{
		try
		{
			WebView2 view = await EnsureSocialFinderBrowserAsync();
			Random random = new Random();
			int pageCount = 0;
			int engineIndex = 0;
			int blockedQueries = 0;
			string userAgent = "";
			bool blocked = false;
			socialFinderBlockedQueries = 0;
			for (int queryIndex = 0; queryIndex < socialFinderQueries.Count; queryIndex++)
			{
				if (runId != socialFinderRunId)
				{
					return;
				}
				socialFinderQueryIndex = queryIndex;
				string query = socialFinderQueries[queryIndex];
				// Rotate a realistic desktop User-Agent for every query.
				userAgent = SocialFinderPickUserAgent(random, userAgent);
				SocialFinderApplyUserAgent(view, userAgent);
				int retries = 0;
				bool queryBlocked = false;
				for (int page = 0; page < SocialFinderMaxPagesPerQuery && pageCount < SocialFinderMaxPages; page++)
				{
					bool queryDone = false;
					while (true)
					{
						token.ThrowIfCancellationRequested();
						if (runId != socialFinderRunId)
						{
							return;
						}
						SocialFinderEngineInfo engine = SocialFinderEngines[engineIndex % SocialFinderEngines.Length];
						socialFinderEngine = engine.Label;
						socialFinderEngineKey = engine.Key;
						string url = SocialFinderBuildSearchUrl(engine, query, page);
						SocialFinderPageResult pageResult;
						try
						{
							pageResult = await SocialFinderReadPageAsync(view, url, token);
						}
						catch (OperationCanceledException)
						{
							throw;
						}
						catch (Exception ex)
						{
							if (runId == socialFinderRunId)
							{
								socialFinderStatus = "error";
								socialFinderError = ex.Message;
							}
							Utils.LogError("SocialFinder", ex);
							return;
						}
						if (runId != socialFinderRunId)
						{
							return;
						}
						string currentUrl = view.CoreWebView2 == null ? "" : (view.CoreWebView2.Source ?? "");
						bool pageBlocked = pageResult == null || pageResult.Blocked || SocialFinderLooksBlocked(pageResult.Html, currentUrl, engine.Key);
						if (pageBlocked)
						{
							if (retries >= SocialFinderMaxRetriesPerQuery)
							{
								queryBlocked = true;
								break;
							}
							retries++;
							int backoff = SocialFinderBackoffSeconds[Math.Min(retries - 1, SocialFinderBackoffSeconds.Length - 1)];
							engineIndex++;
							SocialFinderEngineInfo nextEngine = SocialFinderEngines[engineIndex % SocialFinderEngines.Length];
							socialFinderEngine = nextEngine.Label;
							socialFinderEngineKey = nextEngine.Key;
							socialFinderStatus = "blocked";
							socialFinderRetrying = true;
							socialFinderRetryAttempt = retries;
							socialFinderRetryIn = backoff;
							// This browser uses its own profile, so it is safe to drop cookies and cache.
							await SocialFinderClearProfileAsync(view, token);
							userAgent = SocialFinderPickUserAgent(random, userAgent);
							SocialFinderApplyUserAgent(view, userAgent);
							await Task.Delay(TimeSpan.FromSeconds(backoff), token);
							socialFinderRetrying = false;
							socialFinderRetryIn = 0;
							socialFinderStatus = "running";
							continue;
						}
						pageCount++;
						socialFinderPages = pageCount;
						socialFinderStatus = "running";
						if (pageResult.Items > 0)
						{
							socialFinderResults.AddRange(pageResult.Rows);
						}
						else if (!SocialFinderLooksLikeResults(pageResult.Html, engine.Key))
						{
							queryDone = true;
						}
						int min = Math.Max(0, socialFinderPauseFrom) * 1000;
						int max = Math.Max(min, socialFinderPauseTo * 1000);
						int delay = min == max ? min : random.Next(min, max);
						if (delay > 0)
						{
							await Task.Delay(delay, token);
						}
						break;
					}
					if (queryBlocked || queryDone)
					{
						break;
					}
				}
				if (queryBlocked)
				{
					blockedQueries++;
					socialFinderBlockedQueries = blockedQueries;
					blocked = true;
					break;
				}
			}
			if (runId == socialFinderRunId)
			{
				socialFinderRetrying = false;
				socialFinderRetryIn = 0;
				if (blocked)
				{
					socialFinderStatus = "blocked";
					socialFinderError = SocialFinderText(
						"The search stayed blocked after " + SocialFinderMaxRetriesPerQuery + " retries (last engine: " + socialFinderEngine + "). Collected results are kept. Wait a few minutes, then try again.",
						"بقي البحث محجوبًا بعد " + SocialFinderMaxRetriesPerQuery + " محاولات (آخر محرك: " + socialFinderEngine + "). تُحفظ النتائج المجمّعة. انتظر بضع دقائق ثم أعد المحاولة.");
				}
				else
				{
					socialFinderStatus = "finished";
				}
			}
		}
		catch (OperationCanceledException)
		{
			if (runId == socialFinderRunId)
			{
				socialFinderStatus = "stopped";
			}
		}
		catch (Exception ex)
		{
			if (runId == socialFinderRunId)
			{
				socialFinderStatus = "error";
				socialFinderError = ex.Message;
			}
			Utils.LogError("SocialFinder", ex);
		}
		finally
		{
			if (runId == socialFinderRunId)
			{
				socialFinderRunning = false;
				socialFinderRetrying = false;
				socialFinderRetryIn = 0;
				if (socialFinderCancel != null)
				{
					try
					{
						socialFinderCancel.Dispose();
					}
					catch (Exception)
					{
					}
					socialFinderCancel = null;
				}
			}
			if (!socialFinderRunning && socialFinderBrowser != null && !socialFinderBrowser.IsDisposed)
			{
				// 1.0.19: no search running, so the off-screen browser sleeps until the next one.
				_ = global::YajesPlus.UI.ToolBrowserIdle.ParkAsync(socialFinderBrowser.webView2Configured);
			}
		}
	}

	private async Task<SocialFinderPageResult> SocialFinderReadPageAsync(WebView2 view, string url, CancellationToken token)
	{
		Exception last = null;
		for (int attempt = 1; attempt <= 2; attempt++)
		{
			token.ThrowIfCancellationRequested();
			if (attempt > 1)
			{
				try
				{
					view.CoreWebView2?.Stop();
				}
				catch (Exception)
				{
				}
				await Task.Delay(2500, token);
			}
			using CancellationTokenSource pageCancel = CancellationTokenSource.CreateLinkedTokenSource(token);
			pageCancel.CancelAfter(TimeSpan.FromSeconds(SocialFinderPageTimeoutSeconds));
			try
			{
				if (!await SocialFinderNavigateAsync(view, url, pageCancel.Token))
				{
					throw new TimeoutException(SocialFinderText("The search page did not load in time.", "لم تُحمّل صفحة البحث في الوقت المحدد."));
				}
				await SocialFinderWaitReadyAsync(view, pageCancel.Token);
				string currentUrl = view.CoreWebView2 == null ? "" : (view.CoreWebView2.Source ?? "");
				if (SocialFinderLooksBlockedUrl(currentUrl))
				{
					return new SocialFinderPageResult { Blocked = true };
				}
				SocialFinderPageResult result = await SocialFinderParseAsync(view, pageCancel.Token);
				if (result.Items == 0)
				{
					result.Html = await SocialFinderGetHtmlAsync(view, pageCancel.Token);
				}
				return result;
			}
			catch (OperationCanceledException) when (token.IsCancellationRequested)
			{
				throw;
			}
			catch (OperationCanceledException ex)
			{
				last = new TimeoutException(SocialFinderText("The search page did not respond in time.", "لم تستجب صفحة البحث في الوقت المحدد."), ex);
			}
			catch (Exception ex)
			{
				last = ex;
			}
		}
		throw new InvalidOperationException(SocialFinderText("The search page failed twice in a row. Check your internet connection and try again.", "فشلت صفحة البحث مرتين متتاليتين. تحقق من اتصال الإنترنت ثم أعد المحاولة."), last);
	}

	private async Task<WebView2> EnsureSocialFinderBrowserAsync()
	{
		if (socialFinderBrowser != null && !socialFinderBrowser.IsDisposed)
		{
			WebView2 existing = socialFinderBrowser.webView2Configured;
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
			throw new InvalidOperationException(SocialFinderText("Microsoft Edge WebView2 is required to run this tool.", "تتطلب هذه الأداة Microsoft Edge WebView2."));
		}
		if (socialFinderHost == null || socialFinderHost.IsDisposed)
		{
			// The host stays off-screen: the embedded browser runs without any visible window.
			socialFinderHost = new Panel
			{
				Size = new Size(1280, 900),
				Location = new Point(-4000, -4000)
			};
			Controls.Add(socialFinderHost);
		}
		if (socialFinderBrowser == null || socialFinderBrowser.IsDisposed)
		{
			socialFinderBrowser = new BrowserForm
			{
				TopLevel = false,
				FormBorderStyle = FormBorderStyle.None,
				Dock = DockStyle.Fill
			};
			socialFinderHost.Controls.Add(socialFinderBrowser);
			socialFinderBrowser.Show();
		}
		WebView2 view = socialFinderBrowser.webView2Configured;
		if (view.CoreWebView2 == null)
		{
			if (socialFinderEnvironment == null)
			{
				string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "WebView2-SocialFinder");
				Directory.CreateDirectory(userData);
				socialFinderEnvironment = await CoreWebView2Environment.CreateAsync(null, userData, null);
			}
			await view.EnsureCoreWebView2Async(socialFinderEnvironment);
		}
		if (view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(SocialFinderText("The embedded browser could not start. Reinstall the WebView2 runtime and try again.", "تعذر تشغيل المتصفح المضمن. أعد تثبيت WebView2 ثم حاول مجددًا."));
		}
		view.TabStop = false;
		view.CoreWebView2.Settings.AreDevToolsEnabled = false;
		view.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
		view.CoreWebView2.Settings.IsStatusBarEnabled = false;
		return view;
	}

	private void SocialFinderDisposeBrowser()
	{
		if (socialFinderBrowser != null)
		{
			try
			{
				CoreWebView2 core = socialFinderBrowser.webView2Configured?.CoreWebView2;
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
				socialFinderBrowser.Dispose();
			}
			catch (Exception)
			{
			}
			socialFinderBrowser = null;
		}
		if (socialFinderHost != null)
		{
			try
			{
				Controls.Remove(socialFinderHost);
			}
			catch (Exception)
			{
			}
			try
			{
				socialFinderHost.Dispose();
			}
			catch (Exception)
			{
			}
			socialFinderHost = null;
		}
	}

	private static async Task<bool> SocialFinderNavigateAsync(WebView2 view, string url, CancellationToken token)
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

	private async Task SocialFinderWaitReadyAsync(WebView2 view, CancellationToken token)
	{
		for (int attempt = 0; attempt < 20; attempt++)
		{
			token.ThrowIfCancellationRequested();
			string ready = "";
			try
			{
				ready = SocialFinderScriptString(await SocialFinderScriptAsync(view, "document.readyState", token));
			}
			catch (Exception)
			{
			}
			if (ready == "complete")
			{
				break;
			}
			await Task.Delay(500, token);
		}
		await Task.Delay(1500, token);
	}

	private async Task<string> SocialFinderGetHtmlAsync(WebView2 view, CancellationToken token)
	{
		try
		{
			return SocialFinderScriptString(await SocialFinderScriptAsync(view, "document.documentElement.outerHTML", token));
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			return "";
		}
	}

	private async Task<SocialFinderPageResult> SocialFinderParseAsync(WebView2 view, CancellationToken token)
	{
		SocialFinderPageResult result = new SocialFinderPageResult();
		string scriptResult = await SocialFinderScriptAsync(view, SocialFinderExtractScript, token);
		if (string.IsNullOrWhiteSpace(scriptResult) || scriptResult == "null")
		{
			throw new TimeoutException(SocialFinderText("The search results could not be read.", "تعذرت قراءة نتائج البحث."));
		}
		List<Dictionary<string, string>> items;
		try
		{
			string json = JsonSerializer.Deserialize<string>(scriptResult) ?? "";
			if (string.IsNullOrWhiteSpace(json) || json == "null")
			{
				items = new List<Dictionary<string, string>>();
			}
			else
			{
				items = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json) ?? new List<Dictionary<string, string>>();
			}
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException(SocialFinderText("The search results could not be read.", "تعذرت قراءة نتائج البحث."), ex);
		}
		result.Items = items.Count;
		foreach (Dictionary<string, string> item in items)
		{
			token.ThrowIfCancellationRequested();
			DataResultModel row = new DataResultModel();
			row.title = (item.ContainsKey("title") ? item["title"] : "") ?? "";
			row.link = (item.ContainsKey("link") ? item["link"] : "") ?? "";
			string info = (item.ContainsKey("info") ? item["info"] : "") ?? "";
			if (row.link.Contains("/url?q="))
			{
				string[] parts = row.link.Split(new string[] { "/url?q=" }, StringSplitOptions.None);
				if (parts.Length > 1)
				{
					row.link = parts[1].Split('&')[0];
				}
			}
			if (row.link.Contains("uddg="))
			{
				string encoded = row.link.Substring(row.link.IndexOf("uddg=", StringComparison.Ordinal) + 5);
				int amp = encoded.IndexOf('&');
				if (amp >= 0)
				{
					encoded = encoded.Substring(0, amp);
				}
				try
				{
					row.link = Uri.UnescapeDataString(encoded);
				}
				catch (Exception)
				{
				}
			}
			row.address = info.Replace(";", "-").Replace(",", "-").Replace("...", ".");
			Match match = SocialFinderMobilePattern.Match(row.title + " " + info);
			if (match.Success && match.Value.Count(char.IsDigit) > 7)
			{
				row.mobileNumber = match.Value.Replace("/", "").Replace(" ", "").Replace(".", "").Replace("-", "");
			}
			match = SocialFinderEmailPattern.Match(row.title + " " + info);
			if (match.Success)
			{
				row.email = match.Value;
			}
			if (!string.IsNullOrEmpty(row.email) || !string.IsNullOrEmpty(row.mobileNumber))
			{
				result.Rows.Add(row);
			}
		}
		return result;
	}

	private static async Task<string> SocialFinderScriptAsync(WebView2 view, string script, CancellationToken token)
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

	private static string SocialFinderScriptString(string raw)
	{
		if (string.IsNullOrEmpty(raw) || raw == "null")
		{
			return "";
		}
		try
		{
			return JsonSerializer.Deserialize<string>(raw) ?? "";
		}
		catch (Exception)
		{
		}
		string text = raw;
		if (text.Length >= 2 && text.StartsWith("\"") && text.EndsWith("\""))
		{
			text = text.Substring(1, text.Length - 2);
		}
		try
		{
			return Regex.Unescape(text);
		}
		catch (Exception)
		{
			return text;
		}
	}

	private static string SocialFinderBuildSearchUrl(SocialFinderEngineInfo engine, string query, int page)
	{
		string q = Uri.EscapeDataString(query ?? "");
		switch (engine.Key)
		{
		case "bing":
			return "https://www.bing.com/search?q=" + q + "&first=" + (page * 10 + 1);
		case "duckduckgo":
			return "https://duckduckgo.com/html/?q=" + q + "&s=" + (page * 10);
		case "google-sa":
			return engine.Host + "/search?q=" + q + "&start=" + (page * 10) + "&hl=en&gl=sa";
		default:
			return engine.Host + "/search?q=" + q + "&start=" + (page * 10) + "&hl=en";
		}
	}

	private static string SocialFinderPickUserAgent(Random random, string current)
	{
		if (SocialFinderUserAgents.Length == 0)
		{
			return current ?? "";
		}
		for (int attempt = 0; attempt < 8; attempt++)
		{
			string candidate = SocialFinderUserAgents[random.Next(SocialFinderUserAgents.Length)];
			if (!string.Equals(candidate, current, StringComparison.Ordinal))
			{
				return candidate;
			}
		}
		return SocialFinderUserAgents[random.Next(SocialFinderUserAgents.Length)];
	}

	private static void SocialFinderApplyUserAgent(WebView2 view, string userAgent)
	{
		if (view == null || view.CoreWebView2 == null || string.IsNullOrEmpty(userAgent))
		{
			return;
		}
		try
		{
			view.CoreWebView2.Settings.UserAgent = userAgent;
		}
		catch (Exception ex)
		{
			Utils.LogError("SocialFinder", ex);
		}
	}

	private static async Task SocialFinderClearProfileAsync(WebView2 view, CancellationToken token)
	{
		CoreWebView2 core = view == null ? null : view.CoreWebView2;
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
		catch (Exception ex)
		{
			Utils.LogError("SocialFinder", ex);
		}
		try
		{
			Task clear = core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies | CoreWebView2BrowsingDataKinds.DiskCache | CoreWebView2BrowsingDataKinds.CacheStorage | CoreWebView2BrowsingDataKinds.ServiceWorkers | CoreWebView2BrowsingDataKinds.AllDomStorage);
			Task completed = await Task.WhenAny(clear, Task.Delay(TimeSpan.FromSeconds(15), token));
			token.ThrowIfCancellationRequested();
			if (completed != clear)
			{
				_ = clear.ContinueWith(task => { _ = task.Exception; }, TaskScheduler.Default);
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex)
		{
			Utils.LogError("SocialFinder", ex);
		}
	}

	private static bool SocialFinderLooksBlockedUrl(string url)
	{
		string link = (url ?? "").ToLowerInvariant();
		return link.Contains("/sorry/") || link.Contains("consent.") || link.Contains("/consent") || link.Contains("/anomaly") || link.Contains("/challenge") || link.Contains("captcha");
	}

	private static bool SocialFinderLooksBlocked(string html, string url, string engineKey)
	{
		if (SocialFinderLooksBlockedUrl(url))
		{
			return true;
		}
		if (string.IsNullOrEmpty(html))
		{
			return false;
		}
		string lower = html.ToLowerInvariant();
		if (lower.Contains("unusual traffic") || lower.Contains("our systems have detected") || lower.Contains("recaptcha") || lower.Contains("hcaptcha") || lower.Contains("id=\"captcha-form\"") || lower.Contains("before you continue"))
		{
			return true;
		}
		if (engineKey == "duckduckgo" && (lower.Contains("anomaly-modal") || lower.Contains("bots use duckduckgo") || lower.Contains("challenge-form")))
		{
			return true;
		}
		if (engineKey == "bing" && (lower.Contains("verify you are human") || lower.Contains("one last step") || lower.Contains("solve the puzzle")))
		{
			return true;
		}
		return false;
	}

	private static bool SocialFinderLooksLikeResults(string html, string engineKey)
	{
		if (string.IsNullOrEmpty(html))
		{
			return false;
		}
		if (engineKey == "bing")
		{
			return html.Contains("b_algo");
		}
		if (engineKey == "duckduckgo")
		{
			return html.Contains("result__a") || html.Contains("result__body");
		}
		return html.Contains("nBDE1b") || html.Contains("G5eFlf") || html.Contains("id=\"rso\"") || html.Contains("id=\"search\"");
	}
}
