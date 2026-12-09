using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HelloWhats.Classes;

public class ModernLicenseDialog : Form
{
	private Panel mainPanel;

	private PictureBox iconBox;

	private Label titleLabel;

	private Label messageLabel;

	private Button closeButton;

	public ModernLicenseDialog()
	{
		InitializeComponents();
		SetupModernStyle();
		SetupSecurityFeatures();
	}

	private void InitializeComponents()
	{
		base.Size = new Size(500, 300);
		base.StartPosition = FormStartPosition.CenterScreen;
		base.FormBorderStyle = FormBorderStyle.None;
		BackColor = Color.FromArgb(240, 240, 245);
		base.TopMost = true;
		base.ShowInTaskbar = false;
		mainPanel = new Panel
		{
			Size = new Size(480, 280),
			Location = new Point(10, 10),
			BackColor = Color.White
		};
		base.Controls.Add(mainPanel);
		iconBox = new PictureBox
		{
			Size = new Size(64, 64),
			Location = new Point(218, 30),
			SizeMode = PictureBoxSizeMode.CenterImage
		};
		Bitmap image = new Bitmap(64, 64);
		using (Graphics graphics = Graphics.FromImage(image))
		{
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(220, 53, 69)))
			{
				graphics.FillEllipse(brush, 2, 2, 60, 60);
			}
			using Pen pen = new Pen(Color.White, 4f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			graphics.DrawLine(pen, 20, 20, 44, 44);
			graphics.DrawLine(pen, 44, 20, 20, 44);
		}
		iconBox.Image = image;
		mainPanel.Controls.Add(iconBox);
		titleLabel = new Label
		{
			Text = "Licença Expirada",
			Font = new Font("Segoe UI", 18f, FontStyle.Bold),
			ForeColor = Color.FromArgb(33, 37, 41),
			AutoSize = false,
			TextAlign = ContentAlignment.MiddleCenter,
			Size = new Size(460, 40),
			Location = new Point(10, 110)
		};
		mainPanel.Controls.Add(titleLabel);
		messageLabel = new Label
		{
			Text = "Sua licença expirou ou está inválida.\n\nO programa será reiniciado para renovação.",
			Font = new Font("Segoe UI", 11f),
			ForeColor = Color.FromArgb(108, 117, 125),
			AutoSize = false,
			TextAlign = ContentAlignment.MiddleCenter,
			Size = new Size(460, 60),
			Location = new Point(10, 155)
		};
		mainPanel.Controls.Add(messageLabel);
		closeButton = new Button
		{
			Text = "Reiniciar Agora",
			Font = new Font("Segoe UI", 10f, FontStyle.Bold),
			Size = new Size(160, 40),
			Location = new Point(160, 225),
			FlatStyle = FlatStyle.Flat,
			BackColor = Color.FromArgb(220, 53, 69),
			ForeColor = Color.White,
			Cursor = Cursors.Hand
		};
		closeButton.FlatAppearance.BorderSize = 0;
		closeButton.Click += delegate
		{
			Close();
		};
		closeButton.MouseEnter += delegate
		{
			closeButton.BackColor = Color.FromArgb(200, 35, 51);
		};
		closeButton.MouseLeave += delegate
		{
			closeButton.BackColor = Color.FromArgb(220, 53, 69);
		};
		mainPanel.Controls.Add(closeButton);
	}

	private void SetupSecurityFeatures()
	{
		base.KeyPreview = true;
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Alt && e.KeyCode == Keys.F4)
			{
				e.Handled = true;
			}
		};
		base.FormClosing += delegate(object s, FormClosingEventArgs e)
		{
			if (e.CloseReason == CloseReason.UserClosing && !closeButton.Focused && e.CloseReason != CloseReason.TaskManagerClosing && e.CloseReason != CloseReason.WindowsShutDown)
			{
				e.Cancel = true;
			}
		};
		base.Shown += delegate
		{
			Activate();
			Focus();
			closeButton.Focus();
		};
	}

	private void SetupModernStyle()
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = 15;
		Rectangle rectangle = new Rectangle(0, 0, mainPanel.Width, mainPanel.Height);
		graphicsPath.AddArc(rectangle.X, rectangle.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(rectangle.Right - num, rectangle.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(rectangle.Right - num, rectangle.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(rectangle.X, rectangle.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		mainPanel.Region = new Region(graphicsPath);
		GraphicsPath graphicsPath2 = new GraphicsPath();
		int num2 = 8;
		Rectangle rectangle2 = new Rectangle(0, 0, closeButton.Width, closeButton.Height);
		graphicsPath2.AddArc(rectangle2.X, rectangle2.Y, num2, num2, 180f, 90f);
		graphicsPath2.AddArc(rectangle2.Right - num2, rectangle2.Y, num2, num2, 270f, 90f);
		graphicsPath2.AddArc(rectangle2.Right - num2, rectangle2.Bottom - num2, num2, num2, 0f, 90f);
		graphicsPath2.AddArc(rectangle2.X, rectangle2.Bottom - num2, num2, num2, 90f, 90f);
		graphicsPath2.CloseFigure();
		closeButton.Region = new Region(graphicsPath2);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddRectangle(new Rectangle(10, 10, 480, 280));
		using PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
		pathGradientBrush.CenterColor = Color.FromArgb(50, 0, 0, 0);
		pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, 0, 0, 0) };
		e.Graphics.FillPath(pathGradientBrush, graphicsPath);
	}
}
