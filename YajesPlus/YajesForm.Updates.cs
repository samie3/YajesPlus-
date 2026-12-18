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
		if (AppPackage.IsPackaged)
		{
			// Microsoft Store install: the Store delivers updates; never download or run an installer.
			return new { configured = false, store = true, current };
		}
		string manifestUrl = ResolveUpdateManifestUrl();
		if (manifestUrl.Length == 0)
		{
			return new { configured = false, current };
		}
		if (!IsAllowedUpdateUri(manifestUrl, out Uri uri))
		{
			throw new InvalidOperationException(UpdateText("The update address must start with https://.", "يجب أن يبدأ عنوان التحديث بـ https://."));
		}
		ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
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
		if (AppPackage.IsPackaged)
		{
			throw new InvalidOperationException(UpdateText("Updates for this copy come from the Microsoft Store.", "تصل تحديثات هذه النسخة من متجر مايكروسوفت."));
		}
		string url = (payload.Value<string>("url") ?? "").Trim();
		string sha256 = (payload.Value<string>("sha256") ?? "").Trim();
		string version = (payload.Value<string>("version") ?? "").Trim();
		if (!IsAllowedUpdateUri(url, out Uri uri))
		{
			throw new InvalidOperationException(UpdateText("The update address must start with https://.", "يجب أن يبدأ عنوان التحديث بـ https://."));
		}
		if (!IsSha256Hex(sha256))
		{
			throw new InvalidOperationException(UpdateText("The update file has no valid checksum.", "ملف التحديث لا يحتوي على بصمة تحقق صالحة."));
		}
		return new WebCommandResult
		{
			Async = delegate
			{
				return DownloadUpdateAsync(uri, sha256, version);
			},
			After = delegate
			{
				RunDownloadedUpdate();
			}
		};
	}

	private async Task<object> DownloadUpdateAsync(Uri uri, string expectedSha256, string version)
	{
		ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		string folder = Path.Combine(Path.GetTempPath(), "YajesPlusUpdate");
		Directory.CreateDirectory(folder);
		string file = Path.Combine(folder, "YajesPlus-" + (version.Length > 0 ? version : "update") + ".msi");
		using (HttpResponseMessage response = await updateHttp.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(continueOnCapturedContext: false))
		{
			response.EnsureSuccessStatusCode();
			byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(continueOnCapturedContext: false);
			using SHA256 sha = SHA256.Create();
			string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
			if (!string.Equals(actual, expectedSha256.ToLowerInvariant(), StringComparison.Ordinal))
			{
				throw new InvalidOperationException(UpdateText("The downloaded update is damaged or not the expected file. Nothing was installed.", "ملف التحديث الذي تم تنزيله تالف أو غير مطابق. لم يتم تثبيت أي شيء."));
			}
			File.WriteAllBytes(file, bytes);
		}
		pendingUpdatePath = file;
		return new { downloaded = true, path = file };
	}

	private string pendingUpdatePath;

	private void RunDownloadedUpdate()
	{
		string msi = pendingUpdatePath;
		pendingUpdatePath = null;
		if (string.IsNullOrEmpty(msi) || !File.Exists(msi))
		{
			return;
		}
		string question = UpdateText("Yajes Plus will close, install the update and reopen. Continue?", "سيتم إغلاق Yajes Plus وتثبيت التحديث ثم إعادة فتحه. هل تريد المتابعة؟");
		if (MessageBox.Show(this, question, UpdateText("Update", "تحديث"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
		{
			return;
		}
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
		uri = null;
		if (!Uri.TryCreate(url ?? "", UriKind.Absolute, out Uri parsed))
		{
			return false;
		}
		uri = parsed;
		if (parsed.Scheme == Uri.UriSchemeHttps)
		{
			return true;
		}
		return parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback;
	}

	private static bool IsSha256Hex(string value)
	{
		if (value == null || value.Length != 64)
		{
			return false;
		}
		foreach (char c in value)
		{
			if (!Uri.IsHexDigit(c))
			{
				return false;
			}
		}
		return true;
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
