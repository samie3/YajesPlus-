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
using HelloWhats.UI;
using WASender;

namespace HelloWhats;

public class ManageAccounts : MyMaterialPopOp
{
	private WaSenderBrowser browser;

	public static int selectedIndex;

	private IContainer components;

	private Panel materialCard1;

	private DataGridView dataGridView1;

	private Button materialButton1;

	private ContextMenuStrip contextMenuStrip1;

	private ToolStripMenuItem markAsDefaultAccountToolStripMenuItem;

	private Label lblTitle;

	private Label label1;

	private DataGridViewTextBoxColumn SesionName;

	private DataGridViewImageColumn isDefault;

	private DataGridViewButtonColumn Column3;

	private DataGridViewButtonColumn Column2;

	private DataGridViewButtonColumn Column1;

	public ManageAccounts()
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
	}

	private void ManageAccounts_Load(object sender, EventArgs e)
	{
		initLanguage();
		loadData();
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
			browser.Close();
			Utils.waSenderBrowser = null;
		}
	}

	public void loadData()
	{
		dataGridView1.Rows.Clear();
		DataTable dataTable = new SqLiteBaseRepository().ReadData();
		foreach (DataRow row in dataTable.Rows)
		{
			dataGridView1.Rows.Add(row["sessionName"].ToString(), (row["isDefault"].ToString() == "1") ? Resources.Icon_Yes : Resources.Icon_No, "Settings", "Delete", "Open");
			dataGridView1.Rows[dataGridView1.RowCount - 1].Tag = row;
		}
		if (selectedIndex != 0 && selectedIndex != -1)
		{
			try
			{
				dataGridView1.Rows[selectedIndex].Selected = true;
			}
			catch (Exception)
			{
			}
		}
	}

	private void initLanguage()
	{
		Text = "Connected WhatsApp accounts";
		dataGridView1.Columns[0].HeaderText = "Account name";
		dataGridView1.Columns[1].HeaderText = "Default";
		dataGridView1.Columns[2].HeaderText = "Settings";
		dataGridView1.Columns[3].HeaderText = "Delete";
		dataGridView1.Columns[4].HeaderText = "Open";
		materialButton1.Text = "Add account";
		contextMenuStrip1.Items[0].Text = "Set as default account";
		lblTitle.Text = "Connected WhatsApp accounts";
		label1.Text = "Each account needs one phone scan. Right-click an account to make it the default.";
	}

	private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
	{
		if (dataGridView1.CurrentRow == null)
		{
			return;
		}
		if (e.ColumnIndex == 2)
		{
			DataRow dataRow = (DataRow)dataGridView1.CurrentRow.Tag;
			string sessionId = dataRow["sesionID"].ToString();
			string accountName = dataRow["sessionName"].ToString();
			AccountSettings accountSettings = new AccountSettings(accountName, sessionId);
			accountSettings.ShowDialog();
		}
		if (e.ColumnIndex == 3)
		{
			DataRow dataRow2 = (DataRow)dataGridView1.CurrentRow.Tag;
			string text = dataRow2["sesionID"].ToString();
			string text2 = dataRow2["isDefault"].ToString();
			if (text2 == "1")
			{
				MaterialDialog materialDialog = new MaterialDialog(this, Strings.Delete, Strings.CantDeleteDefaultAccount, Strings.OK);
				materialDialog.ShowDialog(this);
				return;
			}
			MaterialDialog materialDialog2 = new MaterialDialog(this, Strings.Delete, Strings.AreYouSuretodeletethisAccount, Strings.Yes, ShowCancelButton: true, Strings.Cancel);
			DialogResult dialogResult = materialDialog2.ShowDialog(this);
			if (dialogResult != DialogResult.OK)
			{
				return;
			}
			int num = new SqLiteBaseRepository().DeleteSession(text);
			try
			{
				string path = Config.GetProfilesFolderPath() + "\\" + text;
				if (Directory.Exists(path))
				{
					Directory.Delete(path, recursive: true);
				}
			}
			catch (Exception)
			{
			}
			if (num == 1)
			{
				MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.AccountDeleted, 7500, Strings.OK);
				materialSnackBar.Show(this);
				loadData();
			}
		}
		else if (e.ColumnIndex == 4)
		{
			if (Utils.waSenderBrowser != null)
			{
				Utils.waSenderBrowser.Close();
			}
			DataRow dataRow3 = (DataRow)dataGridView1.CurrentRow.Tag;
			string sessionId2 = dataRow3["sesionID"].ToString();
			new WaSenderBrowser(sessionId2).ShowDialog();
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		AddAccount addAccount = new AddAccount(this);
		addAccount.ShowDialog();
	}

	private void dataGridView1_MouseUp(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Right)
		{
			try
			{
				DataGridView.HitTestInfo hitTestInfo = dataGridView1.HitTest(e.X, e.Y);
				dataGridView1.ClearSelection();
				selectedIndex = hitTestInfo.RowIndex;
				dataGridView1.Rows[hitTestInfo.RowIndex].Selected = true;
				contextMenuStrip1.Show(dataGridView1, new Point(e.X, e.Y));
			}
			catch (Exception)
			{
			}
		}
		if (e.Button == MouseButtons.Left)
		{
			DataGridView.HitTestInfo hitTestInfo2 = dataGridView1.HitTest(e.X, e.Y);
			selectedIndex = hitTestInfo2.RowIndex;
		}
	}

	private void markAsDefaultAccountToolStripMenuItem_Click(object sender, EventArgs e)
	{
		if (selectedIndex == 0)
		{
			DataRow dataRow = (DataRow)dataGridView1.CurrentRow.Tag;
			string primaryAccount = dataRow["ID"].ToString();
			new SqLiteBaseRepository().setPrimaryAccount(primaryAccount);
			loadData();
		}
		else
		{
			DataRow dataRow2 = (DataRow)dataGridView1.Rows[selectedIndex].Tag;
			string primaryAccount2 = dataRow2["ID"].ToString();
			new SqLiteBaseRepository().setPrimaryAccount(primaryAccount2);
			loadData();
		}
		if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
		}
	}

	private void dataGridView1_RowStateChanged(object sender, DataGridViewRowStateChangedEventArgs e)
	{
		if (e.StateChanged != DataGridViewElementStates.Selected)
		{
			string text = "";
		}
	}

	private void dataGridView1_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
	{
		if (e.RowIndex >= 0 && e.ColumnIndex >= 2 && e.ColumnIndex <= 4)
		{
			ToolStyle.PaintOutlinedButton(e);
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
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ManageAccounts));
		this.contextMenuStrip1 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.markAsDefaultAccountToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.materialButton1 = SettingsStyle.PrimaryButton("Add account", 566, 84, 170);
		this.materialCard1 = Theme.CreateCard(712, 348);
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.SesionName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.isDefault = new System.Windows.Forms.DataGridViewImageColumn();
		this.Column3 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.Column1 = new System.Windows.Forms.DataGridViewButtonColumn();
		this.lblTitle = SettingsStyle.Heading("Connected WhatsApp accounts", 24, 84, 520);
		this.label1 = SettingsStyle.Note("Each account needs one phone scan. Right-click an account to make it the default.", 24, 116, 520, 36);
		this.contextMenuStrip1.SuspendLayout();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.contextMenuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
		this.contextMenuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[1] { this.markAsDefaultAccountToolStripMenuItem });
		this.contextMenuStrip1.Name = "contextMenuStrip1";
		this.contextMenuStrip1.Size = new System.Drawing.Size(245, 58);
		this.markAsDefaultAccountToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_checkmark_24px_1;
		this.markAsDefaultAccountToolStripMenuItem.Name = "markAsDefaultAccountToolStripMenuItem";
		this.markAsDefaultAccountToolStripMenuItem.Size = new System.Drawing.Size(244, 26);
		this.markAsDefaultAccountToolStripMenuItem.Text = "Set as default account";
		this.markAsDefaultAccountToolStripMenuItem.Click += new System.EventHandler(markAsDefaultAccountToolStripMenuItem_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Location = new System.Drawing.Point(24, 168);
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(16);
		this.materialCard1.TabIndex = 0;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		this.dataGridView1.AllowUserToResizeRows = false;
		dataGridViewCellStyle.BackColor = Theme.Surface;
		dataGridViewCellStyle.ForeColor = Theme.Ink;
		dataGridViewCellStyle.Font = Theme.BodyFont;
		dataGridViewCellStyle.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
		dataGridViewCellStyle.SelectionBackColor = Theme.NavySoft;
		dataGridViewCellStyle.SelectionForeColor = Theme.Ink;
		this.dataGridView1.DefaultCellStyle = dataGridViewCellStyle;
		dataGridViewCellStyle4.BackColor = Theme.Surface;
		dataGridViewCellStyle4.ForeColor = Theme.Ink;
		dataGridViewCellStyle4.Font = Theme.BodyFont;
		dataGridViewCellStyle4.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
		dataGridViewCellStyle4.SelectionBackColor = Theme.NavySoft;
		dataGridViewCellStyle4.SelectionForeColor = Theme.Ink;
		this.dataGridView1.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle4;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = Theme.Surface;
		this.dataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.dataGridView1.ClipboardCopyMode = System.Windows.Forms.DataGridViewClipboardCopyMode.Disable;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.SesionName, this.isDefault, this.Column3, this.Column2, this.Column1);
		dataGridViewCellStyle3.BackColor = Theme.Surface;
		dataGridViewCellStyle3.ForeColor = Theme.InkMuted;
		dataGridViewCellStyle3.Font = Theme.BodyBoldFont;
		dataGridViewCellStyle3.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
		dataGridViewCellStyle3.SelectionBackColor = Theme.Surface;
		dataGridViewCellStyle3.SelectionForeColor = Theme.InkMuted;
		this.dataGridView1.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
		this.dataGridView1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.dataGridView1.EnableHeadersVisualStyles = false;
		this.dataGridView1.Font = Theme.BodyFont;
		this.dataGridView1.GridColor = Theme.Border;
		this.dataGridView1.MultiSelect = false;
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.ReadOnly = true;
		this.dataGridView1.RowHeadersVisible = false;
		this.dataGridView1.RowTemplate.Height = 40;
		this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView1.TabIndex = 0;
		this.dataGridView1.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(dataGridView1_CellClick);
		this.dataGridView1.RowStateChanged += new System.Windows.Forms.DataGridViewRowStateChangedEventHandler(dataGridView1_RowStateChanged);
		this.dataGridView1.MouseUp += new System.Windows.Forms.MouseEventHandler(dataGridView1_MouseUp);
		this.dataGridView1.CellPainting += new System.Windows.Forms.DataGridViewCellPaintingEventHandler(dataGridView1_CellPainting);
		this.SesionName.FillWeight = 300f;
		this.SesionName.HeaderText = "Account name";
		this.SesionName.Name = "SesionName";
		this.SesionName.ReadOnly = true;
		dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
		dataGridViewCellStyle2.BackColor = Theme.Surface;
		this.isDefault.DefaultCellStyle = dataGridViewCellStyle2;
		this.isDefault.HeaderText = "Default";
		this.isDefault.Name = "isDefault";
		this.isDefault.ReadOnly = true;
		this.isDefault.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.isDefault.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		this.Column3.HeaderText = "Settings";
		this.Column3.Name = "Column3";
		this.Column3.ReadOnly = true;
		this.Column2.DefaultCellStyle = dataGridViewCellStyle2;
		this.Column2.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.Column2.HeaderText = "Delete";
		this.Column2.Name = "Column2";
		this.Column2.ReadOnly = true;
		this.Column2.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.Column2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		this.Column1.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.Column1.HeaderText = "Open";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.Column1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		System.Windows.Forms.Panel page = SettingsStyle.CreatePage(760, 476);
		page.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		base.Controls.Add(page);
		base.Controls.Add(this.lblTitle);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		page.SendToBack();
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(760, 540);
		base.MinimumSize = new System.Drawing.Size(640, 460);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "ManageAccounts";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Connected WhatsApp accounts";
		base.Load += new System.EventHandler(ManageAccounts_Load);
		this.contextMenuStrip1.ResumeLayout(false);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
