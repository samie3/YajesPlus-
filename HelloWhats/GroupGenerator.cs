using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using OpenQA.Selenium;
using HelloWhats.Alerts;
using HelloWhats.CustomInputs;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.UI;
using WASender.enums;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class GroupGenerator : MyMaterialPopOp
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private WaSenderForm waSenderForm;

	private CampaignStatusEnum campaignStatusEnum;

	private System.Windows.Forms.Timer timerRunner;

	private Logger logger;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private GroupGeneratorModel groupGeneratorModel;

	private IContainer components;

	private Panel materialCard4;

	private Label lblStep1Title;

	private Label lblStep1Note;

	private Label lblNamePrefix;

	private TextBox materialTextBox21;

	private Label lblNumberStep;

	private TextBox materialTextBox22;

	private Label lblNameSuffix;

	private TextBox materialTextBox23;

	private Label lblNumberToAdd;

	private TextBox materialTextBox24;

	private Label lblGroupTotal;

	private TextBox materialTextBox25;

	private Button materialButton1;

	private ProgressBar progressBar1;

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

	private Label lblStep3Note;

	private Label label5;

	private Label lblInitStatus;

	private Button btnInitWA;

	private Label label7;

	private Label lblRunStatus;

	private Label lblPersentage;

	private Button btnSTart;

	private Panel materialCard5;

	private Label label8;

	private DataGridView gridStatus;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn GroupName;

	private DataGridViewTextBoxColumn Status;

	public GroupGenerator(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		logger = new Logger("GroupGenerator");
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

	private void initWABrowser()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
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
						Utils.LogError("GroupGenerator", ex2);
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
			bool IsAllinitiated = false;
			List<bool> initList = new List<bool>();
			foreach (TabPage tabPage3 in browser.tabControl1.TabPages)
			{
				WebView2 webView = (WebView2)tabPage3.Controls.Find("webView21", searchAllChildren: true)[0];
				initList.Add(await WPPHelper.isWaInited(webView));
			}
			if (initList.Where((bool x) => x).Count() == browser.tabControl1.TabPages.Count)
			{
				IsAllinitiated = true;
			}
			if (!IsAllinitiated)
			{
				return;
			}
			timerInitChecker.Stop();
			foreach (TabPage tabPage4 in browser.tabControl1.TabPages)
			{
				WebView2 webView2 = (WebView2)tabPage4.Controls.Find("webView21", searchAllChildren: true)[0];
				MainUC mainUC = (MainUC)tabPage4.Controls.Find("MainUC", searchAllChildren: true)[0];
				if (!(await WPPHelper.isWPPinjected(webView2)))
				{
					mainUC._isWPPIJected = false;
				}
			}
			await Task.Delay(1000);
			ChangeInitStatus(InitStatusEnum.Initialised);
			initBackgroundWorker();
		}
		catch (Exception)
		{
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

	private async void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		logger.WriteLog("Started");
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
				Thread.Sleep(1000);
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
		int num = Convert.ToInt32(txtdelayAfterMessages.Text);
		if (num >= groupGeneratorModel.contactList.Count())
		{
			num = groupGeneratorModel.contactList.Count();
		}
		List<IEnumerable<ContactModel>> list = groupGeneratorModel.contactList.Chunk(num).ToList();
		foreach (IEnumerable<ContactModel> item in list)
		{
			List<ContactModel> list2 = item.ToList();
			foreach (ContactModel item2 in list2)
			{
				if (generalSettingsModel.browserType == 1)
				{
					logger.WriteLog("creating " + item2.name);
					try
					{
						WAPIHelper.CreateGroup(driver, item2.name, groupGeneratorModel.DefaultNumberAdd);
						item2.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
						item2.sendStatusModel.isDone = true;
					}
					catch (Exception ex2)
					{
						item2.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
						item2.sendStatusModel.isDone = true;
						logger.WriteLog("Error " + ex2.Message);
					}
				}
				else if (generalSettingsModel.browserType == 2)
				{
					logger.WriteLog("creating " + item2.name);
					try
					{
						string text = WPPHelper.CreateGroup(wv, item2.name, groupGeneratorModel.DefaultNumberAdd);
						if (!string.IsNullOrEmpty(text) && text != "{}" && text != "null" && text.Contains("\"id\":"))
						{
							item2.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
							item2.sendStatusModel.isDone = true;
						}
						else
						{
							item2.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
							item2.sendStatusModel.isDone = true;
						}
					}
					catch (Exception ex3)
					{
						item2.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
						item2.sendStatusModel.isDone = true;
						logger.WriteLog("Error - " + ex3.Message);
					}
				}
				try
				{
					int random = Utils.getRandom(Convert.ToInt32(txtdelayAfterEveryMessageFrom.Text), Convert.ToInt32(txtdelayAfterEveryMessageTo.Text));
					Thread.Sleep(TimeSpan.FromSeconds(random));
				}
				catch (Exception)
				{
				}
			}
			try
			{
				int random2 = Utils.getRandom(Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text));
				Thread.Sleep(TimeSpan.FromSeconds(random2));
			}
			catch (Exception)
			{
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

	private void GroupGenerator_Load(object sender, EventArgs e)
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
		Text = Strings.BulkGroupGenerator;
		materialLabel9.Text = Strings.Wait;
		btnInitWA.Text = Strings.ClicktoInitiate;
		gridStatus.Columns[2].HeaderText = Strings.Status;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		label8.Text = Strings.Log;
	}

	public void init()
	{
		logger.WriteLog("init");
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
		materialCheckbox1.Checked = true;
		materialCheckbox2.Checked = true;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		ValidateControl();
	}

	private bool ValidateControl()
	{
		string text = "";
		bool flag = true;
		if (materialTextBox21.Text == "")
		{
			text = Strings.GroupNamePrefix + " " + Strings.ShouldNotbeempty;
			flag = false;
		}
		if (materialTextBox22.Text == "")
		{
			text = Strings.Increment + " " + Strings.ShouldNotbeempty;
			flag = false;
		}
		try
		{
			Convert.ToInt32(materialTextBox22.Text);
		}
		catch (Exception)
		{
			text = Strings.Increment + " " + Strings.IsNotValid;
			flag = false;
		}
		if (materialTextBox24.Text == "")
		{
			text = Strings.DefaultNumberAdd + " " + Strings.ShouldNotbeempty;
			flag = false;
		}
		if (materialTextBox25.Text == "")
		{
			text = Strings.GenerateTotalGroups + " " + Strings.ShouldNotbeempty;
			flag = false;
		}
		try
		{
			Convert.ToInt32(materialTextBox25.Text);
		}
		catch (Exception)
		{
			text = Strings.GenerateTotalGroups + " " + Strings.IsNotValid;
			flag = false;
		}
		if (text != "")
		{
			MessageBox.Show(text, Strings.Errors, MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
		flag = SetFocusIfEmpty(txtdelayAfterMessagesFrom);
		flag = SetFocusIfEmpty(txtdelayAfterMessagesTo);
		flag = SetFocusIfEmpty(txtdelayAfterMessages);
		flag = SetFocusIfEmpty(txtdelayAfterEveryMessageFrom);
		return SetFocusIfEmpty(txtdelayAfterEveryMessageTo);
	}

	private bool SetFocusIfEmpty(TextBox txt)
	{
		bool result = true;
		if (txt.Text == "")
		{
			txt.Focus();
			result = false;
		}
		try
		{
			Convert.ToInt32(txt.Text);
		}
		catch (Exception)
		{
			txt.Focus();
			result = false;
		}
		return result;
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		if (ValidateControl())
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
	}

	private void btnSTart_Click(object sender, EventArgs e)
	{
		if (campaignStatusEnum == CampaignStatusEnum.Finish)
		{
			gridStatus.Rows.Clear();
		}
		if (campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
		}
		else
		{
			ValidateControlsGroup();
		}
	}

	private void ValidateControlsGroup()
	{
		groupGeneratorModel = new GroupGeneratorModel();
		groupGeneratorModel.contactList = new List<ContactModel>();
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleaseFollowStepnoThree, Alert.enmType.Error);
			return;
		}
		int num = Convert.ToInt32(materialTextBox25.Text);
		int num2 = Convert.ToInt32(materialTextBox22.Text);
		groupGeneratorModel.contactList = new List<ContactModel>();
		for (int i = 0; i < num; i++)
		{
			ContactModel contactModel = new ContactModel();
			contactModel.name = materialTextBox21.Text + num2 + materialTextBox23.Text;
			contactModel.sendStatusModel = new SendStatusModel
			{
				isDone = false
			};
			groupGeneratorModel.contactList.Add(contactModel);
			num2 += Convert.ToInt32(materialTextBox22.Text);
		}
		groupGeneratorModel.DefaultNumberAdd = materialTextBox24.Text;
		groupGeneratorModel.singleSettingModel = new SingleSettingModel();
		groupGeneratorModel.singleSettingModel.delayAfterMessages = Convert.ToInt32(txtdelayAfterMessages.Text);
		groupGeneratorModel.singleSettingModel.delayAfterMessagesFrom = Convert.ToInt32(txtdelayAfterMessagesFrom.Text);
		groupGeneratorModel.singleSettingModel.delayAfterMessagesTo = Convert.ToInt32(txtdelayAfterMessagesTo.Text);
		groupGeneratorModel.singleSettingModel.delayAfterEveryMessageFrom = Convert.ToInt32(txtdelayAfterEveryMessageFrom.Text);
		groupGeneratorModel.singleSettingModel.delayAfterEveryMessageTo = Convert.ToInt32(txtdelayAfterEveryMessageTo.Text);
		if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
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
		int num = 1;
		foreach (ContactModel contact in groupGeneratorModel.contactList)
		{
			if (contact.sendStatusModel.isDone && !contact.logged)
			{
				int num2 = gridStatus.Rows.Count - 1;
				gridStatus.Rows.Add();
				gridStatus.Rows[num2].Cells[0].Value = num2 + 1;
				gridStatus.Rows[num2].Cells[1].Value = contact.name;
				gridStatus.Rows[num2].Cells[2].Value = contact.sendStatusModel.sendStatusEnum;
				gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
				contact.logged = true;
				num++;
			}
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

	private void GroupGenerator_FormClosing(object sender, FormClosingEventArgs e)
	{
		logger.Complete();
		waSenderForm.Show();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GroupGenerator));
		this.materialCard4 = Theme.CreateCard(330, 464);
		this.lblStep1Title = new System.Windows.Forms.Label();
		this.lblStep1Note = new System.Windows.Forms.Label();
		this.lblNamePrefix = new System.Windows.Forms.Label();
		this.materialTextBox21 = new System.Windows.Forms.TextBox();
		this.lblNumberStep = new System.Windows.Forms.Label();
		this.materialTextBox22 = new System.Windows.Forms.TextBox();
		this.lblNameSuffix = new System.Windows.Forms.Label();
		this.materialTextBox23 = new System.Windows.Forms.TextBox();
		this.lblNumberToAdd = new System.Windows.Forms.Label();
		this.materialTextBox24 = new System.Windows.Forms.TextBox();
		this.lblGroupTotal = new System.Windows.Forms.Label();
		this.materialTextBox25 = new System.Windows.Forms.TextBox();
		this.materialButton1 = new System.Windows.Forms.Button();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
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
		this.materialCard1 = Theme.CreateCard(622, 136);
		this.lblStep3Title = new System.Windows.Forms.Label();
		this.lblStep3Note = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.btnInitWA = new System.Windows.Forms.Button();
		this.label7 = new System.Windows.Forms.Label();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.btnSTart = new System.Windows.Forms.Button();
		this.materialCard5 = Theme.CreateCard(622, 192);
		this.label8 = new System.Windows.Forms.Label();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.GroupName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		base.SuspendLayout();
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard4.Controls.Add(this.lblStep1Title);
		this.materialCard4.Controls.Add(this.lblStep1Note);
		this.materialCard4.Controls.Add(this.lblNamePrefix);
		this.materialCard4.Controls.Add(this.materialTextBox21);
		this.materialCard4.Controls.Add(this.lblNumberStep);
		this.materialCard4.Controls.Add(this.materialTextBox22);
		this.materialCard4.Controls.Add(this.lblNameSuffix);
		this.materialCard4.Controls.Add(this.materialTextBox23);
		this.materialCard4.Controls.Add(this.lblNumberToAdd);
		this.materialCard4.Controls.Add(this.materialTextBox24);
		this.materialCard4.Controls.Add(this.lblGroupTotal);
		this.materialCard4.Controls.Add(this.materialTextBox25);
		this.materialCard4.Controls.Add(this.materialButton1);
		this.materialCard4.Location = new System.Drawing.Point(16, 16);
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.TabIndex = 16;
		this.lblStep1Title.AutoSize = true;
		this.lblStep1Title.Font = ToolStyle.TitleFont;
		this.lblStep1Title.ForeColor = ToolStyle.Navy;
		this.lblStep1Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep1Title.Name = "lblStep1Title";
		this.lblStep1Title.Size = new System.Drawing.Size(298, 22);
		this.lblStep1Title.TabIndex = 7;
		this.lblStep1Title.Text = "1  Group names and numbers";
		this.lblStep1Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep1Note.AutoSize = true;
		this.lblStep1Note.Font = ToolStyle.BodyFont;
		this.lblStep1Note.ForeColor = ToolStyle.Muted;
		this.lblStep1Note.Location = new System.Drawing.Point(16, 36);
		this.lblStep1Note.Name = "lblStep1Note";
		this.lblStep1Note.Size = new System.Drawing.Size(298, 20);
		this.lblStep1Note.TabIndex = 37;
		this.lblStep1Note.Text = "Name = text before + number + text after.";
		this.lblStep1Note.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblNamePrefix.AutoSize = false;
		this.lblNamePrefix.Font = ToolStyle.BodyFont;
		this.lblNamePrefix.Location = new System.Drawing.Point(16, 72);
		this.lblNamePrefix.Name = "lblNamePrefix";
		this.lblNamePrefix.Size = new System.Drawing.Size(298, 18);
		this.lblNamePrefix.TabIndex = 38;
		this.lblNamePrefix.Text = "Text before the number";
		this.materialTextBox21.Font = ToolStyle.BodyFont;
		this.materialTextBox21.Location = new System.Drawing.Point(16, 92);
		this.materialTextBox21.Name = "materialTextBox21";
		this.materialTextBox21.Size = new System.Drawing.Size(298, 24);
		this.materialTextBox21.TabIndex = 0;
		this.lblNumberStep.AutoSize = false;
		this.lblNumberStep.Font = ToolStyle.BodyFont;
		this.lblNumberStep.Location = new System.Drawing.Point(16, 138);
		this.lblNumberStep.Name = "lblNumberStep";
		this.lblNumberStep.Size = new System.Drawing.Size(298, 18);
		this.lblNumberStep.TabIndex = 39;
		this.lblNumberStep.Text = "Number step (1 gives 1, 2, 3, ...)";
		this.materialTextBox22.Font = ToolStyle.BodyFont;
		this.materialTextBox22.Location = new System.Drawing.Point(16, 158);
		this.materialTextBox22.Name = "materialTextBox22";
		this.materialTextBox22.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox22.Size = new System.Drawing.Size(298, 24);
		this.materialTextBox22.TabIndex = 1;
		this.materialTextBox22.Text = "1";
		this.lblNameSuffix.AutoSize = false;
		this.lblNameSuffix.Font = ToolStyle.BodyFont;
		this.lblNameSuffix.Location = new System.Drawing.Point(16, 204);
		this.lblNameSuffix.Name = "lblNameSuffix";
		this.lblNameSuffix.Size = new System.Drawing.Size(298, 18);
		this.lblNameSuffix.TabIndex = 40;
		this.lblNameSuffix.Text = "Text after the number (optional)";
		this.materialTextBox23.Font = ToolStyle.BodyFont;
		this.materialTextBox23.Location = new System.Drawing.Point(16, 224);
		this.materialTextBox23.Name = "materialTextBox23";
		this.materialTextBox23.Size = new System.Drawing.Size(298, 24);
		this.materialTextBox23.TabIndex = 2;
		this.lblNumberToAdd.AutoSize = false;
		this.lblNumberToAdd.Font = ToolStyle.BodyFont;
		this.lblNumberToAdd.Location = new System.Drawing.Point(16, 270);
		this.lblNumberToAdd.Name = "lblNumberToAdd";
		this.lblNumberToAdd.Size = new System.Drawing.Size(298, 18);
		this.lblNumberToAdd.TabIndex = 41;
		this.lblNumberToAdd.Text = "Number to add to each group";
		this.materialTextBox24.Font = ToolStyle.BodyFont;
		this.materialTextBox24.ImeMode = System.Windows.Forms.ImeMode.Off;
		this.materialTextBox24.Location = new System.Drawing.Point(16, 290);
		this.materialTextBox24.Name = "materialTextBox24";
		this.materialTextBox24.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox24.Size = new System.Drawing.Size(298, 24);
		this.materialTextBox24.TabIndex = 3;
		this.lblGroupTotal.AutoSize = false;
		this.lblGroupTotal.Font = ToolStyle.BodyFont;
		this.lblGroupTotal.Location = new System.Drawing.Point(16, 336);
		this.lblGroupTotal.Name = "lblGroupTotal";
		this.lblGroupTotal.Size = new System.Drawing.Size(298, 18);
		this.lblGroupTotal.TabIndex = 42;
		this.lblGroupTotal.Text = "How many groups to create";
		this.materialTextBox25.Font = ToolStyle.BodyFont;
		this.materialTextBox25.Location = new System.Drawing.Point(16, 356);
		this.materialTextBox25.Name = "materialTextBox25";
		this.materialTextBox25.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox25.Size = new System.Drawing.Size(298, 24);
		this.materialTextBox25.TabIndex = 4;
		this.materialTextBox25.Text = "10";
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton1.Location = new System.Drawing.Point(16, 408);
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.Size = new System.Drawing.Size(140, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Check fields";
		this.materialButton1.UseVisualStyleBackColor = false;
		Theme.StyleSecondary(this.materialButton1);
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 0);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1000, 6);
		this.progressBar1.TabIndex = 19;
		this.progressBar1.Visible = false;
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
		this.materialCard3.TabIndex = 20;
		this.lblStep2Title.AutoSize = true;
		this.lblStep2Title.Font = ToolStyle.TitleFont;
		this.lblStep2Title.ForeColor = ToolStyle.Navy;
		this.lblStep2Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep2Title.Name = "lblStep2Title";
		this.lblStep2Title.Size = new System.Drawing.Size(150, 22);
		this.lblStep2Title.TabIndex = 19;
		this.lblStep2Title.Text = "2  Settings";
		this.lblStep2Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep2Note.AutoSize = true;
		this.lblStep2Note.Font = ToolStyle.BodyFont;
		this.lblStep2Note.ForeColor = ToolStyle.Muted;
		this.lblStep2Note.Location = new System.Drawing.Point(110, 12);
		this.lblStep2Note.Name = "lblStep2Note";
		this.lblStep2Note.Size = new System.Drawing.Size(456, 22);
		this.lblStep2Note.TabIndex = 43;
		this.lblStep2Note.Text = "Waits keep your account safe while groups are created.";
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
		this.txtdelayAfterMessagesFrom.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtdelayAfterMessagesFrom.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessagesFrom.TabIndex = 6;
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
		this.txtdelayAfterMessagesTo.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtdelayAfterMessagesTo.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessagesTo.TabIndex = 7;
		this.txtdelayAfterMessagesTo.Text = "20";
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
		this.txtdelayAfterMessages.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtdelayAfterMessages.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessages.TabIndex = 8;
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
		this.txtdelayAfterEveryMessageFrom.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtdelayAfterEveryMessageFrom.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterEveryMessageFrom.TabIndex = 9;
		this.txtdelayAfterEveryMessageFrom.Text = "1";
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
		this.txtdelayAfterEveryMessageTo.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.txtdelayAfterEveryMessageTo.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterEveryMessageTo.TabIndex = 10;
		this.txtdelayAfterEveryMessageTo.Text = "10";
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
		this.materialCard1.Controls.Add(this.lblStep3Note);
		this.materialCard1.Controls.Add(this.label5);
		this.materialCard1.Controls.Add(this.lblInitStatus);
		this.materialCard1.Controls.Add(this.btnInitWA);
		this.materialCard1.Controls.Add(this.label7);
		this.materialCard1.Controls.Add(this.lblRunStatus);
		this.materialCard1.Controls.Add(this.lblPersentage);
		this.materialCard1.Controls.Add(this.btnSTart);
		this.materialCard1.Location = new System.Drawing.Point(362, 140);
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.TabIndex = 21;
		this.lblStep3Title.AutoSize = true;
		this.lblStep3Title.Font = ToolStyle.TitleFont;
		this.lblStep3Title.ForeColor = ToolStyle.Navy;
		this.lblStep3Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep3Title.Name = "lblStep3Title";
		this.lblStep3Title.Size = new System.Drawing.Size(130, 22);
		this.lblStep3Title.TabIndex = 44;
		this.lblStep3Title.Text = "3  Create";
		this.lblStep3Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep3Note.AutoSize = true;
		this.lblStep3Note.Font = ToolStyle.BodyFont;
		this.lblStep3Note.ForeColor = ToolStyle.Muted;
		this.lblStep3Note.Location = new System.Drawing.Point(98, 12);
		this.lblStep3Note.Name = "lblStep3Note";
		this.lblStep3Note.Size = new System.Drawing.Size(468, 22);
		this.lblStep3Note.TabIndex = 45;
		this.lblStep3Note.Text = "Connect WhatsApp first, then press Create groups.";
		this.lblStep3Note.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.label5.AutoSize = false;
		this.label5.Font = ToolStyle.BodyFont;
		this.label5.ForeColor = ToolStyle.Muted;
		this.label5.Location = new System.Drawing.Point(204, 44);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 36);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.label5.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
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
		this.btnInitWA.TabIndex = 11;
		this.btnInitWA.Text = "Click to connect";
		this.btnInitWA.UseVisualStyleBackColor = false;
		Theme.StyleSecondary(this.btnInitWA);
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.label7.AutoSize = false;
		this.label7.Font = ToolStyle.BodyFont;
		this.label7.ForeColor = ToolStyle.Muted;
		this.label7.Location = new System.Drawing.Point(204, 88);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 36);
		this.label7.TabIndex = 8;
		this.label7.Text = "Status";
		this.label7.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblRunStatus.AutoEllipsis = true;
		this.lblRunStatus.AutoSize = false;
		this.lblRunStatus.Font = ToolStyle.BoldFont;
		this.lblRunStatus.ForeColor = Theme.InkMuted;
		this.lblRunStatus.Location = new System.Drawing.Point(256, 88);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(106, 36);
		this.lblRunStatus.TabIndex = 9;
		this.lblRunStatus.Text = "Not Started";
		this.lblRunStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblPersentage.AutoSize = false;
		this.lblPersentage.Font = ToolStyle.BodyFont;
		this.lblPersentage.ForeColor = ToolStyle.Muted;
		this.lblPersentage.Location = new System.Drawing.Point(376, 96);
		this.lblPersentage.Name = "lblPersentage";
		this.lblPersentage.Size = new System.Drawing.Size(150, 22);
		this.lblPersentage.TabIndex = 13;
		this.lblPersentage.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnSTart.Location = new System.Drawing.Point(16, 88);
		this.btnSTart.Name = "btnSTart";
		this.btnSTart.Size = new System.Drawing.Size(170, 36);
		this.btnSTart.TabIndex = 12;
		this.btnSTart.Text = "Create groups";
		this.btnSTart.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.btnSTart);
		this.btnSTart.Click += new System.EventHandler(btnSTart_Click);
		this.materialCard5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard5.Controls.Add(this.gridStatus);
		this.materialCard5.Controls.Add(this.label8);
		this.materialCard5.Location = new System.Drawing.Point(362, 288);
		this.materialCard5.Name = "materialCard5";
		this.materialCard5.TabIndex = 23;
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
		this.gridStatus.Columns.AddRange(this.Column1, this.GroupName, this.Status);
		this.gridStatus.Font = ToolStyle.BodyFont;
		this.gridStatus.Location = new System.Drawing.Point(16, 42);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.Size = new System.Drawing.Size(590, 138);
		this.gridStatus.TabIndex = 13;
		ToolStyle.StyleGrid(this.gridStatus);
		this.Column1.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.None;
		this.Column1.HeaderText = "#";
		this.Column1.Name = "Column1";
		this.Column1.Width = 56;
		this.GroupName.FillWeight = 60F;
		this.GroupName.HeaderText = "Group name";
		this.GroupName.Name = "GroupName";
		this.GroupName.ReadOnly = true;
		this.Status.FillWeight = 40F;
		this.Status.HeaderText = "Status";
		this.Status.Name = "Status";
		this.Status.ReadOnly = true;
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(1000, 496);
		base.MinimumSize = new System.Drawing.Size(960, 560);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard5);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard4);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GroupGenerator";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Bulk Group Generator";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GroupGenerator_FormClosing);
		base.Load += new System.EventHandler(GroupGenerator_Load);
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		base.ResumeLayout(false);
	}
}
