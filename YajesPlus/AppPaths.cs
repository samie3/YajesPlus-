using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace YajesPlus;

/// <summary>
/// Every folder and file Yajes Plus keeps outside its install folder, in one place.
///
/// Since 1.0.22 all user data is per Windows user under %LocalAppData%\YajesPlus:
///   Data\                 settings, accounts (SysFiles\db.db), WhatsApp sessions (Profiles\&lt;account&gt;\EBWebView),
///                         block list, templates, contact lists, Google Maps leads (SysFiles\maps.db, maps-jobs),
///                         auto-reply rules (WaAutoreplyRules.json), logs of the sending engine (ErrorLogger, ProcessLogger)
///   send-queue.db         the crash-safe sending queue (already here since 1.0.14; never moved)
///   WebView2*\            the app's own window profiles (already here)
///   maps-engine\          the downloaded Google Maps engine (already here; removed on uninstall)
///   logs\                 diagnostics, data-migration.log
/// Up to 1.0.21 "Data" was %ProgramData%\YajesPlus (shared by every Windows user) and the auto-reply rules were
/// %ProgramData%\WaAutoreplyRules.json. The first start of 1.0.22 copies them (see <see cref="DataMigration"/>) and
/// leaves the old ones untouched as a backup.
///
/// The closed vendor library (ProjectCommon.dll, WASender.Config) builds its folders as
/// Path.Combine(%ProgramData%, GetDataFolderName()) with the name read from %LocalAppData%\WASender\datafolder.txt.
/// Path.Combine returns its second part when that part is a full path, so writing the full path of Data into
/// datafolder.txt points every vendor folder (and ScheduleChecker.exe) at the new place without changing the vendor code.
/// </summary>
internal static class AppPaths
{
	public const string AppFolderName = "YajesPlus";

	public const string DataFolderName = "Data";

	public const string AutoReplyRulesName = "WaAutoreplyRules.json";

	/// <summary>Names the vendor data folder had in %ProgramData% (datafolder.txt value first, then these).</summary>
	public static readonly string[] LegacyFolderNames = { "YajesPlus", "WaSender_original" };

	private static readonly object Gate = new object();

	private static DataMigrationResult current;

	private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

	private static string CommonAppData => Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

	/// <summary>%LocalAppData%\YajesPlus. Microsoft Store edition installed from its package: the package's own folder
	/// %LocalAppData%\Packages\&lt;family name&gt;\LocalState\YajesPlus (package-private, removed with the app; the Store
	/// edition manifest has no unvirtualizedResources).</summary>
#if STORE_EDITION
	public static string LocalRoot => PackageIdentity.FamilyName.Length > 0
		? Path.Combine(LocalAppData, "Packages", PackageIdentity.FamilyName, "LocalState", AppFolderName)
		: Path.Combine(LocalAppData, AppFolderName);
#else
	public static string LocalRoot => Path.Combine(LocalAppData, AppFolderName);
#endif

	/// <summary>%LocalAppData%\YajesPlus\Data (the data folder from 1.0.22 on).</summary>
	public static string NewDataRoot => Path.Combine(LocalRoot, DataFolderName);

	/// <summary>%ProgramData%\WaAutoreplyRules.json (where the rules were up to 1.0.21).</summary>
	public static string LegacyAutoReplyRulesFile => Path.Combine(CommonAppData, AutoReplyRulesName);

	/// <summary>%LocalAppData%\WASender\datafolder.txt: read by ProjectCommon.dll to find the data folder.</summary>
	public static string VendorPointerFile => Path.Combine(LocalAppData, "WASender", "datafolder.txt");

	public static string SendQueueFile => Path.Combine(LocalRoot, "send-queue.db");

	public static string StartupStatusFile => Path.Combine(LocalRoot, "startup-status.txt");

	public static string CrashLogFile => Path.Combine(LocalRoot, "yajesplus_crash.log");

	public static string RecentToolsFile => Path.Combine(LocalRoot, "recent-tools.txt");

	public static string LogsFolder => Path.Combine(LocalRoot, "logs");

	public static string MapsEngineRoot => Path.Combine(LocalRoot, "maps-engine");

	public static string MigrationLogFile => Path.Combine(LogsFolder, "data-migration.log");

	/// <summary>A WebView2 user data folder of the app's own windows (WebView2, WebView2-recovery, WebView2-GroupFinder ...).</summary>
	public static string WebView2Folder(string name = "WebView2")
	{
		return Path.Combine(LocalRoot, name);
	}

	/// <summary>The data folder for this start (the new one, or the old shared one while the copy is deferred or failed).</summary>
	public static string DataRoot => Current.Root;

	public static bool UsingLegacyData => Current.UsingLegacy;

	/// <summary>ready, fresh, migrated, deferred, failed or gave-up (see <see cref="DataMigrationResult.State"/>).</summary>
	public static string DataState => Current.State;

	public static string AutoReplyRulesFile => UsingLegacyData ? LegacyAutoReplyRulesFile : Path.Combine(DataRoot, AutoReplyRulesName);

	private static DataMigrationResult Current => current ?? Initialize(allowMigration: false);

	/// <summary>
	/// Decides the data folder once per process and points the vendor library at it. Only the main window process passes
	/// allowMigration (after it holds the single-instance lock); background commands (--maps-*) and tools only read.
	/// </summary>
	public static DataMigrationResult Initialize(bool allowMigration)
	{
		lock (Gate)
		{
			if (current != null)
			{
				return current;
			}
			DataMigrationResult result;
			try
			{
				string pointerName = ReadPointer();
				List<string> legacy = new List<string>();
				if (!string.IsNullOrEmpty(pointerName) && !Path.IsPathRooted(pointerName))
				{
					legacy.Add(Path.Combine(CommonAppData, pointerName));
				}
				legacy.AddRange(LegacyFolderNames.Select(n => Path.Combine(CommonAppData, n)));
				legacy = legacy.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
				result = DataMigration.Resolve(NewDataRoot, legacy,
					new[] { new KeyValuePair<string, string>(LegacyAutoReplyRulesFile, AutoReplyRulesName) },
					() => BlockReason(allowMigration), ProductVersion(), Log);
			}
			catch (Exception ex)
			{
				// The new folder could not even be created: behave exactly like 1.0.21.
				Log("Data folder check failed, using the old folder: " + ex);
				result = new DataMigrationResult { Root = Path.Combine(CommonAppData, LegacyFolderNames[0]), UsingLegacy = true, State = "failed", Error = ex.Message };
			}
			PointVendorAt(result);
			current = result;
			return result;
		}
	}

	/// <summary>Why the copy must wait for a later start, or null when it may run now.</summary>
	private static string BlockReason(bool allowMigration)
	{
		if (!allowMigration)
		{
			return "not the main window process";
		}
		if (OtherAppProcesses() > 0)
		{
			return "another Yajes Plus process is running";
		}
		if (HasActiveCampaign(SendQueueFile))
		{
			return "a campaign is not finished (resume or discard it first)";
		}
		return null;
	}

	private static int OtherAppProcesses()
	{
		try
		{
			using Process self = Process.GetCurrentProcess();
			Process[] all = Process.GetProcessesByName(self.ProcessName);
			int others = all.Count(p => p.Id != self.Id);
			foreach (Process p in all)
			{
				p.Dispose();
			}
			return others;
		}
		catch (Exception)
		{
			return 0;
		}
	}

	/// <summary>
	/// True when the sending queue holds a campaign that is not finished (running before a crash or restart). Unreadable
	/// queue: true, so the copy waits rather than risk anything.
	/// </summary>
	public static bool HasActiveCampaign(string queueFile)
	{
		if (!File.Exists(queueFile))
		{
			return false;
		}
		try
		{
			using SQLiteConnection connection = new SQLiteConnection("Data Source=" + queueFile + ";Version=3;Pooling=False;Read Only=True;");
			connection.Open();
			using (SQLiteCommand exists = new SQLiteCommand("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'campaigns'", connection))
			{
				if (Convert.ToInt64(exists.ExecuteScalar()) == 0)
				{
					return false;
				}
			}
			using SQLiteCommand command = new SQLiteCommand("SELECT COUNT(*) FROM campaigns WHERE state = 'active'", connection);
			return Convert.ToInt64(command.ExecuteScalar()) > 0;
		}
		catch (Exception ex)
		{
			Log("Could not read the sending queue (" + ex.Message + "); the copy waits");
			return true;
		}
	}

	private static string ReadPointer()
	{
		try
		{
			return File.Exists(VendorPointerFile) ? File.ReadAllText(VendorPointerFile).Trim() : "";
		}
		catch (Exception)
		{
			return "";
		}
	}

	/// <summary>
	/// Writes datafolder.txt: the full path of the new folder, or the plain name of the old %ProgramData% folder while the
	/// old one is used (exactly what 1.0.21 wrote, so an older version installed later still finds its data).
	/// </summary>
	private static void PointVendorAt(DataMigrationResult result)
	{
		try
		{
			string value = result.UsingLegacy ? Path.GetFileName(result.Root.TrimEnd(Path.DirectorySeparatorChar)) : result.Root;
			if (string.Equals(ReadPointer(), value, StringComparison.Ordinal))
			{
				return;
			}
			string path = VendorPointerFile;
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			string temp = path + ".tmp";
			File.WriteAllText(temp, value, new UTF8Encoding(false));
			if (File.Exists(path))
			{
				File.Replace(temp, path, null);
			}
			else
			{
				File.Move(temp, path);
			}
		}
		catch (Exception ex)
		{
			Log("Could not write " + VendorPointerFile + ": " + ex.Message);
		}
	}

	private static string ProductVersion()
	{
		try
		{
			return FileVersionInfo.GetVersionInfo(typeof(AppPaths).Assembly.Location).ProductVersion ?? "";
		}
		catch (Exception)
		{
			return "";
		}
	}

	internal static void Log(string line)
	{
		try
		{
			Directory.CreateDirectory(LogsFolder);
			string path = MigrationLogFile;
			if (File.Exists(path) && new FileInfo(path).Length > 262144)
			{
				File.Copy(path, path + ".old", overwrite: true);
				File.WriteAllText(path, "");
			}
			File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine);
		}
		catch (Exception)
		{
		}
	}
}
