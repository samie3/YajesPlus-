using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

public partial class YajesForm
{
	private const string UpdateManifestSettingKey = "updateManifestUrl";

	private const string UpdateManifestEnvironmentKey = "YAJES_UPDATE_URL";

	private const string DefaultUpdateManifestUrl = ReleaseFeed.UpdateManifestUrl;

	private static readonly HttpClient updateHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };

	private string ResolveUpdateManifestUrl()
	{
		string fromEnvironment = Environment.GetEnvironmentVariable(UpdateManifestEnvironmentKey) ?? "";
		if (!string.IsNullOrWhiteSpace(fromEnvironment))
		{
			return fromEnvironment.Trim();
		}
		try
		{
			string configured = (ReadGeneralSettings().Value<string>(UpdateManifestSettingKey) ?? "").Trim();
			if (configured.Length > 0)
			{
				return configured;
			}
		}
		catch (Exception)
		{
		}
		return DefaultUpdateManifestUrl;
	}

	private WebCommandResult UpdatesCheck()
	{
		return new WebCommandResult
		{
			Async = delegate
			{
				return CheckForUpdatesAsync();
			}
		};
	}

	private async Task<object> CheckForUpdatesAsync()
	{
		Version currentVersion = SafeUpdateVersion(Application.ProductVersion);
		string current = currentVersion.ToString(3);
		string manifestUrl = ResolveUpdateManifestUrl();
		if (manifestUrl.Length == 0)
		{
			return new { configured = false, current };
		}
		if (!IsAllowedUpdateUri(manifestUrl, out Uri uri))
		{
			throw new InvalidOperationException(UpdateText("The update address must start with https://.", "يجب أن يبدأ عنوان التحديث بـ https://."));
		}
		ServicePointManager.SecurityProtocol = AuditRules.HardenTls(ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12);
		string raw = await updateHttp.GetStringAsync(uri).ConfigureAwait(continueOnCapturedContext: false);
		JObject manifest = JObject.Parse(raw);
		string latest = (manifest.Value<string>("version") ?? "").Trim();
		string downloadUrl = (manifest.Value<string>("url") ?? "").Trim();
		string sha256 = (manifest.Value<string>("sha256") ?? "").Trim();
		string notes = manifest.Value<string>("notes") ?? "";
		bool available = latest.Length > 0 && SafeUpdateVersion(latest).CompareTo(currentVersion) > 0;
		return new
		{
			configured = true,
			current,
			latest,
			available,
			notes,
			url = available ? downloadUrl : "",
			sha256 = available ? sha256 : ""
		};
	}

	private WebCommandResult UpdatesInstall(JObject payload)
	{
		string pageUrl = (payload.Value<string>("url") ?? "").Trim();
		string pageSha256 = (payload.Value<string>("sha256") ?? "").Trim();
		return new WebCommandResult
		{
			Async = delegate
			{
				return DownloadUpdateFromManifestAsync(pageUrl, pageSha256);
			},
			After = delegate
			{
				RunDownloadedUpdate();
			}
		};
	}

	/// <summary>
	/// Reads update.json again and installs only what it names (url and SHA-256). The page may send the url and checksum
	/// it showed; they must be the same, so a page script can never pick the installer.
	/// </summary>
	private async Task<object> DownloadUpdateFromManifestAsync(string pageUrl, string pageSha256)
	{
		string manifestUrl = ResolveUpdateManifestUrl();
		if (!IsAllowedUpdateUri(manifestUrl, out Uri manifestUri))
		{
			throw new InvalidOperationException(UpdateText("The update address must start with https://.", "يجب أن يبدأ عنوان التحديث بـ https://."));
		}
		ServicePointManager.SecurityProtocol = AuditRules.HardenTls(ServicePointManager.SecurityProtocol);
		JObject manifest = JObject.Parse(await updateHttp.GetStringAsync(manifestUri).ConfigureAwait(continueOnCapturedContext: false));
		string version = (manifest.Value<string>("version") ?? "").Trim();
		string url = (manifest.Value<string>("url") ?? "").Trim();
		string sha256 = (manifest.Value<string>("sha256") ?? "").Trim();
		if (SafeUpdateVersion(version).CompareTo(SafeUpdateVersion(Application.ProductVersion)) <= 0)
		{
			throw new InvalidOperationException(UpdateText("You already have the newest version.", "لديك أحدث إصدار بالفعل."));
		}
		if (!AuditRules.PageMatchesManifest(pageUrl, pageSha256, url, sha256))
		{
			throw new InvalidOperationException(UpdateText("The update changed while you were looking at it. Check for updates again.", "تغيّر التحديث أثناء عرضه. تحقّق من التحديثات مرة أخرى."));
		}
		if (!IsAllowedUpdateUri(url, out Uri uri))
		{
			throw new InvalidOperationException(UpdateText("The update address must start with https://.", "يجب أن يبدأ عنوان التحديث بـ https://."));
		}
		if (!IsSha256Hex(sha256))
		{
			throw new InvalidOperationException(UpdateText("The update file has no valid checksum.", "ملف التحديث لا يحتوي على بصمة تحقق صالحة."));
		}
		return await DownloadUpdateAsync(uri, sha256, version).ConfigureAwait(continueOnCapturedContext: false);
	}

	private async Task<object> DownloadUpdateAsync(Uri uri, string expectedSha256, string version)
	{
		ServicePointManager.SecurityProtocol = AuditRules.HardenTls(ServicePointManager.SecurityProtocol);
		string folder = Path.Combine(Path.GetTempPath(), "YajesPlusUpdate");
		Directory.CreateDirectory(folder);
		string file = Path.Combine(folder, AuditRules.UpdateFileName(version));
		using (HttpResponseMessage response = await updateHttp.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(continueOnCapturedContext: false))
		{
			response.EnsureSuccessStatusCode();
			byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(continueOnCapturedContext: false);
			if (!string.Equals(Sha256Hex(bytes), expectedSha256.ToLowerInvariant(), StringComparison.Ordinal))
			{
				throw new InvalidOperationException(UpdateText("The downloaded update is damaged or not the expected file. Nothing was installed.", "ملف التحديث الذي تم تنزيله تالف أو غير مطابق. لم يتم تثبيت أي شيء."));
			}
			File.WriteAllBytes(file, bytes);
		}
		pendingUpdatePath = file;
		pendingUpdateSha256 = expectedSha256.ToLowerInvariant();
		return new { downloaded = true, path = file };
	}

	private static string Sha256Hex(byte[] bytes)
	{
		using SHA256 sha = SHA256.Create();
		return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
	}

	private string pendingUpdateSha256;

	private string pendingUpdatePath;

	private void RunDownloadedUpdate()
	{
		string msi = pendingUpdatePath;
		string expected = pendingUpdateSha256;
		pendingUpdatePath = null;
		pendingUpdateSha256 = null;
		if (string.IsNullOrEmpty(msi) || !File.Exists(msi))
		{
			return;
		}
		// Checked again right before msiexec: the file sat in the temp folder since the download.
		try
		{
			if (string.IsNullOrEmpty(expected) || !string.Equals(Sha256Hex(File.ReadAllBytes(msi)), expected, StringComparison.Ordinal))
			{
				Utils.LogError("Updates.Apply", new InvalidOperationException("The installer changed after the download; not run."));
				Utils.showError(UpdateText("The downloaded update is damaged or not the expected file. Nothing was installed.", "ملف التحديث الذي تم تنزيله تالف أو غير مطابق. لم يتم تثبيت أي شيء."));
				return;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Updates.Apply", ex);
			return;
		}
		// The user already confirmed in the app ("Install and restart" in Settings > About).
		try
		{
			string script = Path.Combine(Path.GetTempPath(), "YajesPlusUpdate", "apply-update.cmd");
			string exe = Application.ExecutablePath;
			string content = "@echo off\r\n" + "timeout /t 3 /nobreak >nul\r\n" + "msiexec /i \"" + msi + "\" /qn /norestart\r\n" + "start \"\" \"" + exe + "\"\r\n" + "del \"%~f0\"\r\n";
			File.WriteAllText(script, content);
			Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + script + "\"")
			{
				WindowStyle = ProcessWindowStyle.Hidden,
				UseShellExecute = false,
				CreateNoWindow = true
			});
			Application.Exit();
		}
		catch (Exception ex)
		{
			Utils.LogError("Updates.Apply", ex);
			Utils.showError(UpdateText("The update could not be started. Please install it manually.", "تعذر بدء التحديث. يرجى تثبيته يدويًا."));
		}
	}

	private static bool IsAllowedUpdateUri(string url, out Uri uri)
	{
		return AuditRules.IsAllowedDownloadUri(url, out uri);
	}

	private static bool IsSha256Hex(string value)
	{
		return AuditRules.IsSha256Hex(value);
	}

	private static Version SafeUpdateVersion(string text)
	{
		if (Version.TryParse((text ?? "").Trim(), out Version version))
		{
			return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
		}
		return new Version(0, 0, 0);
	}

	private static string UpdateText(string english, string arabic)
	{
		return Strings.IsRTL() ? arabic : english;
	}
}
