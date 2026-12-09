using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class FriendlyNumbers : MyMaterialPopOp
{
	private SingleLauncher singleLauncher;

	private int count;

	private IContainer components;

	private MaterialCard materialCard1;

	private TextBox textBox1;

	private MaterialButton materialButton2;

	private MaterialTextBox2 materialTextBox22;

	private MaterialButton materialButton1;

	public FriendlyNumbers(SingleLauncher _singleLauncher, int _count = 0)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		singleLauncher = _singleLauncher;
		count = _count;
	}

	private void FriendlyNumbers_Load(object sender, EventArgs e)
	{
		initLanguages();
		LoadExisting();
	}

	private void LoadExisting()
	{
		try
		{
			string friendlylistFile = Config.getFriendlylistFile();
			string text = File.ReadAllText(friendlylistFile);
			if (text != "")
			{
				textBox1.Text = text;
			}
		}
		catch (Exception)
		{
		}
		if (count > 0)
		{
			materialTextBox22.Text = count.ToString();
		}
	}

	private void initLanguages()
	{
		Text = Strings.FriendlyNumbers;
		materialTextBox22.Hint = Strings.SendmessagetothisNumbersaftermessages;
		materialButton1.Text = Strings.Save;
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.AspartoftheAntibanSetting + Environment.NewLine + Environment.NewLine + Strings.Recommendedtotalis3to7numbers + Environment.NewLine + Environment.NewLine + Strings.Ifyouareusingmultipleaccountstosendmessages + Environment.NewLine + Environment.NewLine + Strings.Entereachnumberinoneline, Strings.WhatIs + " " + Strings.FriendlyNumbers, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialTextBox22_KeyPress(object sender, KeyPressEventArgs e)
	{
		if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.')
		{
			e.Handled = true;
		}
		if (e.KeyChar == '.' && (sender as TextBox).Text.IndexOf('.') > -1)
		{
			e.Handled = true;
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		try
		{
			int num = Convert.ToInt32(materialTextBox22.Text);
			string[] source = textBox1.Text.Split('\n');
			List<string> list = (from x in source
				select x.Replace("\r", "") into x
				where x != ""
				select x).ToList();
			if (list.Count == 0)
			{
				throw new Exception("");
			}
			try
			{
				string friendlylistFile = Config.getFriendlylistFile();
				File.WriteAllText(friendlylistFile, textBox1.Text);
			}
			catch (Exception)
			{
			}
			singleLauncher.receiveFriendlyListData(list, num);
			Close();
		}
		catch (Exception)
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.Pleasecheckinputs, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox22 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.textBox1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 94);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(431, 247);
		this.materialCard1.TabIndex = 1;
		this.textBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.textBox1.Location = new System.Drawing.Point(17, 17);
		this.textBox1.Multiline = true;
		this.textBox1.Name = "textBox1";
		this.textBox1.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
		this.textBox1.Size = new System.Drawing.Size(397, 214);
		this.textBox1.TabIndex = 0;
		this.textBox1.Text = "1111111111\r\n2222222222\r\n";
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = null;
		this.materialButton2.Location = new System.Drawing.Point(418, 32);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(40, 47);
		this.materialButton2.TabIndex = 7;
		this.materialButton2.Text = "?";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialTextBox22.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox22.AnimateReadOnly = false;
		this.materialTextBox22.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox22.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox22.Depth = 0;
		this.materialTextBox22.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox22.HideSelection = true;
		this.materialTextBox22.Hint = "Send message to this Numbers after messages";
		this.materialTextBox22.LeadingIcon = null;
		this.materialTextBox22.Location = new System.Drawing.Point(17, 358);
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
		this.materialTextBox22.Size = new System.Drawing.Size(431, 48);
		this.materialTextBox22.TabIndex = 9;
		this.materialTextBox22.TabStop = false;
		this.materialTextBox22.Text = "10";
		this.materialTextBox22.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox22.TrailingIcon = null;
		this.materialTextBox22.UseSystemPasswordChar = false;
		this.materialTextBox22.KeyPress += new System.Windows.Forms.KeyPressEventHandler(materialTextBox22_KeyPress);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_save_24px;
		this.materialButton1.Location = new System.Drawing.Point(290, 428);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(158, 36);
		this.materialButton1.TabIndex = 10;
		this.materialButton1.Text = "Save";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(465, 485);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialTextBox22);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "FriendlyNumbers";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "FriendlyNumbers";
		base.Load += new System.EventHandler(FriendlyNumbers_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
