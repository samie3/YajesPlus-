using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin.Controls;

namespace HelloWhats.UI;

public class TabButtonBar : FlowLayoutPanel
{
	private const int TabWidth = 106;

	private const int CompactWidth = 44;

	private const int TabHeight = 34;

	private readonly MaterialTabControl tabs;

	private readonly List<Button> buttons = new List<Button>();

	public TabButtonBar(MaterialTabControl tabs)
	{
		this.tabs = tabs;
		BackColor = Theme.Surface;
		WrapContents = false;
		tabs.SelectedIndexChanged += (sender, e) => Highlight();
	}

	public void SetLabels(string[] labels, bool compact)
	{
		while (buttons.Count < labels.Length)
		{
			int index = buttons.Count;
			Button button = new Button();
			button.Margin = new Padding(0, 0, 6, 0);
			button.Click += (sender, e) => tabs.SelectedIndex = index;
			buttons.Add(button);
			Controls.Add(button);
		}
		for (int i = 0; i < buttons.Count; i++)
		{
			buttons[i].Visible = i < labels.Length;
			if (i < labels.Length)
			{
				buttons[i].Text = labels[i];
				buttons[i].Size = new Size(compact ? CompactWidth : TabWidth, TabHeight);
			}
		}
		Highlight();
	}

	private void Highlight()
	{
		for (int i = 0; i < buttons.Count; i++)
		{
			if (i == tabs.SelectedIndex)
			{
				Theme.StylePrimary(buttons[i]);
			}
			else
			{
				Theme.StyleSecondary(buttons[i]);
			}
		}
	}
}
