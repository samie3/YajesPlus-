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

public class AttachContact : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox21;

	private MaterialTextBox2 materialTextBox22;

	private MaterialButton materialButton1;

	public AttachContact(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		waSenderForm = _waSenderForm;
		base.Icon = Strings.AppIcon;
	}

	private void AttachContact_Load(object sender, EventArgs e)
	{
		initLanguages();
	}

	private void initLanguages()
	{
		Text = Strings.AttachContact;
		materialTextBox21.Hint = Strings.ContactName;
		materialTextBox22.Hint = Strings.ContactNumberwithcountrycode;
		materialButton1.Text = Strings.Save;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (materialTextBox21.Text == "" || materialTextBox22.Text == "")
		{
			Utils.showError(Strings.Pleaseprovidemandatorydetails);
			return;
		}
		ContactMessageModel contactMessageModel = new ContactMessageModel();
		contactMessageModel.name = materialTextBox21.Text;
		contactMessageModel.number = materialTextBox22.Text.Replace("+", "").Replace("-", "").Replace(" ", "");
		waSenderForm.receiveContactMessage(contactMessageModel);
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
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox22 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialTextBox22);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 89);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(475, 283);
		this.materialCard1.TabIndex = 0;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Location = new System.Drawing.Point(274, 222);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(183, 36);
		this.materialButton1.TabIndex = 2;
		this.materialButton1.Text = "Save";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialTextBox22.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox22.AnimateReadOnly = false;
		this.materialTextBox22.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox22.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox22.Depth = 0;
		this.materialTextBox22.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox22.HideSelection = true;
		this.materialTextBox22.Hint = "Contact Number (with country code)";
		this.materialTextBox22.LeadingIcon = null;
		this.materialTextBox22.Location = new System.Drawing.Point(17, 90);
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
		this.materialTextBox22.Size = new System.Drawing.Size(441, 48);
		this.materialTextBox22.TabIndex = 1;
		this.materialTextBox22.TabStop = false;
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
		this.materialTextBox21.Hint = "Contact Name";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(17, 19);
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
		this.materialTextBox21.Size = new System.Drawing.Size(441, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(509, 389);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AttachContact";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Attach Contact";
		base.Load += new System.EventHandler(AttachContact_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
