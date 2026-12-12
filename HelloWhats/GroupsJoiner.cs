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
using HelloWhats.UI;
using HelloWhats.Validators;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class GroupsJoiner : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private WaSenderForm waSenderForm;

	private CampaignStatusEnum campaignStatusEnum;

	private System.Windows.Forms.Timer timerRunner;

	private bool IsStopped = true;

	private bool IsPaused;

	private Logger logger;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private bool isWPPijected;

	private int retryAttempt;

	private WASenderGroupTransModel wASenderGroupTransModel;

	private int iCounter = 1;

	private IContainer components;

	private Panel materialCard4;

	private Label lblStep1Title;

	private Label lblStep1Note;

	private Button materialButton1;

	private DataGridView gridTargetsGroup;

	private Label lblCount;

	private Label lblLinksLoaded;

	private DataGridViewTextBoxColumn Column2;

	private Panel materialCard3;

	private Label lblStep2Title;

	private Label lblStep2Note;

	private MaterialCheckbox materialCheckbox1;

	private Label materialLabel3;

	private Int32TextBox txtdelayAfterMessagesFrom;

	private Label materialLabel4;

	private Int32TextBox txtdelayAfterMessagesTo;

	private Label materialLabel5;

	private Int32TextBox txtdelayAfterMessages;

	private Label materialLabel6;

	private MaterialCheckbox materialCheckbox2;

	private Label materialLabel9;

	private Int32TextBox txtdelayAfterEveryMessageFrom;

	private Label materialLabel8;

	private Int32TextBox txtdelayAfterEveryMessageTo;

	private Label materialLabel7;

	private Panel materialCard1;

	private Label lblStep3Title;

	private Label materialLabel2;

	private Label label5;

	private Label lblInitStatus;

	private Button btnInitWA;

	private Panel materialCard2;

	private Label lblStep4Title;

	private Label lblStep4Note;

	private Label lblPersentage;

	private Button btnSTart;

	private Button materialButton2;

	private Button materialButton3;

	private Label label7;

	private Label lblRunStatus;

	private Panel materialCard5;

	private Label label8;

	private DataGridView gridStatus;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn ChatName;

	private DataGridViewTextBoxColumn Status;

	private ProgressBar progressBar1;

	public GroupsJoiner(WaSenderForm _waSenderForm, List<string> links = null)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		logger = new Logger("GroupJoiner");
		generalSettingsModel = Config.GetSettings();
		waSenderForm = _waSenderForm;
		if (links != null)
		{
			ImportLinks(links);
		}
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

	private void GroupsJoiner_FormClosed(object sender, FormClosedEventArgs e)
	{
	}

	public void ImportLinks(List<string> links)
	{
		foreach (string link in links)
		{
			DataGridViewRow dataGridViewRow = (DataGridViewRow)gridTargetsGroup.Rows[0].Clone();
			dataGridViewRow.Cells[0].Value = link;
			gridTargetsGroup.Rows.Add(dataGridViewRow);
		}
		lblCount.Text = links.Count().ToString();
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
				gridTargetsGroup.Rows.Add();
				gridTargetsGroup.Rows[num].Cells[0].Value = excelWorksheet.Cells[i + 1, 1].Value.ToString();
				num++;
			}
		}
		catch (Exception ex)
		{
			logger.WriteLog(ex.Message);
			logger.WriteLog(ex.StackTrace);
			Utils.showAlert(Strings.IsRTL() ? "تعذرت قراءة الملف. يرجى التحقق من الملف والمحاولة مرة أخرى." : "The file could not be read. Please check the file and try again.", Alert.enmType.Error);
		}
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		logger.WriteLog(_initStatus.ToString());
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
		ToolStatus.StyleConnection(lblInitStatus, _initStatus);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		logger.WriteLog(_campaignStatus.ToString());
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
		ToolStatus.StyleRun(lblRunStatus, _campaignStatus);
	}

	private void init()
	{
		logger.WriteLog("init");
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
		materialCheckbox1.Checked = true;
		materialCheckbox2.Checked = true;
	}

	private void initBackgroundWorker()
	{
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
	}

	private bool isValidLink(string link)
	{
		Uri result;
		bool flag = Uri.TryCreate(link, UriKind.Absolute, out result) && result.Scheme == Uri.UriSchemeHttps;
		if (flag)
		{
			if (link.Contains("https://chat.whatsapp.com/"))
			{
				return true;
			}
			return false;
		}
		return flag;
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

	private void btnSTart_Click(object sender, EventArgs e)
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
		}
		else
		{
			ValidateControlsGroup();
		}
	}

	private async void ValidateControlsGroup()
	{
		wASenderGroupTransModel = new WASenderGroupTransModel();
		wASenderGroupTransModel.groupList = new List<GroupModel>();
		new GroupModel();
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleaseFollowStepnoThree, Alert.enmType.Error);
			return;
		}
		for (int i = 0; i < gridTargetsGroup.Rows.Count; i++)
		{
			if (gridTargetsGroup.Rows[i].Cells[0].Value != null)
			{
				GroupModel groupModel = new GroupModel
				{
					Name = ((gridTargetsGroup.Rows[i].Cells[0].Value == null) ? "" : gridTargetsGroup.Rows[i].Cells[0].Value.ToString()),
					sendStatusModel = new SendStatusModel
					{
						isDone = false
					}
				};
				groupModel.validationFailures = new GroupModelValidator().Validate(groupModel).Errors;
				wASenderGroupTransModel.groupList.Add(groupModel);
			}
		}
		wASenderGroupTransModel.validationFailures = new WASenderGroupTransModelValidator(IsGrouJoiner: true).Validate(wASenderGroupTransModel).Errors;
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
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
			try
			{
				await startJoining();
			}
			catch (Exception)
			{
			}
			ChangeCampStatus(CampaignStatusEnum.Finish);
			stopProgressbar();
		}
	}

	private void addtoGrid(GroupModel item)
	{
		int index = gridStatus.Rows.Count - 1;
		gridStatus.Rows.Add();
		gridStatus.Rows[index].Cells[0].Value = iCounter;
		gridStatus.Rows[index].Cells[1].Value = item.Name;
		gridStatus.Rows[index].Cells[2].Value = item.sendStatusModel.sendStatusEnum.ToString() + " " + ((item.reason != "" && item.reason != null) ? ("- " + item.reason) : "");
		gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
		item.logged = true;
		iCounter++;
	}

	private async Task<bool> startJoining()
	{
		WebView2 wv = null;
		int counter = 0;
		int totalCounter = 0;
		foreach (GroupModel item in wASenderGroupTransModel.groupList)
		{
			if (IsPaused)
			{
				while (IsPaused)
				{
					await Task.Delay(500);
				}
			}
			if (IsStopped)
			{
				return true;
			}
			try
			{
				if (!isValidLink(item.Name))
				{
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.NotValidLink;
					totalCounter++;
					addtoGrid(item);
					continue;
				}
				string Groupcode = item.Name.Replace("https://chat.whatsapp.com/", "");
				Groupcode = Groupcode.Replace("invite/", "");
				if (Groupcode.Contains("?"))
				{
					string[] array = Groupcode.Split('?');
					Groupcode = array[0];
				}
				if (generalSettingsModel.browserType == 1)
				{
					if (!isWPPijected)
					{
						if (!WAPIHelper.IsWAPIInjected(driver))
						{
							ProjectCommon.injectWapi(driver);
							await Task.Delay(1000);
						}
						isWPPijected = true;
					}
				}
				else if (generalSettingsModel.browserType == 2)
				{
					try
					{
						wv = Utils.GetActiveWebView(browser);
						if (!isWPPijected)
						{
							if (!(await WPPHelper.isWPPinjected(wv)))
							{
								await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
								await Task.Delay(1000);
							}
							isWPPijected = true;
						}
					}
					catch (Exception)
					{
					}
				}
				bool flag = false;
				string outParam = "";
				if (generalSettingsModel.browserType == 1)
				{
					flag = await WAPIHelper.JoinGroup(driver, Groupcode.Trim());
					if (!flag)
					{
						await Task.Delay(1000);
						flag = await WAPIHelper.JoinGroup(driver, Groupcode.Trim());
						outParam = WAPIHelper.GroupJoinFaildReson;
					}
				}
				else if (generalSettingsModel.browserType == 2)
				{
					flag = await WPPHelper.JoinGroupAsync(wv, Groupcode.Trim());
					if (!flag)
					{
						await Task.Delay(1000);
						flag = await WPPHelper.JoinGroupAsync(wv, Groupcode.Trim());
						outParam = WPPHelper.GroupJoinFaildReson;
					}
				}
				item.sendStatusModel.isDone = true;
				if (flag)
				{
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
					item.reason = "";
					counter++;
				}
				else
				{
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
					item.reason = outParam;
				}
				await Task.Delay(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderGroupTransModel.settings.delayAfterEveryMessageTo * 1000));
				if (wASenderGroupTransModel.settings.delayAfterMessages == counter)
				{
					counter = 0;
					int random = Utils.getRandom(wASenderGroupTransModel.settings.delayAfterMessagesFrom * 1000, wASenderGroupTransModel.settings.delayAfterMessagesFrom * 1000);
					await Task.Delay(random);
				}
				totalCounter++;
				addtoGrid(item);
			}
			catch (Exception)
			{
				item.sendStatusModel.isDone = true;
				item.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
				totalCounter++;
				addtoGrid(item);
				continue;
			}
			int num = totalCounter * 100 / wASenderGroupTransModel.groupList.Count();
			lblPersentage.Text = num + "% " + Strings.Completed;
		}
		ChangeCampStatus(CampaignStatusEnum.Finish);
		stopProgressbar();
		return true;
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

	private bool showValidationErrorIfAnyGroup()
	{
		bool result = true;
		if (CheckValidationMessage(wASenderGroupTransModel.validationFailures))
		{
			if (CheckValidationMessage(wASenderGroupTransModel.settings.validationFailures))
			{
				for (int i = 0; i < wASenderGroupTransModel.groupList.Count(); i++)
				{
					if (CheckValidationMessage(wASenderGroupTransModel.groupList[i].validationFailures, Strings.RowNo + "- " + Convert.ToString(i + 1)))
					{
						string text = "";
						continue;
					}
					i = wASenderGroupTransModel.groupList.Count;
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

	private void GroupsJoiner_Load(object sender, EventArgs e)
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
		stopProgressbar();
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
		Text = Strings.GroupsJoiner;
		materialButton1.Text = Strings.Import;
		lblStep2Title.Text = "2  " + Strings.DelaySettings;
		materialLabel3.Text = Strings.Pause;
		materialLabel5.Text = Strings.secondsafterevery;
		materialLabel7.Text = Strings.secondsbeforeeveryGroupJoin;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourrmobile;
		materialLabel9.Text = Strings.Wait;
		materialLabel4.Text = Strings.to;
		materialLabel8.Text = Strings.to;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		btnInitWA.Text = Strings.ClicktoInitiate;
		btnSTart.Text = Strings.Start;
		materialButton2.Text = Strings.Pause;
		materialButton3.Text = Strings.Stop;
		gridTargetsGroup.Columns[0].HeaderText = Strings.GroupLink;
		gridStatus.Columns[1].HeaderText = Strings.GroupLink;
		gridStatus.Columns[2].HeaderText = Strings.Status;
		label8.Text = Strings.Log;
	}

	private void GroupsJoiner_FormClosing(object sender, FormClosingEventArgs e)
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

	private void materialButton2_Click(object sender, EventArgs e)
	{
		IsPaused = true;
		ChangeCampStatus(CampaignStatusEnum.Paused);
		stopProgressbar();
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		stopProgressbar();
		IsStopped = true;
		IsPaused = false;
	}

	private void gridTargetsGroup_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
	{
		lblCount.Text = gridTargetsGroup.Rows.Count.ToString();
	}

	private void gridTargetsGroup_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GroupsJoiner));
		this.materialCard4 = Theme.CreateCard(330, 464);
		this.lblStep1Title = new System.Windows.Forms.Label();
		this.lblStep1Note = new System.Windows.Forms.Label();
		this.materialButton1 = new System.Windows.Forms.Button();
		this.gridTargetsGroup = new System.Windows.Forms.DataGridView();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.lblCount = new System.Windows.Forms.Label();
		this.lblLinksLoaded = new System.Windows.Forms.Label();
		this.materialCard3 = Theme.CreateCard(622, 112);
		this.lblStep2Title = new System.Windows.Forms.Label();
		this.lblStep2Note = new System.Windows.Forms.Label();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesFrom = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel4 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesTo = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel5 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessages = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel6 = new System.Windows.Forms.Label();
		this.materialCheckbox2 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel9 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageFrom = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel8 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageTo = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel7 = new System.Windows.Forms.Label();
		this.materialCard1 = Theme.CreateCard(622, 92);
		this.lblStep3Title = new System.Windows.Forms.Label();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.btnInitWA = new System.Windows.Forms.Button();
		this.materialCard2 = Theme.CreateCard(622, 92);
		this.lblStep4Title = new System.Windows.Forms.Label();
		this.lblStep4Note = new System.Windows.Forms.Label();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.btnSTart = new System.Windows.Forms.Button();
		this.materialButton2 = new System.Windows.Forms.Button();
		this.materialButton3 = new System.Windows.Forms.Button();
		this.label7 = new System.Windows.Forms.Label();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.materialCard5 = Theme.CreateCard(622, 132);
		this.label8 = new System.Windows.Forms.Label();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ChatName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		base.SuspendLayout();
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard4.Controls.Add(this.lblStep1Title);
		this.materialCard4.Controls.Add(this.lblStep1Note);
		this.materialCard4.Controls.Add(this.materialButton1);
		this.materialCard4.Controls.Add(this.gridTargetsGroup);
		this.materialCard4.Controls.Add(this.lblCount);
		this.materialCard4.Controls.Add(this.lblLinksLoaded);
		this.materialCard4.Location = new System.Drawing.Point(16, 16);
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.TabIndex = 10;
		this.lblStep1Title.AutoSize = false;
		this.lblStep1Title.Font = ToolStyle.TitleFont;
		this.lblStep1Title.ForeColor = ToolStyle.Navy;
		this.lblStep1Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep1Title.Name = "lblStep1Title";
		this.lblStep1Title.Size = new System.Drawing.Size(298, 22);
		this.lblStep1Title.TabIndex = 36;
		this.lblStep1Title.Text = "1  Import group links";
		this.lblStep1Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep1Note.AutoSize = false;
		this.lblStep1Note.Font = ToolStyle.BodyFont;
		this.lblStep1Note.ForeColor = ToolStyle.Muted;
		this.lblStep1Note.Location = new System.Drawing.Point(16, 36);
		this.lblStep1Note.Name = "lblStep1Note";
		this.lblStep1Note.Size = new System.Drawing.Size(298, 20);
		this.lblStep1Note.TabIndex = 37;
		this.lblStep1Note.Text = "Paste links or import an Excel file.";
		this.lblStep1Note.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.Location = new System.Drawing.Point(16, 64);
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.Size = new System.Drawing.Size(298, 36);
		this.materialButton1.TabIndex = 0;
		this.materialButton1.Text = "Import from Excel";
		this.materialButton1.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.materialButton1);
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.gridTargetsGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridTargetsGroup.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridTargetsGroup.Columns.AddRange(this.Column2);
		this.gridTargetsGroup.Font = ToolStyle.BodyFont;
		this.gridTargetsGroup.Location = new System.Drawing.Point(16, 112);
		this.gridTargetsGroup.Name = "gridTargetsGroup";
		this.gridTargetsGroup.Size = new System.Drawing.Size(298, 304);
		this.gridTargetsGroup.TabIndex = 1;
		this.gridTargetsGroup.RowsAdded += new System.Windows.Forms.DataGridViewRowsAddedEventHandler(gridTargetsGroup_RowsAdded);
		this.gridTargetsGroup.RowsRemoved += new System.Windows.Forms.DataGridViewRowsRemovedEventHandler(gridTargetsGroup_RowsRemoved);
		ToolStyle.StyleGrid(this.gridTargetsGroup);
		this.Column2.HeaderText = "Group Link";
		this.Column2.Name = "Column2";
		this.lblCount.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblCount.AutoSize = false;
		this.lblCount.Font = ToolStyle.BoldFont;
		this.lblCount.ForeColor = Theme.Ink;
		this.lblCount.Location = new System.Drawing.Point(16, 426);
		this.lblCount.Name = "lblCount";
		this.lblCount.Size = new System.Drawing.Size(40, 22);
		this.lblCount.TabIndex = 5;
		this.lblCount.Text = "0";
		this.lblCount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
		this.lblLinksLoaded.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblLinksLoaded.AutoSize = false;
		this.lblLinksLoaded.Font = ToolStyle.BodyFont;
		this.lblLinksLoaded.ForeColor = ToolStyle.Muted;
		this.lblLinksLoaded.Location = new System.Drawing.Point(60, 426);
		this.lblLinksLoaded.Name = "lblLinksLoaded";
		this.lblLinksLoaded.Size = new System.Drawing.Size(150, 22);
		this.lblLinksLoaded.TabIndex = 35;
		this.lblLinksLoaded.Text = "links loaded";
		this.lblLinksLoaded.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.Controls.Add(this.lblStep2Title);
		this.materialCard3.Controls.Add(this.lblStep2Note);
		this.materialCard3.Controls.Add(this.materialCheckbox1);
		this.materialCard3.Controls.Add(this.materialLabel3);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessagesFrom);
		this.materialCard3.Controls.Add(this.materialLabel4);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessagesTo);
		this.materialCard3.Controls.Add(this.materialLabel5);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessages);
		this.materialCard3.Controls.Add(this.materialLabel6);
		this.materialCard3.Controls.Add(this.materialCheckbox2);
		this.materialCard3.Controls.Add(this.materialLabel9);
		this.materialCard3.Controls.Add(this.txtdelayAfterEveryMessageFrom);
		this.materialCard3.Controls.Add(this.materialLabel8);
		this.materialCard3.Controls.Add(this.txtdelayAfterEveryMessageTo);
		this.materialCard3.Controls.Add(this.materialLabel7);
		this.materialCard3.Location = new System.Drawing.Point(362, 16);
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.TabIndex = 7;
		this.lblStep2Title.AutoSize = false;
		this.lblStep2Title.Font = ToolStyle.TitleFont;
		this.lblStep2Title.ForeColor = ToolStyle.Navy;
		this.lblStep2Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep2Title.Name = "lblStep2Title";
		this.lblStep2Title.Size = new System.Drawing.Size(206, 22);
		this.lblStep2Title.TabIndex = 19;
		this.lblStep2Title.Text = "2  Pause between messages";
		this.lblStep2Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep2Note.AutoEllipsis = true;
		this.lblStep2Note.AutoSize = false;
		this.lblStep2Note.Font = ToolStyle.BodyFont;
		this.lblStep2Note.ForeColor = ToolStyle.Muted;
		this.lblStep2Note.Location = new System.Drawing.Point(230, 12);
		this.lblStep2Note.Name = "lblStep2Note";
		this.lblStep2Note.Size = new System.Drawing.Size(336, 22);
		this.lblStep2Note.TabIndex = 38;
		this.lblStep2Note.Text = "Random pauses keep your account safe.";
		this.lblStep2Note.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialCheckbox1.AutoSize = false;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(16, 46);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = true;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(26, 26);
		this.materialCheckbox1.TabIndex = 2700;
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialCheckbox1.TabStop = false;
		this.materialLabel3.AutoEllipsis = true;
		this.materialLabel3.AutoSize = false;
		this.materialLabel3.Font = ToolStyle.BodyFont;
		this.materialLabel3.Location = new System.Drawing.Point(48, 48);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(44, 22);
		this.materialLabel3.TabIndex = 20;
		this.materialLabel3.Text = "Pause";
		this.materialLabel3.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.txtdelayAfterMessagesFrom.Font = ToolStyle.BodyFont;
		this.txtdelayAfterMessagesFrom.Location = new System.Drawing.Point(96, 48);
		this.txtdelayAfterMessagesFrom.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterMessagesFrom.Name = "txtdelayAfterMessagesFrom";
		this.txtdelayAfterMessagesFrom.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessagesFrom.TabIndex = 2;
		this.txtdelayAfterMessagesFrom.Text = "10";
		this.materialLabel4.AutoSize = false;
		this.materialLabel4.Font = ToolStyle.BodyFont;
		this.materialLabel4.Location = new System.Drawing.Point(148, 48);
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(20, 22);
		this.materialLabel4.TabIndex = 22;
		this.materialLabel4.Text = "to";
		this.materialLabel4.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.txtdelayAfterMessagesTo.Font = ToolStyle.BodyFont;
		this.txtdelayAfterMessagesTo.Location = new System.Drawing.Point(172, 48);
		this.txtdelayAfterMessagesTo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterMessagesTo.Name = "txtdelayAfterMessagesTo";
		this.txtdelayAfterMessagesTo.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessagesTo.TabIndex = 3;
		this.txtdelayAfterMessagesTo.Text = "20";
		this.materialLabel5.AutoEllipsis = true;
		this.materialLabel5.AutoSize = false;
		this.materialLabel5.Font = ToolStyle.BodyFont;
		this.materialLabel5.Location = new System.Drawing.Point(224, 48);
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(130, 22);
		this.materialLabel5.TabIndex = 24;
		this.materialLabel5.Text = "seconds after every";
		this.materialLabel5.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.txtdelayAfterMessages.Font = ToolStyle.BodyFont;
		this.txtdelayAfterMessages.Location = new System.Drawing.Point(358, 48);
		this.txtdelayAfterMessages.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterMessages.Name = "txtdelayAfterMessages";
		this.txtdelayAfterMessages.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessages.TabIndex = 4;
		this.txtdelayAfterMessages.Text = "10";
		this.materialLabel6.AutoSize = false;
		this.materialLabel6.Font = ToolStyle.BodyFont;
		this.materialLabel6.Location = new System.Drawing.Point(410, 48);
		this.materialLabel6.Name = "materialLabel6";
		this.materialLabel6.Size = new System.Drawing.Size(80, 22);
		this.materialLabel6.TabIndex = 26;
		this.materialLabel6.Text = "groups";
		this.materialLabel6.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialCheckbox2.AutoSize = false;
		this.materialCheckbox2.Depth = 0;
		this.materialCheckbox2.Location = new System.Drawing.Point(16, 76);
		this.materialCheckbox2.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox2.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox2.Name = "materialCheckbox2";
		this.materialCheckbox2.ReadOnly = true;
		this.materialCheckbox2.Ripple = true;
		this.materialCheckbox2.Size = new System.Drawing.Size(26, 26);
		this.materialCheckbox2.TabIndex = 28000;
		this.materialCheckbox2.UseVisualStyleBackColor = true;
		this.materialCheckbox2.TabStop = false;
		this.materialLabel9.AutoSize = false;
		this.materialLabel9.Font = ToolStyle.BodyFont;
		this.materialLabel9.Location = new System.Drawing.Point(48, 78);
		this.materialLabel9.Name = "materialLabel9";
		this.materialLabel9.Size = new System.Drawing.Size(44, 22);
		this.materialLabel9.TabIndex = 29;
		this.materialLabel9.Text = "Wait";
		this.materialLabel9.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.txtdelayAfterEveryMessageFrom.Font = ToolStyle.BodyFont;
		this.txtdelayAfterEveryMessageFrom.Location = new System.Drawing.Point(96, 78);
		this.txtdelayAfterEveryMessageFrom.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterEveryMessageFrom.Name = "txtdelayAfterEveryMessageFrom";
		this.txtdelayAfterEveryMessageFrom.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterEveryMessageFrom.TabIndex = 5;
		this.txtdelayAfterEveryMessageFrom.Text = "4";
		this.materialLabel8.AutoSize = false;
		this.materialLabel8.Font = ToolStyle.BodyFont;
		this.materialLabel8.Location = new System.Drawing.Point(148, 78);
		this.materialLabel8.Name = "materialLabel8";
		this.materialLabel8.Size = new System.Drawing.Size(20, 22);
		this.materialLabel8.TabIndex = 31;
		this.materialLabel8.Text = "to";
		this.materialLabel8.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.txtdelayAfterEveryMessageTo.Font = ToolStyle.BodyFont;
		this.txtdelayAfterEveryMessageTo.Location = new System.Drawing.Point(172, 78);
		this.txtdelayAfterEveryMessageTo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterEveryMessageTo.Name = "txtdelayAfterEveryMessageTo";
		this.txtdelayAfterEveryMessageTo.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterEveryMessageTo.TabIndex = 6;
		this.txtdelayAfterEveryMessageTo.Text = "8";
		this.materialLabel7.AutoEllipsis = true;
		this.materialLabel7.AutoSize = false;
		this.materialLabel7.Font = ToolStyle.BodyFont;
		this.materialLabel7.Location = new System.Drawing.Point(224, 78);
		this.materialLabel7.Name = "materialLabel7";
		this.materialLabel7.Size = new System.Drawing.Size(200, 22);
		this.materialLabel7.TabIndex = 33;
		this.materialLabel7.Text = "seconds between each group";
		this.materialLabel7.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.Controls.Add(this.lblStep3Title);
		this.materialCard1.Controls.Add(this.materialLabel2);
		this.materialCard1.Controls.Add(this.label5);
		this.materialCard1.Controls.Add(this.lblInitStatus);
		this.materialCard1.Controls.Add(this.btnInitWA);
		this.materialCard1.Location = new System.Drawing.Point(362, 140);
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.TabIndex = 9;
		this.lblStep3Title.AutoSize = false;
		this.lblStep3Title.Font = ToolStyle.TitleFont;
		this.lblStep3Title.ForeColor = ToolStyle.Navy;
		this.lblStep3Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep3Title.Name = "lblStep3Title";
		this.lblStep3Title.Size = new System.Drawing.Size(270, 22);
		this.lblStep3Title.TabIndex = 37;
		this.lblStep3Title.Text = "3  Connect WhatsApp (scan QR code)";
		this.lblStep3Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialLabel2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialLabel2.AutoSize = false;
		this.materialLabel2.Font = ToolStyle.BodyFont;
		this.materialLabel2.ForeColor = ToolStyle.Muted;
		this.materialLabel2.Location = new System.Drawing.Point(298, 12);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(268, 22);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "Scan the QR code with your phone.";
		this.materialLabel2.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = false;
		this.label5.Font = ToolStyle.BodyFont;
		this.label5.ForeColor = ToolStyle.Muted;
		this.label5.Location = new System.Drawing.Point(204, 44);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 36);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.label5.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoEllipsis = true;
		this.lblInitStatus.AutoSize = false;
		this.lblInitStatus.Font = ToolStyle.BoldFont;
		this.lblInitStatus.ForeColor = Theme.InkMuted;
		this.lblInitStatus.Location = new System.Drawing.Point(256, 44);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(106, 36);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not connected";
		this.lblInitStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(16, 44);
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.Size = new System.Drawing.Size(170, 36);
		this.btnInitWA.TabIndex = 7;
		this.btnInitWA.Text = "Click to connect";
		this.btnInitWA.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.btnInitWA);
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.Controls.Add(this.lblStep4Title);
		this.materialCard2.Controls.Add(this.lblStep4Note);
		this.materialCard2.Controls.Add(this.lblPersentage);
		this.materialCard2.Controls.Add(this.btnSTart);
		this.materialCard2.Controls.Add(this.materialButton2);
		this.materialCard2.Controls.Add(this.materialButton3);
		this.materialCard2.Controls.Add(this.label7);
		this.materialCard2.Controls.Add(this.lblRunStatus);
		this.materialCard2.Location = new System.Drawing.Point(362, 244);
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.TabIndex = 11;
		this.lblStep4Title.AutoSize = false;
		this.lblStep4Title.Font = ToolStyle.TitleFont;
		this.lblStep4Title.ForeColor = ToolStyle.Navy;
		this.lblStep4Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep4Title.Name = "lblStep4Title";
		this.lblStep4Title.Size = new System.Drawing.Size(72, 22);
		this.lblStep4Title.TabIndex = 38;
		this.lblStep4Title.Text = "4  Start";
		this.lblStep4Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep4Note.AutoEllipsis = true;
		this.lblStep4Note.AutoSize = false;
		this.lblStep4Note.Font = ToolStyle.BodyFont;
		this.lblStep4Note.ForeColor = ToolStyle.Muted;
		this.lblStep4Note.Location = new System.Drawing.Point(92, 12);
		this.lblStep4Note.Name = "lblStep4Note";
		this.lblStep4Note.Size = new System.Drawing.Size(340, 22);
		this.lblStep4Note.TabIndex = 39;
		this.lblStep4Note.Text = "Press Start. You can pause or stop at any time.";
		this.lblStep4Note.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblPersentage.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblPersentage.AutoSize = false;
		this.lblPersentage.Font = ToolStyle.BodyFont;
		this.lblPersentage.ForeColor = ToolStyle.Muted;
		this.lblPersentage.Location = new System.Drawing.Point(444, 12);
		this.lblPersentage.Name = "lblPersentage";
		this.lblPersentage.Size = new System.Drawing.Size(122, 22);
		this.lblPersentage.TabIndex = 13;
		this.lblPersentage.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
		this.btnSTart.Location = new System.Drawing.Point(16, 44);
		this.btnSTart.Name = "btnSTart";
		this.btnSTart.Size = new System.Drawing.Size(150, 36);
		this.btnSTart.TabIndex = 8;
		this.btnSTart.Text = "Start";
		this.btnSTart.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.btnSTart);
		this.btnSTart.Click += new System.EventHandler(btnSTart_Click);
		this.materialButton2.Location = new System.Drawing.Point(178, 44);
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.Size = new System.Drawing.Size(110, 36);
		this.materialButton2.TabIndex = 9;
		this.materialButton2.Text = "Pause";
		this.materialButton2.UseVisualStyleBackColor = false;
		Theme.StyleSecondary(this.materialButton2);
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton3.Location = new System.Drawing.Point(300, 44);
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.Size = new System.Drawing.Size(110, 36);
		this.materialButton3.TabIndex = 10;
		this.materialButton3.Text = "Stop";
		this.materialButton3.UseVisualStyleBackColor = false;
		Theme.StyleDanger(this.materialButton3);
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = false;
		this.label7.Font = ToolStyle.BodyFont;
		this.label7.ForeColor = ToolStyle.Muted;
		this.label7.Location = new System.Drawing.Point(426, 44);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(46, 36);
		this.label7.TabIndex = 14;
		this.label7.Text = "Status";
		this.label7.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoEllipsis = true;
		this.lblRunStatus.AutoSize = false;
		this.lblRunStatus.Font = ToolStyle.BoldFont;
		this.lblRunStatus.ForeColor = Theme.InkMuted;
		this.lblRunStatus.Location = new System.Drawing.Point(474, 44);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(92, 36);
		this.lblRunStatus.TabIndex = 15;
		this.lblRunStatus.Text = "Not Started";
		this.lblRunStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialCard5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard5.Controls.Add(this.gridStatus);
		this.materialCard5.Controls.Add(this.label8);
		this.materialCard5.Location = new System.Drawing.Point(362, 348);
		this.materialCard5.Name = "materialCard5";
		this.materialCard5.TabIndex = 12;
		this.label8.AutoSize = false;
		this.label8.Font = ToolStyle.TitleFont;
		this.label8.ForeColor = ToolStyle.Navy;
		this.label8.Location = new System.Drawing.Point(16, 12);
		this.label8.Name = "label8";
		this.label8.Size = new System.Drawing.Size(200, 22);
		this.label8.TabIndex = 7;
		this.label8.Text = "Log";
		this.label8.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.gridStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridStatus.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridStatus.Columns.AddRange(this.Column1, this.ChatName, this.Status);
		this.gridStatus.Font = ToolStyle.BodyFont;
		this.gridStatus.Location = new System.Drawing.Point(16, 42);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.Size = new System.Drawing.Size(590, 78);
		this.gridStatus.TabIndex = 11;
		ToolStyle.StyleGrid(this.gridStatus);
		this.Column1.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.None;
		this.Column1.HeaderText = "No";
		this.Column1.Name = "Column1";
		this.Column1.Width = 56;
		this.ChatName.HeaderText = "Group Link";
		this.ChatName.Name = "ChatName";
		this.ChatName.ReadOnly = true;
		this.Status.HeaderText = "Status";
		this.Status.Name = "Status";
		this.Status.ReadOnly = true;
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 0);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1000, 6);
		this.progressBar1.TabIndex = 19;
		this.progressBar1.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
		base.ClientSize = new System.Drawing.Size(1000, 560);
		base.MinimumSize = new System.Drawing.Size(960, 560);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard5);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard4);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.Name = "GroupsJoiner";
		base.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Groups Joiner";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GroupsJoiner_FormClosing);
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(GroupsJoiner_FormClosed);
		base.Load += new System.EventHandler(GroupsJoiner_Load);
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).EndInit();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		base.ResumeLayout(false);
	}
}