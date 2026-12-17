using System;
using System.Data.SQLite;
using System.IO;

namespace YajesPlus;

/// <summary>
/// Files that ship next to YajesPlus.exe. Always resolve them from the install folder, never from the
/// current directory: Windows starts the app from shortcuts, autostart (System32) and updaters with
/// other working directories, and file dialogs change it while the app runs.
/// </summary>
internal static class AppFiles
{
	public static string Dir => AppDomain.CurrentDomain.BaseDirectory;

	public static string PathOf(string relative)
	{
		return Path.Combine(Dir, relative.Replace('/', Path.DirectorySeparatorChar));
	}

	/// <summary>Points the process back at the install folder (file dialogs can move it).</summary>
	public static void RestoreWorkingDirectory()
	{
		try
		{
			if (!string.Equals(Environment.CurrentDirectory.TrimEnd('\\'), Dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
			{
				Directory.SetCurrentDirectory(Dir);
			}
		}
		catch (Exception)
		{
		}
	}
}

/// <summary>
/// Prepares %ProgramData%\&lt;data folder&gt;\SysFiles before anything in ProjectCommon.dll touches it.
/// WASender.Config.GetSysFolderPath() copies "db.db" and "chatTemplate.csv" from the CURRENT directory
/// the first time they are missing, so a missing db.db (it was never shipped before 1.0.8) or a
/// different working directory (ScheduleChecker.exe at Windows sign-in runs in System32) crashed with
/// FileNotFoundException: Could not find file 'db.db'. Once both files exist in SysFiles, that method
/// never copies again and works from any working directory.
/// </summary>
internal static class SysFilesBootstrap
{
	public const string DatabaseFile = "db.db";

	// Same schema as tools/db/make-db.py (assets/db.db) and what ProjectCommon.dll expects.
	internal static readonly string[] Schema =
	{
		"CREATE TABLE IF NOT EXISTS Sessions (ID INTEGER PRIMARY KEY AUTOINCREMENT, sessionName TEXT, sesionID TEXT, isDefault INTEGER, Proxy_Server TEXT, Proxy_Port TEXT, Proxy_UserName TEXT, Proxy_Password TEXT, Proxy_Enabled int)",
		"CREATE TABLE IF NOT EXISTS schedules (Id text, ScheduleName text, JsonString text, day int, year int, month int, hour int, minutes int, status text, Type text, result text)"
	};

	private static readonly object Gate = new object();

	public static string SysFolder
	{
		get
		{
			string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), WASender.Config.GetDataFolderName());
			return Path.Combine(root, WASender.Config.SysFilesFolder);
		}
	}

	/// <summary>Creates SysFiles and the files ProjectCommon.dll copies on demand. Throws only if the folder cannot be written.</summary>
	public static string Ensure()
	{
		lock (Gate)
		{
			string sys = SysFolder;
			Directory.CreateDirectory(sys);
			EnsureDatabase(Path.Combine(sys, DatabaseFile));
			CopyIfMissingOrOlder("chatTemplate.csv", sys);
			CopyIfMissingOrOlder("wapi.js", sys);
			return sys;
		}
	}

	internal static void EnsureDatabase(string target)
	{
		FileInfo existing = new FileInfo(target);
		if (existing.Exists && existing.Length > 0)
		{
			return;
		}
		string bundled = AppFiles.PathOf(DatabaseFile);
		string temp = target + ".new";
		if (File.Exists(temp))
		{
			File.Delete(temp);
		}
		if (File.Exists(bundled) && new FileInfo(bundled).Length > 0)
		{
			File.Copy(bundled, temp, overwrite: true);
		}
		else
		{
			SQLiteConnection.CreateFile(temp);
			using SQLiteConnection connection = new SQLiteConnection("Data Source=" + temp + ";Version=3;");
			connection.Open();
			foreach (string sql in Schema)
			{
				using SQLiteCommand command = new SQLiteCommand(sql, connection);
				command.ExecuteNonQuery();
			}
		}
		File.SetAttributes(temp, FileAttributes.Normal);
		if (File.Exists(target))
		{
			File.Delete(target);
		}
		File.Move(temp, target);
	}

	private static void CopyIfMissingOrOlder(string name, string folder)
	{
		try
		{
			string source = AppFiles.PathOf(name);
			if (!File.Exists(source))
			{
				return;
			}
			string target = Path.Combine(folder, name);
			if (!File.Exists(target) || File.GetLastWriteTimeUtc(target) < File.GetLastWriteTimeUtc(source))
			{
				File.Copy(source, target, overwrite: true);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("SysFiles." + name, ex);
		}
	}
}
