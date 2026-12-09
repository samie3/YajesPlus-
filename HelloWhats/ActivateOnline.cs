using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Model;
using HelloWhats.AutoReply;
using HelloWhats.Forms;

namespace HelloWhats;

public class ActivateOnline : MyMaterialPopOp
{
	private LicenseControl Lcontrol = new LicenseControl();

	private MaterialSkinManager materialSkinManager;

	public bool Verify;

	public Dictionary<object, object> reply;

	private FrmSplash frmsplash;

	private const int MaxChars = 4;

	private const string ConfirmText = "Confirm";

	private bool busy;

	private IContainer components;

	private MaterialButton bntConfirmar;

	private MaterialTextBox2 txtLicenseKey;

	private Label label2;

	private MaterialCard materialCard1;

	private Label label5;

	private Label label4;

	private Label label3;

	private TextBox textBox4;

	private TextBox textBox3;

	private TextBox textBox2;

	private TextBox textBox1;

	private Label label6;

	private Label lblStatus;

	private MaterialButton materialButton1;

	public ActivateOnline(FrmSplash _frmSplash)
	{
		frmsplash = _frmSplash;
		InitializeComponent();
		materialSkinManager = Utils.SetColorScheme(materialSkinManager, this, ColorSchemeenum.Green);
		SetLanguage();
		textBox1.TextChanged += TextBox_TextChanged;
		textBox2.TextChanged += TextBox_TextChanged;
		textBox3.TextChanged += TextBox_TextChanged;
		textBox4.TextChanged += TextBox_TextChanged;
	}

	private void SetLanguage()
	{
		Text = "Activate";
		label2.Text = "Enter your license key:";
		label6.Text = "Paste the whole key into the first box.";
		bntConfirmar.Text = ConfirmText;
		materialButton1.Text = "Clear";
	}

	private void TextBox_TextChanged(object sender, EventArgs e)
	{
		TextBox textBox = sender as TextBox;
		textBox1.TextChanged -= TextBox_TextChanged;
		textBox2.TextChanged -= TextBox_TextChanged;
		textBox3.TextChanged -= TextBox_TextChanged;
		textBox4.TextChanged -= TextBox_TextChanged;
		try
		{
			if (textBox.Text.Length > 4)
			{
				textBox.Text = string.Concat(textBox.Text.Where(char.IsLetterOrDigit));
				string text = textBox.Text.Substring(4);
				string text2 = string.Concat(textBox.Text.Substring(0, 4).Where(char.IsLetterOrDigit));
				textBox.Text = text2;
				TextBox nextTextBox = GetNextTextBox(textBox);
				while (!string.IsNullOrEmpty(text) && nextTextBox != null)
				{
					nextTextBox.Text = GetNextTextBoxText(text, nextTextBox);
					text = text.Substring(Math.Min(4, text.Length));
					nextTextBox = GetNextTextBox(nextTextBox);
				}
			}
		}
		finally
		{
			textBox1.TextChanged += TextBox_TextChanged;
			textBox2.TextChanged += TextBox_TextChanged;
			textBox3.TextChanged += TextBox_TextChanged;
			textBox4.TextChanged += TextBox_TextChanged;
		}
	}

	private TextBox GetNextTextBox(TextBox currentTextBox)
	{
		return currentTextBox.Name switch
		{
			"textBox1" => textBox2, 
			"textBox2" => textBox3, 
			"textBox3" => textBox4, 
			_ => null, 
		};
	}

	private string GetNextTextBoxText(string overflowText, TextBox nextTextBox)
	{
		int i;
		for (i = 0; i < overflowText.Length && !char.IsLetterOrDigit(overflowText[i]); i++)
		{
		}
		if (i < overflowText.Length)
		{
			return overflowText.Substring(i, Math.Min(4, overflowText.Length - i)) + nextTextBox.Text;
		}
		return nextTextBox.Text;
	}

	private async void materialButton1_Click_1(object sender, EventArgs e)
	{
		if (busy)
		{
			return;
		}
		busy = true;
		bntConfirmar.Enabled = false;
		bntConfirmar.Text = "...";
		lblStatus.Visible = false;
		string licenseKey = textBox1.Text + "-" + textBox2.Text + "-" + textBox3.Text + "-" + textBox4.Text;
		try
		{
			reply = await Task.Run(() => LicenseControl.CheckLicense(licenseKey));
		}
		catch
		{
			reply = null;
		}
		if (LicenseGate.IsValid(reply))
		{
			frmsplash.CompletadoSucc = true;
			DialogResult = DialogResult.OK;
			return;
		}
		busy = false;
		ShowActivationError(LicenseControl.LastError);
	}

	private void ShowActivationError(string error)
	{
		bool serverDown = error == "server_unreachable" || error == "server_no_reply";
		bool serverRejected = error == "server_rejected";
		bool serverError = error == "server_error";
		lblStatus.Text = serverDown
			? "The license server is not responding. Please try again later or contact support."
			: serverRejected
				? "The license server rejected this app's connection. Contact support."
				: serverError
					? "The license server returned an error. Please try again later."
					: "This license key is not valid. Check the key and try again.";
		lblStatus.Visible = true;
		bntConfirmar.Text = ConfirmText;
		bntConfirmar.Enabled = true;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		textBox1.Text = null;
		textBox2.Text = null;
		textBox3.Text = null;
		textBox4.Text = null;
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ActivateOnline));
		this.bntConfirmar = new MaterialSkin.Controls.MaterialButton();
		this.txtLicenseKey = new MaterialSkin.Controls.MaterialTextBox2();
		this.label2 = new System.Windows.Forms.Label();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.label6 = new System.Windows.Forms.Label();
		this.textBox4 = new System.Windows.Forms.TextBox();
		this.textBox3 = new System.Windows.Forms.TextBox();
		this.textBox2 = new System.Windows.Forms.TextBox();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.label5 = new System.Windows.Forms.Label();
		this.label4 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.lblStatus = new System.Windows.Forms.Label();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.bntConfirmar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.bntConfirmar.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.bntConfirmar.Depth = 0;
		this.bntConfirmar.HighEmphasis = true;
		this.bntConfirmar.Icon = null;
		this.bntConfirmar.Location = new System.Drawing.Point(173, 183);
		this.bntConfirmar.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.bntConfirmar.MouseState = MaterialSkin.MouseState.HOVER;
		this.bntConfirmar.Name = "bntConfirmar";
		this.bntConfirmar.NoAccentTextColor = System.Drawing.Color.Empty;
		this.bntConfirmar.Size = new System.Drawing.Size(105, 36);
		this.bntConfirmar.TabIndex = 0;
		this.bntConfirmar.Text = "Confirm";
		this.bntConfirmar.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.bntConfirmar.UseAccentColor = true;
		this.bntConfirmar.UseVisualStyleBackColor = true;
		this.bntConfirmar.Click += new System.EventHandler(materialButton1_Click_1);
		this.txtLicenseKey.AnimateReadOnly = false;
		this.txtLicenseKey.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtLicenseKey.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtLicenseKey.Depth = 0;
		this.txtLicenseKey.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.txtLicenseKey.HideSelection = true;
		this.txtLicenseKey.LeadingIcon = null;
		this.txtLicenseKey.Location = new System.Drawing.Point(17, 207);
		this.txtLicenseKey.MaxLength = 32767;
		this.txtLicenseKey.MouseState = MaterialSkin.MouseState.OUT;
		this.txtLicenseKey.Name = "txtLicenseKey";
		this.txtLicenseKey.PasswordChar = '\0';
		this.txtLicenseKey.PrefixSuffixText = null;
		this.txtLicenseKey.ReadOnly = false;
		this.txtLicenseKey.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtLicenseKey.SelectedText = "";
		this.txtLicenseKey.SelectionLength = 0;
		this.txtLicenseKey.SelectionStart = 0;
		this.txtLicenseKey.ShortcutsEnabled = true;
		this.txtLicenseKey.Size = new System.Drawing.Size(48, 48);
		this.txtLicenseKey.TabIndex = 9;
		this.txtLicenseKey.TabStop = false;
		this.txtLicenseKey.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtLicenseKey.TrailingIcon = null;
		this.txtLicenseKey.UseSystemPasswordChar = false;
		this.txtLicenseKey.Visible = false;
		this.label2.AutoSize = true;
		this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 12f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label2.Location = new System.Drawing.Point(139, 73);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(138, 20);
		this.label2.TabIndex = 11;
		this.label2.Text = "Enter your license key:";
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.label6);
		this.materialCard1.Controls.Add(this.textBox4);
		this.materialCard1.Controls.Add(this.textBox3);
		this.materialCard1.Controls.Add(this.textBox2);
		this.materialCard1.Controls.Add(this.textBox1);
		this.materialCard1.Controls.Add(this.label5);
		this.materialCard1.Controls.Add(this.label4);
		this.materialCard1.Controls.Add(this.label3);
		this.materialCard1.Controls.Add(this.label2);
		this.materialCard1.Controls.Add(this.bntConfirmar);
		this.materialCard1.Controls.Add(this.txtLicenseKey);
		this.materialCard1.Controls.Add(this.lblStatus);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(4, 66);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(457, 272);
		this.materialCard1.TabIndex = 12;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = null;
		this.materialButton1.Location = new System.Drawing.Point(371, 232);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(68, 23);
		this.materialButton1.TabIndex = 24;
		this.materialButton1.Text = "Clear";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.label6.AutoSize = true;
		this.label6.Location = new System.Drawing.Point(168, 164);
		this.label6.Name = "label6";
		this.label6.Size = new System.Drawing.Size(110, 13);
		this.label6.TabIndex = 23;
		this.label6.Text = "Paste the whole key into the first box.";
		this.textBox4.Location = new System.Drawing.Point(320, 130);
		this.textBox4.Name = "textBox4";
		this.textBox4.Size = new System.Drawing.Size(55, 20);
		this.textBox4.TabIndex = 22;
		this.textBox3.Location = new System.Drawing.Point(237, 130);
		this.textBox3.Name = "textBox3";
		this.textBox3.Size = new System.Drawing.Size(55, 20);
		this.textBox3.TabIndex = 21;
		this.textBox2.Location = new System.Drawing.Point(158, 131);
		this.textBox2.Name = "textBox2";
		this.textBox2.Size = new System.Drawing.Size(55, 20);
		this.textBox2.TabIndex = 20;
		this.textBox1.Location = new System.Drawing.Point(78, 132);
		this.textBox1.Name = "textBox1";
		this.textBox1.Size = new System.Drawing.Size(55, 20);
		this.textBox1.TabIndex = 19;
		this.label5.AutoSize = true;
		this.label5.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label5.Location = new System.Drawing.Point(298, 127);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(16, 24);
		this.label5.TabIndex = 18;
		this.label5.Text = "-";
		this.label4.AutoSize = true;
		this.label4.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label4.Location = new System.Drawing.Point(219, 127);
		this.label4.Name = "label4";
		this.label4.Size = new System.Drawing.Size(16, 24);
		this.label4.TabIndex = 17;
		this.label4.Text = "-";
		this.label3.AutoSize = true;
		this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label3.Location = new System.Drawing.Point(139, 127);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(16, 24);
		this.label3.TabIndex = 16;
		this.label3.Text = "-";
		this.lblStatus.AutoSize = true;
		this.lblStatus.ForeColor = System.Drawing.Color.FromArgb(176, 0, 32);
		this.lblStatus.Location = new System.Drawing.Point(17, 226);
		this.lblStatus.MaximumSize = new System.Drawing.Size(340, 0);
		this.lblStatus.Name = "lblStatus";
		this.lblStatus.TabIndex = 25;
		this.lblStatus.Text = "";
		this.lblStatus.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(466, 342);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(2);
		base.Name = "ActivateOnline";
		base.Padding = new System.Windows.Forms.Padding(2, 52, 2, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Activate";
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
