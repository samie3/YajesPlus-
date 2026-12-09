using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public static class SettingsStyle
{
	public const int HeaderHeight = 64;

	public const int FooterHeight = 64;

	public static Label Heading(string text, int x, int y, int width)
	{
		return new Label
		{
			AutoSize = false,
			Text = text,
			Font = Theme.HeadingFont,
			ForeColor = Theme.Navy,
			Location = new Point(x, y),
			Size = new Size(width, 28)
		};
	}

	public static Label Note(string text, int x, int y, int width, int height)
	{
		return new Label
		{
			AutoSize = false,
			Text = text,
			Font = Theme.BodyFont,
			ForeColor = Theme.InkMuted,
			Location = new Point(x, y),
			Size = new Size(width, height)
		};
	}

	public static Label CardTitle(string text, int x, int y, int width)
	{
		return new Label
		{
			AutoSize = false,
			Text = text,
			Font = Theme.SubHeadingFont,
			ForeColor = Theme.Ink,
			Location = new Point(x, y),
			Size = new Size(width, 22)
		};
	}

	public static Label FieldLabel(string text, int x, int y, int width)
	{
		return new Label
		{
			AutoSize = false,
			Text = text,
			Font = Theme.BodyBoldFont,
			ForeColor = Theme.Ink,
			Location = new Point(x, y),
			Size = new Size(width, 20)
		};
	}

	public static Label Help(string text, int x, int y, int width)
	{
		return new Label
		{
			AutoSize = false,
			Text = text,
			Font = Theme.SmallFont,
			ForeColor = Theme.InkMuted,
			Location = new Point(x, y),
			Size = new Size(width, 16)
		};
	}

	public static TextBox Input(int x, int y, int width)
	{
		return new TextBox
		{
			AutoSize = false,
			BorderStyle = BorderStyle.FixedSingle,
			Font = Theme.BodyFont,
			ForeColor = Theme.Ink,
			BackColor = Theme.Surface,
			Location = new Point(x, y),
			Size = new Size(width, 28)
		};
	}

	public static ComboBox DropList(int x, int y, int width)
	{
		return new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			Font = Theme.BodyFont,
			ForeColor = Theme.Ink,
			BackColor = Theme.Surface,
			Location = new Point(x, y),
			Size = new Size(width, 28)
		};
	}

	public static CheckBox CheckOption(string text, int x, int y, int width)
	{
		return new CheckBox
		{
			AutoSize = false,
			Text = text,
			Font = Theme.BodyFont,
			ForeColor = Theme.Ink,
			BackColor = Theme.Surface,
			Location = new Point(x, y),
			Size = new Size(width, 24)
		};
	}

	public static Button PrimaryButton(string text, int x, int y, int width)
	{
		Button button = new Button
		{
			Text = text,
			Location = new Point(x, y),
			Size = new Size(width, 36)
		};
		Theme.StylePrimary(button);
		return button;
	}

	public static Button SecondaryButton(string text, int x, int y, int width)
	{
		Button button = new Button
		{
			Text = text,
			Location = new Point(x, y),
			Size = new Size(width, 36)
		};
		Theme.StyleSecondary(button);
		return button;
	}

	public static Button DangerButton(string text, int x, int y, int width)
	{
		Button button = new Button
		{
			Text = text,
			Location = new Point(x, y),
			Size = new Size(width, 36)
		};
		Theme.StyleDanger(button);
		return button;
	}

	public static Button HelpButton(int x, int y)
	{
		Button button = new Button
		{
			Text = "More info",
			Location = new Point(x, y),
			Size = new Size(120, 28)
		};
		Theme.StyleSecondary(button);
		return button;
	}

	public static Panel CreatePage(int width, int height)
	{
		return new Panel
		{
			Location = new Point(0, HeaderHeight),
			Size = new Size(width, height),
			BackColor = Theme.Canvas
		};
	}

	public static Panel CreateFooter(int width)
	{
		Panel footer = new Panel
		{
			Size = new Size(width, FooterHeight),
			BackColor = Theme.Surface
		};
		footer.Paint += (sender, e) =>
		{
			using Pen pen = new Pen(Theme.Border);
			e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
		};
		return footer;
	}

	public static void StyleTabs(TabControl tabs)
	{
		tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
		tabs.SizeMode = TabSizeMode.Fixed;
		tabs.ItemSize = new Size(144, 44);
		tabs.Appearance = TabAppearance.Normal;
		tabs.BackColor = Theme.Surface;
		tabs.DrawItem += DrawTab;
	}

	private static void DrawTab(object sender, DrawItemEventArgs e)
	{
		TabControl tabs = (TabControl)sender;
		bool selected = e.Index == tabs.SelectedIndex;
		Rectangle bounds = e.Bounds;
		using (SolidBrush fill = new SolidBrush(Theme.Surface))
		{
			e.Graphics.FillRectangle(fill, bounds);
		}
		Font font = selected ? Theme.BodyBoldFont : Theme.BodyFont;
		Color color = selected ? Theme.Navy : Theme.InkMuted;
		TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, font, bounds, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
		using (Pen line = new Pen(Theme.Border))
		{
			e.Graphics.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
		}
		if (selected)
		{
			using (SolidBrush accent = new SolidBrush(Theme.Navy))
			{
				e.Graphics.FillRectangle(accent, bounds.Left, bounds.Bottom - 3, bounds.Width, 3);
			}
		}
	}
}
