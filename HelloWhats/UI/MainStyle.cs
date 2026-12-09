using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public static class MainStyle
{
	public const int Margin = 24;

	public const int RailWidth = 232;

	public const int TopBarHeight = 64;

	public static Label CreateBadge(int number, int size)
	{
		Label badge = new Label();
		badge.Text = number.ToString();
		badge.Size = new Size(size, size);
		badge.BackColor = Theme.Navy;
		badge.ForeColor = Color.White;
		badge.Font = Theme.SubHeadingFont;
		badge.TextAlign = ContentAlignment.MiddleCenter;
		return badge;
	}

	public static FlowLayoutPanel CreateFlow()
	{
		FlowLayoutPanel flow = new FlowLayoutPanel();
		flow.FlowDirection = FlowDirection.LeftToRight;
		flow.WrapContents = true;
		flow.BackColor = Theme.Surface;
		flow.Margin = Padding.Empty;
		flow.Padding = Padding.Empty;
		return flow;
	}

	public static int LayoutToolbar(Control parent, int left, int top, int right, params Control[] items)
	{
		int x = left;
		int y = top;
		int rowHeight = 0;
		foreach (Control item in items)
		{
			if (x > left && x + item.Width > right)
			{
				x = left;
				y += rowHeight + 8;
				rowHeight = 0;
			}
			item.Location = new Point(x, y);
			x += item.Width + 8;
			rowHeight = System.Math.Max(rowHeight, item.Height);
		}
		return y + rowHeight;
	}

	public static void StyleGrid(DataGridView grid)
	{
		grid.BorderStyle = BorderStyle.None;
		grid.BackgroundColor = Theme.Surface;
		grid.GridColor = Theme.Border;
		grid.EnableHeadersVisualStyles = false;
		grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
		grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
		grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Canvas;
		grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.InkMuted;
		grid.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBoldFont;
		grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Canvas;
		grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.InkMuted;
		grid.DefaultCellStyle.BackColor = Theme.Surface;
		grid.DefaultCellStyle.ForeColor = Theme.Ink;
		grid.DefaultCellStyle.Font = Theme.BodyFont;
		grid.DefaultCellStyle.SelectionBackColor = Theme.NavySoft;
		grid.DefaultCellStyle.SelectionForeColor = Theme.Ink;
		grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
	}
}
