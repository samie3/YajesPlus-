using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HtmlAgilityPack;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using HtmlDocument = HtmlAgilityPack.HtmlDocument;

namespace HelloWhats;

public partial class WaSenderForm
{
	private sealed class WebContactRow
	{
		public string Link { get; set; }

		public string Value { get; set; }
	}

	private static readonly bool webContactsToolRegistered = RegisterToolCommands("web-contacts.", (form, type, payload) => form.ExecuteWebContactsCommand(type, payload));

	private static readonly Regex webContactsPhoneRegex = new Regex("(?:\\+)[0-9\\s.\\/-]{10,17}", RegexOptions.Compiled);

	private static readonly Regex webContactsEmailRegex = new Regex("[A-Za-z0-9._%+\\-]+@[A-Za-z0-9.\\-]+\\.[A-Za-z]{2,}", RegexOptions.Compiled);

	private const int WebContactsMaxRows = 5000;

	private readonly object webContactsSync = new object();

	private readonly List<string> webContactsUrls = new List<string>();

	private readonly List<WebContactRow> webContactsNumbers = new List<WebContactRow>();

	private readonly List<WebContactRow> webContactsEmails = new List<WebContactRow>();

	private readonly HashSet<string> webContactsNumberSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> webContactsEmailSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private CancellationTokenSource webContactsCancellation;

	private bool webContactsRunning;

	private int webContactsDepth = 30;

	private int webContactsRunId;

	private int webContactsSiteIndex;

	private int webContactsSiteTotal;

	private int webContactsPageIndex;

	private int webContactsPageTotal;

	private string webContactsCurrentUrl = "";

	private string webContactsStatus = "idle";

	private string webContactsLastError = "";

	private static string WebContactsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteWebContactsCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "web-contacts.state":
			return new WebCommandResult { Data = WebContactsState(payload) };
		case "web-contacts.add":
			return WebContactsAdd(WebContactsPayloadUrls(payload));
		case "web-contacts.paste":
			return WebContactsAdd(WebContactsSplitLines(payload.Value<string>("text")));
		case "web-contacts.clear":
			return WebContactsClear();
		case "web-contacts.start":
			return WebContactsStart(payload);
		case "web-contacts.stop":
			return WebContactsStop();
		case "web-contacts.export":
			return WebContactsExport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object WebContactsState(JObject payload)
	{
		bool includeResults = payload == null || (payload.Value<bool?>("results") ?? true);
		lock (webContactsSync)
		{
			List<object> numbers = includeResults
				? webContactsNumbers.Select(row => (object)new { link = row.Link, value = row.Value }).ToList()
				: null;
			List<object> emails = includeResults
				? webContactsEmails.Select(row => (object)new { link = row.Link, value = row.Value }).ToList()
				: null;
			return new
			{
				urls = new List<string>(webContactsUrls),
				depth = webContactsDepth,
				running = webContactsRunning,
				status = webContactsStatus,
				lastError = webContactsLastError,
				progress = new
				{
					siteIndex = webContactsSiteIndex,
					siteTotal = webContactsSiteTotal,
					pageIndex = webContactsPageIndex,
					pageTotal = webContactsPageTotal,
					url = webContactsCurrentUrl
				},
				counts = new
				{
					numbers = webContactsNumbers.Count,
					emails = webContactsEmails.Count
				},
				resultsIncluded = includeResults,
				numbers = numbers,
				emails = emails
			};
		}
	}

	private WebCommandResult WebContactsAdd(List<string> urls)
	{
		int added = 0;
		int duplicates = 0;
		int invalid = 0;
		lock (webContactsSync)
		{
			if (webContactsRunning)
			{
				throw new InvalidOperationException(WebContactsText("Stop the scan before changing the website list.", "أوقف الفحص قبل تعديل قائمة المواقع."));
			}
			HashSet<string> seen = new HashSet<string>(webContactsUrls, StringComparer.OrdinalIgnoreCase);
			foreach (string raw in urls)
			{
				string url = WebContactsNormalizeUrl(raw);
				if (url.Length == 0)
				{
					invalid++;
					continue;
				}
				if (!seen.Add(url))
				{
					duplicates++;
					continue;
				}
				webContactsUrls.Add(url);
				added++;
			}
		}
		return new WebCommandResult
		{
			Data = new
			{
				added = added,
				duplicates = duplicates,
				invalid = invalid,
				state = WebContactsState(null)
			}
		};
	}

	private WebCommandResult WebContactsClear()
	{
		CancellationTokenSource cancellation;
		lock (webContactsSync)
		{
			webContactsRunId++;
			cancellation = webContactsCancellation;
			webContactsCancellation = null;
			webContactsRunning = false;
			webContactsStatus = "idle";
			webContactsCurrentUrl = "";
			webContactsLastError = "";
			webContactsSiteIndex = 0;
			webContactsSiteTotal = 0;
			webContactsPageIndex = 0;
			webContactsPageTotal = 0;
			webContactsUrls.Clear();
			webContactsNumbers.Clear();
			webContactsEmails.Clear();
			webContactsNumberSet.Clear();
			webContactsEmailSet.Clear();
		}
		if (cancellation != null)
		{
			try
			{
				cancellation.Cancel();
			}
			catch (ObjectDisposedException)
			{
			}
		}
		return new WebCommandResult { Data = new { state = WebContactsState(null) } };
	}

	private WebCommandResult WebContactsStart(JObject payload)
	{
		int depth = Math.Max(0, Math.Min(1000, payload.Value<int?>("depth") ?? webContactsDepth));
		List<string> urls;
		CancellationTokenSource cancellation = new CancellationTokenSource();
		int runId;
		lock (webContactsSync)
		{
			if (webContactsRunning)
			{
				throw new InvalidOperationException(WebContactsText("A scan is already running.", "الفحص يعمل بالفعل."));
			}
			if (webContactsUrls.Count == 0)
			{
				throw new InvalidOperationException(WebContactsText("Add at least one website address first.", "أضف عنوان موقع واحدًا على الأقل أولًا."));
			}
			if (webContactsCancellation != null)
			{
				try
				{
					webContactsCancellation.Dispose();
				}
				catch (ObjectDisposedException)
				{
				}
				webContactsCancellation = null;
			}
			webContactsDepth = depth;
			webContactsCancellation = cancellation;
			webContactsRunning = true;
			webContactsStatus = "running";
			webContactsLastError = "";
			webContactsRunId++;
			runId = webContactsRunId;
			webContactsSiteIndex = 0;
			webContactsSiteTotal = webContactsUrls.Count;
			webContactsPageIndex = 0;
			webContactsPageTotal = 0;
			webContactsCurrentUrl = "";
			urls = new List<string>(webContactsUrls);
		}
		_ = Task.Run(() => RunWebContacts(runId, urls, depth, cancellation));
		return new WebCommandResult { Data = new { state = WebContactsState(null) } };
	}

	private WebCommandResult WebContactsStop()
	{
		lock (webContactsSync)
		{
			if (!webContactsRunning)
			{
				throw new InvalidOperationException(WebContactsText("No scan is running.", "لا يوجد فحص قيد التشغيل."));
			}
			webContactsStatus = "stopping";
			if (webContactsCancellation != null)
			{
				try
				{
					webContactsCancellation.Cancel();
				}
				catch (ObjectDisposedException)
				{
				}
			}
		}
		return new WebCommandResult { Data = new { state = WebContactsState(null) } };
	}

	private void RunWebContacts(int runId, List<string> urls, int depth, CancellationTokenSource cancellation)
	{
		CancellationToken token = cancellation.Token;
		string finalStatus = "completed";
		try
		{
			try
			{
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
			}
			catch (Exception)
			{
			}
			foreach (string url in urls)
			{
				token.ThrowIfCancellationRequested();
				string mainLink = WebContactsMainLink(url);
				lock (webContactsSync)
				{
					webContactsSiteIndex++;
					webContactsPageIndex = 0;
					webContactsPageTotal = 0;
					webContactsCurrentUrl = mainLink;
				}
				try
				{
					HtmlDocument mainDocument = WebContactsLoad(mainLink);
					if (mainDocument == null)
					{
						continue;
					}
					List<string> subLinks = new List<string> { mainLink };
					WebContactsCollectLinks(mainDocument, mainLink, subLinks);
					List<string> pages = depth > 0 && subLinks.Count > depth ? subLinks.Take(depth).ToList() : subLinks;
					lock (webContactsSync)
					{
						webContactsPageTotal = pages.Count;
					}
					int pageIndex = 0;
					foreach (string page in pages)
					{
						token.ThrowIfCancellationRequested();
						pageIndex++;
						lock (webContactsSync)
						{
							webContactsPageIndex = pageIndex;
							webContactsCurrentUrl = page;
						}
						HtmlDocument document = string.Equals(page, mainLink, StringComparison.OrdinalIgnoreCase) ? mainDocument : WebContactsLoad(page);
						if (document == null)
						{
							continue;
						}
						WebContactsExtract(runId, token, page, document);
					}
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					Utils.LogError("WebContacts", ex);
				}
			}
		}
		catch (OperationCanceledException)
		{
			finalStatus = "stopped";
		}
		catch (Exception ex)
		{
			finalStatus = "failed";
			lock (webContactsSync)
			{
				webContactsLastError = ex.Message;
			}
			Utils.LogError("WebContacts", ex);
		}
		finally
		{
			lock (webContactsSync)
			{
				if (runId == webContactsRunId)
				{
					webContactsRunning = false;
					webContactsStatus = finalStatus;
					webContactsCurrentUrl = "";
					if (webContactsCancellation == cancellation)
					{
						webContactsCancellation = null;
					}
				}
			}
			cancellation.Dispose();
		}
	}

	private void WebContactsExtract(int runId, CancellationToken token, string link, HtmlDocument document)
	{
		string html;
		try
		{
			html = document.DocumentNode.OuterHtml ?? "";
		}
		catch (Exception)
		{
			return;
		}
		html = html.Replace("(", "").Replace(")", "").Replace(" ...", ".")
			.Replace("Tel: ", "Tel: +").Replace("Tel.: ", "Tel.: +")
			.Replace("call ", "call +").Replace("Phone :", "").Replace("++", "+");
		Match phone = webContactsPhoneRegex.Match(html);
		while (phone.Success)
		{
			token.ThrowIfCancellationRequested();
			string value = phone.Value.Trim();
			if (value.Count(char.IsDigit) > 7)
			{
				WebContactsAddRow(webContactsNumbers, webContactsNumberSet, link, value, runId);
			}
			phone = phone.NextMatch();
		}
		foreach (string line in html.Split('\n'))
		{
			if (line.IndexOf(";base64,", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				continue;
			}
			Match email = webContactsEmailRegex.Match(line);
			while (email.Success)
			{
				token.ThrowIfCancellationRequested();
				string value = email.Value.Trim().TrimEnd('.', ',', ';', ':');
				if (Utils.IsValidEmail(value) && !WebContactsLooksLikeAsset(value))
				{
					WebContactsAddRow(webContactsEmails, webContactsEmailSet, link, value, runId);
				}
				email = email.NextMatch();
			}
		}
	}

	private void WebContactsAddRow(List<WebContactRow> rows, HashSet<string> seen, string link, string value, int runId)
	{
		lock (webContactsSync)
		{
			if (runId != webContactsRunId || rows.Count >= WebContactsMaxRows || !seen.Add(value))
			{
				return;
			}
			rows.Add(new WebContactRow { Link = link, Value = value });
		}
	}

	private WebCommandResult WebContactsExport(JObject payload)
	{
		string kind = (payload.Value<string>("kind") ?? "numbers").ToLowerInvariant();
		bool emails = kind == "emails";
		if (!emails && kind != "numbers")
		{
			throw new InvalidOperationException(WebContactsText("Choose which table to export.", "اختر الجدول المطلوب تصديره."));
		}
		List<WebContactRow> rows;
		lock (webContactsSync)
		{
			rows = (emails ? webContactsEmails : webContactsNumbers).ToList();
		}
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(WebContactsText("There is nothing to export yet.", "لا يوجد ما يمكن تصديره بعد."));
		}
		string path = payload.Value<string>("path") ?? "";
		if (string.IsNullOrWhiteSpace(path))
		{
			using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = WebContactsText(emails ? "Export email addresses" : "Export phone numbers", emails ? "تصدير عناوين البريد" : "تصدير أرقام الهاتف"),
				Filter = WebContactsText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = emails ? "WebExtract_Emails.xlsx" : "WebExtract_Numbers.xlsx",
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
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add(emails ? "Emails" : "Numbers");
			sheet.Cells[1, 1].Value = Strings.Link;
			sheet.Cells[1, 2].Value = emails ? Strings.EmailId : Strings.Number;
			for (int index = 0; index < rows.Count; index++)
			{
				sheet.Cells[index + 2, 1].Value = rows[index].Link;
				sheet.Cells[index + 2, 2].Value = rows[index].Value;
			}
			package.SaveAs(new FileInfo(path));
		}
		return new WebCommandResult { Data = new { cancelled = false, path = path, exported = rows.Count } };
	}

	private static HtmlDocument WebContactsLoad(string url)
	{
		try
		{
			HtmlWeb web = new HtmlWeb();
			web.PreRequest = delegate(HttpWebRequest request)
			{
				request.Timeout = 6000;
				request.ReadWriteTimeout = 6000;
				request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36 YajesPlus";
				return true;
			};
			return web.Load(url);
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void WebContactsCollectLinks(HtmlDocument document, string mainLink, List<string> subLinks)
	{
		HtmlNodeCollection anchors = document.DocumentNode.SelectNodes("//a[@href]");
		if (anchors == null)
		{
			return;
		}
		Uri baseUri = null;
		try
		{
			baseUri = new Uri(mainLink);
		}
		catch (UriFormatException)
		{
		}
		HashSet<string> seen = new HashSet<string>(subLinks, StringComparer.OrdinalIgnoreCase);
		foreach (HtmlNode anchor in anchors)
		{
			string href = (anchor.GetAttributeValue("href", "") ?? "").Trim();
			if (href.Length == 0 || href.StartsWith("#", StringComparison.Ordinal))
			{
				continue;
			}
			string lower = href.ToLowerInvariant();
			if (lower.StartsWith("javascript:") || lower.StartsWith("mailto:") || lower.StartsWith("tel:") || lower.StartsWith("data:"))
			{
				continue;
			}
			Uri link = null;
			if (Uri.TryCreate(href, UriKind.Absolute, out Uri absolute))
			{
				link = absolute;
			}
			else if (baseUri != null && Uri.TryCreate(baseUri, href, out Uri combined))
			{
				link = combined;
			}
			if (link == null || (link.Scheme != Uri.UriSchemeHttp && link.Scheme != Uri.UriSchemeHttps))
			{
				continue;
			}
			if (baseUri != null && !string.Equals(link.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string value = link.AbsoluteUri;
			if (seen.Add(value))
			{
				subLinks.Add(value);
			}
		}
	}

	private static string WebContactsMainLink(string url)
	{
		string text = (url ?? "").Trim();
		if (text.Length == 0)
		{
			return text;
		}
		try
		{
			text = new Uri(text).GetLeftPart(UriPartial.Path);
		}
		catch (UriFormatException)
		{
		}
		if (!text.EndsWith("/", StringComparison.Ordinal))
		{
			int lastSlash = text.LastIndexOf('/');
			int lastDot = text.LastIndexOf('.');
			if (lastDot < lastSlash)
			{
				text += "/";
			}
		}
		return text;
	}

	private static string WebContactsNormalizeUrl(string raw)
	{
		string text = (raw ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		if (text.IndexOf("://", StringComparison.Ordinal) < 0)
		{
			text = "https://" + text;
		}
		if (!Uri.TryCreate(text, UriKind.Absolute, out Uri uri))
		{
			return "";
		}
		if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
		{
			return "";
		}
		return uri.AbsoluteUri;
	}

	private static List<string> WebContactsPayloadUrls(JObject payload)
	{
		List<string> list = new List<string>();
		JToken token = payload["urls"];
		if (token == null)
		{
			return list;
		}
		if (token is JArray array)
		{
			foreach (JToken item in array)
			{
				list.AddRange(WebContactsSplitLines(item == null ? "" : item.ToString()));
			}
			return list;
		}
		list.AddRange(WebContactsSplitLines(token.ToString()));
		return list;
	}

	private static List<string> WebContactsSplitLines(string text)
	{
		List<string> list = new List<string>();
		foreach (string line in (text ?? "").Split('\n'))
		{
			string item = line.Replace("\r", "").Trim();
			if (item.Length > 0)
			{
				list.Add(item);
			}
		}
		return list;
	}

	private static bool WebContactsLooksLikeAsset(string value)
	{
		string lower = value.ToLowerInvariant();
		string[] endings = { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".ico", ".css", ".js", ".bmp" };
		foreach (string ending in endings)
		{
			if (lower.EndsWith(ending, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
