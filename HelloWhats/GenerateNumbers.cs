using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class GenerateNumbers : MyMaterialPopOp
{
	private NumberFilter numberFilter;

	private List<string> list;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox materialTextBox1;

	private MaterialTextBox materialTextBox4;

	private MaterialTextBox materialTextBox3;

	private MaterialTextBox materialTextBox2;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn Number;

	public GenerateNumbers(NumberFilter _numberFilter)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		numberFilter = _numberFilter;
		initLanguages();
	}

	private void initLanguages()
	{
		Text = Strings.GenerateNumbers;
		materialTextBox1.Hint = Strings.CountryCode;
		materialTextBox2.Hint = Strings.PhoneNumber;
		materialTextBox3.Hint = Strings.Increment;
		materialTextBox4.Hint = Strings.Quentity;
		materialButton1.Text = Strings.Generate;
		materialButton2.Text = Strings.Import;
		dataGridView1.Columns[0].HeaderText = Strings.Number;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		try
		{
			int num = Convert.ToInt32(materialTextBox1.Text);
			long num2 = Convert.ToInt64(materialTextBox2.Text);
			int num3 = Convert.ToInt32(materialTextBox3.Text);
			int num4 = Convert.ToInt32(materialTextBox4.Text);
			long num5 = long.Parse(materialTextBox1.Text + materialTextBox2.Text);
			list = new List<string>();
			for (int i = 0; i < int.Parse(materialTextBox4.Text); i++)
			{
				list.Add(num5.ToString());
				DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
				dataGridViewRow.Cells[0].Value = num5.ToString();
				dataGridView1.Rows.Add(dataGridViewRow);
				num5 += int.Parse(materialTextBox3.Text);
			}
		}
		catch (Exception)
		{
		}
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		numberFilter.NumberGeneratorReturn(list);
		Hide();
	}

	private void GenerateNumbers_Load(object sender, EventArgs e)
	{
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GenerateNumbers));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Number = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox4 = new MaterialSkin.Controls.MaterialTextBox();
		this.materialTextBox3 = new MaterialSkin.Controls.MaterialTextBox();
		this.materialTextBox2 = new MaterialSkin.Controls.MaterialTextBox();
		this.materialTextBox1 = new MaterialSkin.Controls.MaterialTextBox();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialTextBox4);
		this.materialCard1.Controls.Add(this.materialTextBox3);
		this.materialCard1.Controls.Add(this.materialTextBox2);
		this.materialCard1.Controls.Add(this.materialTextBox1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 78);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14, 14, 14, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14, 14, 14, 14);
		this.materialCard1.Size = new System.Drawing.Size(369, 632);
		this.materialCard1.TabIndex = 0;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_import_48px2;
		this.materialButton2.Location = new System.Drawing.Point(17, 517);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(333, 36);
		this.materialButton2.TabIndex = 6;
		this.materialButton2.Text = "Import";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Number);
		this.dataGridView1.Location = new System.Drawing.Point(19, 240);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.Size = new System.Drawing.Size(333, 258);
		this.dataGridView1.TabIndex = 5;
		this.Number.HeaderText = "Number";
		this.Number.Name = "Number";
		this.Number.ReadOnly = true;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_numeric_24px;
		this.materialButton1.Location = new System.Drawing.Point(19, 186);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(333, 36);
		this.materialButton1.TabIndex = 4;
		this.materialButton1.Text = "Generate";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialTextBox4.AnimateReadOnly = false;
		this.materialTextBox4.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.materialTextBox4.Depth = 0;
		this.materialTextBox4.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox4.Hint = "Quentity";
		this.materialTextBox4.LeadingIcon = null;
		this.materialTextBox4.Location = new System.Drawing.Point(190, 120);
		this.materialTextBox4.MaxLength = 50;
		this.materialTextBox4.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox4.Multiline = false;
		this.materialTextBox4.Name = "materialTextBox4";
		this.materialTextBox4.Size = new System.Drawing.Size(161, 50);
		this.materialTextBox4.TabIndex = 3;
		this.materialTextBox4.Text = "";
		this.materialTextBox4.TrailingIcon = null;
		this.materialTextBox3.AnimateReadOnly = false;
		this.materialTextBox3.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.materialTextBox3.Depth = 0;
		this.materialTextBox3.Font = new System.Drawing.Font("Roboto", 12f);
		this.materialTextBox3.Hint = "Increment";
		this.materialTextBox3.LeadingIcon = null;
		this.materialTextBox3.Location = new System.Drawing.Point(17, 120);
		this.materialTextBox3.MaxLength = 50;
		this.materialTextBox3.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox3.Multiline = false;
		this.materialTextBox3.Name = "materialTextBox3";
		this.materialTextBox3.Size = new System.Drawing.Size(167, 50);
		this.materialTextBox3.TabIndex = 2;
		this.materialTextBox3.Text = "1";
		this.materialTextBox3.TrailingIcon = null;
		this.materialTextBox2.AnimateReadOnly = false;
		this.materialTextBox2.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.materialTextBox2.Depth = 0;
		this.materialTextBox2.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox2.Hint = "Phone Number";
		this.materialTextBox2.LeadingIcon = null;
		this.materialTextBox2.Location = new System.Drawing.Point(17, 64);
		this.materialTextBox2.MaxLength = 50;
		this.materialTextBox2.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox2.Multiline = false;
		this.materialTextBox2.Name = "materialTextBox2";
		this.materialTextBox2.Size = new System.Drawing.Size(335, 50);
		this.materialTextBox2.TabIndex = 1;
		this.materialTextBox2.Text = "";
		this.materialTextBox2.TrailingIcon = null;
		this.materialTextBox1.AnimateReadOnly = false;
		this.materialTextBox1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.materialTextBox1.Depth = 0;
		this.materialTextBox1.Font = new System.Drawing.Font("Roboto", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox1.Hint = "Country Code";
		this.materialTextBox1.LeadingIcon = null;
		this.materialTextBox1.Location = new System.Drawing.Point(17, 8);
		this.materialTextBox1.MaxLength = 50;
		this.materialTextBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox1.Multiline = false;
		this.materialTextBox1.Name = "materialTextBox1";
		this.materialTextBox1.Size = new System.Drawing.Size(335, 50);
		this.materialTextBox1.TabIndex = 0;
		this.materialTextBox1.Text = "";
		this.materialTextBox1.TrailingIcon = null;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(403, 727);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "GenerateNumbers";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Generate Numbers";
		base.Load += new System.EventHandler(GenerateNumbers_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
	}
}
