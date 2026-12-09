using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Models;
using Newtonsoft.Json;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class ScheduleSingle : MyMaterialPopOp
{
	private WASenderSingleTransModel wASenderSingleTransModel;

	private WASenderGroupTransModel wASenderGroupTransModel;

	private SingleLauncher singleLauncher;

	private WaSenderForm waSenderForm;

	private string jsonString;

	private string scheduleId;

	private string scheduleName = "";

	private GroupLauncher groupLauncher;

	private SchedulesModel schedulesModel;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton materialButton1;

	private Label label1;

	private MaterialLabel materialLabel1;

	private DateTimePicker dateTimePicker1;

	private MaterialTextBox2 materialTextBox21;

	private Label label2;

	private Label label3;

	private Label label4;

	private Label label5;

	public ScheduleSingle(WASenderSingleTransModel _wASenderSingleTransModel, SingleLauncher _singleLauncher, WaSenderForm _waSenderForm, string _scheduleId = null, string _scheduleName = null)
	{
		InitializeComponent();
		wASenderSingleTransModel = _wASenderSingleTransModel;
		scheduleId = _scheduleId;
		scheduleName = _scheduleName;
		singleLauncher = _singleLauncher;
		waSenderForm = _waSenderForm;
		base.Icon = Strings.AppIcon;
		wASenderSingleTransModel.generalSettingsModel = Config.GetSettings();
		materialTextBox21.Text = scheduleName;
	}

	public ScheduleSingle(WASenderGroupTransModel _wASenderGroupTransModel, GroupLauncher _groupLauncher, WaSenderForm _waSenderForm, string _scheduleId = null, string _scheduleName = null)
	{
		InitializeComponent();
		wASenderGroupTransModel = _wASenderGroupTransModel;
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		scheduleId = _scheduleId;
		scheduleName = _scheduleName;
		materialTextBox21.Text = scheduleName;
	}

	private void ScheduleSingle_Load(object sender, EventArgs e)
	{
		initLanguages();
		if (scheduleName != null)
		{
			materialTextBox21.Text = scheduleName;
		}
		dateTimePicker1.Format = DateTimePickerFormat.Custom;
		dateTimePicker1.CustomFormat = "yyyy/MM/dd HH:mm";
	}

	private void initLanguages()
	{
		Text = Strings.ScheduleCampaign;
		label3.Text = Strings.MakesureyourPCwillbeturnONattheScheduleDateandtime;
		materialTextBox21.Hint = Strings.ScheduleName;
		materialLabel1.Text = Strings.ScheduleDateandTime;
		label1.Text = Strings.timein24Hoursformat;
		materialButton1.Text = Strings.ScheduleNow;
		label2.Text = Strings.PleaseNote;
				CustomFormConfig appConfig = CustomFormConfig.LoadConfig();
		label4.Text = Strings.Makesure + " " + (string.IsNullOrWhiteSpace(appConfig.AppName) ? "Yajes Plus" : appConfig.AppName.Trim()) + " " + Strings.isnotRunningonScheduletime;
		label5.Text = Strings.PleasemaintainTenminutesgapbetweenschedules;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		List<SchedulesModel> source = PCUtils.checkSchedule();
		DateTime value = dateTimePicker1.Value;
		bool flag = false;
		string text = "";
		string text2 = "";
		foreach (SchedulesModel item in source.Where((SchedulesModel x) => x.Id != scheduleId).ToList())
		{
			TimeSpan timeSpan = value - item.scheduleDatetime;
			if (timeSpan.TotalMinutes < 10.0 && timeSpan.TotalMinutes > 0.0)
			{
				flag = true;
			}
			text = item.ScheduleName;
			text2 = item.scheduleDatetime.ToShortDateString() + " : " + item.scheduleDatetime.ToShortTimeString();
		}
		if (flag)
		{
			Utils.showAlert(Strings.PleasemaintainTenminutesgapbetweenschedules + "\n " + Strings.Schedule + " '" + text + "' - @ " + text2, Alert.enmType.Error);
			return;
		}
		if (materialTextBox21.Text == "")
		{
			Utils.showAlert(Strings.Pleasegiveanyname, Alert.enmType.Error);
			return;
		}
		if (value < DateTime.Now)
		{
			Utils.showAlert(Strings.Dateandtimeisnotvalid, Alert.enmType.Error);
			return;
		}
		string type = "";
		if (wASenderSingleTransModel != null)
		{
			jsonString = JsonConvert.SerializeObject(wASenderSingleTransModel);
			type = "SINGLE";
		}
		if (wASenderGroupTransModel != null)
		{
			jsonString = JsonConvert.SerializeObject(wASenderGroupTransModel);
			type = "GROUP";
		}
		if (scheduleId != null)
		{
			new SqLiteBaseRepository().UpdateSchedule(scheduleId, materialTextBox21.Text, value, jsonString, type);
			MessageBox.Show(Strings.ScheduleUpdatedSuccessfully, Strings.Success, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			waSenderForm.scheduleAdded(forceRetart: true);
			Close();
		}
		else
		{
			new SqLiteBaseRepository().InsertSchedule(materialTextBox21.Text, value, jsonString, type);
			MessageBox.Show(Strings.CampaignScheduledSuccessfully, Strings.Success, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			waSenderForm.scheduleAdded(forceRetart: true);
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
		this.label4 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.label1 = new System.Windows.Forms.Label();
		this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
		this.dateTimePicker1 = new System.Windows.Forms.DateTimePicker();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.label5 = new System.Windows.Forms.Label();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.label5);
		this.materialCard1.Controls.Add(this.label4);
		this.materialCard1.Controls.Add(this.label3);
		this.materialCard1.Controls.Add(this.label2);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.label1);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.dateTimePicker1);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 93);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(536, 361);
		this.materialCard1.TabIndex = 1;
		this.label4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label4.AutoSize = true;
		this.label4.ForeColor = System.Drawing.Color.Red;
		this.label4.Location = new System.Drawing.Point(17, 305);
		this.label4.Name = "label4";
		this.label4.Size = new System.Drawing.Size(50, 17);
		this.label4.TabIndex = 7;
		this.label4.Text = "Note 2";
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label3.AutoSize = true;
		this.label3.ForeColor = System.Drawing.Color.Red;
		this.label3.Location = new System.Drawing.Point(17, 275);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(419, 17);
		this.label3.TabIndex = 6;
		this.label3.Text = "Make sure your PC will be turn ON at the Schedule Date and time";
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(17, 247);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(89, 17);
		this.label2.TabIndex = 5;
		this.label2.Text = "Please Note ";
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_schedule_24px;
		this.materialButton1.Location = new System.Drawing.Point(308, 206);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(211, 36);
		this.materialButton1.TabIndex = 4;
		this.materialButton1.Text = "Schedule Now";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoSize = true;
		this.label1.ForeColor = System.Drawing.Color.Gray;
		this.label1.Location = new System.Drawing.Point(354, 145);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(165, 17);
		this.label1.TabIndex = 3;
		this.label1.Text = "(time in 24 Hours format)";
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Depth = 0;
		this.materialLabel1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(15, 109);
		this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(174, 19);
		this.materialLabel1.TabIndex = 2;
		this.materialLabel1.Text = "Schedule Date and Time";
		this.dateTimePicker1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.dateTimePicker1.Location = new System.Drawing.Point(319, 109);
		this.dateTimePicker1.Name = "dateTimePicker1";
		this.dateTimePicker1.Size = new System.Drawing.Size(200, 22);
		this.dateTimePicker1.TabIndex = 1;
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Schedule Name";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(18, 18);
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
		this.materialTextBox21.Size = new System.Drawing.Size(501, 48);
		this.materialTextBox21.TabIndex = 0;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label5.AutoSize = true;
		this.label5.ForeColor = System.Drawing.Color.Red;
		this.label5.Location = new System.Drawing.Point(17, 330);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(50, 17);
		this.label5.TabIndex = 8;
		this.label5.Text = "Note 3";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(570, 471);
		base.Controls.Add(this.materialCard1);
		base.Name = "ScheduleSingle";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Schedule Campaign";
		base.Load += new System.EventHandler(ScheduleSingle_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
