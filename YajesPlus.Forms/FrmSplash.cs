using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus;
using YajesPlus.UI;

namespace YajesPlus.Forms;

public class FrmSplash : Form
{
	private const int BrandWidth = 420;

	private const int BrandHeight = 232;

	private static readonly Color Brand = BrandVisuals.Navy;

	private static readonly Color Canvas = BrandVisuals.Canvas;

	private static readonly Color Ink = Color.FromArgb(16, 24, 40);

	private static readonly Color Muted = Color.FromArgb(102, 112, 133);

	private readonly Panel mark;

	private readonly Label title;

	private readonly Label subtitle;

	private readonly Label subtitleArabic;

	private readonly BrandProgress progress;

	private bool started;

	private readonly Task<Dictionary<object, object>> licenseTask;

	private readonly Action prepareData;

	/// <summary>True once this run holds a valid activation (LicenseSession); the main window checks it again itself.</summary>
	public bool CompletadoSucc => LicenseSession.CanOpenWorkspace;

	public FrmSplash(Task<Dictionary<object, object>> _licenseTask, Action _prepareData)
	{
		licenseTask = _licenseTask;
		prepareData = _prepareData;
		StartupTrace.Mark("FrmSplash ctor start");
		FormBorderStyle = FormBorderStyle.None;
		StartPosition = FormStartPosition.CenterScreen;
		Size = new Size(420, 232);
		BackColor = Canvas;
		ShowInTaskbar = false;
		TopMost = true;
		DoubleBuffered = true;
		mark = new Panel
		{
			Size = new Size(56, 56),
			BackColor = Canvas
		};
		mark.Paint += PaintMark;
		title = new Label
		{
			Text = "Yajes Plus",
			Font = new Font("Segoe UI", 14F, FontStyle.Bold),
			ForeColor = Ink,
			TextAlign = ContentAlignment.MiddleCenter,
			AutoSize = false,
			BackColor = Canvas
		};
		subtitle = new Label
		{
			Text = "Starting your workspace…",
			Font = new Font("Segoe UI", 9F, FontStyle.Regular),
			ForeColor = Muted,
			TextAlign = ContentAlignment.MiddleCenter,
			AutoSize = false,
			BackColor = Canvas
		};
		subtitleArabic = new Label
		{
			Text = "جارٍ تجهيز مساحة العمل…",
			Font = new Font("Segoe UI", 9F, FontStyle.Regular),
			ForeColor = Muted,
			TextAlign = ContentAlignment.MiddleCenter,
			AutoSize = false,
			RightToLeft = RightToLeft.Yes,
			BackColor = Canvas
		};
		progress = new BrandProgress
		{
			Size = new Size(240, 4)
		};
		Controls.Add(mark);
		Controls.Add(title);
		Controls.Add(subtitle);
		Controls.Add(subtitleArabic);
		Controls.Add(progress);
		Paint += PaintBrandBand;
		Resize += delegate { LayoutSplash(); };
		LayoutSplash();
	}

	private void PaintBrandBand(object sender, PaintEventArgs e)
	{
		using SolidBrush brush = new SolidBrush(Brand);
		e.Graphics.FillRectangle(brush, 0, 0, Width, 6);
	}

	private void PaintMark(object sender, PaintEventArgs e)
	{
		BrandVisuals.DrawLogo(e.Graphics, new Rectangle(0, 0, mark.Width, mark.Height));
	}

	private void LayoutSplash()
	{
		int center = ClientSize.Width / 2;
		mark.SetBounds(center - 28, 40, 56, 56);
		title.SetBounds(0, 108, ClientSize.Width, 30);
		subtitle.SetBounds(0, 140, ClientSize.Width, 20);
		subtitleArabic.SetBounds(0, 160, ClientSize.Width, 20);
		progress.SetBounds(center - 120, 196, 240, 4);
	}

	protected override async void OnShown(EventArgs e)
	{
		base.OnShown(e);
		if (started)
		{
			return;
		}
		started = true;
		await RunAsync();
	}

	private async Task RunAsync()
	{
		StartupTrace.Mark("Splash shown");
		Task prepareTask = prepareData != null ? Task.Run(prepareData) : Task.CompletedTask;
		bool valid = false;
		try
		{
			Task<Dictionary<object, object>> check = licenseTask ?? Task.Run(() => LicenseControl.CheckLicenseFile());
			StartupTrace.Mark("License check started");
			Task finished = await Task.WhenAny(check, Task.Delay(TimeSpan.FromSeconds(15)));
			if (finished == check)
			{
				try
				{
					valid = LicenseSession.Accept(await check);
				}
				catch (Exception)
				{
				}
			}
			StartupStatus.Mark(finished == check ? "license checked, valid=" + valid : "license check still running after 15 s, showing activation");
		}
		catch (Exception ex)
		{
			StartupTrace.Mark("License check error: " + ex.Message);
		}
		try
		{
			// Data folder preparation is local disk work; never let it hold the splash forever.
			if (await Task.WhenAny(prepareTask, Task.Delay(TimeSpan.FromSeconds(20))) != prepareTask)
			{
				StartupStatus.Mark("data folder preparation still running after 20 s, continuing");
				Utils.LogError("Splash.PrepareData", new TimeoutException("Preparing the data folders took longer than 20 s; continuing without waiting."));
			}
			else
			{
				await prepareTask;
			}
		}
		catch (Exception ex)
		{
			StartupTrace.Mark("Data folder preparation error: " + ex.Message);
		}
		bool trial = false;
		if (!valid && !Edition.Store)
		{
			try
			{
				trial = TrialClock.Active;
			}
			catch (Exception ex)
			{
				StartupTrace.Mark("Trial check error: " + ex.Message);
			}
		}
		if (valid || Edition.Store || trial)
		{
			// Store edition: without a key the app opens in free mode (daily allowance, no cap during the 3-day trial);
			// a key is entered in Settings. Full app (1.0.30): the workspace opens without a key while the device's
			// free 3-day trial runs; afterwards the activation screen below asks for a key, as before.
			Close();
			return;
		}
		try
		{
			using ActivateOnline activateOnline = new ActivateOnline();
			Hide();
			activateOnline.ShowDialog();
		}
		catch (Exception ex)
		{
			Utils.LogError("Splash", ex);
		}
		Close();
	}
}
