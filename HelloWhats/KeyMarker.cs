using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class KeyMarker : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private AddCaption addCaption;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton btnAddNew;

	private DataGridView gridMarker;

	private new DataGridViewButtonColumn Select;

	public KeyMarker(WaSenderForm _waSenderForm)
	{
		waSenderForm = _waSenderForm;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
	}

	public KeyMarker(AddCaption _addCaption)
	{
		addCaption = _addCaption;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
	}

	private void init()
	{
		Select.Text = "<< " + Strings.Add;
		Text = Strings.KeyMarkers;
		btnAddNew.Text = Strings.AddNew;
		LoadMarkers();
	}

	public void LoadMarkers()
	{
		DataTable dataTable = new DataTable();
		dataTable.Columns.Add(Strings.KeyMarkers, typeof(string));
		string keyMarkersFilePath = Config.GetKeyMarkersFilePath();
		if (File.Exists(keyMarkersFilePath))
		{
			string text = File.ReadAllText(keyMarkersFilePath);
			string[] array = text.Split('\n');
			foreach (string text2 in array)
			{
				if (text2 != "\r" && text2.Trim() != "")
				{
					dataTable.Rows.Add(text2);
				}
			}
		}
		if (dataTable.Rows.Count > 0)
		{
			gridMarker.DataSource = dataTable;
			gridMarker.Columns[1].Width = 250;
		}
	}

	private void btnAddNew_Click(object sender, EventArgs e)
	{
		AddKeyMarker addKeyMarker = new AddKeyMarker(this);
		addKeyMarker.ShowDialog();
	}

	private void gridMarker_DoubleClick(object sender, EventArgs e)
	{
		string previous = gridMarker.CurrentRow.Cells[1].Value.ToString().Replace("\r", "");
		AddKeyMarker addKeyMarker = new AddKeyMarker(this, previous);
		addKeyMarker.ShowDialog();
	}

	private void gridMarker_CellClick(object sender, DataGridViewCellEventArgs e)
	{
		try
		{
			if (gridMarker.Columns[e.ColumnIndex].Name == "Select")
			{
				string keyMarker = gridMarker.CurrentRow.Cells[1].Value.ToString().Replace("\r", "");
				if (waSenderForm != null)
				{
					waSenderForm.AddKeyMarker(keyMarker);
				}
				else if (addCaption != null)
				{
					addCaption.AddKeyMarker(keyMarker);
				}
				Close();
			}
		}
		catch (Exception)
		{
		}
	}

	private void KeyMarker_Load(object sender, EventArgs e)
	{
		InitLanguage();
	}

	private void InitLanguage()
	{
		Text = Strings.KeyMarker;
		btnAddNew.Text = Strings.AddNew;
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
		this.gridMarker = new System.Windows.Forms.DataGridView();
		this.Select = new System.Windows.Forms.DataGridViewButtonColumn();
		this.btnAddNew = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridMarker).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.gridMarker);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 145);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(631, 454);
		this.materialCard1.TabIndex = 0;
		this.gridMarker.AllowUserToAddRows = false;
		this.gridMarker.AllowUserToDeleteRows = false;
		this.gridMarker.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridMarker.Columns.AddRange(this.Select);
		this.gridMarker.Location = new System.Drawing.Point(17, 30);
		this.gridMarker.Name = "gridMarker";
		this.gridMarker.ReadOnly = true;
		this.gridMarker.RowTemplate.Height = 24;
		this.gridMarker.Size = new System.Drawing.Size(597, 407);
		this.gridMarker.TabIndex = 0;
		this.gridMarker.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(gridMarker_CellClick);
		this.gridMarker.DoubleClick += new System.EventHandler(gridMarker_DoubleClick);
		this.Select.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.None;
		this.Select.HeaderText = "";
		this.Select.Name = "Select";
		this.Select.ReadOnly = true;
		this.Select.Text = "<< Add";
		this.Select.UseColumnTextForButtonValue = true;
		this.btnAddNew.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.btnAddNew.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAddNew.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnAddNew.Depth = 0;
		this.btnAddNew.HighEmphasis = true;
		this.btnAddNew.Icon = HelloWhats.Properties.Resources.icons8_add_new_24px1;
		this.btnAddNew.Location = new System.Drawing.Point(525, 89);
		this.btnAddNew.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnAddNew.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnAddNew.Name = "btnAddNew";
		this.btnAddNew.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnAddNew.Size = new System.Drawing.Size(114, 36);
		this.btnAddNew.TabIndex = 1;
		this.btnAddNew.Text = "Add New";
		this.btnAddNew.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnAddNew.UseAccentColor = false;
		this.btnAddNew.UseVisualStyleBackColor = true;
		this.btnAddNew.Click += new System.EventHandler(btnAddNew_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(665, 616);
		base.Controls.Add(this.btnAddNew);
		base.Controls.Add(this.materialCard1);
		base.Name = "KeyMarker";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "KeyMarker";
		base.Load += new System.EventHandler(KeyMarker_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.gridMarker).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
