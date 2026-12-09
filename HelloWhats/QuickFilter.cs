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
using HelloWhats.Models;
using WASender.Models;
using WASender.enums;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class QuickFilter : MyMaterialPopOp
{
	private CampaignStatusEnum campaignStatusEnum;

	private WASenderSingleTransModel wASenderSingleTransModel;

	private WASenderSingleTransModel wASenderSingleTransModelOriginal;

	private WaSenderBrowser browser;

	private RunSingle runSingle;

	private GeneralSettingsModel generalSettingsModel;

	private TestClass _testClass;

	private IWebDriver driver;

	private System.Windows.Forms.Timer timerInitChecker;

	private BackgroundWorker worker;

	private bool isStop;

	private int retryAttempt;

	private IContainer components;

	private MaterialCard materialCard1;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn Column2;

	private Label lblRunStatus;

	private Label label7;

	private ProgressBar progressBar1;

	private Label lblPersentage;

	private LinkLabel linkLabel1;

	public QuickFilter(WASenderSingleTransModel _WASenderSingleTransModel, RunSingle _runSingle)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		wASenderSingleTransModel = _WASenderSingleTransModel;
		wASenderSingleTransModelOriginal = _WASenderSingleTransModel;
		runSingle = _runSingle;
		generalSettingsModel = Config.GetSettings();
		stopProgressbar();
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
		preparGoodNumbers();
	}

	private void preparGoodNumbers()
	{
		foreach (ContactModel contact in wASenderSingleTransModel.contactList)
		{
			if (!contact.number.Contains("@uid"))
			{
				contact.number = contact.number.SanitizeNumber();
			}
		}
	}

	private void _testClass_OnUpdateStatus(object sender, ProgressEventArgs e)
	{
		ChangeCampStatus(CampaignStatusEnum.Stopped);
		stopProgressbar();
	}

	public void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private void initWABrowser()
	{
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
		timerInitChecker = new System.Windows.Forms.Timer();
		timerInitChecker.Interval = 1000;
		timerInitChecker.Tick += timerInitChecker_Tick;
		timerInitChecker.Start();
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
					ChangeCampStatus(CampaignStatusEnum.NotStarted);
					timerInitChecker.Stop();
					Activate();
					startFiltaring();
				}
				return;
			}
			catch (Exception)
			{
				ChangeCampStatus(CampaignStatusEnum.Error);
				timerInitChecker.Stop();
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
				timerInitChecker.Stop();
				ChangeCampStatus(CampaignStatusEnum.NotStarted);
				Activate();
				startFiltaring();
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
				Thread.Sleep(1000);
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

	public async void startFiltaring()
	{
		ChangeCampStatus(CampaignStatusEnum.Running);
		startProgressBar();
		try
		{
			await startChecking();
			ChangeCampStatus(CampaignStatusEnum.Finish);
			stopProgressbar();
			if (!isStop)
			{
				SaveAndReturn();
			}
		}
		catch (Exception)
		{
		}
	}

	private void initWA()
	{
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
				Utils.SetDriver();
				driver = Utils.Driver;
			}
			checkQRScanDone();
		}
		catch (Exception ex2)
		{
			if (ex2.Message.Contains("session not created"))
			{
				DialogResult dialogResult = MessageBox.Show("Your Chrome Driver and Google Chrome Version Is not same, Click 'Yes botton' to Update it from Settings", "Error ", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Hand);
				if (dialogResult == DialogResult.Yes)
				{
					Hide();
					GeneralSettings generalSettings = new GeneralSettings();
					generalSettings.ShowDialog();
				}
			}
			else if (ex2.Message.Contains("invalid argument: user data directory is already in use"))
			{
				_Config.KillChromeDriverProcess();
				MaterialSnackBar materialSnackBar = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
				materialSnackBar.Show(this);
			}
		}
	}

	private void QuickFilter_Load(object sender, EventArgs e)
	{
		initLanguages();
	}

	private async Task<bool> startChecking()
	{
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			try
			{
				WAPIHelper.IsWAPIInjected(driver);
			}
			catch (Exception)
			{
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
				wv = Utils.GetActiveWebView(browser);
				if (!(await WPPHelper.isWPPinjected(wv)))
				{
					await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
					await Task.Delay(1000);
				}
			}
			catch (Exception)
			{
			}
		}
		try
		{
			foreach (ContactModel contact in wASenderSingleTransModel.contactList)
			{
				if (!contact.number.Contains("@uid"))
				{
					contact.number = Utils.sanitizeNumber(contact.number);
					continue;
				}
				contact.sendStatusModel.isDone = true;
				contact.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
				contact.isBusiness = false;
			}
			List<IEnumerable<ContactModel>> list = wASenderSingleTransModel.contactList.Where((ContactModel x) => !x.number.Contains("@uid")).Chunk(Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessages)).ToList();
			foreach (IEnumerable<ContactModel> item in list)
			{
				if (isStop)
				{
					break;
				}
				List<ContactModel> lisr = item.ToList();
				List<NumberFilterFReturnModel> list2 = new List<NumberFilterFReturnModel>();
				if (generalSettingsModel.browserType == 1)
				{
					list2 = await WAPIHelper.validateNumber3(driver, lisr, Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesFrom), Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesTo));
				}
				else if (generalSettingsModel.browserType == 2)
				{
					list2 = await WPPHelper.validateNumber_ThreeSync(lisr, Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesFrom), Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesTo), wv);
				}
				for (int num = 0; num < list2.Count && num < lisr.Count; num++)
				{
					NumberFilterFReturnModel numberFilterFReturnModel = list2[num];
					ContactModel contactModel = lisr[num];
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
				int num2 = wASenderSingleTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.isDone).Count();
				int num3 = wASenderSingleTransModel.contactList.Count();
				int num4 = (int)Math.Round((double)(100 * num2) / (double)num3);
				updateGrid();
				lblPersentage.Text = num4 + "% " + Strings.Completed;
				if (num3 < num2)
				{
					try
					{
						int random = Utils.getRandom(Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesFrom), Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesTo));
						await Task.Delay(TimeSpan.FromSeconds(random));
					}
					catch (Exception)
					{
					}
				}
				else
				{
					await Task.Delay(TimeSpan.FromSeconds(2.0));
				}
			}
		}
		catch (Exception)
		{
			throw;
		}
		return true;
	}

	private void updateGrid()
	{
		int num = 1;
		try
		{
			foreach (ContactModel contact in wASenderSingleTransModel.contactList)
			{
				if (contact.sendStatusModel.isDone && !contact.logged)
				{
					int count = dataGridView1.Rows.Count;
					dataGridView1.Rows.Add();
					dataGridView1.Rows[count].Cells[0].Value = contact.number;
					dataGridView1.Rows[count].Cells[1].Value = contact.sendStatusModel.sendStatusEnum;
					dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
					contact.logged = true;
					num++;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void initLanguages()
	{
		Text = Strings.QuickFilter;
		dataGridView1.Columns[0].HeaderText = Strings.Number;
		dataGridView1.Columns[1].HeaderText = Strings.Status;
		label7.Text = Strings.Status;
		lblRunStatus.Text = Strings.NotInitialised;
		linkLabel1.Text = Strings.SkipFiltaringandsendMessagewithoutcheckingnumber;
	}

	private void QuickFilter_FormClosing(object sender, FormClosingEventArgs e)
	{
		try
		{
			worker.CancelAsync();
			worker.Dispose();
		}
		catch (Exception)
		{
		}
	}

	private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
	{
		isStop = true;
		wASenderSingleTransModel = wASenderSingleTransModelOriginal;
		dataGridView1.Rows.Clear();
		lblPersentage.Text = "";
		foreach (ContactModel contact in wASenderSingleTransModel.contactList)
		{
			contact.sendStatusModel.sendStatusEnum = SendStatusEnum.NotStarted;
		}
		stopProgressbar();
		ChangeCampStatus(CampaignStatusEnum.Stopped);
		SaveAndReturn(isSkiped: true);
	}

	private void SaveAndReturn(bool isSkiped = false)
	{
		foreach (ContactModel contact in wASenderSingleTransModel.contactList)
		{
			contact.logged = false;
			contact.sendStatusModel.isDone = false;
		}
		runSingle.returnFromQuickFilter(wASenderSingleTransModel, isSkiped);
		Close();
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
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.linkLabel1 = new System.Windows.Forms.LinkLabel();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(19, 158);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(514, 568);
		this.materialCard1.TabIndex = 0;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.Column2);
		this.dataGridView1.Location = new System.Drawing.Point(17, 17);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(480, 534);
		this.dataGridView1.TabIndex = 0;
		this.Column1.HeaderText = "Number";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.Column2.HeaderText = "Status";
		this.Column2.Name = "Column2";
		this.Column2.ReadOnly = true;
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(426, 122);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 13;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(345, 122);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 12;
		this.label7.Text = "Status";
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(7, 85);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(540, 10);
		this.progressBar1.TabIndex = 20;
		this.progressBar1.Visible = false;
		this.lblPersentage.AutoSize = true;
		this.lblPersentage.Location = new System.Drawing.Point(16, 122);
		this.lblPersentage.Name = "lblPersentage";
		this.lblPersentage.Size = new System.Drawing.Size(0, 17);
		this.lblPersentage.TabIndex = 21;
		this.linkLabel1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.linkLabel1.AutoSize = true;
		this.linkLabel1.Location = new System.Drawing.Point(19, 744);
		this.linkLabel1.Name = "linkLabel1";
		this.linkLabel1.Size = new System.Drawing.Size(373, 17);
		this.linkLabel1.TabIndex = 22;
		this.linkLabel1.TabStop = true;
		this.linkLabel1.Text = "Skip Filtaring and send Message without checking number";
		this.linkLabel1.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(linkLabel1_LinkClicked);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(550, 782);
		base.Controls.Add(this.linkLabel1);
		base.Controls.Add(this.lblPersentage);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.lblRunStatus);
		base.Controls.Add(this.label7);
		base.Controls.Add(this.materialCard1);
		base.Name = "QuickFilter";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "QuickFilter";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(QuickFilter_FormClosing);
		base.Load += new System.EventHandler(QuickFilter_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
