using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using KeySecurity;
using MaterialSkin;
using MaterialSkin.Controls;
using Newtonsoft.Json;
using Security;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class Activate : MyMaterialPopOp
{
	private Logger logger;

	private WaSenderForm waSenderForm;

	private IContainer components;

	private MaterialCard materialCard1;

	private Label lblActivationCode;

	private MaterialTextBox2 txtActivationCode;

	private Label label1;

	private MaterialButton btnActivate;

	private MaterialButton materialButton1;

	private TextBox txtKey;

	private Label label2;

	private Label label3;

	public Activate(WaSenderForm _waSenderForm)
	{
		waSenderForm = _waSenderForm;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		logger = new Logger("Activator");
	}

	private void Activate_Load(object sender, EventArgs e)
	{
		init();
	}

	private void init()
	{
		CustomFormConfig customFormConfig = CustomFormConfig.LoadConfig();
		string text = (string.IsNullOrWhiteSpace(customFormConfig?.AppName) ? Strings.AppName : customFormConfig.AppName.Trim());
		FormStyle = MaterialForm.FormStyles.StatusAndActionBar_None;
		Strings.ApplyRTL(this);
		Text = "Activate " + text + " " + Strings.SoftwareVersion;
		ClientSize = new Size(622, 470);
		materialCard1.Location = new Point(17, 16);
		materialCard1.Size = new Size(588, 437);
		lblActivationCode.Text = Strings.IsRTL() ? "رمز الجهاز:" : "Your device code:";
		label1.Text = Strings.IsRTL() ? "الصق مفتاح التنشيط أدناه:" : "Paste your activation key below:";
		btnActivate.Text = Strings.IsRTL() ? "تنشيط الآن" : "Activate Now";
		label2.Text = Strings.IsRTL() ? "نسخ" : "Copy";
		label3.Text = Strings.IsRTL() ? "لصق" : "Paste";
		materialButton1.Text = Strings.IsRTL() ? "خروج" : "Exit";
		AcceptButton = btnActivate;
		CancelButton = materialButton1;
		txtKey.KeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Enter && !e.Shift)
			{
				e.SuppressKeyPress = true;
				btnActivate.PerformClick();
			}
		};
		try
		{
			logger.WriteLog("FingerPrint_Value=" + FingerPrint.Value());
			txtActivationCode.Text = FingerPrint.Value();
		}
		catch (Exception)
		{
			txtActivationCode.Text = "C4E8-DA5B-1FD4-128D-6CAB-1BA1-55CC-EB5D";
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		logger.Complete();
		Environment.Exit(1);
	}

	private void btnActivate_Click(object sender, EventArgs e)
	{
		try
		{
			string text = Config.Base64Decode(txtKey.Text);
		}
		catch (Exception)
		{
			Utils.showError("The activation key is not in a valid format.");
			return;
		}
		try
		{
			ActivationModel activationModel = global::KeySecurity.KeySecurity.VerifyActivationCode(txtKey.Text);
			if (Strings.PurchaseCode != "" && activationModel.purchasecode != Strings.PurchaseCode && !global::KeySecurity.KeySecurity.matchPurchaseCode(Strings.PurchaseCode, activationModel.purchasecode))
			{
				MaterialSnackBar materialSnackBar = new MaterialSnackBar("This activation key belongs to a different purchase code.", "OK", UseAccentColor: true);
				materialSnackBar.Show(this);
				return;
			}
			string text2 = Config.Base64Decode(activationModel.ActivationCode);
			if (txtActivationCode.Text == text2)
			{
				if (LicenseGate.IsExpired(activationModel.EndDate, DateTime.Now))
				{
					MaterialSnackBar materialSnackBar2 = new MaterialSnackBar("This activation key has expired.", "OK", UseAccentColor: true);
					materialSnackBar2.Show(this);
					return;
				}
				MaterialSnackBar materialSnackBar3 = new MaterialSnackBar("Activation successful.", "OK", UseAccentColor: true);
				materialSnackBar3.Show(this);
				string text3 = JsonConvert.SerializeObject(activationModel);
				Hide();
				waSenderForm.Show();
				logger.Complete();
			}
			else
			{
				MaterialSnackBar materialSnackBar4 = new MaterialSnackBar("Invalid activation key.", "OK", UseAccentColor: true);
				materialSnackBar4.Show(this);
			}
		}
		catch (Exception ex2)
		{
			Utils.LogError("Activate", ex2);
			MaterialSnackBar errorBar = new MaterialSnackBar(Strings.IsRTL() ? "تعذر إكمال التنشيط. يرجى المحاولة مرة أخرى." : "Activation could not be completed. Please try again.", "OK", UseAccentColor: true);
			errorBar.Show(this);
		}
	}

	private void Activate_FormClosed(object sender, FormClosedEventArgs e)
	{
		Environment.Exit(1);
		logger.Complete();
	}

	private void label2_Click(object sender, EventArgs e)
	{
		Clipboard.SetText(txtActivationCode.Text);
	}

	private void label3_Click(object sender, EventArgs e)
	{
		txtKey.Text = Clipboard.GetText();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Activate));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.label3 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.txtKey = new System.Windows.Forms.TextBox();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.btnActivate = new MaterialSkin.Controls.MaterialButton();
		this.label1 = new System.Windows.Forms.Label();
		this.txtActivationCode = new MaterialSkin.Controls.MaterialTextBox2();
		this.lblActivationCode = new System.Windows.Forms.Label();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.label3);
		this.materialCard1.Controls.Add(this.label2);
		this.materialCard1.Controls.Add(this.txtKey);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.btnActivate);
		this.materialCard1.Controls.Add(this.label1);
		this.materialCard1.Controls.Add(this.txtActivationCode);
		this.materialCard1.Controls.Add(this.lblActivationCode);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 106);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(588, 429);
		this.materialCard1.TabIndex = 0;
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label3.AutoSize = true;
		this.label3.Cursor = System.Windows.Forms.Cursors.Hand;
		this.label3.ForeColor = System.Drawing.Color.Blue;
		this.label3.Location = new System.Drawing.Point(519, 173);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(44, 17);
		this.label3.TabIndex = 8;
		this.label3.Text = "Paste";
		this.label3.Click += new System.EventHandler(label3_Click);
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label2.AutoSize = true;
		this.label2.Cursor = System.Windows.Forms.Cursors.Hand;
		this.label2.ForeColor = System.Drawing.Color.Blue;
		this.label2.Location = new System.Drawing.Point(531, 14);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(40, 17);
		this.label2.TabIndex = 7;
		this.label2.Text = "Copy";
		this.label2.Click += new System.EventHandler(label2_Click);
		this.txtKey.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtKey.Location = new System.Drawing.Point(20, 205);
		this.txtKey.Multiline = true;
		this.txtKey.Name = "txtKey";
		this.txtKey.Size = new System.Drawing.Size(543, 135);
		this.txtKey.TabIndex = 6;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_exit_24px;
		this.materialButton1.Location = new System.Drawing.Point(20, 373);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(126, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Exit";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.btnActivate.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.btnActivate.AutoSize = false;
		this.btnActivate.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnActivate.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnActivate.Depth = 0;
		this.btnActivate.HighEmphasis = true;
		this.btnActivate.Icon = HelloWhats.Properties.Resources.icons8_natural_user_interface_2_24px;
		this.btnActivate.Location = new System.Drawing.Point(323, 373);
		this.btnActivate.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnActivate.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnActivate.Name = "btnActivate";
		this.btnActivate.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnActivate.Size = new System.Drawing.Size(240, 36);
		this.btnActivate.TabIndex = 4;
		this.btnActivate.Text = "Activate Now";
		this.btnActivate.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnActivate.UseAccentColor = false;
		this.btnActivate.UseVisualStyleBackColor = true;
		this.btnActivate.Click += new System.EventHandler(btnActivate_Click);
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(17, 173);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(234, 17);
		this.label1.TabIndex = 2;
		this.label1.Text = "Paste your activation key below:";
		this.txtActivationCode.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtActivationCode.AnimateReadOnly = false;
		this.txtActivationCode.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtActivationCode.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtActivationCode.Depth = 0;
		this.txtActivationCode.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.txtActivationCode.HideSelection = true;
		this.txtActivationCode.LeadingIcon = null;
		this.txtActivationCode.Location = new System.Drawing.Point(20, 43);
		this.txtActivationCode.MaxLength = 32767;
		this.txtActivationCode.MouseState = MaterialSkin.MouseState.OUT;
		this.txtActivationCode.Name = "txtActivationCode";
		this.txtActivationCode.PasswordChar = '\0';
		this.txtActivationCode.PrefixSuffixText = null;
		this.txtActivationCode.ReadOnly = true;
		this.txtActivationCode.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtActivationCode.SelectedText = "";
		this.txtActivationCode.SelectionLength = 0;
		this.txtActivationCode.SelectionStart = 0;
		this.txtActivationCode.ShortcutsEnabled = true;
		this.txtActivationCode.Size = new System.Drawing.Size(551, 48);
		this.txtActivationCode.TabIndex = 1;
		this.txtActivationCode.TabStop = false;
		this.txtActivationCode.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtActivationCode.TrailingIcon = null;
		this.txtActivationCode.UseSystemPasswordChar = false;
		this.lblActivationCode.AutoSize = true;
		this.lblActivationCode.Location = new System.Drawing.Point(17, 14);
		this.lblActivationCode.Name = "lblActivationCode";
		this.lblActivationCode.Size = new System.Drawing.Size(166, 17);
		this.lblActivationCode.TabIndex = 0;
		this.lblActivationCode.Text = "Your activation code:";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(622, 552);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "Activate";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Activate";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(Activate_FormClosed);
		base.Load += new System.EventHandler(Activate_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
