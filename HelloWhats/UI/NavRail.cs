using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public class NavRail : UserControl
{
	private static readonly (string Key, string Text, string Tip)[] Items = new (string, string, string)[]
	{
		("dashboard", "Dashboard", "Overview and quick start"),
		("contacts", "Contacts", "Import the list of phone numbers"),
		("message", "Message", "Write your message and preview it"),
		("campaigns", "Campaigns", "Send a campaign to WhatsApp groups"),
		("tools", "Tools", "Extra utilities"),
		("accounts", "Accounts", "Manage your WhatsApp accounts"),
		("settings", "Settings", "App and sending settings")
	};

	private const int ItemHeight = 44;

	private const int ItemsTop = 92;

	private static readonly Color MutedOnRail = Color.FromArgb(176, 184, 224);

	private static readonly Color HoverOnRail = Color.FromArgb(30, 38, 110);

	private readonly ToolTip toolTip = new ToolTip();

	private readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();

	private readonly Label brand = new Label();

	private readonly Label tagline = new Label();

	private readonly Panel divider = new Panel();

	private readonly Label statusDot = new Label();

	private readonly Label statusText = new Label();

	private readonly Font regularFont = new Font("Segoe UI", 10.5f, FontStyle.Regular);

	private readonly Font boldFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);

	private Control footer;

	private string activeKey;
	private bool isConnected;

	public event EventHandler<string> ItemClicked;

	public NavRail()
	{
		Size = new Size(MainStyle.RailWidth, 600);
		BackColor = Theme.NavyDeep;

		brand.Text = "Yajes Plus";
		brand.Font = Theme.HeadingFont;
		brand.ForeColor = Color.White;
		brand.AutoSize = true;
		brand.Location = new Point(20, 18);
		Controls.Add(brand);

		tagline.Text = "WhatsApp messages, made simple";
		tagline.Font = Theme.SmallFont;
		tagline.ForeColor = MutedOnRail;
		tagline.AutoSize = false;
		tagline.Location = new Point(20, 46);
		tagline.Size = new Size(196, 34);
		Controls.Add(tagline);

		divider.BackColor = Color.FromArgb(40, 48, 120);
		divider.Location = new Point(20, 86);
		divider.Size = new Size(192, 1);
		Controls.Add(divider);

		int top = ItemsTop;
		foreach (var item in Items)
		{
			string key = item.Key;
			Button button = new Button();
			button.Text = item.Text;
			button.Name = "nav" + char.ToUpperInvariant(key[0]) + key.Substring(1);
			button.AccessibleName = item.Text;
			button.Location = new Point(0, top);
			button.Size = new Size(MainStyle.RailWidth, ItemHeight);
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderSize = 0;
			button.FlatAppearance.MouseOverBackColor = HoverOnRail;
			button.FlatAppearance.MouseDownBackColor = Theme.NavyHover;
			button.BackColor = Theme.NavyDeep;
			button.ForeColor = Color.White;
			button.Font = regularFont;
			button.TextAlign = ContentAlignment.MiddleLeft;
			button.Padding = new Padding(20, 0, 0, 0);
			button.Cursor = Cursors.Hand;
			button.UseVisualStyleBackColor = false;
			button.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
			button.Paint += (sender, e) =>
			{
				if (key == activeKey)
				{
					using SolidBrush brush = new SolidBrush(Color.White);
					e.Graphics.FillRectangle(brush, 0, 0, 4, button.Height);
				}
			};
			button.Click += (sender, e) => ItemClicked?.Invoke(this, key);
			toolTip.SetToolTip(button, item.Tip);
			buttons[key] = button;
			Controls.Add(button);
			top += ItemHeight;
		}

		statusDot.Text = "\u25CF";
		statusDot.Font = Theme.BodyFont;
		statusDot.AutoSize = true;
		statusDot.BackColor = Color.Transparent;
		Controls.Add(statusDot);

		statusText.Font = Theme.BodyFont;
		statusText.ForeColor = Color.White;
		statusText.AutoSize = true;
		statusText.BackColor = Color.Transparent;
		Controls.Add(statusText);

		SetConnected(false);
		Resize += (sender, e) => LayoutFooter();
	}

	public void ApplyChromeStyle()
	{
		BackColor = Theme.NavyDeep;
		brand.Font = Theme.HeadingFont;
		brand.ForeColor = Color.White;
		tagline.Font = Theme.SmallFont;
		tagline.ForeColor = MutedOnRail;
		statusDot.Font = Theme.BodyFont;
		statusText.Font = Theme.BodyFont;
		statusText.ForeColor = Color.White;
		brand.BackColor = Color.Transparent;
		tagline.BackColor = Color.Transparent;
		statusDot.BackColor = Color.Transparent;
		statusText.BackColor = Color.Transparent;
		divider.BackColor = Color.FromArgb(40, 48, 120);
		SetConnected(isConnected);
	}

	public void SetFooter(Control control)
	{
		footer = control;
		control.Font = Theme.SmallFont;
		control.ForeColor = MutedOnRail;
		control.BackColor = Color.Transparent;
		control.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
		control.SizeChanged += (sender, e) => LayoutFooter();
		Controls.Add(control);
		LayoutFooter();
	}

	public void SetConnected(bool connected)
	{
		isConnected = connected;
		statusDot.ForeColor = connected ? Theme.Success : Theme.Warning;
		statusText.Text = connected ? "WhatsApp: Connected" : "WhatsApp: Not connected";
		LayoutFooter();
	}

	public void SetActive(string key)
	{
		activeKey = key;
		foreach (KeyValuePair<string, Button> pair in buttons)
		{
			bool isActive = pair.Key == key;
			pair.Value.BackColor = isActive ? Theme.NavyHover : Theme.NavyDeep;
			pair.Value.ForeColor = Color.White;
			pair.Value.Font = isActive ? boldFont : regularFont;
			pair.Value.Invalidate();
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			toolTip.Dispose();
			regularFont.Dispose();
			boldFont.Dispose();
		}
		base.Dispose(disposing);
	}

	private void LayoutFooter()
	{
		int statusTop = Math.Max(ItemsTop, Height - 86);
		statusDot.Location = new Point(20, statusTop);
		statusText.Location = new Point(36, statusTop);
		if (footer != null)
		{
			footer.Location = new Point(20, Math.Max(statusTop + 28, Height - footer.Height - 16));
		}
	}
}
