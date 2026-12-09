using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Model;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class InputDialog : MyMaterialPopOp
{
	private GMapExtractor gMapExtractor;

	private List<GMapGlobal> GMapGlobalList;

	private OldClassic oldClassic;

	private NewUI newUI;

	private IContainer components;

	private MaterialButton materialButton1;

	private MaterialMaskedTextBox materialMaskedTextBox1;

	private MaterialButton materialButton2;

	private MaterialMultiLineTextBox2 materialMultiLineTextBox21;

	public InputDialog(NewUI _newUI)
	{
		InitializeComponent();
		newUI = _newUI;
	}

	public InputDialog(GMapExtractor _gMapExtractor)
	{
		gMapExtractor = _gMapExtractor;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
	}

	public InputDialog(OldClassic _oldClassic)
	{
		oldClassic = _oldClassic;
		InitializeComponent();
	}

	private void InputDialog_Load(object sender, EventArgs e)
	{
		GMapGlobalList = new List<GMapGlobal>();
		initLang();
		base.Icon = Strings.AppIcon;
	}

	private void initLang()
	{
		Text = Strings.YourSearchterm;
		materialMaskedTextBox1.Text = Strings.Softwarecompaniesintexas;
		materialButton1.Text = Strings.Add;
		materialButton2.Text = Strings.Search;
		materialMultiLineTextBox21.Hint = Strings.Searches;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		ListViewItem listViewItem = new ListViewItem(materialMaskedTextBox1.Text);
		materialMultiLineTextBox21.Text = materialMultiLineTextBox21.Text + materialMaskedTextBox1.Text + Environment.NewLine;
		materialMaskedTextBox1.Text = "";
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		List<string> list = materialMultiLineTextBox21.Text.Split('\n').ToList();
		foreach (string item in list)
		{
			string searchQuery = item.Replace("\r", "");
			if (item != "")
			{
				GMapGlobalList.Add(new GMapGlobal
				{
					searchQuery = searchQuery,
					isDone = false
				});
			}
		}
		if (GMapGlobalList.Count() <= 0)
		{
			return;
		}
		try
		{
			if (gMapExtractor != null)
			{
				gMapExtractor.InputReturnList(GMapGlobalList);
				Close();
			}
			else if (oldClassic != null)
			{
				oldClassic.InputReturnList(GMapGlobalList);
				Close();
			}
			else if (newUI != null)
			{
				newUI.InputReturnList(GMapGlobalList);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(InputDialog));
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialMaskedTextBox1 = new MaterialSkin.Controls.MaterialMaskedTextBox();
		this.materialMultiLineTextBox21 = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		base.SuspendLayout();
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_search_24px;
		this.materialButton2.Location = new System.Drawing.Point(326, 435);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(140, 36);
		this.materialButton2.TabIndex = 5;
		this.materialButton2.Text = "Search";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_scroll_down_24px;
		this.materialButton1.Location = new System.Drawing.Point(376, 82);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(90, 36);
		this.materialButton1.TabIndex = 3;
		this.materialButton1.Text = "Add";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialMaskedTextBox1.AllowPromptAsInput = true;
		this.materialMaskedTextBox1.AnimateReadOnly = false;
		this.materialMaskedTextBox1.AsciiOnly = false;
		this.materialMaskedTextBox1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialMaskedTextBox1.BeepOnError = false;
		this.materialMaskedTextBox1.CutCopyMaskFormat = System.Windows.Forms.MaskFormat.IncludeLiterals;
		this.materialMaskedTextBox1.Depth = 0;
		this.materialMaskedTextBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialMaskedTextBox1.HidePromptOnLeave = false;
		this.materialMaskedTextBox1.HideSelection = true;
		this.materialMaskedTextBox1.InsertKeyMode = System.Windows.Forms.InsertKeyMode.Default;
		this.materialMaskedTextBox1.LeadingIcon = null;
		this.materialMaskedTextBox1.Location = new System.Drawing.Point(14, 78);
		this.materialMaskedTextBox1.Margin = new System.Windows.Forms.Padding(2);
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
		this.materialMaskedTextBox1.Size = new System.Drawing.Size(346, 48);
		this.materialMaskedTextBox1.SkipLiterals = true;
		this.materialMaskedTextBox1.TabIndex = 2;
		this.materialMaskedTextBox1.TabStop = false;
		this.materialMaskedTextBox1.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialMaskedTextBox1.TextMaskFormat = System.Windows.Forms.MaskFormat.IncludeLiterals;
		this.materialMaskedTextBox1.TrailingIcon = null;
		this.materialMaskedTextBox1.UseSystemPasswordChar = false;
		this.materialMaskedTextBox1.ValidatingType = null;
		this.materialMultiLineTextBox21.AnimateReadOnly = false;
		this.materialMultiLineTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialMultiLineTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialMultiLineTextBox21.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.materialMultiLineTextBox21.Depth = 0;
		this.materialMultiLineTextBox21.HideSelection = true;
		this.materialMultiLineTextBox21.Hint = "Searches";
		this.materialMultiLineTextBox21.Location = new System.Drawing.Point(14, 154);
		this.materialMultiLineTextBox21.Margin = new System.Windows.Forms.Padding(2);
		this.materialMultiLineTextBox21.MaxLength = 32767;
		this.materialMultiLineTextBox21.MouseState = MaterialSkin.MouseState.OUT;
		this.materialMultiLineTextBox21.Name = "materialMultiLineTextBox21";
		this.materialMultiLineTextBox21.PasswordChar = '\0';
		this.materialMultiLineTextBox21.ReadOnly = false;
		this.materialMultiLineTextBox21.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.materialMultiLineTextBox21.SelectedText = "";
		this.materialMultiLineTextBox21.SelectionLength = 0;
		this.materialMultiLineTextBox21.SelectionStart = 0;
		this.materialMultiLineTextBox21.ShortcutsEnabled = true;
		this.materialMultiLineTextBox21.Size = new System.Drawing.Size(452, 261);
		this.materialMultiLineTextBox21.TabIndex = 6;
		this.materialMultiLineTextBox21.TabStop = false;
		this.materialMultiLineTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialMultiLineTextBox21.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(492, 491);
		base.Controls.Add(this.materialMultiLineTextBox21);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialMaskedTextBox1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(2);
		base.Name = "InputDialog";
		base.Padding = new System.Windows.Forms.Padding(2, 52, 2, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "InputDialog";
		base.Load += new System.EventHandler(InputDialog_Load);
		base.ResumeLayout(false);
	}
}
