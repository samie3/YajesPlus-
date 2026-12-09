using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FluentValidation;
using FluentValidation.Results;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Win32;
using Microsoft.VisualBasic;
using Models;
using Newtonsoft.Json;
using OfficeOpenXml;
using HelloWhats.Alerts;
using HelloWhats.CustomInputs;
using HelloWhats.Model;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.Validators;
using WASender.enums;
using HelloWhats.AutoReply;
using HelloWhats.UI;
using WASender;

namespace HelloWhats;

public partial class WaSenderForm : MaterialForm
{
	private MaterialSkinManager materialSkinManager;

	private NavRail navRail;

	private DashboardPanel dashboardPanel;

	private TabPage tabDashboard;

	private TabButtonBar messageTabBar1;

	private TabButtonBar messageTabBar2;

	private string mainView = "contacts";

	private Label lblContactsEmpty;

	private Label lblMsgCount;

	private Label lblMsgCountGroup;

	public WASenderSingleTransModel wASenderSingleTransModel;

	public WASenderGroupTransModel wASenderGroupTransModel;

	private GeneralSettingsModel generalSettingsModel;

	private List<PollModel> pollModelList1;

	private List<PollModel> pollModelList2;

	private List<PollModel> pollModelList3;

	private List<PollModel> pollModelList4;

	private List<PollModel> pollModelList5;

	private List<PollModel> pollModelList6;

	private List<PollModel> pollModelList7;

	private List<PollModel> pollModelList8;

	private List<PollModel> pollModelList9;

	private List<PollModel> pollModelList10;

	private WebBrowser _browser1;

	private WebBrowser _browser2;

	private WebBrowser _browser3;

	private WebBrowser _browser4;

	private WebBrowser _browser5;

	private WebBrowser _browser6;

	private WebBrowser _browser7;

	private WebBrowser _browser8;

	private WebBrowser _browser9;

	private WebBrowser _browser10;

	private string ScheduleId = "";

	public SchedulesModel schedulesModel;

	private Progressbar pgbar;

	private List<ButtonHolderModel> buttonsModelList1;

	private List<ButtonHolderModel> buttonsModelList2;

	private List<ButtonHolderModel> buttonsModelList3;

	private List<ButtonHolderModel> buttonsModelList4;

	private List<ButtonHolderModel> buttonsModelList5;

	private List<ButtonHolderModel> buttonsModelList6;

	private List<ButtonHolderModel> buttonsModelList7;

	private List<ButtonHolderModel> buttonsModelList8;

	private List<ButtonHolderModel> buttonsModelList9;

	private List<ButtonHolderModel> buttonsModelList10;

	private IContainer components;

	private MaterialTabControl tabMain;

	private TabPage tabPage1;

	private TabPage tabPage2;

	private MainCard materialCard1;

	private DataGridView gridTargets;

	private Label materialLabel1;

	private Button btnUploadExcel;

	private Button btnDownloadSample;

	private MainCard materialCard2;

	private Label materialLabel2;

	private MaterialTabSelector materialTabSelector2;

	private MaterialTabControl materialTabControl2;

	private TabPage tabPage3;

	private TabPage tabPage4;

	private TabPage tabPage5;

	private TabPage tabPage6;

	private TabPage tabPage8;

	private MaterialMultiLineTextBox2 txtMsgOne;

	private Label lblSection;

	private SaveFileDialog savesampleExceldialog;

	private ToolTip toolTip1;

	private ImageList imageList2;

	private Label lblCount;

	private DataGridViewTextBoxColumn Number;

	private DataGridViewTextBoxColumn Column2;

	private GroupBox groupBox1;

	private Button btnAddFileOne;

	private GroupBox groupBox3;

	private Button btnAddFileThree;

	private MaterialMultiLineTextBox2 txtMsgThree;

	private GroupBox groupBox4;

	private Button btnAddFileFour;

	private MaterialMultiLineTextBox2 txtMsgFour;

	private GroupBox groupBox5;

	private Button btnAddFileFive;

	private MaterialMultiLineTextBox2 txtMsgFive;

	private GroupBox groupBox2;

	private Button btnAddFileTwo;

	private MaterialMultiLineTextBox2 txtMsgTwo;

	private MainCard materialCard3;

	private Label De;

	private Label materialLabel3;

	private Int32TextBox txtdelayAfterMessagesFrom;

	private Int32TextBox txtdelayAfterMessagesTo;

	private Label materialLabel4;

	private Label materialLabel6;

	private Int32TextBox txtdelayAfterMessages;

	private Label materialLabel5;

	private MaterialCheckbox materialCheckbox1;

	private Button btnStart;

	private Button materialButton1;

	private MainCard materialCard4;

	private Button materialButton2;

	private Button btnStartGroup;

	private Label materialLabel10;

	private Int32TextBox txtdelayAfterEveryMessageToGroup;

	private Label materialLabel11;

	private Int32TextBox txtdelayAfterEveryMessageFromGroup;

	private Label materialLabel12;

	private MaterialCheckbox materialCheckbox3;

	private MaterialCheckbox materialCheckbox4;

	private Label materialLabel13;

	private Int32TextBox txtdelayAfterMessagesGroup;

	private Label materialLabel14;

	private Int32TextBox txtdelayAfterMessagesToGroup;

	private Label materialLabel15;

	private Int32TextBox txtdelayAfterMessagesFromGroup;

	private Label materialLabel16;

	private Label materialLabel17;

	private MainCard materialCard5;

	private Label materialLabel18;

	private MaterialTabSelector materialTabSelector1;

	private MaterialTabControl materialTabControl1;

	private TabPage tabPage7;

	private GroupBox groupBox6;

	private Button materialButton4;

	private MaterialMultiLineTextBox2 txtMsgOneGroup;

	private TabPage tabPage9;

	private GroupBox groupBox7;

	private Button materialButton5;

	private MaterialMultiLineTextBox2 txtMsgTwoGroup;

	private TabPage tabPage10;

	private GroupBox groupBox8;

	private Button materialButton6;

	private MaterialMultiLineTextBox2 txtMsgTHreeGroup;

	private TabPage tabPage11;

	private GroupBox groupBox9;

	private Button materialButton7;

	private MaterialMultiLineTextBox2 txtMsgFourGroup;

	private TabPage tabPage12;

	private GroupBox groupBox10;

	private Button materialButton8;

	private MaterialMultiLineTextBox2 txtMsgFiveGroup;

	private MainCard materialCard6;

	private Label lblCountGroup;

	private Button btnDownloadSampleGroup;

	private Button btnUploadExcelGroup;

	private Label materialLabel19;

	private DataGridView gridTargetsGroup;

	private TabPage Tools;

	private ImageList imageListMainTabs;

	private Label materialLabel7;

	private Int32TextBox txtdelayAfterEveryMessageTo;

	private Label materialLabel8;

	private Int32TextBox txtdelayAfterEveryMessageFrom;

	private Label materialLabel9;

	private MaterialCheckbox materialCheckbox2;

	private Button materialButton13;

	private ContextMenuStrip contextMenuStrip1;

	private ToolStripMenuItem keyMarkersToolStripMenuItem;

	private ToolStripMenuItem randomNumberToolStripMenuItem;

	private Button materialButton14;

	private Label label1;

	private ContextMenuStrip contextMenuStrip2;

	private ContextMenuStrip contextMenuStrip3;

	private ToolStripMenuItem addCountryCodeToolStripMenuItem;

	private GroupBox groupBox11;

	private Panel panel1;

	private WebBrowser webBrowser1;

	private GroupBox groupBox12;

	private Panel panel2;

	private WebBrowser webBrowser2;

	private GroupBox groupBox13;

	private Panel panel3;

	private WebBrowser webBrowser3;

	private GroupBox groupBox14;

	private Panel panel4;

	private WebBrowser webBrowser4;

	private GroupBox groupBox15;

	private Panel panel5;

	private WebBrowser webBrowser5;

	private Button materialButton19;

	private ToolStripMenuItem importNumbersToolStripMenuItem;

	private Button materialButton20;

	private Button materialButton21;

	private Button materialButton22;

	private Button materialButton23;

	private DataGridView dataGridView1;

	private DataGridView dataGridView2;

	private DataGridView dataGridView3;

	private DataGridView dataGridView4;

	private DataGridView dataGridView5;

	private DataGridView dataGridView6;

	private DataGridView dataGridView7;

	private DataGridView dataGridView8;

	private DataGridView dataGridView9;

	private DataGridView dataGridView10;

	private ToolStripMenuItem addCaptionToolStripMenuItem;

	private GroupBox groupBox16;

	private Panel panel6;

	private Button materialButton26;

	private WebBrowser webBrowser6;

	private GroupBox groupBox17;

	private Panel panel7;

	private Button materialButton27;

	private WebBrowser webBrowser7;

	private GroupBox groupBox18;

	private Panel panel8;

	private Button materialButton28;

	private WebBrowser webBrowser8;

	private GroupBox groupBox19;

	private Panel panel9;

	private Button materialButton29;

	private WebBrowser webBrowser9;

	private GroupBox groupBox20;

	private Panel panel10;

	private Button materialButton30;

	private WebBrowser webBrowser10;

	private Button materialButton31;

	private Button materialButton34;

	private CheckBox chkDarkMode;

	private Button materialButton35;

	private Button btnAutoGMap;

	private ToolStripMenuItem removeDuplicatesToolStripMenuItem;

	private ToolStripMenuItem builtInVariableToolStripMenuItem;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn2;

	private DataGridViewTextBoxColumn GroupID;

	private DataGridViewTextBoxColumn CanSend;

	private ToolStripMenuItem deleteAllRowsToolStripMenuItem;

	private TableLayoutPanel tableLayoutPanel1;

	private TableLayoutPanel tableLayoutPanel2;

	private TableLayoutPanel tableLayoutPanel3;

	private TableLayoutPanel tableLayoutPanel4;

	private TableLayoutPanel tableLayoutPanel5;

	private Button button5;

	private Button button4;

	private Button button3;

	private Button button1;

	private Button button2;

	private Button button6;

	private Button button7;

	private Button button8;

	private ContextMenuStrip contextMenuStrip4;

	private ToolStripMenuItem toolStripMenuItem1;

	private ToolStripMenuItem locationToolStripMenuItem;

	private ToolStripMenuItem contactToolStripMenuItem;

	private ToolStripMenuItem audioRecordingToolStripMenuItem;

	private ToolStripMenuItem stickerToolStripMenuItem;

	private ToolStripMenuItem videoNoteToolStripMenuItem;

	private DataGridViewTextBoxColumn Column4;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn4;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn5;

	private DataGridViewCheckBoxColumn AttachWithMainMessage2;

	private DataGridViewTextBoxColumn Column5;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn6;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn7;

	private DataGridViewTextBoxColumn AttachWithMainMessage3;

	private DataGridViewTextBoxColumn Column6;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn8;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn9;

	private DataGridViewTextBoxColumn AttachWithMainMessage4;

	private DataGridViewTextBoxColumn Column7;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn10;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn11;

	private DataGridViewCheckBoxColumn ColumnC1;

	private DataGridViewTextBoxColumn Column8;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn12;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn13;

	private DataGridViewCheckBoxColumn ColumnS2;

	private DataGridViewTextBoxColumn Column9;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn14;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn15;

	private DataGridViewCheckBoxColumn ColumnS3;

	private DataGridViewTextBoxColumn Column10;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn16;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn17;

	private DataGridViewCheckBoxColumn ColumnS4;

	private DataGridViewTextBoxColumn Column11;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn18;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn19;

	private DataGridViewCheckBoxColumn ColumnS5;

	private DataGridViewTextBoxColumn Column12;

	private DataGridViewTextBoxColumn Column3;

	private DataGridViewTextBoxColumn dataGridViewTextBoxColumn3;

	private DataGridViewCheckBoxColumn AttachWithMainMessage1;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn SelectedFile;

	private DataGridViewTextBoxColumn Column13;

	private DataGridViewCheckBoxColumn AttachWithMainMessage;

	public List<string> tmpfriendlyNumbers { get; set; }

	public int tmpsendTofriendlyNumbersAfterMessages { get; set; }

	public WaSenderForm(string[] args)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		checkBrowserType();
		ValidatorOptions.LanguageManager.Enabled = false;
		dataGridView1.Columns[3].Visible = false;
		dataGridView2.Columns[3].Visible = false;
		dataGridView3.Columns[3].Visible = false;
		dataGridView4.Columns[3].Visible = false;
		dataGridView5.Columns[3].Visible = false;
		dataGridView6.Columns[3].Visible = false;
		dataGridView7.Columns[3].Visible = false;
		dataGridView8.Columns[3].Visible = false;
		dataGridView9.Columns[3].Visible = false;
		dataGridView10.Columns[3].Visible = false;
		LoadCustomTheme();
		ApplyModernLayout();
		buttonsModelList1 = new List<ButtonHolderModel>();
		buttonsModelList2 = new List<ButtonHolderModel>();
		buttonsModelList3 = new List<ButtonHolderModel>();
		buttonsModelList4 = new List<ButtonHolderModel>();
		buttonsModelList5 = new List<ButtonHolderModel>();
		buttonsModelList6 = new List<ButtonHolderModel>();
		buttonsModelList7 = new List<ButtonHolderModel>();
		buttonsModelList8 = new List<ButtonHolderModel>();
		buttonsModelList9 = new List<ButtonHolderModel>();
		buttonsModelList10 = new List<ButtonHolderModel>();
		pollModelList1 = new List<PollModel>();
		pollModelList2 = new List<PollModel>();
		pollModelList3 = new List<PollModel>();
		pollModelList4 = new List<PollModel>();
		pollModelList5 = new List<PollModel>();
		pollModelList6 = new List<PollModel>();
		pollModelList7 = new List<PollModel>();
		pollModelList8 = new List<PollModel>();
		pollModelList9 = new List<PollModel>();
		pollModelList10 = new List<PollModel>();
		_browser1 = webBrowser1;
		_browser2 = webBrowser2;
		_browser3 = webBrowser3;
		_browser4 = webBrowser4;
		_browser5 = webBrowser5;
		_browser6 = webBrowser6;
		_browser7 = webBrowser7;
		_browser8 = webBrowser8;
		_browser9 = webBrowser9;
		_browser10 = webBrowser10;
		setBrowserDefaultHtml(webBrowser1);
		setBrowserDefaultHtml(webBrowser2);
		setBrowserDefaultHtml(webBrowser3);
		setBrowserDefaultHtml(webBrowser4);
		setBrowserDefaultHtml(webBrowser5);
		setBrowserDefaultHtml(webBrowser6);
		setBrowserDefaultHtml(webBrowser7);
		setBrowserDefaultHtml(webBrowser8);
		setBrowserDefaultHtml(webBrowser9);
		setBrowserDefaultHtml(webBrowser10);
		_browser1.DocumentCompleted += browser1_DocumentCompleted;
		_browser2.DocumentCompleted += browser2_DocumentCompleted;
		_browser3.DocumentCompleted += browser3_DocumentCompleted;
		_browser4.DocumentCompleted += browser4_DocumentCompleted;
		_browser5.DocumentCompleted += browser5_DocumentCompleted;
		_browser6.DocumentCompleted += browser6_DocumentCompleted;
		_browser7.DocumentCompleted += browser7_DocumentCompleted;
		_browser8.DocumentCompleted += browser8_DocumentCompleted;
		_browser9.DocumentCompleted += browser9_DocumentCompleted;
		_browser10.DocumentCompleted += browser10_DocumentCompleted;
		try
		{
			if (args != null && args.Count() > 0)
			{
				ScheduleId = args[0].ToString();
			}
		}
		catch (Exception)
		{
		}
		base.Load += WaSenderForm_Load;
	}

	private void WaSenderForm_Load(object sender, EventArgs e)
	{
		try
		{
			List<string> list = new List<string>();
			list.Add("Green");
			list.Add(Strings.ScheduleChecker);
			list.Add(Strings.Running);
			list.Add(Strings.TryingtoruntheScheduleBut);
			list.Add(Strings.alreadyrunning);
			list.Add(Strings.IwillstayhereutillyourallSchedulesarecompleted);
			list.Add(Strings.Exit);
			list.Add(Strings.Days);
			list.Add(Strings.Hours);
			list.Add(Strings.Minutes);
			list.Add(Strings.NextSchedulein);
			list.Add(Application.StartupPath);
			string sCParamsFile = Config.getSCParamsFile();
			File.WriteAllText(sCParamsFile, JsonConvert.SerializeObject(list));
			Process[] processesByName = Process.GetProcessesByName("ScheduleChecker");
			if (processesByName.Length == 0)
			{
				string text = Path.Combine(Application.StartupPath, "ScheduleChecker.exe");
				if (File.Exists(text))
				{
					Process.Start(text);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void LoadCustomTheme()
	{
		try
		{
			CustomFormConfig customFormConfig = CustomFormConfig.LoadConfig();
			materialSkinManager = MaterialSkinManager.Instance;
			materialSkinManager.AddFormToManage(this);
			customFormConfig.ApplyToMaterialSkinManager(materialSkinManager);
			Text = (string.IsNullOrWhiteSpace(customFormConfig.AppName) ? "Yajes Plus" : customFormConfig.AppName);
			LoadCustomIcon();
		}
		catch (Exception)
		{
			materialSkinManager = Utils.SetColorScheme(materialSkinManager, this, ColorSchemeenum.Green);
			Text = "Yajes Plus";
		}
	}

	private void LoadCustomIcon()
	{
		try
		{
			string text = Path.Combine(Application.StartupPath, "icon.png");
			if (File.Exists(text))
			{
				using (Bitmap bitmap = new Bitmap(text))
				{
					IntPtr hicon = bitmap.GetHicon();
					base.Icon = Icon.FromHandle(hicon);
					return;
				}
			}
			base.Icon = Strings.AppIcon;
		}
		catch (Exception)
		{
			base.Icon = Strings.AppIcon;
		}
	}

	public void OpenCustomizationForm()
	{
		FrmCustomization frmCustomization = new FrmCustomization();
		if (frmCustomization.ShowDialog(this) == DialogResult.OK)
		{
			LoadCustomTheme();
		}
	}

	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		if (keyData == (Keys.N | Keys.Control))
		{
			OpenCustomizationForm();
			return true;
		}
		return base.ProcessCmdKey(ref msg, keyData);
	}

	private void setBrowserDefaultHtml(WebBrowser _WebBrowser)
	{
		_WebBrowser.DocumentText = Storage.DocumentHtmlString;
	}

	private void browser1_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser1.Document.Body.MouseDown += Body_MouseDown1;
	}

	private void browser2_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser2.Document.Body.MouseDown += Body_MouseDown2;
	}

	private void browser3_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser3.Document.Body.MouseDown += Body_MouseDown3;
	}

	private void browser4_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser4.Document.Body.MouseDown += Body_MouseDown4;
	}

	private void browser5_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser5.Document.Body.MouseDown += Body_MouseDown5;
	}

	private void browser6_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser6.Document.Body.MouseDown += Body_MouseDown6;
	}

	private void browser7_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser7.Document.Body.MouseDown += Body_MouseDown7;
	}

	private void browser8_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser8.Document.Body.MouseDown += Body_MouseDown8;
	}

	private void browser9_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser9.Document.Body.MouseDown += Body_MouseDown9;
	}

	private void browser10_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
	{
		_browser10.Document.Body.MouseDown += Body_MouseDown10;
	}

	private void Body_MouseDown1(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser1.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList1.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown2(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser2.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList2.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown3(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser3.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList3.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown4(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser4.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList4.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown5(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser5.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList5.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown6(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser6.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList6.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown7(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser7.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList7.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown8(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser8.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList8.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown9(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser9.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList9.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Body_MouseDown10(object sender, HtmlElementEventArgs e)
	{
		MouseButtons mouseButtonsPressed = e.MouseButtonsPressed;
		if (mouseButtonsPressed != MouseButtons.Left)
		{
			return;
		}
		HtmlElement elementFromPoint = _browser10.Document.GetElementFromPoint(e.ClientMousePosition);
		string btnId = elementFromPoint.GetAttribute("id");
		if (!(btnId != ""))
		{
			return;
		}
		try
		{
			PollModel pollModel = pollModelList10.Where((PollModel x) => x.id == btnId).FirstOrDefault();
			pollModel.editMode = true;
			AddPoll addPoll = new AddPoll(pollModel, this);
			addPoll.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	private void Form1_Load(object sender, EventArgs e)
	{
		_Config.KillChromeDriverProcess();
		SetBrowserEmulationMode();
		init();
		setTooltips();
		CHeckForActivation();
		lblSection.Hide();
		if (ScheduleId == "")
		{
			checkForPendingSchedules();
		}
		else
		{
			runSchedule();
		}
		checkForInternalUpdate();
		if (Strings.Blink_Version_Number_after_new_Version_available)
		{
			Blink();
		}
	}

	private void ShowPGBar(string msg = "")
	{
		pgbar = new Progressbar();
		if (msg != "" && msg != null)
		{
			pgbar.materialLabel1.Text = msg;
		}
		pgbar.Show();
	}

	private void hidePGBar()
	{
		pgbar.Close();
	}

	private async void checkForInternalUpdate()
	{
		_ = 2;
		try
		{
			await Task.Delay(1000);
			ServicePointManager.Expect100Continue = true;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
			Uri address = new Uri("https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/internalupdateversion.txt");
			WebClient webClient = new WebClient();
			string stream = await webClient.DownloadStringTaskAsync(address);
			if (generalSettingsModel.internalUpdateVersion == 0)
			{
				generalSettingsModel.internalUpdateVersion = Strings.CurrentInternalUpdateVersion;
			}
			if (generalSettingsModel.internalUpdateVersion >= Convert.ToInt32(stream))
			{
				return;
			}
			try
			{
				ShowPGBar(Strings.Takinganinternalupdates + ", " + Strings.PleaseWait);
				string UpdateFIle = Config.GetTempFolderPath() + "\\" + Guid.NewGuid().ToString() + ".zip";
				string extractPath = Config.WAPIFolderFolder();
				WebClient webClient2 = new WebClient();
				Uri address2 = new Uri("http://shivjagar.in/update.zip");
				await webClient2.DownloadFileTaskAsync(address2, UpdateFIle);
				ZipArchive val = ZipFile.Open(UpdateFIle, (ZipArchiveMode)0);
				DirectoryInfo directoryInfo = Directory.CreateDirectory(extractPath);
				string fullName = directoryInfo.FullName;
				foreach (ZipArchiveEntry entry in val.Entries)
				{
					string fullPath = Path.GetFullPath(Path.Combine(fullName, entry.FullName));
					if (!fullPath.StartsWith(fullName.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
					{
						throw new IOException("Trying to extract file outside of destination directory. See this link for more info: https://snyk.io/research/zip-slip-vulnerability");
					}
					if (entry.Name == "")
					{
						Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
					}
					else
					{
						entry.ExtractToFile(fullPath, overwrite: true);
					}
				}
				val.Dispose();
				File.Delete(UpdateFIle);
			}
			catch (Exception)
			{
			}
			try
			{
				generalSettingsModel = Config.GetSettings() ?? generalSettingsModel;
				generalSettingsModel.internalUpdateVersion = Convert.ToInt32(stream);
				string contents = JsonConvert.SerializeObject(generalSettingsModel, Formatting.Indented);
				string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
				if (!File.Exists(generalSettingsFilePath))
				{
					File.Create(generalSettingsFilePath).Close();
				}
				File.WriteAllText(generalSettingsFilePath, contents);
				MaterialSnackBar materialSnackBar = new MaterialSnackBar("Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d", Strings.OK, UseAccentColor: true);
				materialSnackBar.Show(this);
			}
			catch (Exception)
			{
			}
			hidePGBar();
		}
		catch (Exception)
		{
		}
	}

	public void runSceduleById(string _ScheduleId)
	{
		ScheduleId = _ScheduleId;
		runSchedule(forceScheduleRun: true);
	}

	private void runSchedule(bool forceScheduleRun = false)
	{
		schedulesModel = PCUtils.getScheduleById(ScheduleId);
		if (schedulesModel.Type == "SINGLE")
		{
			wASenderSingleTransModel = JsonConvert.DeserializeObject<WASenderSingleTransModel>(schedulesModel.JsonString);
			if (!Strings.EnableButtons)
			{
				wASenderSingleTransModel.buttonHolderModelList = null;
				foreach (MesageModel message in wASenderSingleTransModel.messages)
				{
					if (message != null && message.buttons != null)
					{
						message.buttons.Clear();
					}
				}
			}
			Task.Delay(1000).ContinueWith(delegate
			{
				bar();
			});
			RunSingle runSingle = new RunSingle(wASenderSingleTransModel, this, schedulesModel, forceScheduleRun);
			runSingle.Show();
		}
		if (schedulesModel.Type == "GROUP")
		{
			wASenderGroupTransModel = JsonConvert.DeserializeObject<WASenderGroupTransModel>(schedulesModel.JsonString);
			Task.Delay(1000).ContinueWith(delegate
			{
				bar();
			});
			RunGroup runGroup = new RunGroup(wASenderGroupTransModel, this, schedulesModel, forceScheduleRun);
			runGroup.Show();
		}
	}

	private async void Blink()
	{
		_ = 2;
		try
		{
			await Task.Delay(1000);
			ServicePointManager.Expect100Continue = true;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
			Uri address = new Uri("https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/productv.txt");
			WebClient webClient = new WebClient();
			string version = Utils.Base64Decode(await webClient.DownloadStringTaskAsync(address));
			Version version2 = new Version(version);
			Version version3 = new Version(Strings.SoftwareVersion);
			if (version2 > version3)
			{
				ToolTip toolTip = new ToolTip();
				toolTip.ToolTipIcon = ToolTipIcon.Info;
				toolTip.IsBalloon = true;
				toolTip.ShowAlways = true;
				toolTip.SetToolTip(label1, Strings.NewVersionAvailable + Environment.NewLine + Strings.Pleaseuselatestversionforseamless);
				while (true)
				{
					await Task.Delay(500);
					label1.BackColor = ((label1.BackColor == Color.Red) ? Color.Transparent : Color.Red);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void bar()
	{
		BeginInvoke((MethodInvoker)delegate
		{
			Hide();
		});
	}

	private static void SetBrowserEmulationMode()
	{
		try
		{
			string exeName = Path.GetFileName(Application.ExecutablePath);
			string regPath = @"Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION";
			using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(regPath))
			{
				if (key != null)
				{
					key.SetValue(exeName, 11001, Microsoft.Win32.RegistryValueKind.DWord);
				}
			}
			string regPath2 = @"Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_COMPAT_NAVIGATION_CONNECT";
			using (var key2 = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(regPath2))
			{
				if (key2 != null)
				{
					key2.SetValue(exeName, 11001, Microsoft.Win32.RegistryValueKind.DWord);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void OpenToolById(string toolId)
	{
		try
		{
			OpenToolSwitch(toolId);
		}
		catch (Exception ex)
		{
			Utils.LogError("Tools", ex);
			Utils.showAlert("This tool could not open: " + ex.Message, Alert.enmType.Error);
		}
	}

	private void OpenToolSwitch(string toolId)
	{
		switch (toolId)
		{
		case "GrabGroupMembers":
			OpenWebGroupMembersPage();
			break;
		case "GrabActiveGroupMembers":
			OpenTool(new GrabGroupActiveMembers(this), "Active Group Members");
			break;
		case "ContactListGrabber":
			OpenTool(new ContactGrabber(this), "Save My Contacts");
			break;
		case "GrabChatList":
			OpenTool(new GrabChatList(this), "Chat List Export");
			break;
		case "PollReport":
			OpenTool(new GetPollResults(this), "Poll Results");
			break;
		case "AutoGroupJoiner":
			OpenTool(new GroupsJoiner(this), "Group Joiner");
			break;
		case "GetWhatsAppGroupLinksfromweb":
			OpenTool(new GrabGroupLinks(this), "Find Group Links on the Web");
			break;
		case "GroupFinder":
			OpenTool(new GroupFinder(this), "Group Finder");
			break;
		case "BulkGroupGenerator":
			OpenTool(new GroupGenerator(this), "Create Groups in Bulk");
			break;
		case "BulkAddGroupMembers":
			OpenTool(new GroupMemberAdder(this), "Add Members in Bulk");
			break;
		case "GroupLinkVerify":
			OpenTool(new GroupLinkVerify(this), "Check Group Links");
			break;
		case "WhatsAppAutoreplyBot":
			OpenTool(new WaAutoReplyForm(this), "Auto Reply Bot");
			break;
		case "WhatsAppNumberFilter":
			OpenTool(new NumberFilter(this), "Number Checker");
			break;
		case "WhatsAppWarmer":
			OpenTool(new Warmer(this), "Account Warm-up");
			break;
		case "Scheduler":
			OpenTool(new AllSchedules(this), "Scheduled Sends");
			break;
		case "GoogleMagDataExtractor":
		case "AutoGMapExtract":
			OpenWebLeadsPage();
			break;
		case "WebsiteEmailMobileExtractor":
			OpenTool(new WebScrapper(this), "Website Contact Finder");
			break;
		case "SocialMediaExtractor":
			OpenTool(new SocialMediaExtractor(this), "Social Media Finder");
			break;
		case "GoogleContactCSVGenerator":
			OpenWebContactsCsvPage();
			break;
		case "WhatsAppWarmerGroup":
			OpenTool(new Warmer(this, _isGroupWarmer: true), "Group Warm-up");
			break;
		}
	}

	private void OpenTool(Form form, string title)
	{
		if (webShell != null)
		{
			webShell.Visible = false;
		}
		toolHost.Open(form, title);
		if (toastHost != null)
		{
			toastHost.BringToFront();
		}
	}

	private void OpenWebLeadsPage()
	{
		OpenWebPage("leads");
	}

	private void OpenWebContactsCsvPage()
	{
		OpenWebPage("contact-csv");
	}

	private void OpenWebGroupMembersPage()
	{
		OpenWebPage("group-members");
	}

	private void OpenWebPage(string route)
	{
		if (toolHost != null && toolHost.Visible)
		{
			toolHost.CloseCurrent();
		}
		if (webShell != null && !webShell.IsDisposed)
		{
			webShell.Visible = true;
			webShell.BringToFront();
			webShell.PostObject(new { type = "navigate", route });
		}
	}

	public void CHeckForActivation()
	{
	}

	private void setTooltips()
	{
		Utils.setTooltiop(btnDownloadSample, Strings.DownloadSample);
		Utils.setTooltiop(btnUploadExcel, Strings.UploadSampleExcel);
		Utils.setTooltiop(btnDownloadSampleGroup, Strings.DownloadSample);
		Utils.setTooltiop(btnUploadExcelGroup, Strings.UploadSampleExcel);
	}

	private void init()
	{
		materialCheckbox1.Checked = true;
		materialCheckbox2.Checked = true;
		materialCheckbox4.Checked = true;
		materialCheckbox3.Checked = true;
		defaultColorSchime();
		getSelectedLanguage();
		Strings.ApplyRTL(this);
		lblSection.Text = Strings.ContectSender;
		chkDarkMode.Visible = false;
		initLanguage();
	}

	public void CountryCOdeAdded(string code)
	{
		foreach (DataGridViewRow item in (IEnumerable)gridTargets.Rows)
		{
			if (!string.IsNullOrEmpty(Convert.ToString(item.Cells[0].Value)))
			{
				item.Cells[0].Value = code + item.Cells[0].Value;
			}
		}
	}

	private void getSelectedLanguage()
	{
		string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
		if (!File.Exists(generalSettingsFilePath))
		{
			File.Create(generalSettingsFilePath).Close();
		}
		this.generalSettingsModel = new GeneralSettingsModel();
		this.generalSettingsModel.selectedLanguage = Strings.selectedLanguage;
		try
		{
			string value = "";
			using (StreamReader streamReader = new StreamReader(generalSettingsFilePath))
			{
				value = streamReader.ReadToEnd();
			}
			GeneralSettingsModel generalSettingsModel = JsonConvert.DeserializeObject<GeneralSettingsModel>(value);
			if (generalSettingsModel != null)
			{
				this.generalSettingsModel = generalSettingsModel;
			}
			if (this.generalSettingsModel.selectedLanguage == null || this.generalSettingsModel.selectedLanguage == "")
			{
				this.generalSettingsModel.selectedLanguage = Strings.selectedLanguage;
			}
			Strings.selectedLanguage = Strings.NormalizeLanguage(this.generalSettingsModel.selectedLanguage);
		}
		catch (Exception)
		{
		}
	}

	private void initLanguage()
	{
		try
		{
			CustomFormConfig customFormConfig = CustomFormConfig.LoadConfig();
			Text = (string.IsNullOrWhiteSpace(customFormConfig.AppName) ? "Yajes Plus" : customFormConfig.AppName.Trim());
		}
		catch
		{
			Text = "Yajes Plus";
		}
		label1.Text = "Version " + new Version(Application.ProductVersion).ToString(3);
		tabMain.TabPages[0].Text = Strings.ContectSender;
		tabMain.TabPages[1].Text = Strings.GroupSender;
		tabMain.TabPages[2].Text = Strings.Tools;
		materialLabel1.Text = Strings.Target;
		materialLabel19.Text = Strings.Target;
		materialLabel10.Text = Strings.Target;
		btnUploadExcel.Text = Strings.UploadSampleExcel;
		btnDownloadSample.Text = Strings.DownloadSample;
		materialLabel2.Text = Strings.Messages;
		ApplyMessageTabLabels(materialTabControl2, messageTabBar2, materialCard2);
		groupBox1.Text = Strings.Attachments;
		groupBox2.Text = Strings.Attachments;
		groupBox3.Text = Strings.Attachments;
		groupBox4.Text = Strings.Attachments;
		groupBox5.Text = Strings.Attachments;
		groupBox11.Text = Strings.Polls;
		groupBox12.Text = Strings.Polls;
		groupBox13.Text = Strings.Polls;
		groupBox14.Text = Strings.Polls;
		groupBox15.Text = Strings.Polls;
		groupBox16.Text = Strings.Polls;
		groupBox17.Text = Strings.Polls;
		groupBox18.Text = Strings.Polls;
		groupBox19.Text = Strings.Polls;
		groupBox20.Text = Strings.Polls;
		Button materialButton = btnAddFileOne;
		Button materialButton2 = btnAddFileTwo;
		Button materialButton3 = btnAddFileThree;
		Button materialButton4 = btnAddFileFour;
		Button materialButton5 = btnAddFileFive;
		Button materialButton6 = this.materialButton4;
		Button materialButton7 = this.materialButton5;
		Button materialButton8 = this.materialButton6;
		Button materialButton9 = this.materialButton7;
		string text = (this.materialButton8.Text = Strings.AddAtachment);
		string text2 = (materialButton9.Text = text);
		string text4 = (materialButton8.Text = text2);
		string text6 = (materialButton7.Text = text4);
		string text8 = (materialButton6.Text = text6);
		string text10 = (materialButton5.Text = text8);
		string text12 = (materialButton4.Text = text10);
		string text14 = (materialButton3.Text = text12);
		string text16 = (materialButton2.Text = text14);
		materialButton.Text = text16;
		txtMsgOne.Hint = Strings.Yourfirstmessage;
		txtMsgTwo.Hint = Strings.YourSecondmessage;
		txtMsgThree.Hint = Strings.YourThirdmessage;
		txtMsgFour.Hint = Strings.YourFourthmessage;
		txtMsgFive.Hint = Strings.YourFifthmessage;
		txtMsgOneGroup.Hint = Strings.Yourfirstmessage;
		txtMsgTwoGroup.Hint = Strings.YourSecondmessage;
		txtMsgTHreeGroup.Hint = Strings.YourThirdmessage;
		txtMsgFourGroup.Hint = Strings.YourFourthmessage;
		txtMsgFiveGroup.Hint = Strings.YourFifthmessage;
		De.Text = Strings.DelaySettings;
		materialLabel3.Text = Strings.Wait;
		materialLabel9.Text = Strings.Wait;
		materialLabel5.Text = Strings.secondsafterevery;
		materialLabel4.Text = Strings.to;
		materialLabel8.Text = Strings.to;
		materialLabel6.Text = Strings.Messages;
		materialLabel7.Text = Strings.secondsbeforeeverymessage;
		materialButton1.Text = Strings.Clear;
		btnStart.Text = Strings.StartCampaign;
		contextMenuStrip1.Items[0].Text = Strings.AddKeyMarkers;
		contextMenuStrip1.Items[1].Text = Strings.RandomNumber;
		contextMenuStrip1.Items[2].Text = Strings.BuiltInVariable;
		btnUploadExcelGroup.Text = Strings.UploadSampleExcel;
		materialLabel1.Text = Strings.Target;
		gridTargetsGroup.Columns[0].HeaderText = Strings.GroupNames;
		gridTargets.Columns[0].HeaderText = Strings.Number;
		gridTargets.Columns[1].HeaderText = Strings.Name;
		btnDownloadSampleGroup.Text = "Sample Excel";
		materialLabel18.Text = Strings.Message;
		materialLabel2.Text = Strings.Message;
		ApplyMessageTabLabels(materialTabControl1, messageTabBar1, materialCard5);
		groupBox6.Text = Strings.Attachments;
		groupBox7.Text = Strings.Attachments;
		groupBox8.Text = Strings.Attachments;
		groupBox9.Text = Strings.Attachments;
		groupBox10.Text = Strings.Attachments;
		materialLabel17.Text = Strings.DelaySettings;
		materialLabel16.Text = Strings.Wait;
		materialLabel12.Text = Strings.Wait;
		materialLabel15.Text = Strings.to;
		materialLabel11.Text = Strings.to;
		materialLabel14.Text = Strings.secondsafterevery;
		materialLabel13.Text = Strings.Messages;
		materialLabel10.Text = Strings.secondsbeforeeverymessage;
		this.materialButton2.Text = Strings.Clear;
		btnStartGroup.Text = Strings.StartCampaign;
		addCountryCodeToolStripMenuItem.Text = Strings.AddCountryCode;
		importNumbersToolStripMenuItem.Text = Strings.CopyPasteNumber;
		removeDuplicatesToolStripMenuItem.Text = Strings.RemoveDuplicateNumbers;
		deleteAllRowsToolStripMenuItem.Text = Strings.DeleteAllRows;
		materialButton19.Text = Strings.AddPoll;
		materialButton20.Text = Strings.AddPoll;
		materialButton21.Text = Strings.AddPoll;
		materialButton22.Text = Strings.AddPoll;
		materialButton23.Text = Strings.AddPoll;
		materialButton26.Text = Strings.AddPoll;
		materialButton27.Text = Strings.AddPoll;
		materialButton28.Text = Strings.AddPoll;
		materialButton29.Text = Strings.AddPoll;
		materialButton30.Text = Strings.AddPoll;
		contextMenuStrip3.Items[0].Text = Strings.AddCaption;
		materialButton34.Text = Strings.Accounts;
		changeGridHeaders(dataGridView1);
		changeGridHeaders(dataGridView2);
		changeGridHeaders(dataGridView3);
		changeGridHeaders(dataGridView4);
		changeGridHeaders(dataGridView5);
		changeGridHeaders(dataGridView6);
		changeGridHeaders(dataGridView7);
		changeGridHeaders(dataGridView8);
		changeGridHeaders(dataGridView9);
		changeGridHeaders(dataGridView10);
		toolStripMenuItem1.Text = Strings.Media + "...";
		locationToolStripMenuItem.Text = Strings.Location + "...";
		contactToolStripMenuItem.Text = Strings.Contact + "...";
		audioRecordingToolStripMenuItem.Text = Strings.AudioRecording + "...";
		stickerToolStripMenuItem.Text = Strings.Sticker + "...";
		videoNoteToolStripMenuItem.Text = Strings.VideoNote + "...";
		ApplyMainScreenCopy();
		if (!Strings.EnableButtons)
		{
			remove_buttonsPanel(tableLayoutPanel1);
			remove_buttonsPanel(tableLayoutPanel2);
			remove_buttonsPanel(tableLayoutPanel3);
			remove_buttonsPanel(tableLayoutPanel4);
			remove_buttonsPanel(tableLayoutPanel5);
		}
	}

	private static void remove_buttonsPanel(TableLayoutPanel tableLayoutPanel2)
	{
		List<Control> source = (from x in tableLayoutPanel2.Controls.OfType<Control>()
			where tableLayoutPanel2.GetPositionFromControl(x).Column == 1
			select x).ToList();
		source.Select(delegate(Control c)
		{
			c.Visible = false;
			c = null;
			return c;
		}).ToList();
		tableLayoutPanel2.ColumnStyles[0].SizeType = SizeType.Percent;
		tableLayoutPanel2.ColumnStyles[0].Width = 100f;
	}

	private void changeGridHeaders(DataGridView dg)
	{
		dg.Columns[0].HeaderText = Strings.Type;
		dg.Columns[1].HeaderText = Strings._File;
		dg.Columns[2].HeaderText = Strings.Caption;
		dg.Columns[3].HeaderText = Strings.AttachWithMainMessage;
	}

	private void defaultColorSchime()
	{
		lblSection.BackColor = Color.Transparent;
		lblSection.ForeColor = Color.White;
		label1.BackColor = Color.Transparent;
		label1.ForeColor = Color.White;
	}

	private void tabMain_SelectedIndexChanged(object sender, EventArgs e)
	{
		if (tabMain.SelectedIndex == 0)
		{
			lblSection.Text = Strings.ContectSender;
		}
		if (tabMain.SelectedIndex == 1)
		{
			lblSection.Text = Strings.GroupSender;
		}
		if (tabMain.SelectedIndex == 2)
		{
			lblSection.Text = Strings.Tools;
		}
		if (tabMain.SelectedIndex == 3)
		{
			lblSection.Text = "Dashboard";
		}
		UpdatePageHeader();
	}

	private static string CountText(int count, string singular, string plural)
	{
		return count + " " + (count == 1 ? singular : plural);
	}

	private void chkDarkMode_CheckedChanged(object sender, EventArgs e)
	{
		defaultColorSchime();
	}

	private void btnDownloadSample_Click(object sender, EventArgs e)
	{
		savesampleExceldialog.FileName = "SingleSenderTemplate.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy("templets/SingleSenderTemplate.xlsx", savesampleExceldialog.FileName, overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	public void ReturnPasteNumber(List<string> numbers)
	{
		int num = gridTargets.Rows.Count - 1;
		for (int i = 0; i < numbers.Count(); i++)
		{
			try
			{
				gridTargets.Rows.Add();
				string text = numbers[i];
				text = text.Replace("+", "");
				text = text.Replace(" ", "");
				text = text.Replace(" ", "");
				gridTargets.Rows[num].Cells[0].Value = text;
				num++;
			}
			catch (Exception)
			{
			}
		}
		tabMain.SelectedIndex = 0;
	}

	private void btnUploadExcel_Click(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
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
			if (excelWorksheet == null || excelWorksheet.Dimension == null || excelWorksheet.Dimension.Rows < 2)
			{
				Utils.showAlert("No phone numbers found in this file.", Alert.enmType.Error);
				return;
			}
			int num = gridTargets.Rows.Count - 1;
			int columns = excelWorksheet.Dimension.Columns;
			if (columns > 2)
			{
				for (int i = 3; i <= columns; i++)
				{
					try
					{
						string headerText = excelWorksheet.Cells[1, i].Value.ToString();
						gridTargets.Columns.Add("NewColumn" + i, headerText);
					}
					catch (Exception)
					{
						string text = "";
					}
				}
			}
			for (int j = 1; j < excelWorksheet.Dimension.Rows; j++)
			{
				try
				{
					gridTargets.Rows.Add();
					string text2 = excelWorksheet.Cells[j + 1, 1].Value.ToString();
					try
					{
						text2 = text2.Replace("+", "");
						text2 = text2.Replace(" ", "");
						text2 = text2.Replace(" ", "");
						long num2 = Convert.ToInt64(text2);
					}
					catch (Exception)
					{
					}
					string value = "";
					try
					{
						value = excelWorksheet.Cells[j + 1, 2].Value.ToString();
					}
					catch (Exception)
					{
					}
					gridTargets.Rows[num].Cells[0].Value = text2;
					gridTargets.Rows[num].Cells[1].Value = value;
					try
					{
						if (columns > 1)
						{
							for (int k = 2; k <= columns; k++)
							{
								try
								{
									string value2 = excelWorksheet.Cells[j + 1, k].Value.ToString();
									gridTargets.Rows[num].Cells[k - 1].Value = value2;
								}
								catch (Exception)
								{
								}
							}
						}
					}
					catch (Exception)
					{
					}
				}
				catch (Exception)
				{
					string text3 = "";
				}
				num++;
			}
		}
		catch (Exception ex7)
		{
			Utils.showAlert(ex7.Message, Alert.enmType.Error);
		}
	}

	private void setCounter()
	{
		lblCount.Text = (gridTargets.Rows.Count - 1).ToString();
	}

	private void setCounterGroup()
	{
		lblCountGroup.Text = (gridTargetsGroup.Rows.Count - 1).ToString();
	}

	private void gridTargets_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
	{
		setCounter();
	}

	private void gridTargets_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
	{
		setCounter();
	}

	private void btnAddFileOne_Click_1(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void btnAddFileTwo_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void btnAddFileThree_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void btnAddFileFour_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void btnAddFileFive_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		clearAll();
	}

	public void clearAll()
	{
		gridTargets.Rows.Clear();
		if (gridTargets.Columns.Count > 2)
		{
			try
			{
				while (gridTargets.Columns.Count > 2)
				{
					gridTargets.Columns.Remove(gridTargets.Columns[gridTargets.Columns.Count - 1]);
				}
			}
			catch (Exception)
			{
			}
		}
		txtMsgOne.Text = "";
		txtMsgTwo.Text = "";
		txtMsgThree.Text = "";
		txtMsgFour.Text = "";
		txtMsgFive.Text = "";
		dataGridView1.Rows.Clear();
		dataGridView2.Rows.Clear();
		dataGridView3.Rows.Clear();
		dataGridView4.Rows.Clear();
		dataGridView5.Rows.Clear();
		webBrowser1.DocumentText = Storage.DocumentHtmlString;
		pollModelList1 = new List<PollModel>();
		webBrowser2.DocumentText = Storage.DocumentHtmlString;
		pollModelList2 = new List<PollModel>();
		webBrowser3.DocumentText = Storage.DocumentHtmlString;
		pollModelList3 = new List<PollModel>();
		webBrowser4.DocumentText = Storage.DocumentHtmlString;
		pollModelList4 = new List<PollModel>();
		webBrowser5.DocumentText = Storage.DocumentHtmlString;
		pollModelList5 = new List<PollModel>();
		schedulesModel = null;
		wASenderSingleTransModel = null;
		tmpfriendlyNumbers = null;
		tmpsendTofriendlyNumbersAfterMessages = 0;
	}

	private void btnStart_Click(object sender, EventArgs e)
	{
		ValidateControls();
	}

	private void ValidateControlsGroup(bool isValidateOnly = false)
	{
		if (wASenderGroupTransModel == null)
		{
			wASenderGroupTransModel = new WASenderGroupTransModel();
		}
		wASenderGroupTransModel.groupList = new List<GroupModel>();
		GroupModel groupModel = new GroupModel();
		for (int i = 0; i < gridTargetsGroup.Rows.Count; i++)
		{
			if (gridTargetsGroup.Rows[i].Cells[0].Value == null)
			{
				continue;
			}
			groupModel = new GroupModel();
			groupModel.Name = ((gridTargetsGroup.Rows[i].Cells[0].Value == null) ? "" : gridTargetsGroup.Rows[i].Cells[0].Value.ToString());
			groupModel.GroupId = ((gridTargetsGroup.Rows[i].Cells[1].Value == null) ? "" : gridTargetsGroup.Rows[i].Cells[1].Value.ToString());
			try
			{
				if (gridTargetsGroup.Rows[i].Cells[2].Value.ToString() == "True")
				{
					groupModel.CanSend = true;
				}
				else if (gridTargetsGroup.Rows[i].Cells[2].Value.ToString() == "False")
				{
					groupModel.CanSend = false;
				}
				else
				{
					groupModel.CanSend = null;
				}
			}
			catch (Exception)
			{
				groupModel.CanSend = null;
			}
			groupModel.sendStatusModel = new SendStatusModel
			{
				isDone = false
			};
			groupModel.validationFailures = new GroupModelValidator().Validate(groupModel).Errors;
			wASenderGroupTransModel.groupList.Add(groupModel);
		}
		wASenderGroupTransModel.settings = new SingleSettingModel();
		wASenderGroupTransModel.settings.delayAfterMessages = Convert.ToInt32(txtdelayAfterMessagesGroup.Text);
		wASenderGroupTransModel.settings.delayAfterMessagesFrom = Convert.ToInt32(txtdelayAfterMessagesFromGroup.Text);
		wASenderGroupTransModel.settings.delayAfterMessagesTo = Convert.ToInt32(txtdelayAfterMessagesToGroup.Text);
		wASenderGroupTransModel.settings.delayAfterEveryMessageFrom = Convert.ToInt32(txtdelayAfterEveryMessageFromGroup.Text);
		wASenderGroupTransModel.settings.delayAfterEveryMessageTo = Convert.ToInt32(txtdelayAfterEveryMessageToGroup.Text);
		wASenderGroupTransModel.settings.validationFailures = new SingleSettingModelValidator().Validate(wASenderGroupTransModel.settings).Errors;
		wASenderGroupTransModel.messages = new List<MesageModel>();
		wASenderGroupTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgOneGroup, dataGridView6, pollModelList6));
		wASenderGroupTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgTwoGroup, dataGridView7, pollModelList7));
		wASenderGroupTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgTHreeGroup, dataGridView8, pollModelList8));
		wASenderGroupTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgFourGroup, dataGridView9, pollModelList9));
		wASenderGroupTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgFiveGroup, dataGridView10, pollModelList10));
		wASenderGroupTransModel.validationFailures = new WASenderGroupTransModelValidator().Validate(wASenderGroupTransModel).Errors;
		if (showValidationErrorIfAnyGroup() && !isValidateOnly)
		{
			GroupLauncher groupLauncher = new GroupLauncher(wASenderGroupTransModel, this, schedulesModel);
			groupLauncher.ShowDialog();
		}
		dataGridView1.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
		dataGridView1.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
	}

	public void receiveFriendlyNumbersData(List<string> friendlyNumbers, int sendTofriendlyNumbersAfterMessages)
	{
		wASenderSingleTransModel.friendlyNumbers = friendlyNumbers;
		wASenderSingleTransModel.sendTofriendlyNumbersAfterMessages = sendTofriendlyNumbersAfterMessages;
	}

	private void ValidateControls(bool onlySave = false)
	{
		if (wASenderSingleTransModel == null)
		{
			wASenderSingleTransModel = new WASenderSingleTransModel();
		}
		wASenderSingleTransModel.contactList = new List<ContactModel>();
		for (int i = 0; i < gridTargets.Rows.Count; i++)
		{
			if (gridTargets.Rows[i].Cells[0].Value == null && gridTargets.Rows[i].Cells[1].Value == null)
			{
				continue;
			}
			ContactModel contactModel = new ContactModel
			{
				number = ((gridTargets.Rows[i].Cells[0].Value == null) ? "" : gridTargets.Rows[i].Cells[0].Value.ToString()),
				name = ((gridTargets.Rows[i].Cells[1].Value == null) ? "" : gridTargets.Rows[i].Cells[1].Value.ToString()),
				sendStatusModel = new SendStatusModel
				{
					isDone = false
				}
			};
			if (gridTargets.ColumnCount > 1)
			{
				contactModel.parameterModelList = new List<ParameterModel>();
				for (int j = 2; j <= gridTargets.ColumnCount; j++)
				{
					try
					{
						string parameterValue = gridTargets.Rows[i].Cells[j - 1].Value.ToString();
						string headerText = gridTargets.Columns[j - 1].HeaderText;
						ParameterModel parameterModel = new ParameterModel();
						parameterModel.ParameterName = headerText;
						parameterModel.ParameterValue = parameterValue;
						contactModel.parameterModelList.Add(parameterModel);
					}
					catch (Exception)
					{
					}
				}
			}
			contactModel.validationFailures = new ContactModelValidator().Validate(contactModel).Errors;
			wASenderSingleTransModel.contactList.Add(contactModel);
		}
		wASenderSingleTransModel.settings = new SingleSettingModel();
		wASenderSingleTransModel.settings.delayAfterMessages = Convert.ToInt32(txtdelayAfterMessages.Text);
		wASenderSingleTransModel.settings.delayAfterMessagesFrom = Convert.ToInt32(txtdelayAfterMessagesFrom.Text);
		wASenderSingleTransModel.settings.delayAfterMessagesTo = Convert.ToInt32(txtdelayAfterMessagesTo.Text);
		wASenderSingleTransModel.settings.delayAfterEveryMessageFrom = Convert.ToInt32(txtdelayAfterEveryMessageFrom.Text);
		wASenderSingleTransModel.settings.delayAfterEveryMessageTo = Convert.ToInt32(txtdelayAfterEveryMessageTo.Text);
		wASenderSingleTransModel.settings.validationFailures = new SingleSettingModelValidator().Validate(wASenderSingleTransModel.settings).Errors;
		wASenderSingleTransModel.messages = new List<MesageModel>();
		wASenderSingleTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgOne, dataGridView1, pollModelList1, buttonsModelList1));
		wASenderSingleTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgTwo, dataGridView2, pollModelList2, buttonsModelList2));
		wASenderSingleTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgThree, dataGridView3, pollModelList3, buttonsModelList3));
		wASenderSingleTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgFour, dataGridView4, pollModelList4, buttonsModelList4));
		wASenderSingleTransModel.messages.Add(CheckAndSendtoMessageModel(txtMsgFive, dataGridView5, pollModelList5, buttonsModelList5));
		foreach (MesageModel message in wASenderSingleTransModel.messages)
		{
			if (message != null)
			{
				message.validationFailures = new MesageModelValidator().Validate(message).Errors;
			}
		}
		wASenderSingleTransModel.validationFailures = new WASenderSingleTransModelValidator().Validate(wASenderSingleTransModel).Errors;
		wASenderSingleTransModel.friendlyNumbers = tmpfriendlyNumbers;
		wASenderSingleTransModel.sendTofriendlyNumbersAfterMessages = tmpsendTofriendlyNumbersAfterMessages;
		if (showValidationErrorIfAny() && !onlySave)
		{
			SingleLauncher singleLauncher = new SingleLauncher(wASenderSingleTransModel, this, schedulesModel);
			singleLauncher.ShowDialog();
		}
	}

	public void formReturn(bool success)
	{
		Show();
	}

	public void ImportNumbers(List<string> numbers)
	{
		gridTargets.Rows.Clear();
		int num = 0;
		foreach (string number in numbers)
		{
			gridTargets.Rows.Add();
			gridTargets.Rows[num].Cells[0].Value = number;
			num++;
		}
		tabMain.SelectedIndex = 0;
	}

	public void gmapDataReturn(List<GMapModel> gmapModel)
	{
		Show();
		gridTargets.Rows.Add();
		for (int i = 0; i < gmapModel.Where((GMapModel x) => x.mobilenumber != "" && x.mobilenumber != null).Count(); i++)
		{
			gridTargets.Rows.Add();
		}
		int num = 0;
		foreach (GMapModel item in gmapModel.Where((GMapModel x) => x.mobilenumber != "" && x.mobilenumber != null))
		{
			try
			{
				string mobilenumber = item.mobilenumber;
				mobilenumber = mobilenumber.Replace("+", "");
				mobilenumber = mobilenumber.Replace(" ", "");
				mobilenumber = mobilenumber.Replace(" ", "");
				gridTargets.Rows[num].Cells[0].Value = mobilenumber;
				num++;
			}
			catch (Exception)
			{
			}
		}
		tabMain.SelectedIndex = 0;
	}

	private bool showValidationErrorIfAnyGroup()
	{
		bool result = true;
		if (CheckValidationMessage(wASenderGroupTransModel.validationFailures))
		{
			if (CheckValidationMessage(wASenderGroupTransModel.settings.validationFailures))
			{
				for (int i = 0; i < wASenderGroupTransModel.groupList.Count(); i++)
				{
					if (CheckValidationMessage(wASenderGroupTransModel.groupList[i].validationFailures, Strings.RowNo + " - " + Convert.ToString(i + 1)))
					{
						string text = "";
						continue;
					}
					i = wASenderGroupTransModel.groupList.Count;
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

	private bool showValidationErrorIfAny()
	{
		bool result = true;
		if (CheckValidationMessage(wASenderSingleTransModel.validationFailures))
		{
			if (CheckValidationMessage(wASenderSingleTransModel.settings.validationFailures))
			{
				foreach (MesageModel message in wASenderSingleTransModel.messages)
				{
					if (message != null && !CheckValidationMessage(message.validationFailures))
					{
						result = false;
					}
				}
				for (int i = 0; i < wASenderSingleTransModel.contactList.Count(); i++)
				{
					if (CheckValidationMessage(wASenderSingleTransModel.contactList[i].validationFailures, Strings.RowNo + "- " + Convert.ToString(i + 1)))
					{
						string text = "";
						continue;
					}
					i = wASenderSingleTransModel.contactList.Count;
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
		Utils.showAlert((AdditionalMessage + " " + text).Trim(), Alert.enmType.Error);
		return false;
	}

	private MesageModel CheckAndSendtoMessageModel(MaterialMultiLineTextBox2 txtMsg, DataGridView list, List<PollModel> _pollModel = null, List<ButtonHolderModel> _buttons = null)
	{
		List<FilesModel> list2 = new List<FilesModel>();
		foreach (DataGridViewRow item in (IEnumerable)list.Rows)
		{
			try
			{
				FilesModel filesModel = (FilesModel)item.Tag;
				if (filesModel != null)
				{
					list2.Add(filesModel);
				}
			}
			catch (Exception)
			{
			}
		}
		if ((txtMsg.Text != null && txtMsg.Text != "") || list2.Count() > 0)
		{
			MesageModel mesageModel = new MesageModel();
			mesageModel.longMessage = txtMsg.Text;
			mesageModel.files = list2;
			if (_pollModel != null)
			{
				mesageModel.polls = _pollModel;
			}
			if (_buttons != null)
			{
				mesageModel.buttons = _buttons;
			}
			return mesageModel;
		}
		return null;
	}

	private void btnGroupDownloadExcel_Click(object sender, EventArgs e)
	{
		savesampleExceldialog.FileName = "GroupSenderTemplate.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy("GroupSenderTemplate.xlsx", savesampleExceldialog.FileName, overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void btnUploadExcelGroup_Click(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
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
			if (excelWorksheet == null || excelWorksheet.Dimension == null || excelWorksheet.Dimension.Rows < 2)
			{
				Utils.showAlert("No groups found in this file.", Alert.enmType.Error);
				return;
			}
			int num = gridTargetsGroup.Rows.Count - 1;
			for (int i = 1; i < excelWorksheet.Dimension.Rows; i++)
			{
				gridTargetsGroup.Rows.Add();
				gridTargetsGroup.Rows[num].Cells[0].Value = excelWorksheet.Cells[i + 1, 1].Value.ToString();
				gridTargetsGroup.Rows[num].Cells[1].Value = excelWorksheet.Cells[i + 1, 2].Value.ToString();
				try
				{
					gridTargetsGroup.Rows[num].Cells[2].Value = excelWorksheet.Cells[i + 1, 3].Value.ToString();
				}
				catch (Exception)
				{
				}
				num++;
			}
		}
		catch (Exception ex2)
		{
			Utils.showAlert(ex2.Message, Alert.enmType.Error);
		}
	}

	private void gridTargetsGroup_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
	{
		setCounterGroup();
	}

	private void gridTargetsGroup_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
	{
		setCounterGroup();
	}

	private void materialButton8_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void materialButton5_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void materialButton6_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void materialButton7_Click(object sender, EventArgs e)
	{
		open_atachment_contaxt_menu(sender);
	}

	private void btnStartGroup_Click(object sender, EventArgs e)
	{
		ValidateControlsGroup();
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		clearAllGroup();
	}

	public void clearAllGroup()
	{
		gridTargetsGroup.Rows.Clear();
		dataGridView6.Rows.Clear();
		dataGridView7.Rows.Clear();
		dataGridView8.Rows.Clear();
		dataGridView9.Rows.Clear();
		dataGridView10.Rows.Clear();
		txtMsgOneGroup.Text = "";
		txtMsgTwoGroup.Text = "";
		txtMsgTHreeGroup.Text = "";
		txtMsgFourGroup.Text = "";
		txtMsgFiveGroup.Text = "";
		wASenderGroupTransModel = null;
		schedulesModel = null;
	}

	private void materialButton13_Click(object sender, EventArgs e)
	{
		contextMenuStrip1.Show(materialButton13, new Point(0, materialButton13.Height));
	}

	private void keyMarkersToolStripMenuItem_Click(object sender, EventArgs e)
	{
		KeyMarker keyMarker = new KeyMarker(this);
		keyMarker.ShowDialog();
	}

	public void AddKeyMarker(string KeyMarker)
	{
		SingleInsertKeyParams(KeyMarker);
	}

	private void SingleInsertKeyParams(string paramVals)
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
			switch (materialTabControl2.SelectedIndex)
			{
			case 0:
				txtMsgOne.Text += paramVals;
				break;
			case 1:
				txtMsgTwo.Text += paramVals;
				break;
			case 2:
				txtMsgThree.Text += paramVals;
				break;
			case 3:
				txtMsgFour.Text += paramVals;
				break;
			case 4:
				txtMsgFive.Text += paramVals;
				break;
			}
			break;
		case 1:
			switch (materialTabControl1.SelectedIndex)
			{
			case 0:
				txtMsgOneGroup.Text += paramVals;
				break;
			case 1:
				txtMsgTwoGroup.Text += paramVals;
				break;
			case 2:
				txtMsgTHreeGroup.Text += paramVals;
				break;
			case 3:
				txtMsgFourGroup.Text += paramVals;
				break;
			case 4:
				txtMsgFiveGroup.Text += paramVals;
				break;
			}
			break;
		}
	}

	private void randomNumberToolStripMenuItem_Click(object sender, EventArgs e)
	{
		SingleInsertKeyParams("{{ RANDOM }}");
	}

	private void materialButton14_Click(object sender, EventArgs e)
	{
		contextMenuStrip1.Show(materialButton13, new Point(0, materialButton13.Height));
	}

	private void gridTargets_MouseClick(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Right)
		{
			contextMenuStrip2.Show(gridTargets, new Point(e.Location.X, e.Location.Y));
		}
	}

	private void addCountryCodeToolStripMenuItem_Click(object sender, EventArgs e)
	{
		CountryCodeInput countryCodeInput = new CountryCodeInput(this);
		countryCodeInput.ShowDialog();
	}

	public void reEnableAutoReply()
	{
		Thread.Sleep(TimeSpan.FromSeconds(5.0));
		WaAutoReplyForm waAutoReplyForm = new WaAutoReplyForm(this, isAutoOpen: true);
		Hide();
		waAutoReplyForm.ShowDialog();
	}

	private void ShowAddPollDialog()
	{
		PollModel model = new PollModel();
		AddPoll addPoll = new AddPoll(model, this);
		addPoll.ShowDialog();
	}

	private void commonAddPollList(PollModel _pollModel, List<PollModel> _buttonsModelList)
	{
		if (_pollModel.editMode)
		{
			int index = _buttonsModelList.FindIndex((PollModel x) => x.id == _pollModel.id);
			_pollModel.editMode = false;
			_buttonsModelList[index] = _pollModel;
		}
		else
		{
			_buttonsModelList.Add(_pollModel);
		}
	}

	private void commonAddButtonList(ButtonsModel _buttonsModel, List<ButtonsModel> _buttonsModelList)
	{
		if (_buttonsModel.editMode)
		{
			int index = _buttonsModelList.FindIndex((ButtonsModel x) => x.id == _buttonsModel.id);
			_buttonsModel.editMode = false;
			_buttonsModelList[index] = _buttonsModel;
		}
		else
		{
			_buttonsModelList.Add(_buttonsModel);
		}
	}

	private void commonRemovePollList(PollModel _buttonsModel, List<PollModel> _buttonsModelList)
	{
		int index = _buttonsModelList.FindIndex((PollModel x) => x.id == _buttonsModel.id);
		_buttonsModelList.Remove(_buttonsModelList[index]);
	}

	private void commonRemoveButtonList(ButtonsModel _buttonsModel, List<ButtonsModel> _buttonsModelList)
	{
		int index = _buttonsModelList.FindIndex((ButtonsModel x) => x.id == _buttonsModel.id);
		_buttonsModelList.Remove(_buttonsModelList[index]);
	}

	public void RemovePoll(PollModel buttonsModel)
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
		{
			int selectedIndex2 = materialTabControl2.SelectedIndex;
			if (selectedIndex2 == 0)
			{
				commonRemovePollList(buttonsModel, pollModelList1);
			}
			if (selectedIndex2 == 1)
			{
				commonRemovePollList(buttonsModel, pollModelList2);
			}
			if (selectedIndex2 == 2)
			{
				commonRemovePollList(buttonsModel, pollModelList3);
			}
			if (selectedIndex2 == 3)
			{
				commonRemovePollList(buttonsModel, pollModelList4);
			}
			if (selectedIndex2 == 4)
			{
				commonRemovePollList(buttonsModel, pollModelList5);
			}
			geteratePolls();
			break;
		}
		case 1:
		{
			int selectedIndex = materialTabControl1.SelectedIndex;
			if (selectedIndex == 0)
			{
				commonRemovePollList(buttonsModel, pollModelList6);
			}
			if (selectedIndex == 1)
			{
				commonRemovePollList(buttonsModel, pollModelList7);
			}
			if (selectedIndex == 2)
			{
				commonRemovePollList(buttonsModel, pollModelList8);
			}
			if (selectedIndex == 3)
			{
				commonRemovePollList(buttonsModel, pollModelList9);
			}
			if (selectedIndex == 4)
			{
				commonRemovePollList(buttonsModel, pollModelList10);
			}
			geteratePollsGroup();
			break;
		}
		}
	}

	public void RecievLocationData(LocationMessageModel locationMessageModel)
	{
		FilesModel filesModel = new FilesModel();
		filesModel.Id = Guid.NewGuid().ToString();
		filesModel.type = StaticMethods.location;
		filesModel.locationMessageModel = locationMessageModel;
		add_Non_MediaAtachments_to_grid(filesModel);
	}

	public void receiveContactMessage(ContactMessageModel contactMessageModel)
	{
		FilesModel filesModel = new FilesModel();
		filesModel.Id = Guid.NewGuid().ToString();
		filesModel.type = StaticMethods.contact;
		filesModel.contactMessageModel = contactMessageModel;
		add_Non_MediaAtachments_to_grid(filesModel);
	}

	private static string getContactFileName(ContactMessageModel contactMessageModel)
	{
		if (contactMessageModel != null)
		{
			return "[" + contactMessageModel.name + "," + contactMessageModel.number + "]";
		}
		return null;
	}

	private static string getLocationFileName(LocationMessageModel locationMessageModel)
	{
		if (locationMessageModel != null)
		{
			return "[" + locationMessageModel.name + "," + locationMessageModel.lat + "," + locationMessageModel.lng + "]";
		}
		return null;
	}

	private void add_Non_MediaAtachments_to_grid(FilesModel fm)
	{
		DataGridView selectedDataGridView = getSelectedDataGridView();
		if (fm.type == StaticMethods.location)
		{
			fm.fileName = getLocationFileName(fm.locationMessageModel);
		}
		else if (fm.type == StaticMethods.contact)
		{
			fm.fileName = getContactFileName(fm.contactMessageModel);
		}
		selectedDataGridView.Rows.Add(Utils.getatachmenttype(fm.type), fm.fileName);
		selectedDataGridView.Rows[selectedDataGridView.Rows.Count - 2].Tag = fm;
	}

	public void RecievPoll(PollModel pollModel, int? _MainTabIndex = null)
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
		{
			int num2 = materialTabControl2.SelectedIndex;
			if (_MainTabIndex.HasValue)
			{
				num2 = _MainTabIndex.Value;
			}
			switch (num2)
			{
			case 0:
				commonAddPollList(pollModel, pollModelList1);
				break;
			case 1:
				commonAddPollList(pollModel, pollModelList2);
				break;
			case 2:
				commonAddPollList(pollModel, pollModelList3);
				break;
			case 3:
				commonAddPollList(pollModel, pollModelList4);
				break;
			case 4:
				commonAddPollList(pollModel, pollModelList5);
				break;
			}
			geteratePolls(_MainTabIndex);
			break;
		}
		case 1:
		{
			int num = materialTabControl1.SelectedIndex;
			if (_MainTabIndex.HasValue)
			{
				num = _MainTabIndex.Value;
			}
			if (num == 0)
			{
				commonAddPollList(pollModel, pollModelList6);
			}
			if (num == 1)
			{
				commonAddPollList(pollModel, pollModelList7);
			}
			if (num == 2)
			{
				commonAddPollList(pollModel, pollModelList8);
			}
			if (num == 3)
			{
				commonAddPollList(pollModel, pollModelList9);
			}
			if (num == 4)
			{
				commonAddPollList(pollModel, pollModelList10);
			}
			geteratePollsGroup(_MainTabIndex);
			break;
		}
		}
	}

	private void CommonGeneratePolls(WebBrowser webBrowser, List<PollModel> buttonsModelList)
	{
		string text = Storage.DocumentHtmlString;
		string documentButtonStypeStrig = Storage.DocumentButtonStypeStrig;
		foreach (PollModel buttonsModel in buttonsModelList)
		{
			string text2 = "\ud83d\uddf3\ufe0f";
			text2 = "\ud83d\uddf3\ufe0f " + buttonsModel.PollName;
			text = text + "<button style='margin:5px;" + documentButtonStypeStrig + "' type='button' id='" + buttonsModel.id + "' >" + text2 + "</button>";
		}
		webBrowser.DocumentText = text + "</body></html>";
	}

	private void CommonGenerateButtons(WebBrowser webBrowser, List<ButtonsModel> buttonsModelList)
	{
		string text = Storage.DocumentHtmlString;
		string documentButtonStypeStrig = Storage.DocumentButtonStypeStrig;
		foreach (ButtonsModel buttonsModel in buttonsModelList)
		{
			string text2 = "";
			text2 = ((buttonsModel.buttonTypeEnum != ButtonTypeEnum.PHONE_NUMBER) ? ((buttonsModel.buttonTypeEnum != ButtonTypeEnum.URL) ? buttonsModel.text : ("\ud83d\udd17 " + buttonsModel.text)) : ("\ud83d\udcde" + buttonsModel.text));
			text = text + "<button style='margin:5px;" + documentButtonStypeStrig + "' type='button' id='" + buttonsModel.id + "' >" + text2 + "</button>";
		}
		webBrowser.DocumentText = text + "</body></html>";
	}

	private void geteratePollsGroup(int? _MainTabIndex = null)
	{
		int num = materialTabControl1.SelectedIndex;
		if (_MainTabIndex.HasValue)
		{
			num = _MainTabIndex.Value;
		}
		switch (num)
		{
		case 0:
			CommonGeneratePolls(webBrowser6, pollModelList6);
			break;
		case 1:
			CommonGeneratePolls(webBrowser7, pollModelList7);
			break;
		case 2:
			CommonGeneratePolls(webBrowser8, pollModelList8);
			break;
		case 3:
			CommonGeneratePolls(webBrowser9, pollModelList9);
			break;
		case 4:
			CommonGeneratePolls(webBrowser10, pollModelList10);
			break;
		}
	}

	private void geteratePolls(int? _MainTabIndex = null)
	{
		int num = materialTabControl2.SelectedIndex;
		if (_MainTabIndex.HasValue)
		{
			num = _MainTabIndex.Value;
		}
		if (num == 0)
		{
			CommonGeneratePolls(webBrowser1, pollModelList1);
		}
		if (num == 1)
		{
			CommonGeneratePolls(webBrowser2, pollModelList2);
		}
		if (num == 2)
		{
			CommonGeneratePolls(webBrowser3, pollModelList3);
		}
		if (num == 3)
		{
			CommonGeneratePolls(webBrowser4, pollModelList4);
		}
		if (num == 4)
		{
			CommonGeneratePolls(webBrowser5, pollModelList5);
		}
	}

	private void materialButton19_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void importNumbersToolStripMenuItem_Click(object sender, EventArgs e)
	{
		PasteNumber pasteNumber = new PasteNumber(this);
		pasteNumber.ShowDialog();
	}

	private void materialButton20_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton21_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton22_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton23_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private static void atachcaptiononFilesGrid(DataGridView dataGridView, string text, bool isAttachwithMainMessage)
	{
		foreach (DataGridViewRow selectedRow in dataGridView.SelectedRows)
		{
			selectedRow.Cells[2].Value = text;
			selectedRow.Cells[3].Value = isAttachwithMainMessage;
			FilesModel filesModel = (FilesModel)selectedRow.Tag;
			if (filesModel != null)
			{
				filesModel.attachWithMainMessage = isAttachwithMainMessage;
				filesModel.Caption = text;
			}
		}
	}

	private DataGridView getSelectedDataGridView()
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
			switch (materialTabControl2.SelectedIndex)
			{
			case 0:
				return dataGridView1;
			case 1:
				return dataGridView2;
			case 2:
				return dataGridView3;
			case 3:
				return dataGridView4;
			case 4:
				return dataGridView5;
			}
			break;
		case 1:
			switch (materialTabControl1.SelectedIndex)
			{
			case 0:
				return dataGridView6;
			case 1:
				return dataGridView7;
			case 2:
				return dataGridView8;
			case 3:
				return dataGridView9;
			case 4:
				return dataGridView10;
			}
			break;
		}
		return null;
	}

	public void AddCaptionFReturn(string text, bool isAttachwithMainMessage)
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
		{
			int selectedIndex2 = materialTabControl2.SelectedIndex;
			if (selectedIndex2 == 0)
			{
				atachcaptiononFilesGrid(dataGridView1, text, isAttachwithMainMessage);
			}
			if (selectedIndex2 == 1)
			{
				atachcaptiononFilesGrid(dataGridView2, text, isAttachwithMainMessage);
			}
			if (selectedIndex2 == 2)
			{
				atachcaptiononFilesGrid(dataGridView3, text, isAttachwithMainMessage);
			}
			if (selectedIndex2 == 3)
			{
				atachcaptiononFilesGrid(dataGridView4, text, isAttachwithMainMessage);
			}
			if (selectedIndex2 == 4)
			{
				atachcaptiononFilesGrid(dataGridView5, text, isAttachwithMainMessage);
			}
			break;
		}
		case 1:
		{
			int selectedIndex = materialTabControl1.SelectedIndex;
			if (selectedIndex == 0)
			{
				atachcaptiononFilesGrid(dataGridView6, text, isAttachwithMainMessage);
			}
			if (selectedIndex == 1)
			{
				atachcaptiononFilesGrid(dataGridView7, text, isAttachwithMainMessage);
			}
			if (selectedIndex == 2)
			{
				atachcaptiononFilesGrid(dataGridView8, text, isAttachwithMainMessage);
			}
			if (selectedIndex == 3)
			{
				atachcaptiononFilesGrid(dataGridView9, text, isAttachwithMainMessage);
			}
			if (selectedIndex == 4)
			{
				atachcaptiononFilesGrid(dataGridView10, text, isAttachwithMainMessage);
			}
			break;
		}
		}
	}

	private void addCaptionToolStripMenuItem_Click(object sender, EventArgs e)
	{
		CaptionModel selectedCaptionModel = GetSelectedCaptionModel();
		DataGridView selectedDataGridView = getSelectedDataGridView();
		FilesModel filesModel = (FilesModel)selectedDataGridView.SelectedRows[0].Tag;
		if (filesModel.type != StaticMethods.media)
		{
			Utils.showError(Strings.Cantsetcaptionorcantatachitwithmainmessagetononmediatypeofatachments);
			return;
		}
		AddCaption addCaption = new AddCaption(this, GetSelectedCaptionModel());
		addCaption.ShowDialog();
	}

	private void dataGridView1_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
	{
	}

	private void LoadContaxtforFIles(DataGridView _dataGridView, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Right && _dataGridView.SelectedRows.Count > 0 && _dataGridView.SelectedRows[0].Cells[0].Value != null && _dataGridView.SelectedRows[0].Cells[0].Value.ToString() != "")
		{
			contextMenuStrip3.Show(_dataGridView, new Point(e.Location.X, e.Location.Y));
		}
	}

	private void dataGridView1_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView1, e);
	}

	private void dataGridView2_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView2, e);
	}

	private void dataGridView3_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView3, e);
	}

	private void dataGridView4_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView4, e);
	}

	private void dataGridView5_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView5, e);
	}

	private void dataGridView6_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView6, e);
	}

	private void dataGridView7_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView7, e);
	}

	private void dataGridView8_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView8, e);
	}

	private void dataGridView9_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView9, e);
	}

	private void dataGridView10_MouseClick(object sender, MouseEventArgs e)
	{
		LoadContaxtforFIles(dataGridView10, e);
	}

	private void WaSenderForm_KeyPress(object sender, KeyPressEventArgs e)
	{
	}

	private static void assignOpentoGrid(DataGridView dataGridView, List<FilesModel> flList)
	{
		if (flList == null)
		{
			return;
		}
		foreach (FilesModel fl in flList)
		{
			if (fl.Id == null)
			{
				fl.Id = Guid.NewGuid().ToString();
			}
			if (fl.type == "" || fl.type == null)
			{
				fl.type = StaticMethods.media;
			}
			if (fl.type == StaticMethods.media)
			{
				dataGridView.Rows.Add(Utils.getatachmenttype(fl.type), fl.filePath, (fl.Caption == null) ? "" : fl.Caption, fl.attachWithMainMessage);
				dataGridView.Rows[dataGridView.Rows.Count - 2].Tag = fl;
			}
			else if (fl.type == StaticMethods.location)
			{
				string locationFileName = getLocationFileName(fl.locationMessageModel);
				dataGridView.Rows.Add(Utils.getatachmenttype(fl.type), locationFileName);
				dataGridView.Rows[dataGridView.Rows.Count - 2].Tag = fl;
			}
			else if (fl.type == StaticMethods.contact)
			{
				string contactFileName = getContactFileName(fl.contactMessageModel);
				dataGridView.Rows.Add(Utils.getatachmenttype(fl.type), contactFileName);
				dataGridView.Rows[dataGridView.Rows.Count - 2].Tag = fl;
			}
			else if (fl.type == StaticMethods.audio)
			{
				dataGridView.Rows.Add(Utils.getatachmenttype(fl.type), fl.filePath);
				dataGridView.Rows[dataGridView.Rows.Count - 2].Tag = fl;
			}
			else if (fl.type == StaticMethods.sticker)
			{
				dataGridView.Rows.Add(Utils.getatachmenttype(fl.type), fl.filePath);
				dataGridView.Rows[dataGridView.Rows.Count - 2].Tag = fl;
			}
			else if (fl.type == StaticMethods.videoNote)
			{
				dataGridView.Rows.Add(Utils.getatachmenttype(fl.type), fl.filePath);
				dataGridView.Rows[dataGridView.Rows.Count - 2].Tag = fl;
			}
		}
	}

	private void fillSingleDetails(WASenderSingleTransModel _tmpwASenderSingleTransModel)
	{
		int num = gridTargets.Rows.Count - 1;
		int num2 = _tmpwASenderSingleTransModel.contactList[0].parameterModelList.Count();
		if (num2 > 2)
		{
			for (int i = 1; i <= num2; i++)
			{
				try
				{
					string parameterName = _tmpwASenderSingleTransModel.contactList[0].parameterModelList[i].ParameterName;
					gridTargets.Columns.Add("NewColumn" + i, parameterName);
				}
				catch (Exception)
				{
				}
			}
		}
		foreach (ContactModel contact in _tmpwASenderSingleTransModel.contactList)
		{
			try
			{
				gridTargets.Rows.Add();
				string text = contact.number;
				try
				{
					text = text.Replace("+", "");
					text = text.Replace(" ", "");
					text = text.Replace(" ", "");
					long num3 = Convert.ToInt64(text);
				}
				catch (Exception)
				{
				}
				string value = "";
				try
				{
					value = contact.name;
				}
				catch (Exception)
				{
				}
				gridTargets.Rows[num].Cells[0].Value = text;
				gridTargets.Rows[num].Cells[1].Value = value;
				try
				{
					if (num2 > 1)
					{
						for (int j = 1; j <= num2; j++)
						{
							try
							{
								string parameterValue = contact.parameterModelList[j].ParameterValue;
								gridTargets.Rows[num].Cells[j + 1].Value = parameterValue;
							}
							catch (Exception)
							{
							}
						}
					}
				}
				catch (Exception)
				{
				}
				num++;
			}
			catch (Exception)
			{
			}
		}
		if (_tmpwASenderSingleTransModel.messages[0] != null && _tmpwASenderSingleTransModel.messages[0].longMessage != null && _tmpwASenderSingleTransModel.messages[0].longMessage != "")
		{
			txtMsgOne.Text = _tmpwASenderSingleTransModel.messages[0].longMessage;
		}
		if (_tmpwASenderSingleTransModel.messages[1] != null && _tmpwASenderSingleTransModel.messages[1].longMessage != null && _tmpwASenderSingleTransModel.messages[1].longMessage != "")
		{
			txtMsgTwo.Text = _tmpwASenderSingleTransModel.messages[1].longMessage;
		}
		if (_tmpwASenderSingleTransModel.messages[2] != null && _tmpwASenderSingleTransModel.messages[2].longMessage != null && _tmpwASenderSingleTransModel.messages[2].longMessage != "")
		{
			txtMsgThree.Text = _tmpwASenderSingleTransModel.messages[2].longMessage;
		}
		if (_tmpwASenderSingleTransModel.messages[3] != null && _tmpwASenderSingleTransModel.messages[3].longMessage != null && _tmpwASenderSingleTransModel.messages[3].longMessage != "")
		{
			txtMsgFour.Text = _tmpwASenderSingleTransModel.messages[3].longMessage;
		}
		if (_tmpwASenderSingleTransModel.messages[4] != null && _tmpwASenderSingleTransModel.messages[4].longMessage != null && _tmpwASenderSingleTransModel.messages[4].longMessage != "")
		{
			txtMsgFive.Text = _tmpwASenderSingleTransModel.messages[4].longMessage;
		}
		if (_tmpwASenderSingleTransModel.messages[0] != null && _tmpwASenderSingleTransModel.messages[0].files != null && _tmpwASenderSingleTransModel.messages[0].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView1, _tmpwASenderSingleTransModel.messages[0].files);
		}
		if (_tmpwASenderSingleTransModel.messages[1] != null && _tmpwASenderSingleTransModel.messages[1].files != null && _tmpwASenderSingleTransModel.messages[1].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView2, _tmpwASenderSingleTransModel.messages[1].files);
		}
		if (_tmpwASenderSingleTransModel.messages[2] != null && _tmpwASenderSingleTransModel.messages[2].files != null && _tmpwASenderSingleTransModel.messages[2].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView3, _tmpwASenderSingleTransModel.messages[2].files);
		}
		if (_tmpwASenderSingleTransModel.messages[3] != null && _tmpwASenderSingleTransModel.messages[3].files != null && _tmpwASenderSingleTransModel.messages[3].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView4, _tmpwASenderSingleTransModel.messages[3].files);
		}
		if (_tmpwASenderSingleTransModel.messages[4] != null && _tmpwASenderSingleTransModel.messages[4].files != null && _tmpwASenderSingleTransModel.messages[4].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView5, _tmpwASenderSingleTransModel.messages[4].files);
		}
		try
		{
			if (_tmpwASenderSingleTransModel.messages[0] != null && _tmpwASenderSingleTransModel.messages[0].polls != null && _tmpwASenderSingleTransModel.messages[0].polls.Count() > 0)
			{
				foreach (PollModel poll in _tmpwASenderSingleTransModel.messages[0].polls)
				{
					try
					{
						RecievPoll(poll, 0);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[1] != null && _tmpwASenderSingleTransModel.messages[1].polls != null && _tmpwASenderSingleTransModel.messages[1].polls.Count() > 0)
			{
				foreach (PollModel poll2 in _tmpwASenderSingleTransModel.messages[1].polls)
				{
					try
					{
						RecievPoll(poll2, 1);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[2] != null && _tmpwASenderSingleTransModel.messages[2].polls != null && _tmpwASenderSingleTransModel.messages[2].polls.Count() > 0)
			{
				foreach (PollModel poll3 in _tmpwASenderSingleTransModel.messages[2].polls)
				{
					try
					{
						RecievPoll(poll3, 2);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[3] != null && _tmpwASenderSingleTransModel.messages[3].polls != null && _tmpwASenderSingleTransModel.messages[3].polls.Count() > 0)
			{
				foreach (PollModel poll4 in _tmpwASenderSingleTransModel.messages[3].polls)
				{
					try
					{
						RecievPoll(poll4, 3);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[4] != null && _tmpwASenderSingleTransModel.messages[4].polls != null && _tmpwASenderSingleTransModel.messages[4].polls.Count() > 0)
			{
				foreach (PollModel poll5 in _tmpwASenderSingleTransModel.messages[4].polls)
				{
					try
					{
						RecievPoll(poll5, 4);
					}
					catch (Exception)
					{
					}
				}
			}
		}
		catch (Exception)
		{
		}
		if (Strings.EnableButtons)
		{
			if (_tmpwASenderSingleTransModel.messages[0] != null && _tmpwASenderSingleTransModel.messages[0].buttons != null && _tmpwASenderSingleTransModel.messages[0].buttons.Count() > 0)
			{
				foreach (ButtonHolderModel button in _tmpwASenderSingleTransModel.messages[0].buttons)
				{
					try
					{
						button.editMode = false;
						RecievButton(button, 0);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[1] != null && _tmpwASenderSingleTransModel.messages[1].buttons != null && _tmpwASenderSingleTransModel.messages[1].buttons.Count() > 0)
			{
				foreach (ButtonHolderModel button2 in _tmpwASenderSingleTransModel.messages[1].buttons)
				{
					try
					{
						button2.editMode = false;
						RecievButton(button2, 1);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[2] != null && _tmpwASenderSingleTransModel.messages[2].buttons != null && _tmpwASenderSingleTransModel.messages[2].buttons.Count() > 0)
			{
				foreach (ButtonHolderModel button3 in _tmpwASenderSingleTransModel.messages[2].buttons)
				{
					try
					{
						button3.editMode = false;
						RecievButton(button3, 2);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[3] != null && _tmpwASenderSingleTransModel.messages[3].buttons != null && _tmpwASenderSingleTransModel.messages[3].buttons.Count() > 0)
			{
				foreach (ButtonHolderModel button4 in _tmpwASenderSingleTransModel.messages[3].buttons)
				{
					try
					{
						button4.editMode = false;
						RecievButton(button4, 3);
					}
					catch (Exception)
					{
					}
				}
			}
			if (_tmpwASenderSingleTransModel.messages[4] != null && _tmpwASenderSingleTransModel.messages[4].buttons != null && _tmpwASenderSingleTransModel.messages[4].buttons.Count() > 0)
			{
				foreach (ButtonHolderModel button5 in _tmpwASenderSingleTransModel.messages[4].buttons)
				{
					try
					{
						button5.editMode = false;
						RecievButton(button5, 4);
					}
					catch (Exception)
					{
					}
				}
			}
		}
		txtdelayAfterMessagesFrom.Text = _tmpwASenderSingleTransModel.settings.delayAfterMessagesFrom.ToString();
		txtdelayAfterMessagesTo.Text = _tmpwASenderSingleTransModel.settings.delayAfterMessagesTo.ToString();
		txtdelayAfterMessages.Text = _tmpwASenderSingleTransModel.settings.delayAfterMessages.ToString();
		txtdelayAfterEveryMessageFrom.Text = _tmpwASenderSingleTransModel.settings.delayAfterEveryMessageFrom.ToString();
		txtdelayAfterEveryMessageTo.Text = _tmpwASenderSingleTransModel.settings.delayAfterEveryMessageTo.ToString();
		tmpsendTofriendlyNumbersAfterMessages = _tmpwASenderSingleTransModel.sendTofriendlyNumbersAfterMessages;
		tmpfriendlyNumbers = _tmpwASenderSingleTransModel.friendlyNumbers;
	}

	private void fillGroupDetails(WASenderGroupTransModel _tmpwASenderGroupTransModel)
	{
		int num = gridTargetsGroup.Rows.Count - 1;
		for (int i = 0; i < _tmpwASenderGroupTransModel.groupList.Count(); i++)
		{
			try
			{
				gridTargetsGroup.Rows.Add();
				gridTargetsGroup.Rows[num].Cells[0].Value = _tmpwASenderGroupTransModel.groupList[i].Name;
				gridTargetsGroup.Rows[num].Cells[1].Value = _tmpwASenderGroupTransModel.groupList[i].GroupId;
				if (_tmpwASenderGroupTransModel.groupList[i].CanSend.HasValue)
				{
					gridTargetsGroup.Rows[num].Cells[2].Value = _tmpwASenderGroupTransModel.groupList[i].CanSend;
				}
				num++;
			}
			catch (Exception)
			{
			}
		}
		if (_tmpwASenderGroupTransModel.messages[0] != null && _tmpwASenderGroupTransModel.messages[0].longMessage != null && _tmpwASenderGroupTransModel.messages[0].longMessage != "")
		{
			txtMsgOneGroup.Text = _tmpwASenderGroupTransModel.messages[0].longMessage;
		}
		if (_tmpwASenderGroupTransModel.messages[1] != null && _tmpwASenderGroupTransModel.messages[1].longMessage != null && _tmpwASenderGroupTransModel.messages[1].longMessage != "")
		{
			txtMsgTwoGroup.Text = _tmpwASenderGroupTransModel.messages[1].longMessage;
		}
		if (_tmpwASenderGroupTransModel.messages[2] != null && _tmpwASenderGroupTransModel.messages[2].longMessage != null && _tmpwASenderGroupTransModel.messages[2].longMessage != "")
		{
			txtMsgTHreeGroup.Text = _tmpwASenderGroupTransModel.messages[2].longMessage;
		}
		if (_tmpwASenderGroupTransModel.messages[3] != null && _tmpwASenderGroupTransModel.messages[3].longMessage != null && _tmpwASenderGroupTransModel.messages[3].longMessage != "")
		{
			txtMsgFourGroup.Text = _tmpwASenderGroupTransModel.messages[3].longMessage;
		}
		if (_tmpwASenderGroupTransModel.messages[4] != null && _tmpwASenderGroupTransModel.messages[4].longMessage != null && _tmpwASenderGroupTransModel.messages[4].longMessage != "")
		{
			txtMsgFiveGroup.Text = _tmpwASenderGroupTransModel.messages[4].longMessage;
		}
		if (_tmpwASenderGroupTransModel.messages[0] != null && _tmpwASenderGroupTransModel.messages[0].files != null && _tmpwASenderGroupTransModel.messages[0].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView6, _tmpwASenderGroupTransModel.messages[0].files);
		}
		if (_tmpwASenderGroupTransModel.messages[1] != null && _tmpwASenderGroupTransModel.messages[1].files != null && _tmpwASenderGroupTransModel.messages[1].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView7, _tmpwASenderGroupTransModel.messages[1].files);
		}
		if (_tmpwASenderGroupTransModel.messages[2] != null && _tmpwASenderGroupTransModel.messages[2].files != null && _tmpwASenderGroupTransModel.messages[2].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView8, _tmpwASenderGroupTransModel.messages[2].files);
		}
		if (_tmpwASenderGroupTransModel.messages[3] != null && _tmpwASenderGroupTransModel.messages[3].files != null && _tmpwASenderGroupTransModel.messages[3].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView9, _tmpwASenderGroupTransModel.messages[3].files);
		}
		if (_tmpwASenderGroupTransModel.messages[4] != null && _tmpwASenderGroupTransModel.messages[4].files != null && _tmpwASenderGroupTransModel.messages[4].files.Count() > 0)
		{
			assignOpentoGrid(dataGridView10, _tmpwASenderGroupTransModel.messages[4].files);
		}
		txtdelayAfterMessagesFromGroup.Text = _tmpwASenderGroupTransModel.settings.delayAfterMessagesFrom.ToString();
		txtdelayAfterMessagesToGroup.Text = _tmpwASenderGroupTransModel.settings.delayAfterMessagesTo.ToString();
		txtdelayAfterMessagesGroup.Text = _tmpwASenderGroupTransModel.settings.delayAfterMessages.ToString();
		txtdelayAfterEveryMessageFromGroup.Text = _tmpwASenderGroupTransModel.settings.delayAfterEveryMessageFrom.ToString();
		txtdelayAfterEveryMessageToGroup.Text = _tmpwASenderGroupTransModel.settings.delayAfterEveryMessageTo.ToString();
		if (_tmpwASenderGroupTransModel.messages[0] != null && _tmpwASenderGroupTransModel.messages[0].polls != null && _tmpwASenderGroupTransModel.messages[0].polls.Count() > 0)
		{
			foreach (PollModel poll in _tmpwASenderGroupTransModel.messages[0].polls)
			{
				try
				{
					RecievPoll(poll, 0);
				}
				catch (Exception)
				{
				}
			}
		}
		if (_tmpwASenderGroupTransModel.messages[1] != null && _tmpwASenderGroupTransModel.messages[1].polls != null && _tmpwASenderGroupTransModel.messages[1].polls.Count() > 0)
		{
			foreach (PollModel poll2 in _tmpwASenderGroupTransModel.messages[1].polls)
			{
				try
				{
					RecievPoll(poll2, 1);
				}
				catch (Exception)
				{
				}
			}
		}
		if (_tmpwASenderGroupTransModel.messages[2] != null && _tmpwASenderGroupTransModel.messages[2].polls != null && _tmpwASenderGroupTransModel.messages[2].polls.Count() > 0)
		{
			foreach (PollModel poll3 in _tmpwASenderGroupTransModel.messages[2].polls)
			{
				try
				{
					RecievPoll(poll3, 2);
				}
				catch (Exception)
				{
				}
			}
		}
		if (_tmpwASenderGroupTransModel.messages[3] != null && _tmpwASenderGroupTransModel.messages[2].polls != null && _tmpwASenderGroupTransModel.messages[3].polls.Count() > 0)
		{
			foreach (PollModel poll4 in _tmpwASenderGroupTransModel.messages[3].polls)
			{
				try
				{
					RecievPoll(poll4, 3);
				}
				catch (Exception)
				{
				}
			}
		}
		if (_tmpwASenderGroupTransModel.messages[4] == null || _tmpwASenderGroupTransModel.messages[4].polls == null || _tmpwASenderGroupTransModel.messages[4].polls.Count() <= 0)
		{
			return;
		}
		foreach (PollModel poll5 in _tmpwASenderGroupTransModel.messages[4].polls)
		{
			try
			{
				RecievPoll(poll5, 4);
			}
			catch (Exception)
			{
			}
		}
	}

	private void OpenCampaign()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Title = Strings.SelectExcel;
		openFileDialog.DefaultExt = "json";
		openFileDialog.Filter = "JSON Files|*.json;";
		openFileDialog.Multiselect = false;
		if (openFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		string fileName = openFileDialog.FileName;
		string value = File.ReadAllText(fileName);
		try
		{
			switch (tabMain.SelectedIndex)
			{
			case 0:
				clearAll();
				try
				{
					WASenderSingleTransModel tmpwASenderSingleTransModel = JsonConvert.DeserializeObject<WASenderSingleTransModel>(value);
					fillSingleDetails(tmpwASenderSingleTransModel);
					break;
				}
				catch (Exception)
				{
					break;
				}
			case 1:
			{
				clearAllGroup();
				WASenderGroupTransModel tmpwASenderGroupTransModel = JsonConvert.DeserializeObject<WASenderGroupTransModel>(value);
				fillGroupDetails(tmpwASenderGroupTransModel);
				break;
			}
			}
		}
		catch (Exception)
		{
		}
	}

	private void saveCampaign()
	{
		int selectedIndex = tabMain.SelectedIndex;
		string tempFolderPath = Config.GetTempFolderPath();
		string text = "Campaign_" + Guid.NewGuid().ToString();
		string text2 = "";
		switch (selectedIndex)
		{
		case 0:
			ValidateControls(onlySave: true);
			text2 = JsonConvert.SerializeObject(wASenderSingleTransModel, Formatting.Indented);
			File.WriteAllText(tempFolderPath + "\\" + text, text2);
			savesampleExceldialog.FileName = "SingleSender.json";
			savesampleExceldialog.Filter = "JSON Files (*.json)|*.json";
			break;
		case 1:
			ValidateControlsGroup(isValidateOnly: true);
			text2 = JsonConvert.SerializeObject(wASenderGroupTransModel, Formatting.Indented);
			File.WriteAllText(tempFolderPath + "\\" + text, text2);
			savesampleExceldialog.FileName = "GroupSender.json";
			savesampleExceldialog.Filter = "JSON Files (*.json)|*.json";
			break;
		default:
			return;
		}
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(tempFolderPath + "\\" + text, savesampleExceldialog.FileName.EndsWith(".json") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".json"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void WaSenderForm_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyData.ToString() == "S, Control")
		{
			saveCampaign();
		}
		else if (e.KeyData.ToString() == "O, Control")
		{
			OpenCampaign();
		}
	}

	private void materialButton26_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton27_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton28_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton29_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void materialButton30_Click(object sender, EventArgs e)
	{
		ShowAddPollDialog();
	}

	private void WaSenderForm_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (Utils.Driver != null)
		{
			try
			{
				Utils.Driver.Quit();
			}
			catch (Exception)
			{
			}
		}
		Process[] processesByName = Process.GetProcessesByName("chromedriver");
		foreach (Process process in processesByName)
		{
			try
			{
				process.Kill();
			}
			catch (Exception)
			{
			}
		}
	}

	public void checkBrowserType()
	{
		try
		{
			GeneralSettingsModel settings = Config.GetSettings();
			if (settings.browserType == 1)
			{
				materialButton34.Hide();
				materialButton35.Hide();
			}
			else
			{
				materialButton34.Show();
				materialButton35.Show();
			}
		}
		catch (Exception)
		{
		}
	}

	private void materialButton31_Click_1(object sender, EventArgs e)
	{
		GeneralSettings generalSettings = new GeneralSettings(this);
		generalSettings.ShowDialog();
	}

	private CaptionModel GetCurrent(DataGridView dataGridView1)
	{
		CaptionModel captionModel = new CaptionModel();
		foreach (DataGridViewRow selectedRow in dataGridView1.SelectedRows)
		{
			try
			{
				FilesModel filesModel = (FilesModel)selectedRow.Tag;
				if (filesModel != null)
				{
					captionModel.Caption = filesModel.Caption;
					captionModel.IsAttachwithMainMessage = filesModel.attachWithMainMessage;
				}
			}
			catch (Exception)
			{
			}
		}
		return captionModel;
	}

	private CaptionModel GetSelectedCaptionModel()
	{
		CaptionModel result = new CaptionModel();
		switch (tabMain.SelectedIndex)
		{
		case 0:
		{
			int selectedIndex2 = materialTabControl2.SelectedIndex;
			if (selectedIndex2 == 0)
			{
				result = GetCurrent(dataGridView1);
			}
			if (selectedIndex2 == 1)
			{
				result = GetCurrent(dataGridView2);
			}
			if (selectedIndex2 == 2)
			{
				result = GetCurrent(dataGridView3);
			}
			if (selectedIndex2 == 3)
			{
				result = GetCurrent(dataGridView4);
			}
			if (selectedIndex2 == 4)
			{
				result = GetCurrent(dataGridView5);
			}
			break;
		}
		case 1:
		{
			int selectedIndex = materialTabControl1.SelectedIndex;
			if (selectedIndex == 0)
			{
				result = GetCurrent(dataGridView6);
			}
			if (selectedIndex == 1)
			{
				result = GetCurrent(dataGridView7);
			}
			if (selectedIndex == 2)
			{
				result = GetCurrent(dataGridView8);
			}
			if (selectedIndex == 3)
			{
				result = GetCurrent(dataGridView9);
			}
			if (selectedIndex == 4)
			{
				result = GetCurrent(dataGridView10);
			}
			break;
		}
		}
		return result;
	}

	private void materialButton34_Click(object sender, EventArgs e)
	{
		ManageAccounts manageAccounts = new ManageAccounts();
		manageAccounts.ShowDialog();
	}

	private void materialButton35_Click(object sender, EventArgs e)
	{
		if (Utils.waSenderBrowser == null)
		{
			WaSenderBrowser waSenderBrowser = (Utils.waSenderBrowser = new WaSenderBrowser());
			waSenderBrowser.Show();
		}
	}

	private void btnAutoGMap_Click(object sender, EventArgs e)
	{
		AutoGMapForm autoGMap = new AutoGMapForm(this, "restaurants in Dubai");
		Hide();
		autoGMap.Show();
	}

	private void removeDuplicatesToolStripMenuItem_Click(object sender, EventArgs e)
	{
		List<string> list = new List<string>();
		foreach (DataGridViewRow item in (IEnumerable)gridTargets.Rows)
		{
			if (item.Cells[0].Value != null)
			{
				list.Add(item.Cells[0].Value.ToString());
			}
		}
		List<string> list2 = list.Distinct().ToList();
		gridTargets.Rows.Clear();
		foreach (string item2 in list2)
		{
			gridTargets.Rows.Add(item2, "");
		}
	}

	public void OpenGeneralSettings()
	{
		try
		{
			GeneralSettings generalSettings = new GeneralSettings();
			generalSettings.ShowDialog();
		}
		catch (Exception)
		{
		}
	}

	public void checkForPendingSchedules(bool forceRetart = false)
	{
		List<SchedulesModel> source = PCUtils.checkSchedule();
		List<SchedulesModel> source2 = source.Where((SchedulesModel x) => x.scheduleDatetime >= DateTime.Now && x.status == "PENDING").ToList();
		if (source2.Count() > 0)
		{
			scheduleAdded(forceRetart);
		}
	}

	public void scheduleDeleted()
	{
		scheduleAdded(forceRetart: true);
	}

	private void runScheduleChecker()
	{
		string directoryName = Path.GetDirectoryName(Application.ExecutablePath);
		string text = directoryName.Replace("\\", "~");
		string text2 = Utils.currentColorscheme.ToString();
		List<string> list = new List<string>();
		list.Add("\"" + text2 + "\"");
		list.Add("\"" + Strings.ScheduleChecker + "\"");
		list.Add("\"" + Strings.Running + "\"");
		list.Add("\"" + Strings.TryingtoruntheScheduleBut + "\"");
		list.Add("\"" + Strings.alreadyrunning + "\"");
		list.Add("\"" + Strings.IwillstayhereutillyourallSchedulesarecompleted + "\"");
		list.Add("\"" + Strings.Exit + "\"");
		list.Add("\"" + Strings.Days + "\"");
		list.Add("\"" + Strings.Hours + "\"");
		list.Add("\"" + Strings.Minutes + "\"");
		list.Add("\"" + Strings.NextSchedulein + "\"");
		list.Add("\"" + text + "\"");
		string arguments = JsonConvert.SerializeObject(list);
		Process process = new Process
		{
			StartInfo = new ProcessStartInfo(directoryName + "\\ScheduleChecker.exe", arguments)
			{
				WindowStyle = ProcessWindowStyle.Normal,
				WorkingDirectory = directoryName
			}
		};
		process.Start();
	}

	public void scheduleAdded(bool forceRetart = false)
	{
		Process[] processesByName = Process.GetProcessesByName("ScheduleChecker");
		if (forceRetart)
		{
			if (processesByName.Count() > 0)
			{
				processesByName[0].Kill();
			}
			runScheduleChecker();
		}
		else if (processesByName.Count() == 0)
		{
			runScheduleChecker();
		}
	}

	public void EditSchedule(SchedulesModel _schedulesModel)
	{
		schedulesModel = _schedulesModel;
		if (schedulesModel.Type == "SINGLE")
		{
			wASenderSingleTransModel = JsonConvert.DeserializeObject<WASenderSingleTransModel>(schedulesModel.JsonString);
			gridTargets.Rows.Clear();
			tabMain.SelectedIndex = 0;
			fillSingleDetails(wASenderSingleTransModel);
		}
		if (schedulesModel.Type == "GROUP")
		{
			wASenderGroupTransModel = JsonConvert.DeserializeObject<WASenderGroupTransModel>(schedulesModel.JsonString);
			gridTargetsGroup.Rows.Clear();
			tabMain.SelectedIndex = 1;
			fillGroupDetails(wASenderGroupTransModel);
		}
	}

	private void builtInVariableToolStripMenuItem_Click(object sender, EventArgs e)
	{
		int selectedIndex = tabMain.SelectedIndex;
		BuiltInVariable builtInVariable = new BuiltInVariable(this, tabMain.SelectedIndex == 1);
		builtInVariable.ShowDialog();
	}

	private void deleteAllRowsToolStripMenuItem_Click(object sender, EventArgs e)
	{
		gridTargets.Rows.Clear();
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		ButtonHolder buttonHolder = new ButtonHolder(this, new ButtonHolderModel());
		buttonHolder.ShowDialog();
	}

	public void RecievButton(ButtonHolderModel buttonsModel, int? _MainTabIndex = null)
	{
		if (tabMain.SelectedIndex == 0)
		{
			int num = materialTabControl2.SelectedIndex;
			if (_MainTabIndex.HasValue)
			{
				num = _MainTabIndex.Value;
			}
			if (num == 0)
			{
				commonAddButtonList(buttonsModel, buttonsModelList1);
			}
			if (num == 1)
			{
				commonAddButtonList(buttonsModel, buttonsModelList2);
			}
			if (num == 2)
			{
				commonAddButtonList(buttonsModel, buttonsModelList3);
			}
			if (num == 3)
			{
				commonAddButtonList(buttonsModel, buttonsModelList4);
			}
			if (num == 4)
			{
				commonAddButtonList(buttonsModel, buttonsModelList5);
			}
			geterateButtons(_MainTabIndex);
		}
	}

	private void geterateButtons(int? _MainTabIndex = null)
	{
		int num = materialTabControl2.SelectedIndex;
		if (_MainTabIndex.HasValue)
		{
			num = _MainTabIndex.Value;
		}
		if (num != 0 && num != 1 && num != 2 && num != 3)
		{
			_ = 4;
		}
	}

	private static void CommonGenerateButtons(WebBrowser webBrowser, List<ButtonHolderModel> buttonsModelList, MaterialButton materialButton)
	{
		string text = Storage.DocumentHtmlString;
		string documentButtonStypeStrig = Storage.DocumentButtonStypeStrig;
		if (buttonsModelList.Count() >= 1)
		{
			materialButton.Enabled = false;
		}
		else
		{
			materialButton.Enabled = true;
		}
		foreach (ButtonHolderModel buttonsModel in buttonsModelList)
		{
			string text2 = "";
			text2 = buttonsModel.title;
			text = text + "<button style='margin:5px;" + documentButtonStypeStrig + "' type='button' id='" + buttonsModel.Id + "' >" + text2 + "</button>";
		}
		webBrowser.DocumentText = text + "</body></html>";
	}

	public void RemoveButton(ButtonHolderModel buttonsModel)
	{
		if (tabMain.SelectedIndex == 0)
		{
			int selectedIndex = materialTabControl2.SelectedIndex;
			if (selectedIndex == 0)
			{
				commonRemoveButtonList(buttonsModel, buttonsModelList1);
			}
			if (selectedIndex == 1)
			{
				commonRemoveButtonList(buttonsModel, buttonsModelList2);
			}
			if (selectedIndex == 2)
			{
				commonRemoveButtonList(buttonsModel, buttonsModelList3);
			}
			if (selectedIndex == 3)
			{
				commonRemoveButtonList(buttonsModel, buttonsModelList4);
			}
			if (selectedIndex == 4)
			{
				commonRemoveButtonList(buttonsModel, buttonsModelList5);
			}
			geterateButtons(selectedIndex);
		}
	}

	private void commonRemoveButtonList(ButtonHolderModel _buttonsModel, List<ButtonHolderModel> _buttonsModelList)
	{
		int index = _buttonsModelList.FindIndex((ButtonHolderModel x) => x.Id == _buttonsModel.Id);
		_buttonsModelList.Remove(_buttonsModelList[index]);
	}

	private void commonAddButtonList(ButtonHolderModel _buttonsModel, List<ButtonHolderModel> _buttonsModelList)
	{
		if (_buttonsModel.editMode)
		{
			int index = _buttonsModelList.FindIndex((ButtonHolderModel x) => x.Id == _buttonsModel.Id);
			_buttonsModel.editMode = false;
			_buttonsModelList[index] = _buttonsModel;
		}
		else
		{
			_buttonsModelList.Add(_buttonsModel);
		}
	}

	private void materialButton9_Click(object sender, EventArgs e)
	{
		ButtonHolder buttonHolder = new ButtonHolder(this, new ButtonHolderModel());
		buttonHolder.ShowDialog();
	}

	private void materialButton10_Click(object sender, EventArgs e)
	{
		ButtonHolder buttonHolder = new ButtonHolder(this, new ButtonHolderModel());
		buttonHolder.ShowDialog();
	}

	private void materialButton11_Click(object sender, EventArgs e)
	{
		ButtonHolder buttonHolder = new ButtonHolder(this, new ButtonHolderModel());
		buttonHolder.ShowDialog();
	}

	private void materialButton12_Click(object sender, EventArgs e)
	{
		ButtonHolder buttonHolder = new ButtonHolder(this, new ButtonHolderModel());
		buttonHolder.ShowDialog();
	}

	private void materialButton15_Click(object sender, EventArgs e)
	{
		Warmer warmer = new Warmer(this, _isGroupWarmer: true);
		Hide();
		warmer.Show();
	}

	private void insetFormating(string startChar, string endChar)
	{
		switch (tabMain.SelectedIndex)
		{
		case 0:
			switch (materialTabControl2.SelectedIndex)
			{
			case 0:
				formatText(txtMsgOne, startChar, endChar);
				break;
			case 1:
				formatText(txtMsgTwo, startChar, endChar);
				break;
			case 2:
				formatText(txtMsgThree, startChar, endChar);
				break;
			case 3:
				formatText(txtMsgFour, startChar, endChar);
				break;
			case 4:
				formatText(txtMsgFive, startChar, endChar);
				break;
			}
			break;
		case 1:
			switch (materialTabControl1.SelectedIndex)
			{
			case 0:
				formatText(txtMsgOneGroup, startChar, endChar);
				break;
			case 1:
				formatText(txtMsgTwoGroup, startChar, endChar);
				break;
			case 2:
				formatText(txtMsgTHreeGroup, startChar, endChar);
				break;
			case 3:
				formatText(txtMsgFourGroup, startChar, endChar);
				break;
			case 4:
				formatText(txtMsgFiveGroup, startChar, endChar);
				break;
			}
			break;
		}
	}

	private static void formatText(MaterialMultiLineTextBox2 materialMultiLineTextBox22, string startChar, string endChar)
	{
		int selectionStart = materialMultiLineTextBox22.SelectionStart;
		int selectionLength = materialMultiLineTextBox22.SelectionLength;
		string text = materialMultiLineTextBox22.Text;
		text = text.Insert(selectionStart, startChar);
		text = text.Insert(selectionStart + selectionLength + 1, endChar);
		materialMultiLineTextBox22.Text = text;
	}

	private void button5_Click(object sender, EventArgs e)
	{
		insetFormating("*", "*");
	}

	private void button4_Click(object sender, EventArgs e)
	{
		insetFormating("_", "_");
	}

	private void button3_Click(object sender, EventArgs e)
	{
		insetFormating("> ", "");
	}

	private void button1_Click(object sender, EventArgs e)
	{
		insetFormating("~", "~");
	}

	private void button2_Click(object sender, EventArgs e)
	{
		insetFormating("*", "*");
	}

	private void button6_Click(object sender, EventArgs e)
	{
		insetFormating("_", "_");
	}

	private void button7_Click(object sender, EventArgs e)
	{
		insetFormating("> ", "");
	}

	private void button8_Click(object sender, EventArgs e)
	{
		insetFormating("~", "~");
	}

	private void open_atachment_contaxt_menu(object sender)
	{
		Control control = (Control)sender;
		Point p = new Point(0, control.Height);
		p = control.PointToScreen(p);
		contextMenuStrip4.Show(p);
	}

	private void toolStripMenuItem1_Click(object sender, EventArgs e)
	{
		Utils.selectFileForMessage(getSelectedDataGridView());
	}

	private void locationToolStripMenuItem_Click(object sender, EventArgs e)
	{
		AddLocation addLocation = new AddLocation(this);
		addLocation.ShowDialog();
	}

	private void contactToolStripMenuItem_Click(object sender, EventArgs e)
	{
		AttachContact attachContact = new AttachContact(this);
		attachContact.ShowDialog();
	}

	private void audioRecordingToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Utils.selectFileForMessage(getSelectedDataGridView(), StaticMethods.audio);
	}

	private void stickerToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Utils.selectFileForMessage(getSelectedDataGridView(), StaticMethods.sticker);
	}

	private void videoNoteToolStripMenuItem_Click(object sender, EventArgs e)
	{
		Utils.selectFileForMessage(getSelectedDataGridView(), StaticMethods.videoNote);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		if (disposing && liveTimer != null)
		{
			liveTimer.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		this.components = new System.ComponentModel.Container();
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(WaSenderForm));
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
		System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
		this.tabMain = new MaterialSkin.Controls.MaterialTabControl();
		this.tabPage1 = new System.Windows.Forms.TabPage();
		this.materialCard3 = new HelloWhats.UI.MainCard();
		this.materialButton1 = new System.Windows.Forms.Button();
		this.btnStart = new System.Windows.Forms.Button();
		this.materialLabel7 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageTo = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel8 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageFrom = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel9 = new System.Windows.Forms.Label();
		this.materialCheckbox2 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel6 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessages = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel5 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesTo = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel4 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesFrom = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.De = new System.Windows.Forms.Label();
		this.materialCard2 = new HelloWhats.UI.MainCard();
		this.button5 = new System.Windows.Forms.Button();
		this.button4 = new System.Windows.Forms.Button();
		this.button3 = new System.Windows.Forms.Button();
		this.button1 = new System.Windows.Forms.Button();
		this.materialButton13 = new System.Windows.Forms.Button();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.materialTabSelector2 = new MaterialSkin.Controls.MaterialTabSelector();
		this.materialTabControl2 = new MaterialSkin.Controls.MaterialTabControl();
		this.tabPage3 = new System.Windows.Forms.TabPage();
		this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
		this.groupBox11 = new System.Windows.Forms.GroupBox();
		this.panel1 = new System.Windows.Forms.Panel();
		this.materialButton19 = new System.Windows.Forms.Button();
		this.webBrowser1 = new System.Windows.Forms.WebBrowser();
		this.groupBox1 = new System.Windows.Forms.GroupBox();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.SelectedFile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column13 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.AttachWithMainMessage = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.btnAddFileOne = new System.Windows.Forms.Button();
		this.txtMsgOne = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage4 = new System.Windows.Forms.TabPage();
		this.tableLayoutPanel2 = new System.Windows.Forms.TableLayoutPanel();
		this.groupBox12 = new System.Windows.Forms.GroupBox();
		this.panel2 = new System.Windows.Forms.Panel();
		this.materialButton20 = new System.Windows.Forms.Button();
		this.webBrowser2 = new System.Windows.Forms.WebBrowser();
		this.groupBox2 = new System.Windows.Forms.GroupBox();
		this.dataGridView2 = new System.Windows.Forms.DataGridView();
		this.Column12 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column3 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn3 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.AttachWithMainMessage1 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.btnAddFileTwo = new System.Windows.Forms.Button();
		this.txtMsgTwo = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage5 = new System.Windows.Forms.TabPage();
		this.tableLayoutPanel5 = new System.Windows.Forms.TableLayoutPanel();
		this.groupBox13 = new System.Windows.Forms.GroupBox();
		this.panel3 = new System.Windows.Forms.Panel();
		this.materialButton21 = new System.Windows.Forms.Button();
		this.webBrowser3 = new System.Windows.Forms.WebBrowser();
		this.groupBox3 = new System.Windows.Forms.GroupBox();
		this.dataGridView3 = new System.Windows.Forms.DataGridView();
		this.Column4 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn4 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn5 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.AttachWithMainMessage2 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.btnAddFileThree = new System.Windows.Forms.Button();
		this.txtMsgThree = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage6 = new System.Windows.Forms.TabPage();
		this.tableLayoutPanel4 = new System.Windows.Forms.TableLayoutPanel();
		this.groupBox14 = new System.Windows.Forms.GroupBox();
		this.panel4 = new System.Windows.Forms.Panel();
		this.materialButton22 = new System.Windows.Forms.Button();
		this.webBrowser4 = new System.Windows.Forms.WebBrowser();
		this.groupBox4 = new System.Windows.Forms.GroupBox();
		this.dataGridView4 = new System.Windows.Forms.DataGridView();
		this.Column5 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn6 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn7 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.AttachWithMainMessage3 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.btnAddFileFour = new System.Windows.Forms.Button();
		this.txtMsgFour = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage8 = new System.Windows.Forms.TabPage();
		this.tableLayoutPanel3 = new System.Windows.Forms.TableLayoutPanel();
		this.groupBox15 = new System.Windows.Forms.GroupBox();
		this.panel5 = new System.Windows.Forms.Panel();
		this.materialButton23 = new System.Windows.Forms.Button();
		this.webBrowser5 = new System.Windows.Forms.WebBrowser();
		this.groupBox5 = new System.Windows.Forms.GroupBox();
		this.dataGridView5 = new System.Windows.Forms.DataGridView();
		this.Column6 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn8 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn9 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.AttachWithMainMessage4 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.btnAddFileFive = new System.Windows.Forms.Button();
		this.txtMsgFive = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.imageList2 = new System.Windows.Forms.ImageList(this.components);
		this.materialCard1 = new HelloWhats.UI.MainCard();
		this.lblCount = new System.Windows.Forms.Label();
		this.btnDownloadSample = new System.Windows.Forms.Button();
		this.btnUploadExcel = new System.Windows.Forms.Button();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.gridTargets = new System.Windows.Forms.DataGridView();
		this.Number = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.tabPage2 = new System.Windows.Forms.TabPage();
		this.materialCard4 = new HelloWhats.UI.MainCard();
		this.materialButton2 = new System.Windows.Forms.Button();
		this.btnStartGroup = new System.Windows.Forms.Button();
		this.materialLabel10 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageToGroup = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel11 = new System.Windows.Forms.Label();
		this.txtdelayAfterEveryMessageFromGroup = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel12 = new System.Windows.Forms.Label();
		this.materialCheckbox3 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialCheckbox4 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialLabel13 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesGroup = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel14 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesToGroup = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel15 = new System.Windows.Forms.Label();
		this.txtdelayAfterMessagesFromGroup = new HelloWhats.CustomInputs.Int32TextBox();
		this.materialLabel16 = new System.Windows.Forms.Label();
		this.materialLabel17 = new System.Windows.Forms.Label();
		this.materialCard5 = new HelloWhats.UI.MainCard();
		this.button2 = new System.Windows.Forms.Button();
		this.button6 = new System.Windows.Forms.Button();
		this.button7 = new System.Windows.Forms.Button();
		this.button8 = new System.Windows.Forms.Button();
		this.materialButton14 = new System.Windows.Forms.Button();
		this.materialLabel18 = new System.Windows.Forms.Label();
		this.materialTabSelector1 = new MaterialSkin.Controls.MaterialTabSelector();
		this.materialTabControl1 = new MaterialSkin.Controls.MaterialTabControl();
		this.tabPage7 = new System.Windows.Forms.TabPage();
		this.groupBox16 = new System.Windows.Forms.GroupBox();
		this.panel6 = new System.Windows.Forms.Panel();
		this.materialButton26 = new System.Windows.Forms.Button();
		this.webBrowser6 = new System.Windows.Forms.WebBrowser();
		this.groupBox6 = new System.Windows.Forms.GroupBox();
		this.dataGridView6 = new System.Windows.Forms.DataGridView();
		this.Column7 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn10 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn11 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ColumnC1 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.materialButton4 = new System.Windows.Forms.Button();
		this.txtMsgOneGroup = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage9 = new System.Windows.Forms.TabPage();
		this.groupBox17 = new System.Windows.Forms.GroupBox();
		this.panel7 = new System.Windows.Forms.Panel();
		this.materialButton27 = new System.Windows.Forms.Button();
		this.webBrowser7 = new System.Windows.Forms.WebBrowser();
		this.groupBox7 = new System.Windows.Forms.GroupBox();
		this.dataGridView7 = new System.Windows.Forms.DataGridView();
		this.Column8 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn12 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn13 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ColumnS2 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.materialButton5 = new System.Windows.Forms.Button();
		this.txtMsgTwoGroup = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage10 = new System.Windows.Forms.TabPage();
		this.groupBox18 = new System.Windows.Forms.GroupBox();
		this.panel8 = new System.Windows.Forms.Panel();
		this.materialButton28 = new System.Windows.Forms.Button();
		this.webBrowser8 = new System.Windows.Forms.WebBrowser();
		this.groupBox8 = new System.Windows.Forms.GroupBox();
		this.dataGridView8 = new System.Windows.Forms.DataGridView();
		this.Column9 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn14 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn15 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ColumnS3 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.materialButton6 = new System.Windows.Forms.Button();
		this.txtMsgTHreeGroup = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage11 = new System.Windows.Forms.TabPage();
		this.groupBox19 = new System.Windows.Forms.GroupBox();
		this.panel9 = new System.Windows.Forms.Panel();
		this.materialButton29 = new System.Windows.Forms.Button();
		this.webBrowser9 = new System.Windows.Forms.WebBrowser();
		this.groupBox9 = new System.Windows.Forms.GroupBox();
		this.dataGridView9 = new System.Windows.Forms.DataGridView();
		this.Column10 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn16 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn17 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ColumnS4 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.materialButton7 = new System.Windows.Forms.Button();
		this.txtMsgFourGroup = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.tabPage12 = new System.Windows.Forms.TabPage();
		this.groupBox20 = new System.Windows.Forms.GroupBox();
		this.panel10 = new System.Windows.Forms.Panel();
		this.materialButton30 = new System.Windows.Forms.Button();
		this.webBrowser10 = new System.Windows.Forms.WebBrowser();
		this.groupBox10 = new System.Windows.Forms.GroupBox();
		this.dataGridView10 = new System.Windows.Forms.DataGridView();
		this.Column11 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn18 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.dataGridViewTextBoxColumn19 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ColumnS5 = new System.Windows.Forms.DataGridViewCheckBoxColumn();
		this.materialButton8 = new System.Windows.Forms.Button();
		this.txtMsgFiveGroup = new MaterialSkin.Controls.MaterialMultiLineTextBox2();
		this.materialCard6 = new HelloWhats.UI.MainCard();
		this.lblCountGroup = new System.Windows.Forms.Label();
		this.btnDownloadSampleGroup = new System.Windows.Forms.Button();
		this.btnUploadExcelGroup = new System.Windows.Forms.Button();
		this.materialLabel19 = new System.Windows.Forms.Label();
		this.gridTargetsGroup = new System.Windows.Forms.DataGridView();
		this.dataGridViewTextBoxColumn2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.GroupID = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.CanSend = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Tools = new System.Windows.Forms.TabPage();
		this.imageListMainTabs = new System.Windows.Forms.ImageList(this.components);
		this.lblSection = new System.Windows.Forms.Label();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
		this.contextMenuStrip1 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.keyMarkersToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.randomNumberToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.builtInVariableToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.label1 = new System.Windows.Forms.Label();
		this.contextMenuStrip2 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.addCountryCodeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.importNumbersToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.removeDuplicatesToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.deleteAllRowsToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.contextMenuStrip3 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.addCaptionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.materialButton31 = new System.Windows.Forms.Button();
		this.materialButton34 = new System.Windows.Forms.Button();
		this.chkDarkMode = new System.Windows.Forms.CheckBox();
		this.materialButton35 = new System.Windows.Forms.Button();
		this.contextMenuStrip4 = new System.Windows.Forms.ContextMenuStrip(this.components);
		this.toolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
		this.locationToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.contactToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.audioRecordingToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.stickerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.videoNoteToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.tabMain.SuspendLayout();
		this.tabPage1.SuspendLayout();
		this.materialCard3.SuspendLayout();
		this.materialCard2.SuspendLayout();
		this.materialTabControl2.SuspendLayout();
		this.tabPage3.SuspendLayout();
		this.tableLayoutPanel1.SuspendLayout();
		this.groupBox11.SuspendLayout();
		this.panel1.SuspendLayout();
		this.groupBox1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		this.tabPage4.SuspendLayout();
		this.tableLayoutPanel2.SuspendLayout();
		this.groupBox12.SuspendLayout();
		this.panel2.SuspendLayout();
		this.groupBox2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView2).BeginInit();
		this.tabPage5.SuspendLayout();
		this.tableLayoutPanel5.SuspendLayout();
		this.groupBox13.SuspendLayout();
		this.panel3.SuspendLayout();
		this.groupBox3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView3).BeginInit();
		this.tabPage6.SuspendLayout();
		this.tableLayoutPanel4.SuspendLayout();
		this.groupBox14.SuspendLayout();
		this.panel4.SuspendLayout();
		this.groupBox4.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView4).BeginInit();
		this.tabPage8.SuspendLayout();
		this.tableLayoutPanel3.SuspendLayout();
		this.groupBox15.SuspendLayout();
		this.panel5.SuspendLayout();
		this.groupBox5.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView5).BeginInit();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargets).BeginInit();
		this.tabPage2.SuspendLayout();
		this.materialCard4.SuspendLayout();
		this.materialCard5.SuspendLayout();
		this.materialTabControl1.SuspendLayout();
		this.tabPage7.SuspendLayout();
		this.groupBox16.SuspendLayout();
		this.panel6.SuspendLayout();
		this.groupBox6.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView6).BeginInit();
		this.tabPage9.SuspendLayout();
		this.groupBox17.SuspendLayout();
		this.panel7.SuspendLayout();
		this.groupBox7.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView7).BeginInit();
		this.tabPage10.SuspendLayout();
		this.groupBox18.SuspendLayout();
		this.panel8.SuspendLayout();
		this.groupBox8.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView8).BeginInit();
		this.tabPage11.SuspendLayout();
		this.groupBox19.SuspendLayout();
		this.panel9.SuspendLayout();
		this.groupBox9.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView9).BeginInit();
		this.tabPage12.SuspendLayout();
		this.groupBox20.SuspendLayout();
		this.panel10.SuspendLayout();
		this.groupBox10.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView10).BeginInit();
		this.materialCard6.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).BeginInit();
		this.Tools.SuspendLayout();
		this.contextMenuStrip1.SuspendLayout();
		this.contextMenuStrip2.SuspendLayout();
		this.contextMenuStrip3.SuspendLayout();
		this.contextMenuStrip4.SuspendLayout();
		base.SuspendLayout();
		this.tabMain.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tabMain.Controls.Add(this.tabPage1);
		this.tabMain.Controls.Add(this.tabPage2);
		this.tabMain.Controls.Add(this.Tools);
		this.tabMain.Depth = 0;
		this.tabMain.ImageList = this.imageListMainTabs;
		this.tabMain.Location = new System.Drawing.Point(2, 52);
		this.tabMain.Margin = new System.Windows.Forms.Padding(2);
		this.tabMain.MouseState = MaterialSkin.MouseState.HOVER;
		this.tabMain.Multiline = true;
		this.tabMain.Name = "tabMain";
		this.tabMain.SelectedIndex = 0;
		this.tabMain.Size = new System.Drawing.Size(1324, 713);
		this.tabMain.TabIndex = 0;
		this.tabMain.SelectedIndexChanged += new System.EventHandler(tabMain_SelectedIndexChanged);
		this.tabPage1.AllowDrop = true;
		this.tabPage1.BackColor = System.Drawing.Color.White;
		this.tabPage1.Controls.Add(this.materialCard3);
		this.tabPage1.Controls.Add(this.materialCard2);
		this.tabPage1.Controls.Add(this.materialCard1);
		this.tabPage1.ImageKey = "icons8_user_96px.png";
		this.tabPage1.Location = new System.Drawing.Point(4, 39);
		this.tabPage1.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage1.Name = "tabPage1";
		this.tabPage1.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage1.Size = new System.Drawing.Size(1316, 670);
		this.tabPage1.TabIndex = 0;
		this.tabPage1.Text = "Contact Sender";
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.btnStart);
		this.materialCard3.Controls.Add(this.materialLabel7);
		this.materialCard3.Controls.Add(this.txtdelayAfterEveryMessageTo);
		this.materialCard3.Controls.Add(this.materialLabel8);
		this.materialCard3.Controls.Add(this.txtdelayAfterEveryMessageFrom);
		this.materialCard3.Controls.Add(this.materialLabel9);
		this.materialCard3.Controls.Add(this.materialCheckbox2);
		this.materialCard3.Controls.Add(this.materialCheckbox1);
		this.materialCard3.Controls.Add(this.materialLabel6);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessages);
		this.materialCard3.Controls.Add(this.materialLabel5);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessagesTo);
		this.materialCard3.Controls.Add(this.materialLabel4);
		this.materialCard3.Controls.Add(this.txtdelayAfterMessagesFrom);
		this.materialCard3.Controls.Add(this.materialLabel3);
		this.materialCard3.Controls.Add(this.De);
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(309, 544);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.Size = new System.Drawing.Size(995, 128);
		this.materialCard3.TabIndex = 3;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Location = new System.Drawing.Point(796, 24);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.Size = new System.Drawing.Size(186, 37);
		this.materialButton1.TabIndex = 20;
		this.materialButton1.Text = "Clear";
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.btnStart.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.btnStart.AutoSize = false;
		this.btnStart.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnStart.Location = new System.Drawing.Point(796, 76);
		this.btnStart.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnStart.Name = "btnStart";
		this.btnStart.Size = new System.Drawing.Size(186, 37);
		this.btnStart.TabIndex = 19;
		this.btnStart.Text = "Start Campaign";
		this.btnStart.UseVisualStyleBackColor = true;
		this.btnStart.Click += new System.EventHandler(btnStart_Click);
		this.materialLabel7.AutoSize = true;
		this.materialLabel7.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel7.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel7.Location = new System.Drawing.Point(244, 87);
		this.materialLabel7.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel7.Name = "materialLabel7";
		this.materialLabel7.Size = new System.Drawing.Size(206, 17);
		this.materialLabel7.TabIndex = 18;
		this.materialLabel7.Text = "seconds before every message";
		this.txtdelayAfterEveryMessageTo.Location = new System.Drawing.Point(197, 84);
		this.txtdelayAfterEveryMessageTo.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterEveryMessageTo.Name = "txtdelayAfterEveryMessageTo";
		this.txtdelayAfterEveryMessageTo.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterEveryMessageTo.TabIndex = 17;
		this.txtdelayAfterEveryMessageTo.Text = "8";
		this.materialLabel8.AutoSize = true;
		this.materialLabel8.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel8.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel8.Location = new System.Drawing.Point(160, 84);
		this.materialLabel8.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel8.Name = "materialLabel8";
		this.materialLabel8.Size = new System.Drawing.Size(20, 17);
		this.materialLabel8.TabIndex = 16;
		this.materialLabel8.Text = "to";
		this.txtdelayAfterEveryMessageFrom.Location = new System.Drawing.Point(112, 84);
		this.txtdelayAfterEveryMessageFrom.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterEveryMessageFrom.Name = "txtdelayAfterEveryMessageFrom";
		this.txtdelayAfterEveryMessageFrom.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterEveryMessageFrom.TabIndex = 15;
		this.txtdelayAfterEveryMessageFrom.Text = "4";
		this.materialLabel9.AutoSize = true;
		this.materialLabel9.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel9.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel9.Location = new System.Drawing.Point(54, 88);
		this.materialLabel9.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel9.Name = "materialLabel9";
		this.materialLabel9.Size = new System.Drawing.Size(36, 17);
		this.materialLabel9.TabIndex = 14;
		this.materialLabel9.Text = "Wait";
		this.materialCheckbox2.AutoSize = true;
		this.materialCheckbox2.Depth = 0;
		this.materialCheckbox2.Location = new System.Drawing.Point(9, 80);
		this.materialCheckbox2.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox2.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox2.Name = "materialCheckbox2";
		this.materialCheckbox2.ReadOnly = true;
		this.materialCheckbox2.Ripple = true;
		this.materialCheckbox2.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox2.TabIndex = 13000;
		this.materialCheckbox2.UseVisualStyleBackColor = true;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(9, 46);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = true;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox1.TabIndex = 1200;
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialLabel6.AutoSize = true;
		this.materialLabel6.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel6.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel6.Location = new System.Drawing.Point(433, 54);
		this.materialLabel6.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel6.Name = "materialLabel6";
		this.materialLabel6.Size = new System.Drawing.Size(72, 17);
		this.materialLabel6.TabIndex = 11;
		this.materialLabel6.Text = "messages";
		this.txtdelayAfterMessages.Location = new System.Drawing.Point(394, 51);
		this.txtdelayAfterMessages.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessages.Name = "txtdelayAfterMessages";
		this.txtdelayAfterMessages.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessages.TabIndex = 10;
		this.txtdelayAfterMessages.Text = "10";
		this.materialLabel5.AutoSize = true;
		this.materialLabel5.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel5.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel5.Location = new System.Drawing.Point(244, 54);
		this.materialLabel5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(137, 17);
		this.materialLabel5.TabIndex = 9;
		this.materialLabel5.Text = "seconds after every ";
		this.txtdelayAfterMessagesTo.Location = new System.Drawing.Point(197, 51);
		this.txtdelayAfterMessagesTo.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesTo.Name = "txtdelayAfterMessagesTo";
		this.txtdelayAfterMessagesTo.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesTo.TabIndex = 8;
		this.txtdelayAfterMessagesTo.Text = "20";
		this.materialLabel4.AutoSize = true;
		this.materialLabel4.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel4.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel4.Location = new System.Drawing.Point(160, 51);
		this.materialLabel4.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(20, 17);
		this.materialLabel4.TabIndex = 7;
		this.materialLabel4.Text = "to";
		this.txtdelayAfterMessagesFrom.Location = new System.Drawing.Point(112, 51);
		this.txtdelayAfterMessagesFrom.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesFrom.Name = "txtdelayAfterMessagesFrom";
		this.txtdelayAfterMessagesFrom.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesFrom.TabIndex = 6;
		this.txtdelayAfterMessagesFrom.Text = "10";
		this.materialLabel3.AutoSize = true;
		this.materialLabel3.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel3.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel3.Location = new System.Drawing.Point(54, 55);
		this.materialLabel3.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(36, 17);
		this.materialLabel3.TabIndex = 5;
		this.materialLabel3.Text = "Wait";
		this.De.AutoSize = true;
		this.De.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.De.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.De.Location = new System.Drawing.Point(13, 24);
		this.De.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.De.Name = "De";
		this.De.Size = new System.Drawing.Size(99, 17);
		this.De.TabIndex = 4;
		this.De.Text = "Delay Settings";
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.button5);
		this.materialCard2.Controls.Add(this.button4);
		this.materialCard2.Controls.Add(this.button3);
		this.materialCard2.Controls.Add(this.button1);
		this.materialCard2.Controls.Add(this.materialButton13);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.materialTabSelector2);
		this.materialCard2.Controls.Add(this.materialTabControl2);
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(309, 14);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.Size = new System.Drawing.Size(995, 516);
		this.materialCard2.TabIndex = 2;
		this.button5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button5.Image = HelloWhats.Properties.Resources.icons8_bold_24px;
		this.button5.Location = new System.Drawing.Point(767, 7);
		this.button5.Margin = new System.Windows.Forms.Padding(2);
		this.button5.Name = "button5";
		this.button5.Size = new System.Drawing.Size(26, 25);
		this.button5.TabIndex = 96;
		this.button5.UseVisualStyleBackColor = true;
		this.button5.Click += new System.EventHandler(button5_Click);
		this.button4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button4.Image = HelloWhats.Properties.Resources.icons8_italic_24px;
		this.button4.Location = new System.Drawing.Point(798, 7);
		this.button4.Margin = new System.Windows.Forms.Padding(2);
		this.button4.Name = "button4";
		this.button4.Size = new System.Drawing.Size(26, 25);
		this.button4.TabIndex = 95;
		this.button4.UseVisualStyleBackColor = true;
		this.button4.Click += new System.EventHandler(button4_Click);
		this.button3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button3.Image = HelloWhats.Properties.Resources.icons8_quote_left_24px;
		this.button3.Location = new System.Drawing.Point(829, 7);
		this.button3.Margin = new System.Windows.Forms.Padding(2);
		this.button3.Name = "button3";
		this.button3.Size = new System.Drawing.Size(26, 25);
		this.button3.TabIndex = 94;
		this.button3.UseVisualStyleBackColor = true;
		this.button3.Click += new System.EventHandler(button3_Click);
		this.button1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button1.Image = HelloWhats.Properties.Resources.icons8_strikethrough_24px_1;
		this.button1.Location = new System.Drawing.Point(860, 7);
		this.button1.Margin = new System.Windows.Forms.Padding(2);
		this.button1.Name = "button1";
		this.button1.Size = new System.Drawing.Size(26, 25);
		this.button1.TabIndex = 93;
		this.button1.UseVisualStyleBackColor = true;
		this.button1.Click += new System.EventHandler(button1_Click);
		this.materialButton13.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton13.AutoSize = false;
		this.materialButton13.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton13.Location = new System.Drawing.Point(911, 7);
		this.materialButton13.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton13.Name = "materialButton13";
		this.materialButton13.Size = new System.Drawing.Size(43, 25);
		this.materialButton13.TabIndex = 5;
		this.materialButton13.UseVisualStyleBackColor = true;
		this.materialButton13.Click += new System.EventHandler(materialButton13_Click);
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel2.Location = new System.Drawing.Point(14, 9);
		this.materialLabel2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(72, 17);
		this.materialLabel2.TabIndex = 3;
		this.materialLabel2.Text = "Messages";
		this.materialTabSelector2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTabSelector2.BaseTabControl = this.materialTabControl2;
		this.materialTabSelector2.CharacterCasing = MaterialSkin.Controls.MaterialTabSelector.CustomCharacterCasing.Normal;
		this.materialTabSelector2.Depth = 0;
		this.materialTabSelector2.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTabSelector2.Location = new System.Drawing.Point(0, 36);
		this.materialTabSelector2.Margin = new System.Windows.Forms.Padding(2);
		this.materialTabSelector2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialTabSelector2.Name = "materialTabSelector2";
		this.materialTabSelector2.Size = new System.Drawing.Size(993, 39);
		this.materialTabSelector2.TabIndex = 1;
		this.materialTabSelector2.Text = "materialTabSelector2";
		this.materialTabControl2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTabControl2.Controls.Add(this.tabPage3);
		this.materialTabControl2.Controls.Add(this.tabPage4);
		this.materialTabControl2.Controls.Add(this.tabPage5);
		this.materialTabControl2.Controls.Add(this.tabPage6);
		this.materialTabControl2.Controls.Add(this.tabPage8);
		this.materialTabControl2.Depth = 0;
		this.materialTabControl2.ImageList = this.imageList2;
		this.materialTabControl2.Location = new System.Drawing.Point(5, 82);
		this.materialTabControl2.Margin = new System.Windows.Forms.Padding(2);
		this.materialTabControl2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialTabControl2.Multiline = true;
		this.materialTabControl2.Name = "materialTabControl2";
		this.materialTabControl2.SelectedIndex = 0;
		this.materialTabControl2.Size = new System.Drawing.Size(987, 424);
		this.materialTabControl2.TabIndex = 0;
		this.tabPage3.AutoScroll = true;
		this.tabPage3.BackColor = System.Drawing.Color.White;
		this.tabPage3.Controls.Add(this.tableLayoutPanel1);
		this.tabPage3.Controls.Add(this.groupBox1);
		this.tabPage3.Controls.Add(this.txtMsgOne);
		this.tabPage3.ImageKey = "icons8_speech_24px.png";
		this.tabPage3.Location = new System.Drawing.Point(4, 23);
		this.tabPage3.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage3.Name = "tabPage3";
		this.tabPage3.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage3.Size = new System.Drawing.Size(979, 397);
		this.tabPage3.TabIndex = 0;
		this.tabPage3.Text = "Message 1";
		this.tableLayoutPanel1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel1.ColumnCount = 1;
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Controls.Add(this.groupBox11, 0, 0);
		this.tableLayoutPanel1.Location = new System.Drawing.Point(8, 312);
		this.tableLayoutPanel1.Margin = new System.Windows.Forms.Padding(2);
		this.tableLayoutPanel1.Name = "tableLayoutPanel1";
		this.tableLayoutPanel1.RowCount = 1;
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Size = new System.Drawing.Size(965, 80);
		this.tableLayoutPanel1.TabIndex = 3;
		this.groupBox11.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox11.Controls.Add(this.panel1);
		this.groupBox11.Location = new System.Drawing.Point(2, 6);
		this.groupBox11.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox11.Name = "groupBox11";
		this.groupBox11.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox11.Size = new System.Drawing.Size(961, 72);
		this.groupBox11.TabIndex = 2;
		this.groupBox11.TabStop = false;
		this.groupBox11.Text = "Polls";
		this.panel1.AutoScroll = true;
		this.panel1.Controls.Add(this.materialButton19);
		this.panel1.Controls.Add(this.webBrowser1);
		this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel1.Location = new System.Drawing.Point(2, 15);
		this.panel1.Margin = new System.Windows.Forms.Padding(2);
		this.panel1.Name = "panel1";
		this.panel1.Size = new System.Drawing.Size(957, 55);
		this.panel1.TabIndex = 0;
		this.materialButton19.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton19.AutoSize = false;
		this.materialButton19.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton19.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton19.Location = new System.Drawing.Point(19, 11);
		this.materialButton19.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton19.Name = "materialButton19";
		this.materialButton19.Size = new System.Drawing.Size(155, 30);
		this.materialButton19.TabIndex = 5;
		this.materialButton19.Text = "Add POLL";
		this.materialButton19.UseVisualStyleBackColor = true;
		this.materialButton19.Click += new System.EventHandler(materialButton19_Click);
		this.webBrowser1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser1.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser1.Location = new System.Drawing.Point(215, 2);
		this.webBrowser1.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser1.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser1.Name = "webBrowser1";
		this.webBrowser1.Size = new System.Drawing.Size(727, 47);
		this.webBrowser1.TabIndex = 2;
		this.groupBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox1.Controls.Add(this.dataGridView1);
		this.groupBox1.Controls.Add(this.btnAddFileOne);
		this.groupBox1.Location = new System.Drawing.Point(757, 6);
		this.groupBox1.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox1.Name = "groupBox1";
		this.groupBox1.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox1.Size = new System.Drawing.Size(217, 294);
		this.groupBox1.TabIndex = 1;
		this.groupBox1.TabStop = false;
		this.groupBox1.Text = "Attachments";
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.SelectedFile, this.Column13, this.AttachWithMainMessage);
		this.dataGridView1.Location = new System.Drawing.Point(14, 78);
		this.dataGridView1.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView1.MultiSelect = false;
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView1.Size = new System.Drawing.Size(197, 213);
		this.dataGridView1.TabIndex = 1;
		this.dataGridView1.CellMouseDown += new System.Windows.Forms.DataGridViewCellMouseEventHandler(dataGridView1_CellMouseDown);
		this.dataGridView1.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView1_MouseClick);
		this.Column1.HeaderText = "Type";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.SelectedFile.HeaderText = "File";
		this.SelectedFile.Name = "SelectedFile";
		this.SelectedFile.ReadOnly = true;
		this.Column13.HeaderText = "Caption";
		this.Column13.Name = "Column13";
		this.Column13.ReadOnly = true;
		this.AttachWithMainMessage.FillWeight = 250f;
		this.AttachWithMainMessage.HeaderText = "Attach With Main Message";
		this.AttachWithMainMessage.Name = "AttachWithMainMessage";
		this.AttachWithMainMessage.ReadOnly = true;
		this.AttachWithMainMessage.Resizable = System.Windows.Forms.DataGridViewTriState.True;
		this.AttachWithMainMessage.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
		this.btnAddFileOne.AutoSize = false;
		this.btnAddFileOne.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAddFileOne.Location = new System.Drawing.Point(16, 28);
		this.btnAddFileOne.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnAddFileOne.Name = "btnAddFileOne";
		this.btnAddFileOne.Size = new System.Drawing.Size(196, 29);
		this.btnAddFileOne.TabIndex = 0;
		this.btnAddFileOne.Text = "Add file";
		this.btnAddFileOne.UseVisualStyleBackColor = true;
		this.btnAddFileOne.Click += new System.EventHandler(btnAddFileOne_Click_1);
		this.txtMsgOne.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgOne.AnimateReadOnly = false;
		this.txtMsgOne.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgOne.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgOne.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgOne.Depth = 0;
		this.txtMsgOne.HideSelection = true;
		this.txtMsgOne.Hint = "* Your first nessage";
		this.txtMsgOne.Location = new System.Drawing.Point(5, 8);
		this.txtMsgOne.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgOne.MaxLength = 32767;
		this.txtMsgOne.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgOne.Name = "txtMsgOne";
		this.txtMsgOne.PasswordChar = '\0';
		this.txtMsgOne.ReadOnly = false;
		this.txtMsgOne.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgOne.SelectedText = "";
		this.txtMsgOne.SelectionLength = 0;
		this.txtMsgOne.SelectionStart = 0;
		this.txtMsgOne.ShortcutsEnabled = true;
		this.txtMsgOne.Size = new System.Drawing.Size(736, 294);
		this.txtMsgOne.TabIndex = 0;
		this.txtMsgOne.TabStop = false;
		this.txtMsgOne.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgOne.UseSystemPasswordChar = false;
		this.tabPage4.Controls.Add(this.tableLayoutPanel2);
		this.tabPage4.Controls.Add(this.groupBox2);
		this.tabPage4.Controls.Add(this.txtMsgTwo);
		this.tabPage4.ImageKey = "icons8_speech_24px.png";
		this.tabPage4.Location = new System.Drawing.Point(4, 23);
		this.tabPage4.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage4.Name = "tabPage4";
		this.tabPage4.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage4.Size = new System.Drawing.Size(979, 397);
		this.tabPage4.TabIndex = 1;
		this.tabPage4.Text = "Message 2";
		this.tabPage4.UseVisualStyleBackColor = true;
		this.tableLayoutPanel2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel2.ColumnCount = 1;
		this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel2.Controls.Add(this.groupBox12, 0, 0);
		this.tableLayoutPanel2.Location = new System.Drawing.Point(8, 312);
		this.tableLayoutPanel2.Margin = new System.Windows.Forms.Padding(2);
		this.tableLayoutPanel2.Name = "tableLayoutPanel2";
		this.tableLayoutPanel2.RowCount = 1;
		this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel2.Size = new System.Drawing.Size(965, 80);
		this.tableLayoutPanel2.TabIndex = 7;
		this.groupBox12.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox12.Controls.Add(this.panel2);
		this.groupBox12.Location = new System.Drawing.Point(2, 6);
		this.groupBox12.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox12.Name = "groupBox12";
		this.groupBox12.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox12.Size = new System.Drawing.Size(961, 72);
		this.groupBox12.TabIndex = 6;
		this.groupBox12.TabStop = false;
		this.groupBox12.Text = "Polls";
		this.panel2.AutoScroll = true;
		this.panel2.Controls.Add(this.materialButton20);
		this.panel2.Controls.Add(this.webBrowser2);
		this.panel2.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel2.Location = new System.Drawing.Point(2, 15);
		this.panel2.Margin = new System.Windows.Forms.Padding(2);
		this.panel2.Name = "panel2";
		this.panel2.Size = new System.Drawing.Size(957, 55);
		this.panel2.TabIndex = 0;
		this.materialButton20.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton20.AutoSize = false;
		this.materialButton20.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton20.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton20.Location = new System.Drawing.Point(19, 11);
		this.materialButton20.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton20.Name = "materialButton20";
		this.materialButton20.Size = new System.Drawing.Size(155, 32);
		this.materialButton20.TabIndex = 6;
		this.materialButton20.Text = "Add Poll";
		this.materialButton20.UseVisualStyleBackColor = true;
		this.materialButton20.Click += new System.EventHandler(materialButton20_Click);
		this.webBrowser2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser2.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser2.Location = new System.Drawing.Point(216, 2);
		this.webBrowser2.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser2.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser2.Name = "webBrowser2";
		this.webBrowser2.Size = new System.Drawing.Size(727, 49);
		this.webBrowser2.TabIndex = 2;
		this.groupBox2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox2.Controls.Add(this.dataGridView2);
		this.groupBox2.Controls.Add(this.btnAddFileTwo);
		this.groupBox2.Location = new System.Drawing.Point(757, 6);
		this.groupBox2.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox2.Name = "groupBox2";
		this.groupBox2.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox2.Size = new System.Drawing.Size(217, 294);
		this.groupBox2.TabIndex = 5;
		this.groupBox2.TabStop = false;
		this.groupBox2.Text = "Attachments";
		this.dataGridView2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView2.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView2.Columns.AddRange(this.Column12, this.Column3, this.dataGridViewTextBoxColumn3, this.AttachWithMainMessage1);
		this.dataGridView2.Location = new System.Drawing.Point(14, 78);
		this.dataGridView2.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView2.MultiSelect = false;
		this.dataGridView2.Name = "dataGridView2";
		this.dataGridView2.RowTemplate.Height = 24;
		this.dataGridView2.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView2.Size = new System.Drawing.Size(197, 213);
		this.dataGridView2.TabIndex = 2;
		this.dataGridView2.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView2_MouseClick);
		this.Column12.HeaderText = "Type";
		this.Column12.Name = "Column12";
		this.Column12.ReadOnly = true;
		this.Column3.HeaderText = "File";
		this.Column3.Name = "Column3";
		this.Column3.ReadOnly = true;
		this.dataGridViewTextBoxColumn3.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn3.Name = "dataGridViewTextBoxColumn3";
		this.AttachWithMainMessage1.HeaderText = "Attach With Main Message";
		this.AttachWithMainMessage1.Name = "AttachWithMainMessage1";
		this.AttachWithMainMessage1.ReadOnly = true;
		this.btnAddFileTwo.AutoSize = false;
		this.btnAddFileTwo.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAddFileTwo.Location = new System.Drawing.Point(16, 28);
		this.btnAddFileTwo.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnAddFileTwo.Name = "btnAddFileTwo";
		this.btnAddFileTwo.Size = new System.Drawing.Size(196, 29);
		this.btnAddFileTwo.TabIndex = 0;
		this.btnAddFileTwo.Text = "Add file";
		this.btnAddFileTwo.UseVisualStyleBackColor = true;
		this.btnAddFileTwo.Click += new System.EventHandler(btnAddFileTwo_Click);
		this.txtMsgTwo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgTwo.AnimateReadOnly = false;
		this.txtMsgTwo.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgTwo.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgTwo.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgTwo.Depth = 0;
		this.txtMsgTwo.HideSelection = true;
		this.txtMsgTwo.Hint = "Your second Message";
		this.txtMsgTwo.Location = new System.Drawing.Point(4, 8);
		this.txtMsgTwo.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgTwo.MaxLength = 32767;
		this.txtMsgTwo.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgTwo.Name = "txtMsgTwo";
		this.txtMsgTwo.PasswordChar = '\0';
		this.txtMsgTwo.ReadOnly = false;
		this.txtMsgTwo.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgTwo.SelectedText = "";
		this.txtMsgTwo.SelectionLength = 0;
		this.txtMsgTwo.SelectionStart = 0;
		this.txtMsgTwo.ShortcutsEnabled = true;
		this.txtMsgTwo.Size = new System.Drawing.Size(736, 294);
		this.txtMsgTwo.TabIndex = 4;
		this.txtMsgTwo.TabStop = false;
		this.txtMsgTwo.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgTwo.UseSystemPasswordChar = false;
		this.tabPage5.Controls.Add(this.tableLayoutPanel5);
		this.tabPage5.Controls.Add(this.groupBox3);
		this.tabPage5.Controls.Add(this.txtMsgThree);
		this.tabPage5.ImageKey = "icons8_speech_24px.png";
		this.tabPage5.Location = new System.Drawing.Point(4, 23);
		this.tabPage5.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage5.Name = "tabPage5";
		this.tabPage5.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage5.Size = new System.Drawing.Size(979, 397);
		this.tabPage5.TabIndex = 2;
		this.tabPage5.Text = "Message 3";
		this.tabPage5.UseVisualStyleBackColor = true;
		this.tableLayoutPanel5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel5.ColumnCount = 1;
		this.tableLayoutPanel5.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel5.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 15f));
		this.tableLayoutPanel5.Controls.Add(this.groupBox13, 0, 0);
		this.tableLayoutPanel5.Location = new System.Drawing.Point(8, 312);
		this.tableLayoutPanel5.Margin = new System.Windows.Forms.Padding(2);
		this.tableLayoutPanel5.Name = "tableLayoutPanel5";
		this.tableLayoutPanel5.RowCount = 1;
		this.tableLayoutPanel5.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel5.Size = new System.Drawing.Size(965, 80);
		this.tableLayoutPanel5.TabIndex = 5;
		this.groupBox13.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox13.Controls.Add(this.panel3);
		this.groupBox13.Location = new System.Drawing.Point(2, 6);
		this.groupBox13.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox13.Name = "groupBox13";
		this.groupBox13.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox13.Size = new System.Drawing.Size(961, 72);
		this.groupBox13.TabIndex = 4;
		this.groupBox13.TabStop = false;
		this.groupBox13.Text = "Polls";
		this.panel3.AutoScroll = true;
		this.panel3.Controls.Add(this.materialButton21);
		this.panel3.Controls.Add(this.webBrowser3);
		this.panel3.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel3.Location = new System.Drawing.Point(2, 15);
		this.panel3.Margin = new System.Windows.Forms.Padding(2);
		this.panel3.Name = "panel3";
		this.panel3.Size = new System.Drawing.Size(957, 55);
		this.panel3.TabIndex = 0;
		this.materialButton21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton21.AutoSize = false;
		this.materialButton21.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton21.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton21.Location = new System.Drawing.Point(19, 11);
		this.materialButton21.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton21.Name = "materialButton21";
		this.materialButton21.Size = new System.Drawing.Size(155, 30);
		this.materialButton21.TabIndex = 7;
		this.materialButton21.Text = "Add Poll";
		this.materialButton21.UseVisualStyleBackColor = true;
		this.materialButton21.Click += new System.EventHandler(materialButton21_Click);
		this.webBrowser3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser3.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser3.Location = new System.Drawing.Point(215, 2);
		this.webBrowser3.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser3.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser3.Name = "webBrowser3";
		this.webBrowser3.Size = new System.Drawing.Size(727, 47);
		this.webBrowser3.TabIndex = 2;
		this.groupBox3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox3.Controls.Add(this.dataGridView3);
		this.groupBox3.Controls.Add(this.btnAddFileThree);
		this.groupBox3.Location = new System.Drawing.Point(757, 6);
		this.groupBox3.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox3.Name = "groupBox3";
		this.groupBox3.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox3.Size = new System.Drawing.Size(217, 294);
		this.groupBox3.TabIndex = 3;
		this.groupBox3.TabStop = false;
		this.groupBox3.Text = "Attachments";
		this.dataGridView3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView3.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView3.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView3.Columns.AddRange(this.Column4, this.dataGridViewTextBoxColumn4, this.dataGridViewTextBoxColumn5, this.AttachWithMainMessage2);
		this.dataGridView3.Location = new System.Drawing.Point(14, 78);
		this.dataGridView3.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView3.MultiSelect = false;
		this.dataGridView3.Name = "dataGridView3";
		this.dataGridView3.RowTemplate.Height = 24;
		this.dataGridView3.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView3.Size = new System.Drawing.Size(197, 213);
		this.dataGridView3.TabIndex = 3;
		this.dataGridView3.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView3_MouseClick);
		this.Column4.HeaderText = "Type";
		this.Column4.Name = "Column4";
		this.Column4.ReadOnly = true;
		this.dataGridViewTextBoxColumn4.HeaderText = "File";
		this.dataGridViewTextBoxColumn4.Name = "dataGridViewTextBoxColumn4";
		this.dataGridViewTextBoxColumn4.ReadOnly = true;
		this.dataGridViewTextBoxColumn5.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn5.Name = "dataGridViewTextBoxColumn5";
		this.AttachWithMainMessage2.HeaderText = "Attach With Main Message";
		this.AttachWithMainMessage2.Name = "AttachWithMainMessage2";
		this.AttachWithMainMessage2.ReadOnly = true;
		this.btnAddFileThree.AutoSize = false;
		this.btnAddFileThree.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAddFileThree.Location = new System.Drawing.Point(16, 28);
		this.btnAddFileThree.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnAddFileThree.Name = "btnAddFileThree";
		this.btnAddFileThree.Size = new System.Drawing.Size(196, 29);
		this.btnAddFileThree.TabIndex = 0;
		this.btnAddFileThree.Text = "Add file";
		this.btnAddFileThree.UseVisualStyleBackColor = true;
		this.btnAddFileThree.Click += new System.EventHandler(btnAddFileThree_Click);
		this.txtMsgThree.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgThree.AnimateReadOnly = false;
		this.txtMsgThree.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgThree.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgThree.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgThree.Depth = 0;
		this.txtMsgThree.HideSelection = true;
		this.txtMsgThree.Hint = "Your third Message";
		this.txtMsgThree.Location = new System.Drawing.Point(4, 8);
		this.txtMsgThree.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgThree.MaxLength = 32767;
		this.txtMsgThree.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgThree.Name = "txtMsgThree";
		this.txtMsgThree.PasswordChar = '\0';
		this.txtMsgThree.ReadOnly = false;
		this.txtMsgThree.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgThree.SelectedText = "";
		this.txtMsgThree.SelectionLength = 0;
		this.txtMsgThree.SelectionStart = 0;
		this.txtMsgThree.ShortcutsEnabled = true;
		this.txtMsgThree.Size = new System.Drawing.Size(736, 294);
		this.txtMsgThree.TabIndex = 2;
		this.txtMsgThree.TabStop = false;
		this.txtMsgThree.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgThree.UseSystemPasswordChar = false;
		this.tabPage6.Controls.Add(this.tableLayoutPanel4);
		this.tabPage6.Controls.Add(this.groupBox4);
		this.tabPage6.Controls.Add(this.txtMsgFour);
		this.tabPage6.ImageKey = "icons8_speech_24px.png";
		this.tabPage6.Location = new System.Drawing.Point(4, 23);
		this.tabPage6.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage6.Name = "tabPage6";
		this.tabPage6.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage6.Size = new System.Drawing.Size(979, 397);
		this.tabPage6.TabIndex = 3;
		this.tabPage6.Text = "Message 4";
		this.tabPage6.UseVisualStyleBackColor = true;
		this.tableLayoutPanel4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel4.ColumnCount = 1;
		this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 15f));
		this.tableLayoutPanel4.Controls.Add(this.groupBox14, 0, 0);
		this.tableLayoutPanel4.Location = new System.Drawing.Point(8, 312);
		this.tableLayoutPanel4.Margin = new System.Windows.Forms.Padding(2);
		this.tableLayoutPanel4.Name = "tableLayoutPanel4";
		this.tableLayoutPanel4.RowCount = 1;
		this.tableLayoutPanel4.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel4.Size = new System.Drawing.Size(965, 80);
		this.tableLayoutPanel4.TabIndex = 5;
		this.groupBox14.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox14.Controls.Add(this.panel4);
		this.groupBox14.Location = new System.Drawing.Point(2, 6);
		this.groupBox14.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox14.Name = "groupBox14";
		this.groupBox14.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox14.Size = new System.Drawing.Size(961, 72);
		this.groupBox14.TabIndex = 4;
		this.groupBox14.TabStop = false;
		this.groupBox14.Text = "Polls";
		this.panel4.AutoScroll = true;
		this.panel4.Controls.Add(this.materialButton22);
		this.panel4.Controls.Add(this.webBrowser4);
		this.panel4.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel4.Location = new System.Drawing.Point(2, 15);
		this.panel4.Margin = new System.Windows.Forms.Padding(2);
		this.panel4.Name = "panel4";
		this.panel4.Size = new System.Drawing.Size(957, 55);
		this.panel4.TabIndex = 0;
		this.materialButton22.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton22.AutoSize = false;
		this.materialButton22.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton22.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton22.Location = new System.Drawing.Point(19, 11);
		this.materialButton22.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton22.Name = "materialButton22";
		this.materialButton22.Size = new System.Drawing.Size(155, 30);
		this.materialButton22.TabIndex = 7;
		this.materialButton22.Text = "Add Poll";
		this.materialButton22.UseVisualStyleBackColor = true;
		this.materialButton22.Click += new System.EventHandler(materialButton22_Click);
		this.webBrowser4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser4.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser4.Location = new System.Drawing.Point(215, 2);
		this.webBrowser4.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser4.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser4.Name = "webBrowser4";
		this.webBrowser4.Size = new System.Drawing.Size(727, 47);
		this.webBrowser4.TabIndex = 2;
		this.groupBox4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox4.Controls.Add(this.dataGridView4);
		this.groupBox4.Controls.Add(this.btnAddFileFour);
		this.groupBox4.Location = new System.Drawing.Point(757, 6);
		this.groupBox4.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox4.Name = "groupBox4";
		this.groupBox4.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox4.Size = new System.Drawing.Size(217, 294);
		this.groupBox4.TabIndex = 3;
		this.groupBox4.TabStop = false;
		this.groupBox4.Text = "Attachments";
		this.dataGridView4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView4.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView4.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView4.Columns.AddRange(this.Column5, this.dataGridViewTextBoxColumn6, this.dataGridViewTextBoxColumn7, this.AttachWithMainMessage3);
		this.dataGridView4.Location = new System.Drawing.Point(14, 78);
		this.dataGridView4.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView4.MultiSelect = false;
		this.dataGridView4.Name = "dataGridView4";
		this.dataGridView4.RowTemplate.Height = 24;
		this.dataGridView4.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView4.Size = new System.Drawing.Size(197, 213);
		this.dataGridView4.TabIndex = 3;
		this.dataGridView4.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView4_MouseClick);
		this.Column5.HeaderText = "Type";
		this.Column5.Name = "Column5";
		this.Column5.ReadOnly = true;
		this.dataGridViewTextBoxColumn6.HeaderText = "File";
		this.dataGridViewTextBoxColumn6.Name = "dataGridViewTextBoxColumn6";
		this.dataGridViewTextBoxColumn6.ReadOnly = true;
		this.dataGridViewTextBoxColumn7.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn7.Name = "dataGridViewTextBoxColumn7";
		this.AttachWithMainMessage3.HeaderText = "Attach With Main Message";
		this.AttachWithMainMessage3.Name = "AttachWithMainMessage3";
		this.AttachWithMainMessage3.ReadOnly = true;
		this.btnAddFileFour.AutoSize = false;
		this.btnAddFileFour.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAddFileFour.Location = new System.Drawing.Point(16, 28);
		this.btnAddFileFour.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnAddFileFour.Name = "btnAddFileFour";
		this.btnAddFileFour.Size = new System.Drawing.Size(196, 29);
		this.btnAddFileFour.TabIndex = 0;
		this.btnAddFileFour.Text = "Add file";
		this.btnAddFileFour.UseVisualStyleBackColor = true;
		this.btnAddFileFour.Click += new System.EventHandler(btnAddFileFour_Click);
		this.txtMsgFour.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgFour.AnimateReadOnly = false;
		this.txtMsgFour.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgFour.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgFour.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgFour.Depth = 0;
		this.txtMsgFour.HideSelection = true;
		this.txtMsgFour.Hint = "Your fourth message";
		this.txtMsgFour.Location = new System.Drawing.Point(4, 8);
		this.txtMsgFour.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgFour.MaxLength = 32767;
		this.txtMsgFour.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgFour.Name = "txtMsgFour";
		this.txtMsgFour.PasswordChar = '\0';
		this.txtMsgFour.ReadOnly = false;
		this.txtMsgFour.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgFour.SelectedText = "";
		this.txtMsgFour.SelectionLength = 0;
		this.txtMsgFour.SelectionStart = 0;
		this.txtMsgFour.ShortcutsEnabled = true;
		this.txtMsgFour.Size = new System.Drawing.Size(736, 294);
		this.txtMsgFour.TabIndex = 2;
		this.txtMsgFour.TabStop = false;
		this.txtMsgFour.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgFour.UseSystemPasswordChar = false;
		this.tabPage8.Controls.Add(this.tableLayoutPanel3);
		this.tabPage8.Controls.Add(this.groupBox5);
		this.tabPage8.Controls.Add(this.txtMsgFive);
		this.tabPage8.ImageKey = "icons8_speech_24px.png";
		this.tabPage8.Location = new System.Drawing.Point(4, 23);
		this.tabPage8.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage8.Name = "tabPage8";
		this.tabPage8.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage8.Size = new System.Drawing.Size(979, 397);
		this.tabPage8.TabIndex = 5;
		this.tabPage8.Text = "Message 5";
		this.tabPage8.UseVisualStyleBackColor = true;
		this.tableLayoutPanel3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel3.ColumnCount = 1;
		this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 15f));
		this.tableLayoutPanel3.Controls.Add(this.groupBox15, 0, 0);
		this.tableLayoutPanel3.Location = new System.Drawing.Point(8, 312);
		this.tableLayoutPanel3.Margin = new System.Windows.Forms.Padding(2);
		this.tableLayoutPanel3.Name = "tableLayoutPanel3";
		this.tableLayoutPanel3.RowCount = 1;
		this.tableLayoutPanel3.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel3.Size = new System.Drawing.Size(965, 80);
		this.tableLayoutPanel3.TabIndex = 5;
		this.groupBox15.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox15.Controls.Add(this.panel5);
		this.groupBox15.Location = new System.Drawing.Point(2, 6);
		this.groupBox15.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox15.Name = "groupBox15";
		this.groupBox15.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox15.Size = new System.Drawing.Size(961, 72);
		this.groupBox15.TabIndex = 4;
		this.groupBox15.TabStop = false;
		this.groupBox15.Text = "Polls";
		this.panel5.AutoScroll = true;
		this.panel5.Controls.Add(this.materialButton23);
		this.panel5.Controls.Add(this.webBrowser5);
		this.panel5.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel5.Location = new System.Drawing.Point(2, 15);
		this.panel5.Margin = new System.Windows.Forms.Padding(2);
		this.panel5.Name = "panel5";
		this.panel5.Size = new System.Drawing.Size(957, 55);
		this.panel5.TabIndex = 0;
		this.materialButton23.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton23.AutoSize = false;
		this.materialButton23.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton23.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton23.Location = new System.Drawing.Point(19, 11);
		this.materialButton23.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton23.Name = "materialButton23";
		this.materialButton23.Size = new System.Drawing.Size(155, 30);
		this.materialButton23.TabIndex = 7;
		this.materialButton23.Text = "Add Poll";
		this.materialButton23.UseVisualStyleBackColor = true;
		this.materialButton23.Click += new System.EventHandler(materialButton23_Click);
		this.webBrowser5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser5.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser5.Location = new System.Drawing.Point(215, 2);
		this.webBrowser5.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser5.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser5.Name = "webBrowser5";
		this.webBrowser5.Size = new System.Drawing.Size(727, 47);
		this.webBrowser5.TabIndex = 2;
		this.groupBox5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox5.AutoSize = true;
		this.groupBox5.Controls.Add(this.dataGridView5);
		this.groupBox5.Controls.Add(this.btnAddFileFive);
		this.groupBox5.Location = new System.Drawing.Point(757, 6);
		this.groupBox5.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox5.Name = "groupBox5";
		this.groupBox5.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox5.Size = new System.Drawing.Size(237, 294);
		this.groupBox5.TabIndex = 3;
		this.groupBox5.TabStop = false;
		this.groupBox5.Text = "Attachments";
		this.dataGridView5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView5.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView5.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView5.Columns.AddRange(this.Column6, this.dataGridViewTextBoxColumn8, this.dataGridViewTextBoxColumn9, this.AttachWithMainMessage4);
		this.dataGridView5.Location = new System.Drawing.Point(14, 78);
		this.dataGridView5.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView5.MultiSelect = false;
		this.dataGridView5.Name = "dataGridView5";
		this.dataGridView5.RowTemplate.Height = 24;
		this.dataGridView5.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView5.Size = new System.Drawing.Size(197, 213);
		this.dataGridView5.TabIndex = 3;
		this.dataGridView5.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView5_MouseClick);
		this.Column6.HeaderText = "Type";
		this.Column6.Name = "Column6";
		this.Column6.ReadOnly = true;
		this.dataGridViewTextBoxColumn8.HeaderText = "File";
		this.dataGridViewTextBoxColumn8.Name = "dataGridViewTextBoxColumn8";
		this.dataGridViewTextBoxColumn8.ReadOnly = true;
		this.dataGridViewTextBoxColumn9.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn9.Name = "dataGridViewTextBoxColumn9";
		this.AttachWithMainMessage4.HeaderText = "Attach With Main Message";
		this.AttachWithMainMessage4.Name = "AttachWithMainMessage4";
		this.AttachWithMainMessage4.ReadOnly = true;
		this.btnAddFileFive.AutoSize = false;
		this.btnAddFileFive.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAddFileFive.Location = new System.Drawing.Point(16, 28);
		this.btnAddFileFive.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnAddFileFive.Name = "btnAddFileFive";
		this.btnAddFileFive.Size = new System.Drawing.Size(196, 29);
		this.btnAddFileFive.TabIndex = 0;
		this.btnAddFileFive.Text = "Add file";
		this.btnAddFileFive.UseVisualStyleBackColor = true;
		this.btnAddFileFive.Click += new System.EventHandler(btnAddFileFive_Click);
		this.txtMsgFive.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgFive.AnimateReadOnly = false;
		this.txtMsgFive.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgFive.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgFive.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgFive.Depth = 0;
		this.txtMsgFive.HideSelection = true;
		this.txtMsgFive.Hint = "Your fif'th Message";
		this.txtMsgFive.Location = new System.Drawing.Point(4, 8);
		this.txtMsgFive.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgFive.MaxLength = 32767;
		this.txtMsgFive.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgFive.Name = "txtMsgFive";
		this.txtMsgFive.PasswordChar = '\0';
		this.txtMsgFive.ReadOnly = false;
		this.txtMsgFive.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgFive.SelectedText = "";
		this.txtMsgFive.SelectionLength = 0;
		this.txtMsgFive.SelectionStart = 0;
		this.txtMsgFive.ShortcutsEnabled = true;
		this.txtMsgFive.Size = new System.Drawing.Size(736, 294);
		this.txtMsgFive.TabIndex = 2;
		this.txtMsgFive.TabStop = false;
		this.txtMsgFive.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgFive.UseSystemPasswordChar = false;
		this.imageList2.ImageStream = (System.Windows.Forms.ImageListStreamer)resources.GetObject("imageList2.ImageStream");
		this.imageList2.TransparentColor = System.Drawing.Color.Transparent;
		this.imageList2.Images.SetKeyName(0, "icons8_speech_24px.png");
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.lblCount);
		this.materialCard1.Controls.Add(this.btnDownloadSample);
		this.materialCard1.Controls.Add(this.btnUploadExcel);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.gridTargets);
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(5, 11);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.Size = new System.Drawing.Size(293, 667);
		this.materialCard1.TabIndex = 1;
		this.lblCount.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblCount.AutoSize = true;
		this.lblCount.ForeColor = System.Drawing.Color.Black;
		this.lblCount.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.lblCount.Location = new System.Drawing.Point(15, 613);
		this.lblCount.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblCount.Name = "lblCount";
		this.lblCount.Size = new System.Drawing.Size(13, 13);
		this.lblCount.TabIndex = 5;
		this.lblCount.Text = "0";
		this.btnDownloadSample.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.btnDownloadSample.AutoSize = false;
		this.btnDownloadSample.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnDownloadSample.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.btnDownloadSample.Location = new System.Drawing.Point(42, 605);
		this.btnDownloadSample.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnDownloadSample.Name = "btnDownloadSample";
		this.btnDownloadSample.Size = new System.Drawing.Size(238, 29);
		this.btnDownloadSample.TabIndex = 4;
		this.btnDownloadSample.Text = "Download Sample Excel";
		this.btnDownloadSample.UseVisualStyleBackColor = true;
		this.btnDownloadSample.Click += new System.EventHandler(btnDownloadSample_Click);
		this.btnUploadExcel.AutoSize = false;
		this.btnUploadExcel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnUploadExcel.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.btnUploadExcel.Location = new System.Drawing.Point(80, 11);
		this.btnUploadExcel.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnUploadExcel.Name = "btnUploadExcel";
		this.btnUploadExcel.Size = new System.Drawing.Size(201, 29);
		this.btnUploadExcel.TabIndex = 3;
		this.btnUploadExcel.Text = "Upload excel";
		this.btnUploadExcel.UseVisualStyleBackColor = true;
		this.btnUploadExcel.Click += new System.EventHandler(btnUploadExcel_Click);
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel1.Location = new System.Drawing.Point(20, 11);
		this.materialLabel1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(50, 17);
		this.materialLabel1.TabIndex = 2;
		this.materialLabel1.Text = "Target";
		this.gridTargets.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.gridTargets.BackgroundColor = System.Drawing.SystemColors.ButtonFace;
		dataGridViewCellStyle.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
		dataGridViewCellStyle.BackColor = System.Drawing.SystemColors.Control;
		dataGridViewCellStyle.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		dataGridViewCellStyle.ForeColor = System.Drawing.SystemColors.WindowText;
		dataGridViewCellStyle.SelectionBackColor = System.Drawing.SystemColors.Highlight;
		dataGridViewCellStyle.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
		dataGridViewCellStyle.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
		this.gridTargets.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle;
		this.gridTargets.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridTargets.Columns.AddRange(this.Number, this.Column2);
		dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
		dataGridViewCellStyle2.BackColor = System.Drawing.SystemColors.Window;
		dataGridViewCellStyle2.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		dataGridViewCellStyle2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.Highlight;
		dataGridViewCellStyle2.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
		dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
		this.gridTargets.DefaultCellStyle = dataGridViewCellStyle2;
		this.gridTargets.Location = new System.Drawing.Point(15, 61);
		this.gridTargets.Margin = new System.Windows.Forms.Padding(2);
		this.gridTargets.Name = "gridTargets";
		dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
		dataGridViewCellStyle3.BackColor = System.Drawing.SystemColors.Control;
		dataGridViewCellStyle3.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		dataGridViewCellStyle3.ForeColor = System.Drawing.SystemColors.WindowText;
		dataGridViewCellStyle3.SelectionBackColor = System.Drawing.SystemColors.Highlight;
		dataGridViewCellStyle3.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
		dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
		this.gridTargets.RowHeadersDefaultCellStyle = dataGridViewCellStyle3;
		this.gridTargets.RowTemplate.Height = 24;
		this.gridTargets.Size = new System.Drawing.Size(266, 529);
		this.gridTargets.TabIndex = 1;
		this.gridTargets.RowsAdded += new System.Windows.Forms.DataGridViewRowsAddedEventHandler(gridTargets_RowsAdded);
		this.gridTargets.RowsRemoved += new System.Windows.Forms.DataGridViewRowsRemovedEventHandler(gridTargets_RowsRemoved);
		this.gridTargets.MouseClick += new System.Windows.Forms.MouseEventHandler(gridTargets_MouseClick);
		this.Number.HeaderText = "Number";
		this.Number.Name = "Number";
		this.Column2.HeaderText = "Name";
		this.Column2.Name = "Column2";
		this.tabPage2.AutoScroll = true;
		this.tabPage2.AutoScrollMargin = new System.Drawing.Size(5, 5);
		this.tabPage2.AutoScrollMinSize = new System.Drawing.Size(5, 0);
		this.tabPage2.BackColor = System.Drawing.Color.White;
		this.tabPage2.Controls.Add(this.materialCard4);
		this.tabPage2.Controls.Add(this.materialCard5);
		this.tabPage2.Controls.Add(this.materialCard6);
		this.tabPage2.ImageKey = "icons8_people_96px.png";
		this.tabPage2.Location = new System.Drawing.Point(4, 39);
		this.tabPage2.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage2.Name = "tabPage2";
		this.tabPage2.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage2.Size = new System.Drawing.Size(1316, 670);
		this.tabPage2.TabIndex = 1;
		this.tabPage2.Text = "Group Sender";
		this.materialCard4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard4.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard4.Controls.Add(this.materialButton2);
		this.materialCard4.Controls.Add(this.btnStartGroup);
		this.materialCard4.Controls.Add(this.materialLabel10);
		this.materialCard4.Controls.Add(this.txtdelayAfterEveryMessageToGroup);
		this.materialCard4.Controls.Add(this.materialLabel11);
		this.materialCard4.Controls.Add(this.txtdelayAfterEveryMessageFromGroup);
		this.materialCard4.Controls.Add(this.materialLabel12);
		this.materialCard4.Controls.Add(this.materialCheckbox3);
		this.materialCard4.Controls.Add(this.materialCheckbox4);
		this.materialCard4.Controls.Add(this.materialLabel13);
		this.materialCard4.Controls.Add(this.txtdelayAfterMessagesGroup);
		this.materialCard4.Controls.Add(this.materialLabel14);
		this.materialCard4.Controls.Add(this.txtdelayAfterMessagesToGroup);
		this.materialCard4.Controls.Add(this.materialLabel15);
		this.materialCard4.Controls.Add(this.txtdelayAfterMessagesFromGroup);
		this.materialCard4.Controls.Add(this.materialLabel16);
		this.materialCard4.Controls.Add(this.materialLabel17);
		this.materialCard4.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard4.Location = new System.Drawing.Point(309, 544);
		this.materialCard4.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard4.Name = "materialCard4";
		this.materialCard4.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard4.Size = new System.Drawing.Size(995, 128);
		this.materialCard4.TabIndex = 6;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Location = new System.Drawing.Point(796, 27);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.Size = new System.Drawing.Size(186, 37);
		this.materialButton2.TabIndex = 20;
		this.materialButton2.Text = "Clear";
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.btnStartGroup.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.btnStartGroup.AutoSize = false;
		this.btnStartGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnStartGroup.Location = new System.Drawing.Point(796, 76);
		this.btnStartGroup.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnStartGroup.Name = "btnStartGroup";
		this.btnStartGroup.Size = new System.Drawing.Size(186, 37);
		this.btnStartGroup.TabIndex = 19;
		this.btnStartGroup.Text = "Start Campaign";
		this.btnStartGroup.UseVisualStyleBackColor = true;
		this.btnStartGroup.Click += new System.EventHandler(btnStartGroup_Click);
		this.materialLabel10.AutoSize = true;
		this.materialLabel10.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel10.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel10.Location = new System.Drawing.Point(241, 79);
		this.materialLabel10.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel10.Name = "materialLabel10";
		this.materialLabel10.Size = new System.Drawing.Size(206, 17);
		this.materialLabel10.TabIndex = 18;
		this.materialLabel10.Text = "seconds before every message";
		this.txtdelayAfterEveryMessageToGroup.Location = new System.Drawing.Point(194, 76);
		this.txtdelayAfterEveryMessageToGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterEveryMessageToGroup.Name = "txtdelayAfterEveryMessageToGroup";
		this.txtdelayAfterEveryMessageToGroup.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterEveryMessageToGroup.TabIndex = 17;
		this.txtdelayAfterEveryMessageToGroup.Text = "8";
		this.materialLabel11.AutoSize = true;
		this.materialLabel11.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel11.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel11.Location = new System.Drawing.Point(158, 76);
		this.materialLabel11.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel11.Name = "materialLabel11";
		this.materialLabel11.Size = new System.Drawing.Size(20, 17);
		this.materialLabel11.TabIndex = 16;
		this.materialLabel11.Text = "to";
		this.txtdelayAfterEveryMessageFromGroup.Location = new System.Drawing.Point(110, 76);
		this.txtdelayAfterEveryMessageFromGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterEveryMessageFromGroup.Name = "txtdelayAfterEveryMessageFromGroup";
		this.txtdelayAfterEveryMessageFromGroup.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterEveryMessageFromGroup.TabIndex = 15;
		this.txtdelayAfterEveryMessageFromGroup.Text = "4";
		this.materialLabel12.AutoSize = true;
		this.materialLabel12.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel12.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel12.Location = new System.Drawing.Point(51, 80);
		this.materialLabel12.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel12.Name = "materialLabel12";
		this.materialLabel12.Size = new System.Drawing.Size(36, 17);
		this.materialLabel12.TabIndex = 14;
		this.materialLabel12.Text = "Wait";
		this.materialCheckbox3.AutoSize = true;
		this.materialCheckbox3.Depth = 0;
		this.materialCheckbox3.Location = new System.Drawing.Point(6, 72);
		this.materialCheckbox3.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox3.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox3.Name = "materialCheckbox3";
		this.materialCheckbox3.ReadOnly = true;
		this.materialCheckbox3.Ripple = true;
		this.materialCheckbox3.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox3.TabIndex = 13000;
		this.materialCheckbox3.UseVisualStyleBackColor = true;
		this.materialCheckbox4.AutoSize = true;
		this.materialCheckbox4.Depth = 0;
		this.materialCheckbox4.Location = new System.Drawing.Point(6, 33);
		this.materialCheckbox4.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox4.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox4.Name = "materialCheckbox4";
		this.materialCheckbox4.ReadOnly = true;
		this.materialCheckbox4.Ripple = true;
		this.materialCheckbox4.Size = new System.Drawing.Size(35, 37);
		this.materialCheckbox4.TabIndex = 1200;
		this.materialCheckbox4.UseVisualStyleBackColor = true;
		this.materialLabel13.AutoSize = true;
		this.materialLabel13.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel13.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel13.Location = new System.Drawing.Point(430, 41);
		this.materialLabel13.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel13.Name = "materialLabel13";
		this.materialLabel13.Size = new System.Drawing.Size(72, 17);
		this.materialLabel13.TabIndex = 11;
		this.materialLabel13.Text = "messages";
		this.txtdelayAfterMessagesGroup.Location = new System.Drawing.Point(391, 39);
		this.txtdelayAfterMessagesGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesGroup.Name = "txtdelayAfterMessagesGroup";
		this.txtdelayAfterMessagesGroup.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesGroup.TabIndex = 10;
		this.txtdelayAfterMessagesGroup.Text = "10";
		this.materialLabel14.AutoSize = true;
		this.materialLabel14.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel14.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel14.Location = new System.Drawing.Point(241, 41);
		this.materialLabel14.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel14.Name = "materialLabel14";
		this.materialLabel14.Size = new System.Drawing.Size(137, 17);
		this.materialLabel14.TabIndex = 9;
		this.materialLabel14.Text = "seconds after every ";
		this.txtdelayAfterMessagesToGroup.Location = new System.Drawing.Point(194, 39);
		this.txtdelayAfterMessagesToGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesToGroup.Name = "txtdelayAfterMessagesToGroup";
		this.txtdelayAfterMessagesToGroup.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesToGroup.TabIndex = 8;
		this.txtdelayAfterMessagesToGroup.Text = "20";
		this.materialLabel15.AutoSize = true;
		this.materialLabel15.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel15.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel15.Location = new System.Drawing.Point(158, 39);
		this.materialLabel15.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel15.Name = "materialLabel15";
		this.materialLabel15.Size = new System.Drawing.Size(20, 17);
		this.materialLabel15.TabIndex = 7;
		this.materialLabel15.Text = "to";
		this.txtdelayAfterMessagesFromGroup.Location = new System.Drawing.Point(110, 39);
		this.txtdelayAfterMessagesFromGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtdelayAfterMessagesFromGroup.Name = "txtdelayAfterMessagesFromGroup";
		this.txtdelayAfterMessagesFromGroup.Size = new System.Drawing.Size(34, 20);
		this.txtdelayAfterMessagesFromGroup.TabIndex = 6;
		this.txtdelayAfterMessagesFromGroup.Text = "10";
		this.materialLabel16.AutoSize = true;
		this.materialLabel16.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel16.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel16.Location = new System.Drawing.Point(51, 43);
		this.materialLabel16.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel16.Name = "materialLabel16";
		this.materialLabel16.Size = new System.Drawing.Size(36, 17);
		this.materialLabel16.TabIndex = 5;
		this.materialLabel16.Text = "Wait";
		this.materialLabel17.AutoSize = true;
		this.materialLabel17.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel17.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel17.Location = new System.Drawing.Point(10, 11);
		this.materialLabel17.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel17.Name = "materialLabel17";
		this.materialLabel17.Size = new System.Drawing.Size(99, 17);
		this.materialLabel17.TabIndex = 4;
		this.materialLabel17.Text = "Delay Settings";
		this.materialCard5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard5.AutoScroll = true;
		this.materialCard5.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard5.Controls.Add(this.button2);
		this.materialCard5.Controls.Add(this.button6);
		this.materialCard5.Controls.Add(this.button7);
		this.materialCard5.Controls.Add(this.button8);
		this.materialCard5.Controls.Add(this.materialButton14);
		this.materialCard5.Controls.Add(this.materialLabel18);
		this.materialCard5.Controls.Add(this.materialTabSelector1);
		this.materialCard5.Controls.Add(this.materialTabControl1);
		this.materialCard5.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard5.Location = new System.Drawing.Point(309, 14);
		this.materialCard5.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard5.Name = "materialCard5";
		this.materialCard5.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard5.Size = new System.Drawing.Size(995, 516);
		this.materialCard5.TabIndex = 5;
		this.button2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button2.Image = HelloWhats.Properties.Resources.icons8_bold_24px;
		this.button2.Location = new System.Drawing.Point(767, 7);
		this.button2.Margin = new System.Windows.Forms.Padding(2);
		this.button2.Name = "button2";
		this.button2.Size = new System.Drawing.Size(26, 25);
		this.button2.TabIndex = 100;
		this.button2.UseVisualStyleBackColor = true;
		this.button2.Click += new System.EventHandler(button2_Click);
		this.button6.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button6.Image = HelloWhats.Properties.Resources.icons8_italic_24px;
		this.button6.Location = new System.Drawing.Point(798, 7);
		this.button6.Margin = new System.Windows.Forms.Padding(2);
		this.button6.Name = "button6";
		this.button6.Size = new System.Drawing.Size(26, 25);
		this.button6.TabIndex = 99;
		this.button6.UseVisualStyleBackColor = true;
		this.button6.Click += new System.EventHandler(button6_Click);
		this.button7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button7.Image = HelloWhats.Properties.Resources.icons8_quote_left_24px;
		this.button7.Location = new System.Drawing.Point(829, 7);
		this.button7.Margin = new System.Windows.Forms.Padding(2);
		this.button7.Name = "button7";
		this.button7.Size = new System.Drawing.Size(26, 25);
		this.button7.TabIndex = 98;
		this.button7.UseVisualStyleBackColor = true;
		this.button7.Click += new System.EventHandler(button7_Click);
		this.button8.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.button8.Image = HelloWhats.Properties.Resources.icons8_strikethrough_24px_1;
		this.button8.Location = new System.Drawing.Point(860, 7);
		this.button8.Margin = new System.Windows.Forms.Padding(2);
		this.button8.Name = "button8";
		this.button8.Size = new System.Drawing.Size(26, 25);
		this.button8.TabIndex = 97;
		this.button8.UseVisualStyleBackColor = true;
		this.button8.Click += new System.EventHandler(button8_Click);
		this.materialButton14.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton14.AutoSize = false;
		this.materialButton14.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton14.Location = new System.Drawing.Point(911, 7);
		this.materialButton14.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton14.Name = "materialButton14";
		this.materialButton14.Size = new System.Drawing.Size(43, 25);
		this.materialButton14.TabIndex = 6;
		this.materialButton14.UseVisualStyleBackColor = true;
		this.materialButton14.Click += new System.EventHandler(materialButton14_Click);
		this.materialLabel18.AutoSize = true;
		this.materialLabel18.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel18.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel18.Location = new System.Drawing.Point(14, 9);
		this.materialLabel18.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel18.Name = "materialLabel18";
		this.materialLabel18.Size = new System.Drawing.Size(72, 17);
		this.materialLabel18.TabIndex = 3;
		this.materialLabel18.Text = "Messages";
		this.materialTabSelector1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTabSelector1.BaseTabControl = this.materialTabControl1;
		this.materialTabSelector1.CharacterCasing = MaterialSkin.Controls.MaterialTabSelector.CustomCharacterCasing.Normal;
		this.materialTabSelector1.Depth = 0;
		this.materialTabSelector1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTabSelector1.Location = new System.Drawing.Point(0, 36);
		this.materialTabSelector1.Margin = new System.Windows.Forms.Padding(2);
		this.materialTabSelector1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialTabSelector1.Name = "materialTabSelector1";
		this.materialTabSelector1.Size = new System.Drawing.Size(993, 39);
		this.materialTabSelector1.TabIndex = 1;
		this.materialTabSelector1.Text = "materialTabSelector1";
		this.materialTabControl1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTabControl1.Controls.Add(this.tabPage7);
		this.materialTabControl1.Controls.Add(this.tabPage9);
		this.materialTabControl1.Controls.Add(this.tabPage10);
		this.materialTabControl1.Controls.Add(this.tabPage11);
		this.materialTabControl1.Controls.Add(this.tabPage12);
		this.materialTabControl1.Depth = 0;
		this.materialTabControl1.ImageList = this.imageList2;
		this.materialTabControl1.Location = new System.Drawing.Point(5, 82);
		this.materialTabControl1.Margin = new System.Windows.Forms.Padding(2);
		this.materialTabControl1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialTabControl1.Multiline = true;
		this.materialTabControl1.Name = "materialTabControl1";
		this.materialTabControl1.SelectedIndex = 0;
		this.materialTabControl1.Size = new System.Drawing.Size(987, 413);
		this.materialTabControl1.TabIndex = 0;
		this.tabPage7.BackColor = System.Drawing.Color.White;
		this.tabPage7.Controls.Add(this.groupBox16);
		this.tabPage7.Controls.Add(this.groupBox6);
		this.tabPage7.Controls.Add(this.txtMsgOneGroup);
		this.tabPage7.ImageKey = "icons8_speech_24px.png";
		this.tabPage7.Location = new System.Drawing.Point(4, 23);
		this.tabPage7.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage7.Name = "tabPage7";
		this.tabPage7.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage7.Size = new System.Drawing.Size(979, 386);
		this.tabPage7.TabIndex = 0;
		this.tabPage7.Text = "Message 1";
		this.groupBox16.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox16.Controls.Add(this.panel6);
		this.groupBox16.Location = new System.Drawing.Point(11, 310);
		this.groupBox16.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox16.Name = "groupBox16";
		this.groupBox16.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox16.Size = new System.Drawing.Size(963, 72);
		this.groupBox16.TabIndex = 3;
		this.groupBox16.TabStop = false;
		this.groupBox16.Text = "Polls";
		this.panel6.AutoScroll = true;
		this.panel6.Controls.Add(this.materialButton26);
		this.panel6.Controls.Add(this.webBrowser6);
		this.panel6.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel6.Location = new System.Drawing.Point(2, 15);
		this.panel6.Margin = new System.Windows.Forms.Padding(2);
		this.panel6.Name = "panel6";
		this.panel6.Size = new System.Drawing.Size(959, 55);
		this.panel6.TabIndex = 0;
		this.materialButton26.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton26.AutoSize = false;
		this.materialButton26.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton26.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton26.Location = new System.Drawing.Point(19, 11);
		this.materialButton26.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton26.Name = "materialButton26";
		this.materialButton26.Size = new System.Drawing.Size(155, 30);
		this.materialButton26.TabIndex = 5;
		this.materialButton26.Text = "Add Poll";
		this.materialButton26.UseVisualStyleBackColor = true;
		this.materialButton26.Click += new System.EventHandler(materialButton26_Click);
		this.webBrowser6.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser6.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser6.Location = new System.Drawing.Point(215, 2);
		this.webBrowser6.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser6.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser6.Name = "webBrowser6";
		this.webBrowser6.Size = new System.Drawing.Size(729, 47);
		this.webBrowser6.TabIndex = 2;
		this.groupBox6.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox6.Controls.Add(this.dataGridView6);
		this.groupBox6.Controls.Add(this.materialButton4);
		this.groupBox6.Location = new System.Drawing.Point(724, 6);
		this.groupBox6.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox6.Name = "groupBox6";
		this.groupBox6.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox6.Size = new System.Drawing.Size(254, 301);
		this.groupBox6.TabIndex = 1;
		this.groupBox6.TabStop = false;
		this.groupBox6.Text = "Attachments";
		this.dataGridView6.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView6.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView6.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView6.Columns.AddRange(this.Column7, this.dataGridViewTextBoxColumn10, this.dataGridViewTextBoxColumn11, this.ColumnC1);
		this.dataGridView6.Location = new System.Drawing.Point(14, 78);
		this.dataGridView6.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView6.MultiSelect = false;
		this.dataGridView6.Name = "dataGridView6";
		this.dataGridView6.RowTemplate.Height = 24;
		this.dataGridView6.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView6.Size = new System.Drawing.Size(218, 193);
		this.dataGridView6.TabIndex = 2;
		this.dataGridView6.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView6_MouseClick);
		this.Column7.HeaderText = "Type";
		this.Column7.Name = "Column7";
		this.Column7.ReadOnly = true;
		this.dataGridViewTextBoxColumn10.HeaderText = "File";
		this.dataGridViewTextBoxColumn10.Name = "dataGridViewTextBoxColumn10";
		this.dataGridViewTextBoxColumn10.ReadOnly = true;
		this.dataGridViewTextBoxColumn11.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn11.Name = "dataGridViewTextBoxColumn11";
		this.ColumnC1.HeaderText = "Attach With Main Message";
		this.ColumnC1.Name = "ColumnC1";
		this.ColumnC1.ReadOnly = true;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Location = new System.Drawing.Point(16, 28);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.Size = new System.Drawing.Size(216, 29);
		this.materialButton4.TabIndex = 0;
		this.materialButton4.Text = "Add file";
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.txtMsgOneGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgOneGroup.AnimateReadOnly = false;
		this.txtMsgOneGroup.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgOneGroup.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgOneGroup.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgOneGroup.Depth = 0;
		this.txtMsgOneGroup.HideSelection = true;
		this.txtMsgOneGroup.Hint = "* Your first nessage";
		this.txtMsgOneGroup.Location = new System.Drawing.Point(5, 8);
		this.txtMsgOneGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgOneGroup.MaxLength = 32767;
		this.txtMsgOneGroup.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgOneGroup.Name = "txtMsgOneGroup";
		this.txtMsgOneGroup.PasswordChar = '\0';
		this.txtMsgOneGroup.ReadOnly = false;
		this.txtMsgOneGroup.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgOneGroup.SelectedText = "";
		this.txtMsgOneGroup.SelectionLength = 0;
		this.txtMsgOneGroup.SelectionStart = 0;
		this.txtMsgOneGroup.ShortcutsEnabled = true;
		this.txtMsgOneGroup.Size = new System.Drawing.Size(705, 297);
		this.txtMsgOneGroup.TabIndex = 0;
		this.txtMsgOneGroup.TabStop = false;
		this.txtMsgOneGroup.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgOneGroup.UseSystemPasswordChar = false;
		this.tabPage9.Controls.Add(this.groupBox17);
		this.tabPage9.Controls.Add(this.groupBox7);
		this.tabPage9.Controls.Add(this.txtMsgTwoGroup);
		this.tabPage9.ImageKey = "icons8_speech_24px.png";
		this.tabPage9.Location = new System.Drawing.Point(4, 23);
		this.tabPage9.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage9.Name = "tabPage9";
		this.tabPage9.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage9.Size = new System.Drawing.Size(979, 386);
		this.tabPage9.TabIndex = 1;
		this.tabPage9.Text = "Message 2";
		this.tabPage9.UseVisualStyleBackColor = true;
		this.groupBox17.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox17.Controls.Add(this.panel7);
		this.groupBox17.Location = new System.Drawing.Point(11, 310);
		this.groupBox17.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox17.Name = "groupBox17";
		this.groupBox17.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox17.Size = new System.Drawing.Size(963, 72);
		this.groupBox17.TabIndex = 6;
		this.groupBox17.TabStop = false;
		this.groupBox17.Text = "Polls";
		this.panel7.AutoScroll = true;
		this.panel7.Controls.Add(this.materialButton27);
		this.panel7.Controls.Add(this.webBrowser7);
		this.panel7.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel7.Location = new System.Drawing.Point(2, 15);
		this.panel7.Margin = new System.Windows.Forms.Padding(2);
		this.panel7.Name = "panel7";
		this.panel7.Size = new System.Drawing.Size(959, 55);
		this.panel7.TabIndex = 0;
		this.materialButton27.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton27.AutoSize = false;
		this.materialButton27.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton27.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton27.Location = new System.Drawing.Point(19, 11);
		this.materialButton27.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton27.Name = "materialButton27";
		this.materialButton27.Size = new System.Drawing.Size(155, 30);
		this.materialButton27.TabIndex = 5;
		this.materialButton27.Text = "Add Poll";
		this.materialButton27.UseVisualStyleBackColor = true;
		this.materialButton27.Click += new System.EventHandler(materialButton27_Click);
		this.webBrowser7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser7.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser7.Location = new System.Drawing.Point(215, 2);
		this.webBrowser7.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser7.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser7.Name = "webBrowser7";
		this.webBrowser7.Size = new System.Drawing.Size(729, 47);
		this.webBrowser7.TabIndex = 2;
		this.groupBox7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox7.Controls.Add(this.dataGridView7);
		this.groupBox7.Controls.Add(this.materialButton5);
		this.groupBox7.Location = new System.Drawing.Point(724, 6);
		this.groupBox7.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox7.Name = "groupBox7";
		this.groupBox7.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox7.Size = new System.Drawing.Size(254, 301);
		this.groupBox7.TabIndex = 5;
		this.groupBox7.TabStop = false;
		this.groupBox7.Text = "Attachments";
		this.dataGridView7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView7.AutoSizeRowsMode = System.Windows.Forms.DataGridViewAutoSizeRowsMode.AllCells;
		this.dataGridView7.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView7.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView7.Columns.AddRange(this.Column8, this.dataGridViewTextBoxColumn12, this.dataGridViewTextBoxColumn13, this.ColumnS2);
		this.dataGridView7.Location = new System.Drawing.Point(14, 78);
		this.dataGridView7.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView7.MultiSelect = false;
		this.dataGridView7.Name = "dataGridView7";
		this.dataGridView7.RowTemplate.Height = 24;
		this.dataGridView7.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView7.Size = new System.Drawing.Size(218, 193);
		this.dataGridView7.TabIndex = 3;
		this.dataGridView7.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView7_MouseClick);
		this.Column8.HeaderText = "Type";
		this.Column8.Name = "Column8";
		this.Column8.ReadOnly = true;
		this.dataGridViewTextBoxColumn12.HeaderText = "File";
		this.dataGridViewTextBoxColumn12.Name = "dataGridViewTextBoxColumn12";
		this.dataGridViewTextBoxColumn12.ReadOnly = true;
		this.dataGridViewTextBoxColumn13.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn13.Name = "dataGridViewTextBoxColumn13";
		this.ColumnS2.HeaderText = "Attach With Main Message";
		this.ColumnS2.Name = "ColumnS2";
		this.ColumnS2.ReadOnly = true;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Location = new System.Drawing.Point(16, 28);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.Size = new System.Drawing.Size(216, 29);
		this.materialButton5.TabIndex = 0;
		this.materialButton5.Text = "Add file";
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		this.txtMsgTwoGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgTwoGroup.AnimateReadOnly = false;
		this.txtMsgTwoGroup.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgTwoGroup.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgTwoGroup.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgTwoGroup.Depth = 0;
		this.txtMsgTwoGroup.HideSelection = true;
		this.txtMsgTwoGroup.Hint = "Your second Message";
		this.txtMsgTwoGroup.Location = new System.Drawing.Point(4, 8);
		this.txtMsgTwoGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgTwoGroup.MaxLength = 32767;
		this.txtMsgTwoGroup.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgTwoGroup.Name = "txtMsgTwoGroup";
		this.txtMsgTwoGroup.PasswordChar = '\0';
		this.txtMsgTwoGroup.ReadOnly = false;
		this.txtMsgTwoGroup.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgTwoGroup.SelectedText = "";
		this.txtMsgTwoGroup.SelectionLength = 0;
		this.txtMsgTwoGroup.SelectionStart = 0;
		this.txtMsgTwoGroup.ShortcutsEnabled = true;
		this.txtMsgTwoGroup.Size = new System.Drawing.Size(705, 297);
		this.txtMsgTwoGroup.TabIndex = 4;
		this.txtMsgTwoGroup.TabStop = false;
		this.txtMsgTwoGroup.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgTwoGroup.UseSystemPasswordChar = false;
		this.tabPage10.Controls.Add(this.groupBox18);
		this.tabPage10.Controls.Add(this.groupBox8);
		this.tabPage10.Controls.Add(this.txtMsgTHreeGroup);
		this.tabPage10.ImageKey = "icons8_speech_24px.png";
		this.tabPage10.Location = new System.Drawing.Point(4, 23);
		this.tabPage10.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage10.Name = "tabPage10";
		this.tabPage10.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage10.Size = new System.Drawing.Size(979, 386);
		this.tabPage10.TabIndex = 2;
		this.tabPage10.Text = "Message 3";
		this.tabPage10.UseVisualStyleBackColor = true;
		this.groupBox18.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox18.Controls.Add(this.panel8);
		this.groupBox18.Location = new System.Drawing.Point(11, 310);
		this.groupBox18.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox18.Name = "groupBox18";
		this.groupBox18.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox18.Size = new System.Drawing.Size(963, 72);
		this.groupBox18.TabIndex = 7;
		this.groupBox18.TabStop = false;
		this.groupBox18.Text = "Polls";
		this.panel8.AutoScroll = true;
		this.panel8.Controls.Add(this.materialButton28);
		this.panel8.Controls.Add(this.webBrowser8);
		this.panel8.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel8.Location = new System.Drawing.Point(2, 15);
		this.panel8.Margin = new System.Windows.Forms.Padding(2);
		this.panel8.Name = "panel8";
		this.panel8.Size = new System.Drawing.Size(959, 55);
		this.panel8.TabIndex = 0;
		this.materialButton28.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton28.AutoSize = false;
		this.materialButton28.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton28.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton28.Location = new System.Drawing.Point(19, 11);
		this.materialButton28.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton28.Name = "materialButton28";
		this.materialButton28.Size = new System.Drawing.Size(155, 30);
		this.materialButton28.TabIndex = 5;
		this.materialButton28.Text = "Add Poll";
		this.materialButton28.UseVisualStyleBackColor = true;
		this.materialButton28.Click += new System.EventHandler(materialButton28_Click);
		this.webBrowser8.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser8.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser8.Location = new System.Drawing.Point(215, 2);
		this.webBrowser8.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser8.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser8.Name = "webBrowser8";
		this.webBrowser8.Size = new System.Drawing.Size(729, 47);
		this.webBrowser8.TabIndex = 2;
		this.groupBox8.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox8.Controls.Add(this.dataGridView8);
		this.groupBox8.Controls.Add(this.materialButton6);
		this.groupBox8.Location = new System.Drawing.Point(724, 6);
		this.groupBox8.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox8.Name = "groupBox8";
		this.groupBox8.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox8.Size = new System.Drawing.Size(254, 301);
		this.groupBox8.TabIndex = 3;
		this.groupBox8.TabStop = false;
		this.groupBox8.Text = "Attachments";
		this.dataGridView8.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView8.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView8.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView8.Columns.AddRange(this.Column9, this.dataGridViewTextBoxColumn14, this.dataGridViewTextBoxColumn15, this.ColumnS3);
		this.dataGridView8.Location = new System.Drawing.Point(14, 78);
		this.dataGridView8.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView8.MultiSelect = false;
		this.dataGridView8.Name = "dataGridView8";
		this.dataGridView8.RowTemplate.Height = 24;
		this.dataGridView8.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView8.Size = new System.Drawing.Size(218, 193);
		this.dataGridView8.TabIndex = 3;
		this.dataGridView8.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView8_MouseClick);
		this.Column9.HeaderText = "Type";
		this.Column9.Name = "Column9";
		this.Column9.ReadOnly = true;
		this.dataGridViewTextBoxColumn14.HeaderText = "File";
		this.dataGridViewTextBoxColumn14.Name = "dataGridViewTextBoxColumn14";
		this.dataGridViewTextBoxColumn14.ReadOnly = true;
		this.dataGridViewTextBoxColumn15.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn15.Name = "dataGridViewTextBoxColumn15";
		this.ColumnS3.HeaderText = "Attach With Main Message";
		this.ColumnS3.Name = "ColumnS3";
		this.ColumnS3.ReadOnly = true;
		this.materialButton6.AutoSize = false;
		this.materialButton6.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton6.Location = new System.Drawing.Point(16, 28);
		this.materialButton6.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton6.Name = "materialButton6";
		this.materialButton6.Size = new System.Drawing.Size(216, 29);
		this.materialButton6.TabIndex = 0;
		this.materialButton6.Text = "Add file";
		this.materialButton6.UseVisualStyleBackColor = true;
		this.materialButton6.Click += new System.EventHandler(materialButton6_Click);
		this.txtMsgTHreeGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgTHreeGroup.AnimateReadOnly = false;
		this.txtMsgTHreeGroup.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgTHreeGroup.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgTHreeGroup.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgTHreeGroup.Depth = 0;
		this.txtMsgTHreeGroup.HideSelection = true;
		this.txtMsgTHreeGroup.Hint = "Your third Message";
		this.txtMsgTHreeGroup.Location = new System.Drawing.Point(4, 8);
		this.txtMsgTHreeGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgTHreeGroup.MaxLength = 32767;
		this.txtMsgTHreeGroup.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgTHreeGroup.Name = "txtMsgTHreeGroup";
		this.txtMsgTHreeGroup.PasswordChar = '\0';
		this.txtMsgTHreeGroup.ReadOnly = false;
		this.txtMsgTHreeGroup.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgTHreeGroup.SelectedText = "";
		this.txtMsgTHreeGroup.SelectionLength = 0;
		this.txtMsgTHreeGroup.SelectionStart = 0;
		this.txtMsgTHreeGroup.ShortcutsEnabled = true;
		this.txtMsgTHreeGroup.Size = new System.Drawing.Size(705, 297);
		this.txtMsgTHreeGroup.TabIndex = 2;
		this.txtMsgTHreeGroup.TabStop = false;
		this.txtMsgTHreeGroup.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgTHreeGroup.UseSystemPasswordChar = false;
		this.tabPage11.Controls.Add(this.groupBox19);
		this.tabPage11.Controls.Add(this.groupBox9);
		this.tabPage11.Controls.Add(this.txtMsgFourGroup);
		this.tabPage11.ImageKey = "icons8_speech_24px.png";
		this.tabPage11.Location = new System.Drawing.Point(4, 23);
		this.tabPage11.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage11.Name = "tabPage11";
		this.tabPage11.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage11.Size = new System.Drawing.Size(979, 386);
		this.tabPage11.TabIndex = 3;
		this.tabPage11.Text = "Message 4";
		this.tabPage11.UseVisualStyleBackColor = true;
		this.groupBox19.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox19.Controls.Add(this.panel9);
		this.groupBox19.Location = new System.Drawing.Point(11, 310);
		this.groupBox19.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox19.Name = "groupBox19";
		this.groupBox19.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox19.Size = new System.Drawing.Size(963, 72);
		this.groupBox19.TabIndex = 8;
		this.groupBox19.TabStop = false;
		this.groupBox19.Text = "Polls";
		this.panel9.AutoScroll = true;
		this.panel9.Controls.Add(this.materialButton29);
		this.panel9.Controls.Add(this.webBrowser9);
		this.panel9.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel9.Location = new System.Drawing.Point(2, 15);
		this.panel9.Margin = new System.Windows.Forms.Padding(2);
		this.panel9.Name = "panel9";
		this.panel9.Size = new System.Drawing.Size(959, 55);
		this.panel9.TabIndex = 0;
		this.materialButton29.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton29.AutoSize = false;
		this.materialButton29.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton29.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton29.Location = new System.Drawing.Point(19, 11);
		this.materialButton29.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton29.Name = "materialButton29";
		this.materialButton29.Size = new System.Drawing.Size(155, 30);
		this.materialButton29.TabIndex = 5;
		this.materialButton29.Text = "Add Poll";
		this.materialButton29.UseVisualStyleBackColor = true;
		this.materialButton29.Click += new System.EventHandler(materialButton29_Click);
		this.webBrowser9.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser9.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser9.Location = new System.Drawing.Point(215, 2);
		this.webBrowser9.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser9.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser9.Name = "webBrowser9";
		this.webBrowser9.Size = new System.Drawing.Size(729, 47);
		this.webBrowser9.TabIndex = 2;
		this.groupBox9.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox9.Controls.Add(this.dataGridView9);
		this.groupBox9.Controls.Add(this.materialButton7);
		this.groupBox9.Location = new System.Drawing.Point(724, 6);
		this.groupBox9.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox9.Name = "groupBox9";
		this.groupBox9.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox9.Size = new System.Drawing.Size(254, 301);
		this.groupBox9.TabIndex = 3;
		this.groupBox9.TabStop = false;
		this.groupBox9.Text = "Attachments";
		this.dataGridView9.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView9.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView9.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView9.Columns.AddRange(this.Column10, this.dataGridViewTextBoxColumn16, this.dataGridViewTextBoxColumn17, this.ColumnS4);
		this.dataGridView9.Location = new System.Drawing.Point(14, 78);
		this.dataGridView9.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView9.MultiSelect = false;
		this.dataGridView9.Name = "dataGridView9";
		this.dataGridView9.RowTemplate.Height = 24;
		this.dataGridView9.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView9.Size = new System.Drawing.Size(218, 193);
		this.dataGridView9.TabIndex = 3;
		this.dataGridView9.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView9_MouseClick);
		this.Column10.HeaderText = "Type";
		this.Column10.Name = "Column10";
		this.Column10.ReadOnly = true;
		this.dataGridViewTextBoxColumn16.HeaderText = "File";
		this.dataGridViewTextBoxColumn16.Name = "dataGridViewTextBoxColumn16";
		this.dataGridViewTextBoxColumn16.ReadOnly = true;
		this.dataGridViewTextBoxColumn17.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn17.Name = "dataGridViewTextBoxColumn17";
		this.ColumnS4.HeaderText = "Attach With Main Message";
		this.ColumnS4.Name = "ColumnS4";
		this.ColumnS4.ReadOnly = true;
		this.materialButton7.AutoSize = false;
		this.materialButton7.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton7.Location = new System.Drawing.Point(16, 28);
		this.materialButton7.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton7.Name = "materialButton7";
		this.materialButton7.Size = new System.Drawing.Size(216, 29);
		this.materialButton7.TabIndex = 0;
		this.materialButton7.Text = "Add file";
		this.materialButton7.UseVisualStyleBackColor = true;
		this.materialButton7.Click += new System.EventHandler(materialButton7_Click);
		this.txtMsgFourGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgFourGroup.AnimateReadOnly = false;
		this.txtMsgFourGroup.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgFourGroup.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgFourGroup.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgFourGroup.Depth = 0;
		this.txtMsgFourGroup.HideSelection = true;
		this.txtMsgFourGroup.Hint = "Your fourth message";
		this.txtMsgFourGroup.Location = new System.Drawing.Point(4, 8);
		this.txtMsgFourGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgFourGroup.MaxLength = 32767;
		this.txtMsgFourGroup.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgFourGroup.Name = "txtMsgFourGroup";
		this.txtMsgFourGroup.PasswordChar = '\0';
		this.txtMsgFourGroup.ReadOnly = false;
		this.txtMsgFourGroup.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgFourGroup.SelectedText = "";
		this.txtMsgFourGroup.SelectionLength = 0;
		this.txtMsgFourGroup.SelectionStart = 0;
		this.txtMsgFourGroup.ShortcutsEnabled = true;
		this.txtMsgFourGroup.Size = new System.Drawing.Size(705, 297);
		this.txtMsgFourGroup.TabIndex = 2;
		this.txtMsgFourGroup.TabStop = false;
		this.txtMsgFourGroup.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgFourGroup.UseSystemPasswordChar = false;
		this.tabPage12.Controls.Add(this.groupBox20);
		this.tabPage12.Controls.Add(this.groupBox10);
		this.tabPage12.Controls.Add(this.txtMsgFiveGroup);
		this.tabPage12.ImageKey = "icons8_speech_24px.png";
		this.tabPage12.Location = new System.Drawing.Point(4, 23);
		this.tabPage12.Margin = new System.Windows.Forms.Padding(2);
		this.tabPage12.Name = "tabPage12";
		this.tabPage12.Padding = new System.Windows.Forms.Padding(2);
		this.tabPage12.Size = new System.Drawing.Size(979, 386);
		this.tabPage12.TabIndex = 5;
		this.tabPage12.Text = "Message 5";
		this.tabPage12.UseVisualStyleBackColor = true;
		this.groupBox20.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox20.Controls.Add(this.panel10);
		this.groupBox20.Location = new System.Drawing.Point(11, 310);
		this.groupBox20.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox20.Name = "groupBox20";
		this.groupBox20.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox20.Size = new System.Drawing.Size(963, 72);
		this.groupBox20.TabIndex = 9;
		this.groupBox20.TabStop = false;
		this.groupBox20.Text = "Polls";
		this.panel10.AutoScroll = true;
		this.panel10.Controls.Add(this.materialButton30);
		this.panel10.Controls.Add(this.webBrowser10);
		this.panel10.Dock = System.Windows.Forms.DockStyle.Fill;
		this.panel10.Location = new System.Drawing.Point(2, 15);
		this.panel10.Margin = new System.Windows.Forms.Padding(2);
		this.panel10.Name = "panel10";
		this.panel10.Size = new System.Drawing.Size(959, 55);
		this.panel10.TabIndex = 0;
		this.materialButton30.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton30.AutoSize = false;
		this.materialButton30.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton30.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialButton30.Location = new System.Drawing.Point(19, 11);
		this.materialButton30.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton30.Name = "materialButton30";
		this.materialButton30.Size = new System.Drawing.Size(155, 30);
		this.materialButton30.TabIndex = 5;
		this.materialButton30.Text = "Add Poll";
		this.materialButton30.UseVisualStyleBackColor = true;
		this.materialButton30.Click += new System.EventHandler(materialButton30_Click);
		this.webBrowser10.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webBrowser10.IsWebBrowserContextMenuEnabled = false;
		this.webBrowser10.Location = new System.Drawing.Point(215, 2);
		this.webBrowser10.Margin = new System.Windows.Forms.Padding(2);
		this.webBrowser10.MinimumSize = new System.Drawing.Size(15, 16);
		this.webBrowser10.Name = "webBrowser10";
		this.webBrowser10.Size = new System.Drawing.Size(729, 47);
		this.webBrowser10.TabIndex = 2;
		this.groupBox10.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.groupBox10.AutoSize = true;
		this.groupBox10.Controls.Add(this.dataGridView10);
		this.groupBox10.Controls.Add(this.materialButton8);
		this.groupBox10.Location = new System.Drawing.Point(724, 6);
		this.groupBox10.Margin = new System.Windows.Forms.Padding(2);
		this.groupBox10.Name = "groupBox10";
		this.groupBox10.Padding = new System.Windows.Forms.Padding(2);
		this.groupBox10.Size = new System.Drawing.Size(254, 339);
		this.groupBox10.TabIndex = 3;
		this.groupBox10.TabStop = false;
		this.groupBox10.Text = "Attachments";
		this.dataGridView10.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView10.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView10.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView10.Columns.AddRange(this.Column11, this.dataGridViewTextBoxColumn18, this.dataGridViewTextBoxColumn19, this.ColumnS5);
		this.dataGridView10.Location = new System.Drawing.Point(14, 78);
		this.dataGridView10.Margin = new System.Windows.Forms.Padding(2);
		this.dataGridView10.MultiSelect = false;
		this.dataGridView10.Name = "dataGridView10";
		this.dataGridView10.RowTemplate.Height = 24;
		this.dataGridView10.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView10.Size = new System.Drawing.Size(218, 231);
		this.dataGridView10.TabIndex = 3;
		this.dataGridView10.MouseClick += new System.Windows.Forms.MouseEventHandler(dataGridView10_MouseClick);
		this.Column11.HeaderText = "Type";
		this.Column11.Name = "Column11";
		this.Column11.ReadOnly = true;
		this.dataGridViewTextBoxColumn18.HeaderText = "File";
		this.dataGridViewTextBoxColumn18.Name = "dataGridViewTextBoxColumn18";
		this.dataGridViewTextBoxColumn18.ReadOnly = true;
		this.dataGridViewTextBoxColumn19.HeaderText = "Caption";
		this.dataGridViewTextBoxColumn19.Name = "dataGridViewTextBoxColumn19";
		this.ColumnS5.HeaderText = "Attach With Main Message";
		this.ColumnS5.Name = "ColumnS5";
		this.ColumnS5.ReadOnly = true;
		this.materialButton8.AutoSize = false;
		this.materialButton8.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton8.Location = new System.Drawing.Point(16, 28);
		this.materialButton8.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton8.Name = "materialButton8";
		this.materialButton8.Size = new System.Drawing.Size(216, 29);
		this.materialButton8.TabIndex = 0;
		this.materialButton8.Text = "Add file";
		this.materialButton8.UseVisualStyleBackColor = true;
		this.materialButton8.Click += new System.EventHandler(materialButton8_Click);
		this.txtMsgFiveGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.txtMsgFiveGroup.AnimateReadOnly = false;
		this.txtMsgFiveGroup.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.txtMsgFiveGroup.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.txtMsgFiveGroup.Cursor = System.Windows.Forms.Cursors.IBeam;
		this.txtMsgFiveGroup.Depth = 0;
		this.txtMsgFiveGroup.HideSelection = true;
		this.txtMsgFiveGroup.Hint = "Your fif'th Message";
		this.txtMsgFiveGroup.Location = new System.Drawing.Point(4, 8);
		this.txtMsgFiveGroup.Margin = new System.Windows.Forms.Padding(2);
		this.txtMsgFiveGroup.MaxLength = 32767;
		this.txtMsgFiveGroup.MouseState = MaterialSkin.MouseState.OUT;
		this.txtMsgFiveGroup.Name = "txtMsgFiveGroup";
		this.txtMsgFiveGroup.PasswordChar = '\0';
		this.txtMsgFiveGroup.ReadOnly = false;
		this.txtMsgFiveGroup.ScrollBars = System.Windows.Forms.ScrollBars.None;
		this.txtMsgFiveGroup.SelectedText = "";
		this.txtMsgFiveGroup.SelectionLength = 0;
		this.txtMsgFiveGroup.SelectionStart = 0;
		this.txtMsgFiveGroup.ShortcutsEnabled = true;
		this.txtMsgFiveGroup.Size = new System.Drawing.Size(705, 297);
		this.txtMsgFiveGroup.TabIndex = 2;
		this.txtMsgFiveGroup.TabStop = false;
		this.txtMsgFiveGroup.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.txtMsgFiveGroup.UseSystemPasswordChar = false;
		this.materialCard6.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard6.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard6.Controls.Add(this.lblCountGroup);
		this.materialCard6.Controls.Add(this.btnDownloadSampleGroup);
		this.materialCard6.Controls.Add(this.btnUploadExcelGroup);
		this.materialCard6.Controls.Add(this.materialLabel19);
		this.materialCard6.Controls.Add(this.gridTargetsGroup);
		this.materialCard6.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard6.Location = new System.Drawing.Point(5, 11);
		this.materialCard6.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard6.Name = "materialCard6";
		this.materialCard6.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard6.Size = new System.Drawing.Size(293, 667);
		this.materialCard6.TabIndex = 4;
		this.lblCountGroup.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblCountGroup.AutoSize = true;
		this.lblCountGroup.ForeColor = System.Drawing.Color.Black;
		this.lblCountGroup.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.lblCountGroup.Location = new System.Drawing.Point(15, 613);
		this.lblCountGroup.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblCountGroup.Name = "lblCountGroup";
		this.lblCountGroup.Size = new System.Drawing.Size(13, 13);
		this.lblCountGroup.TabIndex = 5;
		this.lblCountGroup.Text = "0";
		this.btnDownloadSampleGroup.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.btnDownloadSampleGroup.AutoSize = false;
		this.btnDownloadSampleGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnDownloadSampleGroup.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.btnDownloadSampleGroup.Location = new System.Drawing.Point(42, 605);
		this.btnDownloadSampleGroup.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnDownloadSampleGroup.Name = "btnDownloadSampleGroup";
		this.btnDownloadSampleGroup.Size = new System.Drawing.Size(238, 29);
		this.btnDownloadSampleGroup.TabIndex = 4;
		this.btnDownloadSampleGroup.Text = "Download Sample Excel";
		this.btnDownloadSampleGroup.UseVisualStyleBackColor = true;
		this.btnDownloadSampleGroup.Click += new System.EventHandler(btnGroupDownloadExcel_Click);
		this.btnUploadExcelGroup.AutoSize = false;
		this.btnUploadExcelGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnUploadExcelGroup.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.btnUploadExcelGroup.Location = new System.Drawing.Point(80, 11);
		this.btnUploadExcelGroup.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnUploadExcelGroup.Name = "btnUploadExcelGroup";
		this.btnUploadExcelGroup.Size = new System.Drawing.Size(201, 29);
		this.btnUploadExcelGroup.TabIndex = 3;
		this.btnUploadExcelGroup.Text = "Upload excel";
		this.btnUploadExcelGroup.UseVisualStyleBackColor = true;
		this.btnUploadExcelGroup.Click += new System.EventHandler(btnUploadExcelGroup_Click);
		this.materialLabel19.AutoSize = true;
		this.materialLabel19.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel19.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.materialLabel19.Location = new System.Drawing.Point(20, 11);
		this.materialLabel19.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel19.Name = "materialLabel19";
		this.materialLabel19.Size = new System.Drawing.Size(50, 17);
		this.materialLabel19.TabIndex = 2;
		this.materialLabel19.Text = "Target";
		this.gridTargetsGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.gridTargetsGroup.BackgroundColor = System.Drawing.SystemColors.ButtonFace;
		dataGridViewCellStyle4.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
		dataGridViewCellStyle4.BackColor = System.Drawing.SystemColors.Control;
		dataGridViewCellStyle4.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		dataGridViewCellStyle4.ForeColor = System.Drawing.SystemColors.WindowText;
		dataGridViewCellStyle4.SelectionBackColor = System.Drawing.SystemColors.Highlight;
		dataGridViewCellStyle4.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
		dataGridViewCellStyle4.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
		this.gridTargetsGroup.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle4;
		this.gridTargetsGroup.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.gridTargetsGroup.Columns.AddRange(this.dataGridViewTextBoxColumn2, this.GroupID, this.CanSend);
		dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
		dataGridViewCellStyle5.BackColor = System.Drawing.SystemColors.Window;
		dataGridViewCellStyle5.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		dataGridViewCellStyle5.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		dataGridViewCellStyle5.SelectionBackColor = System.Drawing.SystemColors.Highlight;
		dataGridViewCellStyle5.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
		dataGridViewCellStyle5.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
		this.gridTargetsGroup.DefaultCellStyle = dataGridViewCellStyle5;
		this.gridTargetsGroup.Location = new System.Drawing.Point(15, 61);
		this.gridTargetsGroup.Margin = new System.Windows.Forms.Padding(2);
		this.gridTargetsGroup.Name = "gridTargetsGroup";
		dataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
		dataGridViewCellStyle6.BackColor = System.Drawing.SystemColors.Control;
		dataGridViewCellStyle6.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		dataGridViewCellStyle6.ForeColor = System.Drawing.SystemColors.WindowText;
		dataGridViewCellStyle6.SelectionBackColor = System.Drawing.SystemColors.Highlight;
		dataGridViewCellStyle6.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
		dataGridViewCellStyle6.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
		this.gridTargetsGroup.RowHeadersDefaultCellStyle = dataGridViewCellStyle6;
		this.gridTargetsGroup.RowTemplate.Height = 24;
		this.gridTargetsGroup.Size = new System.Drawing.Size(266, 529);
		this.gridTargetsGroup.TabIndex = 1;
		this.gridTargetsGroup.RowsAdded += new System.Windows.Forms.DataGridViewRowsAddedEventHandler(gridTargetsGroup_RowsAdded);
		this.gridTargetsGroup.RowsRemoved += new System.Windows.Forms.DataGridViewRowsRemovedEventHandler(gridTargetsGroup_RowsRemoved);
		this.dataGridViewTextBoxColumn2.HeaderText = "Group Names";
		this.dataGridViewTextBoxColumn2.Name = "dataGridViewTextBoxColumn2";
		this.dataGridViewTextBoxColumn2.Width = 200;
		this.GroupID.HeaderText = "GroupID";
		this.GroupID.Name = "GroupID";
		this.GroupID.ReadOnly = true;
		this.CanSend.HeaderText = "CanSend";
		this.CanSend.Name = "CanSend";
		this.CanSend.ReadOnly = true;
		this.Tools.AutoScroll = true;
		this.Tools.ImageKey = "icons8_maintenance_48px.png";
		this.Tools.Location = new System.Drawing.Point(4, 39);
		this.Tools.Margin = new System.Windows.Forms.Padding(2);
		this.Tools.Name = "Tools";
		this.Tools.Padding = new System.Windows.Forms.Padding(2);
		this.Tools.Size = new System.Drawing.Size(1316, 670);
		this.Tools.TabIndex = 2;
		this.Tools.Text = "Tools";
		this.Tools.UseVisualStyleBackColor = true;
		this.imageListMainTabs.ImageStream = (System.Windows.Forms.ImageListStreamer)resources.GetObject("imageListMainTabs.ImageStream");
		this.imageListMainTabs.TransparentColor = System.Drawing.Color.Transparent;
		this.imageListMainTabs.Images.SetKeyName(0, "icons8_user_96px.png");
		this.imageListMainTabs.Images.SetKeyName(1, "icons8_people_96px.png");
		this.imageListMainTabs.Images.SetKeyName(2, "icons8_maintenance_48px.png");
		this.lblSection.AutoSize = true;
		this.lblSection.ForeColor = System.Drawing.Color.White;
		this.lblSection.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.lblSection.Location = new System.Drawing.Point(165, 24);
		this.lblSection.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblSection.Name = "lblSection";
		this.lblSection.Size = new System.Drawing.Size(35, 13);
		this.lblSection.TabIndex = 1;
		this.lblSection.Text = "label1";
		this.toolTip1.BackColor = System.Drawing.Color.Black;
		this.toolTip1.ForeColor = System.Drawing.Color.White;
		this.contextMenuStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
		this.contextMenuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[3] { this.keyMarkersToolStripMenuItem, this.randomNumberToolStripMenuItem, this.builtInVariableToolStripMenuItem });
		this.contextMenuStrip1.Name = "contextMenuStrip1";
		this.contextMenuStrip1.Size = new System.Drawing.Size(171, 82);
		this.keyMarkersToolStripMenuItem.BackColor = System.Drawing.SystemColors.ButtonHighlight;
		this.keyMarkersToolStripMenuItem.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		this.keyMarkersToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_curly_brackets_24px;
		this.keyMarkersToolStripMenuItem.Name = "keyMarkersToolStripMenuItem";
		this.keyMarkersToolStripMenuItem.Size = new System.Drawing.Size(170, 26);
		this.keyMarkersToolStripMenuItem.Text = "Add KeyMarkers";
		this.keyMarkersToolStripMenuItem.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.keyMarkersToolStripMenuItem.Click += new System.EventHandler(keyMarkersToolStripMenuItem_Click);
		this.randomNumberToolStripMenuItem.Name = "randomNumberToolStripMenuItem";
		this.randomNumberToolStripMenuItem.Size = new System.Drawing.Size(170, 26);
		this.randomNumberToolStripMenuItem.Text = "Random Number";
		this.randomNumberToolStripMenuItem.Click += new System.EventHandler(randomNumberToolStripMenuItem_Click);
		this.builtInVariableToolStripMenuItem.Name = "builtInVariableToolStripMenuItem";
		this.builtInVariableToolStripMenuItem.Size = new System.Drawing.Size(170, 26);
		this.builtInVariableToolStripMenuItem.Text = "Built In Variable";
		this.builtInVariableToolStripMenuItem.Click += new System.EventHandler(builtInVariableToolStripMenuItem_Click);
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoSize = true;
		this.label1.BackColor = System.Drawing.SystemColors.Control;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 4.8f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(1173, 26);
		this.label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(27, 7);
		this.label1.TabIndex = 4;
		this.label1.Text = "V 2.7.3";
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
		this.contextMenuStrip3.ImageScalingSize = new System.Drawing.Size(22, 22);
		this.contextMenuStrip3.Items.AddRange(new System.Windows.Forms.ToolStripItem[1] { this.addCaptionToolStripMenuItem });
		this.contextMenuStrip3.Name = "contextMenuStrip3";
		this.contextMenuStrip3.Size = new System.Drawing.Size(148, 32);
		this.addCaptionToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_align_center_24px;
		this.addCaptionToolStripMenuItem.Name = "addCaptionToolStripMenuItem";
		this.addCaptionToolStripMenuItem.Size = new System.Drawing.Size(147, 28);
		this.addCaptionToolStripMenuItem.Text = "Add Caption";
		this.addCaptionToolStripMenuItem.Click += new System.EventHandler(addCaptionToolStripMenuItem_Click);
		this.materialButton31.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton31.AutoSize = false;
		this.materialButton31.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton31.Location = new System.Drawing.Point(981, 14);
		this.materialButton31.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton31.Name = "materialButton31";
		this.materialButton31.Size = new System.Drawing.Size(45, 36);
		this.materialButton31.TabIndex = 6;
		this.materialButton31.UseVisualStyleBackColor = true;
		this.materialButton31.Click += new System.EventHandler(materialButton31_Click_1);
		this.materialButton34.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton34.AutoSize = false;
		this.materialButton34.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton34.Location = new System.Drawing.Point(828, 14);
		this.materialButton34.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton34.Name = "materialButton34";
		this.materialButton34.Size = new System.Drawing.Size(135, 36);
		this.materialButton34.TabIndex = 7;
		this.materialButton34.Text = "Accounts";
		this.materialButton34.UseVisualStyleBackColor = true;
		this.materialButton34.Click += new System.EventHandler(materialButton34_Click);
		this.chkDarkMode.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.chkDarkMode.AutoSize = true;
		this.chkDarkMode.ForeColor = System.Drawing.Color.White;
		this.chkDarkMode.ImeMode = System.Windows.Forms.ImeMode.NoControl;
		this.chkDarkMode.Location = new System.Drawing.Point(1137, 21);
		this.chkDarkMode.Margin = new System.Windows.Forms.Padding(2);
		this.chkDarkMode.Name = "chkDarkMode";
		this.chkDarkMode.Size = new System.Drawing.Size(79, 17);
		this.chkDarkMode.TabIndex = 2;
		this.chkDarkMode.Text = "Dark Mode";
		this.chkDarkMode.UseVisualStyleBackColor = true;
		this.chkDarkMode.CheckedChanged += new System.EventHandler(chkDarkMode_CheckedChanged);
		this.materialButton35.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton35.AutoSize = false;
		this.materialButton35.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton35.BackColor = System.Drawing.SystemColors.ActiveCaption;
		this.materialButton35.Location = new System.Drawing.Point(772, 14);
		this.materialButton35.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton35.Name = "materialButton35";
		this.materialButton35.Size = new System.Drawing.Size(41, 36);
		this.materialButton35.TabIndex = 8;
		this.materialButton35.UseVisualStyleBackColor = true;
		this.materialButton35.Click += new System.EventHandler(materialButton35_Click);
		this.btnAutoGMap = new System.Windows.Forms.Button();
		this.btnAutoGMap.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.btnAutoGMap.AutoSize = false;
		this.btnAutoGMap.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnAutoGMap.BackColor = System.Drawing.Color.FromArgb(76, 175, 80);
		this.btnAutoGMap.Location = new System.Drawing.Point(620, 14);
		this.btnAutoGMap.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnAutoGMap.Name = "btnAutoGMap";
		this.btnAutoGMap.Size = new System.Drawing.Size(141, 36);
		this.btnAutoGMap.TabIndex = 9;
		this.btnAutoGMap.Text = "GMap Auto";
		this.btnAutoGMap.UseVisualStyleBackColor = false;
		this.btnAutoGMap.Click += new System.EventHandler(btnAutoGMap_Click);
		this.contextMenuStrip4.ImageScalingSize = new System.Drawing.Size(20, 20);
		this.contextMenuStrip4.Items.AddRange(new System.Windows.Forms.ToolStripItem[6] { this.toolStripMenuItem1, this.locationToolStripMenuItem, this.contactToolStripMenuItem, this.audioRecordingToolStripMenuItem, this.stickerToolStripMenuItem, this.videoNoteToolStripMenuItem });
		this.contextMenuStrip4.Name = "contextMenuStrip1";
		this.contextMenuStrip4.Size = new System.Drawing.Size(168, 160);
		this.toolStripMenuItem1.Image = HelloWhats.Properties.Resources.icons8_documents_24px;
		this.toolStripMenuItem1.Name = "toolStripMenuItem1";
		this.toolStripMenuItem1.Size = new System.Drawing.Size(167, 26);
		this.toolStripMenuItem1.Text = "Media";
		this.toolStripMenuItem1.Click += new System.EventHandler(toolStripMenuItem1_Click);
		this.locationToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_location_24px;
		this.locationToolStripMenuItem.Name = "locationToolStripMenuItem";
		this.locationToolStripMenuItem.Size = new System.Drawing.Size(167, 26);
		this.locationToolStripMenuItem.Text = "Location";
		this.locationToolStripMenuItem.Click += new System.EventHandler(locationToolStripMenuItem_Click);
		this.contactToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_contact_24px;
		this.contactToolStripMenuItem.Name = "contactToolStripMenuItem";
		this.contactToolStripMenuItem.Size = new System.Drawing.Size(167, 26);
		this.contactToolStripMenuItem.Text = "Contact";
		this.contactToolStripMenuItem.Click += new System.EventHandler(contactToolStripMenuItem_Click);
		this.audioRecordingToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_microphone_24px_1;
		this.audioRecordingToolStripMenuItem.Name = "audioRecordingToolStripMenuItem";
		this.audioRecordingToolStripMenuItem.Size = new System.Drawing.Size(167, 26);
		this.audioRecordingToolStripMenuItem.Text = "Audio Recording";
		this.audioRecordingToolStripMenuItem.Click += new System.EventHandler(audioRecordingToolStripMenuItem_Click);
		this.stickerToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_bored_24px_1;
		this.stickerToolStripMenuItem.Name = "stickerToolStripMenuItem";
		this.stickerToolStripMenuItem.Size = new System.Drawing.Size(167, 26);
		this.stickerToolStripMenuItem.Text = "Sticker";
		this.stickerToolStripMenuItem.Click += new System.EventHandler(stickerToolStripMenuItem_Click);
		this.videoNoteToolStripMenuItem.Image = HelloWhats.Properties.Resources.icons8_sphere_24px_1;
		this.videoNoteToolStripMenuItem.Name = "videoNoteToolStripMenuItem";
		this.videoNoteToolStripMenuItem.Size = new System.Drawing.Size(167, 26);
		this.videoNoteToolStripMenuItem.Text = "Video Note";
		this.videoNoteToolStripMenuItem.Click += new System.EventHandler(videoNoteToolStripMenuItem_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1280, 800);
		base.MinimumSize = new System.Drawing.Size(1100, 700);
		base.Controls.Add(this.materialButton35);
		base.Controls.Add(this.btnAutoGMap);
		base.Controls.Add(this.materialButton34);
		base.Controls.Add(this.materialButton31);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.chkDarkMode);
		base.Controls.Add(this.lblSection);
		base.Controls.Add(this.tabMain);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.KeyPreview = true;
		base.Margin = new System.Windows.Forms.Padding(2);
		base.Name = "WaSenderForm";
		base.Padding = new System.Windows.Forms.Padding(0, 52, 0, 0);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Yajes Plus";
		base.WindowState = System.Windows.Forms.FormWindowState.Normal;
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(WaSenderForm_FormClosing);
		base.Load += new System.EventHandler(Form1_Load);
		base.KeyDown += new System.Windows.Forms.KeyEventHandler(WaSenderForm_KeyDown);
		base.KeyPress += new System.Windows.Forms.KeyPressEventHandler(WaSenderForm_KeyPress);
		this.tabMain.ResumeLayout(false);
		this.tabPage1.ResumeLayout(false);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		this.materialTabControl2.ResumeLayout(false);
		this.tabPage3.ResumeLayout(false);
		this.tableLayoutPanel1.ResumeLayout(false);
		this.groupBox11.ResumeLayout(false);
		this.panel1.ResumeLayout(false);
		this.groupBox1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		this.tabPage4.ResumeLayout(false);
		this.tableLayoutPanel2.ResumeLayout(false);
		this.groupBox12.ResumeLayout(false);
		this.panel2.ResumeLayout(false);
		this.groupBox2.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView2).EndInit();
		this.tabPage5.ResumeLayout(false);
		this.tableLayoutPanel5.ResumeLayout(false);
		this.groupBox13.ResumeLayout(false);
		this.panel3.ResumeLayout(false);
		this.groupBox3.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView3).EndInit();
		this.tabPage6.ResumeLayout(false);
		this.tableLayoutPanel4.ResumeLayout(false);
		this.groupBox14.ResumeLayout(false);
		this.panel4.ResumeLayout(false);
		this.groupBox4.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView4).EndInit();
		this.tabPage8.ResumeLayout(false);
		this.tabPage8.PerformLayout();
		this.tableLayoutPanel3.ResumeLayout(false);
		this.groupBox15.ResumeLayout(false);
		this.panel5.ResumeLayout(false);
		this.groupBox5.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView5).EndInit();
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargets).EndInit();
		this.tabPage2.ResumeLayout(false);
		this.materialCard4.ResumeLayout(false);
		this.materialCard4.PerformLayout();
		this.materialCard5.ResumeLayout(false);
		this.materialCard5.PerformLayout();
		this.materialTabControl1.ResumeLayout(false);
		this.tabPage7.ResumeLayout(false);
		this.groupBox16.ResumeLayout(false);
		this.panel6.ResumeLayout(false);
		this.groupBox6.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView6).EndInit();
		this.tabPage9.ResumeLayout(false);
		this.groupBox17.ResumeLayout(false);
		this.panel7.ResumeLayout(false);
		this.groupBox7.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView7).EndInit();
		this.tabPage10.ResumeLayout(false);
		this.groupBox18.ResumeLayout(false);
		this.panel8.ResumeLayout(false);
		this.groupBox8.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView8).EndInit();
		this.tabPage11.ResumeLayout(false);
		this.groupBox19.ResumeLayout(false);
		this.panel9.ResumeLayout(false);
		this.groupBox9.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView9).EndInit();
		this.tabPage12.ResumeLayout(false);
		this.tabPage12.PerformLayout();
		this.groupBox20.ResumeLayout(false);
		this.panel10.ResumeLayout(false);
		this.groupBox10.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView10).EndInit();
		this.materialCard6.ResumeLayout(false);
		this.materialCard6.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.gridTargetsGroup).EndInit();
		this.Tools.ResumeLayout(false);
		this.contextMenuStrip1.ResumeLayout(false);
		this.contextMenuStrip2.ResumeLayout(false);
		this.contextMenuStrip3.ResumeLayout(false);
		this.contextMenuStrip4.ResumeLayout(false);
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
