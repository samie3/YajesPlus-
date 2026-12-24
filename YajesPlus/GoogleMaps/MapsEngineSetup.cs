using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;

namespace YajesPlus.GoogleMaps;

/// <summary>Progress of the one-time Google Maps engine download (for the Leads page and the logs).</summary>
internal sealed class MapsEngineProgress
{
	/// <summary>wait, check, download, verify, extract, ready, failed or stopped.</summary>
	public string Phase { get; set; } = "";

	public long Received { get; set; }

	public long Total { get; set; }

	public int Percent { get; set; }

	/// <summary>A message for the user (already in the app language), set only when something worth a toast happens.</summary>
	public string Message { get; set; } = "";

	/// <summary>Why the preparation failed (phase failed), in the app language.</summary>
	public string Error { get; set; } = "";

	public MapsEngineProgress Copy()
	{
		return (MapsEngineProgress)MemberwiseClone();
	}
}

internal sealed class MapsEngineResult
{
	public bool Ok { get; set; }

	/// <summary>The user stopped it (pause or cancel); not an error.</summary>
	public bool Cancelled { get; set; }

	public string Error { get; set; } = "";

	/// <summary>ready, adopted (kept from an earlier version) or downloaded.</summary>
	public string Source { get; set; } = "";
}

/// <summary>
/// The Google Maps engine (google-maps-scraper, the Playwright driver with Node.js, and the Chrome headless shell,
/// about 400 MiB) is not part of the installer. It is downloaded once, on first use, as YajesPlus-MapsEngine-*.zip
/// from the release feed (<see cref="ReleaseFeed"/>), checked against the SHA-256 compiled into the app, and unpacked
/// to %LOCALAPPDATA%\YajesPlus\maps-engine\&lt;id&gt;. Upgrades keep it; uninstall removes it. The engine left by
/// Yajes Plus 1.0.8 (moved there by the installer) is verified file by file and used without downloading.
/// One preparation runs at a time across all Yajes Plus processes (named mutex); others wait for it.
/// </summary>
internal static class MapsEngineSetup
{
	private const string MarkerName = "engine.ok";
	private const string MutexName = "Local\\YajesPlus.MapsEngineSetup";
	private const string UrlOverrideVariable = "YAJES_MAPS_ENGINE_URL";
	private const string ManifestOverrideVariable = "YAJES_UPDATE_URL";
	private const int Attempts = 4;
	private static readonly string[] Required =
	{
		"google-maps-scraper.exe",
		"ms-playwright-go\\node.exe",
		"ms-playwright-go\\package\\cli.js"
	};

	private static readonly object StateGate = new object();
	private static MapsEngineProgress last = new MapsEngineProgress();
	private static string lastError = "";
	private static int active;

	/// <summary>Raised for every step of a preparation this process runs (not for waiting on another one).</summary>
	public static event Action<MapsEngineProgress> Changed;

	public static string Root
	{
		get { return AppPaths.MapsEngineRoot; }
	}

	public static string InstallFolder
	{
		get { return Path.Combine(Root, MapsEngineInfo.Id.Length > 0 ? MapsEngineInfo.Id : "none"); }
	}

	/// <summary>The scraper version (the engine id is "&lt;scraper version&gt;-&lt;browser build&gt;").</summary>
	public static string Version
	{
		get { return MapsEngineInfo.Id.Split('-')[0]; }
	}

	/// <summary>The engine can run now, without downloading anything.</summary>
	public static bool IsReady
	{
		get { return MapsEngineInfo.Available && IsReadyAt(InstallFolder); }
	}

	/// <summary>This build knows which engine to download.</summary>
	public static bool CanDownload
	{
		get { return !Edition.Store && MapsEngineInfo.Available && MapsEngineInfo.Sha256.Length == 64 && MapsEngineInfo.Files.Length > 0; }
	}

	/// <summary>Google Maps search works in this installation: ready now, or ready after the one-time download.</summary>
	public static bool IsAvailable
	{
		get { return IsReady || CanDownload; }
	}

	/// <summary>A preparation is running in this process, or another process is downloading right now.</summary>
	public static bool IsPreparing
	{
		get { return Volatile.Read(ref active) > 0 || PartialIsGrowing(); }
	}

	/// <summary>The latest step of the preparation this process ran (phase "" when none ran).</summary>
	public static MapsEngineProgress LastProgress
	{
		get
		{
			lock (StateGate)
			{
				return last.Copy();
			}
		}
	}

	/// <summary>Why the last preparation failed, in the app language; empty after a success.</summary>
	public static string LastError
	{
		get
		{
			lock (StateGate)
			{
				return lastError;
			}
		}
	}

	/// <summary>Bytes of an interrupted download that the next attempt continues from.</summary>
	public static long PartialBytes
	{
		get
		{
			try
			{
				FileInfo part = new FileInfo(PartialPath);
				return part.Exists ? part.Length : 0;
			}
			catch (Exception)
			{
				return 0;
			}
		}
	}

	public static int DownloadMegabytes
	{
		get { return (int)Math.Ceiling(MapsEngineInfo.DownloadBytes / 1000000.0); }
	}

	public static int InstalledMegabytes
	{
		get { return (int)Math.Ceiling(MapsEngineInfo.InstalledBytes / 1000000.0); }
	}

	private static string PartialPath
	{
		get { return Path.Combine(Root, MapsEngineInfo.AssetName + ".part"); }
	}

	private static string MarkerPrefix
	{
		get { return MapsEngineInfo.Id + " " + MapsEngineInfo.FilesSha256 + " "; }
	}

	private static bool IsReadyAt(string folder)
	{
		try
		{
			string marker = Path.Combine(folder, MarkerName);
			if (!File.Exists(marker) || !HasRequiredFiles(folder))
			{
				return false;
			}
			return File.ReadAllText(marker, Encoding.UTF8).StartsWith(MarkerPrefix, StringComparison.Ordinal);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool HasRequiredFiles(string folder)
	{
		foreach (string relative in Required)
		{
			if (!File.Exists(Path.Combine(folder, relative)))
			{
				return false;
			}
		}
		return Directory.Exists(Path.Combine(folder, "ms-playwright"));
	}

	private static bool PartialIsGrowing()
	{
		try
		{
			FileInfo part = new FileInfo(PartialPath);
			return part.Exists && (DateTime.UtcNow - part.LastWriteTimeUtc).TotalSeconds < 15;
		}
		catch (Exception)
		{
			return false;
		}
	}

	/// <summary>
	/// Makes the engine ready: uses it if present, adopts a verified earlier copy, or downloads it (resuming a partial
	/// download). Blocks until done; progress goes to the caller (and to <see cref="Changed"/> when this call does the work).
	/// </summary>
	public static MapsEngineResult EnsureReady(Action<MapsEngineProgress> progress, Func<bool> cancelled)
	{
		progress = progress ?? (_ => { });
		cancelled = cancelled ?? (() => false);
		if (Edition.Store)
		{
			// Store edition: Google Maps search is not part of it and its engine is never downloaded or run.
			return new MapsEngineResult { Error = Strings.IsRTL() ? "هذه الميزة ليست ضمن نسخة متجر Microsoft." : "This feature is not part of the Microsoft Store edition." };
		}
		if (IsReady)
		{
			return new MapsEngineResult { Ok = true, Source = "ready" };
		}
		if (!CanDownload)
		{
			return new MapsEngineResult { Error = MissingText() };
		}
		Interlocked.Increment(ref active);
		try
		{
			using (Mutex gate = new Mutex(false, MutexName))
			{
				bool owned = false;
				try
				{
					DateTime nextReport = DateTime.MinValue;
					while (!owned)
					{
						try
						{
							owned = gate.WaitOne(1000);
						}
						catch (AbandonedMutexException)
						{
							owned = true;
						}
						if (owned)
						{
							break;
						}
						if (cancelled())
						{
							return new MapsEngineResult { Cancelled = true };
						}
						if (DateTime.UtcNow >= nextReport)
						{
							// Another window or the daily run is preparing it; follow its download from the shared file.
							nextReport = DateTime.UtcNow.AddSeconds(1);
							long have = PartialBytes;
							progress(new MapsEngineProgress
							{
								Phase = have > 0 ? "download" : "wait",
								Received = have,
								Total = MapsEngineInfo.DownloadBytes,
								Percent = Percent(have, MapsEngineInfo.DownloadBytes)
							});
						}
					}
					if (IsReady)
					{
						progress(new MapsEngineProgress { Phase = "ready", Percent = 100 });
						return new MapsEngineResult { Ok = true, Source = "ready" };
					}
					lock (StateGate)
					{
						lastError = "";
					}
					Action<MapsEngineProgress> report = step =>
					{
						Publish(step);
						progress(step);
					};
					MapsEngineResult result;
					try
					{
						result = Prepare(report, cancelled);
					}
					catch (Exception ex)
					{
						MapsLog.Write("engine-setup", ex.ToString());
						result = new MapsEngineResult { Error = FailedText(ReasonFor(ex)) };
					}
					if (result.Cancelled)
					{
						report(new MapsEngineProgress { Phase = "stopped", Received = PartialBytes, Total = MapsEngineInfo.DownloadBytes, Percent = Percent(PartialBytes, MapsEngineInfo.DownloadBytes) });
					}
					else if (!result.Ok)
					{
						lock (StateGate)
						{
							lastError = result.Error;
						}
						MapsLog.Write("engine-setup", "Not ready: " + result.Error);
						report(new MapsEngineProgress { Phase = "failed", Error = result.Error, Received = PartialBytes, Total = MapsEngineInfo.DownloadBytes, Percent = Percent(PartialBytes, MapsEngineInfo.DownloadBytes) });
					}
					return result;
				}
				finally
				{
					if (owned)
					{
						gate.ReleaseMutex();
					}
				}
			}
		}
		finally
		{
			Interlocked.Decrement(ref active);
		}
	}

	private static void Publish(MapsEngineProgress step)
	{
		lock (StateGate)
		{
			last = step.Copy();
		}
		Action<MapsEngineProgress> handlers = Changed;
		if (handlers != null)
		{
			try
			{
				handlers(step.Copy());
			}
			catch (Exception ex)
			{
				MapsLog.Write("engine-setup", "Progress handler failed: " + ex.Message);
			}
		}
	}

	private static MapsEngineResult Prepare(Action<MapsEngineProgress> report, Func<bool> cancelled)
	{
		Directory.CreateDirectory(Root);
		string folder = InstallFolder;
		report(new MapsEngineProgress { Phase = "check" });
		if (Directory.Exists(folder))
		{
			// A copy kept from an earlier version (the installer moves 1.0.8's engine here) or an interrupted unpack.
			if (HasRequiredFiles(folder) && VerifyFiles(folder, true, report, cancelled))
			{
				RemoveUnlisted(folder);
				WriteMarker(folder, "adopted");
				MapsLog.Write("engine-setup", "Using the Google Maps engine kept from an earlier version: " + folder);
				CleanUpOthers();
				report(new MapsEngineProgress { Phase = "ready", Percent = 100, Message = ReadyText() });
				return new MapsEngineResult { Ok = true, Source = "adopted" };
			}
			if (cancelled())
			{
				return new MapsEngineResult { Cancelled = true };
			}
			MapsLog.Write("engine-setup", "Removing an engine folder that does not match this version: " + folder);
			DeleteFolder(folder);
		}

		string zipPath = PartialPath;
		long have = PartialBytes;
		long needed = MapsEngineInfo.DownloadBytes - have + MapsEngineInfo.InstalledBytes + 64L * 1024 * 1024;
		long free = FreeBytes(Root);
		if (free >= 0 && free < needed)
		{
			string mb = ((int)Math.Ceiling(needed / 1000000.0)).ToString(CultureInfo.InvariantCulture);
			string drive = Path.GetPathRoot(Path.GetFullPath(Root)).TrimEnd('\\');
			return new MapsEngineResult
			{
				Error = MapsJobRules.Text(
					"Google Maps search needs about " + mb + " MB of free space on drive " + drive + " for its one-time download. Free up some space and try again.",
					"يحتاج بحث Google Maps إلى نحو " + mb + " ميجابايت من المساحة الفارغة على القرص " + drive + " لتنزيله مرة واحدة. وفّر بعض المساحة ثم حاول مرة أخرى.")
			};
		}

		report(new MapsEngineProgress
		{
			Phase = "download",
			Total = MapsEngineInfo.DownloadBytes,
			Received = have,
			Percent = Percent(have, MapsEngineInfo.DownloadBytes),
			Message = MapsJobRules.Text(
				"Downloading Google Maps search (one time, about " + DownloadMegabytes.ToString(CultureInfo.InvariantCulture) + " MB). The search starts by itself when it is ready.",
				"جارٍ تنزيل بحث Google Maps (مرة واحدة، نحو " + DownloadMegabytes.ToString(CultureInfo.InvariantCulture) + " ميجابايت). يبدأ البحث تلقائيًا عند اكتماله.")
		});
		MapsEngineResult downloaded = Download(zipPath, report, cancelled);
		if (!downloaded.Ok)
		{
			return downloaded;
		}

		report(new MapsEngineProgress { Phase = "verify", Percent = 100, Received = MapsEngineInfo.DownloadBytes, Total = MapsEngineInfo.DownloadBytes });
		string hash = Sha256Of(zipPath);
		if (!string.Equals(hash, MapsEngineInfo.Sha256, StringComparison.OrdinalIgnoreCase))
		{
			MapsLog.Write("engine-setup", "SHA-256 mismatch: expected " + MapsEngineInfo.Sha256 + ", got " + hash);
			TryDelete(zipPath);
			return new MapsEngineResult
			{
				Error = MapsJobRules.Text(
					"The Google Maps search download was damaged, so it was removed. Try again to download it again.",
					"وصل تنزيل بحث Google Maps تالفًا فتم حذفه. حاول مرة أخرى لتنزيله من جديد.")
			};
		}

		report(new MapsEngineProgress { Phase = "extract", Percent = 100, Received = MapsEngineInfo.DownloadBytes, Total = MapsEngineInfo.DownloadBytes });
		string staging = Path.Combine(Root, ".staging-" + Guid.NewGuid().ToString("N"));
		try
		{
			Extract(zipPath, staging);
			if (!HasRequiredFiles(staging) || !VerifyFiles(staging, false, null, () => false))
			{
				throw new InvalidDataException("The unpacked engine does not match its file list.");
			}
			WriteMarker(staging, "downloaded " + MapsEngineInfo.Sha256);
			DeleteFolder(folder);
			Directory.Move(staging, folder);
		}
		catch (Exception ex)
		{
			MapsLog.Write("engine-setup", "Unpacking failed: " + ex);
			DeleteFolder(staging);
			bool full = ex is IOException io && (io.HResult & 0xFFFF) == 112;
			return new MapsEngineResult
			{
				Error = full
					? MapsJobRules.Text("The disk became full while Google Maps search was being unpacked. Free up some space and try again.", "امتلأ القرص أثناء فك ملفات بحث Google Maps. وفّر بعض المساحة ثم حاول مرة أخرى.")
					: MapsJobRules.Text("Google Maps search could not be unpacked. Try again; if it keeps failing, restart the PC first.", "تعذر فك ملفات بحث Google Maps. حاول مرة أخرى، وإذا تكرر ذلك فأعد تشغيل الجهاز أولًا.")
			};
		}
		TryDelete(zipPath);
		CleanUpOthers();
		MapsLog.Write("engine-setup", "Google Maps engine " + MapsEngineInfo.Id + " is ready: " + folder);
		report(new MapsEngineProgress { Phase = "ready", Percent = 100, Received = MapsEngineInfo.DownloadBytes, Total = MapsEngineInfo.DownloadBytes, Message = ReadyText() });
		return new MapsEngineResult { Ok = true, Source = "downloaded" };
	}

	private static string ReadyText()
	{
		return MapsJobRules.Text("Google Maps search is ready.", "بحث Google Maps جاهز.");
	}

	internal static string MissingText()
	{
		return MapsJobRules.Text("Google Maps search is missing from this installation. Reinstall Yajes Plus to restore it.", "بحث Google Maps غير موجود في هذا التثبيت. أعد تثبيت ياجس بلس لاستعادته.");
	}

	private static string FailedText(string reason)
	{
		string size = DownloadMegabytes.ToString(CultureInfo.InvariantCulture);
		if (reason == "offline")
		{
			return MapsJobRules.Text(
				"Google Maps search needs a one-time download (about " + size + " MB), but there is no internet connection. Connect to the internet and try again; the download continues where it stopped.",
				"يحتاج بحث Google Maps إلى تنزيل لمرة واحدة (نحو " + size + " ميجابايت)، ولا يوجد اتصال بالإنترنت. اتصل بالإنترنت ثم حاول مرة أخرى؛ يكمل التنزيل من حيث توقف.");
		}
		if (reason == "unavailable")
		{
			return MapsJobRules.Text(
				"The Google Maps search download is not available right now. Try again later, or contact help@yaajes.com if it keeps failing.",
				"تنزيل بحث Google Maps غير متاح حاليًا. حاول مرة أخرى لاحقًا، أو راسلنا على help@yaajes.com إذا تكرر ذلك.");
		}
		return MapsJobRules.Text(
			"The one-time download of Google Maps search (about " + size + " MB) could not finish. Check the internet connection and try again; the download continues where it stopped.",
			"تعذر إكمال التنزيل لمرة واحدة لبحث Google Maps (نحو " + size + " ميجابايت). تحقق من الاتصال بالإنترنت ثم حاول مرة أخرى؛ يكمل التنزيل من حيث توقف.");
	}

	private static string ReasonFor(Exception ex)
	{
		WebException web = ex as WebException;
		if (web != null)
		{
			switch (web.Status)
			{
			case WebExceptionStatus.NameResolutionFailure:
			case WebExceptionStatus.ConnectFailure:
			case WebExceptionStatus.ProxyNameResolutionFailure:
				return "offline";
			case WebExceptionStatus.ProtocolError:
				HttpWebResponse response = web.Response as HttpWebResponse;
				if (response != null && ((int)response.StatusCode == 404 || (int)response.StatusCode == 403 || (int)response.StatusCode == 410))
				{
					return "unavailable";
				}
				break;
			}
		}
		return "network";
	}

	/// <summary>Where the engine can be downloaded from, in order. The SHA-256 compiled into the app decides what is accepted.</summary>
	private static List<string> Sources()
	{
		List<string> urls = new List<string>();
		string custom = Environment.GetEnvironmentVariable(UrlOverrideVariable);
		if (!string.IsNullOrWhiteSpace(custom))
		{
			// Test and mirror hook. The SHA-256 compiled into the app is still required, so it cannot change what runs.
			urls.Add(custom.Trim());
			return urls;
		}
		string announced = AnnouncedUrl();
		if (announced != null)
		{
			urls.Add(announced);
		}
		Version version = typeof(MapsEngineSetup).Assembly.GetName().Version;
		foreach (string url in new[] { ReleaseFeed.AssetUrl(version, MapsEngineInfo.AssetName), ReleaseFeed.LatestAssetUrl(MapsEngineInfo.AssetName) })
		{
			if (!urls.Contains(url))
			{
				urls.Add(url);
			}
		}
		return urls;
	}

	/// <summary>The "mapsEngine" entry of the release feed's update.json, when it announces this exact engine.</summary>
	private static string AnnouncedUrl()
	{
		string manifestUrl = Environment.GetEnvironmentVariable(ManifestOverrideVariable);
		if (string.IsNullOrWhiteSpace(manifestUrl))
		{
			manifestUrl = ReleaseFeed.UpdateManifestUrl;
		}
		try
		{
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(manifestUrl.Trim());
			request.Timeout = 15000;
			request.ReadWriteTimeout = 15000;
			request.UserAgent = UserAgent();
			using (WebResponse response = request.GetResponse())
			using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8, true))
			{
				JObject engine = JObject.Parse(reader.ReadToEnd())["mapsEngine"] as JObject;
				string sha = engine == null ? null : engine.Value<string>("sha256");
				string url = engine == null ? null : engine.Value<string>("url");
				if (string.Equals(sha, MapsEngineInfo.Sha256, StringComparison.OrdinalIgnoreCase)
					&& Uri.TryCreate(url, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps)
				{
					return uri.AbsoluteUri;
				}
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("engine-setup", "update.json not used: " + ex.Message);
		}
		return null;
	}

	private static string UserAgent()
	{
		return "YajesPlus/" + typeof(MapsEngineSetup).Assembly.GetName().Version.ToString(3);
	}

	private static MapsEngineResult Download(string zipPath, Action<MapsEngineProgress> report, Func<bool> cancelled)
	{
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch (Exception)
		{
		}
		string reason = "network";
		List<string> urls = Sources();
		for (int attempt = 1; attempt <= Attempts; attempt++)
		{
			bool allMissing = true;
			foreach (string url in urls)
			{
				if (cancelled())
				{
					return new MapsEngineResult { Cancelled = true };
				}
				try
				{
					if (DownloadOnce(url, zipPath, report, cancelled))
					{
						return new MapsEngineResult { Ok = true };
					}
					return new MapsEngineResult { Cancelled = true };
				}
				catch (Exception ex)
				{
					reason = ReasonFor(ex);
					if (reason != "unavailable")
					{
						allMissing = false;
					}
					MapsLog.Write("engine-setup", "Download attempt " + attempt.ToString(CultureInfo.InvariantCulture) + " from " + url + " failed: " + ex.Message);
				}
			}
			if (allMissing)
			{
				// No source has this file; retrying will not change that.
				reason = "unavailable";
				break;
			}
			if (attempt < Attempts)
			{
				for (int i = 0; i < attempt * 5 && !cancelled(); i++)
				{
					Thread.Sleep(1000);
				}
			}
		}
		return new MapsEngineResult { Error = FailedText(reason) };
	}

	/// <summary>Downloads (or continues) into zipPath. True when the file has the expected length, false when cancelled.</summary>
	private static bool DownloadOnce(string url, string zipPath, Action<MapsEngineProgress> report, Func<bool> cancelled)
	{
		long total = MapsEngineInfo.DownloadBytes;
		long have = File.Exists(zipPath) ? new FileInfo(zipPath).Length : 0;
		if (have > total)
		{
			TryDelete(zipPath);
			have = 0;
		}
		if (have == total)
		{
			return true;
		}
		HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
		request.Timeout = 30000;
		request.ReadWriteTimeout = 60000;
		request.UserAgent = UserAgent();
		request.AllowAutoRedirect = true;
		request.AutomaticDecompression = DecompressionMethods.None;
		if (have > 0)
		{
			request.AddRange(have);
		}
		using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
		{
			bool append = have > 0 && response.StatusCode == HttpStatusCode.PartialContent;
			if (!append)
			{
				have = 0;
			}
			using (Stream input = response.GetResponseStream())
			using (FileStream output = new FileStream(zipPath, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16))
			{
				byte[] buffer = new byte[1 << 16];
				int lastPercent = -1;
				DateTime lastReport = DateTime.MinValue;
				int read;
				while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
				{
					if (have + read > total)
					{
						throw new InvalidDataException("The download is larger than expected.");
					}
					output.Write(buffer, 0, read);
					have += read;
					int percent = Percent(have, total);
					if (percent != lastPercent && (DateTime.UtcNow - lastReport).TotalMilliseconds >= 250)
					{
						lastPercent = percent;
						lastReport = DateTime.UtcNow;
						report(new MapsEngineProgress { Phase = "download", Received = have, Total = total, Percent = percent });
					}
					if (cancelled())
					{
						return false;
					}
				}
			}
		}
		report(new MapsEngineProgress { Phase = "download", Received = have, Total = total, Percent = Percent(have, total) });
		if (have != total)
		{
			throw new IOException("The connection closed after " + have.ToString(CultureInfo.InvariantCulture) + " of " + total.ToString(CultureInfo.InvariantCulture) + " bytes.");
		}
		return true;
	}

	private static void Extract(string zipPath, string destination)
	{
		string root = Path.GetFullPath(destination).TrimEnd('\\') + "\\";
		Directory.CreateDirectory(root);
		using (ZipArchive archive = ZipFile.OpenRead(zipPath))
		{
			foreach (ZipArchiveEntry entry in archive.Entries)
			{
				if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
				{
					continue;
				}
				string target = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', '\\')));
				if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
				{
					throw new InvalidDataException("Unexpected path in the engine archive: " + entry.FullName);
				}
				Directory.CreateDirectory(Path.GetDirectoryName(target));
				entry.ExtractToFile(target, true);
			}
		}
	}

	/// <summary>Checks every file in the engine's list: size always, SHA-256 too when hashes is true.</summary>
	private static bool VerifyFiles(string folder, bool hashes, Action<MapsEngineProgress> report, Func<bool> cancelled)
	{
		long done = 0;
		int lastPercent = -1;
		foreach (string line in MapsEngineInfo.Files)
		{
			if (cancelled())
			{
				return false;
			}
			string[] parts = line.Split(new[] { ' ' }, 3);
			long size = long.Parse(parts[0], CultureInfo.InvariantCulture);
			string path = Path.Combine(folder, parts[2].Replace('/', '\\'));
			FileInfo info = new FileInfo(path);
			if (!info.Exists || info.Length != size)
			{
				MapsLog.Write("engine-setup", "Engine file missing or changed: " + parts[2]);
				return false;
			}
			if (hashes && !string.Equals(Sha256Of(path), parts[1], StringComparison.OrdinalIgnoreCase))
			{
				MapsLog.Write("engine-setup", "Engine file changed: " + parts[2]);
				return false;
			}
			done += size;
			int percent = Percent(done, MapsEngineInfo.InstalledBytes);
			if (report != null && percent != lastPercent)
			{
				lastPercent = percent;
				report(new MapsEngineProgress { Phase = "check", Percent = percent });
			}
		}
		return true;
	}

	/// <summary>Deletes files an earlier version kept that this engine does not use (1.0.8 also shipped Playwright's ffmpeg).</summary>
	private static void RemoveUnlisted(string folder)
	{
		HashSet<string> listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { MarkerName };
		foreach (string line in MapsEngineInfo.Files)
		{
			listed.Add(line.Split(new[] { ' ' }, 3)[2].Replace('/', '\\'));
		}
		string root = Path.GetFullPath(folder).TrimEnd('\\') + "\\";
		try
		{
			foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
			{
				if (!listed.Contains(file.Substring(root.Length)))
				{
					TryDelete(file);
				}
			}
			string[] directories = Directory.GetDirectories(root, "*", SearchOption.AllDirectories);
			Array.Sort(directories, (a, b) => b.Length.CompareTo(a.Length));
			foreach (string directory in directories)
			{
				if (Directory.GetFileSystemEntries(directory).Length == 0)
				{
					Directory.Delete(directory);
				}
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("engine-setup", "Clean-up of unused engine files skipped: " + ex.Message);
		}
	}

	private static void WriteMarker(string folder, string how)
	{
		File.WriteAllText(Path.Combine(folder, MarkerName), MarkerPrefix + how + " " + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) + "\r\n", new UTF8Encoding(false));
	}

	/// <summary>Removes engines of other versions, leftovers of interrupted unpacks and partial downloads of other engines.</summary>
	private static void CleanUpOthers()
	{
		try
		{
			foreach (string directory in Directory.GetDirectories(Root))
			{
				if (!string.Equals(Path.GetFileName(directory), MapsEngineInfo.Id, StringComparison.OrdinalIgnoreCase))
				{
					DeleteFolder(directory);
				}
			}
			foreach (string file in Directory.GetFiles(Root, "*.part"))
			{
				if (!string.Equals(file, PartialPath, StringComparison.OrdinalIgnoreCase))
				{
					TryDelete(file);
				}
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("engine-setup", "Clean-up skipped: " + ex.Message);
		}
	}

	private static string Sha256Of(string path)
	{
		using (SHA256 sha = SHA256.Create())
		using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
		{
			byte[] hash = sha.ComputeHash(stream);
			StringBuilder builder = new StringBuilder(64);
			foreach (byte value in hash)
			{
				builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
			}
			return builder.ToString();
		}
	}

	private static int Percent(long done, long total)
	{
		return total <= 0 ? 0 : (int)Math.Min(100, done * 100 / total);
	}

	private static long FreeBytes(string folder)
	{
		try
		{
			return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))).AvailableFreeSpace;
		}
		catch (Exception)
		{
			return -1;
		}
	}

	private static void DeleteFolder(string folder)
	{
		try
		{
			if (Directory.Exists(folder))
			{
				Directory.Delete(folder, true);
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("engine-setup", "Could not remove " + folder + ": " + ex.Message);
		}
	}

	private static void TryDelete(string file)
	{
		try
		{
			if (File.Exists(file))
			{
				File.Delete(file);
			}
		}
		catch (Exception)
		{
		}
	}
}
