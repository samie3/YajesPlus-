using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public static class ToolStyle
{
	public static readonly Color Navy = Color.FromArgb(26, 35, 126);

	public static readonly Color Muted = Color.FromArgb(96, 96, 96);

	public static readonly Font TitleFont = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font BodyFont = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font BoldFont = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);

	public static void PaintOutlinedButton(DataGridViewCellPaintingEventArgs e)
	{
		e.PaintBackground(e.ClipBounds, false);
		Rectangle rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 6, e.CellBounds.Width - 17, e.CellBounds.Height - 13);
		using (SolidBrush fill = new SolidBrush(Color.White))
		{
			e.Graphics.FillRectangle(fill, rect);
		}
		using (Pen border = new Pen(Navy))
		{
			e.Graphics.DrawRectangle(border, rect);
		}
		TextRenderer.DrawText(e.Graphics, e.Value?.ToString() ?? "", BodyFont, rect, Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
		e.Handled = true;
	}

	public static void StyleGrid(DataGridView grid)
	{
		grid.BackgroundColor = Color.White;
		grid.BorderStyle = BorderStyle.FixedSingle;
		grid.GridColor = Theme.Border;
		grid.RowHeadersVisible = false;
		grid.RowTemplate.Height = 26;
		grid.EnableHeadersVisualStyles = false;
		grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
		grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
		grid.ColumnHeadersHeight = 30;
		grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.NavySoft;
		grid.ColumnHeadersDefaultCellStyle.ForeColor = Navy;
		grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
		grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
		grid.DefaultCellStyle.Font = BodyFont;
		grid.DefaultCellStyle.ForeColor = Theme.Ink;
		grid.DefaultCellStyle.SelectionBackColor = Theme.NavySoft;
		grid.DefaultCellStyle.SelectionForeColor = Theme.Ink;
		grid.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
	}
}
