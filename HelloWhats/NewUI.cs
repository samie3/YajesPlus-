using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Newtonsoft.Json;
using OfficeOpenXml;
using HelloWhats.Alerts;
using HelloWhats.Model;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class NewUI : UserControl
{
	private Logger logger;

	private GeneralSettingsModel generalSettingsModel;

	private InitStatusEnum initStatusEnum;

	private List<GMapGlobal> inputs;

	private Browser b;

	private GmExtractorForm gmExtractorForm;

	private bool isStop;

	private bool isManuallyStopped;

	private List<_DataItem_GoogleMap> allData = new List<_DataItem_GoogleMap>();

	private int totalCounter;

	private bool isGebaEamilIEnd;

	private IContainer components;

	private Label label5;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private MaterialCheckbox materialCheckbox1;

	private SaveFileDialog savesampleExceldialog;

	private Label label1;

	private Label label2;

	private Label lblRunStatus;

	private Label label7;

	private MaterialCard materialCard3;

	private MaterialButton materialButton2;

	private MaterialButton materialButton1;

	private MaterialCard materialCard1;

	private DataGridView dataGridView1;

	private Label lblInitStatus;

	private MaterialCard materialCard2;

	private MaterialButton materialButton3;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn Org_Name;

	private DataGridViewTextBoxColumn mobilenumber;

	private DataGridViewTextBoxColumn reviewCount;

	private DataGridViewTextBoxColumn Rating;

	private DataGridViewTextBoxColumn category;

	private DataGridViewTextBoxColumn address;

	private DataGridViewTextBoxColumn website;

	private DataGridViewTextBoxColumn EmailID;

	private DataGridViewTextBoxColumn Latitude;

	private DataGridViewTextBoxColumn Longitude;

	private DataGridViewTextBoxColumn State;

	private DataGridViewTextBoxColumn City;

	private PictureBox pictureBox1;

	private PictureBox pictureBox2;

	private MaterialButton materialButton4;

	private MaterialButton materialButton5;

	public NewUI(GmExtractorForm _gmExtractorForm)
	{
		InitializeComponent();
		gmExtractorForm = _gmExtractorForm;
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		InputDialog inputDialog = new InputDialog(this);
		inputDialog.ShowDialog();
	}

	private void NewUI_Load(object sender, EventArgs e)
	{
		initLanguage();
		logger = new Logger("GMAPExtractor");
		init();
	}

	public void InputReturnList(List<GMapGlobal> _inputs)
	{
		inputs = _inputs;
		InputReturn(inputs[0].searchQuery);
	}

	public void InputReturn(string searchTurm)
	{
		logger.WriteLog("btnInitWA_Click");
		ChangeInitStatus(InitStatusEnum.Initialising);
		string text = "https://www.google.com/search?q=Software%20companies%20in%20pune&tbm=lcl&hl=en#rlfi=hd:;si:;mv:[[18.5606616,73.9491173],[18.4697754,73.7824466]];tbs:lrf:!1m4!1u3!2m2!3m1!1e1!1m4!1u2!2m2!2m1!1e1!2m1!1e2!2m1!1e3!3sIAE,lf:1,lf_ui:2";
		string text2 = "https://www.google.com/maps/search/" + Uri.EscapeDataString(searchTurm) + "/";
		registerBrowser();
	}

	private void registerBrowser()
	{
		if (b == null)
		{
			b = new Browser();
			b.url = "https://www.google.com/maps/";
			b.scollDelay = ((generalSettingsModel.scollDelay == 0) ? 4 : generalSettingsModel.scollDelay);
			b.isGmap = true;
			b.Show();
			b.browserCloseEvent += b_browserCloseEvent;
			b.browserWAPI_InjectedEvent += b_browserWAPI_InjectedEvent;
			b.browserWAPI_do_Counter_increment += b_browserWAPI_do_Counter_increment;
			b.on_DataItem_GoogleMap += b_on_DataItem_GoogleMap;
		}
	}

	private void b_on_DataItem_GoogleMap(Browser arg1, _DataItem_GoogleMap arg2)
	{
		addtoRow(arg2);
	}

	private void b_browserWAPI_do_Counter_increment(object sender, EventArgs e)
	{
		doCounerIncremet();
	}

	private void b_browserWAPI_InjectedEvent(object sender, EventArgs e)
	{
		DoneInit();
	}

	private void b_browserCloseEvent(object sender, EventArgs e)
	{
		b = null;
		ChangeInitStatus(InitStatusEnum.Stopped);
	}

	public void closeBroser()
	{
		if (b != null)
		{
			b.Close();
		}
	}

	public void DoneInit()
	{
		ChangeInitStatus(InitStatusEnum.Initialised);
	}

	private void initLanguage()
	{
		getSelectedLanguage();
		materialLabel2.Text = Strings.Clickbellowbuttontoopenbrowser;
		label5.Text = Strings.Status;
		materialButton1.Text = Strings.StartGrabbing;
		btnInitWA.Text = Strings.Start;
		materialButton2.Text = Strings.Stop;
		materialButton3.Text = Strings.Export;
		label2.Text = Strings.Count;
		dataGridView1.Columns[0].HeaderText = "#";
		dataGridView1.Columns[1].HeaderText = Strings.BusinessName;
		dataGridView1.Columns[2].HeaderText = Strings.MobileNumber;
		dataGridView1.Columns[3].HeaderText = Strings.ReviewCount;
		dataGridView1.Columns[4].HeaderText = Strings.RatingCount;
		dataGridView1.Columns[5].HeaderText = Strings.Catagory;
		dataGridView1.Columns[6].HeaderText = Strings.Address;
		dataGridView1.Columns[7].HeaderText = Strings.Website;
		dataGridView1.Columns[8].HeaderText = Strings.EmailId;
		dataGridView1.Columns[9].HeaderText = Strings.latitude;
		dataGridView1.Columns[10].HeaderText = Strings.longitude;
		dataGridView1.Columns[11].HeaderText = Strings.State;
		dataGridView1.Columns[12].HeaderText = Strings.City;
		materialCheckbox1.Text = Strings.GrabEmailIdaftercompletinfetchingalldata;
		materialButton4.Text = Strings.ImportNumbers;
		materialButton5.Text = Strings.ExportNumbersOnly;
	}

	public void addtoRow(_DataItem_GoogleMap data)
	{
		dataGridView1.Rows.Add(dataGridView1.Rows.Count, data.Business_name, data.Phone, data.Review, data.Rating, data.Category, data.Address, data.Website_url, "", data.Lat, data.Long, data.State, data.City);
		allData.Add(data);
		label1.Text = (dataGridView1.Rows.Count - 1).ToString();
		dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
	}

	private void getSelectedLanguage()
	{
		string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
		if (!File.Exists(generalSettingsFilePath))
		{
			File.Create(generalSettingsFilePath).Close();
		}
		this.generalSettingsModel = new GeneralSettingsModel();
		this.generalSettingsModel.selectedLanguage = "English";
		try
		{
			string value = "";
			using (StreamReader streamReader = new StreamReader(generalSettingsFilePath))
			{
				value = streamReader.ReadToEnd();
			}
			GeneralSettingsModel generalSettingsModel = JsonConvert.DeserializeObject<GeneralSettingsModel>(value);
			if (generalSettingsModel != null)
			{
				this.generalSettingsModel = generalSettingsModel;
			}
			if (this.generalSettingsModel.selectedLanguage == null || this.generalSettingsModel.selectedLanguage == "")
			{
				this.generalSettingsModel.selectedLanguage = "English";
			}
			Strings.selectedLanguage = this.generalSettingsModel.selectedLanguage;
		}
		catch (Exception)
		{
		}
	}

	private void init()
	{
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		logger.WriteLog("ChangeInitStatus = " + _initStatus);
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
			return;
		}
		dataGridView1.Rows.Clear();
		allData = new List<_DataItem_GoogleMap>();
		label1.Text = "0";
		StartCapturing();
		isManuallyStopped = false;
	}

	private void StartCapturing()
	{
		totalCounter = 0;
		b.start(inputs[totalCounter].searchQuery);
		ChangeCampStatus(CampaignStatusEnum.Running);
	}

	public void doCounerIncremet()
	{
		totalCounter++;
		if (inputs.Count() > totalCounter)
		{
			b.start(inputs[totalCounter].searchQuery);
			return;
		}
		if (b != null)
		{
			b.Close();
		}
		if (materialCheckbox1.Checked && !isManuallyStopped)
		{
			isGebaEamilIEnd = false;
			startcheckingEMailIds();
			ChangeCampStatus(CampaignStatusEnum.GettingEmailIds);
		}
		else
		{
			ChangeCampStatus(CampaignStatusEnum.Finish);
		}
	}

	private async void startcheckingEMailIds()
	{
		int _counter = 0;
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			if (!isManuallyStopped && !isGebaEamilIEnd)
			{
				if (item.Cells[7].Value != null)
				{
					dataGridView1.CurrentCell = item.Cells[8];
					string text = await EmailExtractor.GetEmailAsync(item.Cells[7].Value.ToString());
					allData[_counter].Email = text;
					item.Cells[8].Value = text;
				}
				_counter++;
				label1.Text = _counter + " / " + dataGridView1.Rows.Count;
			}
		}
		ChangeCampStatus(CampaignStatusEnum.Finish);
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		isManuallyStopped = true;
		isStop = true;
		if (b != null)
		{
			b.stop();
			b.Close();
		}
		isGebaEamilIEnd = true;
	}

	public void b_Closed()
	{
		isStop = true;
		ChangeInitStatus(InitStatusEnum.Stopped);
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData" + Guid.NewGuid().ToString() + ".json");
		string text2 = text.ToString();
		string contents = JsonConvert.SerializeObject(allData.ToArray(), Formatting.Indented);
		File.WriteAllText(text2, contents);
		savesampleExceldialog.FileName = "GMapData.json";
		savesampleExceldialog.Filter = "JSON file (*.json)|*.json";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".json") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".json"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.Name;
			excelWorksheet.Cells[1, 2].Value = Strings.MobileNumber;
			excelWorksheet.Cells[1, 3].Value = Strings.ReviewCount;
			excelWorksheet.Cells[1, 4].Value = Strings.RatingCount;
			excelWorksheet.Cells[1, 5].Value = Strings.Catagory;
			excelWorksheet.Cells[1, 6].Value = Strings.Address;
			excelWorksheet.Cells[1, 7].Value = Strings.Website;
			excelWorksheet.Cells[1, 8].Value = Strings.EmailId;
			excelWorksheet.Cells[1, 9].Value = Strings.latitude;
			excelWorksheet.Cells[1, 10].Value = Strings.longitude;
			excelWorksheet.Cells[1, 11].Value = Strings.State;
			excelWorksheet.Cells[1, 12].Value = Strings.City;
			for (int i = 0; i < allData.Count(); i++)
			{
				excelWorksheet.Cells[i + 2, 1].Value = allData[i].Business_name;
				excelWorksheet.Cells[i + 2, 2].Value = allData[i].Phone;
				excelWorksheet.Cells[i + 2, 3].Value = allData[i].Review;
				excelWorksheet.Cells[i + 2, 4].Value = allData[i].Rating;
				excelWorksheet.Cells[i + 2, 5].Value = allData[i].Category;
				excelWorksheet.Cells[i + 2, 6].Value = allData[i].Address;
				excelWorksheet.Cells[i + 2, 7].Value = allData[i].Website_url;
				excelWorksheet.Cells[i + 2, 8].Value = allData[i].Email;
				excelWorksheet.Cells[i + 2, 9].Value = allData[i].Lat;
				excelWorksheet.Cells[i + 2, 10].Value = allData[i].Long;
				excelWorksheet.Cells[i + 2, 11].Value = allData[i].State;
				excelWorksheet.Cells[i + 2, 12].Value = allData[i].City;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "GMapData.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void materialButton5_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData_Numbers" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.MobileNumber;
			int num = 0;
			for (int i = 0; i < allData.Count(); i++)
			{
				if (allData[i].Phone != "")
				{
					excelWorksheet.Cells[num + 2, 1].Value = allData[i].Phone;
					num++;
				}
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "GMapData.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void materialButton4_Click_1(object sender, EventArgs e)
	{
		List<GMapModel> list = new List<GMapModel>();
		foreach (_DataItem_GoogleMap allDatum in allData)
		{
			list.Add(new GMapModel
			{
				mobilenumber = allDatum.Phone
			});
		}
		gmExtractorForm.importNumbers(list);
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
		this.label5 = new System.Windows.Forms.Label();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.label1 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Org_Name = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.mobilenumber = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.reviewCount = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Rating = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.category = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.address = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.website = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.EmailID = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Latitude = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Longitude = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.State = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.City = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton5 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		base.SuspendLayout();
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(741, 66);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(148, 33);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(249, 18);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "CLick bellow button to open browser";
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(138, 24);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(360, 37);
		this.materialCheckbox1.TabIndex = 19;
		this.materialCheckbox1.Text = "Grab Email Id after completin fetching all data";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoSize = true;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(803, 78);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(17, 17);
		this.label1.TabIndex = 17;
		this.label1.Text = "0";
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(741, 76);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(45, 17);
		this.label2.TabIndex = 16;
		this.label2.Text = "Count";
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(803, 44);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 14;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(741, 44);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 13;
		this.label7.Text = "Status";
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Controls.Add(this.materialCheckbox1);
		this.materialCard3.Controls.Add(this.label1);
		this.materialCard3.Controls.Add(this.label2);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(17, 188);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.Size = new System.Drawing.Size(1024, 142);
		this.materialCard3.TabIndex = 30;
		this.pictureBox2.Image = HelloWhats.Properties.Resources.nn2;
		this.pictureBox2.Location = new System.Drawing.Point(29, 24);
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(77, 78);
		this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox2.TabIndex = 20;
		this.pictureBox2.TabStop = false;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_manual_48px2;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(418, 78);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(247, 36);
		this.materialButton2.TabIndex = 15;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_play_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(135, 78);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(247, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Start Grabbing";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 348);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(1024, 401);
		this.materialCard1.TabIndex = 31;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.Org_Name, this.mobilenumber, this.reviewCount, this.Rating, this.category, this.address, this.website, this.EmailID, this.Latitude, this.Longitude, this.State, this.City);
		this.dataGridView1.Location = new System.Drawing.Point(17, 16);
		this.dataGridView1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(987, 368);
		this.dataGridView1.TabIndex = 0;
		this.Column1.HeaderText = "#";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.Org_Name.HeaderText = "Name";
		this.Org_Name.Name = "Org_Name";
		this.Org_Name.ReadOnly = true;
		this.mobilenumber.HeaderText = "Mobile Number";
		this.mobilenumber.Name = "mobilenumber";
		this.mobilenumber.ReadOnly = true;
		this.reviewCount.HeaderText = "Review Count";
		this.reviewCount.Name = "reviewCount";
		this.reviewCount.ReadOnly = true;
		this.Rating.HeaderText = "Rating";
		this.Rating.Name = "Rating";
		this.Rating.ReadOnly = true;
		this.category.HeaderText = "Category";
		this.category.Name = "category";
		this.category.ReadOnly = true;
		this.address.HeaderText = "Address";
		this.address.Name = "address";
		this.address.ReadOnly = true;
		this.website.HeaderText = "Website";
		this.website.Name = "website";
		this.website.ReadOnly = true;
		this.EmailID.HeaderText = "EmailID";
		this.EmailID.Name = "EmailID";
		this.EmailID.ReadOnly = true;
		this.Latitude.HeaderText = "Latitude";
		this.Latitude.Name = "Latitude";
		this.Latitude.ReadOnly = true;
		this.Longitude.HeaderText = "Longitude";
		this.Longitude.Name = "Longitude";
		this.Longitude.ReadOnly = true;
		this.State.HeaderText = "State";
		this.State.Name = "State";
		this.State.ReadOnly = true;
		this.City.HeaderText = "City";
		this.City.Name = "City";
		this.City.ReadOnly = true;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(803, 66);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(17, 41);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.Size = new System.Drawing.Size(1024, 130);
		this.materialCard2.TabIndex = 29;
		this.pictureBox1.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(29, 24);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(77, 78);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 8;
		this.pictureBox1.TabStop = false;
		this.btnInitWA.AutoSize = false;
		this.btnInitWA.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnInitWA.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInitWA.Depth = 0;
		this.btnInitWA.HighEmphasis = true;
		this.btnInitWA.Icon = HelloWhats.Properties.Resources.icons8_play_24px;
		this.btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(148, 66);
		this.btnInitWA.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnInitWA.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInitWA.Size = new System.Drawing.Size(247, 36);
		this.btnInitWA.TabIndex = 1;
		this.btnInitWA.Text = "Start";
		this.btnInitWA.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnInitWA.UseAccentColor = false;
		this.btnInitWA.UseVisualStyleBackColor = true;
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton3.Location = new System.Drawing.Point(721, 795);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(320, 36);
		this.materialButton3.TabIndex = 32;
		this.materialButton3.Text = "Export Excel";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton4.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton4.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton4.Location = new System.Drawing.Point(435, 795);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(271, 36);
		this.materialButton4.TabIndex = 33;
		this.materialButton4.Text = "Import numbers ";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click_1);
		this.materialButton5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton5.Depth = 0;
		this.materialButton5.HighEmphasis = true;
		this.materialButton5.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton5.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton5.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton5.Location = new System.Drawing.Point(65, 795);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton5.Size = new System.Drawing.Size(349, 36);
		this.materialButton5.TabIndex = 34;
		this.materialButton5.Text = "Export Numbers Only";
		this.materialButton5.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton5.UseAccentColor = false;
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.Controls.Add(this.materialButton5);
		base.Controls.Add(this.materialButton4);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialButton3);
		base.Name = "NewUI";
		base.Size = new System.Drawing.Size(1059, 873);
		base.Load += new System.EventHandler(NewUI_Load);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		base.ResumeLayout(false);
	}
}
