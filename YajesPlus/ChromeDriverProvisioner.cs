using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

internal static class ChromeDriverProvisioner
{
	private static readonly object Gate = new object();

	private static bool attempted;

	private static string resolvedFolder;

	public static string EnsureDriverFolder()
	{
		return EnsureDriverFolder(allowDownload: true);
	}

	/// <summary>
	/// Picks the chromedriver that matches the installed Chrome. With <paramref name="allowDownload"/> false (app start)
	/// nothing is downloaded: the driver is fetched only when a Chrome based tool actually needs it.
	/// </summary>
	public static string EnsureDriverFolder(bool allowDownload)
	{
		lock (Gate)
		{
			if (attempted && !string.IsNullOrWhiteSpace(resolvedFolder))
			{
				return resolvedFolder;
			}
			attempted = true;
			// Not Config.GetChromeDriverFolder(): it copies "chromedriver.exe" from the working directory and throws
			// when it is not there (the bundled driver lives in drivers\), which stopped provisioning on new installs.
			string driverFolder = SysFilesBootstrap.SysFolder;
			Directory.CreateDirectory(driverFolder);
			string installedChrome = FindChrome();
			int chromeMajor = MajorVersion(installedChrome);
			string target = Path.Combine(driverFolder, "chromedriver.exe");
			string bundled = Path.Combine(AppContext.BaseDirectory, "drivers", "chromedriver.exe");
			if (chromeMajor > 0 && MajorVersion(target) == chromeMajor)
			{
				resolvedFolder = driverFolder;
				return resolvedFolder;
			}
			if (chromeMajor > 0 && MajorVersion(bundled) == chromeMajor)
			{
				if (TryCopy(bundled, target))
				{
					resolvedFolder = driverFolder;
					return resolvedFolder;
				}
				resolvedFolder = Path.GetDirectoryName(bundled);
				return resolvedFolder;
			}
			if (!allowDownload)
			{
				// Nothing chosen yet: the first real use runs this again with downloads allowed.
				attempted = false;
				return File.Exists(target) ? driverFolder : (File.Exists(bundled) ? Path.GetDirectoryName(bundled) : driverFolder);
			}
			try
			{
				Directory.CreateDirectory(driverFolder);
				string downloaded = DownloadDriver(chromeMajor);
				if (!string.IsNullOrWhiteSpace(downloaded) && TryCopy(downloaded, target))
				{
					resolvedFolder = driverFolder;
					return resolvedFolder;
				}
			}
			catch (Exception ex)
			{
				Utils.LogError("ChromeDriverProvisioner", ex);
			}
			if (File.Exists(target))
			{
				resolvedFolder = driverFolder;
			}
			else if (File.Exists(bundled))
			{
				resolvedFolder = Path.GetDirectoryName(bundled);
			}
			else
			{
				resolvedFolder = driverFolder;
			}
			return resolvedFolder;
		}
	}

	private static int refreshing;

	/// <summary>
	/// Forgets the cached choice and provisions again, so a driver that stopped matching an updated Chrome is replaced.
	/// Returns true when the driver in use now has the same major version as the installed Chrome.
	/// </summary>
	public static bool Refresh()
	{
		string folder;
		lock (Gate)
		{
			attempted = false;
			resolvedFolder = null;
			folder = EnsureDriverFolder();
		}
		int chromeMajor = MajorVersion(FindChrome());
		return chromeMajor > 0 && MajorVersion(Path.Combine(folder ?? "", "chromedriver.exe")) == chromeMajor;
	}

	/// <summary>Runs <see cref="Refresh"/> on a background thread. Returns false when a refresh is already running.</summary>
	public static bool RefreshInBackground(Action<bool> done)
	{
		if (Interlocked.CompareExchange(ref refreshing, 1, 0) != 0)
		{
			return false;
		}
		ThreadPool.QueueUserWorkItem(delegate
		{
			bool ok = false;
			try
			{
				ok = Refresh();
			}
			catch (Exception ex)
			{
				Utils.LogError("ChromeDriverProvisioner.Refresh", ex);
			}
			finally
			{
				Interlocked.Exchange(ref refreshing, 0);
			}
			done?.Invoke(ok);
		});
		return true;
	}

	private static string FindChrome()
	{
		try
		{
			string registry = Convert.ToString(Microsoft.Win32.Registry.GetValue(
				@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe", null, null));
			if (!string.IsNullOrWhiteSpace(registry) && File.Exists(registry))
			{
				return registry;
			}
		}
		catch (Exception)
		{
		}
		string[] candidates =
		{
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "Application", "chrome.exe")
		};
		foreach (string candidate in candidates)
		{
			if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
			{
				return candidate;
			}
		}
		return "";
	}

	private static int MajorVersion(string executable)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
			{
				return 0;
			}
			string version = FileVersionInfo.GetVersionInfo(executable).FileVersion ?? "";
			string first = version.Split('.')[0];
			return int.TryParse(first, out int major) ? major : 0;
		}
		catch (Exception)
		{
			return 0;
		}
	}

	private static bool TryCopy(string source, string target)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(target));
			if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
			File.Copy(source, target, overwrite: true);
			return File.Exists(target);
		}
		catch (Exception ex)
		{
			Utils.LogError("ChromeDriverProvisioner.Copy", ex);
			return false;
		}
	}

	private static string DownloadDriver(int chromeMajor)
	{
		if (chromeMajor <= 0)
		{
			return "";
		}
		string json = HttpGet("https://googlechromelabs.github.io/chrome-for-testing/last-known-good-versions-with-downloads.json", 10000);
		string url = "";
		if (!string.IsNullOrWhiteSpace(json))
		{
			JObject root = JObject.Parse(json);
			JObject stable = root["channels"]?["Stable"] as JObject;
			string stableVersion = Convert.ToString(stable?["version"]);
			if (stable != null && stableVersion.StartsWith(chromeMajor + ".", StringComparison.Ordinal))
			{
				url = FindDriverUrl(stable);
			}
		}
		if (string.IsNullOrWhiteSpace(url))
		{
			string allJson = HttpGet("https://googlechromelabs.github.io/chrome-for-testing/known-good-versions-with-downloads.json", 15000);
			if (!string.IsNullOrWhiteSpace(allJson))
			{
				JObject root = JObject.Parse(allJson);
				JArray versions = root["versions"] as JArray;
				if (versions != null)
				{
					for (int i = versions.Count - 1; i >= 0; i--)
					{
						JObject item = versions[i] as JObject;
						string version = Convert.ToString(item?["version"]);
						if (!version.StartsWith(chromeMajor + ".", StringComparison.Ordinal))
						{
							continue;
						}
						url = FindDriverUrl(item);
						if (!string.IsNullOrWhiteSpace(url))
						{
							break;
						}
					}
				}
			}
		}
		if (string.IsNullOrWhiteSpace(url))
		{
			return "";
		}
		// Google publishes no checksum for these files and chromedriver.exe is not code-signed, so no SHA-256 can be
		// pinned for a driver that follows the user's Chrome. What is enforced: https, Chrome for Testing on Google's own
		// storage only, and the storage's MD5 (x-goog-hash) must match the bytes received.
		if (!AuditRules.IsTrustedDriverUrl(url))
		{
			Utils.LogError("ChromeDriverProvisioner", new InvalidOperationException("Refused driver download from an unexpected address: " + url));
			return "";
		}
		string tempZip = Path.Combine(Path.GetTempPath(), "yajes-chromedriver-" + Guid.NewGuid().ToString("N") + ".zip");
		string tempDir = Path.Combine(Path.GetTempPath(), "yajes-chromedriver-" + Guid.NewGuid().ToString("N"));
		try
		{
			DownloadFile(url, tempZip);
			ZipFile.ExtractToDirectory(tempZip, tempDir);
			foreach (string file in Directory.GetFiles(tempDir, "chromedriver.exe", SearchOption.AllDirectories))
			{
				return file;
			}
			return "";
		}
		finally
		{
			try
			{
				if (File.Exists(tempZip))
				{
					File.Delete(tempZip);
				}
				if (Directory.Exists(tempDir))
				{
					Directory.Delete(tempDir, recursive: true);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private static string FindDriverUrl(JObject item)
	{
		JArray downloads = item?["downloads"]?["chromedriver"] as JArray;
		if (downloads == null)
		{
			return "";
		}
		foreach (JObject download in downloads)
		{
			if (Convert.ToString(download["platform"]) == "win32")
			{
				return Convert.ToString(download["url"]);
			}
		}
		return "";
	}

	private static string HttpGet(string url, int timeout)
	{
		HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
		request.Timeout = timeout;
		request.ReadWriteTimeout = timeout;
		request.UserAgent = "YajesPlus/1.0";
		using HttpWebResponse response = (HttpWebResponse)request.GetResponse();
		using StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
		return reader.ReadToEnd();
	}

	private static void DownloadFile(string url, string path)
	{
		ServicePointManager.SecurityProtocol = AuditRules.HardenTls(ServicePointManager.SecurityProtocol);
		HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
		request.Timeout = 30000;
		request.ReadWriteTimeout = 30000;
		request.UserAgent = "YajesPlus/1.0";
		request.AllowAutoRedirect = false;
		using HttpWebResponse response = (HttpWebResponse)request.GetResponse();
		if (response.StatusCode != HttpStatusCode.OK)
		{
			throw new InvalidDataException("chromedriver download answered " + (int)response.StatusCode);
		}
		string googHash = response.Headers["x-goog-hash"];
		using (Stream input = response.GetResponseStream())
		using (FileStream output = File.Create(path))
		{
			input.CopyTo(output);
		}
		byte[] md5;
		using (System.Security.Cryptography.MD5 hasher = System.Security.Cryptography.MD5.Create())
		using (FileStream check = File.OpenRead(path))
		{
			md5 = hasher.ComputeHash(check);
		}
		if (AuditRules.GoogHashMatches(googHash, md5) != true)
		{
			File.Delete(path);
			throw new InvalidDataException("chromedriver download does not match the storage checksum (x-goog-hash: " + (googHash ?? "none") + ")");
		}
	}
}

