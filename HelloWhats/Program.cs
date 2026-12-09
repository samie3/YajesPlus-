using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using HelloWhats.Alerts;
using HelloWhats.Forms;
using HelloWhats.GoogleMaps;
using HelloWhats.UI;

namespace HelloWhats;

internal static class Program
{
	private static readonly string DataFolder = Path.Combine(
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		"YajesPlus");

	private static readonly string LogPath = Path.Combine(DataFolder, "yajesplus_crash.log");

	[STAThread]
	private static void Main(string[] args)
	{
		Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
		Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", Path.Combine(DataFolder, "WebView2"));
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.ThreadException += OnThreadException;
		AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
		PrepareDataFolders();
		if (MapsCommandLine.Handles(args))
		{
			Environment.ExitCode = MapsCommandLine.Run(args);
			return;
		}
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

		try
		{
			FrmSplash frmSplash = new FrmSplash();
			if (frmSplash.CompletadoSucc)
			{
				Application.Run(new WaSenderForm(args));
			}
			else
			{
				MessageBox.Show("Activation cancelled", "Yajes Plus");
			}
		}
		catch (Exception ex)
		{
			LogCrash(ex);
			MessageBox.Show("Error: " + ex.Message + "\n\nFull details: " + LogPath,
				"Yajes Plus Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private static void PrepareDataFolders()
	{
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
	}

	private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
	{
		LogCrash(e.Exception);
		ToastHost toast = ToastHost.Current;
		if (toast != null && !toast.IsDisposed)
		{
			toast.Show("Something went wrong, but your work is safe. Details were saved to the log.", Alert.enmType.Error);
			return;
		}
		MessageBox.Show("This window could not open. Your work is safe. Details were saved to: " + LogPath,
			"Yajes Plus Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
