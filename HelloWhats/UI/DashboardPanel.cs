using System;
using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public class DashboardPanel : UserControl
{
	private const int Inset = 24;

	private const int CardGap = 16;

	private const int CardHeight = 184;

	private const int CardsTop = 112;

	private const int QuickButtonWidth = 136;

	private static readonly string[] StepTitles = { "Import contacts", "Write message", "Connect WhatsApp", "Send campaign" };

	private static readonly string[] StepActions = { "Import", "Write", "Connect", "Start" };

	private static readonly string[] StepTargets = { "contacts", "message", "browser", "start" };

	private static readonly string[] QuickLabels = { "Contacts", "Message", "Tools" };

	private static readonly string[] QuickTargets = { "contacts", "message", "tools" };

	private readonly Label welcome = Theme.CreateLabel("Welcome to Yajes Plus", Theme.DisplayFont, Theme.Ink);

	private readonly Label intro = Theme.CreateLabel("Send WhatsApp messages to your contacts in four simple steps. Work through the cards from left to right.", Theme.BodyFont, Theme.InkMuted);

	private readonly Label quickTitle = Theme.CreateLabel("Quick links", Theme.SubHeadingFont, Theme.Ink);

	private readonly MainCard[] cards = new MainCard[4];

	private readonly Label[] badges = new Label[4];

	private readonly Label[] titles = new Label[4];

	private readonly Label[] statuses = new Label[4];

	private readonly Button[] actions = new Button[4];

	private readonly Button[] quickButtons = new Button[3];

	public event EventHandler<string> NavigateRequested;

	public DashboardPanel()
	{
		BackColor = Theme.Canvas;
		Controls.Add(welcome);
		Controls.Add(intro);
		for (int i = 0; i < cards.Length; i++)
		{
			int index = i;
			MainCard card = new MainCard();
			Label badge = MainStyle.CreateBadge(i + 1, 32);
			Label title = Theme.CreateLabel(StepTitles[i], Theme.SubHeadingFont, Theme.Ink);
			Label status = Theme.CreateLabel("", Theme.BodyFont, Theme.InkMuted);
			status.AutoSize = false;
			Button action = new Button();
			action.Text = StepActions[i];
			if (i == cards.Length - 1)
			{
				Theme.StylePrimary(action);
			}
			else
			{
				Theme.StyleSecondary(action);
			}
			action.Click += (sender, e) => NavigateRequested?.Invoke(this, StepTargets[index]);
			card.Controls.Add(badge);
			card.Controls.Add(title);
			card.Controls.Add(status);
			card.Controls.Add(action);
			cards[i] = card;
			badges[i] = badge;
			titles[i] = title;
			statuses[i] = status;
			actions[i] = action;
			Controls.Add(card);
		}
		for (int i = 0; i < quickButtons.Length; i++)
		{
			int index = i;
			Button quick = new Button();
			quick.Text = QuickLabels[i];
			Theme.StyleSecondary(quick);
			quick.Click += (sender, e) => NavigateRequested?.Invoke(this, QuickTargets[index]);
			quickButtons[i] = quick;
			Controls.Add(quick);
		}
		Controls.Add(quickTitle);
		Resize += (sender, e) => LayoutPage();
		UpdateStatus(0, false, false);
		LayoutPage();
	}

	public void UpdateStatus(int contacts, bool messageReady, bool connected)
	{
		statuses[0].Text = contacts == 0 ? "No contacts yet" : (contacts == 1 ? "1 contact loaded" : contacts + " contacts loaded");
		statuses[1].Text = messageReady ? "Message ready" : "No message yet";
		statuses[2].Text = connected ? "Connected" : "Not connected";
		statuses[3].Text = contacts > 0 && messageReady ? "Ready when you are" : "Add contacts and a message first";
	}

	private void LayoutPage()
	{
		int available = Math.Max(0, ClientSize.Width - Inset * 2);
		int cardWidth = Math.Max(180, (available - CardGap * (cards.Length - 1)) / cards.Length);
		welcome.Location = new Point(Inset, 24);
		intro.Location = new Point(Inset, 66);
		for (int i = 0; i < cards.Length; i++)
		{
			cards[i].SetBounds(Inset + i * (cardWidth + CardGap), CardsTop, cardWidth, CardHeight);
			badges[i].Location = new Point(16, 16);
			titles[i].Location = new Point(16, 60);
			statuses[i].SetBounds(16, 90, cardWidth - 32, 40);
			actions[i].SetBounds(16, CardHeight - 16 - 36, cardWidth - 32, 36);
		}
		int quickTop = CardsTop + CardHeight + 32;
		quickTitle.Location = new Point(Inset, quickTop);
		int x = Inset;
		foreach (Button quick in quickButtons)
		{
			quick.SetBounds(x, quickTop + 32, QuickButtonWidth, 36);
			x += QuickButtonWidth + 12;
		}
	}
}
