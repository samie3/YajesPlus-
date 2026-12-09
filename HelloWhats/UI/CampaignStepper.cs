using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HelloWhats.UI;

public class CampaignStepper : UserControl
{
	private static readonly string[] Steps = { "Import contacts", "Write message", "Review", "Send" };

	private static readonly Color TextDark = Color.FromArgb(30, 42, 59);

	private static readonly Color Muted = Color.FromArgb(91, 107, 130);

	private readonly Color navy;

	private readonly Font labelFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);

	private readonly Font numberFont = new Font("Segoe UI", 10f, FontStyle.Bold);

	private readonly Font summaryFont = new Font("Segoe UI", 8.5f);

	private string summary = "";

	public CampaignStepper(Color navy)
	{
		this.navy = navy;
		BackColor = Color.White;
		DoubleBuffered = true;
	}

	public string Summary
	{
		get
		{
			return summary;
		}
		set
		{
			summary = value ?? "";
			Invalidate();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics g = e.Graphics;
		g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		int slot = Width / Steps.Length;
		int cy = (Height - 1) / 2;
		using (SolidBrush navyBrush = new SolidBrush(navy))
		using (SolidBrush whiteBrush = new SolidBrush(Color.White))
		using (SolidBrush textBrush = new SolidBrush(TextDark))
		using (Pen chevronPen = new Pen(Muted, 1.6f))
		using (SolidBrush mutedBrush = new SolidBrush(Muted))
		using (Pen separatorPen = new Pen(Color.FromArgb(225, 230, 238)))
		using (StringFormat centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
		using (StringFormat middleLeft = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
		{
			for (int i = 0; i < Steps.Length; i++)
			{
				int x = i * slot + 6;
				Rectangle badge = new Rectangle(x, cy - 14, 28, 28);
				g.FillEllipse(navyBrush, badge);
				g.DrawString((i + 1).ToString(), numberFont, whiteBrush, badge, centered);
				g.DrawString(Steps[i], labelFont, textBrush, new RectangleF(x + 38, cy - 13, slot - 62, 26), middleLeft);
				if (i < Steps.Length - 1)
				{
					int chevronX = (i + 1) * slot - 16;
					g.DrawLines(chevronPen, new[] { new Point(chevronX, cy - 6), new Point(chevronX + 6, cy), new Point(chevronX, cy + 6) });
				}
			}
			if (summary.Length > 0)
			{
				int summaryX = 2 * slot + 44;
				g.DrawString(summary, summaryFont, mutedBrush, new RectangleF(summaryX, cy + 13, Width - summaryX - 6, 16), middleLeft);
			}
			g.DrawLine(separatorPen, 0, Height - 1, Width, Height - 1);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			labelFont.Dispose();
			numberFont.Dispose();
			summaryFont.Dispose();
		}
		base.Dispose(disposing);
	}
}
