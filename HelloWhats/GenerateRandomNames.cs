using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class GenerateRandomNames : MyMaterialPopOp
{
	private GoogleCSVGenerator googleCSVGenerator;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox23;

	private MaterialTextBox2 materialTextBox22;

	private MaterialTextBox2 materialTextBox21;

	private MaterialButton materialButton1;

	public GenerateRandomNames(GoogleCSVGenerator _googleCSVGenerator)
	{
		googleCSVGenerator = _googleCSVGenerator;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
	}

	private void GenerateRandomNames_Load(object sender, EventArgs e)
	{
		initLanguages();
	}

	private void initLanguages()
	{
		Text = Strings.GenrateRandomName;
		materialTextBox21.Hint = Strings.NamePrefix;
		materialTextBox22.Hint = Strings.Increment;
		materialTextBox23.Hint = Strings.NameSufix;
		materialButton1.Text = Strings.GenerateNow;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (materialTextBox21.Text != "" && materialTextBox22.Text != "")
		{
			try
			{
				int increment = Convert.ToInt32(materialTextBox22.Text);
				googleCSVGenerator.GenerateNames(materialTextBox21.Text, increment, materialTextBox23.Text);
				Hide();
			}
			catch (Exception)
			{
			}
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GenerateRandomNames));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox23 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox22 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialTextBox23);
		this.materialCard1.Controls.Add(this.materialTextBox22);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 96);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(528, 300);
		this.materialCard1.TabIndex = 0;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_refresh_24px;
		this.materialButton1.Location = new System.Drawing.Point(241, 233);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(270, 36);
		this.materialButton1.TabIndex = 3;
		this.materialButton1.Text = "Generate Now";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialTextBox23.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox23.AnimateReadOnly = false;
		this.materialTextBox23.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox23.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox23.Depth = 0;
		this.materialTextBox23.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox23.HideSelection = true;
		this.materialTextBox23.Hint = "Name Sufix";
		this.materialTextBox23.LeadingIcon = null;
		this.materialTextBox23.Location = new System.Drawing.Point(17, 144);
		this.materialTextBox23.MaxLength = 32767;
		this.materialTextBox23.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox23.Name = "materialTextBox23";
		this.materialTextBox23.PasswordChar = '\0';
		this.materialTextBox23.PrefixSuffixText = null;
		this.materialTextBox23.ReadOnly = false;
		this.materialTextBox23.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox23.SelectedText = "";
		this.materialTextBox23.SelectionLength = 0;
		this.materialTextBox23.SelectionStart = 0;
		this.materialTextBox23.ShortcutsEnabled = true;
		this.materialTextBox23.Size = new System.Drawing.Size(493, 48);
		this.materialTextBox23.TabIndex = 2;
		this.materialTextBox23.TabStop = false;
		this.materialTextBox23.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox23.TrailingIcon = null;
		this.materialTextBox23.UseSystemPasswordChar = false;
		this.materialTextBox22.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox22.AnimateReadOnly = false;
		this.materialTextBox22.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox22.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox22.Depth = 0;
		this.materialTextBox22.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox22.HideSelection = true;
		this.materialTextBox22.Hint = "Increment";
		this.materialTextBox22.LeadingIcon = null;
		this.materialTextBox22.Location = new System.Drawing.Point(18, 81);
		this.materialTextBox22.MaxLength = 32767;
		this.materialTextBox22.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox22.Name = "materialTextBox22";
		this.materialTextBox22.PasswordChar = '\0';
		this.materialTextBox22.PrefixSuffixText = null;
		this.materialTextBox22.ReadOnly = false;
		this.materialTextBox22.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox22.SelectedText = "";
		this.materialTextBox22.SelectionLength = 0;
		this.materialTextBox22.SelectionStart = 0;
		this.materialTextBox22.ShortcutsEnabled = true;
		this.materialTextBox22.Size = new System.Drawing.Size(493, 48);
		this.materialTextBox22.TabIndex = 1;
		this.materialTextBox22.TabStop = false;
		this.materialTextBox22.Text = "1";
		this.materialTextBox22.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox22.TrailingIcon = null;
		this.materialTextBox22.UseSystemPasswordChar = false;
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Name Prefix";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(18, 18);
		this.materialTextBox21.MaxLength = 32767;
		this.materialTextBox21.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox21.Name = "materialTextBox21";
		this.materialTextBox21.PasswordChar = '\0';
		this.materialTextBox21.PrefixSuffixText = null;
		this.materialTextBox21.ReadOnly = false;
		this.materialTextBox21.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox21.SelectedText = "";
		this.materialTextBox21.SelectionLength = 0;
		this.materialTextBox21.SelectionStart = 0;
		this.materialTextBox21.ShortcutsEnabled = true;
		this.materialTextBox21.Size = new System.Drawing.Size(493, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.Text = "TEMP Contact";
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(562, 418);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "GenerateRandomNames";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GenerateRandomNames";
		base.Load += new System.EventHandler(GenerateRandomNames_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
