using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Models;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class SingleLauncher : MyMaterialPopOp
{
	private WASenderSingleTransModel wASenderSingleTransModel;

	private WaSenderForm waSenderForm;

	private GeneralSettingsModel generalSettingsModel;

	private SchedulesModel schedulesModel;

	private List<string> friendlyList;

	private int friendlyListSendAfter;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox21;

	private MaterialButton materialButton1;

	private DataGridView dataGridView1;

	private MaterialTextBox2 materialTextBox22;

	private DataGridViewCheckBoxColumn Column1;

	private DataGridViewTextBoxColumn AccountName;

	private GroupBox groupBox1;

	private MaterialCheckbox materialCheckbox1;

	private MaterialButton materialButton2;

	private MaterialCheckbox materialCheckbox2;

	private MaterialButton materialButton3;

	private GroupBox groupBox2;

	private MaterialComboBox materialComboBox1;

	private MaterialButton materialButton4;

	private MaterialCheckbox materialCheckbox3;

	public SingleLauncher(WASenderSingleTransModel _wASenderSingleTransModel, WaSenderForm _waSenderForm, SchedulesModel _schedulesModel = null)
	{
		InitializeComponent();
		wASenderSingleTransModel = _wASenderSingleTransModel;
		waSenderForm = _waSenderForm;
		base.Icon = Strings.AppIcon;
		generalSettingsModel = Config.GetSettings();
		materialTextBox21.Text = wASenderSingleTransModel.CampaignName;
		schedulesModel = _schedulesModel;
	}

	private void SingleLauncher_Load(object sender, EventArgs e)
	{
		initLanguages();
		init();
		if (wASenderSingleTransModel.messages.Where((MesageModel x) => x != null).Count() >= 2)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			dictionary.Add("1", Strings.SendAllMessagestoeachnumber);
			dictionary.Add("2", Strings.RotateMessages);
			materialComboBox1.DataSource = new BindingSource(dictionary, null);
			materialComboBox1.DisplayMember = "Value";
			materialComboBox1.ValueMember = "Key";
			materialComboBox1.Enabled = true;
		}
		else
		{
			materialComboBox1.Enabled = false;
			wASenderSingleTransModel.IsRotateMessages = false;
		}
		filldetals();
		checkforCheckboxes();
		if (schedulesModel != null)
		{
			materialButton1.Enabled = false;
		}
	}

	private void filldetals()
	{
		materialTextBox21.Text = wASenderSingleTransModel.CampaignName;
		if (wASenderSingleTransModel.selectedAccounts != null)
		{
			foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
			{
				DataRow dataRow = (DataRow)item.Tag;
				string _sesionId = dataRow["sesionID"].ToString();
				if (wASenderSingleTransModel.selectedAccounts.Where((ConnectedAccountModel x) => x.sesionID == _sesionId).Count() > 0)
				{
					item.Cells[0].Value = true;
				}
			}
		}
		if (wASenderSingleTransModel.IsRotateMessages)
		{
			materialComboBox1.SelectedValue = "2";
		}
		_ = wASenderSingleTransModel.swipeAccountAfterMessages;
		if (wASenderSingleTransModel.swipeAccountAfterMessages > 0)
		{
			materialTextBox22.Text = wASenderSingleTransModel.swipeAccountAfterMessages.ToString();
		}
		if (wASenderSingleTransModel.sendTofriendlyNumbersAfterMessages > 0)
		{
			materialCheckbox3.Checked = true;
			friendlyList = wASenderSingleTransModel.friendlyNumbers;
			friendlyListSendAfter = wASenderSingleTransModel.sendTofriendlyNumbersAfterMessages;
		}
	}

	private void init()
	{
		if (generalSettingsModel.browserType == 1)
		{
			dataGridView1.Hide();
			materialTextBox22.Hide();
			return;
		}
		dataGridView1.Show();
		materialTextBox22.Show();
		dataGridView1.Rows.Clear();
		DataTable dataTable = new SqLiteBaseRepository().ReadData();
		try
		{
			dataTable.DefaultView.Sort = "isDefault desc";
			dataTable = dataTable.DefaultView.ToTable();
		}
		catch (Exception)
		{
		}
		foreach (DataRow row in dataTable.Rows)
		{
			dataGridView1.Rows.Add(row["isDefault"].ToString() == "1", row["sessionName"].ToString() + ((row["isDefault"].ToString() == "1") ? (" (" + Strings.Primary + ")") : ""));
			dataGridView1.Rows[dataGridView1.RowCount - 1].Tag = row;
		}
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			_ = (bool)item.Cells["Column1"].Value;
		}
	}

	private void initLanguages()
	{
		Text = Strings.Launch;
		materialTextBox21.Hint = Strings.CampaignName;
		materialButton1.Text = Strings.StartNow;
		dataGridView1.Columns[0].HeaderText = Strings.Select;
		dataGridView1.Columns[1].HeaderText = Strings.AccountName;
		materialTextBox22.Hint = Strings.SwipeAccountaftermessages;
		groupBox1.Text = Strings.SendingMode;
		materialCheckbox1.Text = Strings.SafeMode;
		materialCheckbox2.Text = Strings.UnSafeMode;
		groupBox2.Text = Strings.MultiMessagingMode;
		materialButton4.Text = Strings.Schedule;
		materialCheckbox3.Text = Strings.EnableFriendlyNumbers;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (!prepareCampaign())
		{
			RunSingle runSingle = new RunSingle(wASenderSingleTransModel, waSenderForm);
			waSenderForm.OpenTool(runSingle, runSingle.Text);
		}
	}

	private bool prepareCampaign()
	{
		if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
			Utils.waSenderBrowser = null;
		}
		if (friendlyList != null && friendlyList.Count() > 0 && friendlyListSendAfter > 0 && materialCheckbox3.Checked)
		{
			waSenderForm.receiveFriendlyNumbersData(friendlyList, friendlyListSendAfter);
			List<IEnumerable<ContactModel>> list = wASenderSingleTransModel.contactList.Chunk(friendlyListSendAfter).ToList();
			wASenderSingleTransModel.contactList = new List<ContactModel>();
			foreach (IEnumerable<ContactModel> item in list)
			{
				List<ContactModel> collection = item.ToList();
				wASenderSingleTransModel.contactList.AddRange(collection);
				foreach (string friendly in friendlyList)
				{
					ContactModel contactModel = new ContactModel();
					contactModel.number = friendly;
					contactModel.isFriendly = true;
					contactModel.sendStatusModel = new SendStatusModel
					{
						isDone = false
					};
					wASenderSingleTransModel.contactList.Add(contactModel);
				}
			}
		}
		List<ConnectedAccountModel> list2 = new List<ConnectedAccountModel>();
		if (generalSettingsModel.browserType == 2)
		{
			foreach (DataGridViewRow item2 in (IEnumerable)dataGridView1.Rows)
			{
				if (Convert.ToBoolean(item2.Cells[0].Value))
				{
					DataRow dataRow = (DataRow)item2.Tag;
					string sesionID = dataRow["sesionID"].ToString();
					string iD = dataRow["ID"].ToString();
					string sessionName = dataRow["sessionName"].ToString();
					ConnectedAccountModel connectedAccountModel = new ConnectedAccountModel();
					connectedAccountModel.ID = iD;
					connectedAccountModel.sessionName = sessionName;
					connectedAccountModel.sesionID = sesionID;
					list2.Add(connectedAccountModel);
				}
			}
			if (list2.Count() == 0)
			{
				MaterialDialog materialDialog = new MaterialDialog(this, Strings.Select, Strings.Pleaseselectatleastoneaccount, Strings.OK, ShowCancelButton: false, Strings.Cancel);
				DialogResult dialogResult = materialDialog.ShowDialog(this);
				return true;
			}
		}
		try
		{
			if (wASenderSingleTransModel.messages.Where((MesageModel x) => x != null).Count() >= 2)
			{
				if (Convert.ToString(materialComboBox1.SelectedValue) == "1")
				{
					wASenderSingleTransModel.IsRotateMessages = false;
				}
				else if (Convert.ToString(materialComboBox1.SelectedValue) == "2")
				{
					wASenderSingleTransModel.IsRotateMessages = true;
				}
			}
		}
		catch (Exception)
		{
		}
		wASenderSingleTransModel.selectedAccounts = list2;
		try
		{
			wASenderSingleTransModel.swipeAccountAfterMessages = Convert.ToInt32(materialTextBox22.Text);
		}
		catch (Exception)
		{
			wASenderSingleTransModel.swipeAccountAfterMessages = 2;
		}
		if (materialCheckbox1.Checked)
		{
			wASenderSingleTransModel.isSafeMode = true;
		}
		else
		{
			wASenderSingleTransModel.isSafeMode = false;
		}
		wASenderSingleTransModel.CampaignName = materialTextBox21.Text;
		return false;
	}

	private void dataGridView1_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
	{
		if (e.ColumnIndex == 0 && e.RowIndex >= 0)
		{
			e.PaintBackground(e.CellBounds, cellsPaintSelectionBackground: true);
			ControlPaint.DrawCheckBox(e.Graphics, e.CellBounds.X + 1, e.CellBounds.Y + 1, e.CellBounds.Width - 2, e.CellBounds.Height - 2, ((bool)e.FormattedValue) ? ButtonState.Checked : ButtonState.Normal);
			e.Handled = true;
		}
	}

	private void materialButton2_Click_1(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.SafeModeData1 + "\n" + Strings.SafeModeInstruction2 + "\n\n" + Strings.SafeModeData2 + "\n\n" + Strings.SafeModeData3, Strings.SafeMode, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void checkforCheckboxes()
	{
		int num = 0;
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			if (Convert.ToBoolean(item.Cells[0].Value))
			{
				num++;
			}
		}
		if (num > 1)
		{
			groupBox1.Enabled = false;
			materialTextBox22.Enabled = true;
			materialCheckbox1.Checked = false;
			materialCheckbox2.Checked = true;
		}
		else if (num == 1)
		{
			groupBox1.Enabled = true;
			materialTextBox22.Enabled = false;
		}
	}

	private void dataGridView1_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
	{
		if (e.ColumnIndex == 0 && e.RowIndex >= 0)
		{
			dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);
		}
		checkforCheckboxes();
	}

	private void materialCheckbox1_CheckedChanged(object sender, EventArgs e)
	{
		if (materialCheckbox1.Checked)
		{
			materialCheckbox2.Checked = false;
		}
	}

	private void materialCheckbox2_CheckedChanged(object sender, EventArgs e)
	{
		if (materialCheckbox2.Checked)
		{
			materialCheckbox1.Checked = false;
		}
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		MessageBox.Show("1) " + Strings.SendAllMessagestoeachnumber + "\n2) " + Strings.RotateMessages + " " + Strings.Randomly + "\n" + Strings.Thisfieldstasdesabledifyouenteredonlyonemessage, Strings.MultiMessagingMode, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		if (!prepareCampaign())
		{
			ScheduleSingle scheduleSingle = new ScheduleSingle(wASenderSingleTransModel, this, waSenderForm, (schedulesModel == null) ? null : schedulesModel.Id, (schedulesModel == null) ? null : schedulesModel.ScheduleName);
			scheduleSingle.ShowDialog();
			if (waSenderForm != null)
			{
				waSenderForm.clearAll();
				Close();
			}
		}
	}

	public void receiveFriendlyListData(List<string> numbers, int count)
	{
		materialCheckbox3.Checked = true;
		friendlyList = numbers;
		friendlyListSendAfter = count;
		waSenderForm.receiveFriendlyNumbersData(friendlyList, friendlyListSendAfter);
	}

	private void materialCheckbox3_Click(object sender, EventArgs e)
	{
		if (materialCheckbox3.Checked)
		{
			materialCheckbox3.Checked = false;
			FriendlyNumbers friendlyNumbers = new FriendlyNumbers(this, wASenderSingleTransModel.sendTofriendlyNumbersAfterMessages);
			friendlyNumbers.Show();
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialCheckbox3 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.groupBox2 = new System.Windows.Forms.GroupBox();
		this.materialComboBox1 = new MaterialSkin.Controls.MaterialComboBox();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.groupBox1 = new System.Windows.Forms.GroupBox();
		this.materialCheckbox2 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialTextBox22 = new MaterialSkin.Controls.MaterialTextBox2();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.AccountName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialCard1.SuspendLayout();
		this.groupBox2.SuspendLayout();
		this.groupBox1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialCheckbox3);
		this.materialCard1.Controls.Add(this.materialButton4);
		this.materialCard1.Controls.Add(this.materialButton3);
		this.materialCard1.Controls.Add(this.groupBox2);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.groupBox1);
		this.materialCard1.Controls.Add(this.materialTextBox22);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(27, 36, 64);
		this.materialCard1.Location = new System.Drawing.Point(16, 16);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(18, 16, 18, 16);
		this.materialCard1.Size = new System.Drawing.Size(583, 626);
		this.materialCard1.TabIndex = 0;
		this.materialCheckbox3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCheckbox3.AutoSize = true;
		this.materialCheckbox3.Depth = 0;
		this.materialCheckbox3.Location = new System.Drawing.Point(280, 516);
		this.materialCheckbox3.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox3.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox3.Name = "materialCheckbox3";
		this.materialCheckbox3.ReadOnly = false;
		this.materialCheckbox3.Ripple = true;
		this.materialCheckbox3.Size = new System.Drawing.Size(211, 37);
		this.materialCheckbox3.TabIndex = 9;
		this.materialCheckbox3.Text = "Enable Friendly Numbers";
		this.materialCheckbox3.UseVisualStyleBackColor = true;
		this.materialCheckbox3.Click += new System.EventHandler(materialCheckbox3_Click);
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = false;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_schedule_24px;
		this.materialButton4.Location = new System.Drawing.Point(18, 574);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(265, 36);
		this.materialButton4.TabIndex = 8;
		this.materialButton4.Text = "Schedule";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = null;
		this.materialButton3.Location = new System.Drawing.Point(529, 316);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(36, 36);
		this.materialButton3.TabIndex = 7;
		this.materialButton3.Text = "?";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.groupBox2.BackColor = System.Drawing.Color.White;
		this.groupBox2.Controls.Add(this.materialComboBox1);
		this.groupBox2.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
		this.groupBox2.ForeColor = System.Drawing.Color.FromArgb(26, 35, 126);
		this.groupBox2.Location = new System.Drawing.Point(18, 286);
		this.groupBox2.Name = "groupBox2";
		this.groupBox2.Size = new System.Drawing.Size(496, 96);
		this.groupBox2.TabIndex = 6;
		this.groupBox2.TabStop = false;
		this.groupBox2.Text = "Multi Messaging Mode";
		this.materialComboBox1.AutoResize = false;
		this.materialComboBox1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialComboBox1.Depth = 0;
		this.materialComboBox1.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
		this.materialComboBox1.DropDownHeight = 174;
		this.materialComboBox1.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
		this.materialComboBox1.DropDownWidth = 121;
		this.materialComboBox1.Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
		this.materialComboBox1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialComboBox1.FormattingEnabled = true;
		this.materialComboBox1.IntegralHeight = false;
		this.materialComboBox1.ItemHeight = 43;
		this.materialComboBox1.Location = new System.Drawing.Point(10, 30);
		this.materialComboBox1.MaxDropDownItems = 4;
		this.materialComboBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialComboBox1.Name = "materialComboBox1";
		this.materialComboBox1.Size = new System.Drawing.Size(476, 49);
		this.materialComboBox1.StartIndex = 0;
		this.materialComboBox1.TabIndex = 8;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = null;
		this.materialButton2.Location = new System.Drawing.Point(529, 428);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(36, 36);
		this.materialButton2.TabIndex = 6;
		this.materialButton2.Text = "?";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click_1);
		this.groupBox1.BackColor = System.Drawing.Color.White;
		this.groupBox1.Controls.Add(this.materialCheckbox2);
		this.groupBox1.Controls.Add(this.materialCheckbox1);
		this.groupBox1.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
		this.groupBox1.ForeColor = System.Drawing.Color.FromArgb(26, 35, 126);
		this.groupBox1.Location = new System.Drawing.Point(18, 398);
		this.groupBox1.Name = "groupBox1";
		this.groupBox1.Size = new System.Drawing.Size(496, 96);
		this.groupBox1.TabIndex = 5;
		this.groupBox1.TabStop = false;
		this.groupBox1.Text = "Sending Mode";
		this.materialCheckbox2.AutoSize = true;
		this.materialCheckbox2.Depth = 0;
		this.materialCheckbox2.Location = new System.Drawing.Point(260, 36);
		this.materialCheckbox2.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox2.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox2.Name = "materialCheckbox2";
		this.materialCheckbox2.ReadOnly = false;
		this.materialCheckbox2.Ripple = true;
		this.materialCheckbox2.Size = new System.Drawing.Size(131, 37);
		this.materialCheckbox2.TabIndex = 1;
		this.materialCheckbox2.Text = "UnSafe Mode";
		this.materialCheckbox2.UseVisualStyleBackColor = true;
		this.materialCheckbox2.CheckedChanged += new System.EventHandler(materialCheckbox2_CheckedChanged);
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(12, 36);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(112, 37);
		this.materialCheckbox1.TabIndex = 0;
		this.materialCheckbox1.Text = "Safe Mode";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialCheckbox1.CheckedChanged += new System.EventHandler(materialCheckbox1_CheckedChanged);
		this.materialTextBox22.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialTextBox22.AnimateReadOnly = false;
		this.materialTextBox22.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox22.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox22.Depth = 0;
		this.materialTextBox22.Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
		this.materialTextBox22.HideSelection = true;
		this.materialTextBox22.Hint = "Swipe Account after messages";
		this.materialTextBox22.LeadingIcon = null;
		this.materialTextBox22.Location = new System.Drawing.Point(18, 510);
		this.materialTextBox22.MaxLength = 32767;
		this.materialTextBox22.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox22.Name = "materialTextBox22";
		this.materialTextBox22.PasswordChar = '\0';
		this.materialTextBox22.PrefixSuffixText = null;
		this.materialTextBox22.ReadOnly = false;
		this.materialTextBox22.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox22.SelectedText = "";
		this.materialTextBox22.SelectionLength = 0;
		this.materialTextBox22.SelectionStart = 0;
		this.materialTextBox22.ShortcutsEnabled = true;
		this.materialTextBox22.Size = new System.Drawing.Size(246, 48);
		this.materialTextBox22.TabIndex = 4;
		this.materialTextBox22.TabStop = false;
		this.materialTextBox22.Text = "2";
		this.materialTextBox22.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox22.TrailingIcon = null;
		this.materialTextBox22.UseSystemPasswordChar = false;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		this.dataGridView1.AllowUserToResizeRows = false;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.Color.White;
		this.dataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.dataGridView1.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
		this.dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(232, 234, 246);
		this.dataGridView1.ColumnHeadersDefaultCellStyle.Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
		this.dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(26, 35, 126);
		this.dataGridView1.ColumnHeadersDefaultCellStyle.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
		this.dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor = System.Drawing.Color.FromArgb(232, 234, 246);
		this.dataGridView1.ColumnHeadersHeight = 32;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
		this.dataGridView1.Columns.AddRange(this.Column1, this.AccountName);
		this.dataGridView1.DefaultCellStyle.Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
		this.dataGridView1.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(27, 36, 64);
		this.dataGridView1.DefaultCellStyle.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
		this.dataGridView1.DefaultCellStyle.SelectionBackColor = System.Drawing.Color.FromArgb(232, 234, 246);
		this.dataGridView1.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.FromArgb(27, 36, 64);
		this.dataGridView1.EnableHeadersVisualStyles = false;
		this.dataGridView1.GridColor = System.Drawing.Color.FromArgb(217, 222, 234);
		this.dataGridView1.Location = new System.Drawing.Point(18, 80);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowHeadersVisible = false;
		this.dataGridView1.RowTemplate.Height = 28;
		this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView1.Size = new System.Drawing.Size(547, 190);
		this.dataGridView1.TabIndex = 2;
		this.dataGridView1.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(dataGridView1_CellContentClick_1);
		this.dataGridView1.CellPainting += new System.Windows.Forms.DataGridViewCellPaintingEventHandler(dataGridView1_CellPainting);
		this.Column1.FalseValue = "false";
		this.Column1.HeaderText = "Select";
		this.Column1.IndeterminateValue = "false";
		this.Column1.Name = "Column1";
		this.Column1.TrueValue = "true";
		this.AccountName.HeaderText = "Account Name";
		this.AccountName.Name = "AccountName";
		this.AccountName.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.AccountName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_start_24px;
		this.materialButton1.Location = new System.Drawing.Point(300, 574);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(265, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Start Now";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Campaign Name";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(18, 16);
		this.materialTextBox21.MaxLength = 32767;
		this.materialTextBox21.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox21.Name = "materialTextBox21";
		this.materialTextBox21.PasswordChar = '\0';
		this.materialTextBox21.PrefixSuffixText = null;
		this.materialTextBox21.ReadOnly = false;
		this.materialTextBox21.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox21.SelectedText = "";
		this.materialTextBox21.SelectionLength = 0;
		this.materialTextBox21.SelectionStart = 0;
		this.materialTextBox21.ShortcutsEnabled = true;
		this.materialTextBox21.Size = new System.Drawing.Size(547, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(615, 658);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "SingleLauncher";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "SingleLauncher";
		base.Load += new System.EventHandler(SingleLauncher_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		this.groupBox2.ResumeLayout(false);
		this.groupBox1.ResumeLayout(false);
		this.groupBox1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
	}
}
