using System;
using System.Windows.Forms;

namespace YajesPlus;

/// <summary>
/// The main window checks the activation itself, before anything in it loads (pages, schedules, WhatsApp, background
/// services). Program.Main only opens it after the splash screen accepted a license, but the window does not rely on
/// that: whoever opens it without a valid activation gets the activation screen, and when that is closed without a valid
/// key the main window closes without ever being shown.
/// </summary>
public partial class YajesForm
{
	private bool activationRefused;

	/// <summary>True when the window closed itself because there was no valid activation.</summary>
	internal bool ActivationRefused => activationRefused;

	protected override void OnLoad(EventArgs e)
	{
		if (!LicenseSession.CanOpenWorkspace)
		{
			StartupStatus.Mark("main window opened without activation, showing activation");
			try
			{
				using ActivateOnline activation = new ActivateOnline();
				activation.ShowDialog();
			}
			catch (Exception ex)
			{
				Utils.LogError("YajesForm.Activation", ex);
			}
			if (!LicenseSession.CanOpenWorkspace)
			{
				// Never shown, nothing loaded (the Load handlers and Shown are skipped); close at once.
				activationRefused = true;
				StartupStatus.Mark("main window closed: not activated");
				ShowInTaskbar = false;
				Opacity = 0;
				BeginInvoke(new Action(Close));
				return;
			}
		}
		base.OnLoad(e);
	}

	protected override void OnShown(EventArgs e)
	{
		if (activationRefused || !LicenseSession.CanOpenWorkspace)
		{
			return;
		}
		base.OnShown(e);
	}

	protected override void SetVisibleCore(bool value)
	{
		base.SetVisibleCore(value && !activationRefused);
	}
}
