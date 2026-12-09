#define DEBUG
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using OfficeOpenXml;
using OpenQA.Selenium;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class GrabGroupActiveMembers : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private CampaignStatusEnum campaignStatusEnum;

	private WaSenderForm waSenderForm;

	private Logger logger;

	private System.Windows.Forms.Timer timerRunner;

	private static List<ActiveMemberModel> activeMembersMain = new List<ActiveMemberModel>();

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private List<WAPI_GroupModel> wAPI_GroupModel;

	private WAPI_GroupModel wAPI_SelectedGroup;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private int retryAttempt;

	private static bool isStoped = false;

	private static List<ActiveMemberModel> activeMembers = new List<ActiveMemberModel>();

	private IContainer components;

	private MaterialCard materialCard3;

	private Label materialLabel1;

	private MaterialButton materialButton1;

	private PictureBox pictureBox2;

	private MaterialCard materialCard2;

	private Label lblInitStatus;

	private Label label5;

	private PictureBox pictureBox1;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private SaveFileDialog savesampleExceldialog;

	private MaterialButton materialButton2;

	private Label lblRunStatus;

	private Label label7;

	private MaterialCard materialCard1;

	private Label label1;

	private Label lbltotalfoundCount;

	private MaterialButton materialButton3;

	public GrabGroupActiveMembers(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		generalSettingsModel = Config.GetSettings();
		logger = new Logger("GrabAcriveMembers");
		if (Utils.Driver != null && generalSettingsModel.browserType == 1)
		{
			Utils.SetDriver();
			driver = Utils.Driver;
			initWA();
		}
		activeMembersMain = new List<ActiveMemberModel>();
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
			initWABrowser();
		}
		_testClass = Utils.testClass;
		_testClass.OnUpdateStatus += _testClass_OnUpdateStatus;
	}

	private void initWABrowser()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
		retryAttempt = 0;
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
		}
		else
		{
			browser = new WaSenderBrowser();
			Utils.waSenderBrowser = browser;
			browser.Show();
		}
		checkQRScanDoneBrowser();
	}

	private void checkQRScanDoneBrowser()
	{
		Thread.Sleep(1000);
		logger.WriteLog("checkQRScanDone");
		timerInitChecker = new System.Windows.Forms.Timer();
		timerInitChecker.Interval = 1000;
		timerInitChecker.Tick += timerInitChecker_Tick;
		timerInitChecker.Start();
	}

	private void _testClass_OnUpdateStatus(object sender, ProgressEventArgs e)
	{
		ChangeInitStatus(InitStatusEnum.Stopped);
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void initWA()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
		try
		{
			ReadOnlyCollection<string> windowHandles = driver.WindowHandles;
		}
		catch (Exception)
		{
			try
			{
				Utils.Driver = null;
				Utils.SetDriver();
				driver = Utils.Driver;
			}
			catch (Exception ex2)
			{
				if (ex2.Message.Contains("The specified executable is not a valid application for this OS platform"))
				{
					if (generalSettingsModel.browserType == 2)
					{
						MessageBox.Show(Strings.MSEdgeDriversarenotDownloadedProperly, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
					}
					if (generalSettingsModel.browserType == 1)
					{
						MessageBox.Show(Strings.ChromeDriversarenotDownloadedProperly, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
					}
				}
			}
		}
		try
		{
			if (driver == null)
			{
				Utils.SetDriver();
				driver = Utils.Driver;
			}
		}
		catch (Exception ex3)
		{
			ChangeInitStatus(InitStatusEnum.Unable);
			if (ex3.Message.Contains("session not created"))
			{
				DialogResult dialogResult = MessageBox.Show("Your Chrome Driver and Google Chrome Version Is not same, Click 'Yes botton' to Update it from Settings ", "Error ", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Hand);
				if (dialogResult == DialogResult.Yes)
				{
					Hide();
					waSenderForm.Show();
					GeneralSettings generalSettings = new GeneralSettings();
					generalSettings.ShowDialog();
				}
			}
			else if (ex3.Message.Contains("invalid argument: user data directory is already in use"))
			{
				_Config.KillChromeDriverProcess();
				MaterialSnackBar materialSnackBar = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
				materialSnackBar.Show(this);
			}
		}
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void init()
	{
		ChangeInitStatus(InitStatusEnum.NotInitialised);
	}

	private void initTimer()
	{
		timerRunner = new System.Windows.Forms.Timer();
		timerRunner.Interval = 1000;
		timerRunner.Tick += timerRunnerChecker_Tick;
		timerRunner.Start();
	}

	public void timerRunnerChecker_Tick(object sender, EventArgs e)
	{
		if (!isStoped)
		{
			lbltotalfoundCount.Text = (activeMembersMain.Count() + activeMembers.Count()).ToString();
		}
	}

	private void checkQRScanDone()
	{
		timerInitChecker = new System.Windows.Forms.Timer();
		timerInitChecker.Interval = 1000;
		timerInitChecker.Tick += timerInitChecker_Tick;
		timerInitChecker.Start();
	}

	public async void timerInitChecker_Tick(object sender, EventArgs e)
	{
		if (generalSettingsModel.browserType == 1)
		{
			try
			{
				if (Utils.isWaLoaded(driver))
				{
					ChangeInitStatus(InitStatusEnum.Initialised);
					timerInitChecker.Stop();
					Activate();
				}
				return;
			}
			catch (Exception ex)
			{
				ChangeInitStatus(InitStatusEnum.Unable);
				timerInitChecker.Stop();
				logger.WriteLog(ex.Message);
				logger.WriteLog(ex.StackTrace);
				return;
			}
		}
		if (generalSettingsModel.browserType != 2)
		{
			return;
		}
		try
		{
			WebView2 activeWebView = Utils.GetActiveWebView(browser);
			if (await WPPHelper.isWaInited(activeWebView))
			{
				ChangeInitStatus(InitStatusEnum.Initialised);
				timerInitChecker.Stop();
				initBackgroundWorker();
				Activate();
			}
		}
		catch (Exception)
		{
			if (retryAttempt == 5)
			{
				retryAttempt = 0;
				timerInitChecker.Stop();
			}
			else
			{
				retryAttempt++;
				Debug.WriteLine("Retry attempt ." + retryAttempt);
				Thread.Sleep(1000);
			}
		}
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		if (generalSettingsModel.browserType == 1)
		{
			ChangeInitStatus(InitStatusEnum.Initialising);
			logger.WriteLog("ChangeInitStatus");
			try
			{
				initWA();
				checkQRScanDone();
				return;
			}
			catch (Exception ex)
			{
				logger.WriteLog(ex.Message);
				logger.WriteLog(ex.StackTrace);
				ChangeInitStatus(InitStatusEnum.Unable);
				string text = "";
				if (ex.Message.Contains("session not created"))
				{
					DialogResult dialogResult = MessageBox.Show("Your Chrome Driver and Google Chrome Version Is not same, Click 'Yes botton' to Update it from Settings", "Error ", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Hand);
					if (dialogResult == DialogResult.Yes)
					{
						Hide();
						waSenderForm.Show();
						GeneralSettings generalSettings = new GeneralSettings();
						generalSettings.ShowDialog();
					}
				}
				else if (ex.Message.Contains("invalid argument: user data directory is already in use"))
				{
					_Config.KillChromeDriverProcess();
					MaterialSnackBar materialSnackBar = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
					materialSnackBar.Show(this);
				}
				return;
			}
		}
		if (generalSettingsModel.browserType == 2)
		{
			initWABrowser();
		}
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	public async Task<List<WAPI_GroupModel>> getGroups()
	{
		new List<WAPI_GroupModel>();
		WebView2 wv = Utils.GetActiveWebView(browser);
		if (!(await WPPHelper.isWPPinjected(wv)))
		{
			await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
			Thread.Sleep(1000);
		}
		pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
		await WPPHelper.isListReady(wv);
		pgbar.materialLabel1.Text = Strings.fetchingdata;
		return await WPPHelper.getMyGroups(wv);
	}

	private async void materialButton1_Click(object sender, EventArgs e)
	{
		isStoped = false;
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			logger.WriteLog("!InitStatusEnum.Initialised");
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
			if (generalSettingsModel.browserType == 1)
			{
				activeMembersMain = new List<ActiveMemberModel>();
				pgbar = new Progressbar();
				pgbar.Show();
				wAPI_GroupModel = await getGroupsChrome();
				pgbar.Hide();
				ChooseGroup chooseGroup = new ChooseGroup(this, wAPI_GroupModel);
				chooseGroup.Show();
			}
			else if (generalSettingsModel.browserType == 2)
			{
				activeMembersMain = new List<ActiveMemberModel>();
				pgbar = new Progressbar();
				pgbar.Show();
				wAPI_GroupModel = await getGroups();
				pgbar.Hide();
				ChooseGroup chooseGroup2 = new ChooseGroup(this, wAPI_GroupModel);
				chooseGroup2.Show();
			}
		}
	}

	private async Task<List<WAPI_GroupModel>> getGroupsChrome()
	{
		new List<WAPI_GroupModel>();
		if (!WAPIHelper.IsWAPIInjected(driver))
		{
			ProjectCommon.injectWapi(driver);
		}
		pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
		await WAPIHelper.isListReady(driver);
		pgbar.materialLabel1.Text = Strings.fetchingdata;
		return await WAPIHelper.getMyGroups(driver);
	}

	public void ReturnBack(WAPI_GroupModel index)
	{
		wAPI_SelectedGroup = index;
		if (wAPI_SelectedGroup != null)
		{
			initBackgroundWorker();
			worker.RunWorkerAsync();
			initTimer();
			ChangeCampStatus(CampaignStatusEnum.Running);
			campaignStatusEnum = CampaignStatusEnum.Running;
		}
	}

	private void GrabGroupActiveMembers_Load(object sender, EventArgs e)
	{
		init();
		InitLanguage();
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
		Task.Factory.StartNew(delegate
		{
			Thread.Sleep(100);
			Invoke((Action)delegate
			{
				CheckForActivation();
			});
		});
	}

	private void CheckForActivation()
	{
		pgbar = new Progressbar();
		backgroundWorker_productChecker = new BackgroundWorker();
		backgroundWorker_productChecker.DoWork += backgroundWorker_productChecker_DoWork;
		backgroundWorker_productChecker.RunWorkerCompleted += backgroundWorker2_RunWorkerCompleted;
		backgroundWorker_productChecker.RunWorkerAsync();
	}

	private void backgroundWorker2_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		pgbar.Close();
		if (e.Cancelled)
		{
			MessageBox.Show("Operation was canceled");
			return;
		}
		if (e.Error != null)
		{
			MessageBox.Show("Operation was canceled");
			return;
		}
		try
		{
			if (!(bool)e.Result)
			{
				MessageBox.Show(Strings.ProductIsNotActivated, Strings.ProductIsNotActivated, MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}
		catch (Exception)
		{
		}
	}

	private void backgroundWorker_productChecker_DoWork(object sender, DoWorkEventArgs e)
	{
		e.Result = CheckForActivationInternal();
	}

	private bool CheckForActivationInternal()
	{
		try
		{
			if (generalSettingsModel.browserType == 1)
			{
				WAPIHelper.CheckExecutingAssembly();
				return true;
			}
			WPPHelper.CheckExecutingAssembly();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void InitLanguage()
	{
		Text = Strings.GrabActiveGroupMembers;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourmobile;
		materialLabel1.Text = Strings.OpenanyGroupchatClickbuttonbellow;
		btnInitWA.Text = Strings.ClicktoInitiate;
		materialButton1.Text = Strings.StartGrabbing;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		materialButton2.Text = Strings.Stop;
		label1.Text = Strings.TotalFound;
		materialButton3.Text = Strings.Export;
		if (RightToLeft == System.Windows.Forms.RightToLeft.Yes)
		{
			materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
			materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
			btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
			materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
		}
	}

	private void GrabGroupActiveMembers_FormClosing(object sender, FormClosingEventArgs e)
	{
		waSenderForm.formReturn(success: true);
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		if (campaignStatusEnum == CampaignStatusEnum.Running)
		{
			isStoped = true;
			timerRunner.Stop();
			ChangeCampStatus(CampaignStatusEnum.Stopped);
			campaignStatusEnum = CampaignStatusEnum.Stopped;
			activeMembersMain.AddRange(activeMembers);
			activeMembers = new List<ActiveMemberModel>();
		}
	}

	private void initBackgroundWorker()
	{
		worker = new BackgroundWorker();
		worker.WorkerReportsProgress = true;
		worker.WorkerSupportsCancellation = true;
		worker.DoWork += worker_DoWork;
		worker.RunWorkerCompleted += worker_RunWorkerCompleted;
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		if (campaignStatusEnum == CampaignStatusEnum.Running)
		{
			isStoped = true;
			timerRunner.Stop();
			ChangeCampStatus(CampaignStatusEnum.Finish);
			campaignStatusEnum = CampaignStatusEnum.Finish;
			activeMembersMain.AddRange(activeMembers);
			lbltotalfoundCount.Text = activeMembersMain.Count().ToString();
			activeMembers = new List<ActiveMemberModel>();
		}
	}

	private async void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		Thread.Sleep(1000);
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			try
			{
				activeMembers = await WAPIHelper.getChatAndCount(driver, wAPI_SelectedGroup.GroupId);
				return;
			}
			catch (Exception)
			{
				return;
			}
		}
		if (generalSettingsModel.browserType == 2)
		{
			browser.Invoke((MethodInvoker)delegate
			{
				wv = Utils.GetActiveWebView(browser);
			});
			if (!(await WPPHelper.isWPPinjectedAsync(wv)))
			{
				await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
				Thread.Sleep(1000);
			}
			try
			{
				activeMembers = await WPPHelper.getChatAndCount(wv, wAPI_SelectedGroup.GroupId);
			}
			catch (Exception)
			{
			}
		}
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		if (campaignStatusEnum != CampaignStatusEnum.Stopped && campaignStatusEnum != CampaignStatusEnum.Finish)
		{
			return;
		}
		if (activeMembersMain.Count() == 0)
		{
			Utils.showAlert(Strings.Nothingtoexport, Alert.enmType.Warning);
			logger.WriteLog("Nothing to export");
			return;
		}
		string currentName = "Multiple_Group";
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, Utils.sanitizeFileName(currentName) + "_Members_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("MemberListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = "Contact Name";
			excelWorksheet.Cells[1, 2].Value = "Total Messages";
			int num = 1;
			IEnumerable<ActiveMemberModel> source = from x in activeMembersMain
				group x by x.number into y
				select y.First();
			foreach (ActiveMemberModel item in source.OrderByDescending((ActiveMemberModel x) => x.count))
			{
				excelWorksheet.Cells[num + 1, 1].Value = AutomationCommon.GetNumbers(item.number);
				excelWorksheet.Cells[num + 1, 2].Value = activeMembersMain.Where((ActiveMemberModel x) => x.number == item.number).Count();
				num++;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = Utils.sanitizeFileName(currentName) + "_Active_Members.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GrabGroupActiveMembers));
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.lbltotalfoundCount = new System.Windows.Forms.Label();
		this.label1 = new System.Windows.Forms.Label();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.materialCard1.SuspendLayout();
		base.SuspendLayout();
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Controls.Add(this.materialLabel1);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(17, 163);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard3.Size = new System.Drawing.Size(1024, 130);
		this.materialCard3.MinimumSize = new System.Drawing.Size(1024, 130);
		this.materialCard3.TabIndex = 11;
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.AutoEllipsis = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(894, 68);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 15;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.AutoEllipsis = true;
		this.label7.Location = new System.Drawing.Point(831, 68);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 14;
		this.label7.Text = "Status";
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_manual_48px1;
		this.materialButton2.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(436, 58);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(247, 36);
		this.materialButton2.TabIndex = 13;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.ForeColor = System.Drawing.Color.Black;
		this.materialLabel1.Location = new System.Drawing.Point(148, 29);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(291, 18);
		this.materialLabel1.TabIndex = 12;
		this.materialLabel1.Text = "Open any Group chat && Click button bellow";
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_software_installer_24px;
		this.materialButton1.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(148, 58);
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
		this.pictureBox2.Image = HelloWhats.Properties.Resources.nn2;
		this.pictureBox2.Location = new System.Drawing.Point(21, 17);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(78, 78);
		this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox2.TabIndex = 4;
		this.pictureBox2.TabStop = false;
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(17, 16);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(1024, 130);
		this.materialCard2.MinimumSize = new System.Drawing.Size(1024, 130);
		this.materialCard2.TabIndex = 10;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(894, 56);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(831, 56);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.pictureBox1.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(21, 33);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(78, 78);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 3;
		this.pictureBox1.TabStop = false;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(148, 33);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(369, 18);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "Initiate WhatsApp && Scane QR Code from yourr mobile";
		this.btnInitWA.AutoSize = false;
		this.btnInitWA.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnInitWA.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInitWA.Depth = 0;
		this.btnInitWA.HighEmphasis = true;
		this.btnInitWA.Icon = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(148, 67);
		this.btnInitWA.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnInitWA.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInitWA.Size = new System.Drawing.Size(247, 36);
		this.btnInitWA.TabIndex = 1;
		this.btnInitWA.Text = "Click to Initiate";
		this.btnInitWA.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnInitWA.UseAccentColor = false;
		this.btnInitWA.UseVisualStyleBackColor = true;
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right | System.Windows.Forms.AnchorStyles.Bottom;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton3);
		this.materialCard1.Controls.Add(this.lbltotalfoundCount);
		this.materialCard1.Controls.Add(this.label1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 305);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(1024, 130);
		this.materialCard1.MinimumSize = new System.Drawing.Size(1024, 130);
		this.materialCard1.TabIndex = 12;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_xls_export_48px;
		this.materialButton3.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton3.Location = new System.Drawing.Point(436, 41);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(247, 36);
		this.materialButton3.TabIndex = 14;
		this.materialButton3.Text = "Export";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.lbltotalfoundCount.AutoSize = true;
		this.lbltotalfoundCount.Location = new System.Drawing.Point(250, 60);
		this.lbltotalfoundCount.Name = "lbltotalfoundCount";
		this.lbltotalfoundCount.Size = new System.Drawing.Size(16, 17);
		this.lbltotalfoundCount.TabIndex = 1;
		this.lbltotalfoundCount.Text = "0";
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(148, 60);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(96, 17);
		this.label1.TabIndex = 0;
		this.label1.Text = "Total Found : ";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1058, 540);
		base.AutoScroll = true;
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GrabGroupActiveMembers";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GrabGroupActiveMembers";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GrabGroupActiveMembers_FormClosing);
		base.Load += new System.EventHandler(GrabGroupActiveMembers_Load);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}
