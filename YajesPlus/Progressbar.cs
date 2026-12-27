using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus.AutoReply;
using YajesPlus.UI;

namespace YajesPlus;

public class Progressbar : MyMaterialPopOp
{
	private IContainer components = null;

	private ProgressBar progressBar1;

	private bool showingBusy;

	public MaterialLabel materialLabel1;

	public Progressbar()
	{
		InitializeComponent();
	}

	private void Progressbar_Load(object sender, EventArgs e)
	{
		base.Icon = Strings.AppIcon;
		initLanguages();
		progressBar1.Show();
		progressBar1.Style = ProgressBarStyle.Marquee;
		progressBar1.MarqueeAnimationSpeed = 30;
	}

	private void initLanguages()
	{
		Text = Strings.Loading;
		materialLabel1.Text = Strings.PleaseWait;
	}

	protected override void SetVisibleCore(bool value)
	{
		if (value && !DesignMode && ActivityBar.ShowBusy(materialLabel1 != null ? materialLabel1.Text : null))
		{
			showingBusy = true;
			ShowInTaskbar = false;
			StartPosition = FormStartPosition.Manual;
			Opacity = 0.0;
			Size = new Size(1, 1);
			Location = new Point(-32000, -32000);
			base.SetVisibleCore(true);
			return;
		}
		if (!value && showingBusy)
		{
			showingBusy = false;
			ActivityBar.HideBusy();
		}
		base.SetVisibleCore(value);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			if (showingBusy)
			{
				showingBusy = false;
				ActivityBar.HideBusy();
			}
			if (components != null)
			{
				components.Dispose();
			}
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
		base.SuspendLayout();
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(24, 58);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(0);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(372, 14);
		this.progressBar1.TabIndex = 5;
		this.progressBar1.Visible = false;
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Depth = 0;
		this.materialLabel1.Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
		this.materialLabel1.ForeColor = System.Drawing.Color.FromArgb(27, 36, 64);
		this.materialLabel1.Location = new System.Drawing.Point(24, 22);
		this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(84, 19);
		this.materialLabel1.TabIndex = 6;
		this.materialLabel1.Text = "Please Wait";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(420, 100);
		base.ControlBox = false;
		base.FormStyle = MaterialForm.FormStyles.StatusAndActionBar_None;
		base.Controls.Add(this.materialLabel1);
		base.Controls.Add(this.progressBar1);
		base.Name = "Progressbar";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Loading";
		base.Load += new System.EventHandler(Progressbar_Load);
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
