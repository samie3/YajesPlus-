using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HelloWhats.UI;

public sealed class ToolsHub : UserControl
{
	private const int MaxRecent = 4;
	private const string SearchHint = "Search tools";

	private static readonly string[] Categories = { "All", "Collect", "Groups", "Automate", "Leads" };

	private static readonly ToolInfo[] Catalog =
	{
		new ToolInfo("GrabGroupMembers", "Get Group Members", "Save everyone in a group chat to an Excel file.", "Collect", "GetWhatsAppGroup_Members_BLACK.png"),
		new ToolInfo("GrabActiveGroupMembers", "Active Group Members", "Find the people who talk the most in a group.", "Collect", "ActiveGroupMember_BLACK.png"),
		new ToolInfo("ContactListGrabber", "Save My Contacts", "Save your WhatsApp contacts and their numbers to a file.", "Collect", "WContactList_BLACK.png"),
		new ToolInfo("GrabChatList", "Chat List Export", "Export your chat list with names and last messages.", "Collect", "ChatList_BLACK.png"),
		new ToolInfo("PollReport", "Poll Results", "Save the answers from a WhatsApp poll.", "Collect", "PollReport_BLACK.png"),
		new ToolInfo("AutoGroupJoiner", "Group Joiner", "Join many groups from a list of invite links, with safe pauses.", "Groups", "GroupJoiner_BLACK.png"),
		new ToolInfo("GetWhatsAppGroupLinksfromweb", "Find Group Links on the Web", "Collect WhatsApp invite links from web pages.", "Groups", "GetGroupLinksFromWeb_BLACK.png"),
		new ToolInfo("GroupFinder", "Group Finder", "Search public WhatsApp groups by keyword.", "Groups", "GriupFinder_BLACK.png"),
		new ToolInfo("BulkGroupGenerator", "Create Groups in Bulk", "Create many groups from a list of names.", "Groups", "CreateBulkWhatsAppGroup_BLACK.png"),
		new ToolInfo("BulkAddGroupMembers", "Add Members in Bulk", "Add phone numbers from a file to your groups.", "Groups", "AddGroupMember_BLACK.png"),
		new ToolInfo("GroupLinkVerify", "Check Group Links", "Find out which invite links still work.", "Groups", "WhatsAppGroupLink_Verify_BLACK.png"),
		new ToolInfo("WhatsAppAutoreplyBot", "Auto Reply Bot", "Reply automatically to new messages.", "Automate", "WhatsAPpBot_BLACK.png"),
		new ToolInfo("WhatsAppNumberFilter", "Number Checker", "See which phone numbers have WhatsApp.", "Automate", "NumberFilter_BLACK.png"),
		new ToolInfo("WhatsAppWarmer", "Account Warm-up", "Build up activity safely on a new account.", "Automate", "warmer2.png"),
		new ToolInfo("WhatsAppWarmerGroup", "Group Warm-up", "Warm up an account through group chats.", "Automate", "group_warmer.png"),
		new ToolInfo("Scheduler", "Scheduled Sends", "See and manage messages scheduled for later.", "Automate", "Scheduler_BLACK.png"),
		new ToolInfo("GoogleMagDataExtractor", "Google Maps Leads", "Collect businesses and phone numbers from Google Maps.", "Leads", "GoogleMap_BLACK.png"),
		new ToolInfo("AutoGMapExtract", "Auto Google Maps", "Run a Google Maps search automatically.", "Leads", "GoogleMap_BLACK.png"),
		new ToolInfo("WebsiteEmailMobileExtractor", "Website Contact Finder", "Find emails and phone numbers on websites.", "Leads", "WebExtract.png"),
		new ToolInfo("SocialMediaExtractor", "Social Media Finder", "Find social profiles and contacts on web pages.", "Leads", "Social_Media_Data_Extractor.png"),
		new ToolInfo("GoogleContactCSVGenerator", "Google Contacts File", "Make a Google Contacts CSV from your list.", "Leads", "CSV_BLACK.png"),
		new ToolInfo("AIReply", "AI Reply", "Smart replies with a local or free AI model.", "Automate", "WhatsAPpBot_BLACK.png"),
		new ToolInfo("BroadcastStudio", "Broadcast Studio", "Schedule status updates, group sends and number broadcasts safely.", "Automate", "Scheduler_BLACK.png"),
		new ToolInfo("SavedNumbers", "Saved Numbers", "Every number seen in incoming and outgoing chats.", "Collect", "WContactList_BLACK.png"),
		new ToolInfo("GoogleContactsSync", "Google Contacts Sync", "Import, export and sync Google Contacts CSV.", "Leads", "CSV_BLACK.png"),
		new ToolInfo("MessageTemplates", "Message Templates", "Ready-made Arabic and English marketing messages.", "Automate", "WhatsAPpBot_BLACK.png"),
		new ToolInfo("SafetyCenter", "Safety Center", "Pause automation, set cooldowns and review recent sends.", "Automate", "NumberFilter_BLACK.png")
	};

	private static readonly Dictionary<string, Image> IconCache = new Dictionary<string, Image>();

	private readonly Panel top = new Panel();
	private readonly TextBox search = new TextBox();
	private readonly Label statusLabel = new Label();
	private readonly Timer searchTimer = new Timer();
	private readonly FlowLayoutPanel tabBar = new FlowLayoutPanel();
	private readonly List<TabLabel> tabs = new List<TabLabel>();
	private readonly Panel recentPanel = new Panel();
	private readonly Label recentLabel = new Label();
	private readonly FlowLayoutPanel recentRow = new FlowLayoutPanel();
	private readonly Panel body = new Panel();
	private readonly FlowLayoutPanel grid = new FlowLayoutPanel();
	private readonly Label emptyLabel = new Label();
	private readonly List<string> recentIds = new List<string>();
	private readonly string recentPath;
	private string activeCategory = "All";

	public event EventHandler<string> ToolRequested;

	public event EventHandler ConnectRequested;

	public ToolsHub()
	{
		BackColor = Theme.Canvas;
		Font = Theme.BodyFont;
		recentPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "recent-tools.txt");
		LoadRecent();

		body.Dock = DockStyle.Fill;
		body.AutoScroll = true;
		body.BackColor = Theme.Canvas;
		body.Resize += (sender, e) => grid.Width = body.ClientSize.Width;

		grid.FlowDirection = FlowDirection.LeftToRight;
		grid.WrapContents = true;
		grid.AutoSize = true;
		grid.BackColor = Theme.Canvas;
		grid.Padding = new Padding(24, 20, 24, 24);
		grid.Location = new Point(0, 0);
		body.Controls.Add(grid);

		emptyLabel.AutoSize = true;
		emptyLabel.Font = Theme.BodyFont;
		emptyLabel.ForeColor = Theme.InkMuted;
		emptyLabel.Location = new Point(24, 28);
		emptyLabel.Visible = false;
		body.Controls.Add(emptyLabel);

		recentPanel.Dock = DockStyle.Top;
		recentPanel.Height = 66;
		recentPanel.BackColor = Theme.Canvas;
		recentPanel.Visible = false;
		recentPanel.Resize += (sender, e) => recentRow.Width = Math.Max(0, recentPanel.ClientSize.Width - 48);
		recentLabel.Text = "Recently used";
		recentLabel.AutoSize = true;
		recentLabel.Font = Theme.SmallFont;
		recentLabel.ForeColor = Theme.InkMuted;
		recentLabel.Location = new Point(24, 12);
		recentRow.FlowDirection = FlowDirection.LeftToRight;
		recentRow.WrapContents = false;
		recentRow.BackColor = Theme.Canvas;
		recentRow.Location = new Point(24, 32);
		recentRow.Height = 30;
		recentPanel.Controls.Add(recentLabel);
		recentPanel.Controls.Add(recentRow);

		top.Dock = DockStyle.Top;
		top.Height = 100;
		top.BackColor = Theme.Surface;
		top.Paint += (sender, e) =>
		{
			using (Pen line = new Pen(Theme.Border))
			{
				e.Graphics.DrawLine(line, 0, top.Height - 1, top.Width, top.Height - 1);
			}
		};

		search.Font = Theme.BodyFont;
		search.BorderStyle = BorderStyle.FixedSingle;
		search.Size = new Size(340, 28);
		search.Location = new Point(24, 14);
		search.Anchor = AnchorStyles.Top | AnchorStyles.Right;
		search.AccessibleName = "Search tools";
		search.Text = SearchHint;
		search.ForeColor = Theme.InkMuted;
		search.Enter += (sender, e) =>
		{
			if (search.Text == SearchHint)
			{
				search.Text = "";
				search.ForeColor = Theme.Ink;
			}
		};
		search.Leave += (sender, e) =>
		{
			if (search.Text.Trim().Length == 0)
			{
				search.Text = SearchHint;
				search.ForeColor = Theme.InkMuted;
			}
		};
		search.TextChanged += (sender, e) =>
		{
			searchTimer.Stop();
			searchTimer.Start();
		};
		searchTimer.Interval = 160;
		searchTimer.Tick += (sender, e) =>
		{
			searchTimer.Stop();
			Rebuild();
		};
		search.KeyDown += (sender, e) =>
		{
			if (e.KeyCode == Keys.Enter)
			{
				e.SuppressKeyPress = true;
				OpenFirstMatch();
			}
			else if (e.KeyCode == Keys.Escape)
			{
				e.SuppressKeyPress = true;
				search.Text = "";
			}
		};

		statusLabel.Font = Theme.BodyFont;
		statusLabel.TextAlign = ContentAlignment.MiddleRight;
		statusLabel.Cursor = Cursors.Hand;
		statusLabel.AccessibleRole = AccessibleRole.Link;
		statusLabel.Click += (sender, e) => ConnectRequested?.Invoke(this, EventArgs.Empty);
		top.Controls.Add(statusLabel);
		top.Resize += (sender, e) => LayoutHeader();
		LayoutHeader();
		SetConnected(false);

		tabBar.FlowDirection = FlowDirection.LeftToRight;
		tabBar.WrapContents = false;
		tabBar.AutoSize = true;
		tabBar.BackColor = Theme.Surface;
		tabBar.Location = new Point(18, 54);
		foreach (string category in Categories)
		{
			string name = category;
			TabLabel tab = new TabLabel(name);
			tab.Click += (sender, e) => SelectCategory(name);
			tabs.Add(tab);
			tabBar.Controls.Add(tab);
		}
		SelectCategory("All");

		top.Controls.Add(search);
		top.Controls.Add(tabBar);

		Controls.Add(body);
		Controls.Add(recentPanel);
		Controls.Add(top);
		RefreshRecent();
		Rebuild();
	}

	public void SetConnected(bool connected)
	{
		statusLabel.Text = connected ? "WhatsApp connected" : "WhatsApp not connected - click to open it";
		statusLabel.ForeColor = connected ? Theme.Success : Theme.Warning;
		statusLabel.AccessibleName = statusLabel.Text;
	}

	private void LayoutHeader()
	{
		int left = search.Right + 16;
		statusLabel.SetBounds(left, 14, Math.Max(0, top.ClientSize.Width - left - 24), 28);
	}

	private void SelectCategory(string category)
	{
		activeCategory = category;
		foreach (TabLabel tab in tabs)
		{
			tab.SetSelected(tab.Text == category);
		}
		Rebuild();
	}

	private string SearchText()
	{
		string text = search.Text.Trim();
		return text == SearchHint ? "" : text;
	}

	private void Rebuild()
	{
		string query = SearchText();
		grid.SuspendLayout();
		while (grid.Controls.Count > 0)
		{
			Control old = grid.Controls[0];
			grid.Controls.RemoveAt(0);
			old.Dispose();
		}
		int shown = 0;
		foreach (ToolInfo tool in Catalog)
		{
			if (activeCategory != "All" && tool.Category != activeCategory)
			{
				continue;
			}
			if (query.Length > 0 && !Matches(tool, query))
			{
				continue;
			}
			ToolInfo current = tool;
			ToolCard card = new ToolCard(current);
			card.Click += (sender, e) => OpenTool(current.Id);
			grid.Controls.Add(card);
			shown++;
		}
		grid.ResumeLayout(true);
		emptyLabel.Text = query.Length > 0
			? "No tools match \"" + query + "\". Try another word."
			: "No tools in this group yet.";
		emptyLabel.Visible = shown == 0;
		RefreshRecent();
	}

	private static bool Matches(ToolInfo tool, string query)
	{
		return tool.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
			|| tool.Summary.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
			|| tool.Category.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private void OpenFirstMatch()
	{
		foreach (Control control in grid.Controls)
		{
			if (control is ToolCard card)
			{
				OpenTool(card.ToolId);
				return;
			}
		}
	}

	private void OpenTool(string id)
	{
		recentIds.Remove(id);
		recentIds.Insert(0, id);
		if (recentIds.Count > MaxRecent)
		{
			recentIds.RemoveRange(MaxRecent, recentIds.Count - MaxRecent);
		}
		SaveRecent();
		RefreshRecent();
		ToolRequested?.Invoke(this, id);
	}

	private void RefreshRecent()
	{
		while (recentRow.Controls.Count > 0)
		{
			Control old = recentRow.Controls[0];
			recentRow.Controls.RemoveAt(0);
			old.Dispose();
		}
		foreach (string id in recentIds)
		{
			ToolInfo tool = Catalog.FirstOrDefault(item => item.Id == id);
			if (tool == null)
			{
				continue;
			}
			RecentChip chip = new RecentChip(tool.Title);
			string toolId = tool.Id;
			chip.Click += (sender, e) => OpenTool(toolId);
			recentRow.Controls.Add(chip);
		}
		recentPanel.Visible = recentRow.Controls.Count > 0 && activeCategory == "All" && SearchText().Length == 0;
	}

	private void LoadRecent()
	{
		try
		{
			if (!File.Exists(recentPath))
			{
				return;
			}
			foreach (string line in File.ReadAllLines(recentPath))
			{
				string id = line.Trim();
				if (id.Length > 0 && !recentIds.Contains(id) && Catalog.Any(item => item.Id == id))
				{
					recentIds.Add(id);
				}
				if (recentIds.Count >= MaxRecent)
				{
					break;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void SaveRecent()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(recentPath));
			File.WriteAllLines(recentPath, recentIds);
		}
		catch (Exception)
		{
		}
	}

	internal static List<Dictionary<string, string>> CatalogForWeb()
	{
		List<Dictionary<string, string>> list = new List<Dictionary<string, string>>();
		foreach (ToolInfo tool in Catalog)
		{
			list.Add(new Dictionary<string, string>
			{
				{ "id", tool.Id },
				{ "title", tool.Title },
				{ "summary", tool.Summary },
				{ "category", tool.Category }
			});
		}
		return list;
	}

	internal static Image LoadIcon(string fileName)
	{
		if (string.IsNullOrEmpty(fileName))
		{
			return null;
		}
		if (IconCache.TryGetValue(fileName, out Image cached))
		{
			return cached;
		}
		Image image = null;
		try
		{
			string path = Path.Combine(AppContext.BaseDirectory, "HelpDocs", "images", fileName);
			if (File.Exists(path))
			{
				image = Image.FromFile(path);
			}
		}
		catch (Exception)
		{
			image = null;
		}
		IconCache[fileName] = image;
		return image;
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

	private sealed class ToolInfo
	{
		public ToolInfo(string id, string title, string summary, string category, string icon)
		{
			Id = id;
			Title = title;
			Summary = summary;
			Category = category;
			Icon = icon;
		}

		public string Id { get; }

		public string Title { get; }

		public string Summary { get; }

		public string Category { get; }

		public string Icon { get; }
	}

	private sealed class TabLabel : Label
	{
		private bool selected;

		public TabLabel(string text)
		{
			Text = text;
			AutoSize = false;
			Height = 42;
			TextAlign = ContentAlignment.MiddleCenter;
			Cursor = Cursors.Hand;
			Margin = new Padding(0, 0, 6, 0);
			AccessibleName = text;
			AccessibleRole = AccessibleRole.PageTab;
			Width = TextRenderer.MeasureText(text, Theme.BodyBoldFont).Width + 36;
			SetSelected(false);
		}

		public void SetSelected(bool value)
		{
			selected = value;
			Font = value ? Theme.BodyBoldFont : Theme.BodyFont;
			ForeColor = value ? Theme.Navy : Theme.InkMuted;
			Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			if (selected)
			{
				using (SolidBrush accent = new SolidBrush(Theme.Navy))
				{
					e.Graphics.FillRectangle(accent, 10, Height - 3, Width - 20, 3);
				}
			}
		}
	}

	private sealed class RecentChip : Label
	{
		public RecentChip(string text)
		{
			Text = text;
			AutoSize = false;
			Font = Theme.SmallFont;
			ForeColor = Theme.Navy;
			BackColor = Theme.Canvas;
			TextAlign = ContentAlignment.MiddleCenter;
			Height = 28;
			Width = TextRenderer.MeasureText(text, Theme.SmallFont).Width + 28;
			Margin = new Padding(0, 0, 8, 0);
			Cursor = Cursors.Hand;
			AccessibleName = text;
			AccessibleRole = AccessibleRole.PushButton;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			Rectangle frame = new Rectangle(0, 0, Width - 1, Height - 1);
			using (GraphicsPath path = RoundedRect(frame, 13))
			using (SolidBrush fill = new SolidBrush(Theme.Surface))
			using (Pen border = new Pen(Theme.Border))
			{
				e.Graphics.FillPath(fill, path);
				e.Graphics.DrawPath(border, path);
			}
			TextRenderer.DrawText(e.Graphics, Text, Font, frame, ForeColor,
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
		}
	}

	private sealed class ToolCard : Panel
	{
		private static readonly Font CardTitleFont = new Font("Segoe UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
		private static readonly Font CardBodyFont = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
		private static readonly Color HoverFill = Color.FromArgb(247, 249, 255);
		private readonly ToolInfo info;
		private bool hover;

		public ToolCard(ToolInfo tool)
		{
			info = tool;
			Size = new Size(268, 96);
			Margin = new Padding(0, 0, 12, 12);
			BackColor = Theme.Canvas;
			Cursor = Cursors.Hand;
			DoubleBuffered = true;
			AccessibleName = tool.Title;
			AccessibleRole = AccessibleRole.PushButton;
			MouseEnter += (sender, e) => SetHover(true);
			MouseLeave += (sender, e) => SetHover(false);
		}

		public string ToolId => info.Id;

		private void SetHover(bool value)
		{
			if (hover != value)
			{
				hover = value;
				Invalidate();
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
			g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			Rectangle frame = new Rectangle(0, 0, Width - 1, Height - 1);
			using (GraphicsPath path = RoundedRect(frame, 14))
			using (SolidBrush fill = new SolidBrush(hover ? HoverFill : Theme.Surface))
			using (Pen border = new Pen(hover ? Theme.Navy : Theme.Border))
			{
				g.FillPath(fill, path);
				g.DrawPath(border, path);
			}
			DrawIcon(g, new Rectangle(16, 18, 32, 32));
			using (SolidBrush ink = new SolidBrush(Theme.Ink))
			using (SolidBrush muted = new SolidBrush(Theme.InkMuted))
			using (StringFormat titleFormat = new StringFormat(StringFormatFlags.NoWrap))
			using (StringFormat summaryFormat = new StringFormat(StringFormatFlags.LineLimit))
			{
				titleFormat.Trimming = StringTrimming.EllipsisCharacter;
				summaryFormat.Trimming = StringTrimming.EllipsisWord;
				g.DrawString(info.Title, CardTitleFont, ink, new RectangleF(58, 16, Width - 70, 22), titleFormat);
				g.DrawString(info.Summary, CardBodyFont, muted, new RectangleF(58, 40, Width - 72, 42), summaryFormat);
			}
		}

		private void DrawIcon(Graphics g, Rectangle box)
		{
			Image icon = LoadIcon(info.Icon);
			if (icon != null)
			{
				g.DrawImage(icon, box);
				return;
			}
			using (SolidBrush soft = new SolidBrush(Theme.NavySoft))
			using (SolidBrush navy = new SolidBrush(Theme.Navy))
			using (StringFormat center = new StringFormat())
			{
				center.Alignment = StringAlignment.Center;
				center.LineAlignment = StringAlignment.Center;
				g.FillEllipse(soft, box);
				g.DrawString(info.Title.Substring(0, 1), Theme.SubHeadingFont, navy, box, center);
			}
		}
	}
}
