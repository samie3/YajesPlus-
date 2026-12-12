#define DEBUG
using System;
using System.Collections;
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

public class NumberFilter : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private WaSenderForm waSenderForm;

	private CampaignStatusEnum campaignStatusEnum;

	private System.Windows.Forms.Timer timerRunner;

	private Logger logger;

	private bool IsStopped = true;

	private bool IsPaused;

	private bool isInitCheckerBusy;

	private WASenderSingleTransModel wASenderGroupTransModel;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private int retryAttempt;

	private static string msg = "";

	private IContainer components;

	private Label lblInitStatus;

	private MaterialCard materialCard4;

	private Label lblCount;

	private MaterialButton materialButton1;

	private DataGridView gridTargetsGroup;

	private PictureBox pictureBox4;

	private MaterialCard materialCard2;

	private Label lblPersentage;

	private MaterialButton btnSTart;

	private Label lblRunStatus;

	private Label label7;

	private MaterialCard materialCard5;

	private DataGridView gridStatus;

	private Label label8;

	private Label label5;

	private MaterialCard materialCard3;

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

	private PictureBox pictureBox3;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private DataGridViewTextBoxColumn Column2;

	private SaveFileDialog savesampleExceldialog;

	private ProgressBar progressBar1;

	private MaterialButton materialButton4;

	private MaterialButton materialButton3;

	private MaterialButton materialButton2;

	private MaterialButton materialButton5;

	private ContextMenuStrip contextMenuStrip2;

	private ToolStripMenuItem addCountryCodeToolStripMenuItem;

	private ToolStripMenuItem importNumbersToolStripMenuItem;

	private ToolStripMenuItem removeDuplicatesToolStripMenuItem;

	private ToolStripMenuItem deleteAllRowsToolStripMenuItem;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn ChatName;

	private DataGridViewTextBoxColumn Status;

	public NumberFilter(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		logger = new Logger("NumberFilter");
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
		IsStopped = true;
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

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		logger.WriteLog(_initStatus.ToString());
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		logger.WriteLog(_campaignStatus.ToString());
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	public void init()
	{
		logger.WriteLog("init");
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
		materialCheckbox1.Checked = true;
		materialButton2.Visible = false;
		materialButton2.Enabled = false;
		materialButton2.Visible = false;
		materialButton2.Enabled = false;
	}

	private void InitLanguage()
	{
		Text = Strings.WhatsAppNumberFilter;
		materialButton1.Text = Strings.UploadSampleExcel;
		De.Text = Strings.DelaySettings;
		materialLabel3.Text = Strings.Wait;
		materialLabel4.Text = Strings.to;
		materialLabel5.Text = Strings.secondsafterevery;
		materialLabel6.Text = Strings.NumberCheck;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourrmobile;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		btnInitWA.Text = Strings.ClicktoInitiate;
		btnSTart.Text = Strings.Start;
		gridTargetsGroup.Columns[0].HeaderText = Strings.Number;
		gridStatus.Columns[1].HeaderText = Strings.Number;
		gridStatus.Columns[2].HeaderText = Strings.Status;
		materialButton4.Text = Strings.GenerateNumbers;
		materialButton3.Text = Strings.ExportAll;
		materialButton5.Text = Strings.ExportAvailable;
		materialButton2.Text = Strings.BusinessProfileExtractor;
		label8.Text = Strings.Log;
		addCountryCodeToolStripMenuItem.Text = Strings.AddCountryCode;
		importNumbersToolStripMenuItem.Text = Strings.CopyPasteNumber;
		removeDuplicatesToolStripMenuItem.Text = Strings.RemoveDuplicateNumbers;
		deleteAllRowsToolStripMenuItem.Text = Strings.DeleteAllRows;
	}

	private void NumberFilter_FormClosing(object sender, FormClosingEventArgs e)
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

	private void NumberFilter_Load(object sender, EventArgs e)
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
					string value = excelWorksheet.Cells[i + 1, 1].Value.ToString();
					gridTargetsGroup.Rows.Add();
					gridTargetsGroup.Rows[num].Cells[0].Value = value;
				}
				catch (Exception)
				{
				}
				num++;
			}
		}
		catch (Exception ex2)
		{
			logger.WriteLog(ex2.Message);
			logger.WriteLog(ex2.StackTrace);
			Utils.showAlert(Strings.IsRTL() ? "تعذرت قراءة الملف. يرجى التحقق من الملف والمحاولة مرة أخرى." : "The file could not be read. Please check the file and try again.", Alert.enmType.Error);
		}
	}

	public void NumberGeneratorReturn(List<string> numbers)
	{
		int num = gridTargetsGroup.Rows.Count - 1;
		for (int i = 1; i < numbers.Count(); i++)
		{
			gridTargetsGroup.Rows.Add();
			gridTargetsGroup.Rows[num].Cells[0].Value = numbers[i].ToString();
			num++;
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

	private void checkQRScanDone()
	{
		timerInitChecker = new System.Windows.Forms.Timer();
		timerInitChecker.Interval = 1000;
		timerInitChecker.Tick += timerInitChecker_Tick;
		timerInitChecker.Start();
	}

	public async void timerInitChecker_Tick(object sender, EventArgs e)
	{
		if (isInitCheckerBusy)
		{
			return;
		}
		isInitCheckerBusy = true;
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
					await Task.Delay(1000);
				}
			}
		}
		finally
		{
			isInitCheckerBusy = false;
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

	private async Task<bool> startChecking()
	{
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			try
			{
				logger.WriteLog("initing WAPI");
				WAPIHelper.IsWAPIInjected(driver);
			}
			catch (Exception ex)
			{
				msg = ex.Message;
			}
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			await Task.Delay(1000);
		}
		else if (generalSettingsModel.browserType == 2)
		{
			try
			{
				wv = Utils.GetActiveWebView(browser);
				if (!(await WPPHelper.isWPPinjected(wv)))
				{
					await ProjectCommon.injectWapi(wv);
				}
			}
			catch (Exception)
			{
			}
		}
		try
		{
			foreach (ContactModel contact in wASenderGroupTransModel.contactList)
			{
				contact.number = Utils.sanitizeNumber(contact.number);
			}
			List<IEnumerable<ContactModel>> list = wASenderGroupTransModel.contactList.Chunk(Convert.ToInt32(txtdelayAfterMessages.Text)).ToList();
			foreach (IEnumerable<ContactModel> item in list)
			{
				List<ContactModel> lisr = item.ToList();
				List<NumberFilterFReturnModel> list2 = new List<NumberFilterFReturnModel>();
				if (generalSettingsModel.browserType == 1)
				{
					list2 = await WAPIHelper.validateNumber_threeSync(driver, lisr, Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text));
				}
				else if (generalSettingsModel.browserType == 2)
				{
					list2 = await WPPHelper.validateNumber_ThreeSync(lisr, Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text), wv);
				}
				for (int i = 0; i < list2.Count && i < lisr.Count; i++)
				{
					NumberFilterFReturnModel numberFilterFReturnModel = list2[i];
					ContactModel contactModel = lisr[i];
					try
					{
						if (numberFilterFReturnModel.status == 999 || (!string.IsNullOrEmpty(numberFilterFReturnModel.id) && numberFilterFReturnModel.id.EndsWith("@g.us")))
						{
							contactModel.sendStatusModel.isDone = true;
							contactModel.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
							contactModel.isBusiness = false;
						}
						else if (numberFilterFReturnModel.numberExists)
						{
							contactModel.sendStatusModel.isDone = true;
							contactModel.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
							contactModel.isBusiness = numberFilterFReturnModel.isBusiness;
						}
						else
						{
							contactModel.sendStatusModel.isDone = true;
							contactModel.sendStatusModel.sendStatusEnum = SendStatusEnum.NotAvailable;
							contactModel.isBusiness = false;
						}
					}
					catch (Exception)
					{
					}
				}
				int num = wASenderGroupTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.isDone).Count();
				int num2 = wASenderGroupTransModel.contactList.Count();
				int num3 = (int)Math.Round((double)(100 * num) / (double)num2);
				updateGrid();
				lblPersentage.Text = num3 + "% " + Strings.Completed;
				try
				{
					int random = Utils.getRandom(Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text));
					await Task.Delay(TimeSpan.FromSeconds(random));
				}
				catch (Exception)
				{
				}
			}
		}
		catch (Exception)
		{
			throw;
		}
		return true;
	}

	private async void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		logger.WriteLog("Started Checking");
		if (Config.SendingType == 0 || Config.SendingType != 1)
		{
			return;
		}
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			try
			{
				logger.WriteLog("initing WAPI");
				WAPIHelper.IsWAPIInjected(driver);
			}
			catch (Exception ex)
			{
				logger.WriteLog(ex.Message);
				msg = ex.Message;
			}
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			Thread.Sleep(1000);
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
		try
		{
			foreach (ContactModel contact in wASenderGroupTransModel.contactList)
			{
				contact.number = Utils.sanitizeNumber(contact.number);
			}
			List<IEnumerable<ContactModel>> list = wASenderGroupTransModel.contactList.Chunk(Convert.ToInt32(txtdelayAfterMessages.Text)).ToList();
			foreach (IEnumerable<ContactModel> item2 in list)
			{
				List<ContactModel> contactModellist = item2.ToList();
				List<NumberFilterFReturnModel> list2 = new List<NumberFilterFReturnModel>();
				if (generalSettingsModel.browserType == 1)
				{
					list2 = await WAPIHelper.validateNumber3(driver, contactModellist, Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text));
				}
				else if (generalSettingsModel.browserType == 2)
				{
					list2 = await WPPHelper.validateNumber3(contactModellist, Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text), wv);
				}
				foreach (NumberFilterFReturnModel item in list2)
				{
					try
					{
						if (item.numberExists)
						{
							wASenderGroupTransModel.contactList.Where((ContactModel x) => x.number == item.id).FirstOrDefault().sendStatusModel.isDone = true;
							wASenderGroupTransModel.contactList.Where((ContactModel x) => x.number == item.id).FirstOrDefault().sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
							wASenderGroupTransModel.contactList.Where((ContactModel x) => x.number == item.id).FirstOrDefault().isBusiness = item.isBusiness;
						}
						else
						{
							wASenderGroupTransModel.contactList.Where((ContactModel x) => x.number == item.id).FirstOrDefault().sendStatusModel.isDone = true;
							wASenderGroupTransModel.contactList.Where((ContactModel x) => x.number == item.id).FirstOrDefault().sendStatusModel.sendStatusEnum = SendStatusEnum.NotAvailable;
							wASenderGroupTransModel.contactList.Where((ContactModel x) => x.number == item.id).FirstOrDefault().isBusiness = false;
						}
					}
					catch (Exception)
					{
					}
				}
				int num = wASenderGroupTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.isDone).Count();
				int num2 = wASenderGroupTransModel.contactList.Count();
				int percentProgress = (int)Math.Round((double)(100 * num) / (double)num2);
				worker.ReportProgress(percentProgress);
				try
				{
					int random = Utils.getRandom(Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text));
					Thread.Sleep(TimeSpan.FromSeconds(random));
				}
				catch (Exception)
				{
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void updateGrid()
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
				gridStatus.Rows[index].Cells[2].Value = contact.sendStatusModel.sendStatusEnum;
				gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
				contact.logged = true;
				num++;
			}
		}
	}

	private void worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
	{
		lblPersentage.Text = e.ProgressPercentage + "% " + Strings.Completed;
		int num = 1;
		foreach (ContactModel contact in wASenderGroupTransModel.contactList)
		{
			if (contact.sendStatusModel.isDone && !contact.logged)
			{
				int index = gridStatus.Rows.Count - 1;
				gridStatus.Rows.Add();
				gridStatus.Rows[index].Cells[0].Value = (gridStatus.Rows.Count - 1).ToString();
				gridStatus.Rows[index].Cells[1].Value = contact.number;
				gridStatus.Rows[index].Cells[2].Value = contact.sendStatusModel.sendStatusEnum;
				gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
				contact.logged = true;
				num++;
			}
		}
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		ChangeCampStatus(CampaignStatusEnum.Finish);
		lblPersentage.Text = "100% " + Strings.Completed;
		stopProgressbar();
	}

	private void btnSTart_Click(object sender, EventArgs e)
	{
		lblPersentage.Text = "0% " + Strings.Completed;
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

	private async void ValidateControlsGroup()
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
				string number = ((gridTargetsGroup.Rows[i].Cells[0].Value == null) ? "" : gridTargetsGroup.Rows[i].Cells[0].Value.ToString());
				number = number.SanitizeNumber();
				ContactModel contactModel = new ContactModel
				{
					number = number,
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
			longMessage = "dfg"
		});
		wASenderGroupTransModel.validationFailures = new WASenderSingleTransModelValidator().Validate(wASenderGroupTransModel).Errors;
		wASenderGroupTransModel.settings = new SingleSettingModel();
		wASenderGroupTransModel.settings.delayAfterMessages = Convert.ToInt32(txtdelayAfterMessages.Text);
		wASenderGroupTransModel.settings.delayAfterMessagesFrom = Convert.ToInt32(txtdelayAfterMessagesFrom.Text);
		wASenderGroupTransModel.settings.delayAfterMessagesTo = Convert.ToInt32(txtdelayAfterMessagesTo.Text);
		if (showValidationErrorIfAnyGroup() && campaignStatusEnum != CampaignStatusEnum.Running)
		{
			IsStopped = false;
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
			try
			{
				await startChecking();
			}
			catch (Exception)
			{
			}
			ChangeCampStatus(CampaignStatusEnum.Finish);
			stopProgressbar();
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
		}
		catch (Exception)
		{
		}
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

	private void materialButton3_Click_1(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "Number_Filter_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("MemberListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.Number;
			excelWorksheet.Cells[1, 2].Value = Strings.Status;
			for (int i = 0; i < wASenderGroupTransModel.contactList.Count(); i++)
			{
				excelWorksheet.Cells[i + 2, 1].Value = wASenderGroupTransModel.contactList[i].number;
				excelWorksheet.Cells[i + 2, 2].Value = wASenderGroupTransModel.contactList[i].sendStatusModel.sendStatusEnum;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "NumberFilter.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		GenerateNumbers generateNumbers = new GenerateNumbers(this);
		generateNumbers.ShowDialog();
	}

	private void materialButton2_Click_1(object sender, EventArgs e)
	{
		if (campaignStatusEnum == CampaignStatusEnum.Finish)
		{
			BusinessExtractor businessExtractor = new BusinessExtractor(wASenderGroupTransModel, this);
			businessExtractor.ShowDialog();
		}
	}

	private void materialButton5_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "Number_Filter_Available_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("MemberListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.Number;
			excelWorksheet.Cells[1, 2].Value = Strings.Status;
			List<ContactModel> list = wASenderGroupTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.sendStatusEnum == SendStatusEnum.Available).ToList();
			for (int num = 0; num < list.Count(); num++)
			{
				excelWorksheet.Cells[num + 2, 1].Value = list[num].number;
				excelWorksheet.Cells[num + 2, 2].Value = list[num].sendStatusModel.sendStatusEnum;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "NumberFilter_Available.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void addCountryCodeToolStripMenuItem_Click(object sender, EventArgs e)
	{
		CountryCodeInput countryCodeInput = new CountryCodeInput(this);
		countryCodeInput.ShowDialog();
	}

	public void CountryCOdeAdded(string code)
	{
		foreach (DataGridViewRow item in (IEnumerable)gridTargetsGroup.Rows)
		{
			if (!string.IsNullOrEmpty(Convert.ToString(item.Cells[0].Value)))
			{
				item.Cells[0].Value = code + item.Cells[0].Value;
			}
		}
	}

	public void ReturnPasteNumber(List<string> numbers)
	{
		int num = gridTargetsGroup.Rows.Count - 1;
		for (int i = 0; i < numbers.Count(); i++)
		{
			try
			{
				gridTargetsGroup.Rows.Add();
				string text = numbers[i];
				text = text.Replace("+", "");
				text = text.Replace(" ", "");
				text = text.Replace(" ", "");
				gridTargetsGroup.Rows[num].Cells[0].Value = text;
				num++;
			}
			catch (Exception)
			{
			}
		}
	}

	private void importNumbersToolStripMenuItem_Click(object sender, EventArgs e)
	{
		PasteNumber pasteNumber = new PasteNumber(this);
		pasteNumber.ShowDialog();
	}

	private void removeDuplicatesToolStripMenuItem_Click(object sender, EventArgs e)
	{
		List<string> list = new List<string>();
		foreach (DataGridViewRow item in (IEnumerable)gridTargetsGroup.Rows)
		{
			if (item.Cells[0].Value != null)
			{
				list.Add(item.Cells[0].Value.ToString());
			}
		}
		List<string> list2 = list.Distinct().ToList();
		gridTargetsGroup.Rows.Clear();
		foreach (string item2 in list2)
		{
			gridTargetsGroup.Rows.Add(item2, "");
		}
	}

	private void gridTargetsGroup_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
	{
		lblCount.Text = gridTargetsGroup.Rows.Count.ToString();
	}

	private void gridTargetsGroup_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
	{
		lblCount.Text = gridTargetsGroup.Rows.Count.ToString();
	}

	private void gridTargetsGroup_MouseClick(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Right)
		{
			contextMenuStrip2.Show(gridTargetsGroup, new Point(e.Location.X, e.Location.Y));
		}
	}

	private void deleteAllRowsToolStripMenuItem_Click(object sender, EventArgs e)
	{
		gridTargetsGroup.Rows.Clear();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NumberFilter));
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.materialCard4 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.lblCount = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.gridTargetsGroup = new System.Windows.Forms.DataGridView();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.pictureBox4 = new System.Windows.Forms.PictureBox();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.btnSTart = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialCard5 = new MaterialSkin.Controls.MaterialCard();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.label8 = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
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
		this.pictureBox3 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton5 = new MaterialSkin.Controls.MaterialButton();
		this.contextMenuStrip2 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.addCountryCodeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.importNumbersToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.removeDuplicatesToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.deleteAllRowsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ChatName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialCard4.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox4).BeginInit();
		this.materialCard2.SuspendLayout();
		this.materialCard5.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).BeginInit();
		this.contextMenuStrip2.SuspendLayout();
		base.SuspendLayout();
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(575, 46);
		this.lblInitStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(85, 13);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard4.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard4.Controls.Add(this.materialButton4);
		this.materialCard4.Controls.Add(this.lblCount);
		this.materialCard4.Controls.Add(this.materialButton1);
		this.materialCard4.Controls.Add(this.gridTargetsGroup);
		this.materialCard4.Controls.Add(this.pictureBox4);
		this.materialCard4.Depth = 0;
		this.materialCard4.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard4.Location = new System.Drawing.Point(13, 23);
		this.materialCard4.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard4.Size = new System.Drawing.Size(293, 558);
		this.materialCard4.TabIndex = 15;
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_numeric_24px;
		this.materialButton4.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton4.Location = new System.Drawing.Point(82, 520);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(199, 29);
		this.materialButton4.TabIndex = 8;
		this.materialButton4.Text = "Generate Numbers";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.lblCount.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblCount.AutoSize = true;
		this.lblCount.ForeColor = System.Drawing.Color.Black;
		this.lblCount.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.lblCount.Location = new System.Drawing.Point(15, 520);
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
		this.gridTargetsGroup.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.gridTargetsGroup.Name = "gridTargetsGroup";
		this.gridTargetsGroup.RowTemplate.Height = 24;
		this.gridTargetsGroup.Size = new System.Drawing.Size(266, 437);
		this.gridTargetsGroup.TabIndex = 1;
		this.gridTargetsGroup.RowsAdded += new System.Windows.Forms.DataGridViewRowsAddedEventHandler(gridTargetsGroup_RowsAdded);
		this.gridTargetsGroup.RowsRemoved += new System.Windows.Forms.DataGridViewRowsRemovedEventHandler(gridTargetsGroup_RowsRemoved);
		this.gridTargetsGroup.MouseClick += new System.Windows.Forms.MouseEventHandler(gridTargetsGroup_MouseClick);
		this.Column2.HeaderText = "Numbers";
		this.Column2.Name = "Column2";
		this.Column2.Width = 250;
		this.pictureBox4.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox4.Location = new System.Drawing.Point(13, 6);
		this.pictureBox4.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.pictureBox4.Name = "pictureBox4";
		this.pictureBox4.Size = new System.Drawing.Size(64, 63);
		this.pictureBox4.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox4.TabIndex = 6;
		this.pictureBox4.TabStop = false;
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lblPersentage);
		this.materialCard2.Controls.Add(this.btnSTart);
		this.materialCard2.Controls.Add(this.lblRunStatus);
		this.materialCard2.Controls.Add(this.label7);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(325, 263);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.Size = new System.Drawing.Size(695, 60);
		this.materialCard2.TabIndex = 16;
		this.lblPersentage.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblPersentage.AutoSize = true;
		this.lblPersentage.Location = new System.Drawing.Point(534, 39);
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
		this.btnSTart.Location = new System.Drawing.Point(106, 16);
		this.btnSTart.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnSTart.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSTart.Name = "btnSTart";
		this.btnSTart.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSTart.Size = new System.Drawing.Size(247, 29);
		this.btnSTart.TabIndex = 10;
		this.btnSTart.Text = "Start";
		this.btnSTart.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSTart.UseAccentColor = false;
		this.btnSTart.UseVisualStyleBackColor = true;
		this.btnSTart.Click += new System.EventHandler(btnSTart_Click);
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(575, 15);
		this.lblRunStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(85, 13);
		this.lblRunStatus.TabIndex = 9;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(528, 15);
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
		this.materialCard5.Location = new System.Drawing.Point(325, 335);
		this.materialCard5.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard5.Name = "materialCard5";
		this.materialCard5.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard5.Size = new System.Drawing.Size(695, 197);
		this.materialCard5.TabIndex = 17;
		this.gridStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridStatus.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridStatus.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridStatus.Columns.AddRange(this.Column1, this.ChatName, this.Status);
		this.gridStatus.Location = new System.Drawing.Point(16, 37);
		this.gridStatus.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.RowTemplate.Height = 24;
		this.gridStatus.Size = new System.Drawing.Size(639, 147);
		this.gridStatus.TabIndex = 9;
		this.label8.AutoSize = true;
		this.label8.Location = new System.Drawing.Point(21, 11);
		this.label8.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label8.Name = "label8";
		this.label8.Size = new System.Drawing.Size(25, 13);
		this.label8.TabIndex = 7;
		this.label8.Text = "Log";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(528, 46);
		this.label5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(37, 13);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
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
		this.materialCard3.Location = new System.Drawing.Point(325, 23);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.Size = new System.Drawing.Size(695, 106);
		this.materialCard3.TabIndex = 13;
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
		this.materialLabel6.Size = new System.Drawing.Size(101, 17);
		this.materialLabel6.TabIndex = 26;
		this.materialLabel6.Text = "Number Check";
		this.txtdelayAfterMessages.Location = new System.Drawing.Point(436, 39);
		this.txtdelayAfterMessages.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.txtdelayAfterMessages.Name = "txtdelayAfterMessages";
		this.txtdelayAfterMessages.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessages.TabIndex = 25;
		this.txtdelayAfterMessages.Text = "100";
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
		this.txtdelayAfterMessagesTo.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.txtdelayAfterMessagesTo.Name = "txtdelayAfterMessagesTo";
		this.txtdelayAfterMessagesTo.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesTo.TabIndex = 23;
		this.txtdelayAfterMessagesTo.Text = "10";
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
		this.txtdelayAfterMessagesFrom.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.txtdelayAfterMessagesFrom.Name = "txtdelayAfterMessagesFrom";
		this.txtdelayAfterMessagesFrom.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesFrom.TabIndex = 21;
		this.txtdelayAfterMessagesFrom.Text = "1";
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
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(64, 63);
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
		this.materialCard1.Location = new System.Drawing.Point(325, 143);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.Size = new System.Drawing.Size(695, 106);
		this.materialCard1.TabIndex = 14;
		this.pictureBox3.Image = HelloWhats.Properties.Resources.nn3;
		this.pictureBox3.Location = new System.Drawing.Point(16, 27);
		this.pictureBox3.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.pictureBox3.Name = "pictureBox3";
		this.pictureBox3.Size = new System.Drawing.Size(64, 63);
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
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1033, 13);
		this.progressBar1.TabIndex = 18;
		this.progressBar1.Visible = false;
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_xls_export_24px_1;
		this.materialButton3.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton3.Location = new System.Drawing.Point(326, 548);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(144, 29);
		this.materialButton3.TabIndex = 22;
		this.materialButton3.Text = "Export All";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click_1);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_xls_export_24px_1;
		this.materialButton2.Image = HelloWhats.Properties.Resources.icons8_swab_48px1;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(732, 548);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(266, 29);
		this.materialButton2.TabIndex = 23;
		this.materialButton2.Text = "Business Extractor";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click_1);
		this.materialButton5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton5.Depth = 0;
		this.materialButton5.HighEmphasis = true;
		this.materialButton5.Icon = HelloWhats.Properties.Resources.icons8_xls_export_24px_1;
		this.materialButton5.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton5.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton5.Location = new System.Drawing.Point(476, 548);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton5.Size = new System.Drawing.Size(202, 29);
		this.materialButton5.TabIndex = 24;
		this.materialButton5.Text = "Export Available";
		this.materialButton5.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton5.UseAccentColor = false;
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		this.contextMenuStrip2.ImageScalingSize = new System.Drawing.Size(22, 22);
		this.contextMenuStrip2.Items.AddRange(new System.Windows.Forms.ToolStripItem[4] { this.addCountryCodeToolStripMenuItem, this.importNumbersToolStripMenuItem, this.removeDuplicatesToolStripMenuItem, this.deleteAllRowsToolStripMenuItem });
		this.contextMenuStrip2.Name = "contextMenuStrip2";
		this.contextMenuStrip2.Size = new System.Drawing.Size(192, 116);
		this.addCountryCodeToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_plus_math_24px;
		this.addCountryCodeToolStripMenuItem.Name = "addCountryCodeToolStripMenuItem";
		this.addCountryCodeToolStripMenuItem.Size = new System.Drawing.Size(191, 28);
		this.addCountryCodeToolStripMenuItem.Text = "Add Country Code";
		this.addCountryCodeToolStripMenuItem.Click += new System.EventHandler(addCountryCodeToolStripMenuItem_Click);
		this.importNumbersToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_copy_24px;
		this.importNumbersToolStripMenuItem.Name = "importNumbersToolStripMenuItem";
		this.importNumbersToolStripMenuItem.Size = new System.Drawing.Size(191, 28);
		this.importNumbersToolStripMenuItem.Text = "Copy Paste Numbers";
		this.importNumbersToolStripMenuItem.Click += new System.EventHandler(importNumbersToolStripMenuItem_Click);
		this.removeDuplicatesToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_remove_data_24px;
		this.removeDuplicatesToolStripMenuItem.Name = "removeDuplicatesToolStripMenuItem";
		this.removeDuplicatesToolStripMenuItem.Size = new System.Drawing.Size(191, 28);
		this.removeDuplicatesToolStripMenuItem.Text = "Remove Duplicates";
		this.removeDuplicatesToolStripMenuItem.Click += new System.EventHandler(removeDuplicatesToolStripMenuItem_Click);
		this.deleteAllRowsToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_Delete_24px;
		this.deleteAllRowsToolStripMenuItem.Name = "deleteAllRowsToolStripMenuItem";
		this.deleteAllRowsToolStripMenuItem.Size = new System.Drawing.Size(191, 28);
		this.deleteAllRowsToolStripMenuItem.Text = "Delete All Rows";
		this.deleteAllRowsToolStripMenuItem.Click += new System.EventHandler(deleteAllRowsToolStripMenuItem_Click);
		this.Column1.HeaderText = "#";
		this.Column1.Name = "Column1";
		this.ChatName.HeaderText = "ChatName";
		this.ChatName.Name = "ChatName";
		this.ChatName.ReadOnly = true;
		this.Status.HeaderText = "Status";
		this.Status.Name = "Status";
		this.Status.ReadOnly = true;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(1033, 595);
		base.Controls.Add(this.materialButton5);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialButton3);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard4);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard5);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		base.Name = "NumberFilter";
		base.Padding = new System.Windows.Forms.Padding(2, 8, 2, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "NumberFilter";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(NumberFilter_FormClosing);
		base.Load += new System.EventHandler(NumberFilter_Load);
		this.materialCard4.ResumeLayout(false);
		this.materialCard4.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox4).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		this.materialCard5.ResumeLayout(false);
		this.materialCard5.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).EndInit();
		this.contextMenuStrip2.ResumeLayout(false);
		base.ResumeLayout(false);
	}
}