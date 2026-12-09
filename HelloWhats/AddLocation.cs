using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class AddLocation : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox21;

	private MaterialTextBox2 materialTextBox22;

	private MaterialTextBox2 materialTextBox23;

	private MaterialTextBox2 materialTextBox24;

	private MaterialTextBox2 materialTextBox25;

	private MaterialButton materialButton1;

	public AddLocation(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		waSenderForm = _waSenderForm;
		base.Icon = Strings.AppIcon;
	}

	private void AddLocation_Load(object sender, EventArgs e)
	{
		initLanguages();
	}

	private void initLanguages()
	{
		base.Name = Strings.AtachLocation;
		materialTextBox21.Hint = Strings.Latitute + "*";
		materialTextBox22.Hint = Strings.Longitude + "*";
		materialTextBox23.Hint = Strings.NameofLocationoptional;
		materialTextBox24.Hint = Strings.Addressoptional;
		materialTextBox25.Hint = Strings.URLoptional;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (materialTextBox21.Text == "" || materialTextBox22.Text == "")
		{
			Utils.showError(Strings.Pleaseprovidemandatorydetails);
			return;
		}
		LocationMessageModel locationMessageModel = new LocationMessageModel();
		locationMessageModel.lat = materialTextBox21.Text;
		locationMessageModel.lng = materialTextBox22.Text;
		locationMessageModel.name = materialTextBox23.Text;
		locationMessageModel.address = materialTextBox24.Text;
		locationMessageModel.url = materialTextBox25.Text;
		waSenderForm.RecievLocationData(locationMessageModel);
		Close();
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox22 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox23 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox24 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox25 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialTextBox25);
		this.materialCard1.Controls.Add(this.materialTextBox24);
		this.materialCard1.Controls.Add(this.materialTextBox23);
		this.materialCard1.Controls.Add(this.materialTextBox22);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(18, 95);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(404, 452);
		this.materialCard1.TabIndex = 0;
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Latitute *";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(17, 17);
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
		this.materialTextBox21.Size = new System.Drawing.Size(370, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		this.materialTextBox22.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox22.AnimateReadOnly = false;
		this.materialTextBox22.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox22.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox22.Depth = 0;
		this.materialTextBox22.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox22.HideSelection = true;
		this.materialTextBox22.Hint = "Longitude *";
		this.materialTextBox22.LeadingIcon = null;
		this.materialTextBox22.Location = new System.Drawing.Point(17, 86);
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
		this.materialTextBox22.Size = new System.Drawing.Size(370, 48);
		this.materialTextBox22.TabIndex = 1;
		this.materialTextBox22.TabStop = false;
		this.materialTextBox22.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox22.TrailingIcon = null;
		this.materialTextBox22.UseSystemPasswordChar = false;
		this.materialTextBox23.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox23.AnimateReadOnly = false;
		this.materialTextBox23.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox23.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox23.Depth = 0;
		this.materialTextBox23.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox23.HideSelection = true;
		this.materialTextBox23.Hint = "Name of Location (optional)";
		this.materialTextBox23.LeadingIcon = null;
		this.materialTextBox23.Location = new System.Drawing.Point(17, 157);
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
		this.materialTextBox23.Size = new System.Drawing.Size(370, 48);
		this.materialTextBox23.TabIndex = 2;
		this.materialTextBox23.TabStop = false;
		this.materialTextBox23.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox23.TrailingIcon = null;
		this.materialTextBox23.UseSystemPasswordChar = false;
		this.materialTextBox24.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox24.AnimateReadOnly = false;
		this.materialTextBox24.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox24.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox24.Depth = 0;
		this.materialTextBox24.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox24.HideSelection = true;
		this.materialTextBox24.Hint = "Address (optional)";
		this.materialTextBox24.LeadingIcon = null;
		this.materialTextBox24.Location = new System.Drawing.Point(17, 223);
		this.materialTextBox24.MaxLength = 32767;
		this.materialTextBox24.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox24.Name = "materialTextBox24";
		this.materialTextBox24.PasswordChar = '\0';
		this.materialTextBox24.PrefixSuffixText = null;
		this.materialTextBox24.ReadOnly = false;
		this.materialTextBox24.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox24.SelectedText = "";
		this.materialTextBox24.SelectionLength = 0;
		this.materialTextBox24.SelectionStart = 0;
		this.materialTextBox24.ShortcutsEnabled = true;
		this.materialTextBox24.Size = new System.Drawing.Size(370, 48);
		this.materialTextBox24.TabIndex = 3;
		this.materialTextBox24.TabStop = false;
		this.materialTextBox24.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox24.TrailingIcon = null;
		this.materialTextBox24.UseSystemPasswordChar = false;
		this.materialTextBox25.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox25.AnimateReadOnly = false;
		this.materialTextBox25.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox25.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox25.Depth = 0;
		this.materialTextBox25.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox25.HideSelection = true;
		this.materialTextBox25.Hint = "URL (optional)";
		this.materialTextBox25.LeadingIcon = null;
		this.materialTextBox25.Location = new System.Drawing.Point(17, 288);
		this.materialTextBox25.MaxLength = 32767;
		this.materialTextBox25.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox25.Name = "materialTextBox25";
		this.materialTextBox25.PasswordChar = '\0';
		this.materialTextBox25.PrefixSuffixText = null;
		this.materialTextBox25.ReadOnly = false;
		this.materialTextBox25.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox25.SelectedText = "";
		this.materialTextBox25.SelectionLength = 0;
		this.materialTextBox25.SelectionStart = 0;
		this.materialTextBox25.ShortcutsEnabled = true;
		this.materialTextBox25.Size = new System.Drawing.Size(370, 48);
		this.materialTextBox25.TabIndex = 4;
		this.materialTextBox25.TabStop = false;
		this.materialTextBox25.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox25.TrailingIcon = null;
		this.materialTextBox25.UseSystemPasswordChar = false;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Location = new System.Drawing.Point(177, 380);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(209, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Save";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(439, 564);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddLocation";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Attach Location";
		base.Load += new System.EventHandler(AddLocation_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
