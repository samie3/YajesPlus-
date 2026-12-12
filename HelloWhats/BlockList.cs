using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class BlockList : MyMaterialPopOp
{
	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton materialButton1;

	private TextBox textBox1;

	public BlockList()
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
	}

	private void BlockList_Load(object sender, EventArgs e)
	{
		initLanguage();
		LoadExisting();
	}

	private void LoadExisting()
	{
		try
		{
			string blocklistFile = Config.getBlocklistFile();
			string text = File.ReadAllText(blocklistFile);
			textBox1.Text = text;
		}
		catch (Exception)
		{
		}
	}

	private void initLanguage()
	{
		Text = Strings.BlockList;
		materialButton1.Text = Strings.Save;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		try
		{
			string blocklistFile = Config.getBlocklistFile();
			File.WriteAllText(blocklistFile, textBox1.Text);
			MaterialSnackBar materialSnackBar = new MaterialSnackBar("Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d", Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		catch (Exception ex)
		{
			Utils.LogError("BlockList", ex);
			MaterialSnackBar materialSnackBar2 = new MaterialSnackBar(Strings.IsRTL() ? "تعذر حفظ قائمة الحظر. يرجى المحاولة مرة أخرى." : "The block list could not be saved. Please try again.", Strings.OK, UseAccentColor: true);
			materialSnackBar2.Show(this);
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
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_checkmark_24px1;
		this.materialButton1.Location = new System.Drawing.Point(17, 483);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(359, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Save";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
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
		this.materialCard1.Size = new System.Drawing.Size(359, 376);
		this.materialCard1.TabIndex = 0;
		this.textBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.textBox1.Location = new System.Drawing.Point(17, 17);
		this.textBox1.Multiline = true;
		this.textBox1.Name = "textBox1";
		this.textBox1.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
		this.textBox1.Size = new System.Drawing.Size(325, 343);
		this.textBox1.TabIndex = 0;
		this.textBox1.Text = "1111111111\r\n2222222222";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(393, 528);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "BlockList";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "BlockList";
		base.Load += new System.EventHandler(BlockList_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
