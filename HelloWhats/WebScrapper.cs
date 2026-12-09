#define DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HtmlAgilityPack;
using MaterialSkin;
using MaterialSkin.Controls;
using OfficeOpenXml;
using HelloWhats.Alerts;
using HelloWhats.Model;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender;

namespace HelloWhats;

public class WebScrapper : MaterialForm
{
	private BackgroundWorker backgroundWorker;

	private List<string> importLists;

	private bool isRunning;

	public static bool checSublinks = true;

	public static int depth = 0;

	private WaSenderForm waSenderForm;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private GeneralSettingsModel generalSettingsModel;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialButton materialButton1;

	private MaterialLabel materialLabel4;

	private TableLayoutPanel tableLayoutPanel1;

	private MaterialCard materialCard3;

	private MaterialLabel materialLabel2;

	private MaterialCard materialCard2;

	private MaterialLabel materialLabel1;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn Column2;

	private DataGridView dataGridView2;

	private DataGridViewTextBoxColumn Column3;

	private DataGridViewTextBoxColumn Column4;

	private MaterialCheckbox materialCheckbox1;

	private TextBox textBox1;

	private MaterialLabel materialLabel5;

	private Label label1;

	private MaterialButton materialButton3;

	private MaterialButton materialButton2;

	private MaterialButton materialButton4;

	private MaterialButton materialButton5;

	private SaveFileDialog savesampleExceldialog;

	private MaterialButton materialButton6;

	private MaterialTextBox2 materialTextBox21;

	private MaterialButton materialButton7;

	private MaterialButton materialButton8;

	private MaterialButton materialButton9;

	public static List<ResultHolder> resultHolderList { get; set; }

	public WebScrapper(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		generalSettingsModel = Config.GetSettings();
	}

	public WebScrapper(WaSenderForm _waSenderForm, List<string> _importLists)
	{
		InitializeComponent();
		importLists = _importLists;
		waSenderForm = _waSenderForm;
		if (importLists.Count() > 1)
		{
			foreach (string importList in importLists)
			{
				textBox1.Text = textBox1.Text + importList + Environment.NewLine;
			}
		}
		generalSettingsModel = Config.GetSettings();
	}

	private void WebScrapper_Load(object sender, EventArgs e)
	{
		initLanguages();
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
			Utils.showError("Operation was canceled.");
			return;
		}
		if (e.Error != null)
		{
			Utils.showError("Operation was canceled.");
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

	private void BackgroundWorkerDoWork(object sender, DoWorkEventArgs e)
	{
		ScrapData();
	}

	private void BackgroundWorkerRunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		label1.Text = "Completed";
	}

	private void BackgroundWorkerProgressChanged(object sender, ProgressChangedEventArgs e)
	{
	}

	private async void ScrapDataAsync()
	{
		int mainLinkCount = 0;
		foreach (ResultHolder item in resultHolderList)
		{
			mainLinkCount++;
			if (!isRunning)
			{
				continue;
			}
			if (!item.MainLink.StartsWith("https://") && !item.MainLink.StartsWith("http://"))
			{
				return;
			}
			try
			{
				ServicePointManager.Expect100Continue = true;
				if (item.MainLink.Contains("?"))
				{
					string[] array = item.MainLink.Split('?');
					item.MainLink = array[0];
				}
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
				HtmlWeb htmlWeb = new HtmlWeb();
				HtmlAgilityPack.HtmlDocument htmlDocument = await htmlWeb.LoadFromWebAsync(item.MainLink);
				item.subLinks.Add(item.MainLink);
				HtmlNodeCollection htmlNodeCollection = htmlDocument.DocumentNode.SelectNodes("//a[@href]");
				if (checSublinks && isRunning && htmlNodeCollection != null)
				{
					foreach (HtmlNode item2 in htmlNodeCollection)
					{
						HtmlAttribute htmlAttribute = item2.Attributes["href"];
						string value = htmlAttribute.Value;
						if (htmlAttribute.Value.Contains(item.MainLink.Replace("https://", "").Replace("http://", "")))
						{
							item.subLinks.Add(value);
						}
						if (!htmlAttribute.Value.Contains("https://") && !htmlAttribute.Value.Contains("http://"))
						{
							if (htmlAttribute.Value.StartsWith("./"))
							{
								string text = htmlAttribute.Value.Replace("./", "");
								item.subLinks.Add(item.MainLink + text);
							}
							else
							{
								item.subLinks.Add(item.MainLink + htmlAttribute.Value);
							}
						}
					}
				}
				int sublinkCount = 1;
				if (item.subLinks == null)
				{
					continue;
				}
				List<string> filteredLinks = item.subLinks;
				if (checSublinks && depth != 0 && item.subLinks.Count() > depth)
				{
					filteredLinks = item.subLinks.Take(depth).ToList();
				}
				foreach (string subLink in filteredLinks)
				{
					if (!isRunning)
					{
						continue;
					}
					try
					{
						HtmlWeb htmlWeb2 = new HtmlWeb();
						HtmlAgilityPack.HtmlDocument htmlDocument2 = await htmlWeb2.LoadFromWebAsync(subLink);
						label1.Text = "Running... Checking in " + item.MainLink + "(" + mainLinkCount + ") out of (" + resultHolderList.Count() + ") - Sub Page (" + sublinkCount + ") Out of (" + filteredLinks.Count() + ")";
						List<HtmlNode> list = htmlDocument2.DocumentNode.Descendants().ToList();
						foreach (HtmlNode item3 in list)
						{
							string outerHtml = item3.OuterHtml;
							outerHtml = outerHtml.Replace("(", "").Replace(")", "").Replace(" ...", ".")
								.Replace("Tel: ", "Tel: +")
								.Replace("Tel.: ", "Tel.: +")
								.Replace("call ", "call +")
								.Replace("Phone :", "")
								.Replace("++", "+");
							Match match = new Regex("(?:\\+)[0-9\\s.\\/-]{10,17}").Match(outerHtml);
							if (match.Success && match.Value.Count(char.IsDigit) > 7)
							{
								match.Value.Replace("/", "").Replace(" ", "").Replace(".", "")
									.Replace("-", "");
								WebItemModel webItemModel = new WebItemModel();
								webItemModel.Value = match.Value;
								webItemModel.SubLink = subLink;
								webItemModel.type = typeEnum.mobilenumber;
								if (item.mobiles.Where((WebItemModel x) => x.Value == match.Value).Count() == 0)
								{
									item.mobiles.Add(webItemModel);
									dataGridView1.Rows.Add(subLink, match.Value);
								}
							}
							List<string> list2 = outerHtml.Split('\n').ToList();
							int num = 0;
							foreach (string item4 in list2)
							{
								Debug.Write(num + Environment.NewLine);
								num++;
								if (item4.Contains(";base64,"))
								{
									continue;
								}
								match = new Regex("(?:[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*|\"(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21\\x23-\\x5b\\x5d-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])*\")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[A-Za-z0-9-]*[a-z0-9])?|\\[(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?|[a-z0-9-]*[a-z0-9]:(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21-\\x5a\\x53-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])+)\\])").Match(item4);
								if (match.Success)
								{
									WebItemModel webItemModel2 = new WebItemModel();
									webItemModel2.Value = match.Value;
									webItemModel2.SubLink = subLink;
									webItemModel2.type = typeEnum.emailId;
									if (item.emailIds.Where((WebItemModel x) => x.Value == match.Value).Count() == 0)
									{
										item.emailIds.Add(webItemModel2);
										dataGridView2.Rows.Add(subLink, match.Value);
									}
								}
							}
						}
						sublinkCount++;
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
		label1.Text = "Completed";
	}

	private void ScrapData()
	{
		int mainLinkCount = 0;
		foreach (ResultHolder item in resultHolderList)
		{
			int num = mainLinkCount;
			mainLinkCount = num + 1;
			if (!isRunning)
			{
				continue;
			}
			if (!item.MainLink.StartsWith("https://") && !item.MainLink.StartsWith("http://"))
			{
				break;
			}
			try
			{
				ServicePointManager.Expect100Continue = true;
				if (item.MainLink.Contains("?"))
				{
					string[] array = item.MainLink.Split('?');
					item.MainLink = array[0];
				}
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
				HtmlWeb htmlWeb = new HtmlWeb();
				htmlWeb.PreRequest = delegate(HttpWebRequest webReq)
				{
					webReq.Timeout = 4000;
					return true;
				};
				HtmlAgilityPack.HtmlDocument htmlDocument = htmlWeb.Load(item.MainLink);
				item.subLinks.Add(item.MainLink);
				HtmlNodeCollection htmlNodeCollection = htmlDocument.DocumentNode.SelectNodes("//a[@href]");
				if (checSublinks && isRunning && htmlNodeCollection != null)
				{
					foreach (HtmlNode item2 in htmlNodeCollection)
					{
						HtmlAttribute htmlAttribute = item2.Attributes["href"];
						string value = htmlAttribute.Value;
						if (htmlAttribute.Value.Contains(item.MainLink.Replace("https://", "").Replace("http://", "")))
						{
							item.subLinks.Add(value);
						}
						if (!htmlAttribute.Value.Contains("https://") && !htmlAttribute.Value.Contains("http://"))
						{
							string text = "";
							if (htmlAttribute.Value.StartsWith("./"))
							{
								string text2 = htmlAttribute.Value.Replace("./", "");
								item.subLinks.Add(item.MainLink + text2);
							}
							else
							{
								item.subLinks.Add(item.MainLink + htmlAttribute.Value);
							}
						}
					}
				}
				int sublinkCount = 1;
				if (item.subLinks == null)
				{
					continue;
				}
				List<string> filteredLinks = item.subLinks;
				if (checSublinks && depth != 0 && item.subLinks.Count() > depth)
				{
					filteredLinks = item.subLinks.Take(depth).ToList();
				}
				foreach (string subLink in filteredLinks)
				{
					if (!isRunning)
					{
						continue;
					}
					try
					{
						HtmlWeb htmlWeb2 = new HtmlWeb();
						HtmlAgilityPack.HtmlDocument htmlDocument2 = htmlWeb2.Load(subLink);
						label1.Invoke((MethodInvoker)delegate
						{
							label1.Text = "Running... Checking in " + item.MainLink + "(" + mainLinkCount + ") out of (" + resultHolderList.Count() + ") - Sub Page (" + sublinkCount + ") Out of (" + filteredLinks.Count() + ")";
						});
						List<HtmlNode> list = htmlDocument2.DocumentNode.Descendants().ToList();
						foreach (HtmlNode item3 in list)
						{
							string outerHtml = item3.OuterHtml;
							outerHtml = outerHtml.Replace("(", "").Replace(")", "").Replace(" ...", ".")
								.Replace("Tel: ", "Tel: +")
								.Replace("Tel.: ", "Tel.: +")
								.Replace("call ", "call +")
								.Replace("Phone :", "")
								.Replace("++", "+");
							Match match = new Regex("(?:\\+)[0-9\\s.\\/-]{10,17}").Match(outerHtml);
							if (match.Success && match.Value.Count(char.IsDigit) > 7)
							{
								string text3 = match.Value.Replace("/", "").Replace(" ", "").Replace(".", "")
									.Replace("-", "");
								WebItemModel webItemModel = new WebItemModel();
								webItemModel.Value = match.Value;
								webItemModel.SubLink = subLink;
								webItemModel.type = typeEnum.mobilenumber;
								if (item.mobiles.Where((WebItemModel x) => x.Value == match.Value).Count() == 0)
								{
									item.mobiles.Add(webItemModel);
									dataGridView1.Invoke((MethodInvoker)delegate
									{
										dataGridView1.Rows.Add(subLink, match.Value);
									});
								}
							}
							List<string> list2 = outerHtml.Split('\n').ToList();
							int num2 = 0;
							foreach (string item4 in list2)
							{
								if (item4.Contains(";base64,"))
								{
									continue;
								}
								num2++;
								Debug.Write(num2 + Environment.NewLine);
								match = new Regex("(?:[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*|\"(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21\\x23-\\x5b\\x5d-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])*\")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[A-Za-z0-9-]*[a-z0-9])?|\\[(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?|[a-z0-9-]*[a-z0-9]:(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21-\\x5a\\x53-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])+)\\])").Match(item4);
								if (!match.Success || !Utils.IsValidEmail(match.Value))
								{
									continue;
								}
								WebItemModel webItemModel2 = new WebItemModel();
								webItemModel2.Value = match.Value;
								webItemModel2.SubLink = subLink;
								webItemModel2.type = typeEnum.emailId;
								if (item.emailIds.Where((WebItemModel x) => x.Value == match.Value).Count() == 0)
								{
									item.emailIds.Add(webItemModel2);
									dataGridView2.Invoke((MethodInvoker)delegate
									{
										dataGridView2.Rows.Add(subLink, match.Value);
									});
								}
							}
						}
						num = sublinkCount;
						sublinkCount = num + 1;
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
	}

	private void initLanguages()
	{
		Text = Strings.WebsiteEMailMobileExtractor;
		materialLabel5.Text = Strings.WebSiteUrls;
		materialButton1.Text = Strings.Start;
		materialLabel1.Text = Strings.MobileNumber;
		materialLabel2.Text = Strings.EmailId;
		materialLabel4.Text = Strings.Status;
		label1.Text = Strings.NotStarted;
		dataGridView1.Columns[0].HeaderText = Strings.Link;
		dataGridView1.Columns[1].HeaderText = Strings.Number;
		dataGridView2.Columns[0].HeaderText = Strings.Link;
		dataGridView2.Columns[1].HeaderText = Strings.EmailId;
		materialCheckbox1.Text = Strings.DeepCheck;
		materialCheckbox1.Checked = true;
		materialButton4.Text = Strings.Stop;
		materialButton2.Text = Strings.Export;
		materialButton3.Text = Strings.ImportNumbers;
		materialButton5.Text = Strings.Export;
		materialTextBox21.Hint = Strings.depth;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (!(textBox1.Text != ""))
		{
			return;
		}
		string[] array = textBox1.Text.Split('\n');
		resultHolderList = new List<ResultHolder>();
		string[] array2 = array;
		foreach (string text in array2)
		{
			string text2 = text.Replace("\r", "");
			if (!text2.EndsWith("/"))
			{
				text2 += "/";
			}
			ResultHolder resultHolder = new ResultHolder();
			resultHolder.MainLink = text2;
			resultHolder.emailIds = new List<WebItemModel>();
			resultHolder.mobiles = new List<WebItemModel>();
			resultHolder.subLinks = new List<string>();
			resultHolderList.Add(resultHolder);
		}
		checSublinks = materialCheckbox1.Checked;
		try
		{
			depth = Convert.ToInt32(materialTextBox21.Text);
		}
		catch (Exception)
		{
			depth = 30;
		}
		backgroundWorker = new BackgroundWorker();
		backgroundWorker.DoWork += BackgroundWorkerDoWork;
		backgroundWorker.ProgressChanged += BackgroundWorkerProgressChanged;
		backgroundWorker.WorkerSupportsCancellation = true;
		backgroundWorker.RunWorkerCompleted += BackgroundWorkerRunWorkerCompleted;
		isRunning = true;
		backgroundWorker.RunWorkerAsync();
		label1.Text = Strings.Running;
	}

	private void WebScrapper_FormClosed(object sender, FormClosedEventArgs e)
	{
		waSenderForm.Show();
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		backgroundWorker.CancelAsync();
		isRunning = false;
		label1.Text = Strings.Stopped;
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		List<string> list = new List<string>();
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			try
			{
				string number = item.Cells[1].Value.ToString();
				number = ProjectCommon.sanitiseNumber(number);
				if (list.Where((string x) => x == number).Count() == 0)
				{
					list.Add(number);
				}
			}
			catch (Exception)
			{
			}
		}
		waSenderForm.ReturnPasteNumber(list);
		Close();
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.Link;
			excelWorksheet.Cells[1, 2].Value = Strings.Number;
			for (int i = 0; i < dataGridView1.Rows.Count; i++)
			{
				if (dataGridView1.Rows[i].Cells[0].Value != null && dataGridView1.Rows[i].Cells[1].Value != null)
				{
					string number = dataGridView1.Rows[i].Cells[0].Value.ToString();
					number = ProjectCommon.sanitiseNumber(number);
					excelWorksheet.Cells[i + 2, 1].Value = number;
					excelWorksheet.Cells[i + 2, 2].Value = dataGridView1.Rows[i].Cells[1].Value.ToString();
				}
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "WebExtract_Numbers.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void materialButton5_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.Link;
			excelWorksheet.Cells[1, 2].Value = Strings.EmailId;
			for (int i = 0; i < dataGridView2.Rows.Count; i++)
			{
				if (dataGridView2.Rows[i].Cells[0].Value != null && dataGridView2.Rows[i].Cells[1].Value != null)
				{
					excelWorksheet.Cells[i + 2, 1].Value = dataGridView2.Rows[i].Cells[0].Value.ToString();
					excelWorksheet.Cells[i + 2, 2].Value = dataGridView2.Rows[i].Cells[1].Value.ToString();
				}
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "WebExtract_Emails.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void materialButton6_Click(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.CheckSubLinks, Strings.DeepCheck, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialCheckbox1_CheckedChanged(object sender, EventArgs e)
	{
		if (materialCheckbox1.Checked)
		{
			materialTextBox21.Enabled = true;
		}
		else
		{
			materialTextBox21.Enabled = false;
		}
	}

	private void materialButton7_Click(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.LimitofSublinksunderanywebsite + ", \n" + Strings.Put0asunlimited, Strings.depth, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialButton8_Click(object sender, EventArgs e)
	{
		dataGridView1.Rows.Clear();
	}

	private void materialButton9_Click(object sender, EventArgs e)
	{
		dataGridView2.Rows.Clear();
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
		this.materialLabel5 = new MaterialSkin.Controls.MaterialLabel();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialLabel4 = new MaterialSkin.Controls.MaterialLabel();
		this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton9 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton5 = new MaterialSkin.Controls.MaterialButton();
		this.dataGridView2 = new System.Windows.Forms.DataGridView();
		this.Column3 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column4 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialLabel2 = new MaterialSkin.Controls.MaterialLabel();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton8 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.label1 = new System.Windows.Forms.Label();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.materialButton6 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialButton7 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		this.tableLayoutPanel1.SuspendLayout();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView2).BeginInit();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialLabel5);
		this.materialCard1.Controls.Add(this.textBox1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 135);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(503, 419);
		this.materialCard1.TabIndex = 0;
		this.materialLabel5.AutoSize = true;
		this.materialLabel5.Depth = 0;
		this.materialLabel5.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel5.Location = new System.Drawing.Point(27, 14);
		this.materialLabel5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(92, 19);
		this.materialLabel5.TabIndex = 7;
		this.materialLabel5.Text = "Web site Urls";
		this.textBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.textBox1.Location = new System.Drawing.Point(18, 55);
		this.textBox1.Multiline = true;
		this.textBox1.Name = "textBox1";
		this.textBox1.ScrollBars = System.Windows.Forms.ScrollBars.Both;
		this.textBox1.Size = new System.Drawing.Size(468, 347);
		this.textBox1.TabIndex = 0;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_play_24px1;
		this.materialButton1.Location = new System.Drawing.Point(18, 643);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(485, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Start";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialLabel4.AutoSize = true;
		this.materialLabel4.Depth = 0;
		this.materialLabel4.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel4.Location = new System.Drawing.Point(23, 95);
		this.materialLabel4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(47, 19);
		this.materialLabel4.TabIndex = 5;
		this.materialLabel4.Text = "Status";
		this.tableLayoutPanel1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel1.ColumnCount = 1;
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Controls.Add(this.materialCard3, 0, 1);
		this.tableLayoutPanel1.Controls.Add(this.materialCard2, 0, 0);
		this.tableLayoutPanel1.Location = new System.Drawing.Point(537, 135);
		this.tableLayoutPanel1.Name = "tableLayoutPanel1";
		this.tableLayoutPanel1.RowCount = 2;
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Size = new System.Drawing.Size(699, 544);
		this.tableLayoutPanel1.TabIndex = 6;
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.materialButton9);
		this.materialCard3.Controls.Add(this.materialButton5);
		this.materialCard3.Controls.Add(this.dataGridView2);
		this.materialCard3.Controls.Add(this.materialLabel2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(14, 286);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard3.Size = new System.Drawing.Size(671, 244);
		this.materialCard3.TabIndex = 4;
		this.materialButton9.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton9.AutoSize = false;
		this.materialButton9.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton9.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton9.Depth = 0;
		this.materialButton9.HighEmphasis = true;
		this.materialButton9.Icon = HelloWhats.Properties.Resources.icons8_erase_24px3;
		this.materialButton9.Location = new System.Drawing.Point(18, 195);
		this.materialButton9.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton9.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton9.Name = "materialButton9";
		this.materialButton9.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton9.Size = new System.Drawing.Size(45, 36);
		this.materialButton9.TabIndex = 5;
		this.materialButton9.Text = " ";
		this.materialButton9.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton9.UseAccentColor = false;
		this.materialButton9.UseVisualStyleBackColor = true;
		this.materialButton9.Click += new System.EventHandler(materialButton9_Click);
		this.materialButton5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton5.Depth = 0;
		this.materialButton5.HighEmphasis = true;
		this.materialButton5.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton5.Location = new System.Drawing.Point(450, 195);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton5.Size = new System.Drawing.Size(202, 36);
		this.materialButton5.TabIndex = 3;
		this.materialButton5.Text = "Export";
		this.materialButton5.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton5.UseAccentColor = false;
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		this.dataGridView2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView2.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView2.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView2.Columns.AddRange(this.Column3, this.Column4);
		this.dataGridView2.Location = new System.Drawing.Point(19, 59);
		this.dataGridView2.Name = "dataGridView2";
		this.dataGridView2.RowTemplate.Height = 24;
		this.dataGridView2.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView2.Size = new System.Drawing.Size(633, 127);
		this.dataGridView2.TabIndex = 2;
		this.Column3.HeaderText = "Link";
		this.Column3.Name = "Column3";
		this.Column4.HeaderText = "EmailId";
		this.Column4.Name = "Column4";
		this.Column4.ReadOnly = true;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Depth = 0;
		this.materialLabel2.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(16, 14);
		this.materialLabel2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(66, 19);
		this.materialLabel2.TabIndex = 1;
		this.materialLabel2.Text = "Email Ids";
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.materialButton8);
		this.materialCard2.Controls.Add(this.materialButton3);
		this.materialCard2.Controls.Add(this.materialButton2);
		this.materialCard2.Controls.Add(this.dataGridView1);
		this.materialCard2.Controls.Add(this.materialLabel1);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(14, 14);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard2.Size = new System.Drawing.Size(671, 244);
		this.materialCard2.TabIndex = 3;
		this.materialButton8.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton8.AutoSize = false;
		this.materialButton8.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton8.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton8.Depth = 0;
		this.materialButton8.HighEmphasis = true;
		this.materialButton8.Icon = HelloWhats.Properties.Resources.icons8_erase_24px3;
		this.materialButton8.Location = new System.Drawing.Point(18, 198);
		this.materialButton8.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton8.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton8.Name = "materialButton8";
		this.materialButton8.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton8.Size = new System.Drawing.Size(45, 36);
		this.materialButton8.TabIndex = 4;
		this.materialButton8.Text = " ";
		this.materialButton8.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton8.UseAccentColor = false;
		this.materialButton8.UseVisualStyleBackColor = true;
		this.materialButton8.Click += new System.EventHandler(materialButton8_Click);
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton3.Location = new System.Drawing.Point(188, 198);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(243, 36);
		this.materialButton3.TabIndex = 3;
		this.materialButton3.Text = "Import Numbers";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton2.Location = new System.Drawing.Point(450, 198);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(202, 36);
		this.materialButton2.TabIndex = 2;
		this.materialButton2.Text = "Export";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Outlined;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.BackgroundColor = System.Drawing.SystemColors.ButtonHighlight;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Column1, this.Column2);
		this.dataGridView1.Location = new System.Drawing.Point(21, 62);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
		this.dataGridView1.Size = new System.Drawing.Size(633, 127);
		this.dataGridView1.TabIndex = 1;
		this.Column1.HeaderText = "Link";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.Column2.HeaderText = "Number";
		this.Column2.Name = "Column2";
		this.Column2.ReadOnly = true;
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Depth = 0;
		this.materialLabel1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(18, 18);
		this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(117, 19);
		this.materialLabel1.TabIndex = 0;
		this.materialLabel1.Text = "Mobile Numbers";
		this.materialCheckbox1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(18, 574);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(118, 37);
		this.materialCheckbox1.TabIndex = 7;
		this.materialCheckbox1.Text = "Deep Check";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialCheckbox1.CheckedChanged += new System.EventHandler(materialCheckbox1_CheckedChanged);
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(95, 97);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(80, 17);
		this.label1.TabIndex = 8;
		this.label1.Text = "Not Started";
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_private_24px;
		this.materialButton4.Location = new System.Drawing.Point(1023, 91);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(202, 36);
		this.materialButton4.TabIndex = 9;
		this.materialButton4.Text = "Stop";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.materialButton6.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton6.AutoSize = false;
		this.materialButton6.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton6.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton6.Depth = 0;
		this.materialButton6.HighEmphasis = true;
		this.materialButton6.Icon = null;
		this.materialButton6.Location = new System.Drawing.Point(173, 563);
		this.materialButton6.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton6.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton6.Name = "materialButton6";
		this.materialButton6.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton6.Size = new System.Drawing.Size(40, 56);
		this.materialButton6.TabIndex = 10;
		this.materialButton6.Text = "?";
		this.materialButton6.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton6.UseAccentColor = false;
		this.materialButton6.UseVisualStyleBackColor = true;
		this.materialButton6.Click += new System.EventHandler(materialButton6_Click);
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Depth";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(269, 568);
		this.materialTextBox21.MaxLength = 32767;
		this.materialTextBox21.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox21.Name = "materialTextBox21";
		this.materialTextBox21.PasswordChar = '\0';
		this.materialTextBox21.PrefixSuffixText = null;
		this.materialTextBox21.ReadOnly = false;
		this.materialTextBox21.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox21.SelectedText = "";
		this.materialTextBox21.SelectionLength = 0;
		this.materialTextBox21.SelectionStart = 0;
		this.materialTextBox21.ShortcutsEnabled = true;
		this.materialTextBox21.Size = new System.Drawing.Size(181, 48);
		this.materialTextBox21.TabIndex = 11;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.Text = "30";
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		this.materialButton7.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialButton7.AutoSize = false;
		this.materialButton7.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton7.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton7.Depth = 0;
		this.materialButton7.HighEmphasis = true;
		this.materialButton7.Icon = null;
		this.materialButton7.Location = new System.Drawing.Point(462, 563);
		this.materialButton7.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton7.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton7.Name = "materialButton7";
		this.materialButton7.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton7.Size = new System.Drawing.Size(40, 56);
		this.materialButton7.TabIndex = 12;
		this.materialButton7.Text = "?";
		this.materialButton7.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Text;
		this.materialButton7.UseAccentColor = false;
		this.materialButton7.UseVisualStyleBackColor = true;
		this.materialButton7.Click += new System.EventHandler(materialButton7_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1259, 720);
		base.Controls.Add(this.materialButton7);
		base.Controls.Add(this.materialTextBox21);
		base.Controls.Add(this.materialButton6);
		base.Controls.Add(this.materialButton4);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.materialCheckbox1);
		base.Controls.Add(this.tableLayoutPanel1);
		base.Controls.Add(this.materialLabel4);
		base.Controls.Add(this.materialButton1);
		base.Controls.Add(this.materialCard1);
		base.Name = "WebScrapper";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Website EMail Mobile Extractor";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(WebScrapper_FormClosed);
		base.Load += new System.EventHandler(WebScrapper_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		this.tableLayoutPanel1.ResumeLayout(false);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView2).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
