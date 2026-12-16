using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus;

namespace YajesPlus.Forms;

public class FrmSplash : Form
{
	private const int BrandWidth = 420;

	private const int BrandHeight = 232;

	private static readonly Color Brand = Color.FromArgb(17, 17, 89);

	private static readonly Bitmap Logo = LoadLogo();

	private static readonly Color Canvas = Color.FromArgb(245, 246, 248);

	private static readonly Color Ink = Color.FromArgb(16, 24, 40);

	private static readonly Color Muted = Color.FromArgb(102, 112, 133);

	private readonly Panel mark;

	private readonly Label title;

	private readonly Label subtitle;

	private readonly Label subtitleArabic;

	private readonly ProgressBar progress;

	private bool started;

	private readonly Task<Dictionary<object, object>> licenseTask;

	private readonly Action prepareData;

	public bool CompletadoSucc { get; set; }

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
		progress = new ProgressBar
		{
			Style = ProgressBarStyle.Marquee,
			MarqueeAnimationSpeed = 30,
			Size = new Size(240, 6)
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

	private static Bitmap LoadLogo()
	{
		try
		{
			using Stream stream = typeof(FrmSplash).Assembly.GetManifestResourceStream("YajesPlus.app.ico");
			if (stream != null)
			{
				using Icon icon = new Icon(stream, new Size(64, 64));
				return icon.ToBitmap();
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private void PaintMark(object sender, PaintEventArgs e)
	{
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (Logo != null)
		{
			e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			e.Graphics.DrawImage(Logo, new Rectangle(0, 0, mark.Width, mark.Height));
			return;
		}
		Rectangle bounds = new Rectangle(0, 0, mark.Width - 1, mark.Height - 1);
		using GraphicsPath path = RoundedRect(bounds, 15);
		using SolidBrush brush = new SolidBrush(Brand);
		e.Graphics.FillPath(brush, path);
		using Font font = new Font("Segoe UI", 22F, FontStyle.Bold);
		TextRenderer.DrawText(e.Graphics, "Y", font, mark.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}

	private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
	{
		int diameter = radius * 2;
		GraphicsPath path = new GraphicsPath();
		path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
		path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
		path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
		path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
		path.CloseFigure();
		return path;
	}

	private void LayoutSplash()
	{
		int center = ClientSize.Width / 2;
		mark.SetBounds(center - 28, 40, 56, 56);
		title.SetBounds(0, 108, ClientSize.Width, 30);
		subtitle.SetBounds(0, 140, ClientSize.Width, 20);
		subtitleArabic.SetBounds(0, 160, ClientSize.Width, 20);
		progress.SetBounds(center - 120, 194, 240, 6);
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
					valid = LicenseGate.IsValid(await check);
				}
				catch (Exception)
				{
				}
			}
			StartupTrace.Mark("License check finished, valid=" + valid);
		}
		catch (Exception ex)
		{
			StartupTrace.Mark("License check error: " + ex.Message);
		}
		try
		{
			await prepareTask;
		}
		catch (Exception ex)
		{
			StartupTrace.Mark("Data folder preparation error: " + ex.Message);
		}
		if (valid)
		{
			CompletadoSucc = true;
			Close();
			return;
		}
		try
		{
			ActivateOnline activateOnline = new ActivateOnline(this);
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
