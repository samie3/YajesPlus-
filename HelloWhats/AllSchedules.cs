using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Models;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class AllSchedules : MyMaterialPopOp
{
	private List<SchedulesModel> schedules;

	private WaSenderForm waSenderForm;

	private IContainer components;

	private MaterialCard materialCard1;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn SesionName;

	private DataGridViewTextBoxColumn Column8;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn Column3;

	private DataGridViewButtonColumn Column6;

	private DataGridViewButtonColumn Column2;

	private DataGridViewButtonColumn Column4;

	private DataGridViewButtonColumn Column5;

	private DataGridViewButtonColumn Column7;

	private Label label1;

	public AllSchedules(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
	}

	private void AllSchedules_Load(object sender, EventArgs e)
	{
		initLanguages();
		loadData();
	}

	private string getStatusString(string hcStatus)
	{
		string text = "";
		try
		{
			text = Strings.GetValue(hcStatus);
		}
		catch (Exception)
		{
			text = hcStatus;
		}
		if (text == "")
		{
			text = hcStatus;
		}
		return text;
	}

	private void loadData()
	{
		dataGridView1.Rows.Clear();
		schedules = PCUtils.checkSchedule();
		foreach (SchedulesModel schedule in schedules)
		{
			dataGridView1.Rows.Add(schedule.ScheduleName, (schedule.Type == "GROUP") ? Strings.Group : Strings.individual, schedule.year + "-" + schedule.month + "-" + schedule.day + " " + schedule.hour + ":" + schedule.minutes, getStatusString(schedule.status), (schedule.status == "PENDING") ? Strings.Edit : "-", (schedule.status == "COMPLETED") ? Strings.Report : "-", Strings.Clone, Strings.SendNow, Strings.Delete);
			dataGridView1.Rows[dataGridView1.RowCount - 1].Tag = schedule;
		}
		foreach (DataGridViewRow item in dataGridView1.Rows.OfType<DataGridViewRow>())
		{
			SchedulesModel schedulesModel = (SchedulesModel)item.Tag;
			if (schedulesModel.status != "PENDING")
			{
				DataGridViewTextBoxCell dataGridViewTextBoxCell = new DataGridViewTextBoxCell();
				dataGridViewTextBoxCell.Value = "-";
				dataGridViewTextBoxCell.Style.BackColor = Color.FromKnownColor(KnownColor.Control);
				item.Cells[4] = dataGridViewTextBoxCell;
			}
			if (schedulesModel.status != "COMPLETED")
			{
				DataGridViewCell dataGridViewCell = item.Cells[3];
				dataGridViewCell.ReadOnly = true;
				DataGridViewTextBoxCell dataGridViewTextBoxCell2 = new DataGridViewTextBoxCell();
				dataGridViewTextBoxCell2.Value = "-";
				dataGridViewTextBoxCell2.Style.BackColor = Color.FromKnownColor(KnownColor.Control);
				item.Cells[5] = dataGridViewTextBoxCell2;
			}
			if (!(schedulesModel.status == "MISSED"))
			{
				DataGridViewCell dataGridViewCell2 = item.Cells[3];
				dataGridViewCell2.ReadOnly = true;
				DataGridViewTextBoxCell dataGridViewTextBoxCell3 = new DataGridViewTextBoxCell();
				dataGridViewTextBoxCell3.Value = "-";
				dataGridViewTextBoxCell3.Style.BackColor = Color.FromKnownColor(KnownColor.Control);
				item.Cells[7] = dataGridViewTextBoxCell3;
			}
		}
	}

	private void initLanguages()
	{
		Text = Strings.AllSchedules;
		dataGridView1.Columns[0].HeaderText = Strings.Name;
		dataGridView1.Columns[1].HeaderText = Strings.Type;
		dataGridView1.Columns[2].HeaderText = Strings.ScheduleDate;
		dataGridView1.Columns[3].HeaderText = Strings.Status;
		dataGridView1.Columns[4].HeaderText = Strings.Edit;
		dataGridView1.Columns[5].HeaderText = Strings.Report;
		dataGridView1.Columns[6].HeaderText = Strings.Clone;
		dataGridView1.Columns[7].HeaderText = Strings.StartNow;
		dataGridView1.Columns[8].HeaderText = Strings.Delete;
		label1.MaximumSize = new Size(ClientSize.Width - 28, 0);
		label1.AutoSize = true;
		label1.Text = Strings.Note + ": " + Strings.TocreatenewSchedulePrepareyourCampainwithyourmessageandnumbers + ". " + Strings.Clickon + " \"" + Strings.StartCampaign + "\" " + Strings.Button + ". \"" + Strings.Schedule + "\" " + Strings.OptionwillbeavailableonLauncherwindow;
	}

	private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
	{
		if (dataGridView1.CurrentRow == null)
		{
			return;
		}
		SchedulesModel schedulesModel = (SchedulesModel)dataGridView1.CurrentRow.Tag;
		if (e.ColumnIndex == 4 && schedulesModel.status == "PENDING")
		{
			waSenderForm.EditSchedule(schedulesModel);
			Close();
		}
		else if (e.ColumnIndex == 5 && schedulesModel.status == "COMPLETED")
		{
			string text = Guid.NewGuid().ToString() + ".html";
			string text2 = Config.GetTempFolderPath() + "\\" + text;
			using (FileStream fileStream = File.Create(text2))
			{
				byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(schedulesModel.result);
				fileStream.Write(bytes, 0, schedulesModel.result.Length);
			}
			Process.Start(text2);
		}
		else if (e.ColumnIndex == 6)
		{
			schedulesModel.Id = null;
			schedulesModel.ScheduleName = schedulesModel.ScheduleName + " " + Strings.Clone;
			waSenderForm.EditSchedule(schedulesModel);
			Close();
		}
		else if (e.ColumnIndex == 7 && schedulesModel.status == "MISSED")
		{
			waSenderForm.runSceduleById(schedulesModel.Id);
			Close();
		}
		else if (e.ColumnIndex == 8)
		{
			MaterialDialog materialDialog = new MaterialDialog(this, Strings.Delete, Strings.AreyousuretodeletethisSchedule, Strings.Yes, ShowCancelButton: true, Strings.Cancel);
			Strings.ApplyRTL(materialDialog);
			DialogResult dialogResult = materialDialog.ShowDialog(this);
			if (dialogResult == DialogResult.OK)
			{
				new SqLiteBaseRepository().DeleteSchedule(schedulesModel.Id);
				loadData();
				waSenderForm.scheduleDeleted();
			}
		}
	}

	private void AllSchedules_FormClosed(object sender, FormClosedEventArgs e)
	{
		waSenderForm.formReturn(success: true);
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
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.SesionName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column8 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column3 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column6 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.Column4 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.Column5 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.Column7 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.label1 = new System.Windows.Forms.Label();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 17);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(1002, 353);
		this.materialCard1.TabIndex = 2;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		dataGridViewCellStyle.SelectionBackColor = System.Drawing.Color.FromArgb(128, 128, 255);
		dataGridViewCellStyle.SelectionForeColor = System.Drawing.Color.Black;
		this.dataGridView1.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.Color.White;
		this.dataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.SesionName, this.Column8, this.Column1, this.Column3, this.Column6, this.Column2, this.Column4, this.Column5, this.Column7);
		this.dataGridView1.GridColor = System.Drawing.SystemColors.ControlDarkDark;
		this.dataGridView1.Location = new System.Drawing.Point(14, 14);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.ReadOnly = true;
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView1.Size = new System.Drawing.Size(974, 325);
		this.dataGridView1.TabIndex = 0;
		this.dataGridView1.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(dataGridView1_CellClick);
		this.SesionName.FillWeight = 300f;
		this.SesionName.HeaderText = "Name";
		this.SesionName.Name = "SesionName";
		this.SesionName.ReadOnly = true;
		this.Column8.HeaderText = "Type";
		this.Column8.Name = "Column8";
		this.Column8.ReadOnly = true;
		this.Column1.HeaderText = "Schedule Date";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.Column3.HeaderText = "Status";
		this.Column3.Name = "Column3";
		this.Column3.ReadOnly = true;
		this.Column6.HeaderText = "Edit";
		this.Column6.MinimumWidth = 80;
		this.Column6.Name = "Column6";
		this.Column6.ReadOnly = true;
		dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
		dataGridViewCellStyle2.BackColor = System.Drawing.Color.Silver;
		this.Column2.DefaultCellStyle = dataGridViewCellStyle2;
		this.Column2.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.Column2.HeaderText = "Report";
		this.Column2.MinimumWidth = 80;
		this.Column2.Name = "Column2";
		this.Column2.ReadOnly = true;
		this.Column2.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.Column2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		this.Column2.Text = "Report";
		this.Column4.HeaderText = "Clone";
		this.Column4.MinimumWidth = 80;
		this.Column4.Name = "Column4";
		this.Column4.ReadOnly = true;
		this.Column5.HeaderText = "Start Now";
		this.Column5.MinimumWidth = 80;
		this.Column5.Name = "Column5";
		this.Column5.ReadOnly = true;
		this.Column7.HeaderText = "Delete";
		this.Column7.MinimumWidth = 80;
		this.Column7.Name = "Column7";
		this.Column7.ReadOnly = true;
		this.Column7.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.Column7.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(14, 468);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(42, 17);
		this.label1.TabIndex = 3;
		this.label1.Text = "Note ";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1036, 538);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.materialCard1);
		base.Name = "AllSchedules";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "All Schedules";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(AllSchedules_FormClosed);
		base.Load += new System.EventHandler(AllSchedules_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
