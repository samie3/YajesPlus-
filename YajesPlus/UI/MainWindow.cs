using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin.Controls;
using YajesPlus.UI;

namespace YajesPlus;

public partial class YajesForm
{
	private const int PacingHeight = 210;

	private const int BottomBarHeight = 56;

	private const int CampaignLeftMin = 300;

	private const int CampaignLeftMax = 380;

	private const int RightColumnMin = 320;

	private const int RightColumnMax = 420;

	private bool mainReady;

	private Panel topBar;

	private Label lblPageTitle;

	private Label lblPageSubtitle;

	private MainCard contactsHelpCard;

	private Label lblHelpTitle;

	private Label lblHelpNote;

	private readonly List<Label> helpBadges = new List<Label>();

	private readonly List<Label> helpTexts = new List<Label>();

	private MainCard previewCard;

	private Label lblPreviewTitle;

	private Label lblPreviewSubtitle;

	private MainPreview messagePreview;

	private MainPreview groupPreview;

	private Label lblPacingNoteContacts;

	private Label lblPacingNoteGroups;

	private FlowLayoutPanel flowContactsPause;

	private FlowLayoutPanel flowContactsWait;

	private FlowLayoutPanel flowGroupsPause;

	private FlowLayoutPanel flowGroupsWait;

	private Button btnInsertNameContacts;

	private Button btnInsertNameGroups;

	private Button btnMoreContacts;

	private Button btnMoreGroups;

	private Button btnEditGroupMessage;

	private Label lblMoreContacts;

	private Label lblMoreGroups;

	private MessageEditor contactsEditor;

	private MessageEditor groupsEditor;

	private Button btnClearContacts;

	private Button btnClearGroups;

	private Label lblGroupsEmpty;

	private MainCard campaignBottomBar;

	private Button btnPauseGroup;

	private Button btnStopGroup;

	private Label lblCampaignNote;

	private ToolsHub toolsHub;

	private ToolHost toolHost;

	private ToastHost toastHost;

	private ActivityBar activityBar;

	private System.Windows.Forms.Timer liveTimer;

	private void ApplyPostThemeStyle()
	{
		navRail.ApplyChromeStyle();
		foreach (MaterialMultiLineTextBox2 box in new[] { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive, txtMsgOneGroup, txtMsgTwoGroup, txtMsgTHreeGroup, txtMsgFourGroup, txtMsgFiveGroup })
		{
			foreach (Control child in box.Controls)
			{
				if (child is TextBoxBase text)
				{
					text.BackColor = Theme.Surface;
				}
			}
		}
	}

	private void ApplyModernLayout()
	{
		Controls.Remove(materialButton34);
		Controls.Remove(materialButton31);
		BackColor = Theme.Canvas;
		HideTabHeaders(tabMain);
		HideTabHeaders(materialTabControl1);
		HideTabHeaders(materialTabControl2);
		tabMain.BackColor = Theme.Canvas;
		foreach (TabPage page in new[] { tabPage1, tabPage2, Tools })
		{
			page.BackColor = Theme.Canvas;
			page.AutoScroll = false;
		}
		materialCard5.AutoScroll = false;

		navRail = new NavRail();
		Controls.Add(navRail);
		navRail.ApplyChromeStyle();
		navRail.SetFooter(label1);
		navRail.ItemClicked += (sender, key) => NavigateTo(key);

		webShell = new WebShell();
		webShell.Visible = true;
		Controls.Add(webShell);
		AttachWebShell(webShell);

		toolHost = new ToolHost();
		toolHost.Visible = false;
		toolHost.RightToLeft = Strings.IsRTL() ? RightToLeft.Yes : RightToLeft.No;
		Controls.Add(toolHost);
		toolHost.Closed += (sender, e) =>
		{
			if (webShell != null && !webShell.IsDisposed)
			{
				webShell.Visible = true;
				webShell.BringToFront();
			}
			RefreshMainScreens();
			RefreshWebConnection();
			PushWebState();
		};

		toastHost = new ToastHost();
		ToastHost.Current = toastHost;
		Controls.Add(toastHost);

		activityBar = new ActivityBar();
		ActivityBar.Current = activityBar;
		Controls.Add(activityBar);

		BuildTopBar();
		BuildContactsPage();
		BuildCampaignsPage();
		BuildToolsPage();
		BuildDashboard();
		SubscribeMainRefresh();

		Resize += (sender, e) => LayoutMainWindow();
		Shown += (sender, e) =>
		{
			StartupTrace.Mark("Shown start");
			ApplyPostThemeStyle();
			navRail.Visible = false;
			topBar.Visible = false;
			tabMain.Visible = false;
			InitializeWebShell();
			StartupTrace.Mark("InitializeWebShell called");
			StartBackgroundServices();
			StartupTrace.Mark("StartBackgroundServices done");
		};
		navRail.Visible = false;
		topBar.Visible = false;
		tabMain.Visible = false;
		mainReady = true;
		LayoutMainWindow();
		UpdatePageHeader();
		RefreshMainScreens();

		liveTimer = new System.Windows.Forms.Timer();
		liveTimer.Interval = 1500;
		liveTimer.Tick += (sender, e) => RefreshLiveStatus();
		liveTimer.Start();
	}

	private void SubscribeMainRefresh()
	{
		gridTargets.RowsAdded += (sender, e) => RefreshMainScreens();
		gridTargets.RowsRemoved += (sender, e) => RefreshMainScreens();
		gridTargetsGroup.RowsAdded += (sender, e) => RefreshMainScreens();
		gridTargetsGroup.RowsRemoved += (sender, e) => RefreshMainScreens();
		Control[] messageBoxes = { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive, txtMsgOneGroup, txtMsgTwoGroup, txtMsgTHreeGroup, txtMsgFourGroup, txtMsgFiveGroup };
		foreach (Control box in messageBoxes)
		{
			box.TextChanged += (sender, e) => RefreshMainScreens();
		}
		materialTabControl1.SelectedIndexChanged += (sender, e) => RefreshMainScreens();
		materialTabControl2.SelectedIndexChanged += (sender, e) => RefreshMainScreens();
	}

	private static void HideTabHeaders(MaterialTabControl tabs)
	{
		tabs.SizeMode = TabSizeMode.Fixed;
		tabs.ItemSize = new Size(0, 1);
	}

	private static Button NewButton(Control parent)
	{
		Button button = new Button();
		parent.Controls.Add(button);
		return button;
	}

	private static void StyleAddButtons(params Button[] buttons)
	{
		foreach (Button button in buttons)
		{
			Theme.StyleSecondary(button);
			button.Size = new Size(160, 32);
		}
	}

	private static Label CreateNote(Control parent)
	{
		Label label = new Label();
		label.AutoSize = false;
		label.BackColor = Color.Transparent;
		label.ForeColor = Theme.InkMuted;
		label.Font = Theme.BodyFont;
		parent.Controls.Add(label);
		return label;
	}

	private static void StyleCardTitle(Label title)
	{
		title.Font = Theme.SubHeadingFont;
		title.ForeColor = Theme.Ink;
		title.BackColor = Color.Transparent;
	}

	private static void StyleCount(Label count)
	{
		count.Font = Theme.BodyFont;
		count.ForeColor = Theme.InkMuted;
		count.BackColor = Color.Transparent;
		count.AutoSize = true;
	}

	private static TabButtonBar CreateMessageTabBar(MaterialTabControl tabs, MaterialTabSelector selector)
	{
		TabButtonBar bar = new TabButtonBar(tabs);
		bar.Bounds = selector.Bounds;
		bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		selector.Visible = false;
		selector.Parent.Controls.Add(bar);
		return bar;
	}

	private static void ApplyMessageTabLabels(MaterialTabControl tabs, TabButtonBar bar, Control card)
	{
		string[] names = { Strings.MessageOne, Strings.MessageTwo, Strings.MessageThree, Strings.MessageFour, Strings.MessageFive };
		bool compact = card.Width < 600;
		string[] labels = new string[names.Length];
		for (int i = 0; i < names.Length && i < tabs.TabPages.Count; i++)
		{
			tabs.TabPages[i].Text = names[i];
			labels[i] = compact ? (i + 1).ToString() : names[i];
		}
		bar.SetLabels(labels, compact);
	}

	private static void AddFlowItems(FlowLayoutPanel flow, params Control[] items)
	{
		foreach (Control item in items)
		{
			item.Font = Theme.BodyFont;
			if (item is Label label)
			{
				label.AutoSize = true;
				label.ForeColor = Theme.Ink;
				label.Margin = new Padding(0, 4, 6, 0);
			}
			else
			{
				item.Size = new Size(46, 24);
				item.Margin = new Padding(0, 0, 8, 0);
			}
			flow.Controls.Add(item);
		}
	}

	private void BuildTopBar()
	{
		topBar = new Panel();
		Controls.Add(topBar);
		topBar.BackColor = Theme.Surface;
		topBar.Paint += (sender, e) =>
		{
			using Pen pen = new Pen(Theme.Border);
			e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
		};
		lblPageTitle = Theme.CreateLabel("Dashboard", Theme.HeadingFont, Theme.Ink);
		lblPageSubtitle = Theme.CreateLabel("", Theme.BodyFont, Theme.InkMuted);
		lblPageSubtitle.AutoSize = false;
		lblPageSubtitle.AutoEllipsis = true;
		topBar.Controls.Add(lblPageTitle);
		topBar.Controls.Add(lblPageSubtitle);

		materialButton35.Text = "Open WhatsApp";
		Theme.StyleSecondary(materialButton35);
		topBar.Controls.Add(materialButton35);

		btnStart.Text = "Start campaign";
		Theme.StylePrimary(btnStart);
		topBar.Controls.Add(btnStart);

	}

	private void BuildContactsPage()
	{
		Theme.StylePrimary(btnUploadExcel);
		btnUploadExcel.Size = new Size(170, 36);
		Theme.StyleSecondary(btnDownloadSample);
		btnDownloadSample.Size = new Size(170, 36);
		btnClearContacts = NewButton(materialCard1);
		Theme.StyleDanger(btnClearContacts);
		btnClearContacts.Size = new Size(120, 36);
		btnClearContacts.Click += btnClearContacts_Click;
		StyleAddButtons(btnAddFileOne, btnAddFileTwo, btnAddFileThree, btnAddFileFour, btnAddFileFive, materialButton19, materialButton20, materialButton21, materialButton22, materialButton23);
		StyleCardTitle(materialLabel1);
		StyleCount(lblCount);
		MainStyle.StyleGrid(gridTargets);
		lblContactsEmpty = CreateNote(materialCard1);
		lblContactsEmpty.BackColor = Theme.Surface;
		lblContactsEmpty.Font = Theme.BodyFont;

		BuildHelpCard();
		BuildPreviewCard();

		btnInsertNameContacts = NewButton(materialCard2);
		Theme.StyleSecondary(btnInsertNameContacts);
		btnInsertNameContacts.Click += (sender, e) => InsertNamePlaceholder(ActiveContactMessageBox());
		btnMoreContacts = NewButton(materialCard2);
		btnMoreContacts.Click += (sender, e) => contactsEditor.ToggleMore();
		lblMoreContacts = CreateNote(materialCard2);
		lblMoreContacts.AutoSize = true;
		lblMsgCount = CreateNote(materialCard2);
		StyleCount(lblMsgCount);
		StyleCardTitle(materialLabel2);
		messageTabBar2 = CreateMessageTabBar(materialTabControl2, materialTabSelector2);
		contactsEditor = new MessageEditor
		{
			Card = materialCard2,
			Title = materialLabel2,
			Count = lblMsgCount,
			InsertName = btnInsertNameContacts,
			InsertMenu = materialButton13,
			Bar = messageTabBar2,
			Tabs = materialTabControl2,
			Formats = new Button[] { button5, button4, button3, button1 },
			Boxes = new MaterialMultiLineTextBox2[] { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive },
			Attachments = new GroupBox[] { groupBox1, groupBox2, groupBox3, groupBox4, groupBox5 },
			Polls = new Control[] { tableLayoutPanel1, tableLayoutPanel2, tableLayoutPanel5, tableLayoutPanel4, tableLayoutPanel3 },
			MoreHeading = lblMoreContacts,
			MoreToggle = btnMoreContacts
		};
		contactsEditor.Attach();

		BuildContactsPacing();
	}

	private void BuildHelpCard()
	{
		contactsHelpCard = new MainCard();
		tabPage1.Controls.Add(contactsHelpCard);
		lblHelpTitle = Theme.CreateLabel("How to prepare your file", Theme.SubHeadingFont, Theme.Ink);
		contactsHelpCard.Controls.Add(lblHelpTitle);
		string[] steps =
		{
			"Put one phone number in each row. Start with the country code and leave out the + sign, for example 15551234567.",
			"Optional: put the contact's name in column B. Use [NAME] in your message to insert it.",
			"Save the file as .xlsx (Excel Workbook), then click Import from Excel."
		};
		for (int i = 0; i < steps.Length; i++)
		{
			Label badge = MainStyle.CreateBadge(i + 1, 26);
			contactsHelpCard.Controls.Add(badge);
			Label text = CreateNote(contactsHelpCard);
			text.Text = steps[i];
			text.ForeColor = Theme.Ink;
			helpBadges.Add(badge);
			helpTexts.Add(text);
		}
		lblHelpNote = CreateNote(contactsHelpCard);
		lblHelpNote.Font = Theme.SmallFont;
		lblHelpNote.Text = "Need an example? Click Download sample file.";
	}

	private void BuildPreviewCard()
	{
		previewCard = new MainCard();
		tabPage1.Controls.Add(previewCard);
		lblPreviewTitle = Theme.CreateLabel("Preview", Theme.SubHeadingFont, Theme.Ink);
		previewCard.Controls.Add(lblPreviewTitle);
		lblPreviewSubtitle = CreateNote(previewCard);
		messagePreview = new MainPreview();
		previewCard.Controls.Add(messagePreview);
	}

	private void BuildContactsPacing()
	{
		flowContactsPause = MainStyle.CreateFlow();
		flowContactsWait = MainStyle.CreateFlow();
		materialCard3.Controls.Add(flowContactsPause);
		materialCard3.Controls.Add(flowContactsWait);
		AddFlowItems(flowContactsPause, materialLabel3, txtdelayAfterMessages, materialLabel6, txtdelayAfterMessagesFrom, materialLabel4, txtdelayAfterMessagesTo, materialLabel5);
		flowContactsPause.SetFlowBreak(materialLabel6, true);
		AddFlowItems(flowContactsWait, materialLabel9, txtdelayAfterEveryMessageFrom, materialLabel8, txtdelayAfterEveryMessageTo, materialLabel7);
		flowContactsWait.SetFlowBreak(materialLabel9, true);
		StyleCardTitle(De);
		lblPacingNoteContacts = CreateNote(materialCard3);
		materialCheckbox1.Visible = false;
		materialCheckbox2.Visible = false;
		materialButton1.Visible = false;
	}

	private void BuildCampaignsPage()
	{
		Theme.StylePrimary(btnUploadExcelGroup);
		btnUploadExcelGroup.Size = new Size(170, 36);
		Theme.StyleSecondary(btnDownloadSampleGroup);
		btnDownloadSampleGroup.Size = new Size(170, 36);
		btnClearGroups = NewButton(materialCard6);
		Theme.StyleDanger(btnClearGroups);
		btnClearGroups.Size = new Size(120, 36);
		btnClearGroups.Click += btnClearGroups_Click;
		StyleAddButtons(materialButton4, materialButton5, materialButton6, materialButton7, materialButton8, materialButton26, materialButton27, materialButton28, materialButton29, materialButton30);
		StyleCardTitle(materialLabel19);
		StyleCount(lblCountGroup);
		MainStyle.StyleGrid(gridTargetsGroup);
		lblGroupsEmpty = CreateNote(materialCard6);
		lblGroupsEmpty.BackColor = Theme.Surface;
		lblGroupsEmpty.Font = Theme.BodyFont;

		btnInsertNameGroups = NewButton(materialCard5);
		Theme.StyleSecondary(btnInsertNameGroups);
		btnInsertNameGroups.Click += (sender, e) => InsertNamePlaceholder(ActiveGroupMessageBox());
		btnEditGroupMessage = NewButton(materialCard5);
		btnEditGroupMessage.Click += btnEditGroupMessage_Click;
		btnMoreGroups = NewButton(materialCard5);
		btnMoreGroups.Click += (sender, e) => groupsEditor.ToggleMore();
		lblMoreGroups = CreateNote(materialCard5);
		lblMoreGroups.AutoSize = true;
		lblMsgCountGroup = CreateNote(materialCard5);
		StyleCount(lblMsgCountGroup);
		StyleCardTitle(materialLabel18);
		groupPreview = new MainPreview();
		materialCard5.Controls.Add(groupPreview);
		messageTabBar1 = CreateMessageTabBar(materialTabControl1, materialTabSelector1);
		groupsEditor = new MessageEditor
		{
			Card = materialCard5,
			Title = materialLabel18,
			Count = lblMsgCountGroup,
			EditToggle = btnEditGroupMessage,
			Preview = groupPreview,
			InsertName = btnInsertNameGroups,
			InsertMenu = materialButton14,
			Bar = messageTabBar1,
			Tabs = materialTabControl1,
			Formats = new Button[] { button2, button6, button7, button8 },
			Boxes = new MaterialMultiLineTextBox2[] { txtMsgOneGroup, txtMsgTwoGroup, txtMsgTHreeGroup, txtMsgFourGroup, txtMsgFiveGroup },
			Attachments = new GroupBox[] { groupBox6, groupBox7, groupBox8, groupBox9, groupBox10 },
			Polls = new Control[] { groupBox16, groupBox17, groupBox18, groupBox19, groupBox20 },
			MoreHeading = lblMoreGroups,
			MoreToggle = btnMoreGroups
		};
		groupsEditor.Attach();
		groupsEditor.SetEditing(false);

		BuildCampaignPacing();

		campaignBottomBar = new MainCard();
		tabPage2.Controls.Add(campaignBottomBar);
		Theme.StylePrimary(btnStartGroup);
		campaignBottomBar.Controls.Add(btnStartGroup);
		btnPauseGroup = NewButton(campaignBottomBar);
		Theme.StyleSecondary(btnPauseGroup);
		btnPauseGroup.Enabled = false;
		btnPauseGroup.Click += (sender, e) => ClickCampaignButton("materialButton1");
		btnStopGroup = NewButton(campaignBottomBar);
		Theme.StyleDanger(btnStopGroup);
		btnStopGroup.Enabled = false;
		btnStopGroup.Click += (sender, e) => ClickCampaignButton("materialButton2");
		lblCampaignNote = CreateNote(campaignBottomBar);
		lblCampaignNote.AutoSize = true;
		lblCampaignNote.Font = Theme.BodyFont;
	}

	private void BuildCampaignPacing()
	{
		flowGroupsPause = MainStyle.CreateFlow();
		flowGroupsWait = MainStyle.CreateFlow();
		materialCard4.Controls.Add(flowGroupsPause);
		materialCard4.Controls.Add(flowGroupsWait);
		AddFlowItems(flowGroupsPause, materialLabel16, txtdelayAfterMessagesGroup, materialLabel13, txtdelayAfterMessagesFromGroup, materialLabel15, txtdelayAfterMessagesToGroup, materialLabel14);
		AddFlowItems(flowGroupsWait, materialLabel12, txtdelayAfterEveryMessageFromGroup, materialLabel11, txtdelayAfterEveryMessageToGroup, materialLabel10);
		StyleCardTitle(materialLabel17);
		lblPacingNoteGroups = CreateNote(materialCard4);
		materialCheckbox3.Visible = false;
		materialCheckbox4.Visible = false;
		materialButton2.Visible = false;
	}

	private void BuildToolsPage()
	{
		btnAutoGMap.Visible = false;
		toolsHub = new ToolsHub();
		toolsHub.Dock = DockStyle.Fill;
		toolsHub.ToolRequested += (sender, toolId) => OpenToolById(toolId);
		toolsHub.ConnectRequested += (sender, e) => NavigateTo("browser");
		Tools.Controls.Add(toolsHub);
	}

	private void BuildDashboard()
	{
		dashboardPanel = new DashboardPanel();
		dashboardPanel.NavigateRequested += (sender, key) => NavigateTo(key);
		tabDashboard = new TabPage("Dashboard");
		tabDashboard.BackColor = Theme.Canvas;
		dashboardPanel.Dock = DockStyle.Fill;
		tabDashboard.Controls.Add(dashboardPanel);
		tabMain.TabPages.Add(tabDashboard);
		tabMain.SelectedIndex = 3;
	}

	private void LayoutMainWindow()
	{
		if (!mainReady)
		{
			return;
		}
		int width = Math.Max(0, ClientSize.Width);
		int height = Math.Max(0, ClientSize.Height);
		if (webShell != null)
		{
			webShell.SetBounds(0, 0, width, height);
			webShell.BringToFront();
		}
		if (toolHost != null)
		{
			toolHost.SetBounds(0, 0, width, height);
		}
		if (activityBar != null)
		{
			activityBar.SetBounds(0, Math.Max(0, height - activityBar.Height), width, activityBar.Height);
			activityBar.BringToFront();
		}
		if (toastHost != null)
		{
			toastHost.BringToFront();
			toastHost.Relayout();
		}
		if (webShell != null && webShell.Visible)
		{
			webShell.BringToFront();
			if (toolHost != null)
			{
				toolHost.SendToBack();
			}
		}
	}

	private void LayoutTopBar()
	{
		int width = topBar.Width;
		btnStart.SetBounds(width - MainStyle.Margin - 170, 14, 170, 36);
		materialButton35.SetBounds(btnStart.Left - 12 - 150, 14, 150, 36);
		lblPageTitle.Location = new Point(MainStyle.Margin, 10);
		lblPageSubtitle.SetBounds(MainStyle.Margin, 38, Math.Max(120, materialButton35.Left - MainStyle.Margin - 24), 20);
	}

	private int RightColumnWidth(int contentWidth)
	{
		int width = (int)(contentWidth * 0.38);
		width = Math.Max(RightColumnMin, Math.Min(RightColumnMax, width));
		return Math.Min(width, Math.Max(0, contentWidth / 2));
	}

	private void LayoutContactsMessagePage()
	{
		if (contactsHelpCard == null)
		{
			return;
		}
		int pad = MainStyle.Margin;
		int gap = Theme.Gap;
		int contentWidth = Math.Max(0, tabMain.ClientSize.Width - pad * 2);
		int contentHeight = Math.Max(0, tabMain.ClientSize.Height - pad * 2);
		int rightWidth = RightColumnWidth(contentWidth);
		int leftWidth = Math.Max(0, contentWidth - rightWidth - gap);
		int rightX = pad + leftWidth + gap;
		bool contacts = mainView == "contacts";

		materialCard1.Visible = contacts;
		contactsHelpCard.Visible = contacts;
		materialCard2.Visible = !contacts;
		previewCard.Visible = !contacts;
		materialCard3.Visible = !contacts;

		if (contacts)
		{
			materialCard1.SetBounds(pad, pad, leftWidth, contentHeight);
			LayoutGridCard(materialCard1, materialLabel1, lblCount, new Control[] { btnUploadExcel, btnDownloadSample, btnClearContacts }, gridTargets, lblContactsEmpty);
			contactsHelpCard.SetBounds(rightX, pad, rightWidth, contentHeight);
			LayoutHelpCard(rightWidth, contentHeight);
			return;
		}

		int previewHeight = Math.Max(0, contentHeight - PacingHeight - gap);
		materialCard2.SetBounds(pad, pad, leftWidth, contentHeight);
		ApplyMessageTabLabels(materialTabControl2, messageTabBar2, materialCard2);
		contactsEditor.Layout(materialCard2.Width, materialCard2.Height);
		previewCard.SetBounds(rightX, pad, rightWidth, previewHeight);
		LayoutPreviewCard(rightWidth, previewHeight);
		materialCard3.SetBounds(rightX, pad + previewHeight + gap, rightWidth, PacingHeight);
		LayoutPacingCard(De, flowContactsPause, flowContactsWait, lblPacingNoteContacts, rightWidth);
	}

	private void LayoutCampaignsPage()
	{
		if (groupsEditor == null)
		{
			return;
		}
		int pad = MainStyle.Margin;
		int gap = Theme.Gap;
		int contentWidth = Math.Max(0, tabMain.ClientSize.Width - pad * 2);
		int contentHeight = Math.Max(0, tabMain.ClientSize.Height - pad * 2);
		int cardsHeight = Math.Max(0, contentHeight - BottomBarHeight - gap);
		int leftWidth = Math.Min(CampaignLeftMax, Math.Max(CampaignLeftMin, contentWidth * 36 / 100));
		leftWidth = Math.Min(leftWidth, Math.Max(0, contentWidth - gap - RightColumnMin));
		int rightWidth = Math.Max(0, contentWidth - leftWidth - gap);
		int rightX = pad + leftWidth + gap;

		materialCard6.SetBounds(pad, pad, leftWidth, cardsHeight);
		LayoutGridCard(materialCard6, materialLabel19, lblCountGroup, new Control[] { btnUploadExcelGroup, btnDownloadSampleGroup, btnClearGroups }, gridTargetsGroup, lblGroupsEmpty);

		bool editing = groupsEditor.Editing;
		materialCard4.Visible = !editing;
		if (editing)
		{
			materialCard5.SetBounds(rightX, pad, rightWidth, cardsHeight);
		}
		else
		{
			int messageHeight = Math.Max(0, cardsHeight - PacingHeight - gap);
			materialCard5.SetBounds(rightX, pad, rightWidth, messageHeight);
			materialCard4.SetBounds(rightX, pad + messageHeight + gap, rightWidth, PacingHeight);
			LayoutPacingCard(materialLabel17, flowGroupsPause, flowGroupsWait, lblPacingNoteGroups, rightWidth);
		}
		groupsEditor.Layout(materialCard5.Width, materialCard5.Height);

		campaignBottomBar.SetBounds(pad, pad + cardsHeight + gap, contentWidth, BottomBarHeight);
		btnStartGroup.SetBounds(16, 9, 170, 38);
		btnPauseGroup.SetBounds(198, 9, 120, 38);
		btnStopGroup.SetBounds(330, 9, 110, 38);
		lblCampaignNote.Location = new Point(456, 19);
	}

	private static void LayoutGridCard(MainCard card, Label title, Label count, Control[] toolbar, DataGridView grid, Label empty)
	{
		int width = card.Width;
		int height = card.Height;
		title.Location = new Point(16, 14);
		count.Location = new Point(16, 42);
		int bottom = MainStyle.LayoutToolbar(card, 16, 72, width - 16, toolbar);
		grid.SetBounds(16, bottom + 12, Math.Max(0, width - 32), Math.Max(0, height - bottom - 12 - 16));
		empty.SetBounds(grid.Left + 12, grid.Top + 40, Math.Max(0, grid.Width - 24), 48);
		empty.BringToFront();
	}

	private void LayoutHelpCard(int width, int height)
	{
		lblHelpTitle.Location = new Point(16, 14);
		int textWidth = Math.Max(0, width - 68 - 16);
		for (int i = 0; i < helpTexts.Count; i++)
		{
			int y = 56 + i * 96;
			helpBadges[i].Location = new Point(16, y + 2);
			helpTexts[i].SetBounds(52, y, textWidth, 64);
		}
		lblHelpNote.SetBounds(16, Math.Max(0, height - 56), Math.Max(0, width - 32), 36);
	}

	private void LayoutPreviewCard(int width, int height)
	{
		lblPreviewTitle.Location = new Point(16, 14);
		lblPreviewSubtitle.SetBounds(16, 38, Math.Max(0, width - 32), 20);
		messagePreview.SetBounds(16, 66, Math.Max(0, width - 32), Math.Max(0, height - 82));
	}

	private static void LayoutPacingCard(Label title, FlowLayoutPanel pause, FlowLayoutPanel wait, Label note, int width)
	{
		int inner = Math.Max(0, width - 32);
		title.Location = new Point(16, 14);
		pause.SetBounds(16, 44, inner, 64);
		wait.SetBounds(16, 112, inner, 64);
		note.SetBounds(16, 180, inner, 22);
	}

	private void UpdatePageHeader()
	{
		if (!mainReady)
		{
			return;
		}
		string key = CurrentPageKey();
		string title;
		string subtitle;
		switch (key)
		{
		case "contacts":
			title = "Contacts";
			subtitle = "Load the phone numbers you want to message.";
			break;
		case "message":
			title = "Message";
			subtitle = "Write what to send. [NAME] is replaced with each contact's name.";
			break;
		case "campaigns":
			title = "Campaigns";
			subtitle = "Send one message to each WhatsApp group in the list.";
			break;
		case "tools":
			title = "Tools";
			subtitle = "Everything runs inside this window. Pick a tool and go.";
			break;
		default:
			title = "Dashboard";
			subtitle = "Four steps to send your first WhatsApp campaign.";
			break;
		}
		lblPageTitle.Text = title;
		lblPageSubtitle.Text = subtitle;
		navRail.SetActive(key);
		btnStart.Visible = key != "campaigns";
	}

	private string CurrentPageKey()
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
			return mainView;
		case 1:
			return "campaigns";
		case 2:
			return "tools";
		default:
			return "dashboard";
		}
	}

	private void ShowMainView(string view)
	{
		mainView = view;
		tabMain.SelectedIndex = 0;
		LayoutMainWindow();
		UpdatePageHeader();
	}

	private void NavigateTo(string key)
	{
		if (toolHost != null && toolHost.Visible)
		{
			toolHost.CloseCurrent();
		}
		switch (key)
		{
		case "dashboard":
			tabMain.SelectedIndex = 3;
			break;
		case "contacts":
			ShowMainView("contacts");
			btnUploadExcel.Focus();
			break;
		case "message":
			ShowMainView("message");
			ActiveContactMessageBox().Focus();
			break;
		case "campaigns":
			tabMain.SelectedIndex = 1;
			break;
		case "tools":
			tabMain.SelectedIndex = 2;
			break;
		case "browser":
			OpenWebBrowser();
			return;
		case "start":
			btnStart_Click(this, EventArgs.Empty);
			return;
		case "accounts":
			materialButton34_Click(this, EventArgs.Empty);
			return;
		case "settings":
			materialButton31_Click_1(this, EventArgs.Empty);
			return;
		}
		navRail.SetActive(key);
	}

	private bool mainRefreshSuspended;

	private void SuspendMainRefresh()
	{
		mainRefreshSuspended = true;
	}

	private void ResumeMainRefresh()
	{
		mainRefreshSuspended = false;
		RefreshMainScreens();
	}

	private void RefreshMainScreens()
	{
		if (!mainReady || mainRefreshSuspended)
		{
			return;
		}
		int contacts = Math.Max(0, gridTargets.Rows.Count - 1);
		int groups = Math.Max(0, gridTargetsGroup.Rows.Count - 1);
		string contactText = ActiveContactMessageBox().Text ?? "";
		string groupText = ActiveGroupMessageBox().Text ?? "";
		bool connected = webConnection == "connected";
		lblCount.Text = contacts == 0 ? "No contacts loaded yet" : CountText(contacts, "contact", "contacts") + " loaded";
		lblCountGroup.Text = groups == 0 ? "No groups loaded yet" : CountText(groups, "group", "groups") + " loaded";
		lblContactsEmpty.Visible = contacts == 0;
		lblGroupsEmpty.Visible = groups == 0;
		lblMsgCount.Text = CountText(contactText.Length, "character", "characters");
		lblMsgCountGroup.Text = CountText(groupText.Length, "character", "characters");
		messagePreview.Message = contactText;
		groupPreview.Message = groupText;
		dashboardPanel.UpdateStatus(contacts, AnyContactMessageWritten(), connected);
		navRail.SetConnected(connected);
		if (toolsHub != null)
		{
			toolsHub.SetConnected(connected);
		}
	}

	private bool AnyContactMessageWritten()
	{
		MaterialMultiLineTextBox2[] boxes = { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive };
		return boxes.Any(box => !string.IsNullOrWhiteSpace(box.Text));
	}

	private MaterialMultiLineTextBox2 ActiveContactMessageBox()
	{
		MaterialMultiLineTextBox2[] boxes = { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive };
		int index = materialTabControl2.SelectedIndex;
		return index >= 0 && index < boxes.Length ? boxes[index] : txtMsgOne;
	}

	private MaterialMultiLineTextBox2 ActiveGroupMessageBox()
	{
		MaterialMultiLineTextBox2[] boxes = { txtMsgOneGroup, txtMsgTwoGroup, txtMsgTHreeGroup, txtMsgFourGroup, txtMsgFiveGroup };
		int index = materialTabControl1.SelectedIndex;
		return index >= 0 && index < boxes.Length ? boxes[index] : txtMsgOneGroup;
	}

	private static void InsertNamePlaceholder(MaterialMultiLineTextBox2 box)
	{
		box.SelectedText = "[NAME]";
		box.Focus();
	}

	private void RefreshLiveStatus()
	{
		if (!mainReady)
		{
			return;
		}
		bool running = FindRunningCampaign() != null;
		btnPauseGroup.Enabled = running;
		btnStopGroup.Enabled = running;
		RefreshMainScreens();
		RefreshWebConnection();
	}

	private Form FindRunningCampaign()
	{
		// Campaigns now run in the main window's run page; their RunSingle / RunGroup window stays hidden.
		if (ActiveRunningCampaign() is Form inApp)
		{
			return inApp;
		}
		foreach (Form form in Application.OpenForms)
		{
			if (form is RunGroup && form.Visible && !form.IsDisposed)
			{
				return form;
			}
		}
		return null;
	}

	private void ClickCampaignButton(string buttonName)
	{
		Form campaign = FindRunningCampaign();
		if (campaign == null)
		{
			return;
		}
		if (campaign is ICampaignRunEngine engine)
		{
			if (buttonName == "materialButton2")
			{
				engine.Stop();
			}
			else if (engine.Status == WASender.enums.CampaignStatusEnum.Paused)
			{
				engine.Resume();
			}
			else
			{
				engine.Pause();
			}
			RunTick();
			return;
		}
		Control[] found = campaign.Controls.Find(buttonName, true);
		if (found.Length > 0 && found[0] is Button button && button.Enabled)
		{
			button.PerformClick();
		}
	}

	private void ConfirmClear(string question, Action onConfirm)
	{
		if (toastHost != null)
		{
			toastHost.Confirm(question, "Remove", onConfirm);
			return;
		}
		if (MessageBox.Show(question, "Clear list", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
		{
			onConfirm();
		}
	}

	private void btnClearContacts_Click(object sender, EventArgs e)
	{
		if (gridTargets.Rows.Count > 1)
		{
			ConfirmClear("Remove all contacts from the list?", delegate
			{
				gridTargets.Rows.Clear();
			});
		}
	}

	private void btnClearGroups_Click(object sender, EventArgs e)
	{
		if (gridTargetsGroup.Rows.Count > 1)
		{
			ConfirmClear("Remove all groups from the list?", delegate
			{
				gridTargetsGroup.Rows.Clear();
			});
		}
	}

	private void btnEditGroupMessage_Click(object sender, EventArgs e)
	{
		groupsEditor.ToggleEditing();
		LayoutMainWindow();
	}

	private void ApplyMainScreenCopy()
	{
		materialLabel1.Text = "Contacts";
		materialLabel19.Text = "Groups";
		materialLabel2.Text = "Your message";
		materialLabel18.Text = "Your message";
		btnUploadExcel.Text = "Import from Excel";
		btnUploadExcelGroup.Text = "Import from Excel";
		btnDownloadSample.Text = "Download sample file";
		btnDownloadSampleGroup.Text = "Download sample file";
		btnClearContacts.Text = "Clear list";
		btnClearGroups.Text = "Clear list";
		btnStart.Text = "Start campaign";
		btnStartGroup.Text = "Start campaign";
		btnPauseGroup.Text = "Pause";
		btnStopGroup.Text = "Stop";
		materialButton35.Text = "Open WhatsApp";
		btnAutoGMap.Text = "GMap Auto";
		btnInsertNameContacts.Text = "Insert name";
		btnInsertNameGroups.Text = "Insert name";
		materialButton13.Text = "+ Insert";
		materialButton14.Text = "+ Insert";
		lblMoreContacts.Text = "More options";
		lblMoreGroups.Text = "More options";
		lblContactsEmpty.Text = "No contacts yet. Click Import from Excel to load phone numbers from a spreadsheet.";
		lblGroupsEmpty.Text = "No groups yet. Click Import from Excel.";
		lblCampaignNote.Text = "Keep this window open until the campaign finishes.";
		lblHelpTitle.Text = "How to prepare your file";
		lblPreviewTitle.Text = "Preview";
		lblPreviewSubtitle.Text = "How your message will look in WhatsApp.";
		De.Text = "Pacing (protects your account)";
		materialLabel17.Text = De.Text;
		materialLabel3.Text = "Pause after every";
		materialLabel6.Text = "messages, for";
		materialLabel4.Text = "to";
		materialLabel5.Text = "seconds";
		materialLabel9.Text = "Wait between messages:";
		materialLabel8.Text = "to";
		materialLabel7.Text = "seconds";
		materialLabel16.Text = "Pause after every";
		materialLabel13.Text = "groups, for";
		materialLabel15.Text = "to";
		materialLabel14.Text = "seconds";
		materialLabel12.Text = "Wait between groups: from";
		materialLabel11.Text = "to";
		materialLabel10.Text = "seconds";
		lblPacingNoteContacts.Text = "Longer waits are safer for your WhatsApp account.";
		lblPacingNoteGroups.Text = "Longer waits are safer for your WhatsApp account.";
		Control[] attachmentBoxes = { groupBox1, groupBox2, groupBox3, groupBox4, groupBox5, groupBox6, groupBox7, groupBox8, groupBox9, groupBox10 };
		foreach (Control box in attachmentBoxes)
		{
			box.Text = "Attachments";
		}
		Control[] pollBoxes = { groupBox11, groupBox12, groupBox13, groupBox14, groupBox15, groupBox16, groupBox17, groupBox18, groupBox19, groupBox20 };
		foreach (Control box in pollBoxes)
		{
			box.Text = "Polls";
		}
		Button[] addFileButtons = { btnAddFileOne, btnAddFileTwo, btnAddFileThree, btnAddFileFour, btnAddFileFive, materialButton4, materialButton5, materialButton6, materialButton7, materialButton8 };
		foreach (Button button in addFileButtons)
		{
			button.Text = "Add file";
		}
		Button[] addPollButtons = { materialButton19, materialButton20, materialButton21, materialButton22, materialButton23, materialButton26, materialButton27, materialButton28, materialButton29, materialButton30 };
		foreach (Button button in addPollButtons)
		{
			button.Text = "Add poll";
		}
		MaterialMultiLineTextBox2[] messageBoxes = { txtMsgOne, txtMsgTwo, txtMsgThree, txtMsgFour, txtMsgFive, txtMsgOneGroup, txtMsgTwoGroup, txtMsgTHreeGroup, txtMsgFourGroup, txtMsgFiveGroup };
		foreach (MaterialMultiLineTextBox2 box in messageBoxes)
		{
			box.Hint = "Type your message here.";
		}
		label1.ForeColor = Color.FromArgb(176, 184, 224);
		RefreshMainScreens();
	}
}
