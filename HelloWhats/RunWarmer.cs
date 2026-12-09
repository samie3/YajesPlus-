#define DEBUG
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class RunWarmer : MyMaterialPopOp
{
	private WarmerModel warmerModel;

	private BackgroundWorker backgroundWorker1;

	private WaSenderBrowser waMultiInstance;

	public static bool IsRunning;

	private InitStatusEnum initStatusEnum;

	private CampaignStatusEnum campaignStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private int retryAttempt;

	private TestClass _testClass;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton materialButton1;

	private MaterialButton materialButton2;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn Column2;

	private DataGridViewTextBoxColumn Column3;

	private DataGridViewTextBoxColumn Column4;

	private Label lblInitStatus;

	private Label label5;

	private Label lblRunStatus;

	private Label label7;

	private MaterialButton btnInitWA;

	public RunWarmer(WarmerModel _warmerModel)
	{
		InitializeComponent();
		warmerModel = _warmerModel;
		_testClass = Utils.testClass;
		_testClass.OnUpdateStatus += _testClass_OnUpdateStatus;
		base.Icon = Strings.AppIcon;
	}

	private void _testClass_OnUpdateStatus(object sender, ProgressEventArgs e)
	{
		ChangeInitStatus(InitStatusEnum.Stopped);
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private async void materialButton1_Click(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else
		{
			if (campaignStatusEnum == CampaignStatusEnum.Running || campaignStatusEnum == CampaignStatusEnum.Paused)
			{
				return;
			}
			ChangeCampStatus(CampaignStatusEnum.Starting);
			List<WarmerContactModel> selectedAccountNames = warmerModel.SelectedAccountNames;
			warmerModel.SelectedAccountNames = new List<WarmerContactModel>();
			selectedAccountNames.Shuffle();
			warmerModel.SelectedAccountNames = selectedAccountNames;
			foreach (WarmerContactModel account in warmerModel.SelectedAccountNames)
			{
				foreach (TabPage tab in waMultiInstance.tabControl1.TabPages)
				{
					if (tab.Text == account.Name)
					{
						WebView2 vw = (WebView2)tab.Controls.Find("webView21", searchAllChildren: true)[0];
						if (!(await WPPHelper.isWPPinjected(vw)))
						{
							await ProjectCommon.injectWapi(vw, Config.GetSysFolderPath());
							await Task.Delay(500);
						}
						account.Number = await WPPHelper.getMyUserId(vw);
						account.webview = vw;
						account.tabPage = tab;
						break;
					}
				}
			}
			List<WarmerContactModel> source = warmerModel.SelectedAccountNames.Where((WarmerContactModel a) => a.webview == null).ToList();
			if (source.Any())
			{
				Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp + " " + string.Join(", ", source.Select((WarmerContactModel a) => a.Name)), Alert.enmType.Error);
				ChangeCampStatus(CampaignStatusEnum.Stopped);
				return;
			}
			List<WarmerContactModel> selectedAccountNames2 = warmerModel.SelectedAccountNames;
			int count = selectedAccountNames2.Count;
			for (int num = 0; num < count; num++)
			{
				int index = (num + 1) % count;
				selectedAccountNames2[num].toAccountId = selectedAccountNames2[index].ID;
			}
			backgroundWorker1 = new BackgroundWorker();
			backgroundWorker1.DoWork += backgroundWorker1_DoWork;
			IsRunning = true;
			ChangeCampStatus(CampaignStatusEnum.Running);
			backgroundWorker1.RunWorkerAsync();
		}
	}

	private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
	{
		BackgroundWorker backgroundWorker = sender as BackgroundWorker;
		e.Result = BackgroundProcessLogicMethod(backgroundWorker);
		if (backgroundWorker.CancellationPending)
		{
			e.Cancel = true;
		}
	}

	private async Task<int> BackgroundProcessLogicMethod(BackgroundWorker bw)
	{
		int result = 0;
		List<string> MessagesList = (from s in warmerModel.selectedText.Split('\n')
			where !string.IsNullOrWhiteSpace(s)
			select s).ToList();
		if (MessagesList.Count == 0)
		{
			Utils.showAlert(Strings.PleaseselctyourInputfile, Alert.enmType.Error);
			return 0;
		}
		while (IsRunning)
		{
			foreach (WarmerContactModel account in warmerModel.SelectedAccountNames)
			{
				if (account?.webview != null && !(await WPPHelper.isWPPinjectedAsync(account.webview)))
				{
					await ProjectCommon.injectWapi(account.webview);
				}
			}
			foreach (WarmerContactModel fromAccount in warmerModel.SelectedAccountNames)
			{
				if (!IsRunning)
				{
					continue;
				}
				if (warmerModel.warmmingMethod == 1)
				{
					WarmerContactModel toAccount = warmerModel.SelectedAccountNames.Where((WarmerContactModel x) => x.ID == fromAccount.toAccountId).FirstOrDefault();
					if (toAccount == null || fromAccount.webview == null || string.IsNullOrEmpty(toAccount.Number))
					{
						continue;
					}
					if (IsRunning)
					{
						Random random = new Random();
						int rInt = random.Next(warmerModel.delayFrom * 1000, warmerModel.delayTo * 1000);
						random = new Random();
						int index = random.Next(0, MessagesList.Count);
						string randomMessage = MessagesList[index];
						randomMessage = randomMessage.Replace("\r", "");
						try
						{
							waMultiInstance.tabControl1.Invoke((MethodInvoker)delegate
							{
								waMultiInstance.tabControl1.SelectedTab = fromAccount.tabPage;
							});
							await Task.Delay(400);
						}
						catch (Exception)
						{
						}
						await WPPHelper.SendMessageFullWithReply(fromAccount.webview, toAccount.Number, rInt, randomMessage);
						dataGridView1.Invoke((MethodInvoker)delegate
						{
							DateTime now = DateTime.Now;
							dataGridView1.Rows.Add(fromAccount.Name, toAccount.Name, now.Hour + ":" + now.Minute + ":" + now.Second, randomMessage);
							dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
						});
					}
					Random random2 = new Random();
					int millisecondsTimeout = random2.Next(warmerModel.delayFrom * 1000, warmerModel.delayTo * 1000);
					new Random();
					Thread.Sleep(millisecondsTimeout);
				}
				else
				{
					if (fromAccount.webview == null)
					{
						continue;
					}
					List<WarmerContactModel> list = warmerModel.SelectedAccountNames.Where((WarmerContactModel x) => x != fromAccount && x.webview != null && !string.IsNullOrEmpty(x.Number)).ToList();
					foreach (WarmerContactModel toAccount2 in list)
					{
						if (IsRunning)
						{
							Random random3 = new Random();
							int rInt = random3.Next(warmerModel.delayFrom * 1000, warmerModel.delayTo * 1000);
							random3 = new Random();
							int index2 = random3.Next(0, MessagesList.Count);
							string randomMessage2 = MessagesList[index2];
							try
							{
								waMultiInstance.tabControl1.Invoke((MethodInvoker)delegate
								{
									waMultiInstance.tabControl1.SelectedTab = fromAccount.tabPage;
								});
								await Task.Delay(400);
							}
							catch (Exception)
							{
							}
							await WPPHelper.SendMessageFull(fromAccount.webview, toAccount2.Number, rInt, randomMessage2);
							dataGridView1.Invoke((MethodInvoker)delegate
							{
								DateTime now = DateTime.Now;
								dataGridView1.Rows.Add(fromAccount.Name, toAccount2.Name, now.Hour + ":" + now.Minute + ":" + now.Second, randomMessage2);
								dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
							});
						}
						Random random4 = new Random();
						int millisecondsTimeout2 = random4.Next(warmerModel.delayFrom * 1000, warmerModel.delayTo * 1000);
						new Random();
						Thread.Sleep(millisecondsTimeout2);
						if (IsRunning)
						{
							Random random5 = new Random();
							int rInt = random5.Next(warmerModel.delayFrom * 1000, warmerModel.delayTo * 1000);
							random5 = new Random();
							int index3 = random5.Next(0, MessagesList.Count);
							string randomMessage3 = MessagesList[index3];
							try
							{
								waMultiInstance.tabControl1.Invoke((MethodInvoker)delegate
								{
									waMultiInstance.tabControl1.SelectedTab = toAccount2.tabPage;
								});
								await Task.Delay(400);
							}
							catch (Exception)
							{
							}
							await WPPHelper.SendMessageFull(toAccount2.webview, fromAccount.Number, rInt, randomMessage3);
							dataGridView1.Invoke((MethodInvoker)delegate
							{
								DateTime now = DateTime.Now;
								dataGridView1.Rows.Add(toAccount2.Name, fromAccount.Name, now.Hour + ":" + now.Minute + ":" + now.Second, randomMessage3);
								dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
							});
						}
						Random random6 = new Random();
						int millisecondsTimeout3 = random6.Next(warmerModel.delayFrom * 1000, warmerModel.delayTo * 1000);
						new Random();
						Thread.Sleep(millisecondsTimeout3);
					}
				}
			}
		}
		return result;
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		IsRunning = false;
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void RunWarmer_Load(object sender, EventArgs e)
	{
		initLanguages();
		if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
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
			WPPHelper.CheckExecutingAssembly();
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void initLanguages()
	{
		Text = Strings.Run + " " + Strings.Warmer;
		materialButton1.Text = Strings.Start;
		materialButton2.Text = Strings.Stop;
		btnInitWA.Text = Strings.ClicktoInitiate;
		label5.Text = Strings.Status;
		dataGridView1.Columns[0].HeaderText = Strings.From;
		dataGridView1.Columns[1].HeaderText = Strings.to;
		dataGridView1.Columns[2].HeaderText = Strings.Time;
		dataGridView1.Columns[3].HeaderText = Strings.Message;
		lblInitStatus.Text = Strings.NotInitialised;
		lblRunStatus.Text = Strings.NotStarted;
		label7.Text = Strings.Status;
	}

	private void initWABrowser()
	{
		ChangeInitStatus(InitStatusEnum.Initialising);
		retryAttempt = 0;
		if (Utils.waSenderBrowser != null)
		{
			waMultiInstance = Utils.waSenderBrowser;
		}
		List<ConnectedAccountModel> list = new List<ConnectedAccountModel>();
		foreach (WarmerContactModel selectedAccountName in warmerModel.SelectedAccountNames)
		{
			ConnectedAccountModel connectedAccountModel = new ConnectedAccountModel();
			connectedAccountModel.sessionName = selectedAccountName.Name;
			connectedAccountModel.ID = selectedAccountName.ID;
			list.Add(connectedAccountModel);
		}
		waMultiInstance = new WaSenderBrowser(list);
		Utils.waSenderBrowser = waMultiInstance;
		waMultiInstance.Show();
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

	public async void timerInitChecker_Tick(object sender, EventArgs e)
	{
		_ = 2;
		try
		{
			bool IsAllinitiated = false;
			List<bool> initList = new List<bool>();
			foreach (TabPage tabPage3 in waMultiInstance.tabControl1.TabPages)
			{
				WebView2 webView = (WebView2)tabPage3.Controls.Find("webView21", searchAllChildren: true)[0];
				initList.Add(await WPPHelper.isWaInited(webView));
			}
			if (initList.Where((bool x) => x).Count() == waMultiInstance.tabControl1.TabPages.Count)
			{
				IsAllinitiated = true;
			}
			if (!IsAllinitiated)
			{
				return;
			}
			timerInitChecker.Stop();
			foreach (TabPage tabPage4 in waMultiInstance.tabControl1.TabPages)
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

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		initWABrowser();
	}

	private void RunWarmer_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(RunWarmer));
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column3 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column4 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 156);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(822, 385);
		this.materialCard1.TabIndex = 0;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.Column2, this.Column3, this.Column4);
		this.dataGridView1.Location = new System.Drawing.Point(17, 17);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.ReadOnly = true;
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(788, 304);
		this.dataGridView1.TabIndex = 0;
		this.Column1.HeaderText = "From";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.Column2.HeaderText = "To";
		this.Column2.Name = "Column2";
		this.Column2.ReadOnly = true;
		this.Column3.HeaderText = "Time";
		this.Column3.Name = "Column3";
		this.Column3.ReadOnly = true;
		this.Column4.HeaderText = "Message";
		this.Column4.Name = "Column4";
		this.Column4.ReadOnly = true;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_close_window_24px;
		this.materialButton2.Location = new System.Drawing.Point(673, 575);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(166, 36);
		this.materialButton2.TabIndex = 2;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_play_24px;
		this.materialButton1.Location = new System.Drawing.Point(17, 575);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(166, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Start";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(715, 106);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 9;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(652, 106);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 8;
		this.label5.Text = "Status";
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(403, 585);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(91, 17);
		this.lblRunStatus.TabIndex = 11;
		this.lblRunStatus.Text = "Not Started";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(340, 585);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 10;
		this.label7.Text = "Status";
		this.btnInitWA.AutoSize = false;
		this.btnInitWA.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnInitWA.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInitWA.Depth = 0;
		this.btnInitWA.HighEmphasis = true;
		this.btnInitWA.Icon = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(17, 100);
		this.btnInitWA.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnInitWA.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInitWA.Size = new System.Drawing.Size(247, 36);
		this.btnInitWA.TabIndex = 12;
		this.btnInitWA.Text = "Click to Initiate";
		this.btnInitWA.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnInitWA.UseAccentColor = false;
		this.btnInitWA.UseVisualStyleBackColor = true;
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(856, 639);
		base.Controls.Add(this.btnInitWA);
		base.Controls.Add(this.lblRunStatus);
		base.Controls.Add(this.label7);
		base.Controls.Add(this.lblInitStatus);
		base.Controls.Add(this.label5);
		base.Controls.Add(this.materialButton2);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "RunWarmer";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Run Warmer";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(RunWarmer_FormClosing);
		base.Load += new System.EventHandler(RunWarmer_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
