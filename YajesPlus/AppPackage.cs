using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace YajesPlus;

/// <summary>
/// Microsoft Store (MSIX) awareness. When the app runs from its MSIX package:
/// - the install folder (C:\Program Files\WindowsApps\...) is read-only, so nothing may be written next to the exe;
/// - %LOCALAPPDATA% writes are redirected into %LOCALAPPDATA%\Packages\&lt;family name&gt;\LocalCache\Local, so the
///   per-user data folder is resolved to that physical location (the same files the redirection shows the app, and
///   the location child processes such as WebView2 and the Google Maps engine see too);
/// - the Store delivers updates, so the built-in updater is off;
/// - other programs (Task Scheduler) start the app through its execution alias, whose path never changes on update.
/// Outside a package (MSI / ZIP installs) every value is the classic one.
/// </summary>
internal static class AppPackage
{
	private const int ErrorInsufficientBuffer = 122;

	private static readonly Lazy<string> familyName = new Lazy<string>(ReadFamilyName);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern int GetCurrentPackageFamilyName(ref int packageFamilyNameLength, StringBuilder packageFamilyName);

	/// <summary>True when the process runs with MSIX package identity (installed from the Store or a test MSIX).</summary>
	public static bool IsPackaged => familyName.Value.Length > 0;

	/// <summary>The package family name (Name_PublisherHash), or "" when not packaged.</summary>
	public static string FamilyName => familyName.Value;

	/// <summary>%LOCALAPPDATA%\YajesPlus, or its physical per-package location when packaged.</summary>
	public static string LocalDataRoot
	{
		get
		{
			string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			if (IsPackaged)
			{
				return Path.Combine(local, "Packages", FamilyName, "LocalCache", "Local", "YajesPlus");
			}
			return Path.Combine(local, "YajesPlus");
		}
	}

	/// <summary>A writable folder for files the classic build kept next to the exe (theme_config.json).</summary>
	public static string WritableAppFolder => IsPackaged ? LocalDataRoot : System.Windows.Forms.Application.StartupPath;

	/// <summary>The path other programs use to start the app: the execution alias when packaged, else the exe.</summary>
	public static string LaunchPath
	{
		get
		{
			if (IsPackaged)
			{
				string alias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "YajesPlus.exe");
				if (File.Exists(alias))
				{
					return alias;
				}
			}
			return System.Windows.Forms.Application.ExecutablePath;
		}
	}

	private static string ReadFamilyName()
	{
		try
		{
			int length = 0;
			int result = GetCurrentPackageFamilyName(ref length, null);
			if (result != ErrorInsufficientBuffer || length <= 0)
			{
				return ""; // APPMODEL_ERROR_NO_PACKAGE (15700): not packaged
			}
			StringBuilder name = new StringBuilder(length);
			if (GetCurrentPackageFamilyName(ref length, name) != 0)
			{
				return "";
			}
			return name.ToString();
		}
		catch (EntryPointNotFoundException)
		{
			return ""; // Windows 7 / 8.0: no package API, never packaged
		}
		catch (Exception)
		{
			return "";
		}
	}
}
