using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class SelectLabel : MyMaterialPopOp
{
	private GrabChatList grabChatList;

	private List<LableModel> lableList;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialListView materialListView1;

	private ColumnHeader columnHeader1;

	private ColumnHeader columnHeader2;

	private MaterialButton materialButton1;

	public SelectLabel(GrabChatList _grabChatList, List<LableModel> _lableList)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		grabChatList = _grabChatList;
		lableList = _lableList;
		materialListView1.Columns[0].Text = Strings.LebelName;
		materialListView1.Columns[1].Text = Strings.ChatCount;
		materialButton1.Text = Strings.Select;
	}

	private void SelectLabel_Load(object sender, EventArgs e)
	{
		initLanguages();
		LoadData();
	}

	private void LoadData()
	{
		foreach (LableModel lable in lableList)
		{
			if (lable.name != null)
			{
				ListViewItem listViewItem = new ListViewItem(lable.name.ToString());
				listViewItem.SubItems.Add(lable.count.ToString());
				materialListView1.Items.Add(listViewItem);
			}
		}
	}

	private void initLanguages()
	{
		Text = Strings.SelectLebel;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (materialListView1.SelectedItems.Count == 0)
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.PleaseSelectAnyOneLebel, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
			return;
		}
		ListView.SelectedListViewItemCollection selectedItems = materialListView1.SelectedItems;
		string selectedLebel = materialListView1.SelectedItems[0].Text;
		grabChatList.SelectLabelReturl(selectedLebel);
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
		this.materialListView1 = new MaterialSkin.Controls.MaterialListView();
		this.columnHeader1 = new System.Windows.Forms.ColumnHeader();
		this.columnHeader2 = new System.Windows.Forms.ColumnHeader();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialListView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 103);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(492, 443);
		this.materialCard1.TabIndex = 0;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_checked_checkbox_24px;
		this.materialButton1.Location = new System.Drawing.Point(262, 396);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(212, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Select";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialListView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialListView1.AutoSizeTable = false;
		this.materialListView1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialListView1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.materialListView1.Columns.AddRange(new System.Windows.Forms.ColumnHeader[2] { this.columnHeader1, this.columnHeader2 });
		this.materialListView1.Depth = 0;
		this.materialListView1.Font = new System.Drawing.Font("Microsoft Sans Serif", 12f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.materialListView1.FullRowSelect = true;
		this.materialListView1.Location = new System.Drawing.Point(17, 17);
		this.materialListView1.MinimumSize = new System.Drawing.Size(200, 100);
		this.materialListView1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialListView1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialListView1.Name = "materialListView1";
		this.materialListView1.OwnerDraw = true;
		this.materialListView1.Size = new System.Drawing.Size(458, 358);
		this.materialListView1.TabIndex = 0;
		this.materialListView1.UseCompatibleStateImageBehavior = false;
		this.materialListView1.View = System.Windows.Forms.View.Details;
		this.columnHeader1.Text = "Label Name";
		this.columnHeader1.Width = 200;
		this.columnHeader2.Text = "Chat Count";
		this.columnHeader2.Width = 200;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(526, 563);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "SelectLabel";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "SelectLabel";
		base.Load += new System.EventHandler(SelectLabel_Load);
		this.materialCard1.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
