using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HelloWhats.Alerts;

namespace HelloWhats.UI;

public sealed class ToastHost : UserControl
{
	public static ToastHost Current;

	private const int ToastWidth = 420;

	private const int Gap = 8;

	private readonly List<ToastCard> cards = new List<ToastCard>();

	public ToastHost()
	{
		SetStyle(ControlStyles.SupportsTransparentBackColor, true);
		BackColor = Color.Transparent;
		Width = ToastWidth;
		Height = 0;
		Visible = false;
	}

	public void Relayout()
	{
		if (Parent == null)
		{
			return;
		}
		int height = 0;
		foreach (ToastCard card in cards)
		{
			height += card.Height + Gap;
		}
		if (cards.Count > 0)
		{
			height -= Gap;
		}
		Height = Math.Max(0, height);
		Width = ToastWidth;
		int bottomInset = 24;
		ActivityBar busy = ActivityBar.Current;
		if (busy != null && !busy.IsDisposed && busy.Visible)
		{
			bottomInset += busy.Height;
		}
		Left = Math.Max(12, Parent.ClientSize.Width - Width - 24);
		Top = Math.Max(12, Parent.ClientSize.Height - Height - bottomInset);
	}

	public void Show(string message, Alert.enmType type)
	{
		if (InvokeRequired)
		{
			BeginInvoke(new Action(delegate
			{
				Show(message, type);
			}));
			return;
		}
		AddCard(new ToastCard(message, type, null, null, autoClose: true), clearOthers: false);
	}

	public void Confirm(string message, string actionText, Action action)
	{
		if (InvokeRequired)
		{
			BeginInvoke(new Action(delegate
			{
				Confirm(message, actionText, action);
			}));
			return;
		}
		AddCard(new ToastCard(message, Alert.enmType.Warning, actionText, action, autoClose: false), clearOthers: true);
	}

	private void AddCard(ToastCard card, bool clearOthers)
	{
		if (clearOthers)
		{
			foreach (ToastCard old in cards.ToArray())
			{
				Controls.Remove(old);
				old.Dispose();
			}
			cards.Clear();
		}
		cards.Insert(0, card);
		Controls.Add(card);
		card.Dismissed += delegate
		{
			RemoveCard(card);
		};
		Relayout();
		LayoutCards();
		Visible = true;
		BringToFront();
	}

	private void RemoveCard(ToastCard card)
	{
		if (!cards.Contains(card))
		{
			return;
		}
		cards.Remove(card);
		Controls.Remove(card);
		card.Dispose();
		Relayout();
		LayoutCards();
		Visible = cards.Count > 0;
	}

	private void LayoutCards()
	{
		int bottom = Height;
		for (int i = cards.Count - 1; i >= 0; i--)
		{
			ToastCard card = cards[i];
			bottom -= card.Height;
			card.SetBounds(0, bottom, Width, card.Height);
			bottom -= Gap;
		}
	}

	private sealed class ToastCard : Panel
	{
		private static readonly Font GlyphFont = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);

		private static readonly Font CloseFont = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point);

		private readonly string message;

		private readonly Alert.enmType type;

		private readonly Timer timer = new Timer();

		private readonly Label closeLabel = new Label();

		private readonly Label messageLabel = new Label();

		private bool dismissed;

		public event EventHandler Dismissed;

		public ToastCard(string message, Alert.enmType type, string actionText, Action action, bool autoClose)
		{
			this.message = message;
			this.type = type;
			Width = ToastWidth;
			DoubleBuffered = true;
			BackColor = Theme.Surface;
			Font = Theme.BodyFont;
			Padding = new Padding(16);
			AccessibleName = message;
			AccessibleRole = AccessibleRole.Alert;
			int reserved = 40 + (actionText != null ? 128 : 0);
			Size textSize = TextRenderer.MeasureText(message ?? "", Theme.BodyFont, new Size(Width - 72 - reserved, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
			int actionHeight = actionText != null ? 40 : 0;
			Height = Math.Max(58, textSize.Height + 30 + actionHeight);
			messageLabel.Text = message;
			messageLabel.Font = Theme.BodyFont;
			messageLabel.ForeColor = Theme.Ink;
			messageLabel.BackColor = Color.Transparent;
			messageLabel.AutoSize = false;
			messageLabel.SetBounds(56, 15, Width - 72 - (actionText != null ? 128 : 0), Height - 20);
			messageLabel.AccessibleName = message;
			Controls.Add(messageLabel);
			closeLabel.Text = "\u00D7";
			closeLabel.Font = CloseFont;
			closeLabel.ForeColor = Theme.InkMuted;
			closeLabel.AutoSize = false;
			closeLabel.TextAlign = ContentAlignment.MiddleCenter;
			closeLabel.Size = new Size(24, 24);
			closeLabel.Location = new Point(Width - 32, 8);
			closeLabel.Cursor = Cursors.Hand;
			closeLabel.AccessibleName = "Dismiss";
			closeLabel.Click += delegate
			{
				Dismiss();
			};
			Controls.Add(closeLabel);
			if (actionText != null)
			{
				Button cancel = new Button();
				cancel.Text = "Cancel";
				Theme.StyleSecondary(cancel);
				cancel.Size = new Size(86, 30);
				cancel.Location = new Point(Width - 16 - 86, Height - 40);
				cancel.Click += delegate
				{
					Dismiss();
				};
				Controls.Add(cancel);
				Button confirm = new Button();
				confirm.Text = actionText;
				Theme.StyleDanger(confirm);
				confirm.Size = new Size(100, 30);
				confirm.Location = new Point(Width - 16 - 86 - 8 - 100, Height - 40);
				confirm.Click += delegate
				{
					try
					{
						action?.Invoke();
					}
					catch (Exception ex)
					{
						Utils.LogError("ToastAction", ex);
					}
					Dismiss();
				};
				Controls.Add(confirm);
			}
			timer.Tick += delegate
			{
				timer.Stop();
				Dismiss();
			};
			if (autoClose)
			{
				timer.Interval = 5000;
				timer.Start();
				MouseEnter += delegate
				{
					timer.Stop();
				};
				MouseLeave += delegate
				{
					if (!dismissed)
					{
						timer.Interval = 2500;
						timer.Start();
					}
				};
			}
		}

		private void Dismiss()
		{
			if (dismissed)
			{
				return;
			}
			dismissed = true;
			timer.Stop();
			Dismissed?.Invoke(this, EventArgs.Empty);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				timer.Dispose();
			}
			base.Dispose(disposing);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			Rectangle frame = new Rectangle(0, 0, Width - 1, Height - 1);
			using (GraphicsPath path = RoundedRect(frame, 10))
			using (SolidBrush fill = new SolidBrush(Theme.Surface))
			using (Pen border = new Pen(Theme.Border))
			{
				g.FillPath(fill, path);
				g.DrawPath(border, path);
			}
			Color accent = AccentColor(type);
			using (SolidBrush accentBrush = new SolidBrush(accent))
			{
				g.FillRectangle(accentBrush, 0, 12, 4, Height - 24);
			}
			using (SolidBrush soft = new SolidBrush(SoftColor(type)))
			{
				g.FillEllipse(soft, 18, 16, 26, 26);
			}
			TextRenderer.DrawText(g, Glyph(type), GlyphFont, new Rectangle(18, 16, 26, 26), accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}

		private bool HasActions => Controls.Count > 1;

		private static string Glyph(Alert.enmType type)
		{
			switch (type)
			{
			case Alert.enmType.Success:
				return "\u2713";
			case Alert.enmType.Warning:
				return "!";
			case Alert.enmType.Error:
				return "\u00D7";
			default:
				return "i";
			}
		}

		private static Color AccentColor(Alert.enmType type)
		{
			switch (type)
			{
			case Alert.enmType.Success:
				return Theme.Success;
			case Alert.enmType.Warning:
				return Theme.Warning;
			case Alert.enmType.Error:
				return Theme.Danger;
			default:
				return Theme.Navy;
			}
		}

		private static Color SoftColor(Alert.enmType type)
		{
			switch (type)
			{
			case Alert.enmType.Success:
				return Theme.SuccessSoft;
			case Alert.enmType.Warning:
				return Theme.WarningSoft;
			case Alert.enmType.Error:
				return Theme.DangerSoft;
			default:
				return Theme.NavySoft;
			}
		}

		private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
		{
			int diameter = radius * 2;
			GraphicsPath path = new GraphicsPath();
			path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
			path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
			path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
			path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
			path.CloseFigure();
			return path;
		}
	}
}
