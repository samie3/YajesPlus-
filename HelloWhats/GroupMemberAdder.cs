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
using FluentValidation.Results;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using OfficeOpenXml;
using OpenQA.Selenium;
using HelloWhats.Alerts;
using HelloWhats.CustomInputs;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.Validators;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class GroupMemberAdder : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private WaSenderForm waSenderForm;

	private CampaignStatusEnum campaignStatusEnum;

	private System.Windows.Forms.Timer timerRunner;

	private Logger logger;

	public List<WAPI_GroupModel> wAPI_GroupModel;

	private WAPI_GroupModel wAPI_SelectedGroup;

	private bool IsStopped = true;

	private bool IsPaused;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private int retryAttempt;

	private static string msg = "";

	private WASenderSingleTransModel wASenderGroupTransModel;

	private IContainer components;

	private MaterialCard materialCard4;

	private Label lblCount;

	private MaterialButton materialButton1;

	private DataGridView gridTargetsGroup;

	private DataGridViewTextBoxColumn Column2;

	private PictureBox pictureBox4;

	private MaterialCard materialCard3;

	private Label materialLabel7;

	private Int32TextBox txtdelayAfterEveryMessageTo;

	private Label materialLabel8;

	private Int32TextBox txtdelayAfterEveryMessageFrom;

	private Label materialLabel9;

	private MaterialCheckbox materialCheckbox2;

	private MaterialCheckbox materialCheckbox1;

	private Label materialLabel6;

	private Int32TextBox txtdelayAfterMessages;

	private Label materialLabel5;

	private Int32TextBox txtdelayAfterMessagesTo;

	private Label materialLabel4;

	private Int32TextBox txtdelayAfterMessagesFrom;

	private Label materialLabel3;

	private Label De;

	private PictureBox pictureBox2;

	private MaterialCard materialCard1;

	private Label lblInitStatus;

	private Label label5;

	private PictureBox pictureBox3;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private MaterialCard materialCard2;

	private Label lblPersentage;

	private MaterialButton btnSTart;

	private Label lblRunStatus;

	private Label label7;

	private MaterialCard materialCard5;

	private DataGridView gridStatus;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn ChatName;

	private DataGridViewTextBoxColumn Status;

	private Label label8;

	private SaveFileDialog savesampleExceldialog;

	private ProgressBar progressBar1;

	private MaterialButton materialButton2;

	private MaterialButton materialButton3;

	private Label label1;

	private MaterialCheckbox materialCheckbox3;

	public GroupMemberAdder(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		materialCheckbox3.Checked = true;
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		logger = new Logger("GroupAdder");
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
		IsStopped = true;
		ChangeCampStatus(CampaignStatusEnum.Stopped);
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

	private void initWA()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
		try
		{
			ReadOnlyCollection<string> windowHandles = driver.WindowHandles;
		}
		catch (Exception)
		{
			Utils.Driver = null;
			driver = Utils.Driver;
		}
		try
		{
			if (driver == null)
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
					else
					{
						Utils.LogError("GroupMemberAdder", ex2);
						MessageBox.Show(Strings.IsRTL() ? "تعذر بدء المتصفح. يرجى إغلاق نوافذ المتصفح الأخرى والمحاولة مرة أخرى." : "The browser could not start. Please close other browser windows and try again.", Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
					}
				}
			}
			checkQRScanDone();
		}
		catch (Exception ex3)
		{
			ChangeInitStatus(InitStatusEnum.Unable);
			if (ex3.Message.Contains("session not created"))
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
			else if (ex3.Message.Contains("invalid argument: user data directory is already in use"))
			{
				_Config.KillChromeDriverProcess();
				MaterialSnackBar materialSnackBar = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
				materialSnackBar.Show(this);
			}
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = DialogHelper.Prepare(new OpenFileDialog());
		openFileDialog.Title = Strings.SelectExcel;
		openFileDialog.DefaultExt = "xlsx";
		openFileDialog.Filter = "Excel Files|*.xlsx;";
		openFileDialog.Multiselect = false;
		if (openFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		string fileName = openFileDialog.FileName;
		FileInfo fileInfo = new FileInfo(fileName);
		if (fileInfo.Extension != ".xlsx")
		{
			Utils.showAlert(Strings.PleaseselectExcelfilesformatonly, Alert.enmType.Error);
			return;
		}
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using ExcelPackage excelPackage = new ExcelPackage(fileInfo);
		try
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets.FirstOrDefault();
			int num = gridTargetsGroup.Rows.Count - 1;
			for (int i = 1; i < excelWorksheet.Dimension.Rows; i++)
			{
				try
				{
					if (excelWorksheet.Cells[i + 1, 1].Value.ToString() != "")
					{
						gridTargetsGroup.Rows.Add();
						gridTargetsGroup.Rows[num].Cells[0].Value = excelWorksheet.Cells[i + 1, 1].Value.ToString();
						num++;
					}
				}
				catch (Exception)
				{
				}
			}
		}
		catch (Exception ex2)
		{
			logger.WriteLog(ex2.Message);
			logger.WriteLog(ex2.StackTrace);
			Utils.showAlert(Strings.IsRTL() ? "تعذرت قراءة الملف. يرجى التحقق من الملف والمحاولة مرة أخرى." : "The file could not be read. Please check the file and try again.", Alert.enmType.Error);
		}
	}

	private void GroupMemberAdder_Load(object sender, EventArgs e)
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

	public void init()
	{
		logger.WriteLog("init");
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
		materialCheckbox1.Checked = true;
		materialCheckbox2.Checked = true;
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		logger.WriteLog(_campaignStatus.ToString());
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		logger.WriteLog(_initStatus.ToString());
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void InitLanguage()
	{
		Text = Strings.BulkAddGroupMembers;
		materialButton1.Text = Strings.UploadSampleExcel;
		De.Text = Strings.DelaySettings;
		materialLabel3.Text = Strings.Wait;
		materialLabel9.Text = Strings.Wait;
		materialLabel4.Text = Strings.to;
		materialLabel8.Text = Strings.to;
		materialLabel5.Text = Strings.secondsafterevery;
		materialLabel6.Text = Strings.NumberAdd;
		materialLabel7.Text = Strings.secondsbeforeeveryNumberCheck;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourrmobile;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		btnInitWA.Text = Strings.ClicktoInitiate;
		btnSTart.Text = Strings.Start;
		materialButton3.Text = Strings.Pause;
		materialButton2.Text = Strings.Stop;
		gridTargetsGroup.Columns[0].HeaderText = Strings.Number;
		gridStatus.Columns[1].HeaderText = Strings.Number;
		gridStatus.Columns[2].HeaderText = Strings.Status;
		label1.Text = Strings.SendGroupInvitationcodeiffail;
		label8.Text = Strings.Log;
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
					initBackgroundWorker();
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
			WebView2 vw = Utils.GetActiveWebView(browser);
			if (!(await WPPHelper.isWPPinjected(vw)))
			{
				await Task.Delay(500);
			}
			if (await WPPHelper.isWaInited(vw))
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

	private void initBackgroundWorker()
	{
		worker = new BackgroundWorker();
		worker.WorkerReportsProgress = true;
		worker.WorkerSupportsCancellation = true;
		worker.DoWork += worker_DoWork;
		worker.ProgressChanged += worker_ProgressChanged;
		worker.RunWorkerCompleted += worker_RunWorkerCompleted;
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
	}

	public static string NormalizeJid(string jid)
	{
		if (string.IsNullOrWhiteSpace(jid))
		{
			return jid;
		}
		jid = jid.Trim();
		if (jid.EndsWith("@uid", StringComparison.OrdinalIgnoreCase))
		{
			return jid.Substring(0, jid.Length - 4) + "@lid";
		}
		return jid;
	}

	private async void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		int counter = 0;
		int totalCounter = 0;
		logger.WriteLog("Started adding");
		if (Config.SendingType == 0 || Config.SendingType != 1)
		{
			return;
		}
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
				Thread.Sleep(100);
			}
		}
		else if (generalSettingsModel.browserType == 2)
		{
			try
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
			}
			catch (Exception)
			{
			}
		}
		foreach (ContactModel item in wASenderGroupTransModel.contactList)
		{
			if (IsPaused)
			{
				while (IsPaused)
				{
				}
			}
			if (IsStopped)
			{
				return;
			}
			if (generalSettingsModel.browserType == 1)
			{
				try
				{
					item.number = NormalizeJid(item.number);
					if (WAPIHelper.validateNumber(driver, item.number))
					{
						if (item.number.StartsWith("55"))
						{
							if (generalSettingsModel.browserType == 1)
							{
								item.number = WAPIHelper.queryExists(driver, item.number);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								ContactModel contactModel = item;
								contactModel.number = await WPPHelper.queryExistsSync(wv, item.number);
							}
						}
						if (item.number.StartsWith("225"))
						{
							if (generalSettingsModel.browserType == 1)
							{
								item.number = WAPIHelper.queryExists(driver, item.number);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								ContactModel contactModel = item;
								contactModel.number = await WPPHelper.queryExistsSync(wv, item.number);
							}
						}
						if (!WAPIHelper.checkNumberPreswentInGroup(driver, item.number, wAPI_SelectedGroup.GroupId))
						{
							WAPIHelper.OpenChatopenChatBottom(driver, item.number);
							string message = WAPIHelper.addParticipants(driver, wAPI_SelectedGroup.GroupId, item.number, materialCheckbox3.Checked, "Follow this link to join my WhatsApp group:");
							item.sendStatusModel.message = message;
							item.sendStatusModel.isDone = true;
						}
						else
						{
							item.sendStatusModel.sendStatusEnum = SendStatusEnum.Already_Present_In_Group;
							item.sendStatusModel.message = SendStatusEnum.Already_Present_In_Group.ToString();
							item.sendStatusModel.isDone = true;
						}
					}
					else
					{
						item.sendStatusModel.message = SendStatusEnum.ContactNotFound.ToString();
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.ContactNotFound;
						item.sendStatusModel.isDone = true;
					}
				}
				catch (Exception ex2)
				{
					logger.WriteLog("Error -- " + ex2.Message);
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
					item.sendStatusModel.message = SendStatusEnum.ContactNotFound.ToString();
				}
			}
			if (generalSettingsModel.browserType == 2)
			{
				try
				{
					item.number = NormalizeJid(item.number);
					if (item.number.EndsWith("@lid"))
					{
						ContactModel contactModel = item;
						contactModel.number = await WPPHelper.ResolveLidToNumber(wv, item.number);
					}
					if (await WPPHelper.validateNumberThreeInt(wv, item.number) == 1)
					{
						if (!(await WPPHelper.checkNumberPreswentInGroup(wv, item.number, wAPI_SelectedGroup.GroupId)))
						{
							string message2 = WPPHelper.addParticipants(wv, wAPI_SelectedGroup.GroupId, item.number, materialCheckbox3.Checked, "Follow this link to join my WhatsApp group:");
							item.sendStatusModel.message = message2;
							item.sendStatusModel.isDone = true;
						}
						else
						{
							item.sendStatusModel.sendStatusEnum = SendStatusEnum.Already_Present_In_Group;
							item.sendStatusModel.message = SendStatusEnum.Already_Present_In_Group.ToString();
							item.sendStatusModel.isDone = true;
						}
					}
					else
					{
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.ContactNotFound;
						item.sendStatusModel.message = SendStatusEnum.ContactNotFound.ToString();
						item.sendStatusModel.isDone = true;
					}
				}
				catch (Exception ex3)
				{
					logger.WriteLog("Error -- " + ex3.Message);
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
					item.sendStatusModel.isDone = true;
				}
			}
			counter++;
			totalCounter++;
			int num = wASenderGroupTransModel.contactList.Count();
			int percentProgress = totalCounter * 100 / num;
			worker.ReportProgress(percentProgress);
			Thread.Sleep(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderGroupTransModel.settings.delayAfterEveryMessageTo * 1000));
			counter++;
			if (wASenderGroupTransModel.settings.delayAfterMessages == counter)
			{
				counter = 0;
				Thread.Sleep(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterMessagesFrom * 1000, wASenderGroupTransModel.settings.delayAfterMessagesFrom * 1000));
			}
		}
	}

	private void worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
	{
		lblPersentage.Text = e.ProgressPercentage + "% " + Strings.Completed;
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		ChangeCampStatus(CampaignStatusEnum.Finish);
		stopProgressbar();
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, Utils.sanitizeFileName(wAPI_SelectedGroup.GroupName) + "_Group_Adder_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("MemberListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			for (int i = 0; i < wASenderGroupTransModel.contactList.Count(); i++)
			{
				excelWorksheet.Cells[i + 1, 1].Value = wASenderGroupTransModel.contactList[i].number;
				excelWorksheet.Cells[i + 1, 2].Value = wASenderGroupTransModel.contactList[i].sendStatusModel.message;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = Utils.sanitizeFileName(wAPI_SelectedGroup.GroupName) + "_Group_Adder_Result.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private async void btnSTart_Click(object sender, EventArgs e)
	{
		if (campaignStatusEnum == CampaignStatusEnum.Finish)
		{
			gridStatus.Rows.Clear();
		}
		if (campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			IsPaused = false;
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
			return;
		}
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
			wAPI_GroupModel = await WAPIHelper.getMyOwnedGroups(driver);
		}
		else if (generalSettingsModel.browserType == 2)
		{
			try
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
				wAPI_GroupModel = await WPPHelper.getMyOwnedGroups(wv);
			}
			catch (Exception)
			{
			}
		}
		pgbar.Hide();
		ChooseGroup chooseGroup = new ChooseGroup(this, wAPI_GroupModel);
		chooseGroup.Show();
	}

	public void ReturnBack(WAPI_GroupModel index)
	{
		wAPI_SelectedGroup = index;
		if (wAPI_GroupModel != null && wAPI_GroupModel.Count() > 0)
		{
			ValidateControlsGroup();
		}
	}

	private bool CheckValidationMessage(IList<ValidationFailure> validationFailures, string AdditionalMessage = "")
	{
		string text = "";
		if (validationFailures != null && validationFailures.Count() > 0)
		{
			foreach (ValidationFailure validationFailure in validationFailures)
			{
				text = text + validationFailure.ErrorMessage + "\n\n";
			}
		}
		if (text == "")
		{
			return true;
		}
		MessageBox.Show(AdditionalMessage + " " + text, Strings.Errors, MessageBoxButtons.OK, MessageBoxIcon.Hand);
		return false;
	}

	private bool showValidationErrorIfAnyGroup()
	{
		bool result = true;
		if (CheckValidationMessage(wASenderGroupTransModel.validationFailures))
		{
			if (CheckValidationMessage(wASenderGroupTransModel.settings.validationFailures))
			{
				for (int i = 0; i < wASenderGroupTransModel.contactList.Count(); i++)
				{
					if (CheckValidationMessage(wASenderGroupTransModel.contactList[i].validationFailures, Strings.RowNo + "- " + Convert.ToString(i + 1)))
					{
						string text = "";
						continue;
					}
					i = wASenderGroupTransModel.contactList.Count;
					result = false;
				}
			}
			else
			{
				result = false;
			}
		}
		else
		{
			result = false;
		}
		return result;
	}

	private void ValidateControlsGroup()
	{
		wASenderGroupTransModel = new WASenderSingleTransModel();
		wASenderGroupTransModel.contactList = new List<ContactModel>();
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleaseFollowStepnoThree, Alert.enmType.Error);
			return;
		}
		for (int i = 0; i < gridTargetsGroup.Rows.Count; i++)
		{
			if (gridTargetsGroup.Rows[i].Cells[0].Value != null)
			{
				ContactModel contactModel = new ContactModel
				{
					number = ((gridTargetsGroup.Rows[i].Cells[0].Value == null) ? "" : gridTargetsGroup.Rows[i].Cells[0].Value.ToString()),
					sendStatusModel = new SendStatusModel
					{
						isDone = false
					}
				};
				contactModel.validationFailures = new ContactModelValidator().Validate(contactModel).Errors;
				wASenderGroupTransModel.contactList.Add(contactModel);
			}
		}
		wASenderGroupTransModel.messages = new List<MesageModel>();
		wASenderGroupTransModel.messages.Add(new MesageModel
		{
			longMessage = "Message"
		});
		wASenderGroupTransModel.validationFailures = new WASenderSingleTransModelValidator().Validate(wASenderGroupTransModel).Errors;
		wASenderGroupTransModel.settings = new SingleSettingModel();
		wASenderGroupTransModel.settings.delayAfterMessages = Convert.ToInt32(txtdelayAfterMessages.Text);
		wASenderGroupTransModel.settings.delayAfterMessagesFrom = Convert.ToInt32(txtdelayAfterMessagesFrom.Text);
		wASenderGroupTransModel.settings.delayAfterMessagesTo = Convert.ToInt32(txtdelayAfterMessagesTo.Text);
		wASenderGroupTransModel.settings.delayAfterEveryMessageFrom = Convert.ToInt32(txtdelayAfterEveryMessageFrom.Text);
		wASenderGroupTransModel.settings.delayAfterEveryMessageTo = Convert.ToInt32(txtdelayAfterEveryMessageTo.Text);
		wASenderGroupTransModel.settings.validationFailures = new SingleSettingModelValidator().Validate(wASenderGroupTransModel.settings).Errors;
		if (showValidationErrorIfAnyGroup() && campaignStatusEnum != CampaignStatusEnum.Running)
		{
			IsStopped = false;
			worker.RunWorkerAsync();
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
			initTimer();
		}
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
		try
		{
			int num = 1;
			foreach (ContactModel contact in wASenderGroupTransModel.contactList)
			{
				if (contact.sendStatusModel.isDone && !contact.logged)
				{
					int index = gridStatus.Rows.Count - 1;
					gridStatus.Rows.Add();
					gridStatus.Rows[index].Cells[0].Value = (gridStatus.Rows.Count - 1).ToString();
					gridStatus.Rows[index].Cells[1].Value = contact.number;
					gridStatus.Rows[index].Cells[2].Value = contact.sendStatusModel.message;
					gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
					contact.logged = true;
					num++;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void GroupMemberAdder_FormClosed(object sender, FormClosedEventArgs e)
	{
		logger.Complete();
		try
		{
			IsStopped = true;
			worker.CancelAsync();
			worker.Dispose();
		}
		catch (Exception)
		{
		}
		waSenderForm.formReturn(success: true);
	}

	private void startProgressBar()
	{
		progressBar1.Show();
		progressBar1.Style = ProgressBarStyle.Marquee;
		progressBar1.MarqueeAnimationSpeed = 30;
	}

	private void stopProgressbar()
	{
		progressBar1.Hide();
		progressBar1.Style = ProgressBarStyle.Blocks;
		progressBar1.MarqueeAnimationSpeed = 0;
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		IsPaused = true;
		ChangeCampStatus(CampaignStatusEnum.Paused);
		stopProgressbar();
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		stopProgressbar();
		IsStopped = true;
		IsPaused = false;
	}

	private void gridTargetsGroup_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
	{
		lblCount.Text = gridTargetsGroup.Rows.Count.ToString();
	}

	private void gridTargetsGroup_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
	{
		lblCount.Text = gridTargetsGroup.Rows.Count.ToString();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GroupMemberAdder));
		this.materialCard4 = new MaterialSkin.Controls.MaterialCard();
		this.lblCount = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.gridTargetsGroup = new System.Windows.Forms.DataGridView();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.pictureBox4 = new System.Windows.Forms.PictureBox();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.label1 = new System.Windows.Forms.Label();
		this.materialCheckbox3 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel7 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageTo = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel8 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageFrom = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel9 = new System.Windows.Forms.Label();
		this.materialCheckbox2 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel6 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessages = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel5 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesTo = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel4 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesFrom = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.De = new System.Windows.Forms.Label();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.pictureBox3 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.btnSTart = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialCard5 = new MaterialSkin.Controls.MaterialCard();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ChatName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.label8 = new System.Windows.Forms.Label();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.materialCard4.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox4).BeginInit();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).BeginInit();
		this.materialCard2.SuspendLayout();
		this.materialCard5.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		base.SuspendLayout();
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard4.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard4.Controls.Add(this.lblCount);
		this.materialCard4.Controls.Add(this.materialButton1);
		this.materialCard4.Controls.Add(this.gridTargetsGroup);
		this.materialCard4.Controls.Add(this.pictureBox4);
		this.materialCard4.Depth = 0;
		this.materialCard4.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard4.Location = new System.Drawing.Point(13, 16);
		this.materialCard4.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard4.Size = new System.Drawing.Size(293, 582);
		this.materialCard4.TabIndex = 16;
		this.lblCount.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblCount.AutoSize = true;
		this.lblCount.ForeColor = System.Drawing.Color.Black;
		this.lblCount.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.lblCount.Location = new System.Drawing.Point(15, 544);
		this.lblCount.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblCount.Name = "lblCount";
		this.lblCount.Size = new System.Drawing.Size(13, 13);
		this.lblCount.TabIndex = 5;
		this.lblCount.Text = "0";
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_microsoft_excel_24px;
		this.materialButton1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton1.Location = new System.Drawing.Point(118, 11);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(163, 29);
		this.materialButton1.TabIndex = 3;
		this.materialButton1.Text = "Upload excel";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.gridTargetsGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.gridTargetsGroup.BackgroundColor = System.Drawing.SystemColors.ButtonFace;
		this.gridTargetsGroup.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridTargetsGroup.Columns.AddRange(this.Column2);
		this.gridTargetsGroup.Location = new System.Drawing.Point(15, 72);
		this.gridTargetsGroup.Margin = new System.Windows.Forms.Padding(2);
		this.gridTargetsGroup.Name = "gridTargetsGroup";
		this.gridTargetsGroup.RowTemplate.Height = 24;
		this.gridTargetsGroup.Size = new System.Drawing.Size(266, 461);
		this.gridTargetsGroup.TabIndex = 1;
		this.Column2.HeaderText = "Numbers";
		this.Column2.Name = "Column2";
		this.Column2.Width = 250;
		this.pictureBox4.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox4.Location = new System.Drawing.Point(13, 6);
		this.pictureBox4.Margin = new System.Windows.Forms.Padding(2);
		this.pictureBox4.Name = "pictureBox4";
		this.pictureBox4.Size = new System.Drawing.Size(64, 63);
		this.pictureBox4.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox4.TabIndex = 6;
		this.pictureBox4.TabStop = false;
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.label1);
		this.materialCard3.Controls.Add(this.materialCheckbox3);
		this.materialCard3.Controls.Add(this.materialLabel7);
		this.materialCard3.Controls.Add(this.txtdelayAfterEveryMessageTo);
		this.materialCard3.Controls.Add(this.materialLabel8);
		this.materialCard3.Controls.Add(this.txtdelayAfterEveryMessageFrom);
		this.materialCard3.Controls.Add(this.materialLabel9);
		this.materialCard3.Controls.Add(this.materialCheckbox2);
		this.materialCard3.Controls.Add(this.materialCheckbox1);
		this.materialCard3.Controls.Add(this.materialLabel6);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessages);
		this.materialCard3.Controls.Add(this.materialLabel5);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessagesTo);
		this.materialCard3.Controls.Add(this.materialLabel4);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessagesFrom);
		this.materialCard3.Controls.Add(this.materialLabel3);
		this.materialCard3.Controls.Add(this.De);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(325, 16);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.Size = new System.Drawing.Size(722, 148);
		this.materialCard3.TabIndex = 17;
		this.label1.AutoSize = true;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.label1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.label1.Location = new System.Drawing.Point(145, 113);
		this.label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(213, 17);
		this.label1.TabIndex = 28002;
		this.label1.Text = "Send Group Invitation code if fail";
		this.materialCheckbox3.AutoSize = true;
		this.materialCheckbox3.Depth = 0;
		this.materialCheckbox3.Location = new System.Drawing.Point(99, 104);
		this.materialCheckbox3.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox3.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox3.Name = "materialCheckbox3";
		this.materialCheckbox3.ReadOnly = false;
		this.materialCheckbox3.Ripple = true;
		this.materialCheckbox3.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox3.TabIndex = 28001;
		this.materialCheckbox3.UseVisualStyleBackColor = true;
		this.materialLabel7.AutoSize = true;
		this.materialLabel7.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel7.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel7.Location = new System.Drawing.Point(294, 75);
		this.materialLabel7.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel7.Name = "materialLabel7";
		this.materialLabel7.Size = new System.Drawing.Size(228, 17);
		this.materialLabel7.TabIndex = 33;
		this.materialLabel7.Text = "seconds before every Number Add";
		this.txtdelayAfterEveryMessageTo.Location = new System.Drawing.Point(255, 72);
		this.txtdelayAfterEveryMessageTo.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterEveryMessageTo.Name = "txtdelayAfterEveryMessageTo";
		this.txtdelayAfterEveryMessageTo.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterEveryMessageTo.TabIndex = 32;
		this.txtdelayAfterEveryMessageTo.Text = "8";
		this.materialLabel8.AutoSize = true;
		this.materialLabel8.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel8.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel8.Location = new System.Drawing.Point(222, 72);
		this.materialLabel8.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel8.Name = "materialLabel8";
		this.materialLabel8.Size = new System.Drawing.Size(20, 17);
		this.materialLabel8.TabIndex = 31;
		this.materialLabel8.Text = "to";
		this.txtdelayAfterEveryMessageFrom.Location = new System.Drawing.Point(182, 72);
		this.txtdelayAfterEveryMessageFrom.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterEveryMessageFrom.Name = "txtdelayAfterEveryMessageFrom";
		this.txtdelayAfterEveryMessageFrom.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterEveryMessageFrom.TabIndex = 30;
		this.txtdelayAfterEveryMessageFrom.Text = "4";
		this.materialLabel9.AutoSize = true;
		this.materialLabel9.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel9.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel9.Location = new System.Drawing.Point(132, 76);
		this.materialLabel9.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel9.Name = "materialLabel9";
		this.materialLabel9.Size = new System.Drawing.Size(36, 17);
		this.materialLabel9.TabIndex = 29;
		this.materialLabel9.Text = "Wait";
		this.materialCheckbox2.AutoSize = true;
		this.materialCheckbox2.Depth = 0;
		this.materialCheckbox2.Location = new System.Drawing.Point(99, 67);
		this.materialCheckbox2.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox2.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox2.Name = "materialCheckbox2";
		this.materialCheckbox2.ReadOnly = true;
		this.materialCheckbox2.Ripple = true;
		this.materialCheckbox2.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox2.TabIndex = 28000;
		this.materialCheckbox2.UseVisualStyleBackColor = true;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(99, 33);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = true;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox1.TabIndex = 2700;
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialLabel6.AutoSize = true;
		this.materialLabel6.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel6.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel6.Location = new System.Drawing.Point(476, 41);
		this.materialLabel6.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel6.Name = "materialLabel6";
		this.materialLabel6.Size = new System.Drawing.Size(87, 17);
		this.materialLabel6.TabIndex = 26;
		this.materialLabel6.Text = "Number Add";
		this.txtdelayAfterMessages.Location = new System.Drawing.Point(436, 39);
		this.txtdelayAfterMessages.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessages.Name = "txtdelayAfterMessages";
		this.txtdelayAfterMessages.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessages.TabIndex = 25;
		this.txtdelayAfterMessages.Text = "10";
		this.materialLabel5.AutoSize = true;
		this.materialLabel5.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel5.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel5.Location = new System.Drawing.Point(294, 41);
		this.materialLabel5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(137, 17);
		this.materialLabel5.TabIndex = 24;
		this.materialLabel5.Text = "seconds after every ";
		this.txtdelayAfterMessagesTo.Location = new System.Drawing.Point(255, 39);
		this.txtdelayAfterMessagesTo.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesTo.Name = "txtdelayAfterMessagesTo";
		this.txtdelayAfterMessagesTo.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesTo.TabIndex = 23;
		this.txtdelayAfterMessagesTo.Text = "20";
		this.materialLabel4.AutoSize = true;
		this.materialLabel4.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel4.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel4.Location = new System.Drawing.Point(222, 39);
		this.materialLabel4.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(20, 17);
		this.materialLabel4.TabIndex = 22;
		this.materialLabel4.Text = "to";
		this.txtdelayAfterMessagesFrom.Location = new System.Drawing.Point(182, 39);
		this.txtdelayAfterMessagesFrom.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesFrom.Name = "txtdelayAfterMessagesFrom";
		this.txtdelayAfterMessagesFrom.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesFrom.TabIndex = 21;
		this.txtdelayAfterMessagesFrom.Text = "10";
		this.materialLabel3.AutoSize = true;
		this.materialLabel3.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel3.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel3.Location = new System.Drawing.Point(132, 43);
		this.materialLabel3.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(36, 17);
		this.materialLabel3.TabIndex = 20;
		this.materialLabel3.Text = "Wait";
		this.De.AutoSize = true;
		this.De.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.De.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.De.Location = new System.Drawing.Point(103, 11);
		this.De.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.De.Name = "De";
		this.De.Size = new System.Drawing.Size(99, 17);
		this.De.TabIndex = 19;
		this.De.Text = "Delay Settings";
		this.pictureBox2.Image = HelloWhats.Properties.Resources.nn2;
		this.pictureBox2.Location = new System.Drawing.Point(16, 14);
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(64, 63);
		this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox2.TabIndex = 4;
		this.pictureBox2.TabStop = false;
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.lblInitStatus);
		this.materialCard1.Controls.Add(this.label5);
		this.materialCard1.Controls.Add(this.pictureBox3);
		this.materialCard1.Controls.Add(this.materialLabel2);
		this.materialCard1.Controls.Add(this.btnInitWA);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(325, 178);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.Size = new System.Drawing.Size(722, 106);
		this.materialCard1.TabIndex = 18;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(620, 46);
		this.lblInitStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(85, 13);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(573, 46);
		this.label5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(37, 13);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.pictureBox3.Image = HelloWhats.Properties.Resources.nn3;
		this.pictureBox3.Location = new System.Drawing.Point(16, 27);
		this.pictureBox3.Margin = new System.Windows.Forms.Padding(2);
		this.pictureBox3.Name = "pictureBox3";
		this.pictureBox3.Size = new System.Drawing.Size(64, 63);
		this.pictureBox3.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox3.TabIndex = 3;
		this.pictureBox3.TabStop = false;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(111, 27);
		this.materialLabel2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(351, 17);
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
		this.btnInitWA.Location = new System.Drawing.Point(111, 54);
		this.btnInitWA.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnInitWA.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInitWA.Size = new System.Drawing.Size(242, 29);
		this.btnInitWA.TabIndex = 1;
		this.btnInitWA.Text = "Click to Initiate";
		this.btnInitWA.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnInitWA.UseAccentColor = false;
		this.btnInitWA.UseVisualStyleBackColor = true;
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.materialButton2);
		this.materialCard2.Controls.Add(this.materialButton3);
		this.materialCard2.Controls.Add(this.lblPersentage);
		this.materialCard2.Controls.Add(this.btnSTart);
		this.materialCard2.Controls.Add(this.lblRunStatus);
		this.materialCard2.Controls.Add(this.label7);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(325, 298);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.Size = new System.Drawing.Size(722, 83);
		this.materialCard2.TabIndex = 19;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_private_24px2;
		this.materialButton2.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(297, 27);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(111, 29);
		this.materialButton2.TabIndex = 19;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_pause_24px1;
		this.materialButton3.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton3.Location = new System.Drawing.Point(157, 27);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(111, 29);
		this.materialButton3.TabIndex = 18;
		this.materialButton3.Text = "Pause";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.lblPersentage.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblPersentage.AutoSize = true;
		this.lblPersentage.Location = new System.Drawing.Point(579, 41);
		this.lblPersentage.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblPersentage.Name = "lblPersentage";
		this.lblPersentage.Size = new System.Drawing.Size(0, 13);
		this.lblPersentage.TabIndex = 13;
		this.btnSTart.AutoSize = false;
		this.btnSTart.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnSTart.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnSTart.Depth = 0;
		this.btnSTart.HighEmphasis = true;
		this.btnSTart.Icon = HelloWhats.Properties.Resources.icons8_play_24px;
		this.btnSTart.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnSTart.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnSTart.Location = new System.Drawing.Point(16, 27);
		this.btnSTart.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnSTart.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSTart.Name = "btnSTart";
		this.btnSTart.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSTart.Size = new System.Drawing.Size(111, 29);
		this.btnSTart.TabIndex = 10;
		this.btnSTart.Text = "Start";
		this.btnSTart.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSTart.UseAccentColor = false;
		this.btnSTart.UseVisualStyleBackColor = true;
		this.btnSTart.Click += new System.EventHandler(btnSTart_Click);
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(620, 14);
		this.lblRunStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(85, 13);
		this.lblRunStatus.TabIndex = 9;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(573, 14);
		this.label7.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(37, 13);
		this.label7.TabIndex = 8;
		this.label7.Text = "Status";
		this.materialCard5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard5.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard5.Controls.Add(this.gridStatus);
		this.materialCard5.Controls.Add(this.label8);
		this.materialCard5.Depth = 0;
		this.materialCard5.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard5.Location = new System.Drawing.Point(325, 397);
		this.materialCard5.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard5.Name = "materialCard5";
		this.materialCard5.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard5.Size = new System.Drawing.Size(722, 201);
		this.materialCard5.TabIndex = 20;
		this.gridStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridStatus.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridStatus.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridStatus.Columns.AddRange(this.Column1, this.ChatName, this.Status);
		this.gridStatus.Location = new System.Drawing.Point(113, 37);
		this.gridStatus.Margin = new System.Windows.Forms.Padding(2);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.RowTemplate.Height = 24;
		this.gridStatus.Size = new System.Drawing.Size(587, 151);
		this.gridStatus.TabIndex = 9;
		this.Column1.HeaderText = "#";
		this.Column1.Name = "Column1";
		this.ChatName.HeaderText = "ChatName";
		this.ChatName.Name = "ChatName";
		this.ChatName.ReadOnly = true;
		this.ChatName.Width = 300;
		this.Status.HeaderText = "Status";
		this.Status.Name = "Status";
		this.Status.ReadOnly = true;
		this.Status.Width = 300;
		this.label8.AutoSize = true;
		this.label8.Location = new System.Drawing.Point(111, 11);
		this.label8.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label8.Name = "label8";
		this.label8.Size = new System.Drawing.Size(25, 13);
		this.label8.TabIndex = 7;
		this.label8.Text = "Log";
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 0);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1060, 13);
		this.progressBar1.TabIndex = 21;
		this.progressBar1.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(1060, 612);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard5);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard4);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GroupMemberAdder";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Bulk Add Group Members";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(GroupMemberAdder_FormClosed);
		base.Load += new System.EventHandler(GroupMemberAdder_Load);
		this.materialCard4.ResumeLayout(false);
		this.materialCard4.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox4).EndInit();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		this.materialCard5.ResumeLayout(false);
		this.materialCard5.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		base.ResumeLayout(false);
	}
}