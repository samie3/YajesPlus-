using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HelloWhats.UI;

public class MainPreview : Control
{
	private const int BubbleMaxWidth = 340;

	private const int BubbleInset = 12;

	private const int BubbleRadius = 12;

	private const int Edge = 8;

	private const string Placeholder = "Your message will appear here as you type.";

	private static readonly TextFormatFlags TextFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Top | TextFormatFlags.Left;

	private string message = "";

	public MainPreview()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
		BackColor = Theme.Canvas;
	}

	public string Message
	{
		get
		{
			return message;
		}
		set
		{
			string text = value ?? "";
			if (message == text)
			{
				return;
			}
			message = text;
			Invalidate();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		if (message.Trim().Length == 0)
		{
			TextRenderer.DrawText(g, Placeholder, Theme.BodyFont, new Rectangle(Edge, Edge, Math.Max(0, Width - Edge * 2), Math.Max(0, Height - Edge * 2)), Theme.InkMuted, TextFlags);
			return;
		}
		int maxTextWidth = Math.Max(40, Math.Min(BubbleMaxWidth, Width - Edge * 2) - BubbleInset * 2);
		Size fullSize = TextRenderer.MeasureText(message, Theme.BodyFont, new Size(maxTextWidth, int.MaxValue), TextFlags);
		int textWidth = Math.Min(maxTextWidth, fullSize.Width);
		Size textSize = TextRenderer.MeasureText(message, Theme.BodyFont, new Size(textWidth, int.MaxValue), TextFlags);
		Rectangle bubble = new Rectangle(Edge, Edge, textWidth + BubbleInset * 2, textSize.Height + BubbleInset * 2);
		using (GraphicsPath path = RoundedRectangle(bubble, BubbleRadius))
		using (SolidBrush brush = new SolidBrush(Theme.Bubble))
		{
			g.FillPath(brush, path);
		}
		TextRenderer.DrawText(g, message, Theme.BodyFont, new Rectangle(bubble.X + BubbleInset, bubble.Y + BubbleInset, textWidth, textSize.Height), Theme.Ink, TextFlags);
	}

	private static GraphicsPath RoundedRectangle(Rectangle rect, int radius)
	{
		int diameter = radius * 2;
		GraphicsPath path = new GraphicsPath();
		path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
		path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
		path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
		path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
		path.CloseFigure();
		return path;
	}
}
