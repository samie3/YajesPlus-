using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;

namespace YajesPlus.UI;

/// <summary>
/// How the WebView2 windows (main workspace and activation) load the Web UI from the install folder, so an upgrade can
/// never show the previous version's screens:
///   - every page is opened as https://yajes.localhost/page.html?v=STAMP, where STAMP changes with each build
///     (version + the executable's build time, so even a same-version rebuild counts as new);
///   - the HTML documents themselves are served by the app with Cache-Control: no-store and their script and style
///     references rewritten to name?v=STAMP, so the browser cache can never hand back an older app.js or styles.css;
///   - when STAMP differs from the one the WebView2 profile last saw, the profile's HTTP disk cache is cleared once.
///     Only the cache: cookies, local storage and IndexedDB (settings, sign-ins) are kept. WhatsApp accounts use their
///     own profile folders and are not touched at all.
/// </summary>
internal static class WebUiAssets
{
	// ".localhost" never goes to the network: no DNS (a ".local" name waited about 2 s on a multicast lookup before the
	// first page loaded) and never through a proxy. Until 1.0.11 the host was "yajes.local"; its local storage (settings,
	// onboarding, activity...) is copied over once by MigrateLegacyStorageAsync.
	public const string HostName = "yajes.localhost";

	public const string Origin = "https://" + HostName + "/";

	public const string LegacyHostName = "yajes.local";

	private const string LegacyOrigin = "https://" + LegacyHostName + "/";

	private const string MigratedFileName = "yajes-webui-origin.txt";

	// The copy runs behind the native start screen; it must stay short. After this many starts where the old storage
	// could not be read, it is given up (settings then start fresh) so no start ever waits on it again.
	private const int LegacyReadTimeoutMilliseconds = 3000;

	private const int LegacyMaxAttempts = 2;

	/// <summary>True for an address the Web UI windows may navigate to (the app's own pages, or the one-time migration page).</summary>
	public static bool IsAppUrl(string uri)
	{
		return !string.IsNullOrEmpty(uri)
			&& (uri.StartsWith(Origin, StringComparison.OrdinalIgnoreCase) || uri.StartsWith(LegacyOrigin, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>True while a window shows the one-time storage migration page of the old host.</summary>
	public static bool IsLegacyUrl(string uri)
	{
		return !string.IsNullOrEmpty(uri) && uri.StartsWith(LegacyOrigin, StringComparison.OrdinalIgnoreCase);
	}

	private const string StampFileName = "yajes-webui-build.txt";

	private static readonly Regex AssetReference = new Regex("(\\s(?:src|href)=\")((?![a-z]+:|//|#)[^\"?#]+\\.(?:js|css|png|svg|ttf|woff2?))\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static string stamp;

	public static string Folder => Path.Combine(AppContext.BaseDirectory, "WebUI");

	/// <summary>The WebView2 profile shared by the workspace and the activation window.</summary>
	public static string DefaultUserDataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "WebView2");

	private static Task<CoreWebView2Environment> prewarmed;

	private static string prewarmedFolder;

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
		await MigrateLegacyStorageAsync(core, userDataFolder, who);
		// Startup timing for support and the CI evidence: when the first page's HTML arrived and was parsed.
		bool contentMarked = false, domMarked = false;
		core.ContentLoading += (sender, e) =>
		{
			if (!contentMarked && !IsLegacyUrl(core.Source))
			{
				contentMarked = true;
				StartupStatus.Mark(who + ": page content loading");
			}
		};
		core.DOMContentLoaded += (sender, e) =>
		{
			if (!domMarked && !IsLegacyUrl(core.Source))
			{
				domMarked = true;
				StartupStatus.Mark(who + ": page DOM loaded");
			}
		};
	}

	/// <summary>
	/// Once per profile: copies the local storage of the old https://yajes.local origin to https://yajes.localhost.
	/// Opens an empty page on the old origin (no script of ours runs there), reads its local storage, and registers a script that
	/// writes each key the new origin does not have yet, the first time one of our pages loads. Skipped on a profile
	/// that never stored anything. Never throws; a failure only means settings start fresh.
	/// </summary>
	private static async Task MigrateLegacyStorageAsync(CoreWebView2 core, string userDataFolder, string who)
	{
		string marker = Path.Combine(userDataFolder ?? "", MigratedFileName);
		int attempt = 1;
		try
		{
			if (string.IsNullOrEmpty(userDataFolder))
			{
				return;
			}
			if (File.Exists(marker))
			{
				// "attempt N" = an earlier start could not read the old storage; anything else = done.
				Match earlier = Regex.Match(File.ReadAllText(marker).Trim(), "^attempt (\\d+)$");
				if (!earlier.Success)
				{
					return;
				}
				attempt = int.Parse(earlier.Groups[1].Value) + 1;
				if (attempt > LegacyMaxAttempts)
				{
					File.WriteAllText(marker, HostName);
					StartupStatus.Mark(who + ": local storage copy from " + LegacyHostName + " given up after " + LegacyMaxAttempts + " attempts");
					return;
				}
			}
		}
		catch (Exception)
		{
			return;
		}
		bool hasStorage = false;
		try
		{
			hasStorage = Directory.Exists(Path.Combine(userDataFolder, "EBWebView", "Default", "Local Storage"));
		}
		catch (Exception)
		{
		}
		if (hasStorage)
		{
			Stopwatch watch = Stopwatch.StartNew();
			int keys = -1;
			try
			{
				// An empty page in the window's own background colour is served for the old origin, so nothing shows.
				core.AddWebResourceRequestedFilter(LegacyOrigin + "*", CoreWebView2WebResourceContext.All);
				core.WebResourceRequested += ServeLegacyBlank;
				TaskCompletionSource<bool> loaded = new TaskCompletionSource<bool>();
				EventHandler<CoreWebView2NavigationCompletedEventArgs> onLoaded = (sender, e) => loaded.TrySetResult(e.IsSuccess);
				core.NavigationCompleted += onLoaded;
				string json = null;
				try
				{
					core.Navigate(LegacyOrigin + "storage-migration.html");
					Task first = await Task.WhenAny(loaded.Task, Task.Delay(LegacyReadTimeoutMilliseconds));
					if (first == loaded.Task && loaded.Task.Result)
					{
						Task<string> read = core.ExecuteScriptAsync("(function(){var o={};try{for(var i=0;i<localStorage.length;i++){var k=localStorage.key(i);o[k]=localStorage.getItem(k);}}catch(e){}return o;})()");
						if (await Task.WhenAny(read, Task.Delay(LegacyReadTimeoutMilliseconds)) == read)
						{
							json = read.Result;
						}
					}
					else
					{
						// Not loaded in time: stop it so it cannot finish later on top of the app's own page.
						try
						{
							core.Stop();
						}
						catch (Exception)
						{
						}
					}
				}
				finally
				{
					core.NavigationCompleted -= onLoaded;
				}
				keys = CountKeys(json);
				if (keys > 0)
				{
					await core.AddScriptToExecuteOnDocumentCreatedAsync(
						"(function(){try{if(location.host!==" + JsonConvert.SerializeObject(HostName) + ")return;"
						+ "if(localStorage.getItem('yajes.origin.migrated'))return;var d=" + json + ";"
						+ "Object.keys(d).forEach(function(k){if(localStorage.getItem(k)===null&&typeof d[k]==='string')localStorage.setItem(k,d[k]);});"
						+ "localStorage.setItem('yajes.origin.migrated','1');}catch(e){}})();");
				}
			}
			catch (Exception ex)
			{
				Utils.LogError("WebUiAssets.Migrate", ex);
			}
			finally
			{
				try
				{
					core.WebResourceRequested -= ServeLegacyBlank;
					core.RemoveWebResourceRequestedFilter(LegacyOrigin + "*", CoreWebView2WebResourceContext.All);
				}
				catch (Exception)
				{
				}
			}
			StartupStatus.Mark(who + ": local storage from " + LegacyHostName + " " + (keys < 0 ? "could not be read" : keys + " keys") + " in " + watch.ElapsedMilliseconds + " ms");
			if (keys < 0)
			{
				// Not read this time (for example the page did not load in time): try once more at the next start.
				try
				{
					File.WriteAllText(marker, "attempt " + attempt);
				}
				catch (Exception)
				{
				}
				return;
			}
		}
		try
		{
			File.WriteAllText(marker, HostName);
		}
		catch (Exception)
		{
		}
	}

	private static void ServeLegacyBlank(object sender, CoreWebView2WebResourceRequestedEventArgs e)
	{
		try
		{
			if (!IsLegacyUrl(e.Request.Uri) || !(sender is CoreWebView2 core))
			{
				return;
			}
			MemoryStream body = new MemoryStream(Encoding.UTF8.GetBytes("<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head><body style=\"margin:0;background:#f5f6f8\"></body></html>"));
			e.Response = core.Environment.CreateWebResourceResponse(body, 200, "OK", "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
		}
		catch (Exception ex)
		{
			Utils.LogError("WebUiAssets.Legacy", ex);
		}
	}

	private static int CountKeys(string json)
	{
		try
		{
			Newtonsoft.Json.Linq.JObject data = string.IsNullOrEmpty(json) ? null : Newtonsoft.Json.Linq.JObject.Parse(json);
			return data == null ? -1 : data.Count;
		}
		catch (Exception)
		{
			return -1;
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
