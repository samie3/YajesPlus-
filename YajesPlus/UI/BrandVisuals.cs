using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace YajesPlus.UI;

/// <summary>Brand colours and the app logo for the native (non-web) startup screens.</summary>
internal static class BrandVisuals
{
	public static readonly Color Navy = Color.FromArgb(17, 17, 89);

	public static readonly Color Mint = Color.FromArgb(126, 245, 174);

	public static readonly Color Canvas = Color.FromArgb(245, 246, 248);

	public static readonly Color Ink = Color.FromArgb(16, 24, 40);

	public static readonly Color Muted = Color.FromArgb(102, 112, 133);

	public static readonly Color Track = Color.FromArgb(228, 231, 236);

	private static Bitmap logo;

	private static bool logoLoaded;

	/// <summary>The navy and mint app logo from the embedded app.ico (largest frame), or null.</summary>
	public static Bitmap Logo
	{
		get
		{
			if (!logoLoaded)
			{
				logoLoaded = true;
				try
				{
					using Stream stream = typeof(BrandVisuals).Assembly.GetManifestResourceStream("YajesPlus.app.ico");
					if (stream != null)
					{
						using Icon icon = new Icon(stream, new Size(256, 256));
						logo = icon.ToBitmap();
					}
				}
				catch (Exception)
				{
					logo = null;
				}
			}
			return logo;
		}
	}

	public static void DrawLogo(Graphics g, Rectangle bounds)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Bitmap image = Logo;
		if (image != null)
		{
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.DrawImage(image, bounds);
			return;
		}
		using GraphicsPath path = RoundedRect(new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1), Math.Max(4, bounds.Width / 4));
		using SolidBrush brush = new SolidBrush(Navy);
		g.FillPath(brush, path);
		using Font font = new Font("Segoe UI", Math.Max(9f, bounds.Height * 0.4f), FontStyle.Bold, GraphicsUnit.Pixel);
		TextRenderer.DrawText(g, "Y", font, bounds, Mint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}

	public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
	{
		int diameter = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
		GraphicsPath path = new GraphicsPath();
		path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
		path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
		path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
		path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
		path.CloseFigure();
		return path;
	}
}

/// <summary>A slim indeterminate progress bar in the brand colours (the stock bar is Windows green).</summary>
internal sealed class BrandProgress : Control
{
	private readonly Timer timer = new Timer { Interval = 16 };

	private float phase;

	public BrandProgress()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
		BackColor = BrandVisuals.Canvas;
		Size = new Size(240, 4);
		timer.Tick += (sender, e) =>
		{
			phase += 0.012f;
			if (phase > 1f)
			{
				phase -= 1f;
			}
			Invalidate();
		};
	}

	protected override void OnVisibleChanged(EventArgs e)
	{
		base.OnVisibleChanged(e);
		timer.Enabled = Visible;
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		timer.Enabled = Visible;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.Clear(BackColor);
		Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
		int radius = Math.Max(1, Height / 2);
		using (GraphicsPath path = BrandVisuals.RoundedRect(track, radius))
		using (SolidBrush brush = new SolidBrush(BrandVisuals.Track))
		{
			g.FillPath(brush, path);
		}
		int segment = Math.Max(Height * 4, Width / 3);
		float eased = (float)(0.5 - Math.Cos(phase * Math.PI) / 2.0);
		int x = (int)(-segment + (Width + segment) * eased);
		Rectangle bar = Rectangle.Intersect(new Rectangle(x, 0, segment, Height - 1), track);
		if (bar.Width > 1)
		{
			using GraphicsPath path = BrandVisuals.RoundedRect(bar, radius);
			using SolidBrush brush = new SolidBrush(BrandVisuals.Navy);
			g.FillPath(brush, path);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			timer.Dispose();
		}
		base.Dispose(disposing);
	}
}
