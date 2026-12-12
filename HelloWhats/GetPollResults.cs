using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using Models;
using OpenQA.Selenium;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WASender;
using WaSender.Models;

namespace HelloWhats;

public class GetPollResults : MaterialForm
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

	private BackgroundWorker backgroundWorker1;

	private Progressbar pgbar;

	private int retryAttempt;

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

	private MaterialCard materialCard1;

	private ProgressBar progressBar1;

	private Label lblRunStatus;

	private Label label7;

	private Label label1;

	private WebBrowser webBrowser1;

	private MaterialButton materialButton2;

	private SaveFileDialog savesampleExceldialog;

	public GetPollResults(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		logger = new Logger("GteGroupMembers");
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

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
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
			}
			catch (Exception ex)
			{
				ChangeInitStatus(InitStatusEnum.Unable);
				timerInitChecker.Stop();
				logger.WriteLog(ex.Message);
				logger.WriteLog(ex.StackTrace);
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
				Thread.Sleep(1000);
			}
		}
	}

	private void _testClass_OnUpdateStatus(object sender, ProgressEventArgs e)
	{
		ChangeInitStatus(InitStatusEnum.Stopped);
	}

	private void checkQRScanDone()
	{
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
				else
				{
					Utils.LogError("GetPollResults", ex2);
					MessageBox.Show(Strings.IsRTL() ? "تعذر بدء المتصفح. يرجى إغلاق نوافذ المتصفح الأخرى والمحاولة مرة أخرى." : "The browser could not start. Please close other browser windows and try again.", Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
				}
			}
		}
		try
		{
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
			else
			{
				Utils.LogError("GetPollResults", ex3);
				MessageBox.Show(Strings.IsRTL() ? "تعذر فتح واتساب. يرجى المحاولة مرة أخرى." : "WhatsApp could not be opened. Please try again.");
			}
		}
	}

	private void GetPollResults_Load(object sender, EventArgs e)
	{
		initLanguages();
		webBrowser1.ScriptErrorsSuppressed = true;
	}

	private void initLanguages()
	{
		Text = Strings.GetPollResults;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourmobile;
		btnInitWA.Text = Strings.ClicktoInitiate;
		materialButton1.Text = Strings.StartGrabbing;
		label5.Text = Strings.Status;
		label7.Text = Strings.Status;
		label1.Text = Strings.Result;
		materialButton2.Text = Strings.Export;
		lblInitStatus.Text = Strings.NotInitialised;
		lblRunStatus.Text = Strings.NotInitialised;
		if (RightToLeft == System.Windows.Forms.RightToLeft.Yes)
		{
			btnInitWA.ImageAlign = ContentAlignment.MiddleRight;
			materialButton1.ImageAlign = ContentAlignment.MiddleRight;
			materialButton2.ImageAlign = ContentAlignment.MiddleRight;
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

	private async void materialButton1_Click(object sender, EventArgs e)
	{
		webBrowser1.DocumentText = "";
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			logger.WriteLog("!InitStatusEnum.Initialised");
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
			return;
		}
		if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
			try
			{
				await BackgroundProcessLogicMethod();
				stopProgressbar();
				ChangeCampStatus(CampaignStatusEnum.Finish);
				materialButton2.Enabled = true;
				return;
			}
			catch (Exception)
			{
				ChangeCampStatus(CampaignStatusEnum.NoPollFound);
				stopProgressbar();
				materialButton2.Enabled = true;
				return;
			}
		}
		Utils.showAlert(Strings.Processisalreadyrunning, Alert.enmType.Info);
	}

	private async Task<bool> BackgroundProcessLogicMethod()
	{
		List<PollReportModel> pollReportModelList = new List<PollReportModel>();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			await Task.Delay(500);
			pollReportModelList = WAPIHelper.GetPollResults(driver);
		}
		else if (generalSettingsModel.browserType == 2)
		{
			new WebView2();
			WebView2 activeWebView = Utils.GetActiveWebView(browser);
			WebView2 wv = activeWebView;
			if (!(await WPPHelper.isWPPinjected(wv)))
			{
				await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
				Thread.Sleep(1000);
			}
			try
			{
				pollReportModelList = await WPPHelper.GetPollResults(wv);
			}
			catch (Exception ex)
			{
				Utils.LogError("GetPollResults", ex);
				MessageBox.Show(Strings.IsRTL() ? "تعذرت قراءة نتائج الاستطلاع. يرجى المحاولة مرة أخرى." : "The poll results could not be read. Please try again.", Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}
		string text = "";
		text += (Strings.IsRTL() ? "<table dir='rtl' style='width:100%;border:1px solid black;text-align:right;' border='1' >" : "<table style='width:100%;border:1px solid black;' border='1' >");
		text += "  <thead>";
		text += "      <tr>";
		text += "          <th style='border:1px solid black;'>";
		text = text + "          " + Strings.PollName;
		text += "          </th>";
		text += "          <th style='border:1px solid black;'>";
		text = text + "          " + Strings.PollOptions;
		text += "          </th>";
		text += "          <th style='border:1px solid black;'>";
		text = text + "          " + Strings.NonReactedNumbers;
		text += "          </th>";
		text += "      </tr>";
		text += "  </thead>";
		text += "  <tbody>";
		foreach (PollReportModel item in pollReportModelList)
		{
			text += "      <tr>";
			text += "          <td style='border:1px solid black;'>";
			text = text + "      " + item.PollName;
			text += "          </td>";
			text += "          <td style='border:1px solid black;'>";
			text += "<table border='1' style='width:100%;border:1px solid black;'>";
			text += "  <thead>";
			text += "      <tr>";
			text += "          <th style='border:1px solid black;'>";
			text = text + "          " + Strings.Option;
			text += "          </th>";
			text += "          <th style='border:1px solid black;'>";
			text = text + "          " + Strings.VotedNumbers;
			text += "          </th>";
			text += "      </tr>";
			text += "  </thead>";
			text += "  <tbody>";
			foreach (PollOptionsReturnModel option in item.options)
			{
				text += "      <tr>";
				text += "          <td style='width:50%;border:1px solid black;'>";
				text = text + "      " + option.name + "<br>";
				text += "          </td>";
				text += "          <td style='border:1px solid black;'>";
				foreach (SelectedVotesReturlModel selectedVotes in option.selectedVotesList)
				{
					text = text + "      " + selectedVotes.sender.Replace("@c.us", "") + "<br>";
				}
				text += "          </td>";
				text += "      </tr>";
			}
			text += "  </tbody>";
			text += "</table>";
			text += "          </td>";
			text += "      <td>";
			foreach (SelectedVotesReturnModel unreacted in item.unreactedList)
			{
				text = text + unreacted.chatId.Replace("@c.us", "") + "<br>";
			}
			text += "      </td>";
			text += "      </tr>";
		}
		text += "      ";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text += "  <tbody>";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text += "</table>";
		webBrowser1.DocumentText = text;
		return true;
	}

	private int BackgroundProcessLogicMethod(BackgroundWorker bw)
	{
		List<PollReportModel> list = new List<PollReportModel>();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			Thread.Sleep(500);
			list = WAPIHelper.GetPollResults(driver);
		}
		else if (generalSettingsModel.browserType == 2)
		{
			WebView2 wv = new WebView2();
			browser.Invoke((MethodInvoker)delegate
			{
				wv = (wv = Utils.GetActiveWebView(browser));
			});
			if (!WPPHelper.isWPPinjected(wv).Result)
			{
				ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
				Thread.Sleep(1000);
			}
			try
			{
				list = WPPHelper.GetPollResults(wv).Result;
			}
			catch (Exception ex)
			{
				Utils.LogError("GetPollResults", ex);
				MessageBox.Show(Strings.IsRTL() ? "تعذرت قراءة نتائج الاستطلاع. يرجى المحاولة مرة أخرى." : "The poll results could not be read. Please try again.", Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}
		string text = "";
		text += "<table style='width:100%;border:1px solid black;' border='1' >";
		text += "  <thead>";
		text += "      <tr>";
		text += "          <th style='border:1px solid black;'>";
		text = text + "          " + Strings.PollName;
		text += "          </th>";
		text += "          <th style='border:1px solid black;'>";
		text = text + "          " + Strings.PollOptions;
		text += "          </th>";
		text += "          <th style='border:1px solid black;'>";
		text = text + "          " + Strings.NonReactedNumbers;
		text += "          </th>";
		text += "      </tr>";
		text += "  </thead>";
		text += "  <tbody>";
		foreach (PollReportModel item in list)
		{
			text += "      <tr>";
			text += "          <td style='border:1px solid black;'>";
			text = text + "      " + item.PollName;
			text += "          </td>";
			text += "          <td style='border:1px solid black;'>";
			text += "<table border='1' style='width:100%;border:1px solid black;'>";
			text += "  <thead>";
			text += "      <tr>";
			text += "          <th style='border:1px solid black;'>";
			text = text + "          " + Strings.Option;
			text += "          </th>";
			text += "          <th style='border:1px solid black;'>";
			text = text + "          " + Strings.VotedNumbers;
			text += "          </th>";
			text += "      </tr>";
			text += "  </thead>";
			text += "  <tbody>";
			foreach (PollOptionsReturnModel option in item.options)
			{
				text += "      <tr>";
				text += "          <td style='width:50%;border:1px solid black;'>";
				text = text + "      " + option.name + "<br>";
				text += "          </td>";
				text += "          <td style='border:1px solid black;'>";
				foreach (SelectedVotesReturlModel selectedVotes in option.selectedVotesList)
				{
					text = text + "      " + selectedVotes.sender.Replace("@c.us", "") + "<br>";
				}
				text += "          </td>";
				text += "      </tr>";
			}
			text += "  </tbody>";
			text += "</table>";
			text += "          </td>";
			text += "      <td>";
			foreach (SelectedVotesReturnModel unreacted in item.unreactedList)
			{
				text = text + unreacted.chatId.Replace("@c.us", "") + "<br>";
			}
			text += "      </td>";
			text += "      </tr>";
		}
		text += "      ";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text += "  <tbody>";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text = text ?? "";
		text += "</table>";
		webBrowser1.DocumentText = text;
		return 1;
	}

	private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
	{
		BackgroundWorker bw = sender as BackgroundWorker;
		e.Result = BackgroundProcessLogicMethod(bw);
	}

	private void backgroundWorker1_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		stopProgressbar();
		ChangeCampStatus(CampaignStatusEnum.Finish);
		materialButton2.Enabled = true;
	}

	private void startProgressBar()
	{
		progressBar1.Visible = true;
		progressBar1.Style = ProgressBarStyle.Marquee;
		progressBar1.MarqueeAnimationSpeed = 30;
	}

	private void stopProgressbar()
	{
		progressBar1.Visible = false;
		progressBar1.Style = ProgressBarStyle.Blocks;
		progressBar1.MarqueeAnimationSpeed = 0;
	}

	private void GetPollResults_FormClosed(object sender, FormClosedEventArgs e)
	{
		try
		{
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
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "PollResult_" + Guid.NewGuid().ToString() + ".html");
		string documentText = webBrowser1.DocumentText;
		using (FileStream stream = new FileStream(text, FileMode.Create))
		{
			using StreamWriter streamWriter = new StreamWriter(stream, Encoding.UTF8);
			streamWriter.WriteLine(documentText);
		}
		savesampleExceldialog.FileName = "PollResult.html";
		savesampleExceldialog.Filter = "Excel Files (*.html)|*.html";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text, savesampleExceldialog.FileName.EndsWith(".html") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".html"), overwrite: true);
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
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.webBrowser1 = new System.Windows.Forms.WebBrowser();
		this.label1 = new System.Windows.Forms.Label();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard1.SuspendLayout();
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
		this.materialCard2.Location = new System.Drawing.Point(17, 16);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(1024, 115);
		this.materialCard2.TabIndex = 9;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(894, 41);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(831, 41);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.pictureBox1.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(21, 18);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(78, 78);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 3;
		this.pictureBox1.TabStop = false;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(148, 17);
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
		this.btnInitWA.Location = new System.Drawing.Point(148, 52);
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
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(17, 142);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard3.Size = new System.Drawing.Size(1024, 109);
		this.materialCard3.TabIndex = 10;
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(894, 39);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 14;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(831, 39);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 13;
		this.label7.Text = "Status";
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_software_installer_24px;
		this.materialButton1.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(148, 35);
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
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.webBrowser1);
		this.materialCard1.Controls.Add(this.label1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 262);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(1024, 443);
		this.materialCard1.MinimumSize = new System.Drawing.Size(1024, 300);
		this.materialCard1.TabIndex = 11;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.Enabled = false;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton2.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(754, 396);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(247, 36);
		this.materialButton2.TabIndex = 6;
		this.materialButton2.Text = "Export";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.webBrowser1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser1.Location = new System.Drawing.Point(17, 38);
		this.webBrowser1.MinimumSize = new System.Drawing.Size(20, 20);
		this.webBrowser1.Name = "webBrowser1";
		this.webBrowser1.Size = new System.Drawing.Size(990, 353);
		this.webBrowser1.TabIndex = 1;
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(21, 12);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(48, 17);
		this.label1.TabIndex = 0;
		this.label1.Text = "Result";
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.Location = new System.Drawing.Point(17, 8);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1019, 11);
		this.progressBar1.TabIndex = 12;
		this.progressBar1.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1058, 815);
		base.AutoScroll = true;
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Name = "GetPollResults";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GetPollResults";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(GetPollResults_FormClosed);
		base.Load += new System.EventHandler(GetPollResults_Load);
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		base.ResumeLayout(false);
	}
}