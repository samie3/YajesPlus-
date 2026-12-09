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

namespace HelloWhats;

public partial class WaSenderForm
{
	private static readonly bool socialFinderCommandsRegistered = RegisterToolCommands("social-finder.", (form, type, payload) => form.ExecuteSocialFinderCommand(type, payload));

	private const int SocialFinderMaxPages = 100;

	private const int SocialFinderMaxWebRows = 2000;

	// Same DOM extraction used by the legacy SocialMediaExtractor form.
	private const string SocialFinderExtractScript = @"
(function() {
    var results = [];
    var items = document.querySelectorAll('div.g');
    if (items.length === 0) items = document.querySelectorAll('div[data-hveid]');
    if (items.length === 0) items = document.querySelectorAll('div.Gx5Zad');
    items.forEach(function(item) {
        var titleParams = item.querySelector('h3');
        var linkParams = item.querySelector('a');
        if (titleParams && linkParams) {
            results.push({
                title: titleParams.innerText,
                info: item.innerText,
                link: linkParams.href
            });
        }
    });
    return JSON.stringify(results);
})();
";

	private static readonly Regex SocialFinderMobilePattern = new Regex("(?:\\+)[0-9\\s.\\/-]{10,17}", RegexOptions.Compiled);

	private static readonly Regex SocialFinderEmailPattern = new Regex("(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*|\"(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21\\x23-\\x5b\\x5d-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])*\")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?|\\[(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?|[a-z0-9-]*[a-z0-9]:(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21-\\x5a\\x53-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])+)\\])", RegexOptions.Compiled);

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

	private int socialFinderPauseFrom = 7;

	private int socialFinderPauseTo = 14;

	private string socialFinderSearchUrl = "";

	private JObject socialFinderConfig;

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
			config = socialFinderConfig ?? new JObject()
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
		int pauseFrom = Clamp(payload.Value<int?>("pauseFrom") ?? 7, 0, 3600);
		int pauseTo = Clamp(payload.Value<int?>("pauseTo") ?? 14, 0, 3600);
		if (pauseTo < pauseFrom)
		{
			pauseTo = pauseFrom;
		}

		List<string> terms = new List<string>();
		SocialFinderAddTerms(terms, keywords);
		SocialFinderAddTerms(terms, mobile);
		SocialFinderAddTerms(terms, emails);
		if (!string.IsNullOrWhiteSpace(location))
		{
			terms.Add("\"" + SocialFinderSanitize(location) + "\"");
		}
		if (terms.Count == 0)
		{
			throw new InvalidOperationException(SocialFinderText("Add at least one keyword.", "أضف كلمة مفتاحية واحدة على الأقل."));
		}

		string site = string.IsNullOrWhiteSpace(source) ? "" : "+site:" + source;
		socialFinderSearchUrl = "https://www.google.com/search?q=" + string.Join("+AND+", terms) + site + "&start=";
		socialFinderPauseFrom = pauseFrom;
		socialFinderPauseTo = pauseTo;
		socialFinderConfig = new JObject
		{
			["keywords"] = keywords,
			["mobile"] = mobile,
			["location"] = location,
			["source"] = source,
			["emails"] = emails,
			["pauseFrom"] = pauseFrom,
			["pauseTo"] = pauseTo
		};
		socialFinderResults.Clear();
		socialFinderPages = 0;
		socialFinderError = "";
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
		socialFinderStatus = "idle";
		socialFinderConfig = null;
		socialFinderSearchUrl = "";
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
			using SaveFileDialog dialog = new SaveFileDialog
			{
				Title = SocialFinderText("Export social media results", "تصدير نتائج البحث"),
				Filter = SocialFinderText("Excel file (*.xlsx)|*.xlsx", "ملف Excel (*.xlsx)|*.xlsx"),
				FileName = "SocialMediaData.xlsx",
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

	private static void SocialFinderAddTerms(List<string> terms, string text)
	{
		foreach (string line in (text ?? "").Split('\n'))
		{
			string word = line.Trim();
			if (word.Length == 0)
			{
				continue;
			}
			terms.Add("\"" + SocialFinderSanitize(word) + "\"");
		}
	}

	private static string SocialFinderSanitize(string word)
	{
		return (word ?? "").Trim().Replace("\r", "").Replace("+", "%2B").Replace(" ", "+");
	}

	private async Task RunSocialFinderAsync(int runId, CancellationToken token)
	{
		try
		{
			WebView2 view = await EnsureSocialFinderBrowserAsync();
			int pageIndex = 0;
			Random random = new Random();
			for (int page = 1; page <= SocialFinderMaxPages; page++)
			{
				token.ThrowIfCancellationRequested();
				if (runId != socialFinderRunId)
				{
					return;
				}
				socialFinderPages = page;
				string url = socialFinderSearchUrl + pageIndex;
				if (!await SocialFinderNavigateAsync(view, url, token))
				{
					throw new InvalidOperationException(SocialFinderText("The search page could not be loaded. Check your internet connection.", "تعذر تحميل صفحة البحث. تحقق من اتصال الإنترنت."));
				}
				await SocialFinderWaitReadyAsync(view, token);
				if (runId != socialFinderRunId)
				{
					return;
				}
				List<DataResultModel> rows = await SocialFinderParseAsync(view, token);
				if (runId != socialFinderRunId)
				{
					return;
				}
				pageIndex += 10;
				if (rows.Count == 0)
				{
					string html = await SocialFinderGetHtmlAsync(view, token);
					if (runId != socialFinderRunId)
					{
						return;
					}
					if (SocialFinderLooksBlocked(html))
					{
						socialFinderStatus = "blocked";
						socialFinderError = SocialFinderText("Google blocked the search. Wait a while and try again.", "حجب Google البحث. انتظر قليلًا ثم أعد المحاولة.");
						return;
					}
					if (!html.Contains("nBDE1b") && !html.Contains("G5eFlf"))
					{
						socialFinderStatus = "finished";
						return;
					}
				}
				else
				{
					socialFinderResults.AddRange(rows);
				}
				int min = Math.Max(0, socialFinderPauseFrom) * 1000;
				int max = Math.Max(min, socialFinderPauseTo * 1000);
				int delay = min == max ? min : random.Next(min, max);
				if (delay > 0)
				{
					await Task.Delay(delay, token);
				}
			}
			if (runId == socialFinderRunId)
			{
				socialFinderStatus = "finished";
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
		}
	}

	private async Task<WebView2> EnsureSocialFinderBrowserAsync()
	{
		if (socialFinderBrowser != null && !socialFinderBrowser.IsDisposed)
		{
			WebView2 existing = socialFinderBrowser.webView2Configured;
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
		catch (Exception)
		{
			return "";
		}
	}

	private async Task<List<DataResultModel>> SocialFinderParseAsync(WebView2 view, CancellationToken token)
	{
		List<DataResultModel> rows = new List<DataResultModel>();
		string scriptResult = "";
		try
		{
			scriptResult = await SocialFinderScriptAsync(view, SocialFinderExtractScript, token);
		}
		catch (Exception)
		{
			return rows;
		}
		if (string.IsNullOrWhiteSpace(scriptResult) || scriptResult == "null")
		{
			return rows;
		}
		List<Dictionary<string, string>> items;
		try
		{
			string json = JsonSerializer.Deserialize<string>(scriptResult) ?? "";
			if (string.IsNullOrWhiteSpace(json) || json == "null")
			{
				return rows;
			}
			items = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json);
		}
		catch (Exception)
		{
			return rows;
		}
		if (items == null)
		{
			return rows;
		}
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
				rows.Add(row);
			}
		}
		return rows;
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

	private static bool SocialFinderLooksBlocked(string html)
	{
		if (string.IsNullOrEmpty(html))
		{
			return false;
		}
		string lower = html.ToLowerInvariant();
		return lower.Contains("unusual traffic") || lower.Contains("our systems have detected") || lower.Contains("recaptcha") || lower.Contains("/sorry/");
	}
}
