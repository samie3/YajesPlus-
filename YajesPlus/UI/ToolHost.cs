using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MaterialSkin.Controls;

namespace YajesPlus.UI;

public sealed class ToolHost : UserControl
{
	private readonly Panel header = new Panel();

	private readonly Button backButton = new Button();

	private readonly Label titleLabel = new Label();

	private readonly Panel body = new Panel();

	private Form current;

	private Form parked;

	private Size designSize = Size.Empty;

	private float appliedScale = 1f;

	public event EventHandler Closed;

	public Form Current => current;

	public YajesBrowser LiveBrowser
	{
		get
		{
			if (current is YajesBrowser active && !active.IsDisposed)
			{
				return active;
			}
			if (parked is YajesBrowser parkedBrowser && !parkedBrowser.IsDisposed)
			{
				return parkedBrowser;
			}
			return null;
		}
	}

	public ToolHost()
	{
		BackColor = Color.FromArgb(245, 246, 248);
		header.Dock = DockStyle.Top;
		header.Height = 58;
		header.BackColor = Color.White;
		header.Paint += (sender, e) =>
		{
			using Pen line = new Pen(Color.FromArgb(228, 231, 236));
			e.Graphics.DrawLine(line, 0, header.Height - 1, header.Width, header.Height - 1);
		};
		// One back control: an arrow pointing to the reading start (left in English, right in Arabic) and the word
		// "Tools", followed by a separator and the open tool's title.
		backButton.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
		backButton.FlatStyle = FlatStyle.Flat;
		backButton.FlatAppearance.BorderSize = 0;
		backButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(243, 244, 246);
		backButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(234, 236, 240);
		backButton.BackColor = Color.White;
		backButton.ForeColor = Color.FromArgb(71, 84, 103);
		backButton.Cursor = Cursors.Hand;
		backButton.TabStop = true;
		backButton.Text = "";
		backButton.Paint += BackButtonPaint;
		backButton.Click += (sender, e) => CloseCurrent();
		header.Controls.Add(backButton);
		header.Paint += (sender, e) =>
		{
			// The "/" between "Tools" and the title.
			if (titleLabel.Text.Length == 0)
			{
				return;
			}
			bool rtl = IsRtl;
			int x = rtl ? backButton.Left - 12 : backButton.Right + 12;
			int y = header.Height / 2;
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using Pen slash = new Pen(Color.FromArgb(208, 213, 221), 1.4f);
			e.Graphics.DrawLine(slash, x + (rtl ? -3 : 3), y - 7, x + (rtl ? 3 : -3), y + 7);
		};
		titleLabel.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
		titleLabel.ForeColor = Color.FromArgb(16, 24, 40);
		titleLabel.AutoSize = true;
		titleLabel.AutoEllipsis = true;
		header.Controls.Add(titleLabel);
		body.Dock = DockStyle.Fill;
		body.BackColor = Color.FromArgb(245, 246, 248);
		body.Padding = new Padding(16);
		body.Resize += (sender, e) => LayoutEmbedded();
		Controls.Add(body);
		Controls.Add(header);
		header.Resize += (sender, e) => LayoutHeader();
		LayoutHeader();
	}

	public void Open(Form form, string title)
	{
		if (form == null)
		{
			return;
		}
		ApplyDirection();
		if (parked == form && !form.IsDisposed)
		{
			current = form;
			SetTitle(title);
			form.Visible = true;
			Visible = true;
			BringToFront();
			LayoutEmbedded();
			BringToFront();
			return;
		}
		if (current == form && !form.IsDisposed)
		{
			SetTitle(title);
			Visible = true;
			BringToFront();
			LayoutEmbedded();
			return;
		}
		CloseCurrent();
		form.TopLevel = false;
		form.FormBorderStyle = FormBorderStyle.None;
		form.ShowInTaskbar = false;
		form.RightToLeft = YajesPlus.Strings.IsRTL() ? RightToLeft.Yes : RightToLeft.No;
		form.RightToLeftLayout = YajesPlus.Strings.IsRTL();
		form.MinimumSize = Size.Empty;
		form.MaximumSize = Size.Empty;
		form.Padding = new Padding(0);
		form.Margin = new Padding(0);
		form.Dock = DockStyle.None;
		form.Anchor = AnchorStyles.None;
		form.BackColor = Theme.Canvas;
		if (form is MaterialForm materialForm)
		{
			materialForm.FormStyle = MaterialForm.FormStyles.StatusAndActionBar_None;
		}
		designSize = form.ClientSize;
		appliedScale = 1f;
		SetTitle(title);
		body.Controls.Add(form);
		form.FormClosed += ToolFormClosed;
		current = form;
		Visible = true;
		BringToFront();
		try
		{
			form.Show();
		}
		catch
		{
			current = null;
			designSize = Size.Empty;
			body.Controls.Remove(form);
			form.Dispose();
			Visible = false;
			throw;
		}
		LayoutEmbedded();
		BringToFront();
	}

	/// <summary>1.0.17: hosts a WhatsApp window without showing it (auto connect on start). Open() later shows it.</summary>
	public bool Park(Form form)
	{
		if (form == null || form.IsDisposed || current == form || parked == form)
		{
			return false;
		}
		if (parked != null && !parked.IsDisposed)
		{
			return false;
		}
		form.TopLevel = false;
		form.FormBorderStyle = FormBorderStyle.None;
		form.ShowInTaskbar = false;
		form.RightToLeft = YajesPlus.Strings.IsRTL() ? RightToLeft.Yes : RightToLeft.No;
		form.RightToLeftLayout = YajesPlus.Strings.IsRTL();
		form.Dock = DockStyle.None;
		if (form is MaterialForm materialForm)
		{
			materialForm.FormStyle = MaterialForm.FormStyles.StatusAndActionBar_None;
		}
		form.Size = new Size(Math.Max(body.Width, 1000), Math.Max(body.Height, 700));
		body.Controls.Add(form);
		form.FormClosed += ToolFormClosed;
		parked = form;
		// Shown inside this hidden host. A child of a hidden control is not created by Show(), so it is created here
		// ignoring visibility (Control.CreateControl(true)): its Load runs and the account view exists, nothing appears.
		form.Show();
		try
		{
			System.Reflection.MethodInfo create = typeof(Control).GetMethod("CreateControl", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, new[] { typeof(bool) }, null);
			create?.Invoke(form, new object[] { true });
		}
		catch (Exception ex)
		{
			YajesPlus.Utils.LogError("ToolHost.Park", ex);
		}
		return true;
	}

	public void SetTitle(string title)
	{
		titleLabel.Text = title ?? "";
		titleLabel.RightToLeft = IsRtl ? RightToLeft.Yes : RightToLeft.No;
		LayoutHeader();
	}

	public void CloseCurrent()
	{
		if (current == null || current.IsDisposed)
		{
			current = null;
			return;
		}
		if (current is YajesBrowser)
		{
			ParkCurrent();
			return;
		}
		current.Close();
	}

	private void ParkCurrent()
	{
		Form form = current;
		current = null;
		designSize = Size.Empty;
		if (form != null && !form.IsDisposed)
		{
			form.Visible = false;
			parked = form;
		}
		Visible = false;
		ActivityBar.HideBusy();
		Closed?.Invoke(this, EventArgs.Empty);
	}

	private bool IsRtl => YajesPlus.Strings.IsRTL();

	private static string CrumbText => YajesPlus.Strings.IsRTL() ? "الأدوات" : "Tools";

	// The interface language can change while the app runs; the header follows it every time a tool opens.
	private void ApplyDirection()
	{
		RightToLeft wanted = IsRtl ? RightToLeft.Yes : RightToLeft.No;
		if (RightToLeft != wanted)
		{
			RightToLeft = wanted;
		}
		backButton.AccessibleName = IsRtl ? "العودة إلى الأدوات" : "Back to tools";
		LayoutHeader();
	}

	private void LayoutHeader()
	{
		bool rtl = IsRtl;
		int textWidth = TextRenderer.MeasureText(CrumbText, backButton.Font).Width;
		backButton.Size = new Size(textWidth + 40, 32);
		int top = (header.Height - backButton.Height) / 2;
		titleLabel.MaximumSize = new Size(Math.Max(80, header.Width - backButton.Width - 72), 0);
		int titleTop = (header.Height - titleLabel.PreferredHeight) / 2;
		if (rtl)
		{
			backButton.Location = new Point(Math.Max(0, header.Width - 12 - backButton.Width), top);
			titleLabel.Location = new Point(Math.Max(0, backButton.Left - 24 - titleLabel.Width), titleTop);
		}
		else
		{
			backButton.Location = new Point(12, top);
			titleLabel.Location = new Point(backButton.Right + 24, titleTop);
		}
		header.Invalidate();
	}

	private void LayoutEmbedded()
	{
		if (current == null || current.IsDisposed)
		{
			return;
		}
		int availableWidth = Math.Max(1, body.DisplayRectangle.Width);
		int availableHeight = Math.Max(1, body.DisplayRectangle.Height);
		if (current is YajesBrowser)
		{
			current.SetBounds(body.DisplayRectangle.X, body.DisplayRectangle.Y, availableWidth, availableHeight);
			return;
		}
		if (designSize.IsEmpty || designSize.Width <= 0 || designSize.Height <= 0)
		{
			return;
		}
		float target = Math.Min(1f, Math.Min((float)availableWidth / designSize.Width, (float)availableHeight / designSize.Height));
		if (target < 0.35f)
		{
			target = 0.35f;
		}
		if (Math.Abs(target - appliedScale) > 0.015f)
		{
			float delta = target / appliedScale;
			try
			{
				current.Scale(new SizeF(delta, delta));
				appliedScale = target;
			}
			catch (Exception)
			{
			}
		}
		int width = Math.Min(availableWidth, (int)Math.Round(designSize.Width * appliedScale));
		int height = Math.Min(availableHeight, (int)Math.Round(designSize.Height * appliedScale));
		current.SetBounds(Math.Max(0, (availableWidth - width) / 2), Math.Max(0, (availableHeight - height) / 2), width, height);
	}

	private void BackButtonPaint(object sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		bool rtl = IsRtl;
		int width = backButton.ClientSize.Width;
		int centerY = backButton.ClientSize.Height / 2;
		// Arrow at the start edge, pointing towards it: "←" in English, "→" in Arabic.
		int tip = rtl ? width - 10 : 10;
		int tail = rtl ? width - 24 : 24;
		int head = rtl ? -5 : 5;
		using (Pen pen = new Pen(backButton.ForeColor, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
		{
			g.DrawLine(pen, tail, centerY, tip, centerY);
			g.DrawLines(pen, new[] { new Point(tip + head, centerY - 5), new Point(tip, centerY), new Point(tip + head, centerY + 5) });
		}
		Rectangle textBox = rtl ? new Rectangle(4, 0, width - 32, backButton.ClientSize.Height) : new Rectangle(28, 0, width - 32, backButton.ClientSize.Height);
		TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left);
		TextRenderer.DrawText(g, CrumbText, backButton.Font, textBox, backButton.ForeColor, flags);
	}

	protected override void OnRightToLeftChanged(EventArgs e)
	{
		base.OnRightToLeftChanged(e);
		LayoutHeader();
	}

	private void ToolFormClosed(object sender, FormClosedEventArgs e)
	{
		Form form = sender as Form;
		if (form != null)
		{
			body.Controls.Remove(form);
		}
		if (form == parked)
		{
			parked = null;
		}
		if (form == current)
		{
			current = null;
			designSize = Size.Empty;
			ActivityBar.HideBusy();
			Visible = false;
			Closed?.Invoke(this, EventArgs.Empty);
		}
	}
}
