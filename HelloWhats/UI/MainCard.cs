using System.Drawing;
using System.Windows.Forms;

namespace HelloWhats.UI;

public class MainCard : Panel
{
	public MainCard()
	{
		BackColor = Theme.Surface;
		DoubleBuffered = true;
		SetStyle(ControlStyles.ResizeRedraw, true);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using Pen pen = new Pen(Theme.Border);
		e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
	}
}
