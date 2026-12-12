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
using HelloWhats.UI;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class GetGroupMember : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private CampaignStatusEnum campaignStatusEnum;

	private WaSenderForm waSenderForm;

	private Logger logger;

	private List<WAPI_GroupModel> wAPI_GroupModel;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private int retryAttempt;

	private List<string> chatNames;

	private string DownloaType = "";

	private IContainer components;

	private Panel materialCard2;

	private Label lblStep1Title;

	private Label materialLabel2;

	private Label lblInitStatus;

	private Label label5;

	private Button btnInitWA;

	private Panel materialCard3;

	private Label lblStep2Title;

	private Label materialLabel1;

	private Button materialButton1;

	private Button materialButton2;

	private Label lblFootNote;

	private SaveFileDialog savesampleExceldialog;

	public GetGroupMember(WaSenderForm _waSenderForm)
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

	private void _testClass_OnUpdateStatus(object sender, ProgressEventArgs e)
	{
		ChangeInitStatus(InitStatusEnum.Stopped);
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

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
		ToolStatus.StyleConnection(lblInitStatus, _initStatus);
	}

	private void init()
	{
		ChangeInitStatus(InitStatusEnum.NotInitialised);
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
				Debug.WriteLine("Retry attempt ." + retryAttempt);
				Thread.Sleep(1000);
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

	private void GetGroupMember_Load(object sender, EventArgs e)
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
		Text = Strings.GetGroupMember;
		btnInitWA.Text = Strings.ClicktoInitiate;
		label5.Text = Strings.Status;
	}

	public async Task<List<WAPI_GroupModel>> getGroups()
	{
		List<WAPI_GroupModel> result = new List<WAPI_GroupModel>();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
			await WAPIHelper.isListReady(driver);
			pgbar.materialLabel1.Text = Strings.fetchingdata;
			return await WAPIHelper.getMyGroups(driver);
		}
		if (generalSettingsModel.browserType == 2)
		{
			WebView2 wv = Utils.GetActiveWebView(browser);
			if (!(await WPPHelper.isWPPinjected(wv)))
			{
				await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
				await Task.Delay(500);
			}
			pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
			await WPPHelper.isListReady(wv);
			pgbar.materialLabel1.Text = Strings.fetchingdata;
			return await WPPHelper.getMyGroups(wv);
		}
		return result;
	}

	private async void materialButton1_Click(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			logger.WriteLog("!InitStatusEnum.Initialised");
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
			DownloaType = "Group";
			if (generalSettingsModel.browserType == 1)
			{
				pgbar = new Progressbar();
				pgbar.Show();
				wAPI_GroupModel = await getGroups();
				ChooseGroup chooseGroup = new ChooseGroup(this, wAPI_GroupModel, _MultiSelect: true);
				pgbar.Hide();
				chooseGroup.Show();
			}
			else if (generalSettingsModel.browserType == 2)
			{
				pgbar = new Progressbar();
				pgbar.Show();
				try
				{
					wAPI_GroupModel = await getGroups();
					ChooseGroup chooseGroup2 = new ChooseGroup(this, wAPI_GroupModel, _MultiSelect: true);
					pgbar.Hide();
					chooseGroup2.Show();
				}
				catch (Exception)
				{
					pgbar.Hide();
				}
			}
		}
		else
		{
			Utils.showAlert(Strings.Processisalreadyrunning, Alert.enmType.Info);
		}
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
			try
			{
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
				Utils.LogError("GetGroupMember", ex3);
				MessageBox.Show(Strings.IsRTL() ? "تعذر فتح واتساب. يرجى المحاولة مرة أخرى." : "WhatsApp could not be opened. Please try again.");
			}
		}
	}

	private void GetGroupMember_FormClosed(object sender, FormClosedEventArgs e)
	{
		logger.Complete();
		waSenderForm.formReturn(success: true);
	}

	private string NormalizeMemberNumberForExport(string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return number;
		}
		number = number.Trim();
		int num = number.IndexOf('@');
		if (num >= 0)
		{
			if (!number.EndsWith("@c.us", StringComparison.OrdinalIgnoreCase))
			{
				if (number.EndsWith("@uid", StringComparison.OrdinalIgnoreCase))
				{
					return number.Replace("@uid", "@lid");
				}
				return number;
			}
			number = number.Substring(0, num);
		}
		string text = new string(number.Where(char.IsDigit).ToArray());
		if (text.Length >= 14)
		{
			return text + "@lid";
		}
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return number;
	}

	internal async void ReturnBack(List<WAPI_GroupModel> p)
	{
		List<GroupMembersModel> members = new List<GroupMembersModel>();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				ProjectCommon.injectWapi(driver);
			}
			foreach (WAPI_GroupModel item in p)
			{
				members.AddRange(WAPIHelper.GetGroupMembers(item, driver));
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
			foreach (WAPI_GroupModel item2 in p)
			{
				try
				{
					List<GroupMembersModel> list = members;
					list.AddRange(await WPPHelper.GetGroupMembers(item2, wv));
				}
				catch (Exception)
				{
				}
			}
		}
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "Multiple_" + DownloaType + "_Members" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("MemberListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.Number;
			excelWorksheet.Cells[1, 2].Value = Strings.CountryShortCode;
			for (int i = 0; i < members.Count(); i++)
			{
				excelWorksheet.Cells[i + 2, 1].Value = NormalizeMemberNumberForExport(members[i].number);
				excelWorksheet.Cells[i + 2, 2].Value = members[i].CountryShortCode;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "Multiple_" + DownloaType + "_Members.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			try
			{
				File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
				Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
			}
			catch (Exception ex2)
			{
				Utils.LogError("GetGroupMember", ex2);
				MessageBox.Show(Strings.IsRTL() ? "تعذر حفظ الملف. اختر موقعًا آخر وحاول مرة أخرى." : "The file could not be saved. Choose another location and try again.", Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}
	}

	private async void materialButton2_Click(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			logger.WriteLog("!InitStatusEnum.Initialised");
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
			pgbar = new Progressbar();
			pgbar.Show();
			DownloaType = "Community";
			if (generalSettingsModel.browserType == 1)
			{
				if (Config.SendingType == 1)
				{
					if (!WAPIHelper.IsWAPIInjected(driver))
					{
						ProjectCommon.injectWapi(driver);
					}
					pgbar.materialLabel1.Text = Strings.WaitingforyourWhatsappAccountReadiness;
					await WAPIHelper.isListReady(driver);
					try
					{
						wAPI_GroupModel = WAPIHelper.getMyCommunities(driver);
						ChooseGroup chooseGroup = new ChooseGroup(this, wAPI_GroupModel, _MultiSelect: true, _searchCommunity: true);
						chooseGroup.Show();
					}
					catch (Exception)
					{
					}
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
				try
				{
					await WPPHelper.isListReady(wv);
					wAPI_GroupModel = await WPPHelper.getMyCommunities(wv);
					ChooseGroup chooseGroup2 = new ChooseGroup(this, wAPI_GroupModel, _MultiSelect: true, _searchCommunity: true);
					chooseGroup2.Show();
				}
				catch (Exception)
				{
				}
			}
			pgbar.Hide();
		}
		else
		{
			Utils.showAlert(Strings.Processisalreadyrunning, Alert.enmType.Info);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GetGroupMember));
		this.materialCard2 = Theme.CreateCard(768, 92);
		this.lblStep1Title = new System.Windows.Forms.Label();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.btnInitWA = new System.Windows.Forms.Button();
		this.materialCard3 = Theme.CreateCard(768, 92);
		this.lblStep2Title = new System.Windows.Forms.Label();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.materialButton1 = new System.Windows.Forms.Button();
		this.materialButton2 = new System.Windows.Forms.Button();
		this.lblFootNote = new System.Windows.Forms.Label();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		base.SuspendLayout();
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.Controls.Add(this.lblStep1Title);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Location = new System.Drawing.Point(16, 80);
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.TabIndex = 8;
		this.lblStep1Title.AutoSize = false;
		this.lblStep1Title.Font = ToolStyle.TitleFont;
		this.lblStep1Title.ForeColor = ToolStyle.Navy;
		this.lblStep1Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep1Title.Name = "lblStep1Title";
		this.lblStep1Title.Size = new System.Drawing.Size(170, 22);
		this.lblStep1Title.TabIndex = 9;
		this.lblStep1Title.Text = "1  Connect WhatsApp";
		this.lblStep1Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialLabel2.AutoSize = false;
		this.materialLabel2.Font = ToolStyle.BodyFont;
		this.materialLabel2.ForeColor = ToolStyle.Muted;
		this.materialLabel2.Location = new System.Drawing.Point(194, 12);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(518, 22);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "Open WhatsApp on your phone, go to Linked devices and scan the QR code";
		this.materialLabel2.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.label5.AutoSize = false;
		this.label5.Font = ToolStyle.BodyFont;
		this.label5.ForeColor = ToolStyle.Muted;
		this.label5.Location = new System.Drawing.Point(206, 44);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 36);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.label5.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblInitStatus.AutoEllipsis = true;
		this.lblInitStatus.AutoSize = false;
		this.lblInitStatus.Font = ToolStyle.BoldFont;
		this.lblInitStatus.ForeColor = Theme.InkMuted;
		this.lblInitStatus.Location = new System.Drawing.Point(258, 44);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(114, 36);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not connected";
		this.lblInitStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(16, 44);
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.Size = new System.Drawing.Size(170, 36);
		this.btnInitWA.TabIndex = 0;
		this.btnInitWA.Text = "Click to connect";
		this.btnInitWA.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.btnInitWA);
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.Controls.Add(this.lblStep2Title);
		this.materialCard3.Controls.Add(this.materialLabel1);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Location = new System.Drawing.Point(16, 188);
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.TabIndex = 9;
		this.lblStep2Title.AutoSize = false;
		this.lblStep2Title.Font = ToolStyle.TitleFont;
		this.lblStep2Title.ForeColor = ToolStyle.Navy;
		this.lblStep2Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep2Title.Name = "lblStep2Title";
		this.lblStep2Title.Size = new System.Drawing.Size(170, 22);
		this.lblStep2Title.TabIndex = 10;
		this.lblStep2Title.Text = "2  Get members";
		this.lblStep2Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialLabel1.AutoSize = false;
		this.materialLabel1.Font = ToolStyle.BodyFont;
		this.materialLabel1.ForeColor = ToolStyle.Muted;
		this.materialLabel1.Location = new System.Drawing.Point(194, 12);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(518, 22);
		this.materialLabel1.TabIndex = 12;
		this.materialLabel1.Text = "Open a group chat in WhatsApp Web, then press the button below";
		this.materialLabel1.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(16, 44);
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.Size = new System.Drawing.Size(200, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Get group members";
		this.materialButton1.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.materialButton1);
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialButton2.Location = new System.Drawing.Point(228, 44);
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.Size = new System.Drawing.Size(220, 36);
		this.materialButton2.TabIndex = 2;
		this.materialButton2.Text = "Get community members";
		this.materialButton2.UseVisualStyleBackColor = false;
		Theme.StyleSecondary(this.materialButton2);
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.lblFootNote.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right | System.Windows.Forms.AnchorStyles.Bottom;
		this.lblFootNote.AutoSize = false;
		this.lblFootNote.Font = ToolStyle.BodyFont;
		this.lblFootNote.ForeColor = ToolStyle.Muted;
		this.lblFootNote.Location = new System.Drawing.Point(16, 512);
		this.lblFootNote.Name = "lblFootNote";
		this.lblFootNote.Size = new System.Drawing.Size(768, 22);
		this.lblFootNote.TabIndex = 14;
		this.lblFootNote.Text = "The members are saved to an Excel file. You choose where to save it.";
		this.lblFootNote.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(800, 560);
		base.MinimumSize = new System.Drawing.Size(760, 560);
		base.Controls.Add(this.lblFootNote);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "GetGroupMember";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GetGroupMember";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(GetGroupMember_FormClosed);
		base.Load += new System.EventHandler(GetGroupMember_Load);
		base.ResumeLayout(false);
	}
}
