using System.Collections.Generic;
using System.Threading;

namespace YajesPlus;

/// <summary>
/// Whether this run of the app holds a valid activation. Only a license check that the server accepted can turn it on
/// (the splash screen's check of the saved license, or a key entered on the activation screen), and nothing turns it on
/// from outside: the main window reads it before it loads anything and sends an unactivated user to the activation
/// screen instead (YajesForm.OnLoad).
/// </summary>
internal static class LicenseSession
{
	private static int active;

	public static bool IsActive => Volatile.Read(ref active) == 1;

	/// <summary>The main window may open: activated, or the Microsoft Store edition (free mode without a key).</summary>
	public static bool CanOpenWorkspace => IsActive || Edition.Store;

	/// <summary>Takes the result of LicenseControl.CheckLicenseFile or CheckLicense; true when it was a valid license.</summary>
	public static bool Accept(IDictionary<object, object> result)
	{
		if (!LicenseGate.IsValid(result))
		{
			return false;
		}
		if (Interlocked.Exchange(ref active, 1) == 0)
		{
			StartupStatus.Mark("activation accepted");
		}
		return true;
	}
}
