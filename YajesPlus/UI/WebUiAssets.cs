using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace YajesPlus.UI;

/// <summary>
/// How the WebView2 windows (main workspace and activation) load the Web UI from the install folder, so an upgrade can
/// never show the previous version's screens:
///   - every page is opened as https://yajes.local/page.html?v=STAMP, where STAMP changes with each build
///     (version + the executable's build time, so even a same-version rebuild counts as new);
///   - the HTML documents themselves are served by the app with Cache-Control: no-store and their script and style
///     references rewritten to name?v=STAMP, so the browser cache can never hand back an older app.js or styles.css;
///   - when STAMP differs from the one the WebView2 profile last saw, the profile's HTTP disk cache is cleared once.
///     Only the cache: cookies, local storage and IndexedDB (settings, sign-ins) are kept. WhatsApp accounts use their
///     own profile folders and are not touched at all.
/// </summary>
internal static class WebUiAssets
{
	public const string HostName = "yajes.local";

	public const string Origin = "https://" + HostName + "/";

	private const string StampFileName = "yajes-webui-build.txt";

	private static readonly Regex AssetReference = new Regex("(\\s(?:src|href)=\")((?![a-z]+:|//|#)[^\"?#]+\\.(?:js|css|png|svg|ttf|woff2?))\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static string stamp;

	public static string Folder => Path.Combine(AppContext.BaseDirectory, "WebUI");

	/// <summary>The WebView2 profile shared by the workspace and the activation window.</summary>
	public static string DefaultUserDataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "WebView2");

	private const string BrowserArgumentsVariable = "WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS";

	// A ".local" name is first looked up on the network (multicast DNS), which costs about 2 s before the virtual host
	// mapping answers. Mapping the name to the loopback address up front makes that lookup instant.
	private const string HostResolverRule = "--host-resolver-rules=\"MAP " + HostName + " 127.0.0.1\"";

	private static bool browserArgumentsSet;

	private static Task<CoreWebView2Environment> prewarmed;

	private static string prewarmedFolder;

	/// <summary>
	/// Adds the host resolver rule to WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS for every WebView2 this process starts.
	/// WebView2 appends this variable to each environment's own arguments, so proxy and other per-profile switches are
	/// kept, and every environment on a shared profile gets the same arguments. Call before any WebView2 is created.
	/// </summary>
	public static void EnsureBrowserArguments()
	{
		if (browserArgumentsSet)
		{
			return;
		}
		browserArgumentsSet = true;
		try
		{
			string current = Environment.GetEnvironmentVariable(BrowserArgumentsVariable) ?? "";
			if (current.IndexOf("--host-resolver-rules", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return;
			}
			Environment.SetEnvironmentVariable(BrowserArgumentsVariable, (current.Trim() + " " + HostResolverRule).Trim());
		}
		catch (Exception ex)
		{
			Utils.LogError("WebUiAssets.BrowserArguments", ex);
		}
	}

	/// <summary>
	/// Starts creating the WebView2 environment for the shared profile while the rest of the app is still starting.
	/// Same folder and options (none) as the workspace and activation windows, which then reuse it. Never throws.
	/// </summary>
	public static void Prewarm()
	{
		if (prewarmed != null)
		{
			return;
		}
		EnsureBrowserArguments();
		try
		{
			string folder = DefaultUserDataFolder;
			Directory.CreateDirectory(folder);
			prewarmedFolder = folder;
			prewarmed = CoreWebView2Environment.CreateAsync(null, folder, null);
			// Observe a failure here so it is never reported as unobserved; the window then creates its own environment.
			prewarmed.ContinueWith(task => Utils.LogError("WebUiAssets.Prewarm", task.Exception), TaskContinuationOptions.OnlyOnFaulted);
			StartupStatus.Mark("WebView2 environment prewarm started");
		}
		catch (Exception ex)
		{
			prewarmed = null;
			Utils.LogError("WebUiAssets.Prewarm", ex);
		}
	}

	/// <summary>
	/// The environment for a Web UI window: the prewarmed one when it is for the same profile and started fine,
	/// otherwise a new one. Pass allowPrewarmed false on a recovery retry.
	/// </summary>
	public static async Task<CoreWebView2Environment> GetEnvironmentAsync(string userDataFolder, bool allowPrewarmed)
	{
		EnsureBrowserArguments();
		Task<CoreWebView2Environment> warm = prewarmed;
		if (allowPrewarmed && warm != null && SameFolder(userDataFolder, prewarmedFolder))
		{
			try
			{
				CoreWebView2Environment environment = await warm;
				if (environment != null)
				{
					return environment;
				}
			}
			catch (Exception)
			{
				prewarmed = null;
			}
		}
		return await CoreWebView2Environment.CreateAsync(null, userDataFolder, null);
	}

	private static bool SameFolder(string a, string b)
	{
		try
		{
			return !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b)
				&& string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static string Stamp
	{
		get
		{
			if (stamp == null)
			{
				string version = "0";
				long built = 0;
				try
				{
					version = Application.ProductVersion;
					built = File.GetLastWriteTimeUtc(Application.ExecutablePath).Ticks;
				}
				catch (Exception)
				{
				}
				stamp = Regex.Replace(version, "[^0-9A-Za-z.]", "") + "-" + (built / TimeSpan.TicksPerSecond).ToString("x");
			}
			return stamp;
		}
	}

	public static string PageUrl(string page, string query = null)
	{
		return Origin + page + "?v=" + Uri.EscapeDataString(Stamp) + (string.IsNullOrEmpty(query) ? "" : "&" + query);
	}

	/// <summary>Maps the Web UI folder, serves its documents uncached and clears an older build's cache. Never throws.</summary>
	public static async Task AttachAsync(CoreWebView2 core, string userDataFolder, string who)
	{
		await ClearStaleCacheAsync(core, userDataFolder, who);
		// Startup timing for support and the CI evidence: when the first page's HTML arrived and was parsed.
		bool contentMarked = false, domMarked = false;
		core.ContentLoading += (sender, e) =>
		{
			if (!contentMarked)
			{
				contentMarked = true;
				StartupStatus.Mark(who + ": page content loading");
			}
		};
		core.DOMContentLoaded += (sender, e) =>
		{
			if (!domMarked)
			{
				domMarked = true;
				StartupStatus.Mark(who + ": page DOM loaded");
			}
		};
		core.SetVirtualHostNameToFolderMapping(HostName, Folder, CoreWebView2HostResourceAccessKind.DenyCors);
		try
		{
			core.AddWebResourceRequestedFilter(Origin + "*", CoreWebView2WebResourceContext.Document);
			core.WebResourceRequested += (sender, e) => ServeDocument(core, e);
		}
		catch (Exception ex)
		{
			Utils.LogError("WebUiAssets.Filter", ex);
		}
	}

	private static async Task ClearStaleCacheAsync(CoreWebView2 core, string userDataFolder, string who)
	{
		string marker = Path.Combine(userDataFolder ?? "", StampFileName);
		string seen = "";
		try
		{
			if (File.Exists(marker))
			{
				seen = File.ReadAllText(marker).Trim();
			}
		}
		catch (Exception)
		{
		}
		if (string.Equals(seen, Stamp, StringComparison.Ordinal))
		{
			return;
		}
		Stopwatch watch = Stopwatch.StartNew();
		bool cleared = false;
		try
		{
			await core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache);
			cleared = true;
		}
		catch (Exception)
		{
			try
			{
				await core.CallDevToolsProtocolMethodAsync("Network.clearBrowserCache", "{}");
				cleared = true;
			}
			catch (Exception ex)
			{
				Utils.LogError("WebUiAssets.ClearCache", ex);
			}
		}
		StartupStatus.Mark(who + ": web UI cache " + (cleared ? "cleared" : "could not be cleared") + " for build " + Stamp + (seen.Length > 0 ? " (was " + seen + ")" : "") + " in " + watch.ElapsedMilliseconds + " ms");
		if (cleared)
		{
			try
			{
				File.WriteAllText(marker, Stamp);
			}
			catch (Exception)
			{
			}
		}
	}

	private static void ServeDocument(CoreWebView2 core, CoreWebView2WebResourceRequestedEventArgs e)
	{
		try
		{
			Uri uri = new Uri(e.Request.Uri);
			if (!string.Equals(uri.Host, HostName, StringComparison.OrdinalIgnoreCase) || !uri.AbsolutePath.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			string relative = Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
			string root = Path.GetFullPath(Folder) + Path.DirectorySeparatorChar;
			string file = Path.GetFullPath(Path.Combine(root, relative));
			if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
			{
				return;
			}
			string html = VersionAssets(File.ReadAllText(file, Encoding.UTF8));
			MemoryStream body = new MemoryStream(new UTF8Encoding(false).GetBytes(html));
			e.Response = core.Environment.CreateWebResourceResponse(body, 200, "OK", "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
		}
		catch (Exception ex)
		{
			// Fall back to the folder mapping for this request.
			Utils.LogError("WebUiAssets.Serve", ex);
		}
	}

	/// <summary>Adds ?v=STAMP to every local script, style and image reference in a page.</summary>
	public static string VersionAssets(string html)
	{
		string suffix = "?v=" + Uri.EscapeDataString(Stamp);
		return AssetReference.Replace(html ?? "", match => match.Groups[1].Value + match.Groups[2].Value + suffix + "\"");
	}
}
