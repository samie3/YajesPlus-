using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class PasteNumber : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private NumberFilter numberFilter;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton materialButton1;

	private TextBox textBox1;

	public PasteNumber(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
	}

	public PasteNumber(NumberFilter _numberFilter)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		numberFilter = _numberFilter;
	}

	private void PasteNumber_Load(object sender, EventArgs e)
	{
		initLanguage();
	}

	private void initLanguage()
	{
		Text = Strings.CopyPasteNumber;
		materialButton1.Text = Strings.Import;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		List<string> list = textBox1.Text.Split('\n').ToList();
		List<string> list2 = new List<string>();
		for (int i = 0; i < list.Count(); i++)
		{
			if (list[i].Contains(","))
			{
				List<string> collection = list[i].Split(',').ToList();
				list2.AddRange(collection);
			}
			else if (list[i] != "")
			{
				list2.Add(list[i]);
			}
		}
		for (int j = 0; j < list2.Count(); j++)
		{
			list2[j] = list2[j].Replace("\r", "");
			list2[j] = list2[j].Replace("\t", "");
			list2[j] = list2[j].Replace("\n", "");
		}
		if (waSenderForm != null)
		{
			waSenderForm.ReturnPasteNumber(list2);
			Close();
		}
		if (numberFilter != null)
		{
			numberFilter.ReturnPasteNumber(list2);
			Close();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PasteNumber));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.textBox1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(7, 107);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(409, 529);
		this.materialCard1.TabIndex = 0;
		this.textBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.textBox1.Location = new System.Drawing.Point(17, 17);
		this.textBox1.Multiline = true;
		this.textBox1.Name = "textBox1";
		this.textBox1.Size = new System.Drawing.Size(375, 495);
		this.textBox1.TabIndex = 0;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton1.Location = new System.Drawing.Point(203, 643);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(213, 36);
		this.materialButton1.TabIndex = 0;
		this.materialButton1.Text = "Import";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(423, 688);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.Name = "PasteNumber";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "PasteNumber";
		base.Load += new System.EventHandler(PasteNumber_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
