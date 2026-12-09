using System;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class About : MyMaterialPopOp
{
	private GeneralSettings generalSettings;

	private IContainer components;

	private MaterialCard materialCard1;

	private Label lblSoftwarename;

	private Label materialLabel2;

	private Label materialLabel1;

	private Label materialLabel3;

	private Label materialLabel4;

	private Label materialLabel5;

	private Label materialLabel6;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	private PictureBox pictureBox1;

	public About(GeneralSettings _generalSettings)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		generalSettings = _generalSettings;
		CustomFormConfig customFormConfig = CustomFormConfig.LoadConfig();
		lblSoftwarename.Text = (string.IsNullOrWhiteSpace(customFormConfig?.AppName) ? DefaultAppName : customFormConfig.AppName.Trim());
		materialLabel2.Text = GetAppVersion();
		materialButton2.Text = Strings.DeActivateLicence;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		MaterialDialog materialDialog = new MaterialDialog(this, Strings.Delete, Strings.AreyouSure, Strings.Yes, ShowCancelButton: true, Strings.Cancel);
		DialogResult dialogResult = materialDialog.ShowDialog(this);
		if (dialogResult == DialogResult.OK)
		{
			Hide();
		}
	}

	private void About_Load(object sender, EventArgs e)
	{
		initLanguages();
	}

	private void initLanguages()
	{
		CustomFormConfig customFormConfig = CustomFormConfig.LoadConfig();
		string text = (string.IsNullOrWhiteSpace(customFormConfig?.AppName) ? DefaultAppName : customFormConfig.AppName.Trim());
		Text = (string.IsNullOrEmpty(Strings.AboutLicence) ? "Sobre a licença" : (Strings.AboutLicence + " - " + text));
		materialLabel1.Text = Strings.Version;
		materialLabel3.Text = Strings.LicenceInformation;
		materialLabel4.Text = Strings.Activated;
		materialLabel6.Text = Strings.LicenceExpiresOn;
		materialButton1.Text = Strings.OK;
	}

	private const string DefaultAppName = "Yajes Plus";

	private static string GetAppVersion()
	{
		return typeof(About).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? Application.ProductVersion;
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(About));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialLabel6 = new System.Windows.Forms.Label();
		this.materialLabel5 = new System.Windows.Forms.Label();
		this.materialLabel4 = new System.Windows.Forms.Label();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.lblSoftwarename = new System.Windows.Forms.Label();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.pictureBox1);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialLabel6);
		this.materialCard1.Controls.Add(this.materialLabel5);
		this.materialCard1.Controls.Add(this.materialLabel4);
		this.materialCard1.Controls.Add(this.materialLabel3);
		this.materialCard1.Controls.Add(this.materialLabel2);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.lblSoftwarename);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(13, 84);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.Size = new System.Drawing.Size(370, 308);
		this.materialCard1.TabIndex = 0;
		this.pictureBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.pictureBox1.Image = HelloWhats.Properties.Resources.icons8_certificate_96px;
		this.pictureBox1.Location = new System.Drawing.Point(331, 15);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(30, 32);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 9;
		this.pictureBox1.TabStop = false;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.Enabled = false;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_delete_document_24px;
		this.materialButton2.Location = new System.Drawing.Point(16, 263);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(214, 29);
		this.materialButton2.TabIndex = 8;
		this.materialButton2.Text = "De-Activate Licence";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Visible = false;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_thumbs_up_24px;
		this.materialButton1.Location = new System.Drawing.Point(256, 257);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(100, 36);
		this.materialButton1.TabIndex = 7;
		this.materialButton1.Text = "Ok";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialLabel6.AutoSize = true;
		this.materialLabel6.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel6.ForeColor = System.Drawing.Color.FromArgb(64, 0, 0);
		this.materialLabel6.Location = new System.Drawing.Point(14, 169);
		this.materialLabel6.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel6.Name = "materialLabel6";
		this.materialLabel6.Size = new System.Drawing.Size(130, 17);
		this.materialLabel6.TabIndex = 6;
		this.materialLabel6.Text = "Licence Expires On";
		this.materialLabel6.Visible = false;
		this.materialLabel5.AutoSize = true;
		this.materialLabel5.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel5.ForeColor = System.Drawing.Color.Black;
		this.materialLabel5.Location = new System.Drawing.Point(16, 194);
		this.materialLabel5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(63, 17);
		this.materialLabel5.TabIndex = 5;
		this.materialLabel5.Text = "Ends On";
		this.materialLabel5.Visible = false;
		this.materialLabel4.AutoSize = true;
		this.materialLabel4.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel4.ForeColor = System.Drawing.Color.FromArgb(0, 192, 0);
		this.materialLabel4.Location = new System.Drawing.Point(16, 112);
		this.materialLabel4.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(70, 17);
		this.materialLabel4.TabIndex = 4;
		this.materialLabel4.Text = "Activated ";
		this.materialLabel3.AutoSize = true;
		this.materialLabel3.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel3.Location = new System.Drawing.Point(16, 86);
		this.materialLabel3.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(131, 17);
		this.materialLabel3.TabIndex = 3;
		this.materialLabel3.Text = "Licence Information";
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(117, 41);
		this.materialLabel2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(16, 17);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "0";
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(16, 41);
		this.materialLabel1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(56, 17);
		this.materialLabel1.TabIndex = 1;
		this.materialLabel1.Text = "Version";
		this.lblSoftwarename.AutoSize = true;
		this.lblSoftwarename.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.lblSoftwarename.Location = new System.Drawing.Point(14, 15);
		this.lblSoftwarename.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblSoftwarename.Name = "lblSoftwarename";
		this.lblSoftwarename.Size = new System.Drawing.Size(75, 17);
		this.lblSoftwarename.TabIndex = 0;
		this.lblSoftwarename.Text = "Yajes Plus";
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(395, 413);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "About";
		base.Padding = new System.Windows.Forms.Padding(2, 52, 2, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "About";
		base.Load += new System.EventHandler(About_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		base.ResumeLayout(false);
	}
}
