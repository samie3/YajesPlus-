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

public partial class RunSingle : MaterialForm, ICampaignRunEngine
{
	private WASenderSingleTransModel wASenderSingleTransModel;

	private YajesForm waSenderForm;

	private InitStatusEnum initStatusEnum;

	private CampaignStatusEnum campaignStatusEnum;

	private IWebDriver driver;

	private System.Windows.Forms.Timer timerInitChecker;

	private System.Windows.Forms.Timer timerRunner;

	private BackgroundWorker worker;

	private Logger logger;

	private bool IsStopped = true;

	/// <summary>1.0.23: Pause / Resume / Stop that act at once, also in the middle of a wait (RunControl).</summary>
	private readonly RunControl control = new RunControl();

	/// <summary>Paused by the user. 1.0.23: backed by <see cref="control"/>, so every wait of the run holds too.</summary>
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

	/// <summary>1.0.23: the sending accounts of a multi-number campaign, refreshed before each recipient.</summary>
	private List<RotationAccount> rotation = new List<RotationAccount>();

	/// <summary>1.0.23: every chosen number reached its daily limit; the rest stays pending in the queue (resumable).</summary>
	private bool dailyLimitStop;

	/// <summary>1.0.23: why the run is held right now ("paused", "safety"), for the run page.</summary>
	private volatile string runHold;

	private GeneralSettingsModel generalSettingsModel;

	private YajesBrowser browser;

	private StatusNotifier _statusNotifier;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private SchedulesModel schedulesModel;

	private bool forceScheduleRun;

	private bool isSkippedNumberCHecking;

	private bool traceDebug = true;

	private int retryAttempt;

	private bool isAllFocused;

	private IContainer components = null;

	private MaterialCard materialCard1;

	private Label label1;

	private Label label3;

	private Label label2;

	private MaterialCard materialCard2;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private PictureBox pictureBox1;

	private Label label4;

	private Label lblInitStatus;

	private Label label5;

	private MaterialCard materialCard3;

	private PictureBox pictureBox2;

	private Label lblRunStatus;

	private Label label7;

	private MaterialButton btnSTart;

	private MaterialCard materialCard4;

	private Label label8;

	private PictureBox pictureBox3;

	private Label lblPersentage;

	private DataGridView gridStatus;

	private DataGridViewTextBoxColumn ChatName;

	private DataGridViewTextBoxColumn Status;

	private MaterialButton materialButton2;

	private MaterialButton materialButton1;

	private ProgressBar progressBar1;

	public RunSingle(WASenderSingleTransModel _wASenderSingleTransModel, YajesForm _waSenderForm, SchedulesModel _schedulesModel = null, bool _forceScheduleRun = false)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		logger = new Logger("RunSingle");
		waSenderForm = _waSenderForm;
		wASenderSingleTransModel = _wASenderSingleTransModel;
		Text = _wASenderSingleTransModel.CampaignName;
		forceScheduleRun = _forceScheduleRun;
		if (_schedulesModel == null)
		{
			generalSettingsModel = Config.GetSettings();
		}
		else
		{
			generalSettingsModel = _wASenderSingleTransModel.generalSettingsModel;
		}
		schedulesModel = _schedulesModel;
		if (Utils.Driver != null && generalSettingsModel.browserType == 1)
		{
			Utils.SetDriver();
			driver = Utils.Driver;
			initWA();
		}
		if (generalSettingsModel.browserType == 2)
		{
			// Reuse the connected WhatsApp window when it can send from the chosen accounts; close it only when it
			// cannot (that close is a handover, not a lost connection).
			YajesForm.PrepareWhatsAppFor(wASenderSingleTransModel.selectedAccounts);
		}
		else if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
			Utils.waSenderBrowser = null;
		}
		_statusNotifier = Utils.statusNotifier;
		_statusNotifier.OnUpdateStatus += OnStatusUpdate;
	}

	private void initWABrowser()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
		retryAttempt = 0;
		// 1.0.23: the account registry holds every saved account; the campaign sends from its tabs.
		waSenderForm?.EnsureAccountsRegistry();
		YajesBrowser usable = WhatsAppSession.FindFor(wASenderSingleTransModel.selectedAccounts);
		if (usable != null)
		{
			browser = usable;
		}
		else
		{
			// The shared window cannot send from these accounts: hand it over quietly and open the right one.
			YajesForm.PrepareWhatsAppFor(wASenderSingleTransModel.selectedAccounts);
			browser = new YajesBrowser(wASenderSingleTransModel.selectedAccounts);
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

	private void RunForm_FormClosed(object sender, FormClosedEventArgs e)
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
		if (Utils.waSenderBrowser != null && !WhatsAppAccounts.IsContainer(Utils.waSenderBrowser))
		{
			// 1.0.23: the accounts container stays open after a campaign (every account stays connected).
			Utils.waSenderBrowser.Close();
		}
		waSenderForm.formReturn(success: true);
	}

	private void RunSingle_Load(object sender, EventArgs e)
	{
		init();
		initLanguage();
		Task.Factory.StartNew(delegate
		{
			Thread.Sleep(100);
			Invoke((Action)delegate
			{
				CheckForActivation();
			});
		});
		semulate();
	}

	private async void semulate()
	{
		if (schedulesModel != null)
		{
			await Task.Delay(2000);
			initBaseWA();
		}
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

	private void initLanguage()
	{
		Text = Strings.Run;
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
#if !STORE_EDITION
		label2.Text = Strings.DontuseyourAccountforbulkSendingifitsbrandnew;
#endif
		label3.Text = Strings.SendToPhoneDisclaimer;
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

	private async void startAutoRun()
	{
		if (schedulesModel != null)
		{
			await Task.Delay(2000);
			OpenSendJournal();
			if (generalSettingsModel.filterNumbersBeforeSendingMessage)
			{
				oppUpFilter();
			}
			else
			{
				btnStartClick();
			}
		}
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
		// 1.0.17: readiness from one look at the page (RunSingle.Ready.cs); never stops on a transient error.
		await InitTickWebView2Async();
	}

	/// <summary>The WhatsApp views this campaign sends from: the single view of a one-account window, else the tab of
	/// each chosen account (all tabs when none were chosen).</summary>
	private List<MainUC> SendingViews()
	{
		List<MainUC> views = new List<MainUC>();
		if (browser == null || browser.IsDisposed)
		{
			return views;
		}
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			views.Add(browser.singleMainUC);
			return views;
		}
		HashSet<string> chosen = new HashSet<string>((wASenderSingleTransModel.selectedAccounts ?? new List<ConnectedAccountModel>()).Where((ConnectedAccountModel x) => x != null).Select((ConnectedAccountModel x) => x.ID ?? ""), StringComparer.Ordinal);
		if (chosen.Count == 0 && WhatsAppAccounts.IsContainer(browser))
		{
			// The accounts container holds every account: no choice means the primary account only.
			chosen.Add(WhatsAppAccounts.DefaultId());
		}
		foreach (TabPage page in browser.tabControl1.TabPages)
		{
			if (chosen.Count > 0 && (!(page.Tag is System.Data.DataRow row) || !chosen.Contains(Convert.ToString(row["ID"]) ?? "")))
			{
				continue;
			}
			Control[] found = page.Controls.Find("MainUC", searchAllChildren: true);
			if (found.Length > 0 && found[0] is MainUC main)
			{
				views.Add(main);
			}
		}
		return views;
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

	private void SendMessage(MesageModel mesageModel, bool isFirstMessage, ContactModel item, WebView2 wv)
	{
		try
		{
			bool flag = false;
			bool flag2 = false;
			if (mesageModel.buttons != null && mesageModel.buttons.Count() > 0)
			{
				flag = true;
			}
			isFirstMessage = false;
			Thread.Sleep(500);
			string text = null;
			if (MessageVariables.UsesName(mesageModel.longMessage) || (mesageModel.files != null && mesageModel.files.Any((FilesModel f) => MessageVariables.UsesName(f.Caption))))
			{
				// The name in the imported list wins; WhatsApp's saved name is only a fallback.
				text = !string.IsNullOrWhiteSpace(item.name) ? item.name : ((generalSettingsModel.browserType != 1) ? Task.Run(() => WPPHelper.GetContactNameAsync(wv, item.number)).Result : WAPIHelper.GetContactName(driver, item.number));
			}
			string text2 = ProjectCommon.ReplaceKeyMarker(mesageModel.longMessage, item.parameterModelList, text, item.number);
			ButtonHolderModel buttonHolderModel = null;
			if (mesageModel.buttons.Count() > 0)
			{
				buttonHolderModel = mesageModel.buttons[0];
			}
			ButtonHolderModel escapedButtonHolder = YajesForm.EscapeButtonHolder(buttonHolderModel);
			foreach (FilesModel file in MessageVariables.CloneFiles(mesageModel.files))
			{
				file.fileName = Path.GetFileName(file.filePath);
				byte[] inArray = File.ReadAllBytes(file.filePath);
				string text3 = Convert.ToBase64String(inArray);
				string extension = Path.GetExtension(file.filePath);
				string text4 = MimeMapping.GetMimeMapping(file.filePath);
				if (extension == ".mp4")
				{
					text4 = "video/mp4";
				}
				string text5 = "data:" + text4 + ";base64," + text3;
				string fileName = file.filePath.Split('\\')[file.filePath.Split('\\').Length - 1];
				if (extension == ".mp4")
				{
					try
					{
						if (file.Caption != null)
						{
							file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, item.parameterModelList, text, item.number);
						}
						if (file.attachWithMainMessage)
						{
							if (generalSettingsModel.browserType == 1)
							{
								WAPIHelper.SendVideo(driver, item.number, text5, text2, file.fileName, buttonHolderModel);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								WPPHelper.SendVideoAsync(wv, item.number, text5, YajesForm.EscapeJsTemplate(text2), "", escapedButtonHolder);
							}
							flag = false;
							flag2 = true;
						}
						else if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.SendVideo(driver, item.number, text5, file.Caption, file.fileName);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendVideoAsync(wv, item.number, text5, YajesForm.EscapeJsTemplate(file.Caption));
						}
					}
					catch (Exception ex)
					{
						logger.WriteLog("Is Number Valid-" + ex.Message);
					}
				}
				else if (extension == ".ogg")
				{
					try
					{
						if (file.Caption != null)
						{
							file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, item.parameterModelList, text, item.number);
						}
						text5 = text5.Replace("data:application/octet-stream;", "data:audio/ogg;codecs=opus;");
						if (file.attachWithMainMessage)
						{
							if (generalSettingsModel.browserType == 1)
							{
								WAPIHelper.SendAudio(driver, item.number, text5, text2, buttonHolderModel);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								WPPHelper.SendAudioAsync(wv, item.number, text5, YajesForm.EscapeJsTemplate(text2), escapedButtonHolder);
							}
							flag = false;
							flag2 = true;
						}
						else if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.SendAudio(driver, item.number, text5, file.Caption);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendAudioAsync(wv, item.number, text5, YajesForm.EscapeJsTemplate(file.Caption), escapedButtonHolder);
						}
					}
					catch (Exception ex2)
					{
						logger.WriteLog("Is Number Valid-" + ex2.Message);
					}
				}
				else
				{
					try
					{
						string caption = file.Caption;
						if (file.Caption != null)
						{
							file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, item.parameterModelList, text, item.number);
						}
						if (file.attachWithMainMessage)
						{
							if (generalSettingsModel.browserType == 1)
							{
								WAPIHelper.SendVideo(driver, item.number, text5, text2, file.fileName, buttonHolderModel);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								WPPHelper.SendVideoAsync(wv, item.number, text5, YajesForm.EscapeJsTemplate(text2), YajesForm.EscapeJsTemplate(file.fileName), escapedButtonHolder);
							}
							flag = false;
							flag2 = true;
						}
						else if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.SendAttachment(driver, item.number, text5, fileName, file.Caption);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendAttachmentAsync(wv, item.number, text5, YajesForm.EscapeJsTemplate(fileName), YajesForm.EscapeJsTemplate(file.Caption));
						}
						file.Caption = caption;
					}
					catch (Exception ex3)
					{
						logger.WriteLog("Is Number Valid-" + ex3.Message);
					}
				}
				if (isFirstMessage)
				{
					Thread.Sleep(2000);
				}
				control.Wait(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderSingleTransModel.settings.delayAfterEveryMessageTo * 1000));
			}
			if (!flag)
			{
				try
				{
					if (!flag2)
					{
						if (text2.Contains("http://") || text2.Contains("https://"))
						{
							int random = Utils.getRandom(500, 1000);
							if (generalSettingsModel.browserType == 1)
							{
								try
								{
									if (!generalSettingsModel.disableLinkPreview)
									{
										WAPIHelper.sendTextMessageWithPreview(driver, item.number, text2, isGroup: false);
									}
									else
									{
										WAPIHelper.SendMessage(driver, item.number, text2);
									}
								}
								catch (Exception)
								{
									WAPIHelper.SendMessage(driver, item.number, text2);
								}
							}
							else if (generalSettingsModel.browserType == 2)
							{
								try
								{
									if (!generalSettingsModel.disableLinkPreview)
									{
										WPPHelper.sendTextMessageWithPreview(wv, item.number, YajesForm.EscapeJsTemplate(text2));
									}
									else
									{
										WPPHelper.SendMessage(wv, item.number, YajesForm.EscapeJsTemplate(text2));
									}
								}
								catch (Exception)
								{
									WPPHelper.SendMessage(wv, item.number, YajesForm.EscapeJsTemplate(text2));
								}
							}
						}
						else
						{
							int random2 = Utils.getRandom(500, 1000);
							if (generalSettingsModel.browserType == 1)
							{
								if (text2 != "")
								{
									WAPIHelper.SendMessage(driver, item.number, text2);
								}
							}
							else if (generalSettingsModel.browserType == 2 && text2 != "")
							{
								WPPHelper.SendMessage(wv, item.number, YajesForm.EscapeJsTemplate(text2));
							}
						}
					}
					if (mesageModel.polls != null && mesageModel.polls.Count() > 0)
					{
						foreach (PollModel poll in mesageModel.polls)
						{
							try
							{
								if (generalSettingsModel.browserType == 1)
								{
									WAPIHelper.sendCreatePollMessageToNumber(driver, item.number, poll);
									Thread.Sleep(500);
								}
								else if (generalSettingsModel.browserType == 2)
								{
									WPPHelper.sendCreatePollMessageToNumber(wv, item.number, poll);
									Thread.Sleep(500);
								}
							}
							catch (Exception)
							{
							}
						}
					}
					else if (buttonHolderModel != null && generalSettingsModel.browserType != 1 && generalSettingsModel.browserType == 2)
					{
						WPPHelper.SendDirectMessageAsync(wv, item.number, YajesForm.EscapeJsTemplate(text2), escapedButtonHolder);
					}
				}
				catch (Exception ex7)
				{
					throw new Exception(ex7.Message);
				}
			}
			else
			{
				try
				{
					if (!flag2)
					{
						int random3 = Utils.getRandom(500, 1000);
						if (generalSettingsModel.browserType != 1)
						{
							_ = generalSettingsModel.browserType;
							_ = 2;
						}
					}
				}
				catch (Exception ex8)
				{
					logger.WriteLog("Is Number Valid-" + ex8.Message);
				}
			}
			control.Wait(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderSingleTransModel.settings.delayAfterEveryMessageTo * 1000));
		}
		catch (Exception ex9)
		{
			logger.WriteLog("1309=" + ex9.Message);
		}
	}

	/// <summary>Set when WhatsApp answered "no account" while sending to the current recipient.</summary>
	private bool sendNotOnWhatsApp;

	/// <summary>Set when the wa-js send failed for the current recipient (reported as Failed, never retried).</summary>
	private bool sendFailed;

	/// <summary>Sends a plain text message through wa-js (see WaJs). True when wa-js handled it: sent, or failed in a way
	/// that must not be retried (throws then, so the recipient is marked Failed or Not on WhatsApp). False when wa-js could
	/// not start the send; the old sending path is used then.</summary>
	private async Task<bool> SendTextWithWaJs(ContactModel item, WebView2 wv, string text)
	{
		if (!await WaJs.EnsureAsync(wv, 10000))
		{
#if STORE_EDITION
			logger.WriteLog("Page helper not ready; old sending path for " + item.number);
#else
			logger.WriteLog("WhatsApp Web helper not ready; old sending path for " + item.number);
#endif
			return false;
		}
		WaJsResult.Send result = await WaJs.SendTextAsync(wv, item.number, text, !generalSettingsModel.disableLinkPreview, SendTyping.ForText(text));
		switch (result.State)
		{
		case WaJsResult.SendState.Sent:
			WaJs.RecordSent(runMonitor?.Id, item.number, result);
			return true;
		case WaJsResult.SendState.NotOnWhatsApp:
			sendNotOnWhatsApp = true;
			sendFailed = true;
			throw new InvalidOperationException("Not on WhatsApp: " + item.number);
		case WaJsResult.SendState.FailedBeforeSend:
			logger.WriteLog("Send check failed for " + item.number + " (" + result.Why + "); old sending path.");
			return false;
		default:
			// May have gone out: never sent again.
			sendFailed = true;
			throw new InvalidOperationException("Send not confirmed for " + item.number + ": " + result.Why);
		}
	}

	private async Task<bool> SendMessageSync(MesageModel mesageModel, bool isFirstMessage, ContactModel item, WebView2 wv)
	{
		_ = 19;
		try
		{
			bool AutoSend = false;
			bool isAlreadySent = false;
			if (mesageModel.buttons != null && mesageModel.buttons.Count() > 0)
			{
				AutoSend = false;
			}
			isFirstMessage = false;
			string contactNameForName = null;
			if (MessageVariables.UsesName(mesageModel.longMessage) || (mesageModel.files != null && mesageModel.files.Any((FilesModel f) => MessageVariables.UsesName(f.Caption))))
			{
				contactNameForName = !string.IsNullOrWhiteSpace(item.name) ? item.name : ((generalSettingsModel.browserType != 1) ? (await WPPHelper.GetContactNameAsync(wv, item.number)) : WAPIHelper.GetContactName(driver, item.number));
			}
			string NewMessage = ProjectCommon.ReplaceKeyMarker(mesageModel.longMessage, item.parameterModelList, contactNameForName, item.number);
			runMonitor.RecordText(item, NewMessage ?? "");
			ButtonHolderModel holder = null;
			try
			{
				if (mesageModel.buttons.Count() > 0)
				{
					holder = mesageModel.buttons[0];
				}
			}
			catch (Exception)
			{
			}
			if (generalSettingsModel.browserType == 2 && holder != null)
			{
				// Round 3: buttons as text that always arrives (see ButtonFallback), sent and confirmed like any text.
				NewMessage = ButtonFallback.Compose(NewMessage, holder);
				holder = null;
#if STORE_EDITION
				logger.WriteLog("Buttons sent as text = " + item.number);
#else
				logger.WriteLog("Buttons sent as text (WhatsApp Web) = " + item.number);
#endif
				runMonitor.RecordText(item, NewMessage);
			}
			ButtonHolderModel escapedHolder = YajesForm.EscapeButtonHolder(holder);
			if (generalSettingsModel.browserType == 2 && holder == null && WaJsCanSendWhole(mesageModel, ignoreButtons: true))
			{
				// 1.0.17: text, files and polls through wa-js, each confirmed by WhatsApp. Null: nothing went out, the old
				// path below sends the whole message.
				bool? whole = await SendWholeWithWaJsAsync(mesageModel, item, wv, NewMessage, contactNameForName);
				if (whole == true)
				{
					await control.WaitAsync(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderSingleTransModel.settings.delayAfterEveryMessageTo * 1000));
					return true;
				}
			}
			foreach (FilesModel file in MessageVariables.CloneFiles(mesageModel.files))
			{
				if (file.type == StaticMethods.media || file.type == null || file.type == "")
				{
					file.fileName = Path.GetFileName(file.filePath);
					byte[] inArray = File.ReadAllBytes(file.filePath);
					string text = Convert.ToBase64String(inArray);
					string extension = Path.GetExtension(file.filePath);
					string text2 = MimeMapping.GetMimeMapping(file.filePath);
					if (extension == ".mp4")
					{
						text2 = "video/mp4";
					}
					if (extension == ".apk")
					{
						text2 = "application/vnd.android.package-archive";
					}
					string text3 = "data:" + text2 + ";base64," + text;
					string fileName = file.filePath.Split('\\')[file.filePath.Split('\\').Length - 1];
					if (extension == ".mp4")
					{
						try
						{
							if (file.Caption != null)
							{
								file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, item.parameterModelList, contactNameForName, item.number);
							}
							if (file.attachWithMainMessage)
							{
								if (generalSettingsModel.browserType == 1)
								{
									WAPIHelper.SendVideo(driver, item.number, text3, NewMessage, file.fileName, holder);
								}
								else if (generalSettingsModel.browserType == 2)
								{
									await WPPHelper.SendVideosync(wv, item.number, text3, YajesForm.EscapeJsTemplate(NewMessage), "", escapedHolder);
								}
								AutoSend = false;
								isAlreadySent = true;
							}
							else if (generalSettingsModel.browserType == 1)
							{
								WAPIHelper.SendVideo(driver, item.number, text3, file.Caption, file.fileName);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								await WPPHelper.SendVideosync(wv, item.number, text3, YajesForm.EscapeJsTemplate(file.Caption));
							}
						}
						catch (Exception ex2)
						{
							logger.WriteLog("Is Number Valid-" + ex2.Message);
						}
					}
					else if (extension == ".ogg")
					{
						try
						{
							if (file.Caption != null)
							{
								file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, item.parameterModelList, contactNameForName, item.number);
							}
							text3 = text3.Replace("data:application/octet-stream;", "data:audio/ogg;codecs=opus;");
							if (file.attachWithMainMessage)
							{
								if (generalSettingsModel.browserType == 1)
								{
									WAPIHelper.SendAudio(driver, item.number, text3, NewMessage, holder);
								}
								else if (generalSettingsModel.browserType == 2)
								{
									await WPPHelper.SendVideosync(wv, item.number, text3, YajesForm.EscapeJsTemplate(NewMessage), "", escapedHolder);
								}
								AutoSend = false;
								isAlreadySent = true;
							}
							else if (generalSettingsModel.browserType == 1)
							{
								WAPIHelper.SendAudio(driver, item.number, text3, file.Caption);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								await WPPHelper.SendVideosync(wv, item.number, text3, YajesForm.EscapeJsTemplate(file.Caption));
							}
						}
						catch (Exception ex3)
						{
							logger.WriteLog("Is Number Valid-" + ex3.Message);
						}
					}
					else
					{
						try
						{
							string OriginalCaption = file.Caption;
							if (file.Caption != null)
							{
								file.Caption = ProjectCommon.ReplaceKeyMarker(file.Caption, item.parameterModelList, contactNameForName, item.number);
							}
							if (file.attachWithMainMessage)
							{
								if (generalSettingsModel.browserType == 1)
								{
									WAPIHelper.SendVideo(driver, item.number, text3, NewMessage, file.fileName, holder);
								}
								else if (generalSettingsModel.browserType == 2)
								{
									await WPPHelper.SendVideosync(wv, item.number, text3, YajesForm.EscapeJsTemplate(NewMessage), YajesForm.EscapeJsTemplate(file.fileName), escapedHolder);
								}
								AutoSend = false;
								isAlreadySent = true;
							}
							else if (generalSettingsModel.browserType == 1)
							{
								WAPIHelper.SendAttachment(driver, item.number, text3, fileName, file.Caption);
							}
							else if (generalSettingsModel.browserType == 2)
							{
								await WPPHelper.SendAttachmentsync(wv, item.number, text3, YajesForm.EscapeJsTemplate(fileName), YajesForm.EscapeJsTemplate(file.Caption));
							}
							file.Caption = OriginalCaption;
						}
						catch (Exception ex4)
						{
							logger.WriteLog("Is Number Valid-" + ex4.Message);
						}
					}
					await control.WaitAsync(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderSingleTransModel.settings.delayAfterEveryMessageTo * 1000));
				}
				else if (file.type == StaticMethods.audio)
				{
					byte[] inArray2 = File.ReadAllBytes(file.filePath);
					string text4 = Convert.ToBase64String(inArray2);
					string mimeMapping = MimeMapping.GetMimeMapping(file.filePath);
					string base64String = "data:" + mimeMapping + ";base64," + text4;
					if (generalSettingsModel.browserType == 1)
					{
						WAPIHelper.sendAudioFile(driver, item.number, base64String);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						await WPPHelper.sendAudioFile(wv, item.number, base64String);
					}
				}
				else if (file.type == StaticMethods.videoNote)
				{
					byte[] inArray3 = File.ReadAllBytes(file.filePath);
					string text5 = Convert.ToBase64String(inArray3);
					MimeMapping.GetMimeMapping(file.filePath);
					string base64String2 = "data:video/mp4;base64," + text5;
					if (generalSettingsModel.browserType == 1)
					{
						WAPIHelper.sendVideoNote(driver, item.number, base64String2);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						await WPPHelper.sendVideoNote(wv, item.number, base64String2);
					}
				}
				else if (file.type == StaticMethods.sticker)
				{
					byte[] inArray4 = File.ReadAllBytes(file.filePath);
					string text6 = Convert.ToBase64String(inArray4);
					string mimeMapping2 = MimeMapping.GetMimeMapping(file.filePath);
					string base64String3 = "data:" + mimeMapping2 + ";base64," + text6;
					if (generalSettingsModel.browserType == 1)
					{
						WAPIHelper.sendStickerSync(driver, item.number, base64String3);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						await WPPHelper.sendSticker(wv, item.number, base64String3);
					}
				}
				else if (file.type == StaticMethods.location && file.locationMessageModel != null)
				{
					if (generalSettingsModel.browserType == 1)
					{
						WAPIHelper.SendLocationMessage(driver, item.number, file.locationMessageModel.lat, file.locationMessageModel.lng, file.locationMessageModel.name, file.locationMessageModel.address, file.locationMessageModel.url);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						await WPPHelper.SendLocationMessage(wv, item.number, file.locationMessageModel.lat, file.locationMessageModel.lng, file.locationMessageModel.name, file.locationMessageModel.address, file.locationMessageModel.url);
					}
				}
				else if (file.type == StaticMethods.contact && file.contactMessageModel != null)
				{
					if (generalSettingsModel.browserType == 1)
					{
						WAPIHelper.SendsendVCardContactMessage(driver, item.number, file.contactMessageModel.number, file.contactMessageModel.name);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						await WPPHelper.SendsendVCardContactMessage(wv, item.number, file.contactMessageModel.number, file.contactMessageModel.name);
					}
				}
			}
			if (!AutoSend)
			{
				try
				{
					if (!isAlreadySent)
					{
						if (NewMessage.Contains("http://") || NewMessage.Contains("https://"))
						{
							Utils.getRandom(500, 1000);
							if (generalSettingsModel.browserType == 1)
							{
								try
								{
									if (!generalSettingsModel.disableLinkPreview && holder == null)
									{
										WAPIHelper.sendTextMessageWithPreview(driver, item.number, NewMessage, isGroup: false);
									}
									else
									{
										WAPIHelper.SendMessage(driver, item.number, NewMessage, isGroup: false, tagAll: false, holder);
									}
								}
								catch (Exception)
								{
									WAPIHelper.SendMessage(driver, item.number, NewMessage, isGroup: false, tagAll: false, holder);
								}
							}
							else if (generalSettingsModel.browserType == 2 && (holder != null || !await SendTextWithWaJs(item, wv, NewMessage)))
							{
								try
								{
									if (generalSettingsModel.disableLinkPreview || holder != null)
									{
										await WPPHelper.SendMessageSync(wv, item.number, YajesForm.EscapeJsTemplate(NewMessage), isGroup: false, tagAll: false, escapedHolder);
									}
									else
									{
										await WPPHelper.sendTextMessageWithPreviewSync(wv, item.number, YajesForm.EscapeJsTemplate(NewMessage));
									}
								}
								catch (Exception)
								{
								}
							}
						}
						else if (generalSettingsModel.browserType == 1)
						{
							if (NewMessage != "")
							{
								WAPIHelper.SendMessage(driver, item.number, NewMessage, isGroup: false, tagAll: false, holder);
							}
						}
						else if (generalSettingsModel.browserType == 2 && NewMessage != "" && (holder != null || !await SendTextWithWaJs(item, wv, NewMessage)))
						{
							await WPPHelper.SendMessageSync(wv, item.number, YajesForm.EscapeJsTemplate(NewMessage), isGroup: false, tagAll: false, escapedHolder);
						}
					}
					if (mesageModel.polls != null && mesageModel.polls.Count() > 0)
					{
						foreach (PollModel poll in mesageModel.polls)
						{
							try
							{
								if (generalSettingsModel.browserType == 1)
								{
									WAPIHelper.sendCreatePollMessageToNumber(driver, item.number, poll);
									await Task.Delay(500);
								}
								else if (generalSettingsModel.browserType == 2)
								{
									await WPPHelper.sendCreatePollMessageToNumberSync(wv, item.number, poll);
									await Task.Delay(500);
								}
							}
							catch (Exception)
							{
							}
						}
					}
				}
				catch (Exception ex8)
				{
					throw new Exception(ex8.Message);
				}
			}
			await control.WaitAsync(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterEveryMessageFrom * 1000, wASenderSingleTransModel.settings.delayAfterEveryMessageTo * 1000));
		}
		catch (Exception ex9)
		{
			logger.WriteLog("1309=" + ex9.Message);
			if (sendFailed)
			{
				// The recipient must show Failed or Not on WhatsApp, not Sent.
				throw;
			}
		}
		return true;
	}

	private async Task<bool> doStartWork()
	{
		int counter = 0;
		int totalCounter = 0;
		if (Config.SendingType == 1)
		{
			try
			{
				logger.WriteLog("Checking IsWAPIInjected");
				bool isFirstMessage = true;
				if (generalSettingsModel.browserType == 2)
				{
					int swipeAccountAfterMessages = wASenderSingleTransModel.swipeAccountAfterMessages;
					int num = 0;
					int MinimumNumber = 0;
					foreach (ContactModel contact in wASenderSingleTransModel.contactList)
					{
						MinimumNumber = wASenderSingleTransModel.selectedAccounts.Min((ConnectedAccountModel x) => x.usedCount);
						ConnectedAccountModel connectedAccountModel = (from x in wASenderSingleTransModel.selectedAccounts
							orderby Convert.ToInt32(x.ID)
							where x.usedCount == MinimumNumber
							select x).FirstOrDefault();
						if (num < swipeAccountAfterMessages)
						{
							contact.senderName = connectedAccountModel.sessionName;
							contact.senderId = connectedAccountModel.ID;
							num++;
							continue;
						}
						MinimumNumber = 0;
						connectedAccountModel.usedCount++;
						MinimumNumber = wASenderSingleTransModel.selectedAccounts.Min((ConnectedAccountModel x) => x.usedCount);
						connectedAccountModel = (from x in wASenderSingleTransModel.selectedAccounts
							orderby Convert.ToInt32(x.ID)
							where x.usedCount == MinimumNumber
							select x).FirstOrDefault();
						contact.senderName = connectedAccountModel.sessionName;
						contact.senderId = connectedAccountModel.ID;
						num = 1;
					}
				}
				// 1.0.28: the block list and the opt-out list (customers who replied STOP / إلغاء, or were marked in Contacts),
				// matched by normalized number or WhatsApp linked id; re-read during the run so a reply mid-run counts.
				int queueIndex = -1;
				WaStage waStage = WaStage.Unknown;
				// 1.0.18: one message per number in this run, even with "Skip numbers already sent" off.
				RunOnce runOnce = new RunOnce();
				foreach (ContactModel item in wASenderSingleTransModel.contactList)
				{
					queueIndex++;
					if (QueueSettled(queueIndex))
					{
						// Already sent, failed, skipped or interrupted before a restart: never sent to again.
						runOnce.Add(item.number);
						continue;
					}
					writetrace("Starting for = " + item.number);
					runMonitor.Begin(item.number, item.name);
					bool isBlockListed = false;
					bool isAuthenticated = true;
					// 1.0.23: held while paused by the user or by the Safety Center ("Pause all sending"): nobody is skipped.
					if (!await control.HoldWhilePausedAsync() || IsStopped)
					{
						return true;
					}
					if (generalSettingsModel.browserType == 2 && !PickSender(item))
					{
						// Every chosen number reached its daily limit: stop for today, the rest stays pending.
						return true;
					}
					WebView2 wv = new WebView2();
					if (generalSettingsModel.browserType == 1)
					{
						try
						{
							if (!WAPIHelper.IsWAPIInjected(driver))
							{
								_ = ProjectCommon.injectWapi(driver);
							}
						}
						catch (Exception ex)
						{
							logger.WriteLog("in Each-" + ex.Message);
						}
					}
					else if (generalSettingsModel.browserType == 2)
					{
						try
						{
							wv = Utils.GetWebViewById(browser, item.senderId);
							TabPage tabPageById = Utils.GetTabPageById(browser, item.senderId);
							if (tabPageById != null)
							{
								browser.tabControl1.SelectedTab = tabPageById;
							}
							MainUC mainUC = Utils.GetMainUCId(browser, item.senderId);
							// 1.0.17: signed out (QR) or open in another window -> wait here until signed in again, then
							// continue with this recipient (not marked "sending" yet, so never sent twice).
							waStage = await WaitUntilSignedInAsync(wv);
							if (IsStopped || runReleased)
							{
								return true;
							}
							if (!(await WPPHelper.isWPPinjected(wv)))
							{
#if STORE_EDITION
								writetrace("page helper not loaded");
#else
								writetrace("!await WPPHelper.isWPPinjected");
#endif
								await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
								if (mainUC != null)
								{
									mainUC._isWPPIJected = true;
								}
								await Task.Delay(1000);
							}
						}
						catch (Exception ex)
						{
							SendDiagnostics.Write("send", "before " + SendDiagnostics.Mask(item.number) + ": " + ex.GetType().Name + " " + ex.Message);
						}
					}
					bool isNumberValid = !generalSettingsModel.filterNumbersBeforeSendingMessage || isSkippedNumberCHecking || item.sendStatusModel.sendStatusEnum == SendStatusEnum.Available;
					try
					{
						item.number = item.number.Replace("+", "");
						item.number = item.number.Replace(" ", "");
						item.number = item.number.Replace("-", "");
					}
					catch (Exception)
					{
					}
					string excludedReason = YajesForm.SendExclusionsCurrent().Reason(item.number);
					if (excludedReason.Length > 0)
					{
						isBlockListed = true;
						SendDiagnostics.Write("send", "skipped " + SendDiagnostics.Mask(item.number) + ": " + excludedReason);
					}
					try
					{
						if (item.number.EndsWith("@uid") || item.number.EndsWith("@lid"))
						{
							isNumberValid = true;
						}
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
					}
					catch (Exception)
					{
					}
					bool IsAvailableinchat = true;
					if (isNumberValid && wASenderSingleTransModel.isSafeMode && !isBlockListed)
					{
						if (generalSettingsModel.browserType == 1)
						{
							IsAvailableinchat = await WAPIHelper.getChatAsync(driver, item.number);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							IsAvailableinchat = await WPPHelper.getChatSync(wv, item.number);
						}
					}
					if (generalSettingsModel.browserType == 2)
					{
						// 1.0.17: from the page itself (the vendor FMARK.isLoggedIn() is true even on the QR page). Only a
						// stop while waiting for the QR scan leaves the recipient unsent.
						isAuthenticated = WaReadiness.IsSignedIn(waStage) || !IsStopped;
					}
					else if (generalSettingsModel.browserType == 1)
					{
						isAuthenticated = WAPIHelper.isAuthenticated(driver);
					}
					if (isBlockListed)
					{
						item.sendStatusModel.isDone = true;
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.BlockListed_Ignored;
						counter++;
						totalCounter++;
						int num2 = wASenderSingleTransModel.contactList.Count();
						_ = totalCounter * 100 / num2;
					}
					else if (!IsAvailableinchat)
					{
						item.sendStatusModel.isDone = true;
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.SafeMode_Ignored;
						counter++;
						totalCounter++;
						int num3 = wASenderSingleTransModel.contactList.Count();
						_ = totalCounter * 100 / num3;
					}
					else if (!isNumberValid)
					{
						item.sendStatusModel.isDone = true;
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.ContactNotFound;
						counter++;
						totalCounter++;
						int num4 = wASenderSingleTransModel.contactList.Count();
						_ = totalCounter * 100 / num4;
					}
					else if (!isAuthenticated)
					{
						item.sendStatusModel.isDone = true;
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.LoggedOut;
						counter++;
						totalCounter++;
						int num5 = wASenderSingleTransModel.contactList.Count();
						_ = totalCounter * 100 / num5;
					}
					else if (runOnce.Seen(item.number))
					{
						// The same number earlier in this campaign: never twice in one run.
						item.sendStatusModel.isDone = true;
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.SafeMode_Ignored;
						counter++;
						totalCounter++;
						logger.WriteLog("Same number again in this campaign, skipped = " + item.number);
					}
					else if (waSenderForm.SendGuardInCooldown(item.number))
					{
						item.sendStatusModel.isDone = true;
						item.sendStatusModel.sendStatusEnum = SendStatusEnum.SafeMode_Ignored;
						counter++;
						totalCounter++;
						int numCooldown = wASenderSingleTransModel.contactList.Count();
						_ = totalCounter * 100 / numCooldown;
						logger.WriteLog("Cooldown skip = " + item.number);
					}
					else if (!QueueBeforeSend(queueIndex, item.senderId ?? ""))
					{
						// 1.0.23: the queue had already claimed this recipient (idempotent key campaign + position):
						// never dispatched twice.
						runOnce.Add(item.number);
						logger.WriteLog("Already claimed in the queue, not sent again = " + item.number);
						continue;
					}
					else
					{
						runOnce.Add(item.number);
						// 1.0.23: the cooldown and the daily count are written after a confirmed send (below), not here.
						bool IsError = false;
						sendNotOnWhatsApp = false;
						sendFailed = false;
						if (wASenderSingleTransModel.IsRotateMessages)
						{
							Random random = new Random();
							List<MesageModel> list = wASenderSingleTransModel.messages.Where((MesageModel x) => x != null).ToList();
							int index = random.Next(list.Count);
							MesageModel mesageModel = list[index];
							if (generalSettingsModel.browserType == 2)
							{
								writetrace("isAuthenticated 2 start---");
								isAuthenticated = await WPPHelper.isAuthenticated(wv);
								writetrace("isAuthenticated end ---");
								if (!isAuthenticated && await WPPHelper.isWPPinjected(wv))
								{
									isAuthenticated = true;
								}
								if (isAuthenticated && waStage != WaStage.Ready)
								{
									writetrace("findChatLongSync start---");
									bool flag2 = await WPPHelper.findChatLongSync(wv, item.number);
									writetrace("findChatLongSync end---");
									if (!flag2)
									{
										writetrace("findChatLongSync 2 start---");
										await WPPHelper.findChatLongSync(wv, item.number);
										writetrace("findChatLongSync 2 end---");
									}
								}
							}
							else if (generalSettingsModel.browserType == 1)
							{
								isAuthenticated = WAPIHelper.isAuthenticated(driver);
								if (isAuthenticated && !(await WAPIHelper.findChatLongSync(driver, item.number)))
								{
									await WAPIHelper.findChatLongSync(driver, item.number);
								}
							}
							try
							{
								if (isAuthenticated)
								{
									await SendMessageSync(mesageModel, isFirstMessage, item, wv);
								}
							}
							catch (Exception)
							{
								IsError = true;
							}
						}
						else
						{
							foreach (MesageModel mesageModel in wASenderSingleTransModel.messages.Where((MesageModel x) => x != null).ToList())
							{
								if (generalSettingsModel.browserType == 2)
								{
									writetrace("isAuthenticated 1558 start---");
									isAuthenticated = await WPPHelper.isAuthenticated(wv);
									writetrace("isAuthenticated end start---");
									if (!isAuthenticated && await WPPHelper.isWPPinjected(wv))
									{
										isAuthenticated = true;
									}
									if (isAuthenticated && waStage != WaStage.Ready && !(await WPPHelper.findChatLongSync(wv, item.number)))
									{
										await WPPHelper.findChatLongSync(wv, item.number);
									}
								}
								else if (generalSettingsModel.browserType == 1 && WAPIHelper.isAuthenticated(driver) && !(await WAPIHelper.findChatLongSync(driver, item.number)))
								{
									await WAPIHelper.findChatLongSync(driver, item.number);
								}
								try
								{
									if (generalSettingsModel.browserType == 1)
									{
										if (WAPIHelper.isAuthenticated(driver))
										{
											await SendMessageSync(mesageModel, isFirstMessage, item, wv);
										}
									}
									else if (generalSettingsModel.browserType == 2)
									{
										isAuthenticated = await WPPHelper.isAuthenticated(wv);
										if (!isAuthenticated && await WPPHelper.isWPPinjected(wv))
										{
											isAuthenticated = true;
										}
										if (isAuthenticated)
										{
											writetrace("SendMessageSync 1618 start---");
											await SendMessageSync(mesageModel, isFirstMessage, item, wv);
											writetrace("SendMessageSync 1618 end---");
										}
									}
								}
								catch (Exception)
								{
									IsError = true;
								}
							}
						}
						try
						{
							counter++;
							if (wASenderSingleTransModel.settings.delayAfterMessages == counter)
							{
								counter = 0;
								await control.WaitAsync(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterMessagesFrom * 1000, wASenderSingleTransModel.settings.delayAfterMessagesTo * 1000));
							}
						}
						catch (Exception ex7)
						{
							logger.WriteLog("1324=" + ex7.Message);
						}
						totalCounter++;
						if (!IsError)
						{
							int num6 = wASenderSingleTransModel.contactList.Count();
							_ = totalCounter * 100 / num6;
							item.sendStatusModel.isDone = true;
							item.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
							if (runMonitor.TextsFor(item).Count > 0)
							{
								// Confirmed sent: now the number enters cooldown and counts for this account's day.
								waSenderForm.SendGuardRecord(item.number, item.name, item.senderId);
								AccountRotation.Sent(rotation.FirstOrDefault(a => a.Id == item.senderId));
							}
						}
						else
						{
							int num7 = wASenderSingleTransModel.contactList.Count();
							_ = totalCounter * 100 / num7;
							item.sendStatusModel.isDone = true;
							item.sendStatusModel.sendStatusEnum = sendNotOnWhatsApp ? SendStatusEnum.ContactNotFound : SendStatusEnum.Failed;
						}
					}
					QueueAfter(queueIndex, item);
					updateGrid();
				}
			}
			catch (Exception ex8)
			{
				logger.WriteLog("1339=" + ex8.Message);
			}
		}
		return true;
	}

	private void writetrace(string p)
	{
		if (traceDebug)
		{
			Debug.WriteLine(p);
		}
	}

	private void updateGrid()
	{
		foreach (ContactModel contact in wASenderSingleTransModel.contactList)
		{
			if (contact.sendStatusModel.isDone && !contact.logged)
			{
				int index = gridStatus.Rows.Count - 1;
				gridStatus.Rows.Add();
				gridStatus.Rows[index].Cells[0].Value = contact.number;
				gridStatus.Rows[index].Cells[1].Value = contact.sendStatusModel.sendStatusEnum.ToString() + (contact.isFriendly ? (" - " + Strings.FriendlyNumber) : "");
				gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
				contact.logged = true;
			}
		}
		int num = wASenderSingleTransModel.contactList.Count();
		int num2 = wASenderSingleTransModel.contactList.Where((ContactModel x) => x.sendStatusModel.isDone).Count();
		double value = (double)num2 / (double)num * 100.0;
		int num3 = Convert.ToInt32(Math.Round(value, 0));
		lblPersentage.Text = num3 + "% " + Strings.Completed + " -- [" + num2 + "/" + num + "]";
	}

	[STAThread]
	private async void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		int counter = 0;
		int totalCounter = 0;
		logger.WriteLog("Starting");
		if (Config.SendingType == 0 || Config.SendingType != 1)
		{
			return;
		}
		try
		{
			logger.WriteLog("Checking IsWAPIInjected");
			bool isFirstMessage = true;
			if (generalSettingsModel.browserType == 2)
			{
				int swipeAccountAfterMessages = wASenderSingleTransModel.swipeAccountAfterMessages;
				int num = 0;
				int MinimumNumber = 0;
				foreach (ContactModel contact in wASenderSingleTransModel.contactList)
				{
					MinimumNumber = wASenderSingleTransModel.selectedAccounts.Min((ConnectedAccountModel x) => x.usedCount);
					ConnectedAccountModel connectedAccountModel = (from x in wASenderSingleTransModel.selectedAccounts
						orderby Convert.ToInt32(x.ID)
						where x.usedCount == MinimumNumber
						select x).FirstOrDefault();
					if (num < swipeAccountAfterMessages)
					{
						contact.senderName = connectedAccountModel.sessionName;
						contact.senderId = connectedAccountModel.ID;
						num++;
						continue;
					}
					MinimumNumber = 0;
					connectedAccountModel.usedCount++;
					MinimumNumber = wASenderSingleTransModel.selectedAccounts.Min((ConnectedAccountModel x) => x.usedCount);
					connectedAccountModel = (from x in wASenderSingleTransModel.selectedAccounts
						orderby Convert.ToInt32(x.ID)
						where x.usedCount == MinimumNumber
						select x).FirstOrDefault();
					contact.senderName = connectedAccountModel.sessionName;
					contact.senderId = connectedAccountModel.ID;
					num = 1;
				}
			}
			// 1.0.28: block list + opt-out list (YajesForm.SendExclusionsCurrent).
			foreach (ContactModel item in wASenderSingleTransModel.contactList)
			{
				bool isBlockListed = false;
				if (IsPaused)
				{
					control.Wait(0);
				}
				if (IsStopped)
				{
					return;
				}
				WebView2 wv = new WebView2();
				MainUC mainUC = null;
				if (generalSettingsModel.browserType == 1)
				{
					try
					{
						if (!WAPIHelper.IsWAPIInjected(driver))
						{
							_ = ProjectCommon.injectWapi(driver);
						}
					}
					catch (Exception ex)
					{
						logger.WriteLog("in Each-" + ex.Message);
					}
				}
				else if (generalSettingsModel.browserType == 2)
				{
					try
					{
						browser.Invoke((MethodInvoker)delegate
						{
							wv = Utils.GetWebViewById(browser, item.senderId);
							TabPage tabPageById = Utils.GetTabPageById(browser, item.senderId);
							if (tabPageById != null)
							{
								browser.tabControl1.SelectedTab = tabPageById;
							}
						});
						browser.Invoke((MethodInvoker)delegate
						{
							mainUC = Utils.GetMainUCId(browser, item.senderId);
						});
						if (!(await WPPHelper.isWPPinjectedAsync(wv)) && !mainUC._isWPPIJected)
						{
							await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
							mainUC._isWPPIJected = true;
							Thread.Sleep(1000);
						}
					}
					catch (Exception)
					{
					}
				}
				bool isNumberValid = !generalSettingsModel.filterNumbersBeforeSendingMessage || isSkippedNumberCHecking || item.sendStatusModel.sendStatusEnum == SendStatusEnum.Available;
				try
				{
					item.number = item.number.Replace("+", "");
					item.number = item.number.Replace(" ", "");
				}
				catch (Exception)
				{
				}
				string excludedReason = YajesForm.SendExclusionsCurrent().Reason(item.number);
				if (excludedReason.Length > 0)
				{
					isBlockListed = true;
					SendDiagnostics.Write("send", "skipped " + SendDiagnostics.Mask(item.number) + ": " + excludedReason);
				}
				try
				{
					if (item.number.EndsWith("@uid"))
					{
						isNumberValid = true;
					}
					if (item.number.StartsWith("55"))
					{
						if (generalSettingsModel.browserType == 1)
						{
							item.number = WAPIHelper.queryExists(driver, item.number);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							ContactModel contactModel = item;
							contactModel.number = await WPPHelper.queryExists(wv, item.number);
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
							contactModel.number = await WPPHelper.queryExists(wv, item.number);
						}
					}
					if (item.number.StartsWith("54"))
					{
						if (generalSettingsModel.browserType == 1)
						{
							item.number = WAPIHelper.queryExists(driver, item.number);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							ContactModel contactModel = item;
							contactModel.number = await WPPHelper.queryExists(wv, item.number);
						}
					}
				}
				catch (Exception)
				{
				}
				bool flag = true;
				if (isNumberValid && wASenderSingleTransModel.isSafeMode && !isBlockListed)
				{
					if (generalSettingsModel.browserType == 1)
					{
						flag = WAPIHelper.getChat(driver, item.number);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						flag = WPPHelper.getChat(wv, item.number);
					}
				}
				if (isBlockListed)
				{
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.BlockListed_Ignored;
					counter++;
					totalCounter++;
					int num2 = wASenderSingleTransModel.contactList.Count();
					int percentProgress = totalCounter * 100 / num2;
					worker.ReportProgress(percentProgress);
					continue;
				}
				if (!flag)
				{
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.SafeMode_Ignored;
					counter++;
					totalCounter++;
					int num3 = wASenderSingleTransModel.contactList.Count();
					int percentProgress2 = totalCounter * 100 / num3;
					worker.ReportProgress(percentProgress2);
					continue;
				}
				if (!isNumberValid)
				{
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.ContactNotFound;
					counter++;
					totalCounter++;
					int num4 = wASenderSingleTransModel.contactList.Count();
					int percentProgress3 = totalCounter * 100 / num4;
					worker.ReportProgress(percentProgress3);
					continue;
				}
				bool flag2 = false;
				if (wASenderSingleTransModel.IsRotateMessages)
				{
					Random random = new Random();
					List<MesageModel> list = wASenderSingleTransModel.messages.Where((MesageModel x) => x != null).ToList();
					int index = random.Next(list.Count);
					MesageModel mesageModel = list[index];
					if (generalSettingsModel.browserType == 2 && !WPPHelper.findChatLong(wv, item.number))
					{
						WPPHelper.findChatLong(wv, item.number);
					}
					try
					{
						SendMessage(mesageModel, isFirstMessage, item, wv);
					}
					catch (Exception)
					{
						flag2 = true;
					}
				}
				else
				{
					foreach (MesageModel item2 in wASenderSingleTransModel.messages.Where((MesageModel x) => x != null).ToList())
					{
						if (generalSettingsModel.browserType == 2 && !WPPHelper.findChatLong(wv, item.number))
						{
							WPPHelper.findChatLong(wv, item.number);
						}
						try
						{
							SendMessage(item2, isFirstMessage, item, wv);
						}
						catch (Exception)
						{
							flag2 = true;
						}
					}
				}
				try
				{
					counter++;
					if (wASenderSingleTransModel.settings.delayAfterMessages == counter)
					{
						counter = 0;
						control.Wait(Utils.getRandom(wASenderSingleTransModel.settings.delayAfterMessagesFrom * 1000, wASenderSingleTransModel.settings.delayAfterMessagesTo * 1000));
					}
				}
				catch (Exception ex7)
				{
					logger.WriteLog("1324=" + ex7.Message);
				}
				totalCounter++;
				if (!flag2)
				{
					int num5 = wASenderSingleTransModel.contactList.Count();
					int percentProgress4 = totalCounter * 100 / num5;
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.Success;
					worker.ReportProgress(percentProgress4);
				}
				else
				{
					int num6 = wASenderSingleTransModel.contactList.Count();
					int percentProgress5 = totalCounter * 100 / num6;
					item.sendStatusModel.isDone = true;
					item.sendStatusModel.sendStatusEnum = SendStatusEnum.Failed;
					worker.ReportProgress(percentProgress5);
				}
			}
		}
		catch (Exception ex8)
		{
			logger.WriteLog("1339=" + ex8.Message);
		}
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		campaign_completed();
	}

	private async void campaign_completed()
	{
		ChangeCampStatus(CampaignStatusEnum.Finish);
		stopProgressbar();
		string text = AutomationCommon.GenerateReport(wASenderSingleTransModel);
		// The report is kept by the app and shown in the main window (Campaign results), not opened as a file.
		runMonitor.Finish();
		QueueFinish();
		waSenderForm.SaveCampaignRunReport(this);
		if (schedulesModel != null)
		{
			string camp_json_string = JsonConvert.SerializeObject(wASenderSingleTransModel);
			new SqLiteBaseRepository().UpdateScheduleCompleted(schedulesModel.Id, camp_json_string, text);
			waSenderForm.checkForPendingSchedules(forceRetart: true);
			if (!forceScheduleRun)
			{
				pgbar = new Progressbar();
				pgbar.Show();
				pgbar.materialLabel1.Text = Strings.PleaseWait;
				await Task.Delay(2000);
				Close();
				pgbar.Close();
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

	private void btnSTart_Click(object sender, EventArgs e)
	{
		OpenSendJournal();
		if (generalSettingsModel.filterNumbersBeforeSendingMessage)
		{
			oppUpFilter();
		}
		else
		{
			btnStartClick();
		}
	}

	// Checking the numbers before sending now happens inside the campaign run page (RunSingle.Queue.cs), not in the old
	// Quick filter window.
	private void oppUpFilter()
	{
		StartPrecheck();
	}

	private async void btnStartClick()
	{
		logger.WriteLog("CLicked");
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
			try
			{
				IsStopped = false;
				WireControl();
				logger.WriteLog("worker.RunWorkerAsync");
				ChangeCampStatus(CampaignStatusEnum.Running);
				startProgressBar();
				await doStartWork();
				campaign_completed();
				return;
			}
			catch (Exception ex)
			{
				Utils.LogError("RunSingle", ex);
				Utils.showError(Strings.IsRTL() ? "تعذر بدء الحملة. يرجى المحاولة مرة أخرى." : "The campaign could not be started. Please try again.");
				return;
			}
		}
		if (campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			runMonitor.SetPaused(false);
			IsPaused = false;
			QueuePaused(false);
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
			foreach (ContactModel contact in wASenderSingleTransModel.contactList)
			{
				if (contact.sendStatusModel.isDone && !contact.logged)
				{
					int index = gridStatus.Rows.Count - 1;
					gridStatus.Rows.Add();
					gridStatus.Rows[index].Cells[0].Value = contact.number;
					gridStatus.Rows[index].Cells[1].Value = contact.sendStatusModel.sendStatusEnum.ToString() + (contact.isFriendly ? (" - " + Strings.FriendlyNumber) : "");
					gridStatus.FirstDisplayedScrollingRowIndex = gridStatus.RowCount - 1;
					contact.logged = true;
				}
			}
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

	private void materialButton1_Click(object sender, EventArgs e)
	{
		runMonitor.SetPaused(true);
		IsPaused = true;
		QueuePaused(true);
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

	private bool runInApp;

	private bool runReleased;

	CampaignRunMonitor ICampaignRunEngine.Monitor => runMonitor;

	bool ICampaignRunEngine.IsGroups => false;

	bool ICampaignRunEngine.IsScheduled => schedulesModel != null;

	string ICampaignRunEngine.CampaignName => wASenderSingleTransModel.CampaignName;

	InitStatusEnum ICampaignRunEngine.Connection => initStatusEnum;

	CampaignStatusEnum ICampaignRunEngine.Status => campaignStatusEnum;

	YajesBrowser ICampaignRunEngine.Browser => browser;

	SingleSettingModel ICampaignRunEngine.PaceSettings => wASenderSingleTransModel.settings;

	List<MesageModel> ICampaignRunEngine.Templates => wASenderSingleTransModel.messages == null ? new List<MesageModel>() : wASenderSingleTransModel.messages.ToList();

	void ICampaignRunEngine.AttachInApp(Action<YajesBrowser> presenter)
	{
		runInApp = true;
		runBrowserPresenter = presenter;
		// Invoke and the timers need a window handle; the window itself stays hidden.
		_ = Handle;
		RunSingle_Load(this, EventArgs.Empty);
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
		btnSTart_Click(this, EventArgs.Empty);
	}

	void ICampaignRunEngine.Pause()
	{
		if (campaignStatusEnum == CampaignStatusEnum.Running)
		{
			materialButton1_Click(this, EventArgs.Empty);
		}
		else if (campaignStatusEnum == CampaignStatusEnum.NotStarted && !runReleased && !IsFinishedRun())
		{
			// 1.0.23: also while connecting or checking the numbers: the check and the start hold until Resume.
			IsPaused = true;
			runMonitor.SetPaused(true);
			QueuePaused(true);
		}
	}

	void ICampaignRunEngine.Resume()
	{
		if (campaignStatusEnum == CampaignStatusEnum.Paused)
		{
			btnStartClick();
		}
		else if (IsPaused)
		{
			IsPaused = false;
			runMonitor.SetPaused(false);
			QueuePaused(false);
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

	private bool IsFinishedRun()
	{
		return campaignStatusEnum == CampaignStatusEnum.Finish || campaignStatusEnum == CampaignStatusEnum.Stopped;
	}

	bool ICampaignRunEngine.PauseHeld => IsPaused && !IsFinishedRun();

	string ICampaignRunEngine.Hold => dailyLimitStop ? "daily-limit" : runHold;

	/// <summary>1.0.23: per sending account: name, number, status, sent in this run, left today.</summary>
	List<CampaignRunAccount> ICampaignRunEngine.Accounts()
	{
		List<CampaignRunAccount> list = new List<CampaignRunAccount>();
		Dictionary<string, AccountProgress> progress = AccountProgressCached();
		Dictionary<string, int> pending = rotation.Count == 0 ? new Dictionary<string, int>() : AccountRotation.PendingByAccount((wASenderSingleTransModel.contactList ?? new List<ContactModel>()).Where(c => c != null).Select(c => new KeyValuePair<string, bool>(c.senderId ?? "", c.sendStatusModel != null && c.sendStatusModel.isDone)).ToList());
		foreach (RotationAccount account in rotation)
		{
			AccountState live = WhatsAppAccounts.StateOf(account.Id);
			progress.TryGetValue(account.Id, out AccountProgress done);
			list.Add(new CampaignRunAccount
			{
				Id = account.Id,
				Name = account.Name,
				Number = live?.Number ?? "",
				Status = live != null ? live.StatusName : "",
				Sent = Math.Max(account.Used, done?.Sent ?? 0),
				RemainingToday = account.Remaining == int.MaxValue ? -1 : account.Remaining,
				Failed = done?.Failed ?? 0,
				Delivered = done != null && done.Tracked > 0 ? done.Delivered : -1,
				Read = done != null && done.Tracked > 0 ? done.Read : -1,
				Pending = pending.TryGetValue(account.Id, out int waiting) ? waiting : 0
			});
		}
		return list;
	}

	private DateTime accountProgressAt = DateTime.MinValue;

	private Dictionary<string, AccountProgress> accountProgress = new Dictionary<string, AccountProgress>(StringComparer.Ordinal);

	/// <summary>1.0.23: per-account sent / failed / delivered / read from the queue, read at most every 4 seconds.</summary>
	private Dictionary<string, AccountProgress> AccountProgressCached()
	{
		if (rotation.Count == 0 || DateTime.UtcNow - accountProgressAt < TimeSpan.FromSeconds(4))
		{
			return accountProgress;
		}
		accountProgressAt = DateTime.UtcNow;
		try
		{
			accountProgress = SendQueue.Shared.ProgressByAccount(QueueId, runMonitor?.Id);
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun.AccountProgress", ex);
		}
		return accountProgress;
	}

	/// <summary>1.0.23: which account sends to this recipient. The planned one (switch every N) when it is confirmed
	/// connected and still has daily capacity, else the next ready account; a signed-out or restricted number is skipped,
	/// never waited on while another can send. False when every chosen number reached its daily limit (the run stops,
	/// the rest stays pending).</summary>
	private bool PickSender(ContactModel item)
	{
		if (!WhatsAppAccounts.IsContainer(browser))
		{
			// Old single window: only the daily limit (per number when known).
			if (waSenderForm.SendGuardDailyCapReached(string.IsNullOrEmpty(item.senderId) ? null : item.senderId))
			{
				StopForDailyLimit();
				return false;
			}
			return true;
		}
		if (rotation.Count == 0)
		{
			List<ConnectedAccountModel> chosen = (wASenderSingleTransModel.selectedAccounts ?? new List<ConnectedAccountModel>()).Where(a => a != null).ToList();
			foreach (ConnectedAccountModel account in chosen)
			{
				rotation.Add(new RotationAccount { Id = account.ID ?? "", Name = account.sessionName ?? "" });
			}
			if (rotation.Count == 0)
			{
				AccountState primary = WhatsAppAccounts.StateOf(WhatsAppAccounts.DefaultId());
				if (primary != null)
				{
					rotation.Add(new RotationAccount { Id = primary.Id, Name = primary.Name });
				}
			}
		}
		foreach (RotationAccount account in rotation)
		{
			AccountState live = WhatsAppAccounts.StateOf(account.Id);
			account.Ready = live != null && AccountStatusRules.CanSend(live.Status);
			account.Remaining = waSenderForm.SendGuardAccountRemaining(account.Id);
			account.SkipReason = live == null ? "deleted" : !account.Ready ? live.StatusName : account.Remaining <= 0 ? "daily limit" : "";
		}
		RotationAccount sender = AccountRotation.Pick(rotation, item.senderId);
		if (sender == null)
		{
			if (AccountRotation.Blocked(rotation) == "daily-limit")
			{
				StopForDailyLimit();
				return false;
			}
			// No account is connected right now: keep the planned one; the loop waits for it to sign in again (QR).
			return true;
		}
		if (!string.Equals(sender.Id, item.senderId, StringComparison.Ordinal))
		{
			RotationAccount planned = rotation.FirstOrDefault(a => a.Id == item.senderId);
			logger.WriteLog("Sender for " + item.number + ": " + sender.Name + " instead of " + (planned?.Name ?? "-") + " (" + (planned?.SkipReason ?? "") + ")");
			SendDiagnostics.Write("send", "recipient moved to account " + sender.Id + " (planned " + (item.senderId ?? "-") + ": " + (planned?.SkipReason ?? "") + ")");
		}
		item.senderId = sender.Id;
		item.senderName = sender.Name;
		return true;
	}

	private bool controlWired;

	/// <summary>Connects the run's waits to the Safety Center pause and to the run's stop flag (once).</summary>
	private void WireControl()
	{
		if (controlWired)
		{
			return;
		}
		controlWired = true;
		control.ExternalHold = () => waSenderForm != null && waSenderForm.SendGuardIsPaused();
		control.ExternalStop = () => runReleased || (IsStopped && campaignStatusEnum != CampaignStatusEnum.NotStarted) || runMonitor.StopRequested;
		control.HoldChanged += hold =>
		{
			runHold = hold;
			if (hold == "safety")
			{
				runProblem = Say("Sending is paused in the Safety Center. The campaign continues when you resume it there.", "الإرسال متوقف مؤقتًا من مركز الأمان. تستمر الحملة عند استئنافه من هناك.");
				runMonitor.SetPaused(true);
			}
			else if (hold == null)
			{
				if (runProblem != null && whatsAppWait == null)
				{
					runProblem = null;
				}
				if (!IsPaused)
				{
					runMonitor.SetPaused(false);
				}
			}
		};
	}

	private void StopForDailyLimit()
	{
		dailyLimitStop = true;
		runProblem = Say("Every chosen number reached its daily limit (Safety Center). The rest stays pending: resume it tomorrow from \"Campaign not finished\".", "بلغت كل الأرقام المختارة حدها اليومي (مركز الأمان). يبقى الباقي معلّقًا: استأنفه غدًا من «حملة لم تكتمل».");
		SendDiagnostics.Write("send", "daily limit reached on every chosen account: stopping for today, rest stays pending");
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
		try
		{
			logger.Complete();
		}
		catch (Exception)
		{
		}
		Dispose();
	}

	List<CampaignRunTarget> ICampaignRunEngine.Targets()
	{
		List<CampaignRunTarget> list = new List<CampaignRunTarget>();
		foreach (ContactModel contact in wASenderSingleTransModel.contactList ?? new List<ContactModel>())
		{
			if (contact == null)
			{
				continue;
			}
			list.Add(new CampaignRunTarget
			{
				Key = contact,
				Target = contact.number,
				Name = contact.name,
				Sender = contact.senderName,
				Done = contact.sendStatusModel != null && contact.sendStatusModel.isDone,
				Status = QueueInterrupted(contact) ? "Interrupted" : contact.sendStatusModel != null ? contact.sendStatusModel.sendStatusEnum.ToString() : ""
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(RunSingle));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.label4 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.label1 = new System.Windows.Forms.Label();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.lblPersentage = new System.Windows.Forms.Label();
		this.btnSTart = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialCard4 = new MaterialSkin.Controls.MaterialCard();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.ChatName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.pictureBox3 = new System.Windows.Forms.PictureBox();
		this.label8 = new System.Windows.Forms.Label();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.materialCard1.SuspendLayout();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard4.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.label4);
		this.materialCard1.Controls.Add(this.label3);
		this.materialCard1.Controls.Add(this.label2);
		this.materialCard1.Controls.Add(this.label1);
		this.materialCard1.Cursor = System.Windows.Forms.Cursors.Default;
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(12, 630);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(1029, 158);
		this.materialCard1.TabIndex = 0;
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
		this.label2.Size = new System.Drawing.Size(347, 17);
		this.label2.TabIndex = 3;
		this.label2.Text = "2) Don't use your WhatsApp Account if it's brand new.";
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(147, 64);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(632, 17);
		this.label1.TabIndex = 2;
		this.label1.Text = "1) Keep application open while sending messages and until all messages are sent from your mobile";
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(12, 106);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.Size = new System.Drawing.Size(1029, 130);
		this.materialCard2.TabIndex = 1;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(899, 57);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(836, 57);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.pictureBox1.Image = YajesPlus.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(21, 33);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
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
#if STORE_EDITION
		this.materialLabel2.Text = "";
#else
		this.materialLabel2.Text = "Initiate WhatsApp && Scane QR Code from yourr mobile";
#endif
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
		this.materialCard3.Location = new System.Drawing.Point(12, 250);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.Size = new System.Drawing.Size(1029, 130);
		this.materialCard3.TabIndex = 2;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = YajesPlus.Properties.Resources.icons8_private_24px2;
		this.materialButton2.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(544, 42);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(148, 36);
		this.materialButton2.TabIndex = 15;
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
		this.materialButton1.Location = new System.Drawing.Point(352, 42);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(148, 36);
		this.materialButton1.TabIndex = 14;
		this.materialButton1.Text = "Pause";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.lblPersentage.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblPersentage.AutoSize = true;
		this.lblPersentage.Location = new System.Drawing.Point(821, 79);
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
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard4.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard4.Controls.Add(this.gridStatus);
		this.materialCard4.Controls.Add(this.pictureBox3);
		this.materialCard4.Controls.Add(this.label8);
		this.materialCard4.Depth = 0;
		this.materialCard4.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard4.Location = new System.Drawing.Point(12, 393);
		this.materialCard4.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard4.Size = new System.Drawing.Size(1029, 229);
		this.materialCard4.TabIndex = 3;
		this.gridStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridStatus.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridStatus.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.gridStatus.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridStatus.Columns.AddRange(this.ChatName, this.Status);
		this.gridStatus.Location = new System.Drawing.Point(148, 46);
		this.gridStatus.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.RowTemplate.Height = 24;
		this.gridStatus.Size = new System.Drawing.Size(859, 150);
		this.gridStatus.TabIndex = 10;
		this.ChatName.HeaderText = "ChatName";
		this.ChatName.Name = "ChatName";
		this.ChatName.ReadOnly = true;
		this.Status.HeaderText = "Status";
		this.Status.Name = "Status";
		this.Status.ReadOnly = true;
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
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 84);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1059, 16);
		this.progressBar1.TabIndex = 4;
		this.progressBar1.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1059, 804);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard4);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard1);
		base.Icon = global::YajesPlus.Strings.AppIcon;
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.Name = "RunSingle";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Run";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(RunForm_FormClosed);
		base.Load += new System.EventHandler(RunSingle_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard4.ResumeLayout(false);
		this.materialCard4.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).EndInit();
		base.ResumeLayout(false);
	}
}
