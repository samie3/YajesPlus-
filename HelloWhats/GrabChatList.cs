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
using Models;
using OfficeOpenXml;
using OpenQA.Selenium;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class GrabChatList : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private CampaignStatusEnum campaignStatusEnum;

	private WaSenderForm waSenderForm;

	private Logger logger;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private int retryAttempt;

	private List<string> chatNames;

	private List<WAPI_ContactModel> wAPI_ContactModel;

	private IContainer components;

	private MaterialCard materialCard2;

	private Label lblInitStatus;

	private Label label5;

	private PictureBox pictureBox1;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private MaterialCard materialCard3;

	private MaterialButton materialButton1;

	private PictureBox pictureBox2;

	private Label lblRunStatus;

	private Label label7;

	private SaveFileDialog savesampleExceldialog;

	private MaterialButton materialButton2;

	private Label label1;

	public GrabChatList(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		logger = new Logger("GrabChatList");
		waSenderForm = _waSenderForm;
		generalSettingsModel = Config.GetSettings();
		if (Utils.Driver != null && generalSettingsModel.browserType == 1)
		{
			Utils.SetDriver();
			driver = Utils.Driver;
			initWA();
		}
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
			initWABrowser();
		}
		_testClass = Utils.testClass;
		_testClass.OnUpdateStatus += _testClass_OnUpdateStatus;
	}

	private void _testClass_OnUpdateStatus(object sender, ProgressEventArgs e)
	{
		ChangeInitStatus(InitStatusEnum.Stopped);
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		logger.WriteLog("ChangeInitStatus = " + _initStatus);
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void init()
	{
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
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

	private void checkQRScanDone()
	{
		logger.WriteLog("checkQRScanDone");
		timerInitChecker = new System.Windows.Forms.Timer();
		timerInitChecker.Interval = 1000;
		timerInitChecker.Tick += timerInitChecker_Tick;
		timerInitChecker.Start();
	}

	public async void timerInitChecker_Tick(object sender, EventArgs e)
	{
		try
		{
			if (generalSettingsModel.browserType == 1)
			{
				try
				{
					if (Utils.isWaLoaded(driver))
					{
						ChangeInitStatus(InitStatusEnum.Initialised);
						timerInitChecker.Stop();
						initBackgroundWorker();
					}
				}
				catch (Exception ex)
				{
					ChangeInitStatus(InitStatusEnum.Unable);
					timerInitChecker.Stop();
					logger.WriteLog(ex.Message);
					logger.WriteLog(ex.StackTrace);
				}
			}
			else if (generalSettingsModel.browserType == 2)
			{
				try
				{
					WebView2 activeWebView = Utils.GetActiveWebView(browser);
					if (await WPPHelper.isWaInited(activeWebView))
					{
						ChangeInitStatus(InitStatusEnum.Initialised);
						timerInitChecker.Stop();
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
		}
		catch (Exception ex3)
		{
			logger.WriteLog(ex3.Message);
			logger.WriteLog(ex3.StackTrace);
			ChangeInitStatus(InitStatusEnum.Unable);
			timerInitChecker.Stop();
		}
		try
		{
			if (generalSettingsModel.browserType == 1 && AutomationCommon.IsElementPresent(By.ClassName("_1jJ70"), driver))
			{
				ChangeInitStatus(InitStatusEnum.Initialised);
				timerInitChecker.Stop();
				initBackgroundWorker();
			}
		}
		catch (Exception)
		{
			ChangeInitStatus(InitStatusEnum.Unable);
			timerInitChecker.Stop();
		}
		try
		{
			if (generalSettingsModel.browserType == 1 && AutomationCommon.IsElementPresent(By.ClassName("_aigu"), driver))
			{
				ChangeInitStatus(InitStatusEnum.Initialised);
				timerInitChecker.Stop();
				initBackgroundWorker();
			}
		}
		catch (Exception)
		{
			ChangeInitStatus(InitStatusEnum.Unable);
			timerInitChecker.Stop();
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

	private void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		bool flag = false;
		chatNames = new List<string>();
		logger.WriteLog("Started Grabbing chat list");
		int num = 0;
		while (!flag)
		{
			logger.WriteLog("Not End");
			ReadOnlyCollection<IWebElement> readOnlyCollection = driver.FindElements(By.XPath("//span[contains(@class,'_3m_Xw')] | //span[contains(@class,'_3q9s6')] | //div[contains(@class,'zoWT4')] "));
			logger.WriteLog("list count = " + readOnlyCollection.Count());
			bool flag2 = false;
			foreach (IWebElement item in readOnlyCollection)
			{
				try
				{
					string ChatName = item.FindElement(By.ClassName("ggj6brxn")).Text;
					if (chatNames.Where((string _) => _ == ChatName).Count() == 0)
					{
						chatNames.Add(ChatName);
						flag2 = true;
					}
				}
				catch (Exception)
				{
				}
			}
			num = ((!flag2) ? (num + 1) : 0);
			IJavaScriptExecutor javaScriptExecutor = (IJavaScriptExecutor)driver;
			driver.Manage().Window.Maximize();
			bool flag3 = (bool)javaScriptExecutor.ExecuteScript("return document.getElementById('pane-side').offsetHeight + document.getElementById('pane-side').scrollTop >= document.getElementById('pane-side').scrollHeight");
			Thread.Sleep(600);
			flag = flag3;
			if (!flag && num > 30)
			{
				flag = true;
			}
			javaScriptExecutor.ExecuteScript("document.getElementById('pane-side').scrollBy(0,100)");
			logger.WriteLog("Js Executed");
		}
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
		string text = Path.Combine(folderPath, "ChatList_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			for (int i = 0; i < chatNames.Count(); i++)
			{
				excelWorksheet.Cells[i + 1, 1].Value = chatNames[i];
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "ChatList.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
		ChangeCampStatus(CampaignStatusEnum.Finish);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private async void materialButton1_Click(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
			ChangeCampStatus(CampaignStatusEnum.Running);
			pgbar = new Progressbar();
			pgbar.Show();
			if (generalSettingsModel.browserType == 1)
			{
				if (!WAPIHelper.IsWAPIInjected(driver))
				{
					ProjectCommon.injectWapi(driver);
				}
				pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
				await WAPIHelper.isListReady(driver);
				pgbar.materialLabel1.Text = Strings.fetchingdata;
				wAPI_ContactModel = WAPIHelper.getAlChats(driver);
			}
			else if (generalSettingsModel.browserType == 2)
			{
				WebView2 wv = Utils.GetActiveWebView(browser);
				if (!(await WPPHelper.isWPPinjected(wv)))
				{
					await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
					Thread.Sleep(1000);
				}
				pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
				await WPPHelper.isListReady(wv);
				pgbar.materialLabel1.Text = Strings.fetchingdata;
				try
				{
					wAPI_ContactModel = await WPPHelper.getAllChats(wv);
				}
				catch (Exception)
				{
				}
			}
			pgbar.Hide();
			string tempFolderPath = Config.GetTempFolderPath();
			string text = Path.Combine(tempFolderPath, "ChatList_" + Guid.NewGuid().ToString() + ".xlsx");
			string text2 = text.ToString();
			File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
			FileInfo newFile = new FileInfo(text2);
			ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
			using (ExcelPackage excelPackage = new ExcelPackage(newFile))
			{
				ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
				excelWorksheet.Cells[1, 1].Value = "Number";
				excelWorksheet.Cells[1, 2].Value = "Name";
				excelWorksheet.Cells[1, 3].Value = "Labels";
				for (int i = 0; i < wAPI_ContactModel.Count(); i++)
				{
					excelWorksheet.Cells[i + 2, 1].Value = wAPI_ContactModel[i].number;
					excelWorksheet.Cells[i + 2, 2].Value = wAPI_ContactModel[i].Name;
					excelWorksheet.Cells[i + 2, 3].Value = wAPI_ContactModel[i].Labels;
				}
				excelPackage.Save();
			}
			savesampleExceldialog.FileName = "ChatstList.xlsx";
			savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
			if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
			{
				File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
				Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
			}
			ChangeCampStatus(CampaignStatusEnum.Finish);
		}
		else
		{
			Utils.showAlert(Strings.Processisalreadyrunning, Alert.enmType.Info);
		}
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
			checkQRScanDone();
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

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		if (generalSettingsModel.browserType == 1)
		{
			initWA();
		}
		else if (generalSettingsModel.browserType == 2)
		{
			initWABrowser();
		}
	}

	private void GrabGroups_Load(object sender, EventArgs e)
	{
		init();
		InitLanguage();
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
		Text = Strings.GrabChatList;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourmobile;
		btnInitWA.Text = Strings.ClicktoInitiate;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		materialButton1.Text = Strings.GrabAll;
		materialButton2.Text = Strings.GrabByLabel;
		label1.Text = Strings.GrabChatListThisfeatureusesyourWhatsAppWebbrowser;
		if (RightToLeft == System.Windows.Forms.RightToLeft.Yes)
		{
			btnInitWA.ImageAlign = ContentAlignment.MiddleRight;
			materialButton1.ImageAlign = ContentAlignment.MiddleRight;
			materialButton2.ImageAlign = ContentAlignment.MiddleRight;
			label1.TextAlign = ContentAlignment.MiddleRight;
		}
	}

	private void GrabGroups_FormClosed(object sender, FormClosedEventArgs e)
	{
		logger.Complete();
		waSenderForm.formReturn(success: true);
	}

	public async void SelectLabelReturl(string selectedLebel)
	{
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			wAPI_ContactModel = WAPIHelper.getAlChatsWithLabel(driver, selectedLebel);
		}
		else if (generalSettingsModel.browserType == 2)
		{
			WebView2 wv = Utils.GetActiveWebView(browser);
			if (!(await WPPHelper.isWPPinjected(wv)))
			{
				await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
				Thread.Sleep(1000);
			}
			try
			{
				wAPI_ContactModel = await WPPHelper.getAlChatsWithLabel(wv, selectedLebel);
			}
			catch (Exception)
			{
			}
		}
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "ChatList_" + Utils.sanitizeFileName(selectedLebel) + "_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = "Number";
			excelWorksheet.Cells[1, 2].Value = "Name";
			excelWorksheet.Cells[1, 3].Value = "Label";
			for (int i = 0; i < wAPI_ContactModel.Count(); i++)
			{
				excelWorksheet.Cells[i + 2, 1].Value = wAPI_ContactModel[i].number;
				excelWorksheet.Cells[i + 2, 2].Value = wAPI_ContactModel[i].Name;
				excelWorksheet.Cells[i + 2, 3].Value = wAPI_ContactModel[i].Labels;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "ChatstList_" + Utils.sanitizeFileName(selectedLebel) + "_.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
		ChangeCampStatus(CampaignStatusEnum.Finish);
	}

	private async void materialButton2_Click_1(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else
		{
			if (campaignStatusEnum == CampaignStatusEnum.Running)
			{
				return;
			}
			ChangeCampStatus(CampaignStatusEnum.Running);
			pgbar = new Progressbar();
			pgbar.Show();
			if (generalSettingsModel.browserType == 1)
			{
				if (!WAPIHelper.IsWAPIInjected(driver))
				{
					ProjectCommon.injectWapi(driver);
				}
				pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
				await WAPIHelper.isListReady(driver);
				pgbar.materialLabel1.Text = Strings.fetchingdata;
				List<LableModel> allLabels = WAPIHelper.getAllLabels(driver);
				pgbar.Hide();
				if (allLabels.Count == 0)
				{
					MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.YouDonthaveanyLabeltoselect, Strings.OK, UseAccentColor: true);
					materialSnackBar.Show(this);
				}
				else
				{
					SelectLabel selectLabel = new SelectLabel(this, allLabels);
					selectLabel.ShowDialog();
				}
			}
			else if (generalSettingsModel.browserType == 2)
			{
				WebView2 wv = Utils.GetActiveWebView(browser);
				if (!(await WPPHelper.isWPPinjected(wv)))
				{
					await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
					Thread.Sleep(1000);
				}
				pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
				await WPPHelper.isListReady(wv);
				pgbar.materialLabel1.Text = Strings.fetchingdata;
				List<LableModel> list = await WPPHelper.getAllLabels(wv);
				pgbar.Hide();
				if (list.Count == 1 && list[0].name == null)
				{
					MaterialSnackBar materialSnackBar2 = new MaterialSnackBar(Strings.YouDonthaveanyLabeltoselect, Strings.OK, UseAccentColor: true);
					materialSnackBar2.Show(this);
				}
				else
				{
					SelectLabel selectLabel2 = new SelectLabel(this, list);
					selectLabel2.ShowDialog();
				}
			}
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GrabChatList));
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.label1 = new System.Windows.Forms.Label();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		base.SuspendLayout();
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(17, 87);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MinimumSize = new System.Drawing.Size(1024, 130);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(1024, 130);
		this.materialCard2.TabIndex = 6;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoEllipsis = true;
		this.lblInitStatus.AutoSize = false;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(894, 56);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoEllipsis = true;
		this.label5.AutoSize = false;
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
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(17, 234);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard3.MinimumSize = new System.Drawing.Size(1024, 130);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard3.Size = new System.Drawing.Size(1024, 130);
		this.materialCard3.TabIndex = 7;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_price_tag_24px;
		this.materialButton2.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(464, 40);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(247, 36);
		this.materialButton2.TabIndex = 12;
		this.materialButton2.Text = "Grab By Label";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click_1);
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoEllipsis = true;
		this.lblRunStatus.AutoSize = false;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(894, 50);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 11;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoEllipsis = true;
		this.label7.AutoSize = false;
		this.label7.Location = new System.Drawing.Point(831, 50);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 10;
		this.label7.Text = "Status";
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_software_installer_24px;
		this.materialButton1.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(151, 40);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(247, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Grab All";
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
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoEllipsis = true;
		this.label1.Location = new System.Drawing.Point(14, 712);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(1027, 52);
		this.label1.TabIndex = 8;
		this.label1.Text = "Note : ";
		this.label1.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.AutoScroll = true;
		base.ClientSize = new System.Drawing.Size(1058, 450);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GrabChatList";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Grab Chat List";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(GrabGroups_FormClosed);
		base.Load += new System.EventHandler(GrabGroups_Load);
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		base.ResumeLayout(false);
	}
}
