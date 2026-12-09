#define DEBUG
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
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
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using OpenQA.Selenium;
using HelloWhats;
using HelloWhats.Model;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WaAutoReplyBot.Models;
using WaAutoReplyBot.enums;
using WASender;

namespace HelloWhats.AutoReply;

public class WaAutoReplyForm : MyMaterialForm
{
	private List<RuleTransactionModel> ruleTransactionModelList;

	private DataTable dtEmp;

	private InitStatusEnum initStatusEnum;

	private IWebDriver driver;

	private System.Windows.Forms.Timer timerInitChecker;

	private BackgroundWorker worker;

	private static bool IsRunning = false;

	private static string strLog = "";

	private System.Windows.Forms.Timer timerRunner;

	private WaSenderForm WaSenderForm;

	private Logger logger;

	private bool _AutoOpen;

	private GeneralSettingsModel generalSettingsModel;

	private WaSenderBrowser browser;

	private TestClass _testClass;

	private WebView2 wv;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private int retryAttempt;

	private static List<UnReadMessagesModel> staticUnreadModel;

	private bool IsReceiveLoginDataRegistered;

	private bool isWebViewRegistered;

	private IContainer components;

	private TableLayoutPanel tableLayoutPanel1;

	private MaterialCard materialCard1;

	private MaterialCard materialCard2;

	private Label materialLabel2;

	private Label materialLabel1;

	private MaterialButton materialButton2;

	private DataGridView gridRulesets;

	private TextBox txtLog;

	private MaterialCard materialCard3;

	private MaterialButton materialButton1;

	private MaterialButton materialButton4;

	private Label lblInitStatus;

	private Label label7;

	private Label label1;

	private Label label2;

	private Label label3;

	public WaAutoReplyForm(WaSenderForm _WaSenderForm, bool isAutoOpen = false)
	{
		logger = new Logger("AutoReplyBot");
		WaSenderForm = _WaSenderForm;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		generalSettingsModel = Config.GetSettings();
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
		isWebViewRegistered = false;
		IsReceiveLoginDataRegistered = false;
		ChangeInitStatus(InitStatusEnum.Stopped);
	}

	private async void WaitForReopen()
	{
		await Task.Delay(TimeSpan.FromHours(3.0));
		ReOpen();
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

	private void initTimer()
	{
		timerRunner = new System.Windows.Forms.Timer();
		timerRunner.Interval = 1000;
		timerRunner.Tick += timerRunnerChecker_Tick;
		timerRunner.Start();
	}

	public void timerRunnerChecker_Tick(object sender, EventArgs e)
	{
		txtLog.Text = strLog;
	}

	public static void WriteLogg(string msg)
	{
		strLog = msg + Environment.NewLine + strLog;
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		AddRule addRule = new AddRule(new RuleTransactionModel(), this);
		addRule.ShowDialog();
	}

	private void Form1_Load(object sender, EventArgs e)
	{
		init();
		initLanguage();
		if (_AutoOpen)
		{
			RunNow();
		}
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

	private void initLanguage()
	{
		Text = Strings.WhatsAppBot;
		materialLabel1.Text = Strings.Rules;
		materialButton2.Text = Strings.AddRule;
		label7.Text = Strings.Status;
		materialLabel2.Text = Strings.Log;
		materialButton1.Text = Strings.Start;
		materialButton4.Text = Strings.Stop;
		label2.Text = Strings.Note;
		label1.Text = Strings.MarkAllchatasread;
		lblInitStatus.Text = Strings.NotInitialised;
		label3.Text = Strings.Toeditaruledoubleclickonit;
	}

	private void init()
	{
		ruleTransactionModelList = new List<RuleTransactionModel>();
		dtEmp = new DataTable();
		dtEmp.Columns.Add(Strings.IsActive, typeof(bool));
		dtEmp.Columns.Add(Strings.UserInput, typeof(string));
		dtEmp.Columns.Add(Strings.Type, typeof(string));
		dtEmp.Columns.Add(Strings.Messages, typeof(string));
		gridRulesets.DataSource = dtEmp;
		gridRulesets.Columns[0].Width = 60;
		gridRulesets.Columns[0].ReadOnly = false;
		gridRulesets.Columns[1].ReadOnly = true;
		gridRulesets.Columns[2].ReadOnly = true;
		gridRulesets.Columns[3].ReadOnly = true;
		string text = JsonConvert.SerializeObject(ruleTransactionModelList);
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
		string path = Path.Combine(folderPath, "WaAutoreplyRules.json");
		if (!File.Exists(path))
		{
			return;
		}
		string value = File.ReadAllText(path);
		List<RuleTransactionModel> source = JsonConvert.DeserializeObject<List<RuleTransactionModel>>(value);
		foreach (RuleTransactionModel item in source.ToList())
		{
			AddRuleTRansaction(item);
		}
	}

	public void RemoveItem()
	{
		int rowIndex = gridRulesets.CurrentCell.RowIndex;
		ruleTransactionModelList.RemoveAt(rowIndex);
		dtEmp.Rows.RemoveAt(rowIndex);
	}

	public void HandleChieldEditMode()
	{
		try
		{
			int rowIndex = gridRulesets.CurrentCell.RowIndex;
			ruleTransactionModelList[rowIndex].IsEditMode = false;
		}
		catch (Exception)
		{
		}
	}

	public void AddRuleTRansaction(RuleTransactionModel _ruleTransactionModel, bool addtoTrans = true)
	{
		if (!_ruleTransactionModel.IsEditMode)
		{
			if (addtoTrans)
			{
				ruleTransactionModelList.Add(_ruleTransactionModel);
			}
			dtEmp.Rows.Add(true, _ruleTransactionModel.userInput, _ruleTransactionModel.operatorsEnum, _ruleTransactionModel.messages.Count());
		}
		else
		{
			int rowIndex = gridRulesets.CurrentCell.RowIndex;
			ruleTransactionModelList[rowIndex] = _ruleTransactionModel;
			ruleTransactionModelList[rowIndex].IsEditMode = false;
			dtEmp.Rows[rowIndex][1] = ruleTransactionModelList[rowIndex].userInput;
			dtEmp.Rows[rowIndex][2] = ruleTransactionModelList[rowIndex].operatorsEnum;
			dtEmp.Rows[rowIndex][3] = ruleTransactionModelList[rowIndex].messages.Count();
		}
	}

	private void gridRulesets_DoubleClick(object sender, EventArgs e)
	{
		int rowIndex = gridRulesets.CurrentCell.RowIndex;
		ruleTransactionModelList[rowIndex].IsEditMode = true;
		AddRule addRule = new AddRule(ruleTransactionModelList[rowIndex], this);
		addRule.ShowDialog();
	}

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
		if (_initStatus == InitStatusEnum.Initialised || _initStatus == InitStatusEnum.Initialising || _initStatus == InitStatusEnum.Started)
		{
			materialCard1.Enabled = false;
		}
		else
		{
			materialCard1.Enabled = true;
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
					IsRunning = true;
					worker.RunWorkerAsync();
					initTimer();
				}
				return;
			}
			catch (Exception)
			{
				if (retryAttempt == 5)
				{
					retryAttempt = 0;
					ChangeInitStatus(InitStatusEnum.Unable);
					timerInitChecker.Stop();
				}
				else
				{
					retryAttempt++;
					Debug.WriteLine("Retry attempt ." + retryAttempt);
					Thread.Sleep(1000);
				}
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
			if (!(await WPPHelper.isWaInitedHandled(activeWebView)))
			{
				return;
			}
			timerInitChecker.Stop();
			if (!isWebViewRegistered)
			{
				wv = new WebView2();
			}
			await Task.Delay(1000);
			browser.Invoke((MethodInvoker)delegate
			{
				if (!isWebViewRegistered)
				{
					wv = Utils.GetActiveWebView(browser);
					wv.CoreWebView2.WebMessageReceived += ReceiveLoginData;
					isWebViewRegistered = true;
				}
			});
			if (!(await WPPHelper.isWPPinjected(wv)))
			{
				await Task.Delay(1000);
			}
			if (!IsReceiveLoginDataRegistered)
			{
				WPPHelper.Registerpoll_response(wv);
				await Task.Delay(1000);
				WPPHelper.onNewMessage(wv);
				IsReceiveLoginDataRegistered = true;
			}
			ChangeInitStatus(InitStatusEnum.Initialised);
			initBackgroundWorker();
			Activate();
			IsRunning = true;
			worker.RunWorkerAsync();
			initTimer();
		}
		catch (Exception)
		{
			timerInitChecker.Stop();
			ChangeInitStatus(InitStatusEnum.Error_Click_on_Start);
		}
	}

	private void initBackgroundWorker()
	{
		worker = new BackgroundWorker();
		worker.WorkerReportsProgress = true;
		worker.WorkerSupportsCancellation = true;
		worker.DoWork += worker_DoWork;
		ChangeInitStatus(InitStatusEnum.Started);
	}

	private List<RuleTransactionModel> ExactStartsWith(List<RuleTransactionModel> _RuleTransactionModelList, string userInput)
	{
		List<RuleTransactionModel> list = new List<RuleTransactionModel>();
		foreach (RuleTransactionModel _RuleTransactionModel in _RuleTransactionModelList)
		{
			if (userInput.ToUpper().StartsWith(_RuleTransactionModel.userInput.ToUpper()))
			{
				list.Add(_RuleTransactionModel);
			}
		}
		return list;
	}

	private List<RuleTransactionModel> ExactEndsWith(List<RuleTransactionModel> _RuleTransactionModelList, string userInput)
	{
		List<RuleTransactionModel> list = new List<RuleTransactionModel>();
		foreach (RuleTransactionModel _RuleTransactionModel in _RuleTransactionModelList)
		{
			if (userInput.ToUpper().EndsWith(_RuleTransactionModel.userInput.ToUpper()))
			{
				list.Add(_RuleTransactionModel);
			}
		}
		return list;
	}

	private void ReceiveLoginData(object sender, CoreWebView2WebMessageReceivedEventArgs args)
	{
		if (!IsRunning)
		{
			return;
		}
		string webMessageAsJson = args.WebMessageAsJson;
		if (staticUnreadModel == null)
		{
			staticUnreadModel = new List<UnReadMessagesModel>();
		}
		PostMessageModel postMessageModel = JsonConvert.DeserializeObject<PostMessageModel>(webMessageAsJson);
		if (postMessageModel.type == "poll")
		{
			SelectedOptionModel selectedOptionModel = JsonConvert.DeserializeObject<SelectedOptionModel>(postMessageModel._data);
			IncommingMessageModel incommingMessageModel = new IncommingMessageModel();
			incommingMessageModel.body = selectedOptionModel.selectedOption;
			incommingMessageModel.from = selectedOptionModel.user;
			gotNewMessage(incommingMessageModel);
		}
		else if (postMessageModel.type == "newmsg")
		{
			IncommingMessageModel incommingMessageModel2 = JsonConvert.DeserializeObject<IncommingMessageModel>(postMessageModel._data);
			if (incommingMessageModel2.body != null && !incommingMessageModel2.id.fromMe && !incommingMessageModel2.id._serialized.Contains("@g.us"))
			{
				gotNewMessage(incommingMessageModel2);
			}
		}
	}

	private RuleTransactionModel checkContains(List<RuleTransactionModel> containsMessageList, string userInput)
	{
		bool flag = false;
		RuleTransactionModel result = new RuleTransactionModel();
		foreach (RuleTransactionModel containsMessage in containsMessageList)
		{
			if (userInput.Trim().ToUpper().Contains(containsMessage.userInput.Trim().ToUpper()))
			{
				result = containsMessage;
				flag = true;
			}
		}
		if (!flag)
		{
			result = null;
		}
		return result;
	}

	public static bool ContainsAll(string source, List<string> values)
	{
		return values.All((string x) => source.Contains(x));
	}

	public void gotNewMessage(IncommingMessageModel incommingMessageModel)
	{
		List<RuleTransactionModel> source = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.Exact).ToList();
		List<RuleTransactionModel> list = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.Contains).ToList();
		List<RuleTransactionModel> list2 = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.StartFrom).ToList();
		List<RuleTransactionModel> list3 = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.EndsWith).ToList();
		List<RuleTransactionModel> list4 = ruleTransactionModelList.Where((RuleTransactionModel x) => x.IsFallBack).ToList();
		List<IncommingMessageModel> list5 = new List<IncommingMessageModel>();
		incommingMessageModel.from = incommingMessageModel.from.Replace("@c.us", "");
		if (list5.Where((IncommingMessageModel x) => x.id._serialized == incommingMessageModel.id._serialized).Count() != 0)
		{
			return;
		}
		bool flag = false;
		RuleTransactionModel model = null;
		foreach (RuleTransactionModel item in list)
		{
			List<string> list6 = item.userInput.Split(',').ToList();
			foreach (string item2 in list6)
			{
				if (ContainsAll(incommingMessageModel.body.ToLower(), item2.ToLower().Trim().Split(' ')
					.ToList()))
				{
					flag = true;
					model = item;
				}
			}
		}
		string lastMessageText = incommingMessageModel.body;
		if (ExactStartsWith(list2, lastMessageText).Count() > 0)
		{
			RuleTransactionModel model2 = ExactStartsWith(list2, lastMessageText).LastOrDefault();
			sendMessage(model2, incommingMessageModel.from);
			list5.Add(incommingMessageModel);
			return;
		}
		if (ExactEndsWith(list3, lastMessageText).Count() > 0)
		{
			RuleTransactionModel model3 = ExactEndsWith(list3, lastMessageText).LastOrDefault();
			sendMessage(model3, incommingMessageModel.from);
			list5.Add(incommingMessageModel);
			return;
		}
		if (source.Where((RuleTransactionModel x) => x.userInput.ToUpper() == lastMessageText.ToUpper()).Count() > 0)
		{
			RuleTransactionModel model4 = source.Where((RuleTransactionModel x) => x.userInput.ToUpper() == lastMessageText.ToUpper()).LastOrDefault();
			sendMessage(model4, incommingMessageModel.from);
			list5.Add(incommingMessageModel);
			return;
		}
		if (flag)
		{
			sendMessage(model, incommingMessageModel.from);
			list5.Add(incommingMessageModel);
			return;
		}
		string[] source2 = lastMessageText.ToUpper().Split(' ');
		bool flag2 = false;
		foreach (RuleTransactionModel item3 in list)
		{
			if (source2.Contains(item3.userInput.ToUpper()))
			{
				sendMessage(item3, incommingMessageModel.from);
				list5.Add(incommingMessageModel);
				flag2 = true;
			}
		}
		if (!flag2 && list4.Count > 0)
		{
			RuleTransactionModel model5 = list4[Utils.getRandom(0, list4.Count() - 1)];
			sendMessage(model5, incommingMessageModel.from);
			list5.Add(incommingMessageModel);
		}
	}

	private async void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		List<RuleTransactionModel> exactMessageList = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.Exact).ToList();
		List<RuleTransactionModel> containsMessageList = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.Contains).ToList();
		List<RuleTransactionModel> startFromMessageList = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.StartFrom).ToList();
		List<RuleTransactionModel> endsWithFromMessageList = ruleTransactionModelList.Where((RuleTransactionModel x) => x.operatorsEnum == OperatorsEnum.EndsWith).ToList();
		List<RuleTransactionModel> fallbackMesageList = ruleTransactionModelList.Where((RuleTransactionModel x) => x.IsFallBack).ToList();
		List<UnReadMessagesModel> sendMessagesList = new List<UnReadMessagesModel>();
		while (IsRunning)
		{
			if (!isWebViewRegistered)
			{
				wv = new WebView2();
			}
			Thread.Sleep(1000);
			if (Config.SendingType != 1)
			{
				continue;
			}
			try
			{
				if (generalSettingsModel.browserType == 1 && !WAPIHelper.IsWAPIInjected(driver))
				{
					ProjectCommon.injectWapi(driver);
				}
				if (generalSettingsModel.browserType == 2)
				{
					try
					{
						browser.Invoke((MethodInvoker)delegate
						{
							if (!isWebViewRegistered)
							{
								wv = Utils.GetActiveWebView(browser);
								wv.CoreWebView2.WebMessageReceived += ReceiveLoginData;
								isWebViewRegistered = true;
							}
						});
						if (!(await WPPHelper.isWPPinjectedAsync(wv)))
						{
							await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
							Thread.Sleep(1000);
						}
						if (!IsReceiveLoginDataRegistered)
						{
							WPPHelper.Registerpoll_response(wv);
							Thread.Sleep(1000);
							WPPHelper.onNewMessage(wv);
							IsReceiveLoginDataRegistered = true;
						}
					}
					catch (Exception)
					{
					}
				}
				List<UnReadMessagesModel> list = new List<UnReadMessagesModel>();
				if (generalSettingsModel.browserType == 1)
				{
					list = WAPIHelper.GetAllUnreadMessages2(driver);
					list.AddRange(WAPIHelper._newMessagesBuffer(driver));
				}
				if (generalSettingsModel.browserType == 2)
				{
					list = WPPHelper.GetAllUnreadMessages2(wv);
				}
				if (staticUnreadModel != null)
				{
					list.AddRange(staticUnreadModel);
					staticUnreadModel = null;
				}
				foreach (UnReadMessagesModel item in list)
				{
					try
					{
						Thread.Sleep(1000);
						if ((sendMessagesList.Where((UnReadMessagesModel x) => x.id == item.id).Count() != 0 && !item.isPoll) || item.body == null)
						{
							continue;
						}
						string lastMessageText = item.body;
						RuleTransactionModel ruleTransactionModel = checkContains(containsMessageList, lastMessageText);
						logger.WriteLog("lastMessageText = " + lastMessageText);
						if (ExactStartsWith(startFromMessageList, lastMessageText).Count() > 0)
						{
							logger.WriteLog("Match with ExactStartsWith");
							RuleTransactionModel model = ExactStartsWith(startFromMessageList, lastMessageText).LastOrDefault();
							sendMessage(model, item.chatId);
							sendMessagesList.Add(item);
							continue;
						}
						if (ExactEndsWith(endsWithFromMessageList, lastMessageText).Count() > 0)
						{
							logger.WriteLog("Match with ExactEndsWith");
							RuleTransactionModel model2 = ExactEndsWith(endsWithFromMessageList, lastMessageText).LastOrDefault();
							sendMessage(model2, item.chatId);
							sendMessagesList.Add(item);
							continue;
						}
						if (exactMessageList.Where((RuleTransactionModel x) => x.userInput.ToUpper() == lastMessageText.ToUpper()).Count() > 0)
						{
							logger.WriteLog("Match with exactMessage");
							RuleTransactionModel model3 = exactMessageList.Where((RuleTransactionModel x) => x.userInput.ToUpper() == lastMessageText.ToUpper()).LastOrDefault();
							sendMessage(model3, item.chatId);
							sendMessagesList.Add(item);
							continue;
						}
						if (ruleTransactionModel != null)
						{
							logger.WriteLog("Match with contains");
							containsMessageList.Where((RuleTransactionModel x) => x.userInput.ToUpper().Contains(lastMessageText.ToUpper())).LastOrDefault();
							sendMessage(ruleTransactionModel, item.chatId);
							sendMessagesList.Add(item);
							continue;
						}
						string[] source = lastMessageText.ToUpper().Split(' ');
						bool flag = false;
						foreach (RuleTransactionModel item2 in containsMessageList)
						{
							if (source.Contains(item2.userInput.ToUpper()))
							{
								sendMessage(item2, item.chatId);
								sendMessagesList.Add(item);
								flag = true;
							}
						}
						if (flag)
						{
							continue;
						}
						logger.WriteLog("Fallback");
						if (fallbackMesageList.Count > 0)
						{
							RuleTransactionModel model4 = fallbackMesageList[Utils.getRandom(0, fallbackMesageList.Count() - 1)];
							sendMessage(model4, item.chatId);
							sendMessagesList.Add(item);
							continue;
						}
						if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.markIsRead(driver, item.chatId);
							sendMessagesList.Add(item);
						}
						if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.markIsRead(wv, item.chatId);
							sendMessagesList.Add(item);
						}
					}
					catch (Exception ex2)
					{
						logger.WriteLog(ex2.Message);
						if (fallbackMesageList.Count() > 0)
						{
							logger.WriteLog("Fallback Found");
							RuleTransactionModel model5 = fallbackMesageList[Utils.getRandom(0, fallbackMesageList.Count() - 1)];
							sendMessage(model5, item.chatId);
							sendMessagesList.Add(item);
						}
						else
						{
							logger.WriteLog("Fallback not found");
						}
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private async void sendMessage(RuleTransactionModel model, string number = "")
	{
		if (Config.SendingType != 1 || model == null)
		{
			return;
		}
		foreach (MessageModel mesageModel in model.messages)
		{
			foreach (string file in mesageModel.Files)
			{
				byte[] inArray = File.ReadAllBytes(file);
				string text = Convert.ToBase64String(inArray);
				string text2 = MimeMapping.GetMimeMapping(file);
				string extension = Path.GetExtension(file);
				if (extension == ".mp4")
				{
					text2 = "video/mp4";
				}
				string text3 = "data:" + text2 + ";base64," + text;
				string fileName = file.Split('\\')[file.Split('\\').Length - 1];
				switch (extension)
				{
				case ".mp4":
					try
					{
						if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.SendVideo(driver, number, text3, "", fileName);
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendVideoAsync(wv, number, text3, "", fileName);
						}
					}
					catch (Exception ex2)
					{
						logger.WriteLog("Is Number Valid-" + ex2.Message);
					}
					break;
				default:
					if (!extension.Equals(".m4a", StringComparison.OrdinalIgnoreCase))
					{
						if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.SendAttachment(driver, number, text3, fileName, "");
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendAttachmentAsync(wv, number, text3, fileName, "");
						}
						Thread.Sleep(2000);
						break;
					}
					goto case ".ogg";
				case ".ogg":
				case ".mp3":
					text3 = ((!(extension == ".ogg") && !extension.Equals(".opus", StringComparison.OrdinalIgnoreCase)) ? text3.Replace("data:application/octet-stream;", "data:audio/mp3;") : text3.Replace("data:application/octet-stream;", "data:audio/ogg;codecs=opus;"));
					if (!text3.StartsWith("data:audio/", StringComparison.OrdinalIgnoreCase))
					{
						text3 = "data:audio/mp3;base64," + (text3.Contains(",") ? text3.Substring(text3.IndexOf(",") + 1) : text3);
					}
					try
					{
						if (generalSettingsModel.browserType == 1)
						{
							WAPIHelper.SendAudio(driver, number, text3, "");
						}
						else if (generalSettingsModel.browserType == 2)
						{
							WPPHelper.SendAudioAsync(wv, number, text3, "", null);
						}
					}
					catch (Exception ex)
					{
						logger.WriteLog("Send audio error: " + ex.Message);
					}
					break;
				}
			}
			string messageText = mesageModel.LongMessage ?? "";
			string text4 = null;
			if (messageText.Contains("[NAME]"))
			{
				text4 = ((generalSettingsModel.browserType != 1) ? (await WPPHelper.GetContactNameAsync(wv, number)) : WAPIHelper.GetContactName(driver, number));
			}
			string text5 = ProjectCommon.ReplaceKeyMarker(messageText, null, text4);
			Console.WriteLine("--------------------------------");
			Console.WriteLine("contactNameForName = " + text4);
			Console.WriteLine("messageText = " + messageText);
			Console.WriteLine("mesageModel.buttons = " + mesageModel.buttons);
			Console.WriteLine("mesageModel.polls = " + mesageModel.polls);
			Console.WriteLine("mesageModel.polls.Count() = " + mesageModel.polls.Count());
			if (mesageModel.polls != null && mesageModel.polls.Count() > 0)
			{
				foreach (PollModel poll in mesageModel.polls)
				{
					try
					{
						if (generalSettingsModel.browserType != 1 && generalSettingsModel.browserType == 2)
						{
							WPPHelper.sendCreatePollMessageToNumber(wv, number, poll);
						}
					}
					catch (Exception)
					{
					}
				}
			}
			if (mesageModel.buttons != null && mesageModel.buttons.Count() > 0)
			{
				if (generalSettingsModel.browserType == 1)
				{
					WAPIHelper.sendButtonWithMessage(driver, mesageModel, number, text5);
				}
				continue;
			}
			if (text5.Contains("http://") || text5.Contains("https://"))
			{
				if (generalSettingsModel.browserType == 1)
				{
					WAPIHelper.sendTextMessage(driver, number, text5);
				}
				else if (generalSettingsModel.browserType == 2)
				{
					WPPHelper.sendTextMessage(wv, number, text5);
				}
			}
			else if (generalSettingsModel.browserType == 1)
			{
				WAPIHelper.SendMessage(driver, number, text5);
			}
			else if (generalSettingsModel.browserType == 2)
			{
				WPPHelper.SendMessage(wv, number, text5);
			}
			Thread.Sleep(300);
			if (generalSettingsModel.browserType == 1)
			{
				WAPIHelper.sendSeen(driver, number);
			}
			else if (generalSettingsModel.browserType == 2)
			{
				WPPHelper.sendSeen(wv, number);
			}
		}
		if (!model.IsFallBack)
		{
			WriteLogg(number + "\t-- " + Strings.Match + " : \t" + model.operatorsEnum.ToString() + "\t-- " + Strings.ReplySend + "!");
		}
		else
		{
			WriteLogg(number + "\t-- " + Strings.NotMatch + " :\t --" + Strings.Fallback + " \t--" + Strings.ReplySend + "!");
		}
	}

	private async void RunNow()
	{
		if (ruleTransactionModelList.Count() <= 0)
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.PleaseaddRules, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
			return;
		}
		ChangeInitStatus(InitStatusEnum.Initialising);
		if (generalSettingsModel.browserType == 1)
		{
			try
			{
				_ = driver.WindowHandles;
			}
			catch (Exception)
			{
				Utils.Driver = null;
				driver = Utils.Driver;
			}
			try
			{
				Utils.SetDriver();
				driver = Utils.Driver;
				checkQRScanDone();
				return;
			}
			catch (Exception ex2)
			{
				logger.WriteLog("error=" + ex2.Message);
				ChangeInitStatus(InitStatusEnum.Unable);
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
					MaterialSnackBar materialSnackBar2 = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
					materialSnackBar2.Show(this);
				}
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
				return;
			}
		}
		if (generalSettingsModel.browserType != 2)
		{
			return;
		}
		try
		{
			initWABrowser();
		}
		catch (Exception)
		{
		}
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		RunNow();
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		if (initStatusEnum == InitStatusEnum.Initialised || initStatusEnum == InitStatusEnum.Started)
		{
			try
			{
				IsRunning = false;
				timerRunner.Stop();
				worker.CancelAsync();
			}
			catch (Exception)
			{
			}
			if (Utils.waSenderBrowser != null)
			{
				isWebViewRegistered = false;
				IsReceiveLoginDataRegistered = false;
				Utils.waSenderBrowser.Close();
			}
			ChangeInitStatus(InitStatusEnum.Stopped);
		}
	}

	private void WaAutoReplyForm_FormClosing(object sender, FormClosingEventArgs e)
	{
		try
		{
			string contents = JsonConvert.SerializeObject(ruleTransactionModelList);
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
			string path = Path.Combine(folderPath, "WaAutoreplyRules.json");
			if (!File.Exists(path))
			{
				File.Create(path).Close();
			}
			File.WriteAllText(path, contents);
		}
		catch (Exception)
		{
		}
		logger.Complete();
	}

	private void WaAutoReplyForm_FormClosed(object sender, FormClosedEventArgs e)
	{
		WaSenderForm.formReturn(success: true);
	}

	private void ReOpen()
	{
		Hide();
		Close();
		WaSenderForm.reEnableAutoReply();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(WaAutoReplyForm));
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.txtLog = new System.Windows.Forms.TextBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.gridRulesets = new System.Windows.Forms.DataGridView();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.label1 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.materialCard3.SuspendLayout();
		this.tableLayoutPanel1.SuspendLayout();
		this.materialCard2.SuspendLayout();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridRulesets).BeginInit();
		base.SuspendLayout();
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.lblInitStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialButton4);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(20, 483);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard3.Size = new System.Drawing.Size(1142, 112);
		this.materialCard3.TabIndex = 1;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(81, 64);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 11;
		this.lblInitStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(18, 64);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 10;
		this.label7.Text = "Status";
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_manual_48px1;
		this.materialButton4.Location = new System.Drawing.Point(805, 65);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(308, 36);
		this.materialButton4.TabIndex = 2;
		this.materialButton4.Text = "Stop";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_start_24px;
		this.materialButton1.Location = new System.Drawing.Point(805, 14);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(307, 44);
		this.materialButton1.TabIndex = 0;
		this.materialButton1.Text = "Start";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.tableLayoutPanel1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel1.ColumnCount = 2;
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Controls.Add(this.materialCard2, 1, 0);
		this.tableLayoutPanel1.Controls.Add(this.materialCard1, 0, 0);
		this.tableLayoutPanel1.Location = new System.Drawing.Point(6, 15);
		this.tableLayoutPanel1.Name = "tableLayoutPanel1";
		this.tableLayoutPanel1.RowCount = 1;
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Size = new System.Drawing.Size(1170, 457);
		this.tableLayoutPanel1.TabIndex = 0;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.txtLog);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Depth = 0;
		this.materialCard2.Dock = System.Windows.Forms.DockStyle.Fill;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(599, 14);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(557, 429);
		this.materialCard2.TabIndex = 1;
		this.txtLog.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtLog.BackColor = System.Drawing.SystemColors.ButtonHighlight;
		this.txtLog.Location = new System.Drawing.Point(17, 49);
		this.txtLog.Multiline = true;
		this.txtLog.Name = "txtLog";
		this.txtLog.ReadOnly = true;
		this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
		this.txtLog.Size = new System.Drawing.Size(523, 363);
		this.txtLog.TabIndex = 2;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(17, 18);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(33, 18);
		this.materialLabel2.TabIndex = 1;
		this.materialLabel2.Text = "Log";
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.gridRulesets);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Depth = 0;
		this.materialCard1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(14, 14);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(557, 429);
		this.materialCard1.TabIndex = 0;
		this.gridRulesets.AllowUserToAddRows = false;
		this.gridRulesets.AllowUserToDeleteRows = false;
		this.gridRulesets.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridRulesets.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.gridRulesets.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
		this.gridRulesets.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridRulesets.GridColor = System.Drawing.SystemColors.ButtonHighlight;
		this.gridRulesets.Location = new System.Drawing.Point(17, 70);
		this.gridRulesets.MultiSelect = false;
		this.gridRulesets.Name = "gridRulesets";
		this.gridRulesets.RowTemplate.Height = 24;
		this.gridRulesets.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.gridRulesets.ShowEditingIcon = false;
		this.gridRulesets.Size = new System.Drawing.Size(522, 342);
		this.gridRulesets.TabIndex = 3;
		this.gridRulesets.DoubleClick += new System.EventHandler(gridRulesets_DoubleClick);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_add_24px1;
		this.materialButton2.Location = new System.Drawing.Point(306, 20);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(233, 36);
		this.materialButton2.TabIndex = 2;
		this.materialButton2.Text = "Add Rule";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(18, 18);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(46, 18);
		this.materialLabel1.TabIndex = 0;
		this.materialLabel1.Text = "Rules";
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label1.AutoSize = true;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(87, 613);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(516, 17);
		this.label1.TabIndex = 13;
		this.label1.Text = "Mark All chat as read from your Mobile WhatsApp Before starting BOT";
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(24, 613);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(38, 17);
		this.label2.TabIndex = 12;
		this.label2.Text = "Note";
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label3.AutoSize = true;
		this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label3.Location = new System.Drawing.Point(87, 644);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(206, 17);
		this.label3.TabIndex = 14;
		this.label3.Text = "To edit a rule, double-click on it";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(1182, 694);
		base.Controls.Add(this.label3);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.label2);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.tableLayoutPanel1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "WaAutoReplyForm";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "WhatsApp Bot";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(WaAutoReplyForm_FormClosing);
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(WaAutoReplyForm_FormClosed);
		base.Load += new System.EventHandler(Form1_Load);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		this.tableLayoutPanel1.ResumeLayout(false);
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridRulesets).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
