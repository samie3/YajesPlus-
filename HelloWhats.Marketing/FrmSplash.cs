using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;

namespace HelloWhats.Marketing;

internal class FrmSplash
{
	private IContainer components;

	private MaterialLabel materialLabel1;

	private PictureBox pictureBox1;

	private PictureBox pictureBox2;

	private void InitializeComponent()
	{
		ComponentResourceManager componentResourceManager = new ComponentResourceManager(typeof(FrmSplash));
		materialLabel1 = new MaterialLabel();
		pictureBox1 = new PictureBox();
		pictureBox2 = new PictureBox();
		((ISupportInitialize)pictureBox1).BeginInit();
		((ISupportInitialize)pictureBox2).BeginInit();
		materialLabel1.Depth = 0;
		materialLabel1.Font = new Font("Roboto", 14f, FontStyle.Regular, GraphicsUnit.Pixel);
		materialLabel1.Location = new Point(6, 97);
		materialLabel1.MouseState = MouseState.HOVER;
		materialLabel1.Name = "materialLabel1";
		materialLabel1.Size = new Size(450, 58);
		materialLabel1.TabIndex = 0;
		materialLabel1.Text = "WhatsAppMarketing";
		materialLabel1.TextAlign = ContentAlignment.MiddleCenter;
		pictureBox1.Location = new Point(188, 10);
		pictureBox1.Name = "pictureBox1";
		pictureBox1.Size = new Size(80, 80);
		pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
		pictureBox1.TabIndex = 1;
		pictureBox1.TabStop = false;
		pictureBox2.Location = new Point(206, 171);
		pictureBox2.Name = "pictureBox2";
		pictureBox2.Size = new Size(40, 40);
		pictureBox2.SizeMode = PictureBoxSizeMode.StretchImage;
		pictureBox2.TabIndex = 3;
		pictureBox2.TabStop = false;
	}
}
