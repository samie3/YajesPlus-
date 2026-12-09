using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public static class Theme
{
	public static readonly Color Navy = Color.FromArgb(26, 35, 126);

	public static readonly Color NavyHover = Color.FromArgb(40, 53, 147);

	public static readonly Color NavyDeep = Color.FromArgb(18, 24, 92);

	public static readonly Color NavySoft = Color.FromArgb(232, 234, 246);

	public static readonly Color Canvas = Color.FromArgb(243, 245, 250);

	public static readonly Color Surface = Color.White;

	public static readonly Color Border = Color.FromArgb(217, 222, 234);

	public static readonly Color Ink = Color.FromArgb(27, 36, 64);

	public static readonly Color InkMuted = Color.FromArgb(93, 102, 133);

	public static readonly Color Success = Color.FromArgb(30, 142, 90);

	public static readonly Color SuccessSoft = Color.FromArgb(230, 245, 237);

	public static readonly Color Warning = Color.FromArgb(183, 121, 31);

	public static readonly Color WarningSoft = Color.FromArgb(253, 244, 228);

	public static readonly Color Danger = Color.FromArgb(198, 40, 40);

	public static readonly Color DangerSoft = Color.FromArgb(252, 235, 235);

	public static readonly Color Bubble = Color.FromArgb(220, 248, 198);

	public static readonly Font DisplayFont = new Font("Segoe UI", 20F, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font HeadingFont = new Font("Segoe UI", 14F, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font SubHeadingFont = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font BodyFont = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font BodyBoldFont = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font SmallFont = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font ButtonFont = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

	public const int Gap = 16;

	public const int CardPadding = 16;

	public static void StylePrimary(Button button)
	{
		Style(button, Navy, Color.White, NavyHover, Navy);
	}

	public static void StyleSecondary(Button button)
	{
		Style(button, Surface, Navy, NavySoft, Navy);
	}

	public static void StyleDanger(Button button)
	{
		Style(button, Surface, Danger, DangerSoft, Danger);
	}

	private static void Style(Button button, Color back, Color fore, Color hover, Color border)
	{
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 1;
		button.FlatAppearance.BorderColor = border;
		button.FlatAppearance.MouseOverBackColor = hover;
		button.FlatAppearance.MouseDownBackColor = hover;
		button.BackColor = back;
		button.ForeColor = fore;
		button.Font = ButtonFont;
		button.Cursor = Cursors.Hand;
		button.UseVisualStyleBackColor = false;
	}

	public static Label CreateLabel(string text, Font font, Color color)
	{
		return new Label { Text = text, Font = font, ForeColor = color, AutoSize = true };
	}

	public static Panel CreateCard(int width, int height)
	{
		Panel card = new Panel { Size = new Size(width, height), BackColor = Surface };
		card.Paint += (sender, e) =>
		{
			using Pen pen = new Pen(Border);
			e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
		};
		return card;
	}
}