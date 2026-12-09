using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Model;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class AddCaption : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private CaptionModel captionModel;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialMultiLineTextBox2 txtLongMessage;

	private MaterialButton materialButton2;

	private ContextMenuStrip contextMenuStrip1;

	private ToolStripMenuItem keyMarkersToolStripMenuItem;

	private ToolStripMenuItem randomNumberToolStripMenuItem;

	private MaterialButton materialButton13;

	private MaterialCheckbox materialCheckbox1;

	public AddCaption(WaSenderForm _waSenderForm, CaptionModel _captionModel)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		captionModel = _captionModel;
	}

	private void AddCaption_Load(object sender, EventArgs e)
	{
		initLanguages();
		if (captionModel.IsAttachwithMainMessage)
		{
			materialCheckbox1.Checked = true;
			txtLongMessage.Text = "";
		}
		txtLongMessage.Text = captionModel.Caption;
	}

	private void initLanguages()
	{
		Text = Strings.AddCaption;
		txtLongMessage.Hint = Strings.TypeYourMessagehere;
		materialButton2.Text = Strings.Save;
		contextMenuStrip1.Items[0].Text = Strings.AddKeyMarkers;
		contextMenuStrip1.Items[1].Text = Strings.RandomNumber;
		materialCheckbox1.Text = Strings.AttachWithMainMessage;
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		if (materialCheckbox1.Checked)
		{
			txtLongMessage.Text = "";
		}
		waSenderForm.AddCaptionFReturn(txtLongMessage.Text, materialCheckbox1.Checked);
		Close();
	}

	private void materialButton13_Click(object sender, EventArgs e)
	{
		contextMenuStrip1.Show(materialButton13, new Point(0, materialButton13.Height));
	}

	private void keyMarkersToolStripMenuItem_Click(object sender, EventArgs e)
	{
		KeyMarker keyMarker = new KeyMarker(this);
		keyMarker.ShowDialog();
	}

	public void AddKeyMarker(string KeyMarker)
	{
		txtLongMessage.Text += KeyMarker;
	}

	private void randomNumberToolStripMenuItem_Click(object sender, EventArgs e)
	{
		txtLongMessage.Text += "{{ RANDOM }}";
	}

	private void materialCheckbox1_CheckedChanged(object sender, EventArgs e)
	{
		if (materialCheckbox1.Checked)
		{
			txtLongMessage.Enabled = false;
			materialButton13.Enabled = false;
		}
		else
		{
			txtLongMessage.Enabled = true;
			materialButton13.Enabled = true;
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
		this.components = new System.ComponentModel.Container();
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddCaption));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.txtLongMessage = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.contextMenuStrip1 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.keyMarkersToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.randomNumberToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.materialButton13 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		this.contextMenuStrip1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialCheckbox1);
		this.materialCard1.Controls.Add(this.txtLongMessage);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 94);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(512, 362);
		this.materialCard1.TabIndex = 0;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(16, 25);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(171, 37);
		this.materialCheckbox1.TabIndex = 73;
		this.materialCheckbox1.Text = "materialCheckbox1";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialCheckbox1.CheckedChanged += new System.EventHandler(materialCheckbox1_CheckedChanged);
		this.txtLongMessage.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtLongMessage.AnimateReadOnly = false;
		this.txtLongMessage.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtLongMessage.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtLongMessage.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtLongMessage.Depth = 0;
		this.txtLongMessage.HideSelection = true;
		this.txtLongMessage.Hint = "Type Your Message here";
		this.txtLongMessage.Location = new System.Drawing.Point(16, 90);
		this.txtLongMessage.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtLongMessage.MaxLength = int.MaxValue;
		this.txtLongMessage.MouseState = MaterialSkin.MouseState.OUT;
		this.txtLongMessage.Name = "txtLongMessage";
		this.txtLongMessage.PasswordChar = '\0';
		this.txtLongMessage.ReadOnly = false;
		this.txtLongMessage.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtLongMessage.SelectedText = "";
		this.txtLongMessage.SelectionLength = 0;
		this.txtLongMessage.SelectionStart = 0;
		this.txtLongMessage.ShortcutsEnabled = true;
		this.txtLongMessage.Size = new System.Drawing.Size(479, 256);
		this.txtLongMessage.TabIndex = 72;
		this.txtLongMessage.TabStop = false;
		this.txtLongMessage.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtLongMessage.UseSystemPasswordChar = false;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_save_24px;
		this.materialButton2.Location = new System.Drawing.Point(361, 487);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(168, 36);
		this.materialButton2.TabIndex = 75;
		this.materialButton2.Text = "Save";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.contextMenuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
		this.contextMenuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[2] { this.keyMarkersToolStripMenuItem, this.randomNumberToolStripMenuItem });
		this.contextMenuStrip1.Name = "contextMenuStrip1";
		this.contextMenuStrip1.Size = new System.Drawing.Size(193, 52);
		this.keyMarkersToolStripMenuItem.BackColor = System.Drawing.SystemColors.ButtonHighlight;
		this.keyMarkersToolStripMenuItem.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		this.keyMarkersToolStripMenuItem.Name = "keyMarkersToolStripMenuItem";
		this.keyMarkersToolStripMenuItem.Size = new System.Drawing.Size(192, 24);
		this.keyMarkersToolStripMenuItem.Text = "Add KeyMarkers";
		this.keyMarkersToolStripMenuItem.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.keyMarkersToolStripMenuItem.Click += new System.EventHandler(keyMarkersToolStripMenuItem_Click);
		this.randomNumberToolStripMenuItem.Name = "randomNumberToolStripMenuItem";
		this.randomNumberToolStripMenuItem.Size = new System.Drawing.Size(192, 24);
		this.randomNumberToolStripMenuItem.Text = "Random Number";
		this.randomNumberToolStripMenuItem.Click += new System.EventHandler(randomNumberToolStripMenuItem_Click);
		this.materialButton13.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton13.AutoSize = false;
		this.materialButton13.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton13.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton13.Depth = 0;
		this.materialButton13.HighEmphasis = true;
		this.materialButton13.Icon = HelloWhats.Properties.Resources.icons8_add_new_24px;
		this.materialButton13.Location = new System.Drawing.Point(483, 34);
		this.materialButton13.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton13.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton13.Name = "materialButton13";
		this.materialButton13.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton13.Size = new System.Drawing.Size(57, 31);
		this.materialButton13.TabIndex = 77;
		this.materialButton13.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton13.UseAccentColor = false;
		this.materialButton13.UseVisualStyleBackColor = true;
		this.materialButton13.Click += new System.EventHandler(materialButton13_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(547, 560);
		base.Controls.Add(this.materialButton13);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "AddCaption";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "AddCaption";
		base.Load += new System.EventHandler(AddCaption_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		this.contextMenuStrip1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
