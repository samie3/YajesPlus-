using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus.Alerts;
using YajesPlus.Forms;
using YajesPlus.GoogleMaps;
using YajesPlus.UI;

namespace YajesPlus;

internal static class Program
{
	private static readonly string DataFolder = AppPaths.LocalRoot;

	private static readonly string LogPath = AppPaths.CrashLogFile;

	// Only the main window process (holding the single-instance lock) may copy the data from %ProgramData% (1.0.22).
	private static bool dataMigrationAllowed;

	private static Mutex singleInstanceMutex;

	/// <summary>1.0.23: when this process started (UTC). Schedules due before it belong to the catch-up prompt.</summary>
	internal static readonly DateTime StartedUtc = DateTime.UtcNow;

	/// <summary>1.0.23: started by the Windows sign-in entry (Settings > Background > Start with Windows): open hidden in
	/// the tray.</summary>
	internal static bool StartedInBackground;

	/// <summary>1.0.23: a second start signals this event so the running copy shows its window (also when it is hidden in
	/// the tray, where it has no window handle another process could find).</summary>
	internal const string ShowWindowEventName = "YajesPlus.ShowWindow";

	[STAThread]
	private static void Main(string[] args)
	{
		StartupTrace.Mark("Program.Main start");
		Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
		if (Edition.Store && MapsCommandLine.Handles(args))
		{
			// Store edition: no Google Maps engine, no daily Maps task. Leave a result file the caller can read.
			try
			{
				if (args.Length > 1 && string.Equals(args[0], "--maps-engine-install", StringComparison.OrdinalIgnoreCase) && args[1].Length > 0)
				{
					File.WriteAllText(args[1], "{\"ok\":false,\"edition\":\"store\",\"error\":\"Google Maps search is not part of the Microsoft Store edition.\"}");
				}
			}
			catch (Exception)
			{
			}
			Environment.ExitCode = 3;
			return;
		}
		if (MapsCommandLine.Handles(args))
		{
			// Background Google Maps commands (the daily refresh, the engine download) run while the app is open too,
			// so they come before the single-instance check and never show a window. They never copy the data folder.
			PrepareSysFiles();
			PrepareDataFolders();
			Environment.ExitCode = MapsCommandLine.Run(args);
			return;
		}
		StartedInBackground = BackgroundOptions.TakeBackgroundSwitch(ref args);
		bool createdNew;
		singleInstanceMutex = new Mutex(true, "YajesPlus.SingleInstance", out createdNew);
		if (!createdNew)
		{
			if (!StartedInBackground)
			{
				ActivateExistingInstance();
			}
			return;
		}
		StartupStatus.Begin(Application.ProductVersion);
		StartupStatus.Mark(PackageIdentity.IsPackaged ? "package: " + PackageIdentity.FullName : "package: none (MSI)");
		if (Edition.Store)
		{
			StartupStatus.Mark("edition: store");
		}
		dataMigrationAllowed = true;
		Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", AppPaths.WebView2Folder());
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.ThreadException += OnThreadException;
		AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
		Task<Dictionary<object, object>> licenseTask = null;
		PrepareSysFiles();
		if (!Edition.Store)
		{
			StartupRunKey.Ensure();
		}
		licenseTask = Task.Run(() =>
		{
			// 1.0.30: the device's free 3-day trial is read (or started) first, so the splash knows it as soon as the
			// licence answer is there. Local only (files, registry, machine id); nothing is sent anywhere.
			try
			{
				TrialClock.Load();
			}
			catch (Exception)
			{
			}
			return LicenseControl.CheckLicenseFile();
		});
		// The activation and workspace windows reuse this environment instead of creating their own later.
		WebUiAssets.Prewarm();
		if (!Edition.Store)
		{
			// Store edition: no ChromeDriver (it would be downloaded to match the installed Chrome).
			System.Threading.Tasks.Task.Run(delegate
			{
				try
				{
					ChromeDriverProvisioner.EnsureDriverFolder();
				}
				catch (Exception)
				{
				}
			});
		}

		try
		{
			using FrmSplash frmSplash = new FrmSplash(licenseTask, PrepareDataFolders);
			Application.Run(frmSplash);
			if (frmSplash.CompletadoSucc)
			{
				StartupTrace.Mark("YajesForm ctor start");
				YajesForm mainForm = new YajesForm(args);
				StartupTrace.Mark("YajesForm ctor done");
				Application.Run(mainForm);
			}
		}
		catch (Exception ex)
		{
			LogCrash(ex);
			ShowMessage("Yajes Plus could not start. Details were saved to:\n" + LogPath,
				"تعذّر تشغيل ياجس بلس. حُفظت التفاصيل في:\n" + LogPath, MessageBoxIcon.Error);
		}
	}

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

	private static void ActivateExistingInstance()
	{
		try
		{
			// 1.0.23: the running copy listens for this (it may be hidden in the tray).
			if (EventWaitHandle.TryOpenExisting(ShowWindowEventName, out EventWaitHandle show))
			{
				using (show)
				{
					show.Set();
				}
			}
		}
		catch (Exception)
		{
		}
		try
		{
			using (Process current = Process.GetCurrentProcess())
			{
				foreach (Process process in Process.GetProcessesByName(current.ProcessName))
				{
					using (process)
					{
						if (process.Id == current.Id || process.MainWindowHandle == IntPtr.Zero)
						{
							continue;
						}
						ShowWindow(process.MainWindowHandle, 9);
						SetForegroundWindow(process.MainWindowHandle);
						break;
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static bool sysFilesWarningShown;

	/// <summary>
	/// Runs before anything can call WASender.Config.GetSysFolderPath(): decides the data folder (1.0.22: copies
	/// %ProgramData%\YajesPlus to %LocalAppData%\YajesPlus\Data once, see AppPaths), then makes sure SysFiles holds db.db and chatTemplate.csv so that method never has to copy them from
	/// the working directory (the cause of "Could not find file 'db.db'").
	/// </summary>
	private static void PrepareSysFiles()
	{
		try
		{
			DataMigrationResult data = AppPaths.Initialize(dataMigrationAllowed);
			StartupTrace.Mark("Data folder " + data.State + ": " + data.Root);
		}
		catch (Exception ex)
		{
			AppPaths.Log("Data folder: " + ex);
		}
		try
		{
			SysFilesBootstrap.Ensure();
			StartupTrace.Mark("SysFiles ready");
		}
		catch (Exception ex)
		{
			LogCrash(ex);
			if (!sysFilesWarningShown)
			{
				sysFilesWarningShown = true;
				string folder = "";
				try
				{
					folder = SysFilesBootstrap.SysFolder;
				}
				catch (Exception)
				{
				}
				string where = folder.Length > 0 ? "\n" + folder : "";
				ShowMessage("Yajes Plus could not prepare its data folder." + where + "\n\nAccounts and schedules may not open until this is fixed. Make sure the folder is not read-only, then reopen Yajes Plus. Details were saved to:\n" + LogPath,
					"تعذّر على ياجس بلس تجهيز مجلد البيانات." + where + "\n\nقد لا تُفتح الحسابات والجداول حتى تُحل المشكلة. تأكد أن المجلد ليس للقراءة فقط، ثم أعد فتح ياجس بلس. حُفظت التفاصيل في:\n" + LogPath,
					MessageBoxIcon.Warning);
			}
		}
	}

	internal static void PrepareDataFolders()
	{
		AppPaths.Initialize(dataMigrationAllowed);
		TightenDataFolderPermissions();
		try
		{
			SysFilesBootstrap.Ensure();
		}
		catch (Exception ex)
		{
			Utils.LogError("SysFiles.Ensure", ex);
		}
		Func<string>[] folderGetters =
		{
			WASender.Config.GetSysFolderPath,
			WASender.Config.GetProfilesFolderPath,
			WASender.Config.GetTempFolderPath,
			WASender.Config.GetProcessLoggerFolderPath,
			WASender.Config.GetChromeProfileFolder,
			WASender.Config.GetChromeProfileFolderBot,
			WASender.Config.GetChromeProfileFolderGMAP
		};
		foreach (Func<string> getFolder in folderGetters)
		{
			try
			{
				string folder = getFolder();
				if (!string.IsNullOrEmpty(folder))
				{
					Directory.CreateDirectory(folder);
				}
			}
			catch
			{
			}
		}
		StartupTrace.Mark("Data folders prepared");
	}

	// Only for the old shared %ProgramData% folder (while it is still in use). The per-user folder in %LocalAppData%
	// already belongs to the user alone, and nothing is created in %ProgramData% any more.
	private static void TightenDataFolderPermissions()
	{
		if (!AppPaths.UsingLegacyData)
		{
			return;
		}
		try
		{
			string folder = AppPaths.DataRoot;
			if (!Directory.Exists(folder))
			{
				return;
			}
			System.Security.AccessControl.DirectorySecurity security = Directory.GetAccessControl(folder);
			security.SetAccessRuleProtection(true, false);
			foreach (System.Security.AccessControl.FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(System.Security.Principal.NTAccount)))
			{
				security.RemoveAccessRule(rule);
			}
			System.Security.AccessControl.InheritanceFlags inherit = System.Security.AccessControl.InheritanceFlags.ContainerInherit | System.Security.AccessControl.InheritanceFlags.ObjectInherit;
			security.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User, System.Security.AccessControl.FileSystemRights.FullControl, inherit, System.Security.AccessControl.PropagationFlags.None, System.Security.AccessControl.AccessControlType.Allow));
			security.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.LocalSystemSid, null), System.Security.AccessControl.FileSystemRights.FullControl, inherit, System.Security.AccessControl.PropagationFlags.None, System.Security.AccessControl.AccessControlType.Allow));
			security.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.BuiltinAdministratorsSid, null), System.Security.AccessControl.FileSystemRights.FullControl, inherit, System.Security.AccessControl.PropagationFlags.None, System.Security.AccessControl.AccessControlType.Allow));
			Directory.SetAccessControl(folder, security);
		}
		catch (Exception ex)
		{
			Utils.LogError("DataFolder.Acl", ex);
		}
	}

	private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
	{
		LogCrash(e.Exception);
		ToastHost toast = ToastHost.Current;
		if (toast != null && !toast.IsDisposed)
		{
			toast.Show(Strings.IsRTL() ? "حدث خطأ غير متوقع، لكن عملك محفوظ. سُجّلت التفاصيل في ملف السجل." : "Something went wrong, but your work is safe. Details were saved to the log.", Alert.enmType.Error);
			return;
		}
		ShowMessage("This window could not open. Your work is safe. Details were saved to:\n" + LogPath,
			"تعذّر فتح هذه النافذة، لكن عملك محفوظ. حُفظت التفاصيل في:\n" + LogPath, MessageBoxIcon.Error);
	}

	// Error boxes in the interface language, right-to-left in Arabic, titled with the app name in that language.
	private static void ShowMessage(string english, string arabic, MessageBoxIcon icon)
	{
		bool rtl = false;
		try
		{
			rtl = Strings.IsRTL();
		}
		catch
		{
		}
		MessageBox.Show(rtl ? arabic : english, rtl ? "ياجس بلس" : "Yajes Plus", MessageBoxButtons.OK, icon, MessageBoxDefaultButton.Button1,
			rtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : 0);
	}

	private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
	{
		if (e.ExceptionObject is Exception ex)
		{
			LogCrash(ex);
		}
	}

	private static void LogCrash(Exception ex)
	{
		try
		{
			Directory.CreateDirectory(DataFolder);
			if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 524288)
			{
				File.Copy(LogPath, LogPath + ".old", overwrite: true);
				File.WriteAllText(LogPath, "");
			}
			string log = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n"
				+ ex.ToString() + "\r\n\r\n";
			File.AppendAllText(LogPath, log);
		}
		catch
		{
		}
	}
}
