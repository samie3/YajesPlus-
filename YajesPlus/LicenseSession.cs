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

	/// <summary>The main window may open: activated, the Microsoft Store edition (opens without a key; sending locked after the trial), or this
	/// device's free 3-day trial is still running (1.0.30, <see cref="TrialClock"/>).</summary>
	public static bool CanOpenWorkspace => IsActive || Edition.Store || TrialLogic.WorkspaceAllowed(IsActive, Edition.Store, TrialClock.Active);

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
