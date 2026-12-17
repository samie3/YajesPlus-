using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using Models;
using OfficeOpenXml;
using OpenQA.Selenium;
using YajesPlus.Alerts;
using YajesPlus.CustomInputs;
using YajesPlus.Models;
using WASender.Models;
using YajesPlus.Properties;
using WASender.enums;
using YajesPlus.AutoReply;
using WASender;

namespace YajesPlus;

public class BusinessExtractor : MyMaterialPopOp
{
	private CampaignStatusEnum campaignStatusEnum;

	private YajesBrowser browser;

	private WASenderSingleTransModel wASenderGroupTransModel;

	private NumberFilter numberFilter;

	private GeneralSettingsModel generalSettingsModel;

	private StatusNotifier _statusNotifier;

	private Timer timerInitChecker;

	private IWebDriver driver;

	private int retryAttempt;

	private IContainer components;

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

	private MaterialCard materialCard1;

	private Label lblRunStatus;

	private Label label7;

	private MaterialButton btnSTart;

	private MaterialCard materialCard2;

	private DataGridView gridStatus;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn ChatName;

	private DataGridViewTextBoxColumn Column2;

	private DataGridViewTextBoxColumn category;

	private DataGridViewTextBoxColumn desc;

	private DataGridViewTextBoxColumn email;

	private DataGridViewTextBoxColumn website;

	private Label label1;

	private MaterialButton materialButton1;

	private ProgressBar progressBar1;

	private SaveFileDialog savesampleExceldialog;

	private Label label2;

	private Label label3;

	public BusinessExtractor(WASenderSingleTransModel _wASenderGroupTransModel, NumberFilter _numberFilter)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		wASenderGroupTransModel = _wASenderGroupTransModel;
		numberFilter = _numberFilter;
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
		_statusNotifier = Utils.statusNotifier;
		_statusNotifier.OnUpdateStatus += OnStatusUpdate;
	}

	private void OnStatusUpdate(object sender, ProgressEventArgs e)
	{
		ChangeCampStatus(CampaignStatusEnum.Stopped);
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
		}
		catch (Exception ex2)
		{
			if (ex2.Message.Contains("session not created"))
			{
				DialogResult dialogResult = MessageBox.Show("Your Chrome Driver and Google Chrome Version Is not same, Click 'Yes botton' to Update it from Settings", "Error ", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Hand);
				if (dialogResult == DialogResult.Yes)
				{
					Hide();
					numberFilter.Show();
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

	private void initWABrowser()
	{
		retryAttempt = 0;
		if (Utils.waSenderBrowser != null)
		{
			browser = Utils.waSenderBrowser;
			return;
		}
		browser = new YajesBrowser();
		Utils.waSenderBrowser = browser;
		browser.Show();
	}

	private void BusinessExtractor_Load(object sender, EventArgs e)
	{
		initLanguages();
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
		materialCheckbox1.Checked = true;
		label2.Text = (from x in wASenderGroupTransModel.contactList.Where((ContactModel x) => x.isBusiness).ToList()
			select x.number).ToList().Count().ToString();
		if (generalSettingsModel.browserType == 1)
		{
			initWA();
		}
		else if (generalSettingsModel.browserType == 2)
		{
			initWABrowser();
		}
	}

	private void initLanguages()
	{
		Text = Strings.BusinessProfileExtractor;
		De.Text = Strings.DelaySettings;
		materialLabel3.Text = Strings.Wait;
		materialLabel5.Text = Strings.secondsafterevery;
		materialLabel6.Text = Strings.NumberCheck;
		btnSTart.Text = Strings.Start;
		label3.Text = Strings.TotalBusinessProfilestoExtract;
		label7.Text = Strings.Status;
		materialButton1.Text = Strings.Export;
		label1.Text = Strings.BusinessInstruction_1;
		gridStatus.Columns[0].HeaderText = "#";
		gridStatus.Columns[1].HeaderText = Strings.Number;
		gridStatus.Columns[2].HeaderText = Strings.BusinessName;
		gridStatus.Columns[3].HeaderText = Strings.Catagory;
		gridStatus.Columns[4].HeaderText = Strings.Description;
		gridStatus.Columns[5].HeaderText = Strings.EmailId;
		gridStatus.Columns[6].HeaderText = Strings.Website;
	}

	public void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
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

	private async void btnSTart_Click(object sender, EventArgs e)
	{
		if (campaignStatusEnum != CampaignStatusEnum.NotStarted)
		{
			return;
		}
		startProgressBar();
		ChangeCampStatus(CampaignStatusEnum.Running);
		List<string> source = (from x in wASenderGroupTransModel.contactList.Where((ContactModel x) => x.isBusiness).ToList()
			select x.number).ToList();
		List<IEnumerable<string>> chunks = source.Chunk(Convert.ToInt32(txtdelayAfterMessages.Text)).ToList();
		WebView2 wv = new WebView2();
		try
		{
			if (generalSettingsModel.browserType == 1)
			{
				WAPIHelper.IsWAPIInjected(driver);
			}
			else if (generalSettingsModel.browserType == 2)
			{
				browser.Invoke((MethodInvoker)delegate
				{
					wv = Utils.GetActiveWebView(browser);
				});
			}
		}
		catch (Exception)
		{
		}
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				_ = ProjectCommon.injectWapi(driver);
				await Task.Delay(1000);
			}
		}
		else if (generalSettingsModel.browserType == 2)
		{
			browser.Invoke((MethodInvoker)delegate
			{
				wv = Utils.GetActiveWebView(browser);
			});
			if (!(await WPPHelper.isWPPinjected(wv)))
			{
				await ProjectCommon.injectWapi(wv, Config.GetSysFolderPath());
				await Task.Delay(1000);
			}
		}
		int i = 1;
		foreach (IEnumerable<string> chunk in chunks)
		{
			if (generalSettingsModel.browserType == 1)
			{
				WAPIHelper.OpenAllChat(driver, chunk.ToList());
				await Task.Delay(1000);
				WAPIHelper.OpenAllChat(driver, chunk.ToList());
				await Task.Delay(1000);
			}
			else if (generalSettingsModel.browserType == 2)
			{
				await WPPHelper.openAllchat(wv, chunk.ToList());
				await Task.Delay(1000);
				await WPPHelper.openAllchat(wv, chunk.ToList());
				await Task.Delay(1000);
			}
			foreach (string item in chunk.ToList())
			{
				try
				{
					BusinessProfileModel businessProfileModel = null;
					if (generalSettingsModel.browserType == 1)
					{
						businessProfileModel = WAPIHelper.getBusinessProfileDetails(driver, item);
					}
					else if (generalSettingsModel.browserType == 2)
					{
						businessProfileModel = await WPPHelper.getBusinessProfile(wv, item);
					}
					if (businessProfileModel != null)
					{
						try
						{
							gridStatus.Rows.Add(i.ToString(), businessProfileModel.number, businessProfileModel.name, businessProfileModel.catagory, businessProfileModel.desc, businessProfileModel.email, businessProfileModel.website);
							i++;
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
			try
			{
				int random = Utils.getRandom(Convert.ToInt32(txtdelayAfterMessagesFrom.Text), Convert.ToInt32(txtdelayAfterMessagesTo.Text));
				await Task.Delay(TimeSpan.FromSeconds(random));
			}
			catch (Exception)
			{
			}
		}
		stopProgressbar();
		ChangeCampStatus(CampaignStatusEnum.Finish);
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (wASenderGroupTransModel == null)
		{
			return;
		}
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "Number_Filter_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy(AppFiles.PathOf("MemberListTemplate.xlsx"), text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = "Id";
			excelWorksheet.Cells[1, 2].Value = "Number";
			excelWorksheet.Cells[1, 3].Value = "Business Name";
			excelWorksheet.Cells[1, 4].Value = "Cagagory";
			excelWorksheet.Cells[1, 5].Value = "Description";
			excelWorksheet.Cells[1, 6].Value = "Email Id";
			excelWorksheet.Cells[1, 7].Value = "Website";
			int num = 0;
			foreach (DataGridViewRow item in (IEnumerable)gridStatus.Rows)
			{
				excelWorksheet.Cells[num + 2, 1].Value = ((item.Cells[0].Value != null) ? item.Cells[0].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 2].Value = ((item.Cells[1].Value != null) ? item.Cells[1].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 3].Value = ((item.Cells[2].Value != null) ? item.Cells[2].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 4].Value = ((item.Cells[3].Value != null) ? item.Cells[3].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 5].Value = ((item.Cells[4].Value != null) ? item.Cells[4].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 6].Value = ((item.Cells[5].Value != null) ? item.Cells[5].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 7].Value = ((item.Cells[6].Value != null) ? item.Cells[6].Value.ToString() : "");
				num++;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "BusinessProfiles.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(BusinessExtractor));
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel6 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessages = new YajesPlus.CustomInputs.Int32TextBox();
		this.materialLabel5 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesTo = new YajesPlus.CustomInputs.Int32TextBox();
		this.materialLabel4 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesFrom = new YajesPlus.CustomInputs.Int32TextBox();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.De = new System.Windows.Forms.Label();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.label2 = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.btnSTart = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.gridStatus = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ChatName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.category = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.desc = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.email = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.website = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.label1 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.materialCard3.SuspendLayout();
		this.materialCard1.SuspendLayout();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridStatus).BeginInit();
		base.SuspendLayout();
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
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(8, 102);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.Size = new System.Drawing.Size(988, 102);
		this.materialCard3.TabIndex = 14;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(11, 41);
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
		this.materialLabel6.Location = new System.Drawing.Point(562, 50);
		this.materialLabel6.Name = "materialLabel6";
		this.materialLabel6.Size = new System.Drawing.Size(108, 18);
		this.materialLabel6.TabIndex = 26;
		this.materialLabel6.Text = "Number Check";
		this.txtdelayAfterMessages.Location = new System.Drawing.Point(460, 48);
		this.txtdelayAfterMessages.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterMessages.Name = "txtdelayAfterMessages";
		this.txtdelayAfterMessages.Size = new System.Drawing.Size(83, 22);
		this.txtdelayAfterMessages.TabIndex = 25;
		this.txtdelayAfterMessages.Text = "100";
		this.materialLabel5.AutoSize = true;
		this.materialLabel5.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel5.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel5.Location = new System.Drawing.Point(271, 50);
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(141, 18);
		this.materialLabel5.TabIndex = 24;
		this.materialLabel5.Text = "seconds after every ";
		this.txtdelayAfterMessagesTo.Location = new System.Drawing.Point(219, 48);
		this.txtdelayAfterMessagesTo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterMessagesTo.Name = "txtdelayAfterMessagesTo";
		this.txtdelayAfterMessagesTo.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessagesTo.TabIndex = 23;
		this.txtdelayAfterMessagesTo.Text = "0";
		this.materialLabel4.AutoSize = true;
		this.materialLabel4.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel4.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel4.Location = new System.Drawing.Point(175, 48);
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(21, 18);
		this.materialLabel4.TabIndex = 22;
		this.materialLabel4.Text = "to";
		this.txtdelayAfterMessagesFrom.Location = new System.Drawing.Point(122, 48);
		this.txtdelayAfterMessagesFrom.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.txtdelayAfterMessagesFrom.Name = "txtdelayAfterMessagesFrom";
		this.txtdelayAfterMessagesFrom.Size = new System.Drawing.Size(44, 22);
		this.txtdelayAfterMessagesFrom.TabIndex = 21;
		this.txtdelayAfterMessagesFrom.Text = "0";
		this.materialLabel3.AutoSize = true;
		this.materialLabel3.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel3.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel3.Location = new System.Drawing.Point(55, 53);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(38, 18);
		this.materialLabel3.TabIndex = 20;
		this.materialLabel3.Text = "Wait";
		this.De.AutoSize = true;
		this.De.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.De.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.De.Location = new System.Drawing.Point(12, 14);
		this.De.Name = "De";
		this.De.Size = new System.Drawing.Size(102, 18);
		this.De.TabIndex = 19;
		this.De.Text = "Delay Settings";
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.label2);
		this.materialCard1.Controls.Add(this.label3);
		this.materialCard1.Controls.Add(this.btnSTart);
		this.materialCard1.Controls.Add(this.lblRunStatus);
		this.materialCard1.Controls.Add(this.label7);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(8, 216);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(988, 79);
		this.materialCard1.TabIndex = 15;
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.label2.AutoSize = true;
		this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.label2.Location = new System.Drawing.Point(395, 27);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(17, 17);
		this.label2.TabIndex = 14;
		this.label2.Text = "0";
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label3.AutoSize = true;
		this.label3.Location = new System.Drawing.Point(418, 28);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(152, 17);
		this.label3.TabIndex = 13;
		this.label3.Text = "Total Business Profiles";
		this.btnSTart.AutoSize = false;
		this.btnSTart.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnSTart.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnSTart.Depth = 0;
		this.btnSTart.HighEmphasis = true;
		this.btnSTart.Icon = YajesPlus.Properties.Resources.icons8_play_24px;
		this.btnSTart.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.btnSTart.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnSTart.Location = new System.Drawing.Point(18, 18);
		this.btnSTart.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnSTart.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnSTart.Name = "btnSTart";
		this.btnSTart.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnSTart.Size = new System.Drawing.Size(245, 36);
		this.btnSTart.TabIndex = 12;
		this.btnSTart.Text = "Start";
		this.btnSTart.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnSTart.UseAccentColor = false;
		this.btnSTart.UseVisualStyleBackColor = true;
		this.btnSTart.Click += new System.EventHandler(btnSTart_Click);
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(864, 28);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 11;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(801, 28);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 10;
		this.label7.Text = "Status";
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.gridStatus);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(8, 308);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(987, 345);
		this.materialCard2.TabIndex = 16;
		this.gridStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.gridStatus.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.gridStatus.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridStatus.Columns.AddRange(this.Column1, this.ChatName, this.Column2, this.category, this.desc, this.email, this.website);
		this.gridStatus.Location = new System.Drawing.Point(11, 16);
		this.gridStatus.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.gridStatus.Name = "gridStatus";
		this.gridStatus.RowTemplate.Height = 24;
		this.gridStatus.Size = new System.Drawing.Size(959, 306);
		this.gridStatus.TabIndex = 10;
		this.Column1.HeaderText = "#";
		this.Column1.Name = "Column1";
		this.ChatName.HeaderText = "Number";
		this.ChatName.Name = "ChatName";
		this.ChatName.ReadOnly = true;
		this.Column2.HeaderText = "Business Name";
		this.Column2.Name = "Column2";
		this.Column2.ReadOnly = true;
		this.category.HeaderText = "Category";
		this.category.Name = "category";
		this.category.ReadOnly = true;
		this.desc.HeaderText = "Description";
		this.desc.Name = "desc";
		this.desc.ReadOnly = true;
		this.email.HeaderText = "Email Id";
		this.email.Name = "email";
		this.email.ReadOnly = true;
		this.website.HeaderText = "Website";
		this.website.Name = "website";
		this.website.ReadOnly = true;
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(20, 732);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(826, 17);
		this.label1.TabIndex = 17;
		this.label1.Text = "Business Extractor takes only number who uses WhatsApp business account, It can grab all data of each numbes Business Profile";
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = YajesPlus.Properties.Resources.icons8_export_48px;
		this.materialButton1.Image = YajesPlus.Properties.Resources.icons8_linking_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(750, 673);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(245, 36);
		this.materialButton1.TabIndex = 18;
		this.materialButton1.Text = "Export";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(8, 83);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(986, 10);
		this.progressBar1.TabIndex = 19;
		this.progressBar1.Visible = false;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1012, 764);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Name = "BusinessExtractor";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "BusinessExtractor";
		base.Load += new System.EventHandler(BusinessExtractor_Load);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		this.materialCard2.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.gridStatus).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
