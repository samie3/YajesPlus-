#define DEBUG
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json;
using OpenQA.Selenium;
using YajesPlus.Alerts;
using YajesPlus.Models;
using WASender.Models;
using YajesPlus.Properties;
using YajesPlus.UI;
using WASender.enums;
using WASender;

namespace YajesPlus;

public partial class RunGroup : MaterialForm, ICampaignRunEngine
{
	private WASenderGroupTransModel wASenderGroupTransModel;

	private YajesForm waSenderForm;

	private InitStatusEnum initStatusEnum;

	private CampaignStatusEnum campaignStatusEnum;

	private IWebDriver driver;

	private System.Windows.Forms.Timer timerInitChecker;

	private System.Windows.Forms.Timer timerRunner;

	private BackgroundWorker worker;

	private bool IsStopped = true;

	/// <summary>1.0.23: Pause / Stop act at once, also during the waits (RunControl).</summary>
	private readonly RunControl control = new RunControl();

	private bool IsPaused
	{
		get => control.IsPaused;
		set
		{
			if (value)
			{
				control.Pause();
			}
			else
			{
				control.Resume();
			}
		}
	}

	private bool dailyLimitStop;

	private Logger logger;

	private GeneralSettingsModel generalSettingsModel;

	private YajesBrowser browser;

	private StatusNotifier _statusNotifier;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private SchedulesModel schedulesModel;

	private bool forceScheduleRun;

	private int retryAttempt;

	private IContainer components = null;

	private MaterialButton btnInitWA;

	private PictureBox pictureBox3;

	private Label label8;

	private MaterialCard materialCard4;

	private PictureBox pictureBox1;

	private MaterialCard materialCard3;

	private Label lblPersentage;

	private MaterialButton btnSTart;

	private Label lblRunStatus;

	private Label label7;

	private PictureBox pictureBox2;

	private Label materialLabel2;

	private Label lblInitStatus;

	private Label label1;

	private Label label4;

	private Label label3;

	private Label label2;

	private MaterialCard materialCard1;

	private Label label5;

	private MaterialCard materialCard2;

	private DataGridView gridStatus;

	private DataGridViewTextBoxColumn ChatName;

	private DataGridViewTextBoxColumn Status;

	private ProgressBar progressBar1;

	private MaterialButton materialButton2;

	private MaterialButton materialButton1;

	public RunGroup(WASenderGroupTransModel _wASenderGroupTransModel, YajesForm _waSenderForm, SchedulesModel _schedulesModel = null, bool _forceScheduleRun = false)
	{
		logger = new Logger("RunGroup");
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		wASenderGroupTransModel = _wASenderGroupTransModel;
		Text = _wASenderGroupTransModel.CampaignName;
		forceScheduleRun = _forceScheduleRun;
		if (_schedulesModel == null)
		{
			generalSettingsModel = Config.GetSettings();
		}
		else
		{
			generalSettingsModel = _wASenderGroupTransModel.generalSettingsModel;
		}
		schedulesModel = _schedulesModel;
		if (Utils.Driver != null && generalSettingsModel.browserType == 1)
		{
			Utils.SetDriver();
			driver = Utils.Driver;
			initWA();
		}
		if (WhatsAppSession.Find() != null)
		{
			// The WhatsApp window that is already open (and usually connected) sends to the groups.
			browser = Utils.waSenderBrowser;
			initWABrowser();
		}
		_statusNotifier = Utils.statusNotifier;
		_statusNotifier.OnUpdateStatus += OnStatusUpdate;
	}

	private void initWABrowser()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
		retryAttempt = 0;
		waSenderForm?.EnsureAccountsRegistry();
		if (WhatsAppSession.Find() != null)
		{
			browser = Utils.waSenderBrowser;
		}
		else if (schedulesModel == null)
		{
			browser = new YajesBrowser();
			Utils.waSenderBrowser = browser;
			if (runBrowserPresenter != null)
			{
				runBrowserPresenter(browser);
			}
			else
			{
				browser.Show();
			}
		}
		else
		{
			browser = new YajesBrowser(wASenderGroupTransModel.sessionId);
			Utils.waSenderBrowser = browser;
			if (runBrowserPresenter != null)
			{
				runBrowserPresenter(browser);
			}
			else
			{
				browser.Show();
			}
		}
		checkQRScanDoneBrowser();
	}

	/// <summary>1.0.23: the WhatsApp view group messages go out from. With the account registry: the scheduled
	/// campaign's account (when it has one) or the primary account, never "whichever tab is selected". Group campaigns
	/// send from one account: each account is a member of different groups, and the group path still uses the vendor
	/// scripts (see HANDOFF 1.0.23).</summary>
	private Microsoft.Web.WebView2.WinForms.WebView2 GroupView()
	{
		if (WhatsAppAccounts.IsContainer(browser))
		{
			string id = string.IsNullOrEmpty(wASenderGroupTransModel?.sessionId) ? "" : WhatsAppAccounts.IdForSession(wASenderGroupTransModel.sessionId);
			if (id.Length == 0)
			{
				id = WhatsAppAccounts.DefaultId();
			}
			if (WhatsAppAccounts.StateOf(id) != null && !WhatsAppAccounts.StateOf(id).Started)
			{
				WhatsAppAccounts.Connect(id);
			}
			return WhatsAppAccounts.ViewFor(id);
		}
		return Utils.GetActiveWebView(browser);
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

	private void OnStatusUpdate(object sender, ProgressEventArgs e)
	{
		ChangeInitStatus(InitStatusEnum.Stopped);
		IsStopped = true;
		try
		{
			timerInitChecker.Stop();
		}
		catch (Exception)
		{
		}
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
						Utils.showError(Strings.MSEdgeDriversarenotDownloadedProperly);
					}
					if (generalSettingsModel.browserType == 1)
					{
						Utils.showError(Strings.ChromeDriversarenotDownloadedProperly);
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
				Utils.ChromeDriverOutOfDate();
			}
			else if (ex3.Message.Contains("invalid argument: user data directory is already in use"))
			{
				Utils.ChromeProfileBusy();
			}
		}
	}

	private void RunGroup_FormClosed(object sender, FormClosedEventArgs e)
	{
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

	private void init()
	{
		label4.ForeColor = Color.Red;
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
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
					startAutoRun();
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
		await InitTickWebView2Async();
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

	private void SendMessagetoGroup(MesageModel mesageModel, GroupModel item, WebView2 wv, bool isFirstMessage)
	{
		bool flag = false;
		bool flag2 = false;
		if (mesageModel.buttons != null && mesageModel.buttons.Count() > 0)
		{
			flag = true;
		}
		isFirstMessage = false;
		Thread.Sleep(500);
		string contactNameForNameVariable = null;
		if ((MessageVariables.UsesName(mesageModel.longMessage) || (mesageModel.files != null && mesageModel.files.Any((FilesModel f) => MessageVariables.UsesName(f.Caption)))) && !string.IsNullOrEmpty(item.Name))
		{
			contactNameForNameVariable = item.Name;
		}
		string text = ProjectCommon.ReplaceKeyMarker(mesageModel.longMessage, null, contactNameForNameVariable);
		if (flag && generalSettingsModel.browserType == 2)
		{
			// Round 3: WhatsApp Web buttons do not arrive reliably (and this path used the Chrome driver, which the
			// WhatsApp window does not have); they go as text that always arrives (ButtonFallback).
			text = ButtonFallback.Compose(text, mesageModel.buttons[0]);
			flag = false;
#if STORE_EDITION
			logger.WriteLog("Buttons sent as text to group " + item.Name);
#else
			logger.WriteLog("Buttons sent as text (WhatsApp Web) to group " + item.Name);
#endif
		}
		runMonitor.RecordText(item, text ?? "");
		foreach (FilesModel file in MessageVariables.CloneFiles(mesageModel.files))
		{
			if (file.type == null || file.type == "" || file.type == StaticMethods.media)
			{
				byte[] inArray = File.ReadAllBytes(file.filePath);
				string text2 = Convert.ToBase64String(inArray);
				string extension = Path.GetExtension(file.filePath);
				string text3 = MimeMapping.GetMimeMapping(file.filePath);
				if (extension == ".mp4")
				{
					text3 = "video/mp4";
				}
				string text4 = "data:" + text3 + ";base64," + text2;
				string fileName = (file.fileName = file.filePath.Split('\\')[file.filePath.Split('\\').Length - 1]);
				if (extension == ".mp4")
				{
					try
					{
						if (file.Caption != null)
						{
							file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, null, contactNameForNameVariable);
						}
						int random = Utils.getRandom(500, 1000);
						if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.markIsComposing(driver, item.GroupId, random);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.markIsComposing(wv, item.GroupId, random);
						}
						if (file.attachWithMainMessage)
						{
							if (generalSettingsModel.browserType == 1)
							{
								string outParam = "";
								WAPIHelper.SendVideoToGroup(driver, item.GroupId, text4, text, file.fileName, out outParam, wASenderGroupTransModel.tagAll);
								item.reason = outParam;
							}
							else if (generalSettingsModel.browserType == 2)
							{
								WPPHelper.SendVideoToGroup2(wv, item.GroupId, text4, text, file.fileName, wASenderGroupTransModel.tagAll);
							}
							flag = false;
						}
						else if (generalSettingsModel.browserType == 1)
						{
							string outParam2 = "";
							WAPIHelper.SendVideoToGroup(driver, item.GroupId, text4, file.Caption, "", out outParam2, wASenderGroupTransModel.tagAll);
							item.reason = outParam2;
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendVideoToGroup2(wv, item.GroupId, text4, file.Caption, file.fileName, wASenderGroupTransModel.tagAll);
						}
					}
					catch (Exception)
					{
					}
				}
				else if (extension == ".ogg")
				{
					try
					{
						if (file.Caption != null)
						{
							file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, null, contactNameForNameVariable);
						}
						int random2 = Utils.getRandom(500, 1000);
						WAPIHelper.markIsComposing(driver, item.GroupId, random2);
						text4 = text4.Replace("data:application/octet-stream;", "data:audio/ogg;codecs=opus;");
						if (file.attachWithMainMessage)
						{
							if (generalSettingsModel.browserType == 1)
							{
								string outParam3 = "";
								WAPIHelper.SendVideoToGroup(driver, item.GroupId, text4, text, "", out outParam3, wASenderGroupTransModel.tagAll);
								item.reason = outParam3;
							}
							if (generalSettingsModel.browserType == 2)
							{
								WPPHelper.SendVideoToGroup2(wv, item.GroupId, text4, text, null, wASenderGroupTransModel.tagAll);
							}
							flag = false;
						}
						else if (generalSettingsModel.browserType == 1)
						{
							string outParam4 = "";
							WAPIHelper.SendVideoToGroup(driver, item.GroupId, text4, file.Caption, "", out outParam4, wASenderGroupTransModel.tagAll);
							item.reason = outParam4;
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendVideoToGroup2(wv, item.GroupId, text4, file.Caption, null, wASenderGroupTransModel.tagAll);
						}
					}
					catch (Exception ex2)
					{
						logger.WriteLog("Is Number Valid-" + ex2.Message);
					}
				}
				else
				{
					if (file.Caption != null)
					{
						file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, null, contactNameForNameVariable);
					}
					int random3 = Utils.getRandom(500, 1000);
					if (generalSettingsModel.browserType == 1)
					{
						WAPIHelper.markIsComposing(driver, item.GroupId, random3);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						WPPHelper.markIsComposing(wv, item.GroupId, random3);
					}
					if (file.attachWithMainMessage)
					{
						if (generalSettingsModel.browserType == 1)
						{
							string outParam5 = "";
							WAPIHelper.SendVideoToGroup(driver, item.GroupId, text4, text, file.fileName, out outParam5, wASenderGroupTransModel.tagAll);
							item.reason = outParam5;
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendVideoToGroup2(wv, item.GroupId, text4, text, file.fileName, wASenderGroupTransModel.tagAll);
						}
						flag = false;
						flag2 = true;
					}
					else if (generalSettingsModel.browserType == 1)
					{
						string outParam6 = "";
						WAPIHelper.SendAttachmentToGroup(driver, item.GroupId, text4, fileName, file.Caption, out outParam6);
						item.reason = outParam6;
					}
					else if (generalSettingsModel.browserType == 2)
					{
						WPPHelper.SendAttachmentToGroup(wv, item.GroupId, text4, fileName, file.Caption);
					}
				}
				if (isFirstMessage)
				{
					Thread.Sleep(2000);
				}
			}
			else if (file.type == StaticMethods.audio)
			{
				byte[] inArray2 = File.ReadAllBytes(file.filePath);
				string text6 = Convert.ToBase64String(inArray2);
				string mimeMapping = MimeMapping.GetMimeMapping(file.filePath);
				string base64String = "data:" + mimeMapping + ";base64," + text6;
				if (generalSettingsModel.browserType == 1)
				{
					bool flag3 = WAPIHelper.sendAudioFile(driver, item.GroupId, base64String);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					bool flag4 = WPPHelper.sendAudioFileSync(wv, item.GroupId, base64String);
				}
			}
			else if (file.type == StaticMethods.videoNote)
			{
				byte[] inArray3 = File.ReadAllBytes(file.filePath);
				string text7 = Convert.ToBase64String(inArray3);
				string mimeMapping2 = MimeMapping.GetMimeMapping(file.filePath);
				string base64String2 = "data:video/mp4;base64," + text7;
				if (generalSettingsModel.browserType == 1)
				{
					bool flag5 = WAPIHelper.sendVideoNote(driver, item.GroupId, base64String2);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					bool flag6 = WPPHelper.sendVideoNoteSync(wv, item.GroupId, base64String2);
				}
			}
			else if (file.type == StaticMethods.sticker)
			{
				byte[] inArray4 = File.ReadAllBytes(file.filePath);
				string text8 = Convert.ToBase64String(inArray4);
				string mimeMapping3 = MimeMapping.GetMimeMapping(file.filePath);
				string base64String3 = "data:" + mimeMapping3 + ";base64," + text8;
				if (generalSettingsModel.browserType == 1)
				{
					bool flag7 = WAPIHelper.sendStickerSync(driver, item.GroupId, base64String3);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					bool flag8 = WPPHelper.sendStickerSync(wv, item.GroupId, base64String3);
				}
			}
			else if (file.type == StaticMethods.location && file.locationMessageModel != null)
			{
				if (generalSettingsModel.browserType == 1)
				{
					bool flag9 = WAPIHelper.SendLocationMessage(driver, item.GroupId, file.locationMessageModel.lat, file.locationMessageModel.lng, file.locationMessageModel.name, file.locationMessageModel.address, file.locationMessageModel.url);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					bool flag10 = WPPHelper.SendLocationMessageSync(wv, item.GroupId, file.locationMessageModel.lat, file.locationMessageModel.lng, file.locationMessageModel.name, file.locationMessageModel.address, file.locationMessageModel.url);
				}
			}
			else if (file.type == StaticMethods.contact && file.contactMessageModel != null)
			{
				if (generalSettingsModel.browserType == 1)
				{
					bool flag11 = WAPIHelper.SendsendVCardContactMessage(driver, item.GroupId, file.contactMessageModel.number, file.contactMessageModel.name);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					bool flag12 = WPPHelper.SendsendVCardContactMessageSync(wv, item.GroupId, file.contactMessageModel.number, file.contactMessageModel.name);
				}
			}
			control.Wait(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderGroupTransModel.settings.delayAfterEveryMessageTo * 1000));
		}
		if (!flag)
		{
			if (!flag2 && text != "")
			{
				int random4 = Utils.getRandom(500, 1000);
				WAPIHelper.markIsComposing(driver, item.GroupId, random4);
				if (text.Contains("http://") || text.Contains("https://"))
				{
					if (generalSettingsModel.browserType == 1)
					{
						try
						{
							WAPIHelper.sendTextMessageWithPreview(driver, item.GroupId, text, isGroup: true);
						}
						catch (Exception)
						{
							WAPIHelper.SendMessage(driver, item.GroupId, text, isGroup: true);
						}
					}
					else if (generalSettingsModel.browserType == 2)
					{
						try
						{
							WPPHelper.sendTextMessageWithPreview(wv, item.GroupId, text, isGroup: true, wASenderGroupTransModel.tagAll);
						}
						catch (Exception)
						{
							WPPHelper.SendMessage(wv, item.GroupId, text, isGroup: true, wASenderGroupTransModel.tagAll);
						}
					}
				}
				else if (generalSettingsModel.browserType == 1)
				{
					WAPIHelper.SendMessage(driver, item.GroupId, text, isGroup: true);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					WPPHelper.SendMessage(wv, item.GroupId, text, isGroup: true, wASenderGroupTransModel.tagAll);
				}
			}
		}
		else
		{
			int random5 = Utils.getRandom(500, 1000);
			WAPIHelper.markIsComposing(driver, item.GroupId, random5);
			WAPIHelper.sendButtonWithMessageToGroup(driver, mesageModel, item.GroupId, text);
		}
		if (mesageModel.polls == null || mesageModel.polls.Count() <= 0)
		{
			return;
		}
		foreach (PollModel poll in mesageModel.polls)
		{
			try
			{
				if (generalSettingsModel.browserType == 1)
				{
					WAPIHelper.sendCreatePollMessageToGroup(driver, item.GroupId, poll);
					Thread.Sleep(500);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					WPPHelper.sendCreatePollMessageToGroup(wv, item.GroupId, poll);
					Thread.Sleep(500);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		// The sending loop is asynchronous; waiting for it here makes "completed" (and the report) come at the real end
		// of the campaign instead of at its first await.
		SendGroupsAsync().GetAwaiter().GetResult();
	}

	private async Task SendGroupsAsync()
	{
		int counter = 0;
		int totalCounter = 0;
		if (Config.SendingType == 0 || Config.SendingType != 1)
		{
			return;
		}
		bool isFirstMessage = true;
		WebView2 wv = new WebView2();
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				_ = ProjectCommon.injectWapi(driver);
			}
		}
		else if (generalSettingsModel.browserType == 2)
		{
			try
			{
				browser.Invoke((MethodInvoker)delegate
				{
					wv = GroupView();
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
		// Sending queue: the result of each group is written when the next one starts (the loop body has several
		// "continue"s) and after the last one.
		int queueIndex = -1;
		GroupModel queuePrevious = null;
		// 1.0.18: one message per group in this run, even with "Skip numbers already sent" off.
		RunOnce runOnce = new RunOnce();
		foreach (GroupModel item in wASenderGroupTransModel.groupList)
		{
			QueueAfter(queueIndex, queuePrevious);
			queuePrevious = null;
			queueIndex++;
			if (QueueSettled(queueIndex))
			{
				// Already sent, failed, skipped or interrupted before a restart: never sent to again.
				runOnce.Add(item.GroupId);
				continue;
			}
			// 1.0.23: held while paused (user or Safety Center); nobody is skipped because of a pause.
			control.ExternalHold = () => waSenderForm != null && waSenderForm.SendGuardIsPaused();
			control.ExternalStop = () => IsStopped || runReleased;
			if (!await control.HoldWhilePausedAsync() || IsStopped)
			{
				return;
			}
			if (waSenderForm != null && waSenderForm.SendGuardDailyCapReached(GroupAccountId()))
			{
				// 1.0.23: the daily limit applies to group campaigns too; the rest stays pending (resumable).
				dailyLimitStop = true;
				runProblem = Strings.IsRTL() ? "بلغ الرقم حده اليومي (مركز الأمان). يبقى الباقي معلّقًا: استأنفه غدًا." : "The number reached its daily limit (Safety Center). The rest stays pending: resume it tomorrow.";
				return;
			}
			queuePrevious = item;
			runMonitor.Begin(item.Name, "");
			if (generalSettingsModel.browserType == 1)
			{
				if (!WAPIHelper.IsWAPIInjected(driver))
				{
					_ = ProjectCommon.injectWapi(driver);
				}
			}
			else if (generalSettingsModel.browserType == 2)
			{
				try
				{
					browser.Invoke((MethodInvoker)delegate
					{
						wv = GroupView();
					});
				}
				catch (Exception)
				{
				}
			}
			bool flag = false;
			if (!item.CanSend.HasValue)
			{
				if (generalSettingsModel.browserType == 1)
				{
					flag = WAPIHelper.GetGroup__x_canSend(driver, item.GroupId);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					flag = WPPHelper.GetGroup__x_canSend(wv, item.GroupId);
				}
			}
			else
			{
				flag = item.CanSend.Value;
			}
			if (!flag)
			{
				item.sendStatusModel.isDone = true;
				item.sendStatusModel.sendStatusEnum = SendStatusEnum.CantSend_Group_Admin_Only_Or_Removed;
				counter++;
				totalCounter++;
				int num = wASenderGroupTransModel.groupList.Count();
				int percentProgress = totalCounter * 100 / num;
				worker.ReportProgress(percentProgress);
				continue;
			}
			if (waSenderForm != null && waSenderForm.SendGuardInCooldown(item.GroupId))
			{
				item.sendStatusModel.isDone = true;
				item.sendStatusModel.sendStatusEnum = SendStatusEnum.SafeMode_Ignored;
				logger.WriteLog("Skipped group " + item.Name + ": " + waSenderForm.SendGuardReason(item.GroupId));
				counter++;
				totalCounter++;
				int numGuard = wASenderGroupTransModel.groupList.Count();
				worker.ReportProgress(totalCounter * 100 / numGuard);
				continue;
			}
			if (runOnce.Seen(item.GroupId))
			{
				// The same group earlier in this campaign: never twice in one run.
				item.sendStatusModel.isDone = true;
				item.sendStatusModel.sendStatusEnum = SendStatusEnum.SafeMode_Ignored;
				logger.WriteLog("Same group again in this campaign, skipped: " + item.Name);
				counter++;
				totalCounter++;
				worker.ReportProgress(totalCounter * 100 / Math.Max(1, wASenderGroupTransModel.groupList.Count()));
				continue;
			}
			if (!QueueBeforeSend(queueIndex))
			{
				// 1.0.23: already claimed in the queue (idempotent): never sent twice.
				runOnce.Add(item.GroupId);
				queuePrevious = null;
				continue;
			}
			runOnce.Add(item.GroupId);
			if (wASenderGroupTransModel.IsRotateMessages)
			{
				Random random = new Random();
				List<MesageModel> list = wASenderGroupTransModel.messages.Where((MesageModel x) => x != null).ToList();
				int index = random.Next(list.Count);
				MesageModel mesageModel = list[index];
				try
				{
					SendMessagetoGroup(mesageModel, item, wv, isFirstMessage);
					isFirstMessage = false;
					waSenderForm?.SendGuardRecord(item.GroupId, item.Name, GroupAccountId());
				}
				catch (Exception)
				{
				}
				control.Wait(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderGroupTransModel.settings.delayAfterEveryMessageTo * 1000));
				try
				{
					counter++;
					if (wASenderGroupTransModel.settings.delayAfterMessages == counter)
					{
						counter = 0;
						control.Wait(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterMessagesFrom * 1000, wASenderGroupTransModel.settings.delayAfterMessagesTo * 1000));
					}
				}
				catch (Exception)
				{
				}
				totalCounter++;
				int num2 = wASenderGroupTransModel.groupList.Count();
				int percentProgress2 = totalCounter * 100 / num2;
				item.sendStatusModel.isDone = true;
				item.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
				worker.ReportProgress(percentProgress2);
				continue;
			}
			foreach (MesageModel item2 in wASenderGroupTransModel.messages.Where((MesageModel x) => x != null).ToList())
			{
				try
				{
					SendMessagetoGroup(item2, item, wv, isFirstMessage);
					isFirstMessage = false;
					waSenderForm?.SendGuardRecord(item.GroupId, item.Name, GroupAccountId());
				}
				catch (Exception)
				{
				}
				control.Wait(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderGroupTransModel.settings.delayAfterEveryMessageTo * 1000));
				try
				{
					counter++;
					if (wASenderGroupTransModel.settings.delayAfterMessages == counter)
					{
						counter = 0;
						control.Wait(Utils.getRandom(wASenderGroupTransModel.settings.delayAfterMessagesFrom * 1000, wASenderGroupTransModel.settings.delayAfterMessagesTo * 1000));
					}
				}
				catch (Exception)
				{
				}
				totalCounter++;
				int num3 = wASenderGroupTransModel.groupList.Count();
				int percentProgress3 = totalCounter * 100 / num3;
				item.sendStatusModel.isDone = true;
				item.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
				worker.ReportProgress(percentProgress3);
			}
		}
		QueueAfter(queueIndex, queuePrevious);
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		ChangeCampStatus(CampaignStatusEnum.Finish);
		stopProgressbar();
		string text = AutomationCommon.GenerateReport(wASenderGroupTransModel);
		// The report is kept by the app and shown in the main window (Campaign results), not opened as a file.
		runMonitor.Finish();
		QueueFinish();
		waSenderForm.SaveCampaignRunReport(this);
		if (e.Error != null)
		{
			logger.WriteLog(e.Error.Message);
		}
		if (schedulesModel != null)
		{
			string camp_json_string = JsonConvert.SerializeObject(wASenderGroupTransModel);
			new SqLiteBaseRepository().UpdateScheduleCompleted(schedulesModel.Id, camp_json_string, text);
			waSenderForm.checkForPendingSchedules(forceRetart: true);
			Close();
			if (!forceScheduleRun)
			{
				waSenderForm.Close();
			}
		}
	}

	private void worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
	{
		try
		{
			lblPersentage.Text = e.ProgressPercentage + "% " + Strings.Completed;
		}
		catch (Exception)
		{
		}
	}

	private async void semulate()
	{
		if (schedulesModel != null)
		{
			await Task.Delay(2000);
			initBaseWA();
		}
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		initBaseWA();
	}

	private void initBaseWA()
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

	private void btnSTart_Click(object sender, EventArgs e)
	{
		btnStartClick();
	}

	private async void startAutoRun()
	{
		if (schedulesModel != null)
		{
			await Task.Delay(2000);
			btnStartClick();
		}
	}

	private void btnStartClick()
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
			return;
		}
		if (campaignStatusEnum == CampaignStatusEnum.Finish)
		{
			gridStatus.Rows.Clear();
		}
		if (campaignStatusEnum != CampaignStatusEnum.Running && campaignStatusEnum != CampaignStatusEnum.Paused)
		{
			IsStopped = false;
			OpenSendJournal();
			worker.RunWorkerAsync();
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
			initTimer();
		}
		else if (campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			runMonitor.SetPaused(false);
			IsPaused = false;
			ChangeCampStatus(CampaignStatusEnum.Running);
			startProgressBar();
		}
		else
		{
			Utils.showAlert(Strings.Processisalreadyrunning, Alert.enmType.Info);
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
			foreach (GroupModel group in wASenderGroupTransModel.groupList)
			{
				if (group.sendStatusModel.isDone && !group.logged)
				{
					int index = gridStatus.Rows.Count - 1;
					gridStatus.Rows.Add();
					gridStatus.Rows[index].Cells[0].Value = group.Name;
					gridStatus.Rows[index].Cells[1].Value = group.sendStatusModel.sendStatusEnum;
					gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
					group.logged = true;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void RunGroup_Load(object sender, EventArgs e)
	{
		InitLanguage();
		semulate();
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
			Utils.showError("Operation was canceled");
			return;
		}
		if (e.Error != null)
		{
			Utils.showError("Operation was canceled");
			return;
		}
		try
		{
			if (!(bool)e.Result)
			{
				Utils.showError(Strings.ProductIsNotActivated);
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
		Text = Strings.RunGroup;
		materialLabel2.Text = Strings.InitiateWhatsAppScaneQRCodefromyourrmobile;
		btnInitWA.Text = Strings.ClicktoInitiate;
		label5.Text = Strings.Status;
		btnSTart.Text = Strings.Start;
		materialButton1.Text = Strings.Pause;
		materialButton2.Text = Strings.Stop;
		label7.Text = Strings.Status;
		label8.Text = Strings.Log;
		gridStatus.Columns[0].HeaderText = Strings.ChatName;
		gridStatus.Columns[1].HeaderText = Strings.Status;
		label4.Text = Strings.ImportentNotes;
		label1.Text = Strings.Keepapplicationopenwhilesendingmessagesanduntilallmessagesaresentfromyourmobile;
		label2.Text = Strings.ClearWhatsAppchathistoryafter5001000150020000messagesasperyourphoneconfiguration;
		label3.Text = Strings.SendToPhoneDisclaimer;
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

	private void materialButton1_Click(object sender, EventArgs e)
	{
		runMonitor.SetPaused(true);
		IsPaused = true;
		SendQueueFor.SetPaused(true);
		ChangeCampStatus(CampaignStatusEnum.Paused);
		stopProgressbar();
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		runMonitor.StopRequested = true;
		runMonitor.SetPaused(false);
		stopProgressbar();
		IsStopped = true;
		IsPaused = false;
		control.Stop();
	}

	// ----- Run page in the main window -----------------------------------------------------------------
	// This window is never shown any more: the main window's campaign page drives it through ICampaignRunEngine
	// and reads its progress. The sending logic above is unchanged.

	private readonly CampaignRunMonitor runMonitor = new CampaignRunMonitor();

	private Action<YajesBrowser> runBrowserPresenter;

	private bool runReleased;

	CampaignRunMonitor ICampaignRunEngine.Monitor => runMonitor;

	bool ICampaignRunEngine.IsGroups => true;

	bool ICampaignRunEngine.IsScheduled => schedulesModel != null;

	string ICampaignRunEngine.CampaignName => wASenderGroupTransModel.CampaignName;

	InitStatusEnum ICampaignRunEngine.Connection => initStatusEnum;

	CampaignStatusEnum ICampaignRunEngine.Status => campaignStatusEnum;

	YajesBrowser ICampaignRunEngine.Browser => browser;

	SingleSettingModel ICampaignRunEngine.PaceSettings => wASenderGroupTransModel.settings;

	List<MesageModel> ICampaignRunEngine.Templates => wASenderGroupTransModel.messages == null ? new List<MesageModel>() : wASenderGroupTransModel.messages.ToList();

	void ICampaignRunEngine.AttachInApp(Action<YajesBrowser> presenter)
	{
		runBrowserPresenter = presenter;
		// Invoke and the timers need a window handle; the window itself stays hidden.
		_ = Handle;
		RunGroup_Load(this, EventArgs.Empty);
	}

	void ICampaignRunEngine.Connect()
	{
		if (runReleased || initStatusEnum == InitStatusEnum.Initialised)
		{
			return;
		}
		if (initStatusEnum == InitStatusEnum.Initialising && browser != null && !browser.IsDisposed)
		{
			runBrowserPresenter?.Invoke(browser);
			return;
		}
		try
		{
			timerInitChecker?.Stop();
		}
		catch (Exception)
		{
		}
		if (browser != null && browser.IsDisposed)
		{
			browser = null;
		}
		if (Utils.waSenderBrowser != null && Utils.waSenderBrowser.IsDisposed)
		{
			Utils.waSenderBrowser = null;
		}
		initBaseWA();
	}

	void ICampaignRunEngine.StartSending()
	{
		if (runReleased || initStatusEnum != InitStatusEnum.Initialised || campaignStatusEnum != CampaignStatusEnum.NotStarted)
		{
			return;
		}
		btnStartClick();
	}

	void ICampaignRunEngine.Pause()
	{
		if (campaignStatusEnum == CampaignStatusEnum.Running)
		{
			materialButton1_Click(this, EventArgs.Empty);
		}
		else if (campaignStatusEnum == CampaignStatusEnum.NotStarted && !runReleased)
		{
			// 1.0.23: also before the first group (connecting): the start holds until Resume.
			IsPaused = true;
			runMonitor.SetPaused(true);
			SendQueueFor.SetPaused(true);
		}
	}

	bool ICampaignRunEngine.PauseHeld => IsPaused && campaignStatusEnum != CampaignStatusEnum.Finish && campaignStatusEnum != CampaignStatusEnum.Stopped;

	string ICampaignRunEngine.Hold => dailyLimitStop ? "daily-limit" : control.HoldReason();

	List<CampaignRunAccount> ICampaignRunEngine.Accounts()
	{
		return new List<CampaignRunAccount>();
	}

	/// <summary>The account group messages go out from (registry id), "" for the old single window.</summary>
	private string GroupAccountId()
	{
		if (!WhatsAppAccounts.IsContainer(browser))
		{
			return null;
		}
		string id = string.IsNullOrEmpty(wASenderGroupTransModel?.sessionId) ? "" : WhatsAppAccounts.IdForSession(wASenderGroupTransModel.sessionId);
		return id.Length > 0 ? id : WhatsAppAccounts.DefaultId();
	}

	void ICampaignRunEngine.Resume()
	{
		if (campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			SendQueueFor.SetPaused(false);
			btnStartClick();
		}
		else if (IsPaused)
		{
			IsPaused = false;
			runMonitor.SetPaused(false);
			SendQueueFor.SetPaused(false);
		}
	}

	void ICampaignRunEngine.Stop()
	{
		if (campaignStatusEnum == CampaignStatusEnum.Running || campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			materialButton2_Click(this, EventArgs.Empty);
		}
		else
		{
			runMonitor.StopRequested = true;
			control.Stop();
		}
	}

	void ICampaignRunEngine.Release()
	{
		if (runReleased)
		{
			return;
		}
		runReleased = true;
		IsStopped = true;
		IsPaused = false;
		control.Stop();
		QueueRelease();
		try
		{
			timerInitChecker?.Stop();
			timerRunner?.Stop();
		}
		catch (Exception)
		{
		}
		try
		{
			worker?.CancelAsync();
			worker?.Dispose();
		}
		catch (Exception)
		{
		}
		try
		{
			_statusNotifier.OnUpdateStatus -= OnStatusUpdate;
		}
		catch (Exception)
		{
		}
		Dispose();
	}

	List<CampaignRunTarget> ICampaignRunEngine.Targets()
	{
		List<CampaignRunTarget> list = new List<CampaignRunTarget>();
		foreach (GroupModel group in (wASenderGroupTransModel.groupList ?? new List<GroupModel>()).ToList())
		{
			if (group == null)
			{
				continue;
			}
			list.Add(new CampaignRunTarget
			{
				Key = group,
				Target = group.Name,
				Name = "",
				Sender = "",
				Done = group.sendStatusModel != null && group.sendStatusModel.isDone,
				Status = QueueInterrupted(group) ? "Interrupted" : group.sendStatusModel != null ? group.sendStatusModel.sendStatusEnum.ToString() : ""
			});
		}
		return list;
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(RunGroup));
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.pictureBox3 = new System.Windows.Forms.PictureBox();
		this.label8 = new System.Windows.Forms.Label();
		this.materialCard4 = new MaterialSkin.Controls.MaterialCard();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.ChatName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.btnSTart = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label1 = new System.Windows.Forms.Label();
		this.label4 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.label5 = new System.Windows.Forms.Label();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).BeginInit();
		this.materialCard4.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard1.SuspendLayout();
		this.materialCard2.SuspendLayout();
		base.SuspendLayout();
		this.btnInitWA.AutoSize = false;
		this.btnInitWA.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnInitWA.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInitWA.Depth = 0;
		this.btnInitWA.HighEmphasis = true;
		this.btnInitWA.Icon = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(148, 66);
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
		this.pictureBox3.Image = YajesPlus.Properties.Resources.nn3;
		this.pictureBox3.Location = new System.Drawing.Point(21, 14);
		this.pictureBox3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox3.Name = "pictureBox3";
		this.pictureBox3.Size = new System.Drawing.Size(78, 78);
		this.pictureBox3.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox3.TabIndex = 8;
		this.pictureBox3.TabStop = false;
		this.label8.AutoSize = true;
		this.label8.Location = new System.Drawing.Point(148, 14);
		this.label8.Name = "label8";
		this.label8.Size = new System.Drawing.Size(32, 17);
		this.label8.TabIndex = 7;
		this.label8.Text = "Log";
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard4.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard4.Controls.Add(this.gridStatus);
		this.materialCard4.Controls.Add(this.pictureBox3);
		this.materialCard4.Controls.Add(this.label8);
		this.materialCard4.Depth = 0;
		this.materialCard4.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard4.Location = new System.Drawing.Point(12, 415);
		this.materialCard4.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard4.Size = new System.Drawing.Size(1029, 209);
		this.materialCard4.TabIndex = 7;
		this.gridStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridStatus.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridStatus.Columns.AddRange(this.ChatName, this.Status);
		this.gridStatus.Location = new System.Drawing.Point(148, 46);
		this.gridStatus.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.RowTemplate.Height = 24;
		this.gridStatus.Size = new System.Drawing.Size(859, 150);
		this.gridStatus.TabIndex = 9;
		this.ChatName.HeaderText = "ChatName";
		this.ChatName.Name = "ChatName";
		this.ChatName.ReadOnly = true;
		this.ChatName.Width = 300;
		this.Status.HeaderText = "Status";
		this.Status.Name = "Status";
		this.Status.ReadOnly = true;
		this.Status.Width = 300;
		this.pictureBox1.Image = YajesPlus.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(21, 33);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(78, 78);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 3;
		this.pictureBox1.TabStop = false;
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.lblPersentage);
		this.materialCard3.Controls.Add(this.btnSTart);
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(12, 266);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.Size = new System.Drawing.Size(1029, 130);
		this.materialCard3.TabIndex = 6;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = YajesPlus.Properties.Resources.icons8_private_24px2;
		this.materialButton2.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(532, 42);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(148, 36);
		this.materialButton2.TabIndex = 17;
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
		this.materialButton1.Icon = YajesPlus.Properties.Resources.icons8_pause_24px1;
		this.materialButton1.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(340, 42);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(148, 36);
		this.materialButton1.TabIndex = 16;
		this.materialButton1.Text = "Pause";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.lblPersentage.AutoSize = true;
		this.lblPersentage.Location = new System.Drawing.Point(845, 71);
		this.lblPersentage.Name = "lblPersentage";
		this.lblPersentage.Size = new System.Drawing.Size(0, 17);
		this.lblPersentage.TabIndex = 13;
		this.btnSTart.AutoSize = false;
		this.btnSTart.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnSTart.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnSTart.Depth = 0;
		this.btnSTart.HighEmphasis = true;
		this.btnSTart.Icon = YajesPlus.Properties.Resources.icons8_play_24px;
		this.btnSTart.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.btnSTart.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnSTart.Location = new System.Drawing.Point(151, 42);
		this.btnSTart.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnSTart.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSTart.Name = "btnSTart";
		this.btnSTart.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSTart.Size = new System.Drawing.Size(148, 36);
		this.btnSTart.TabIndex = 10;
		this.btnSTart.Text = "Start";
		this.btnSTart.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSTart.UseAccentColor = false;
		this.btnSTart.UseVisualStyleBackColor = true;
		this.btnSTart.Click += new System.EventHandler(btnSTart_Click);
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(899, 32);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 9;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(836, 32);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 8;
		this.label7.Text = "Status";
		this.pictureBox2.Image = YajesPlus.Properties.Resources.nn2;
		this.pictureBox2.Location = new System.Drawing.Point(21, 17);
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(78, 78);
		this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox2.TabIndex = 4;
		this.pictureBox2.TabStop = false;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(148, 33);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(369, 18);
		this.materialLabel2.TabIndex = 2;
#if STORE_EDITION
		this.materialLabel2.Text = "";
#else
		this.materialLabel2.Text = "Initiate WhatsApp && Scane QR Code from yourr mobile";
#endif
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(899, 57);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(147, 64);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(632, 17);
		this.label1.TabIndex = 2;
		this.label1.Text = "1) Keep application open while sending messages and until all messages are sent from your mobile";
		this.label4.AutoSize = true;
		this.label4.Location = new System.Drawing.Point(148, 27);
		this.label4.Name = "label4";
		this.label4.Size = new System.Drawing.Size(108, 17);
		this.label4.TabIndex = 5;
		this.label4.Text = "Importent Notes";
		this.label3.AutoSize = true;
		this.label3.Location = new System.Drawing.Point(147, 118);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(646, 17);
		this.label3.TabIndex = 4;
		this.label3.Text = "3) Yajes Plus submits messages to your phone and is not responsible for delivery of the message";
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(148, 90);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(655, 17);
		this.label2.TabIndex = 3;
		this.label2.Text = "2) Clear WhatsApp chat history after 500/1000/1500/20000 messages as per your phone configuration";
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.label4);
		this.materialCard1.Controls.Add(this.label3);
		this.materialCard1.Controls.Add(this.label2);
		this.materialCard1.Controls.Add(this.label1);
		this.materialCard1.Cursor = System.Windows.Forms.Cursors.Default;
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(12, 638);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(1029, 158);
		this.materialCard1.TabIndex = 4;
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(836, 57);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(12, 113);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.Size = new System.Drawing.Size(1029, 130);
		this.materialCard2.TabIndex = 5;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 84);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1059, 16);
		this.progressBar1.TabIndex = 8;
		this.progressBar1.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1059, 811);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard4);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard2);
		base.Icon = global::YajesPlus.Strings.AppIcon;
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.Name = "RunGroup";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "RunGroup";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(RunGroup_FormClosed);
		base.Load += new System.EventHandler(RunGroup_Load);
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).EndInit();
		this.materialCard4.ResumeLayout(false);
		this.materialCard4.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		base.ResumeLayout(false);
	}
}
