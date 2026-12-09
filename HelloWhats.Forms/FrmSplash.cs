using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HelloWhats;

namespace HelloWhats.Forms;

public class FrmSplash : Form
{
	private Icon _mainIcon;

	public bool CompletadoSucc { get; set; }

	public FrmSplash()
	{
		_mainIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		init();
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
			Task<Dictionary<object, object>> licenseTask = Task.Run(() => LicenseControl.CheckLicenseFile(), cts.Token);
			if (licenseTask.Wait(20000, cts.Token) && LicenseGate.IsValid(licenseTask.Result))
			{
				CompletadoSucc = true;
				return;
			}
		}
		catch
		{
		}
		try
		{
			ActivateOnline activateOnline = new ActivateOnline(this);
			Hide();
			activateOnline.ShowDialog();
		}
		catch (Exception ex)
		{
			Console.WriteLine("FrmSplash: " + ex.Message);
		}
	}

	public void init()
	{
		base.FormBorderStyle = FormBorderStyle.None;
		base.ControlBox = false;
		base.MinimizeBox = false;
		base.MaximizeBox = false;
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool DestroyIcon(IntPtr hIcon);
}
