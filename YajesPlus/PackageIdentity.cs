using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace YajesPlus;

/// <summary>
/// Whether this copy runs from an MSIX package (the Microsoft Store build) or from the MSI.
///
/// Store build rules:
///  - No self-update: the Store installs updates. updates.check answers { configured = false, store = true } and
///    updates.install refuses, so the app never downloads or runs an MSI.
///  - Windows sign-in entry and the daily Google Maps task start the app through its execution alias
///    (%LocalAppData%\Microsoft\WindowsApps\YajesPlus.exe, declared in Package.appxmanifest), never through the versioned
///    WindowsApps install folder, which changes with every Store update.
///  - Data stays in the real %LocalAppData%\YajesPlus (the manifest turns off file system and registry write
///    virtualization), so the MSI and Store builds use the same folders and nothing is written to the install folder.
/// </summary>
internal static class PackageIdentity
{
	/// <summary>Same name as the uap3:ExecutionAlias in Installer\msix\Package.appxmanifest.</summary>
	public const string ExecutionAliasName = "YajesPlus.exe";

	private const int AppModelErrorNoPackage = 15700;

	private const int ErrorInsufficientBuffer = 122;

	private static readonly Lazy<string> fullName = new Lazy<string>(ReadFullName);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder packageFullName);

	/// <summary>The package full name, or "" when not packaged (MSI install, Windows 7/8 without the API, any error).</summary>
	public static string FullName => fullName.Value;

	public static bool IsPackaged => FullName.Length > 0;

	/// <summary>Package family name (Name_PublisherId) from the full name (Name_Version_Arch_ResourceId_PublisherId), or "".</summary>
	public static string FamilyName
	{
		get
		{
			string[] parts = FullName.Split('_');
			return parts.Length >= 5 ? parts[0] + "_" + parts[parts.Length - 1] : "";
		}
	}

	/// <summary>Test builds only: YAJES_FORCE_PACKAGED=1 behaves as the Store build (no effect on real installs' data).</summary>
	public static bool BehaveAsStore => IsPackaged || Environment.GetEnvironmentVariable("YAJES_FORCE_PACKAGED") == "1";

	/// <summary>The path other programs (Run key, Task Scheduler) must use to start this app.</summary>
	public static string LaunchPath
	{
		get
		{
			if (!IsPackaged)
			{
				return Application.ExecutablePath;
			}
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", ExecutionAliasName);
		}
	}

	private static string ReadFullName()
	{
		try
		{
			int length = 0;
			int result = GetCurrentPackageFullName(ref length, null);
			if (result == AppModelErrorNoPackage || length <= 0)
			{
				return "";
			}
			if (result != ErrorInsufficientBuffer && result != 0)
			{
				return "";
			}
			StringBuilder name = new StringBuilder(length);
			result = GetCurrentPackageFullName(ref length, name);
			return result == 0 ? name.ToString() : "";
		}
		catch (Exception)
		{
			// EntryPointNotFoundException on Windows 7 / 8.0: never packaged there.
			return "";
		}
	}
}
