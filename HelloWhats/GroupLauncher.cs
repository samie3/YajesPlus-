using System;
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

public class GroupLauncher : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private GeneralSettingsModel generalSettingsModel;

	private WASenderGroupTransModel wASenderGroupTransModel;

	private SchedulesModel schedulesModel;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialTextBox2 materialTextBox21;

	private GroupBox groupBox2;

	private MaterialComboBox materialComboBox1;

	private MaterialButton materialButton3;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	public GroupLauncher(WASenderGroupTransModel _wASenderGroupTransModel, WaSenderForm _waSenderForm, SchedulesModel _schedulesModel = null)
	{
		InitializeComponent();
		wASenderGroupTransModel = _wASenderGroupTransModel;
		waSenderForm = _waSenderForm;
		base.Icon = Strings.AppIcon;
		schedulesModel = _schedulesModel;
	}

	private void GroupLauncher_Load(object sender, EventArgs e)
	{
		initLanguages();
		if (wASenderGroupTransModel.messages.Where((MesageModel x) => x != null).Count() >= 2)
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
			wASenderGroupTransModel.IsRotateMessages = false;
		}
		fillData();
	}

	private void fillData()
	{
		materialTextBox21.Text = wASenderGroupTransModel.CampaignName;
		if (wASenderGroupTransModel.IsRotateMessages)
		{
			materialComboBox1.SelectedValue = "2";
		}
		if (schedulesModel != null)
		{
			materialButton1.Enabled = false;
		}
	}

	private void initLanguages()
	{
		Text = Strings.Launch;
		materialTextBox21.Hint = Strings.CampaignName;
		groupBox2.Text = Strings.MultiMessagingMode;
		materialButton1.Text = Strings.StartNow;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		try
		{
			wASenderGroupTransModel.CampaignName = materialTextBox21.Text;
			if (wASenderGroupTransModel.messages.Where((MesageModel x) => x != null).Count() >= 2)
			{
				if (Convert.ToString(materialComboBox1.SelectedValue) == "1")
				{
					wASenderGroupTransModel.IsRotateMessages = false;
				}
				else if (Convert.ToString(materialComboBox1.SelectedValue) == "2")
				{
					wASenderGroupTransModel.IsRotateMessages = true;
				}
			}
			wASenderGroupTransModel.tagAll = false;
		}
		catch (Exception)
		{
		}
		RunGroup runGroup = new RunGroup(wASenderGroupTransModel, waSenderForm);
		waSenderForm.OpenTool(runGroup, runGroup.Text);
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		MessageBox.Show("1) " + Strings.SendAllMessagestoeachnumber + "\n2) " + Strings.RotateMessages + " " + Strings.Randomly + "\n" + Strings.Thisfieldstasdesabledifyouenteredonlyonemessage, Strings.MultiMessagingMode, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		try
		{
			wASenderGroupTransModel.CampaignName = materialTextBox21.Text;
			if (wASenderGroupTransModel.messages.Where((MesageModel x) => x != null).Count() >= 2)
			{
				if (Convert.ToString(materialComboBox1.SelectedValue) == "1")
				{
					wASenderGroupTransModel.IsRotateMessages = false;
				}
				else if (Convert.ToString(materialComboBox1.SelectedValue) == "2")
				{
					wASenderGroupTransModel.IsRotateMessages = true;
				}
			}
			wASenderGroupTransModel.tagAll = false;
		}
		catch (Exception)
		{
		}
		wASenderGroupTransModel.generalSettingsModel = Config.GetSettings();
		DataTable dataTable = new SqLiteBaseRepository().ReadData(getOnlyDefault: true);
		if (dataTable.Rows.Count == 0)
		{
			MessageBox.Show(Strings.IsRTL() ? "أضف حساب واتساب أولاً." : "Add a WhatsApp account first.", Strings.Info, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return;
		}
		string sessionId = dataTable.Rows[0]["sesionId"].ToString();
		wASenderGroupTransModel.sessionId = sessionId;
		ScheduleSingle scheduleSingle = new ScheduleSingle(wASenderGroupTransModel, this, waSenderForm, (schedulesModel == null) ? null : schedulesModel.Id, (schedulesModel == null) ? null : schedulesModel.ScheduleName);
		scheduleSingle.ShowDialog();
		if (waSenderForm != null)
		{
			waSenderForm.clearAllGroup();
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.groupBox2 = new System.Windows.Forms.GroupBox();
		this.materialComboBox1 = new MaterialSkin.Controls.MaterialComboBox();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialCard1.SuspendLayout();
		this.groupBox2.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialButton3);
		this.materialCard1.Controls.Add(this.groupBox2);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(27, 36, 64);
		this.materialCard1.Location = new System.Drawing.Point(16, 16);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(18, 16, 18, 16);
		this.materialCard1.Size = new System.Drawing.Size(546, 244);
		this.materialCard1.TabIndex = 0;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = false;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_schedule_24px;
		this.materialButton2.Location = new System.Drawing.Point(18, 192);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(247, 36);
		this.materialButton2.TabIndex = 10;
		this.materialButton2.Text = "Schedule";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_start_24px;
		this.materialButton1.Location = new System.Drawing.Point(281, 192);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(247, 36);
		this.materialButton1.TabIndex = 9;
		this.materialButton1.Text = "Start NOw";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = null;
		this.materialButton3.Location = new System.Drawing.Point(492, 110);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(36, 36);
		this.materialButton3.TabIndex = 8;
		this.materialButton3.Text = "?";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.groupBox2.BackColor = System.Drawing.Color.White;
		this.groupBox2.Controls.Add(this.materialComboBox1);
		this.groupBox2.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
		this.groupBox2.ForeColor = System.Drawing.Color.FromArgb(26, 35, 126);
		this.groupBox2.Location = new System.Drawing.Point(18, 80);
		this.groupBox2.Name = "groupBox2";
		this.groupBox2.Size = new System.Drawing.Size(458, 96);
		this.groupBox2.TabIndex = 7;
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
		this.materialComboBox1.Size = new System.Drawing.Size(438, 49);
		this.materialComboBox1.StartIndex = 0;
		this.materialComboBox1.TabIndex = 8;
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
		this.materialTextBox21.Size = new System.Drawing.Size(510, 48);
		this.materialTextBox21.TabIndex = 1;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(578, 276);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "GroupLauncher";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GroupLauncher";
		base.Load += new System.EventHandler(GroupLauncher_Load);
		this.materialCard1.ResumeLayout(false);
		this.groupBox2.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}
