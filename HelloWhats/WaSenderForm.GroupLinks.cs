using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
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

		public string Dork = "";
	}

	private sealed class GroupLinksDork
	{
		public string Query = "";

		public int Found;

		public int PagesDone;

		public string Status = "pending";
	}

	private sealed class GroupLinksQueryOutcome
	{
		public int Found;

		public bool Blocked;

		public bool Stopped;
	}

	private sealed class GroupLinksCity
	{
		public GroupLinksCity(string id, string arabic, string english)
		{
			Id = id;
			Arabic = arabic;
			English = english;
		}

		public string Id { get; }

		public string Arabic { get; }

		public string English { get; }
	}

	// Saudi cities and regions drive the dork generation; the UI reads this catalog from the state snapshot.
	private static readonly GroupLinksCity[] GroupLinksCityCatalog = new[]
	{
		new GroupLinksCity("riyadh", "الرياض", "Riyadh"),
		new GroupLinksCity("jeddah", "جدة", "Jeddah"),
		new GroupLinksCity("mecca", "مكة", "Mecca"),
		new GroupLinksCity("medina", "المدينة", "Medina"),
		new GroupLinksCity("dammam", "الدمام", "Dammam"),
		new GroupLinksCity("khobar", "الخبر", "Khobar"),
		new GroupLinksCity("taif", "الطائف", "Taif"),
		new GroupLinksCity("abha", "أبها", "Abha"),
		new GroupLinksCity("buraydah", "بريدة", "Buraydah"),
		new GroupLinksCity("tabuk", "تبوك", "Tabuk"),
		new GroupLinksCity("hail", "حائل", "Hail")
	};

	private static readonly string[] GroupLinksArabicVariants = new[] { "مجموعة واتساب", "قروب واتساب", "روابط قروبات" };

	private static readonly string[] GroupLinksEnglishVariants = new[] { "WhatsApp group", "WhatsApp group link", "join group" };

	private const int GroupLinksMaxDorks = 60;

	private const int GroupLinksMaxPagesLimit = 5;

	// Google domains are tried in this order. A consent/captcha page waits and retries once on the next domain.
	private static readonly string[] GroupLinksSearchDomains = new[] { "https://www.google.com.sa", "https://www.google.com" };

	private const int GroupLinksBlockWaitMs = 20000;

	private static readonly Random GroupLinksRandom = new Random();

	private static readonly bool groupLinksRegistered = RegisterToolCommands("group-links.", (form, type, payload) => form.ExecuteGroupLinksCommand(type, payload));

	private readonly object groupLinksLock = new object();

	private readonly List<GroupLinksEntry> groupLinksEntries = new List<GroupLinksEntry>();

	private readonly HashSet<string> groupLinksSeen = new HashSet<string>(StringComparer.Ordinal);

	private readonly List<GroupLinksDork> groupLinksDorks = new List<GroupLinksDork>();

	private bool groupLinksRunning;

	private bool groupLinksStopRequested;

	private string groupLinksStatus = "idle";

	private string groupLinksQuery = "";

	private string groupLinksPageUrl = "";

	private string groupLinksPageTitle = "";

	private string groupLinksError = "";

	private string groupLinksLanguage = "both";

	private int groupLinksMaxPages = 1;

	private List<string> groupLinksCities = GroupLinksCityCatalog.Select(city => city.Id).ToList();

	private string groupLinksCurrentDork = "";

	private int groupLinksCurrentPage;

	private int groupLinksQueriesDone;

	private int groupLinksQueriesTotal;

	// The search runs in its own off-screen WebView2 with a separate profile, so the shared
	// WhatsApp browser (and its login) is never navigated or cleared.
	private BrowserForm groupLinksBrowser;

	private Panel groupLinksHost;

	private CoreWebView2Environment groupLinksEnvironment;

	private List<string> groupLinksUserAgents;

	private string groupLinksEngine = "";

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
		case "group-links.preview":
			return PreviewGroupLinks(payload);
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

	private WebCommandResult PreviewGroupLinks(JObject payload)
	{
		string keyword = GroupLinksCleanKeyword(payload.Value<string>("keyword") ?? payload.Value<string>("query"));
		List<string> cities = GroupLinksReadCities(payload["cities"]);
		string language = GroupLinksReadLanguage(payload.Value<string>("language"));
		int maxPages = GroupLinksReadMaxPages(payload["maxPages"]);
		bool directUrl = GroupLinksIsUrl(keyword);
		List<string> dorks;
		if (directUrl)
		{
			dorks = new List<string> { keyword };
			maxPages = 1;
		}
		else
		{
			dorks = BuildGroupLinksDorks(keyword, cities, language);
		}
		return new WebCommandResult
		{
			Data = new
			{
				dorks,
				total = dorks.Count,
				maxPages,
				totalQueries = dorks.Count * maxPages,
				directUrl
			}
		};
	}

	private WebCommandResult SearchGroupLinks(JObject payload)
	{
		string keyword = GroupLinksCleanKeyword(payload.Value<string>("keyword") ?? payload.Value<string>("query"));
		List<string> cities = GroupLinksReadCities(payload["cities"]);
		string language = GroupLinksReadLanguage(payload.Value<string>("language"));
		int maxPages = GroupLinksReadMaxPages(payload["maxPages"]);
		bool directUrl = GroupLinksIsUrl(keyword);
		List<string> dorks;
		if (directUrl)
		{
			dorks = new List<string> { keyword };
			maxPages = 1;
		}
		else
		{
			dorks = BuildGroupLinksDorks(keyword, cities, language);
		}
		if (dorks.Count == 0)
		{
			throw new InvalidOperationException(GroupLinksText("Pick at least one city or enter a keyword.", "اختر مدينة واحدة على الأقل أو أدخل كلمة مفتاحية."));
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
			groupLinksQuery = keyword;
			groupLinksError = "";
			groupLinksLanguage = language;
			groupLinksMaxPages = maxPages;
			groupLinksCities = cities;
			groupLinksEntries.Clear();
			groupLinksSeen.Clear();
			groupLinksDorks.Clear();
			foreach (string dork in dorks)
			{
				groupLinksDorks.Add(new GroupLinksDork { Query = dork });
			}
			groupLinksQueriesDone = 0;
			groupLinksQueriesTotal = dorks.Count * maxPages;
			groupLinksCurrentDork = "";
			groupLinksCurrentPage = 0;
			groupLinksPageUrl = "";
			groupLinksPageTitle = "";
			groupLinksEngine = "";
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
		WebView2 view = await EnsureGroupLinksViewAsync();
		string originalUserAgent = null;
		try
		{
			originalUserAgent = view.CoreWebView2.Settings.UserAgent ?? "";
		}
		catch (Exception)
		{
			originalUserAgent = null;
		}
		try
		{
			List<string> dorks;
			int maxPages;
			string language;
			lock (groupLinksLock)
			{
				dorks = groupLinksDorks.Select(dork => dork.Query).ToList();
				maxPages = groupLinksMaxPages;
				language = groupLinksLanguage;
			}
			for (int page = 1; page <= maxPages; page++)
			{
				for (int step = 0; step < dorks.Count; step++)
				{
					if (GroupLinksStopRequested())
					{
						lock (groupLinksLock)
						{
							groupLinksStatus = "stopped";
						}
						return GroupLinksSnapshot();
					}
					// Rotate the starting dork of every page pass so pages keep hitting different queries.
					int index = (step + page - 1) % dorks.Count;
					string dork = dorks[index];
					lock (groupLinksLock)
					{
						groupLinksCurrentDork = dork;
						groupLinksCurrentPage = page;
						groupLinksDorks[index].Status = "running";
					}
					GroupLinksQueryOutcome outcome = await RunGroupLinksQueryAsync(view, dork, page, language);
					if (outcome.Stopped)
					{
						lock (groupLinksLock)
						{
							groupLinksDorks[index].Status = "stopped";
							groupLinksStatus = "stopped";
						}
						return GroupLinksSnapshot();
					}
					if (outcome.Blocked)
					{
						lock (groupLinksLock)
						{
							GroupLinksDork entry = groupLinksDorks[index];
							entry.PagesDone++;
							entry.Status = "blocked";
							groupLinksQueriesDone++;
							groupLinksStatus = "blocked";
							groupLinksError = GroupLinksText("Google is asking for verification (consent or captcha). Wait a few minutes, then search again.", "طلب Google التحقق (موافقة أو كابتشا). انتظر بضع دقائق ثم أعد البحث.");
						}
						return GroupLinksSnapshot();
					}
					int done;
					int total;
					lock (groupLinksLock)
					{
						GroupLinksDork entry = groupLinksDorks[index];
						entry.Found += outcome.Found;
						entry.PagesDone++;
						entry.Status = "done";
						groupLinksQueriesDone++;
						done = groupLinksQueriesDone;
						total = groupLinksQueriesTotal;
					}
					if (done < total)
					{
						await GroupLinksPoliteDelayAsync();
					}
				}
			}
			lock (groupLinksLock)
			{
				groupLinksStatus = groupLinksEntries.Count > 0 ? "done" : "empty";
				groupLinksCurrentDork = "";
				groupLinksCurrentPage = 0;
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
			if (originalUserAgent != null)
			{
				try
				{
					view.CoreWebView2.Settings.UserAgent = originalUserAgent;
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private async Task<GroupLinksQueryOutcome> RunGroupLinksQueryAsync(WebView2 view, string dork, int page, string language)
	{
		bool directUrl = GroupLinksIsUrl(dork);
		int attempts = directUrl ? 1 : GroupLinksSearchDomains.Length;
		for (int attempt = 0; attempt < attempts; attempt++)
		{
			if (GroupLinksStopRequested())
			{
				return new GroupLinksQueryOutcome { Stopped = true };
			}
			string domain = directUrl ? "" : GroupLinksSearchDomains[attempt];
			string url = directUrl ? dork : GroupLinksSearchUrl(dork, page, language, domain);
			try
			{
				// A fresh realistic desktop UA per query; the real one is restored when the search ends.
				view.CoreWebView2.Settings.UserAgent = GroupLinksPickUserAgent();
			}
			catch (Exception)
			{
			}
			lock (groupLinksLock)
			{
				groupLinksPageUrl = url;
				groupLinksEngine = directUrl ? "" : GroupLinksDomainHost(domain);
			}
			view.CoreWebView2.Navigate(url);
			await WaitForGroupLinksAsync(view, 60000, url);
			if (GroupLinksStopRequested())
			{
				return new GroupLinksQueryOutcome { Stopped = true };
			}
			JObject pageData = await ReadGroupLinksPageAsync(view);
			bool googleTarget = GroupLinksIsGoogleUrl(url) || GroupLinksIsGoogleUrl(pageData.Value<string>("url") ?? "");
			if (!googleTarget || !GroupLinksBlocked(pageData))
			{
				return new GroupLinksQueryOutcome { Found = ApplyGroupLinksPage(pageData, dork) };
			}
			if (attempt < attempts - 1)
			{
				// Leave the block page first so the retry cannot read it as the new result page,
				// then back off before trying the same query on the next domain.
				try
				{
					view.CoreWebView2.Navigate("about:blank");
				}
				catch (Exception)
				{
				}
				await GroupLinksDelayAsync(GroupLinksBlockWaitMs);
			}
		}
		return new GroupLinksQueryOutcome { Blocked = true };
	}

	private static bool GroupLinksIsGoogleUrl(string url)
	{
		return !string.IsNullOrWhiteSpace(url) && url.IndexOf("google.", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static string GroupLinksDomainHost(string domain)
	{
		try
		{
			string host = new Uri(domain).Host;
			return host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host.Substring(4) : host;
		}
		catch (Exception)
		{
			return domain;
		}
	}

	private List<string> GroupLinksUserAgentPool()
	{
		if (groupLinksUserAgents != null && groupLinksUserAgents.Count > 0)
		{
			return groupLinksUserAgents;
		}
		int major = 0;
		try
		{
			string runtime = CoreWebView2Environment.GetAvailableBrowserVersionString() ?? "";
			int.TryParse(runtime.Split('.')[0], out major);
		}
		catch (Exception)
		{
		}
		if (major < 100)
		{
			major = 130;
		}
		List<string> agents = new List<string>();
		foreach (int version in new[] { major, major - 1, major - 2 })
		{
			if (version >= 100)
			{
				agents.Add("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/" + version + ".0.0.0 Safari/537.36");
			}
		}
		agents.Add("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/" + major + ".0.0.0 Safari/537.36 Edg/" + major + ".0.0.0");
		groupLinksUserAgents = agents;
		return agents;
	}

	private string GroupLinksPickUserAgent()
	{
		List<string> agents = GroupLinksUserAgentPool();
		lock (GroupLinksRandom)
		{
			return agents[GroupLinksRandom.Next(agents.Count)];
		}
	}

	private static bool GroupLinksIsUrl(string value)
	{
		return !string.IsNullOrWhiteSpace(value)
			&& (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
	}

	private static string GroupLinksCleanKeyword(string value)
	{
		string keyword = (value ?? "").Trim();
		if (keyword.Length > 160)
		{
			keyword = keyword.Substring(0, 160);
		}
		return keyword;
	}

	private static string GroupLinksSearchUrl(string dork, int page, string language, string domain)
	{
		if (GroupLinksIsUrl(dork))
		{
			return dork;
		}
		int start = Math.Max(0, page - 1) * 10;
		string hl = language == "ar" ? "ar" : "en";
		string root = string.IsNullOrWhiteSpace(domain) ? GroupLinksSearchDomains[0] : domain;
		return root + "/search?q=" + Uri.EscapeDataString(dork) + "&start=" + start + "&hl=" + hl + "&pws=0";
	}

	private static string ComposeGroupLinksDork(string term, string variant, string keyword)
	{
		List<string> parts = new List<string> { "site:chat.whatsapp.com" };
		if (!string.IsNullOrWhiteSpace(term))
		{
			parts.Add(term.Trim());
		}
		if (!string.IsNullOrWhiteSpace(variant))
		{
			parts.Add(variant.Trim());
		}
		if (!string.IsNullOrWhiteSpace(keyword))
		{
			parts.Add(keyword.Trim());
		}
		return string.Join(" ", parts);
	}

	private static string GroupLinksKeywordToken(string keyword)
	{
		keyword = (keyword ?? "").Trim();
		if (keyword.Length == 0 || keyword.IndexOf('"') >= 0)
		{
			return keyword;
		}
		return keyword.IndexOf(' ') >= 0 ? "\"" + keyword + "\"" : keyword;
	}

	private static void AddGroupLinksDork(List<string> dorks, string dork)
	{
		if (dorks.Count >= GroupLinksMaxDorks)
		{
			return;
		}
		dork = (dork ?? "").Trim();
		if (dork.Length == 0 || dorks.Any(existing => string.Equals(existing, dork, StringComparison.OrdinalIgnoreCase)))
		{
			return;
		}
		dorks.Add(dork);
	}

	// Builds a rotating set of Saudi-focused Google dorks: site:chat.whatsapp.com plus a
	// WhatsApp group phrase, a Saudi city name and the user's keyword when given.
	private static List<string> BuildGroupLinksDorks(string keyword, List<string> cities, string language)
	{
		bool arabic = language != "en";
		bool english = language != "ar";
		// The empty variant produces broad city-only dorks, which usually find far more groups.
		List<string> variants = new List<string> { "" };
		int variantCount = Math.Max(GroupLinksArabicVariants.Length, GroupLinksEnglishVariants.Length);
		for (int index = 0; index < variantCount; index++)
		{
			if (arabic && index < GroupLinksArabicVariants.Length)
			{
				variants.Add("\"" + GroupLinksArabicVariants[index] + "\"");
			}
			if (english && index < GroupLinksEnglishVariants.Length)
			{
				variants.Add("\"" + GroupLinksEnglishVariants[index] + "\"");
			}
		}
		List<string> terms = new List<string>();
		foreach (GroupLinksCity city in GroupLinksCityCatalog)
		{
			bool selected = cities == null || cities.Any(id => string.Equals(id, city.Id, StringComparison.OrdinalIgnoreCase));
			if (!selected)
			{
				continue;
			}
			if (arabic)
			{
				terms.Add("\"" + city.Arabic + "\"");
			}
			if (english)
			{
				terms.Add("\"" + city.English + "\"");
			}
		}
		string keywordToken = GroupLinksKeywordToken(keyword);
		List<string> dorks = new List<string>();
		if (keywordToken.Length > 0)
		{
			AddGroupLinksDork(dorks, ComposeGroupLinksDork("", "", keywordToken));
			if (arabic)
			{
				AddGroupLinksDork(dorks, ComposeGroupLinksDork("", "\"" + GroupLinksArabicVariants[0] + "\"", keywordToken));
			}
			if (english)
			{
				AddGroupLinksDork(dorks, ComposeGroupLinksDork("", "\"" + GroupLinksEnglishVariants[0] + "\"", keywordToken));
			}
		}
		if (terms.Count == 0)
		{
			foreach (string variant in variants)
			{
				AddGroupLinksDork(dorks, ComposeGroupLinksDork("", variant, keywordToken));
			}
			return dorks;
		}
		// Round-robin the variants over the city terms so each pass pairs every city with a new phrase.
		for (int round = 0; round < variants.Count; round++)
		{
			for (int index = 0; index < terms.Count; index++)
			{
				string variant = variants[(index + round) % variants.Count];
				AddGroupLinksDork(dorks, ComposeGroupLinksDork(terms[index], variant, keywordToken));
			}
		}
		return dorks;
	}

	private static List<string> GroupLinksReadCities(JToken token)
	{
		// A missing list means "all Saudi cities"; an empty list means the user deselected everything.
		if (token == null || token.Type == JTokenType.Null)
		{
			return GroupLinksCityCatalog.Select(city => city.Id).ToList();
		}
		JArray array = token as JArray;
		if (array == null)
		{
			return GroupLinksCityCatalog.Select(city => city.Id).ToList();
		}
		List<string> selected = new List<string>();
		foreach (JToken item in array)
		{
			string id = (item.Value<string>() ?? "").Trim();
			foreach (GroupLinksCity city in GroupLinksCityCatalog)
			{
				if (string.Equals(city.Id, id, StringComparison.OrdinalIgnoreCase) && !selected.Contains(city.Id))
				{
					selected.Add(city.Id);
				}
			}
		}
		return selected;
	}

	private static string GroupLinksReadLanguage(string value)
	{
		value = (value ?? "").Trim().ToLowerInvariant();
		if (value == "ar" || value == "arabic")
		{
			return "ar";
		}
		if (value == "en" || value == "english")
		{
			return "en";
		}
		return "both";
	}

	private static int GroupLinksReadMaxPages(JToken token)
	{
		int pages = token == null ? 1 : token.Value<int>();
		if (pages < 1)
		{
			pages = 1;
		}
		if (pages > GroupLinksMaxPagesLimit)
		{
			pages = GroupLinksMaxPagesLimit;
		}
		return pages;
	}

	private async Task GroupLinksPoliteDelayAsync()
	{
		int delay;
		lock (GroupLinksRandom)
		{
			delay = GroupLinksRandom.Next(1500, 3001);
		}
		await GroupLinksDelayAsync(delay);
	}

	private async Task GroupLinksDelayAsync(int milliseconds)
	{
		int waited = 0;
		while (waited < milliseconds)
		{
			if (GroupLinksStopRequested())
			{
				return;
			}
			int slice = Math.Min(250, milliseconds - waited);
			await Task.Delay(slice);
			waited += slice;
		}
	}

	private async Task WaitForGroupLinksAsync(WebView2 view, int timeoutMs, string expectedUrl)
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
				string currentUrl = await ExecuteGroupLinksStringAsync(view, "location.href");
				string documentState = await ExecuteGroupLinksStringAsync(view, "document.readyState");
				if (GroupLinksUrlMatches(currentUrl, expectedUrl) && (documentState == "interactive" || documentState == "complete"))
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

	private static bool GroupLinksUrlMatches(string currentUrl, string expectedUrl)
	{
		if (string.IsNullOrEmpty(currentUrl) || string.IsNullOrEmpty(expectedUrl))
		{
			return false;
		}
		if (currentUrl.StartsWith(expectedUrl, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		try
		{
			Uri current = new Uri(currentUrl);
			Uri expected = new Uri(expectedUrl);
			bool sameHost = string.Equals(current.Host, expected.Host, StringComparison.OrdinalIgnoreCase);
			bool relatedHost = sameHost
				|| current.Host.EndsWith("." + expected.Host, StringComparison.OrdinalIgnoreCase)
				|| expected.Host.EndsWith("." + current.Host, StringComparison.OrdinalIgnoreCase);
			if (relatedHost && string.Equals(current.AbsolutePath, expected.AbsolutePath, StringComparison.OrdinalIgnoreCase))
			{
				// Same host and path, but a pending navigation can still show the previous query's
				// page. When both URLs carry a query, require it to match.
				string currentQueryParam = GroupLinksQueryValue(current, "q");
				string expectedQueryParam = GroupLinksQueryValue(expected, "q");
				if (currentQueryParam.Length == 0 || expectedQueryParam.Length == 0 || string.Equals(currentQueryParam, expectedQueryParam, StringComparison.Ordinal))
				{
					return true;
				}
			}
			if (expected.Host.IndexOf("google.", StringComparison.OrdinalIgnoreCase) >= 0 && current.Host.IndexOf("google.", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				// Consent and captcha pages count as the loaded page.
				if (current.Host.StartsWith("consent.google.", StringComparison.OrdinalIgnoreCase)
					|| current.AbsolutePath.IndexOf("/sorry/", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
				// A country redirect (google.com.sa -> google.com) is the same page only when the
				// query and result offset match; this avoids matching the previous query's page
				// while the new navigation is still pending.
				string currentQuery = GroupLinksQueryValue(current, "q");
				string expectedQuery = GroupLinksQueryValue(expected, "q");
				string currentStart = GroupLinksQueryValue(current, "start");
				string expectedStart = GroupLinksQueryValue(expected, "start");
				if (currentQuery.Length > 0
					&& string.Equals(currentQuery, expectedQuery, StringComparison.Ordinal)
					&& string.Equals(currentStart.Length == 0 ? "0" : currentStart, expectedStart.Length == 0 ? "0" : expectedStart, StringComparison.Ordinal)
					&& string.Equals(current.AbsolutePath, expected.AbsolutePath, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	private static string GroupLinksQueryValue(Uri uri, string key)
	{
		string query = uri.Query ?? "";
		if (query.Length <= 1)
		{
			return "";
		}
		foreach (string pair in query.TrimStart('?').Split('&'))
		{
			int equals = pair.IndexOf('=');
			if (equals <= 0)
			{
				continue;
			}
			if (string.Equals(pair.Substring(0, equals), key, StringComparison.Ordinal))
			{
				return Uri.UnescapeDataString(pair.Substring(equals + 1));
			}
		}
		return "";
	}

	private static async Task<string> ExecuteGroupLinksStringAsync(WebView2 view, string script)
	{
		string raw = await view.ExecuteScriptAsync(script);
		try
		{
			return JsonConvert.DeserializeObject<string>(raw) ?? "";
		}
		catch (Exception)
		{
			return (raw ?? "").Trim('"');
		}
	}

	private async Task<JObject> ReadGroupLinksPageAsync(WebView2 view)
	{
		string script = "(function(){var out=[];var nodes=document.querySelectorAll('a[href]');for(var i=0;i<nodes.length;i++){var a=nodes[i];out.push({href:a.href||a.getAttribute('href')||'',text:(a.textContent||'').replace(/\\s+/g,' ').trim()});}var body=document.body?document.body.innerText:'';return JSON.stringify({url:location.href,title:document.title,body:body.slice(0,4000),links:out});})()";
		string json = await ExecuteGroupLinksStringAsync(view, script);
		if (string.IsNullOrWhiteSpace(json) || json == "null")
		{
			return new JObject();
		}
		return JObject.Parse(json);
	}

	private int ApplyGroupLinksPage(JObject page, string dork)
	{
		string pageUrl = page.Value<string>("url") ?? "";
		string pageTitle = page.Value<string>("title") ?? "";
		int added = 0;
		JArray links = page["links"] as JArray ?? new JArray();
		List<KeyValuePair<string, string>> candidates = new List<KeyValuePair<string, string>>();
		foreach (JToken token in links)
		{
			candidates.Add(new KeyValuePair<string, string>(ResolveGroupLinkHref(token.Value<string>("href") ?? ""), (token.Value<string>("text") ?? "").Trim()));
		}
		// Also catch invite links that appear as plain text in snippets instead of anchors.
		string body = page.Value<string>("body") ?? "";
		int index = 0;
		while (true)
		{
			index = body.IndexOf("chat.whatsapp.com/", index, StringComparison.OrdinalIgnoreCase);
			if (index < 0)
			{
				break;
			}
			candidates.Add(new KeyValuePair<string, string>(body.Substring(index), ""));
			index += "chat.whatsapp.com/".Length;
		}
		lock (groupLinksLock)
		{
			groupLinksPageUrl = pageUrl;
			groupLinksPageTitle = pageTitle;
			foreach (KeyValuePair<string, string> candidate in candidates)
			{
				string canonical = CanonicalGroupLink(candidate.Key);
				if (canonical.Length == 0 || !groupLinksSeen.Add(canonical))
				{
					continue;
				}
				groupLinksEntries.Add(new GroupLinksEntry
				{
					Link = canonical,
					Text = candidate.Value,
					PageUrl = pageUrl,
					PageTitle = pageTitle,
					Dork = dork
				});
				added++;
			}
		}
		return added;
	}

	private static bool GroupLinksBlocked(JObject page)
	{
		string url = page.Value<string>("url") ?? "";
		string title = page.Value<string>("title") ?? "";
		string body = page.Value<string>("body") ?? "";
		string titleLower = title.ToLowerInvariant();
		string bodyLower = body.ToLowerInvariant();
		// Definitive markers: the /sorry/ interstitial and the consent host.
		if (GroupLinksIsGoogleUrl(url))
		{
			if (url.IndexOf("/sorry/", StringComparison.OrdinalIgnoreCase) >= 0
				|| url.IndexOf("consent.google.", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		if (titleLower.IndexOf("before you continue", StringComparison.Ordinal) >= 0
			|| titleLower.IndexOf("unusual traffic", StringComparison.Ordinal) >= 0
			|| titleLower.IndexOf("too many requests", StringComparison.Ordinal) >= 0
			|| titleLower.IndexOf("قبل أن تتابع", StringComparison.Ordinal) >= 0)
		{
			return true;
		}
		if (bodyLower.IndexOf("unusual traffic from your computer network", StringComparison.Ordinal) >= 0
			|| bodyLower.IndexOf("our systems have detected unusual traffic", StringComparison.Ordinal) >= 0
			|| (bodyLower.IndexOf("automated queries", StringComparison.Ordinal) >= 0 && bodyLower.IndexOf("will be sent", StringComparison.Ordinal) >= 0)
			|| (bodyLower.IndexOf("not a robot", StringComparison.Ordinal) >= 0 && bodyLower.IndexOf("recaptcha", StringComparison.Ordinal) >= 0)
			|| bodyLower.IndexOf("verify you are human", StringComparison.Ordinal) >= 0
			|| bodyLower.IndexOf("لست روبوت", StringComparison.Ordinal) >= 0
			|| bodyLower.IndexOf("حركة غير طبيعية", StringComparison.Ordinal) >= 0
			|| bodyLower.IndexOf("حركة مرور غير طبيعية", StringComparison.Ordinal) >= 0)
		{
			return true;
		}
		return false;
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
			// Some directory pages wrap the invite link in a percent-encoded redirect.
			if (href.IndexOf('%') >= 0)
			{
				try
				{
					string decoded = Uri.UnescapeDataString(href);
					if (!string.Equals(decoded, href, StringComparison.Ordinal))
					{
						return CanonicalGroupLink(decoded);
					}
				}
				catch (Exception)
				{
				}
			}
			return "";
		}
		string rest = href.Substring(index + "chat.whatsapp.com/".Length).TrimStart();
		// Search snippets often render the URL as "chat.whatsapp.com › CODE"; skip those separators.
		while (rest.Length > 0 && (rest[0] == '›' || rest[0] == '»' || rest[0] == '/' || char.IsWhiteSpace(rest[0])))
		{
			rest = rest.Substring(1);
		}
		if (rest.StartsWith("invite/", StringComparison.OrdinalIgnoreCase))
		{
			rest = rest.Substring("invite/".Length);
		}
		// Invite codes are long alphanumeric tokens; stop at any other character so tracking suffixes never leak in.
		int end = 0;
		while (end < rest.Length && (char.IsLetterOrDigit(rest[end]) || rest[end] == '_' || rest[end] == '-'))
		{
			end++;
		}
		rest = rest.Substring(0, end);
		if (rest.Length < 10)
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
		List<GroupLinksDork> dorks;
		string query;
		lock (groupLinksLock)
		{
			entries = groupLinksEntries.ToList();
			dorks = groupLinksDorks.Select(dork => new GroupLinksDork { Query = dork.Query, Found = dork.Found, PagesDone = dork.PagesDone, Status = dork.Status }).ToList();
			query = groupLinksQuery;
		}
		if (entries.Count == 0)
		{
			throw new InvalidOperationException(GroupLinksText("Search the web and collect some links before exporting.", "ابحث في الويب واجمع بعض الروابط قبل التصدير."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = GroupLinksText("Save group links", "حفظ روابط المجموعات"),
				Filter = GroupLinksText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "GroupLinks.xlsx",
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
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add("Group Links");
			sheet.Cells[1, 1].Value = "#";
			sheet.Cells[1, 2].Value = GroupLinksText("Group link", "رابط المجموعة");
			sheet.Cells[1, 3].Value = GroupLinksText("Link text", "نص الرابط");
			sheet.Cells[1, 4].Value = GroupLinksText("Found on", "وُجد في");
			sheet.Cells[1, 5].Value = GroupLinksText("Page title", "عنوان الصفحة");
			sheet.Cells[1, 6].Value = GroupLinksText("Keyword", "الكلمة المفتاحية");
			sheet.Cells[1, 7].Value = GroupLinksText("Dork", "الاستعلام");
			for (int index = 0; index < entries.Count; index++)
			{
				GroupLinksEntry entry = entries[index];
				sheet.Cells[index + 2, 1].Value = index + 1;
				sheet.Cells[index + 2, 2].Value = entry.Link;
				sheet.Cells[index + 2, 3].Value = entry.Text;
				sheet.Cells[index + 2, 4].Value = entry.PageUrl;
				sheet.Cells[index + 2, 5].Value = entry.PageTitle;
				sheet.Cells[index + 2, 6].Value = query;
				sheet.Cells[index + 2, 7].Value = entry.Dork;
			}
			ExcelWorksheet log = package.Workbook.Worksheets.Add("Query Log");
			log.Cells[1, 1].Value = "#";
			log.Cells[1, 2].Value = GroupLinksText("Dork", "الاستعلام");
			log.Cells[1, 3].Value = GroupLinksText("Pages searched", "الصفحات المفحوصة");
			log.Cells[1, 4].Value = GroupLinksText("Links found", "الروابط الموجودة");
			for (int index = 0; index < dorks.Count; index++)
			{
				log.Cells[index + 2, 1].Value = index + 1;
				log.Cells[index + 2, 2].Value = dorks[index].Query;
				log.Cells[index + 2, 3].Value = dorks[index].PagesDone;
				log.Cells[index + 2, 4].Value = dorks[index].Found;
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
			groupLinksSeen.Clear();
			groupLinksDorks.Clear();
			groupLinksStatus = "idle";
			groupLinksQuery = "";
			groupLinksPageUrl = "";
			groupLinksPageTitle = "";
			groupLinksError = "";
			groupLinksCurrentDork = "";
			groupLinksCurrentPage = 0;
			groupLinksQueriesDone = 0;
			groupLinksQueriesTotal = 0;
			groupLinksEngine = "";
		}
		DisposeGroupLinksBrowser();
		return new WebCommandResult { Data = new { state = GroupLinksSnapshot() } };
	}

	private bool GroupLinksStopRequested()
	{
		lock (groupLinksLock)
		{
			return groupLinksStopRequested;
		}
	}

	private async Task<WebView2> EnsureGroupLinksViewAsync()
	{
		if (groupLinksBrowser != null && !groupLinksBrowser.IsDisposed)
		{
			WebView2 existing = groupLinksBrowser.webView2Configured;
			if (existing != null && !existing.IsDisposed && existing.CoreWebView2 != null)
			{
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
			throw new InvalidOperationException(GroupLinksText("Microsoft Edge WebView2 is required to run this tool.", "تتطلب هذه الأداة Microsoft Edge WebView2."));
		}
		if (groupLinksHost == null || groupLinksHost.IsDisposed)
		{
			// Off-screen host: the search browser runs hidden and never appears over WhatsApp.
			groupLinksHost = new Panel
			{
				Size = new Size(1280, 900),
				Location = new Point(-4000, -4000)
			};
			Controls.Add(groupLinksHost);
		}
		if (groupLinksBrowser == null || groupLinksBrowser.IsDisposed)
		{
			groupLinksBrowser = new BrowserForm
			{
				TopLevel = false,
				FormBorderStyle = FormBorderStyle.None,
				Dock = DockStyle.Fill
			};
			groupLinksHost.Controls.Add(groupLinksBrowser);
			groupLinksBrowser.Show();
		}
		WebView2 view = groupLinksBrowser.webView2Configured;
		if (view.CoreWebView2 == null)
		{
			if (groupLinksEnvironment == null)
			{
				// A dedicated profile keeps Google cookies away from the WhatsApp WebView profile.
				// Client hints are disabled so a rotated User-Agent is not contradicted by the real one.
				string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "WebView2-GroupLinks");
				Directory.CreateDirectory(userData);
				CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions("--disable-features=UserAgentClientHint");
				groupLinksEnvironment = await CoreWebView2Environment.CreateAsync(null, userData, options);
			}
			await view.EnsureCoreWebView2Async(groupLinksEnvironment);
		}
		if (view.CoreWebView2 == null)
		{
			throw new InvalidOperationException(GroupLinksText("The embedded browser could not start. Reinstall the WebView2 runtime and try again.", "تعذر تشغيل المتصفح المضمن. أعد تثبيت WebView2 ثم حاول مجددًا."));
		}
		view.TabStop = false;
		view.CoreWebView2.Settings.AreDevToolsEnabled = false;
		view.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
		view.CoreWebView2.Settings.IsStatusBarEnabled = false;
		return view;
	}

	private void DisposeGroupLinksBrowser()
	{
		if (groupLinksBrowser != null)
		{
			try
			{
				CoreWebView2 core = groupLinksBrowser.webView2Configured?.CoreWebView2;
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
				groupLinksBrowser.Dispose();
			}
			catch (Exception)
			{
			}
			groupLinksBrowser = null;
		}
		if (groupLinksHost != null)
		{
			try
			{
				Controls.Remove(groupLinksHost);
			}
			catch (Exception)
			{
			}
			try
			{
				groupLinksHost.Dispose();
			}
			catch (Exception)
			{
			}
			groupLinksHost = null;
		}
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
				keyword = groupLinksQuery,
				pageUrl = groupLinksPageUrl,
				pageTitle = groupLinksPageTitle,
				error = groupLinksError,
				language = groupLinksLanguage,
				maxPages = groupLinksMaxPages,
				cities = groupLinksCities.ToList(),
				cityCatalog = GroupLinksCityCatalog.Select(city => new { id = city.Id, ar = city.Arabic, en = city.English }).ToList(),
				currentDork = groupLinksCurrentDork,
				currentPage = groupLinksCurrentPage,
				queriesDone = groupLinksQueriesDone,
				queriesTotal = groupLinksQueriesTotal,
				engine = groupLinksEngine,
				count = groupLinksEntries.Count,
				dorks = groupLinksDorks.Select(dork => new { query = dork.Query, found = dork.Found, pages = dork.PagesDone, status = dork.Status }).ToList(),
				results = groupLinksEntries.Take(1000).Select(entry => new
				{
					link = entry.Link,
					text = entry.Text,
					page = entry.PageUrl,
					pageTitle = entry.PageTitle,
					dork = entry.Dork
				}).ToList()
			};
		}
	}
}
