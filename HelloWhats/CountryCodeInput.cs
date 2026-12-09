using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class CountryCodeInput : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private NumberFilter numberFilter;

	private IContainer components;

	private MaterialMaskedTextBox materialMaskedTextBox1;

	private MaterialButton materialButton1;

	public CountryCodeInput(WaSenderForm _WaSenderForm)
	{
		waSenderForm = _WaSenderForm;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
	}

	public CountryCodeInput(NumberFilter _numberFilter)
	{
		numberFilter = _numberFilter;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
	}

	private void init()
	{
		Text = Strings.EnterCountryCode;
		materialButton1.Text = Strings.OK;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		try
		{
			if (waSenderForm != null)
			{
				int num = Convert.ToInt32(materialMaskedTextBox1.Text);
				waSenderForm.CountryCOdeAdded(materialMaskedTextBox1.Text);
				Close();
			}
			if (numberFilter != null)
			{
				int num2 = Convert.ToInt32(materialMaskedTextBox1.Text);
				numberFilter.CountryCOdeAdded(materialMaskedTextBox1.Text);
				Close();
			}
		}
		catch (Exception)
		{
		}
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(CountryCodeInput));
		this.materialMaskedTextBox1 = new MaterialSkin.Controls.MaterialMaskedTextBox();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		base.SuspendLayout();
		this.materialMaskedTextBox1.AllowPromptAsInput = true;
		this.materialMaskedTextBox1.AnimateReadOnly = false;
		this.materialMaskedTextBox1.AsciiOnly = false;
		this.materialMaskedTextBox1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialMaskedTextBox1.BeepOnError = false;
		this.materialMaskedTextBox1.CutCopyMaskFormat = System.Windows.Forms.MaskFormat.IncludeLiterals;
		this.materialMaskedTextBox1.Depth = 0;
		this.materialMaskedTextBox1.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialMaskedTextBox1.HidePromptOnLeave = false;
		this.materialMaskedTextBox1.HideSelection = true;
		this.materialMaskedTextBox1.InsertKeyMode = System.Windows.Forms.InsertKeyMode.Default;
		this.materialMaskedTextBox1.LeadingIcon = null;
		this.materialMaskedTextBox1.Location = new System.Drawing.Point(21, 89);
		this.materialMaskedTextBox1.Mask = "";
		this.materialMaskedTextBox1.MaxLength = 32767;
		this.materialMaskedTextBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialMaskedTextBox1.Name = "materialMaskedTextBox1";
		this.materialMaskedTextBox1.PasswordChar = '\0';
		this.materialMaskedTextBox1.PrefixSuffixText = null;
		this.materialMaskedTextBox1.PromptChar = '_';
		this.materialMaskedTextBox1.ReadOnly = false;
		this.materialMaskedTextBox1.RejectInputOnFirstFailure = false;
		this.materialMaskedTextBox1.ResetOnPrompt = true;
		this.materialMaskedTextBox1.ResetOnSpace = true;
		this.materialMaskedTextBox1.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialMaskedTextBox1.SelectedText = "";
		this.materialMaskedTextBox1.SelectionLength = 0;
		this.materialMaskedTextBox1.SelectionStart = 0;
		this.materialMaskedTextBox1.ShortcutsEnabled = true;
		this.materialMaskedTextBox1.Size = new System.Drawing.Size(265, 48);
		this.materialMaskedTextBox1.SkipLiterals = true;
		this.materialMaskedTextBox1.TabIndex = 0;
		this.materialMaskedTextBox1.TabStop = false;
		this.materialMaskedTextBox1.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialMaskedTextBox1.TextMaskFormat = System.Windows.Forms.MaskFormat.IncludeLiterals;
		this.materialMaskedTextBox1.TrailingIcon = null;
		this.materialMaskedTextBox1.UseSystemPasswordChar = false;
		this.materialMaskedTextBox1.ValidatingType = null;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = null;
		this.materialButton1.Location = new System.Drawing.Point(352, 93);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(64, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "OK";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(549, 184);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialMaskedTextBox1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "CountryCodeInput";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "CountryCodeInput";
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
