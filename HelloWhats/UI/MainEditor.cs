using System;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin.Controls;

namespace HelloWhats.UI;

public class MessageEditor
{
	private const int Pad = 16;

	private const int TitleTop = 14;

	private const int StripTop = 46;

	private const int StripHeight = 34;

	private const int FormatTop = 88;

	private const int EditorTop = 124;

	private const int MoreHeight = 200;

	private const int MinEditor = 96;

	private readonly Panel moreArea = new Panel();

	private int cardWidth;

	private int cardHeight;

	public MainCard Card { get; set; }

	public Label Title { get; set; }

	public Label Count { get; set; }

	public Button EditToggle { get; set; }

	public MainPreview Preview { get; set; }

	public TabButtonBar Bar { get; set; }

	public MaterialTabControl Tabs { get; set; }

	public Button[] Formats { get; set; }

	public Button InsertMenu { get; set; }

	public Button InsertName { get; set; }

	public MaterialMultiLineTextBox2[] Boxes { get; set; }

	public GroupBox[] Attachments { get; set; }

	public Control[] Polls { get; set; }

	public Label MoreHeading { get; set; }

	public Button MoreToggle { get; set; }

	public bool Editing { get; private set; } = true;

	public bool MoreOpen { get; private set; }

	private bool IsOpen
	{
		get
		{
			return EditToggle == null || Editing;
		}
	}

	public void Attach()
	{
		moreArea.BackColor = Theme.Surface;
		moreArea.Visible = false;
		Card.Controls.Add(moreArea);
		for (int i = 0; i < Attachments.Length; i++)
		{
			Attachments[i].AutoSize = false;
			Attachments[i].Visible = false;
			Polls[i].Visible = false;
			moreArea.Controls.Add(Attachments[i]);
			moreArea.Controls.Add(Polls[i]);
			if (Polls[i] is TableLayoutPanel table)
			{
				table.ColumnStyles[0].SizeType = SizeType.Percent;
				table.ColumnStyles[0].Width = 100F;
				table.RowStyles[0].SizeType = SizeType.Percent;
				table.RowStyles[0].Height = 100F;
			}
		}
		foreach (Button format in Formats)
		{
			Theme.StyleSecondary(format);
		}
		Theme.StyleSecondary(InsertMenu);
		Theme.StyleSecondary(InsertName);
		Theme.StyleSecondary(MoreToggle);
		if (EditToggle != null)
		{
			Theme.StyleSecondary(EditToggle);
		}
		MoreHeading.Font = Theme.BodyBoldFont;
		MoreHeading.ForeColor = Theme.Ink;
		Tabs.SelectedIndexChanged += (sender, e) => ShowOptionsForSelected();
		UpdateToggleText();
	}

	public void SetEditing(bool editing)
	{
		Editing = editing;
	}

	public void ToggleEditing()
	{
		Editing = !Editing;
		Layout(cardWidth, cardHeight);
	}

	public void ToggleMore()
	{
		MoreOpen = !MoreOpen;
		Layout(cardWidth, cardHeight);
	}

	public void Layout(int width, int height)
	{
		cardWidth = width;
		cardHeight = height;
		int inner = Math.Max(0, width - Pad * 2);
		bool open = IsOpen;
		Title.Location = new Point(Pad, TitleTop);
		if (EditToggle != null)
		{
			EditToggle.SetBounds(width - Pad - 150, 10, 150, 32);
		}
		if (open)
		{
			int moreHeight = MoreOpen ? Math.Max(96, Math.Min(MoreHeight, height - EditorTop - 100 - MinEditor)) : 0;
			int editorHeight = Math.Max(MinEditor, height - EditorTop - (moreHeight > 0 ? 100 + moreHeight : 92));
			Bar.SetBounds(Pad, StripTop, inner, StripHeight);
			int x = Pad;
			foreach (Button format in Formats)
			{
				format.SetBounds(x, FormatTop, 34, 28);
				x += 40;
			}
			InsertMenu.SetBounds(x + 4, FormatTop, 100, 28);
			Tabs.SetBounds(Pad, EditorTop, inner, editorHeight);
			int rowY = EditorTop + editorHeight + 8;
			Count.Location = new Point(Pad, rowY + 6);
			InsertName.SetBounds(width - Pad - 140, rowY, 140, 30);
			int toggleY = rowY + 38;
			MoreHeading.Location = new Point(Pad, toggleY + 6);
			MoreToggle.SetBounds(Pad + 110, toggleY, 250, 30);
			moreArea.SetBounds(Pad, toggleY + 38, inner, moreHeight);
			int half = Math.Max(0, (inner - 8) / 2);
			for (int i = 0; i < Attachments.Length; i++)
			{
				Attachments[i].SetBounds(0, 0, half, moreHeight);
				Polls[i].SetBounds(half + 8, 0, Math.Max(0, inner - half - 8), moreHeight);
			}
			Rectangle display = Tabs.DisplayRectangle;
			foreach (MaterialMultiLineTextBox2 box in Boxes)
			{
				box.SetBounds(4, 4, Math.Max(0, display.Width - 8), Math.Max(0, display.Height - 8));
			}
		}
		else
		{
			Count.Location = new Point(Pad, StripTop);
			if (Preview != null)
			{
				Preview.SetBounds(Pad, StripTop + 26, inner, Math.Max(0, height - StripTop - 26 - Pad));
			}
		}
		Bar.Visible = open;
		Tabs.Visible = open;
		InsertName.Visible = open;
		InsertMenu.Visible = open;
		MoreHeading.Visible = open;
		MoreToggle.Visible = open;
		foreach (Button format in Formats)
		{
			format.Visible = open;
		}
		if (Preview != null)
		{
			Preview.Visible = !open;
		}
		UpdateToggleText();
		ShowOptionsForSelected();
	}

	private void ShowOptionsForSelected()
	{
		bool showMore = IsOpen && MoreOpen;
		moreArea.Visible = showMore;
		int selected = Tabs.SelectedIndex;
		for (int i = 0; i < Attachments.Length; i++)
		{
			bool current = showMore && i == selected;
			Attachments[i].Visible = current;
			Polls[i].Visible = current;
		}
	}

	private void UpdateToggleText()
	{
		MoreToggle.Text = MoreOpen ? "Hide attachments and polls" : "Show attachments and polls";
		if (EditToggle != null)
		{
			EditToggle.Text = Editing ? "Done editing" : "Edit message";
		}
	}
}
