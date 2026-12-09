using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using HelloWhats.Properties;
using HelloWhats.AutoReply;

namespace HelloWhats;

public class BuiltInVariable : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private AddCaption addCaption;

	private bool freezeName;

	private IContainer components;

	private DataGridView gridMarker;

	private new DataGridViewButtonColumn Select;

	private MaterialButton materialButton1;

	public BuiltInVariable(WaSenderForm _waSenderForm, bool _freezeName = false)
	{
		InitializeComponent();
		waSenderForm = _waSenderForm;
		base.Icon = Strings.AppIcon;
		freezeName = _freezeName;
		init();
	}

	private void init()
	{
		Select.Text = "<< " + Strings.Add;
	}

	public void LoadVariables()
	{
		DataTable dataTable = new DataTable();
		dataTable.Columns.Add(Strings.Name, typeof(string));
		dataTable.Rows.Add(Strings.Name);
		dataTable.Rows.Add(Strings.Spoiler);
		gridMarker.DataSource = dataTable;
		gridMarker.Columns[1].Width = 250;
		DataGridViewButtonColumn dataGridViewButtonColumn = new DataGridViewButtonColumn();
		dataGridViewButtonColumn.Name = "info_column";
		dataGridViewButtonColumn.Text = Strings.Info + " ℹ\ufe0f ";
		dataGridViewButtonColumn.HeaderText = Strings.Info;
		dataGridViewButtonColumn.UseColumnTextForButtonValue = true;
		int columnIndex = 2;
		if (gridMarker.Columns["info_column"] == null)
		{
			gridMarker.Columns.Insert(columnIndex, dataGridViewButtonColumn);
		}
		if (freezeName)
		{
			gridMarker.Rows[0].Cells[0] = new DataGridViewTextBoxCell
			{
				Value = "<< " + Strings.Add
			};
			gridMarker.Rows[0].Cells[0].ReadOnly = true;
			gridMarker.Rows[0].Frozen = true;
		}
	}

	private void BuiltInVariable_Load(object sender, EventArgs e)
	{
		initLanguages();
		LoadVariables();
	}

	private void initLanguages()
	{
		Text = Strings.BuiltInVariable;
		materialButton1.Text = Strings.Close;
	}

	private void gridMarker_CellClick(object sender, DataGridViewCellEventArgs e)
	{
		try
		{
			if (e.ColumnIndex == gridMarker.Columns["info_column"].Index)
			{
				InfoWindow infoWindow = new InfoWindow(e.RowIndex);
				infoWindow.ShowDialog();
			}
			if (!(gridMarker.Columns[e.ColumnIndex].Name == "Select"))
			{
				return;
			}
			string keyMarker = "";
			if (e.RowIndex == 0)
			{
				if (freezeName)
				{
					return;
				}
				keyMarker = "[NAME]";
			}
			else if (e.RowIndex == 1)
			{
				keyMarker = "[SPOILER]";
			}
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
		catch (Exception)
		{
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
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
		this.gridMarker = new System.Windows.Forms.DataGridView();
		this.Select = new System.Windows.Forms.DataGridViewButtonColumn();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		((System.ComponentModel.ISupportInitialize)this.gridMarker).BeginInit();
		base.SuspendLayout();
		this.gridMarker.AllowUserToAddRows = false;
		this.gridMarker.AllowUserToDeleteRows = false;
		this.gridMarker.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridMarker.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridMarker.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridMarker.Columns.AddRange(this.Select);
		this.gridMarker.Location = new System.Drawing.Point(6, 83);
		this.gridMarker.Name = "gridMarker";
		this.gridMarker.ReadOnly = true;
		this.gridMarker.RowTemplate.Height = 24;
		this.gridMarker.Size = new System.Drawing.Size(433, 418);
		this.gridMarker.TabIndex = 1;
		this.gridMarker.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(gridMarker_CellClick);
		this.Select.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.None;
		this.Select.HeaderText = "";
		this.Select.Name = "Select";
		this.Select.ReadOnly = true;
		this.Select.Text = "<< Add";
		this.Select.UseColumnTextForButtonValue = true;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_close_window_24px;
		this.materialButton1.Location = new System.Drawing.Point(275, 517);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(159, 36);
		this.materialButton1.TabIndex = 3;
		this.materialButton1.Text = "Close";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(445, 573);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.gridMarker);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "BuiltInVariable";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Built In Variable";
		base.Load += new System.EventHandler(BuiltInVariable_Load);
		((System.ComponentModel.ISupportInitialize)this.gridMarker).EndInit();
		base.ResumeLayout(false);
	}
}
