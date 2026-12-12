using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MaterialSkin.Controls;

namespace HelloWhats.UI;

public sealed class ToolHost : UserControl
{
	private readonly Panel header = new Panel();

	private readonly Button backButton = new Button();

	private readonly Label titleLabel = new Label();

	private readonly Label crumbLabel = new Label();

	private readonly Panel body = new Panel();

	private Form current;

	private Form parked;

	private Size designSize = Size.Empty;

	private float appliedScale = 1f;

	public event EventHandler Closed;

	public Form Current => current;

	public WaSenderBrowser LiveBrowser
	{
		get
		{
			if (current is WaSenderBrowser active && !active.IsDisposed)
			{
				return active;
			}
			if (parked is WaSenderBrowser parkedBrowser && !parkedBrowser.IsDisposed)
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
		backButton.Font = new Font("Segoe UI", 14F, FontStyle.Regular, GraphicsUnit.Point);
		backButton.FlatStyle = FlatStyle.Flat;
		backButton.FlatAppearance.BorderSize = 0;
		backButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(243, 244, 246);
		backButton.BackColor = Color.White;
		backButton.ForeColor = Color.FromArgb(52, 64, 84);
		backButton.Cursor = Cursors.Hand;
		backButton.Size = new Size(40, 36);
		backButton.TabStop = false;
		backButton.AccessibleName = "Back to tools";
		backButton.Paint += BackButtonPaint;
		backButton.Click += (sender, e) => CloseCurrent();
		header.Controls.Add(backButton);
		crumbLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
		crumbLabel.ForeColor = Color.FromArgb(152, 162, 179);
		crumbLabel.AutoSize = true;
		header.Controls.Add(crumbLabel);
		titleLabel.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
		titleLabel.ForeColor = Color.FromArgb(16, 24, 40);
		titleLabel.AutoSize = true;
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
		if (parked == form && !form.IsDisposed)
		{
			current = form;
			titleLabel.Text = title;
			form.Visible = true;
			Visible = true;
			BringToFront();
			LayoutEmbedded();
			BringToFront();
			return;
		}
		if (current == form && !form.IsDisposed)
		{
			titleLabel.Text = title;
			Visible = true;
			BringToFront();
			LayoutEmbedded();
			return;
		}
		CloseCurrent();
		form.TopLevel = false;
		form.FormBorderStyle = FormBorderStyle.None;
		form.ShowInTaskbar = false;
		form.RightToLeft = HelloWhats.Strings.IsRTL() ? RightToLeft.Yes : RightToLeft.No;
		form.RightToLeftLayout = HelloWhats.Strings.IsRTL();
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
		titleLabel.Text = title;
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

	public void SetTitle(string title)
	{
		titleLabel.Text = title ?? "";
		LayoutHeader();
	}

	public void CloseCurrent()
	{
		if (current == null || current.IsDisposed)
		{
			current = null;
			return;
		}
		if (current is WaSenderBrowser)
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

	private void LayoutHeader()
	{
		bool rtl = RightToLeft == RightToLeft.Yes;
		backButton.Text = "";
		crumbLabel.Text = HelloWhats.Strings.Tools;
		if (rtl)
		{
			backButton.Location = new Point(Math.Max(0, header.Width - 50), 9);
			crumbLabel.Location = new Point(Math.Max(0, header.Width - 62 - crumbLabel.Width), 8);
			titleLabel.Location = new Point(Math.Max(0, header.Width - 60 - titleLabel.Width), 25);
		}
		else
		{
			backButton.Location = new Point(10, 9);
			crumbLabel.Location = new Point(62, 8);
			titleLabel.Location = new Point(60, 25);
		}
	}

	private void LayoutEmbedded()
	{
		if (current == null || current.IsDisposed)
		{
			return;
		}
		int availableWidth = Math.Max(1, body.DisplayRectangle.Width);
		int availableHeight = Math.Max(1, body.DisplayRectangle.Height);
		if (current is WaSenderBrowser)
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
		bool rtl = RightToLeft == RightToLeft.Yes;
		int centerX = backButton.ClientSize.Width / 2;
		int centerY = backButton.ClientSize.Height / 2;
		int direction = rtl ? 1 : -1;
		Point[] points =
		{
			new Point(centerX - (direction * 4), centerY - 6),
			new Point(centerX + (direction * 4), centerY),
			new Point(centerX - (direction * 4), centerY + 6)
		};
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using Pen pen = new Pen(backButton.ForeColor, 2f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round,
			LineJoin = LineJoin.Round
		};
		e.Graphics.DrawLines(pen, points);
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
