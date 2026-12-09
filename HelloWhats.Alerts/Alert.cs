using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;

namespace HelloWhats.Alerts;

public class Alert : Form
{
	public enum enumAction
	{
		wait,
		start,
		close
	}

	public enum enmType
	{
		Success,
		Warning,
		Error,
		Info
	}

	private enumAction action;

	private int x;

	private int y;

	private IContainer components;

	private Label lblMsg;

	private PictureBox pictureBox1;

	private Timer timeranimate;

	private MaterialButton btnClose;

	private ImageList imageList1;

	public Alert()
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
	}

	public void showAlert(string msg, enmType type)
	{
		base.Opacity = 0.0;
		base.StartPosition = FormStartPosition.Manual;
		for (int i = 1; i < 10; i++)
		{
			string name = "alert" + i;
			Alert alert = (Alert)Application.OpenForms[name];
			if (alert == null)
			{
				base.Name = name;
				x = Screen.PrimaryScreen.WorkingArea.Width - base.Width + 15;
				y = Screen.PrimaryScreen.WorkingArea.Height - base.Height * i - 5 * i;
				base.Location = new Point(x, y);
				break;
			}
		}
		x = Screen.PrimaryScreen.WorkingArea.Width - base.Width - 5;
		switch (type)
		{
		case enmType.Success:
			pictureBox1.Image = Resources.success;
			BackColor = Color.SeaGreen;
			break;
		case enmType.Error:
			pictureBox1.Image = Resources.error;
			BackColor = Color.DarkRed;
			break;
		case enmType.Info:
			pictureBox1.Image = Resources.icons8_info_48px;
			BackColor = Color.RoyalBlue;
			break;
		case enmType.Warning:
			pictureBox1.Image = Resources.warning;
			BackColor = Color.DarkOrange;
			break;
		}
		lblMsg.Text = msg;
		Show();
		action = enumAction.start;
		timeranimate.Interval = 1;
		timeranimate.Start();
	}

	private void timeranimate_Tick(object sender, EventArgs e)
	{
		switch (action)
		{
		case enumAction.wait:
			timeranimate.Interval = 5000;
			action = enumAction.close;
			break;
		case enumAction.start:
			timeranimate.Interval = 1;
			base.Opacity += 0.1;
			if (x < base.Location.X)
			{
				base.Left--;
			}
			else if (base.Opacity == 1.0)
			{
				action = enumAction.wait;
			}
			break;
		case enumAction.close:
			timeranimate.Interval = 1;
			base.Opacity -= 0.1;
			base.Left -= 3;
			if (base.Opacity == 0.0)
			{
				Close();
			}
			break;
		}
	}

	private void btnClose_Click_1(object sender, EventArgs e)
	{
		timeranimate.Interval = 1;
		action = enumAction.close;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		this.components = new System.ComponentModel.Container();
		this.lblMsg = new System.Windows.Forms.Label();
		this.timeranimate = new System.Windows.Forms.Timer(this.components);
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.btnClose = new MaterialSkin.Controls.MaterialButton();
		this.imageList1 = new System.Windows.Forms.ImageList(this.components);
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		base.SuspendLayout();
		this.lblMsg.AutoSize = true;
		this.lblMsg.ForeColor = System.Drawing.Color.White;
		this.lblMsg.Location = new System.Drawing.Point(67, 24);
		this.lblMsg.Name = "lblMsg";
		this.lblMsg.Size = new System.Drawing.Size(135, 23);
		this.lblMsg.TabIndex = 0;
		this.lblMsg.Text = "Message Text";
		this.timeranimate.Tick += new System.EventHandler(timeranimate_Tick);
		this.pictureBox1.Image = HelloWhats.Properties.Resources.icons8_info_48px;
		this.pictureBox1.Location = new System.Drawing.Point(12, 24);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(49, 50);
		this.pictureBox1.TabIndex = 2;
		this.pictureBox1.TabStop = false;
		this.btnClose.AutoSize = false;
		this.btnClose.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnClose.BackColor = System.Drawing.Color.Transparent;
		this.btnClose.BackgroundImage = HelloWhats.Properties.Resources.icons8_close_window_24px;
		this.btnClose.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnClose.Depth = 0;
		this.btnClose.HighEmphasis = true;
		this.btnClose.Icon = HelloWhats.Properties.Resources.icons8_close_window_24px;
		this.btnClose.Image = HelloWhats.Properties.Resources.icons8_close_window_24px;
		this.btnClose.Location = new System.Drawing.Point(384, 9);
		this.btnClose.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnClose.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnClose.Name = "btnClose";
		this.btnClose.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnClose.Size = new System.Drawing.Size(40, 36);
		this.btnClose.TabIndex = 4;
		this.btnClose.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
		this.btnClose.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnClose.UseAccentColor = false;
		this.btnClose.UseVisualStyleBackColor = false;
		this.btnClose.Click += new System.EventHandler(btnClose_Click_1);
		this.imageList1.ColorDepth = System.Windows.Forms.ColorDepth.Depth8Bit;
		this.imageList1.ImageSize = new System.Drawing.Size(16, 16);
		this.imageList1.TransparentColor = System.Drawing.Color.Transparent;
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		this.BackColor = System.Drawing.Color.CornflowerBlue;
		base.ClientSize = new System.Drawing.Size(441, 123);
		base.Controls.Add(this.btnClose);
		base.Controls.Add(this.pictureBox1);
		base.Controls.Add(this.lblMsg);
		this.Font = new System.Drawing.Font("Century Gothic", 10.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
		base.Name = "Alert";
		this.Text = "Info";
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
