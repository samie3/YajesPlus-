using System;
using System.Drawing;
using System.Windows.Forms;

namespace YajesPlus.UI;

/// <summary>
/// Native start screen (logo, name, a short line in English and Arabic, a brand progress bar) that covers a WebView2
/// window until its first page has finished loading, so a window never shows an empty page while WebView2 starts,
/// the one-time storage copy runs, or the page loads. Optional close button for borderless windows.
/// </summary>
internal sealed class StartupSplash : Panel
{
	private readonly Panel mark = new Panel();

	private readonly Label title = new Label();

	private readonly Label line = new Label();

	private readonly Label lineArabic = new Label();

	private readonly BrandProgress progress = new BrandProgress();

	private readonly Label close = new Label();

	private readonly Timer slowTimer = new Timer { Interval = 6000 };

	public event EventHandler CloseRequested;

	public StartupSplash(bool showClose)
	{
		Dock = DockStyle.Fill;
		BackColor = BrandVisuals.Canvas;
		DoubleBuffered = true;
		mark.Size = new Size(56, 56);
		mark.BackColor = BrandVisuals.Canvas;
		mark.Paint += (sender, e) => BrandVisuals.DrawLogo(e.Graphics, new Rectangle(0, 0, mark.Width, mark.Height));
		title.Text = "Yajes Plus";
		title.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
		title.ForeColor = BrandVisuals.Ink;
		title.BackColor = BrandVisuals.Canvas;
		title.TextAlign = ContentAlignment.MiddleCenter;
		title.AutoSize = false;
		line.Text = "Starting…";
		line.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
		line.ForeColor = BrandVisuals.Muted;
		line.BackColor = BrandVisuals.Canvas;
		line.TextAlign = ContentAlignment.MiddleCenter;
		line.AutoSize = false;
		lineArabic.Text = "جارٍ التشغيل…";
		lineArabic.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
		lineArabic.ForeColor = BrandVisuals.Muted;
		lineArabic.BackColor = BrandVisuals.Canvas;
		lineArabic.TextAlign = ContentAlignment.MiddleCenter;
		lineArabic.RightToLeft = RightToLeft.Yes;
		lineArabic.AutoSize = false;
		progress.BackColor = BrandVisuals.Canvas;
		close.Text = "✕";
		close.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
		close.ForeColor = BrandVisuals.Muted;
		close.BackColor = BrandVisuals.Canvas;
		close.TextAlign = ContentAlignment.MiddleCenter;
		close.AutoSize = false;
		close.Cursor = Cursors.Hand;
		close.Visible = showClose;
		close.Click += (sender, e) => CloseRequested?.Invoke(this, EventArgs.Empty);
		close.MouseEnter += (sender, e) => close.ForeColor = BrandVisuals.Ink;
		close.MouseLeave += (sender, e) => close.ForeColor = BrandVisuals.Muted;
		slowTimer.Tick += (sender, e) =>
		{
			slowTimer.Stop();
			if (Visible)
			{
				line.Text = "Still starting. The first start can take a little longer…";
				lineArabic.Text = "ما زال التشغيل جاريًا. قد يستغرق التشغيل الأول وقتًا أطول قليلًا…";
			}
		};
		VisibleChanged += (sender, e) =>
		{
			slowTimer.Stop();
			if (Visible)
			{
				slowTimer.Start();
			}
		};
		Controls.Add(title);
		Controls.Add(line);
		Controls.Add(lineArabic);
		Controls.Add(progress);
		Controls.Add(mark);
		Controls.Add(close);
		Resize += (sender, e) => LayoutParts();
		LayoutParts();
	}

	private void LayoutParts()
	{
		int width = ClientSize.Width;
		int center = width / 2;
		int y = Math.Max(0, ClientSize.Height / 2 - 92);
		mark.SetBounds(center - 28, y, 56, 56);
		title.SetBounds(0, y + 68, width, 30);
		line.SetBounds(0, y + 100, width, 22);
		lineArabic.SetBounds(0, y + 122, width, 22);
		progress.SetBounds(center - 120, y + 158, 240, 4);
		close.SetBounds(Math.Max(0, width - 44), 6, 36, 30);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			slowTimer.Stop();
			slowTimer.Dispose();
		}
		base.Dispose(disposing);
	}
}
