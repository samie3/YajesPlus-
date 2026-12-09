using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.WinForms;
using OfficeOpenXml;
using HelloWhats.Alerts;
using HelloWhats.Properties;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class SocialMediaExtractor : MaterialForm
{
	private struct TooltipInfo(string _title, ToolTipIcon _icon, string _message)
	{
		public readonly string title = _title;

		public readonly ToolTipIcon icon = _icon;

		public readonly string message = _message;
	}

	public static string finalURL = "";

	public static int pageIndex = 0;

	private BackgroundWorker worker;

	public static bool isStopped = true;

	public static int WaitFrom = 0;

	public static int WaitTo = 0;

	public static bool isCaptchaDitected = false;

	public static bool IsLoading = false;

	public static bool EnableProxy = false;

	private CampaignStatusEnum campaignStatusEnum;

	private WaSenderForm waSenderForm;

	private readonly Dictionary<Control, TooltipInfo> m_ttipMessages;

	private BalloonToolTip m_ttip;

	private BrowserForm browserForm;

	private WebView2 webBrowser1;

	private IContainer components;

	private MaterialCard materialCard1;

	private MaterialComboBox materialComboBox1;

	private MaterialButton materialButton1;

	private TableLayoutPanel tableLayoutPanel1;

	private MaterialCard materialCard3;

	private MaterialCard materialCard2;

	private MaterialTextBox2 materialTextBox24;

	private Label materialLabel2;

	private MaterialTextBox2 materialTextBox23;

	private Label materialLabel1;

	private DataGridView dataGridView1;

	private ProgressBar progressBar1;

	private MaterialButton materialButton2;

	private DataGridViewTextBoxColumn No;

	private DataGridViewTextBoxColumn Title;

	private DataGridViewTextBoxColumn EmailId;

	private DataGridViewTextBoxColumn MobileNumber;

	private MaterialTextBox2 materialTextBox21;

	private Label label1;

	private Label label2;

	private Label materialLabel3;

	private PictureBox pictureBox1;

	private Label materialLabel4;

	private PictureBox pictureBox2;

	private TextBox textBox1;

	private TextBox textBox2;

	private Label materialLabel5;

	private TextBox textBox3;

	private PictureBox pictureBox3;

	private MaterialButton materialButton3;

	private SaveFileDialog savesampleExceldialog;

	private LinkLabel linkLabel1;

	public SocialMediaExtractor(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		m_ttipMessages = new Dictionary<Control, TooltipInfo>
		{
			{
				pictureBox1,
				new TooltipInfo(Strings.KeyWords, ToolTipIcon.Info, Strings.WhatareyouLookingFor + " ." + Environment.NewLine + Strings.ieWebDevelopersWebDesignersect + Environment.NewLine + Strings.Youcanaddmultiplekeywords + " , " + Strings.KeepeachKeywordinonline)
			},
			{
				pictureBox2,
				new TooltipInfo(Strings.Mobile, ToolTipIcon.Info, Strings.TograbMobileNumbers + "." + Environment.NewLine + Strings.AddYourCountryCodeonly + Environment.NewLine + Strings.KeepeachCountrycodeinonline)
			},
			{
				pictureBox3,
				new TooltipInfo(Strings.EmailId, ToolTipIcon.Info, Strings.TograbEmailIds + Environment.NewLine + Strings.Addemailidsourcetotargetlike + Environment.NewLine + Strings.Keepeachemailinonline)
			}
		};
		m_ttip = new BalloonToolTip(this);
		InitBrowser();
	}

	private void InitBrowser()
	{
		browserForm = new BrowserForm();
		browserForm.TopLevel = false;
		browserForm.FormBorderStyle = FormBorderStyle.None;
		browserForm.Dock = DockStyle.Fill;
		materialCard2.Padding = new Padding(0);
		materialCard2.Controls.Add(browserForm);
		browserForm.Show();
		webBrowser1 = browserForm.webView2Configured;
		webBrowser1.EnsureCoreWebView2Async();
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

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		campaignStatusEnum = _campaignStatus;
		AutomationCommon.ChangeCampStatus(_campaignStatus, label2);
	}

	private void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		while (isStopped)
		{
			if (IsLoading)
			{
				continue;
			}
			if (!isCaptchaDitected)
			{
				NavigateBrowser();
			}
			List<DataResultModel> list = Start();
			pageIndex += 10;
			if (list.Count() == 0 && !isCaptchaDitected)
			{
				string html = GetHtml();
				if (!html.Contains("nBDE1b") && !html.Contains("G5eFlf"))
				{
					worker.CancelAsync();
					isStopped = false;
				}
			}
			else
			{
				dataGridView1.Invoke((MethodInvoker)delegate
				{
					foreach (DataResultModel item in list)
					{
						int count = dataGridView1.Rows.Count;
						dataGridView1.Rows.Add();
						dataGridView1.Rows[count].Cells[0].Value = dataGridView1.Rows.Count;
						dataGridView1.Rows[count].Cells[1].Value = item.title;
						dataGridView1.Rows[count].Cells[2].Value = item.email;
						dataGridView1.Rows[count].Cells[3].Value = item.mobileNumber;
						dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
					}
				});
			}
			int millisecondsTimeout = new Random().Next(WaitFrom * 1000, WaitTo * 1000);
			Thread.Sleep(millisecondsTimeout);
			IsLoading = false;
		}
	}

	private void worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
	{
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		try
		{
			if (e.Result is Exception)
			{
				Exception ex = (Exception)e.Result;
				ChangeCampStatus(CampaignStatusEnum.Error);
				MessageBox.Show(ex.Message, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
				stopProgressbar();
				return;
			}
		}
		catch (Exception)
		{
		}
		stopProgressbar();
		ChangeCampStatus(CampaignStatusEnum.Finish);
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

	private string _sanitiseit(string word)
	{
		word = word.Trim().Replace("\r", "").Replace("+", "%2B")
			.Replace(" ", "+");
		return word;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (worker.IsBusy)
		{
			return;
		}
		if (textBox1.Text == "" || textBox2.Text == "")
		{
			MessageBox.Show(Strings.ProvideInputs + Environment.NewLine + "*" + Strings.KeyWords + Environment.NewLine + "*" + Strings.MobileNumber, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			return;
		}
		string text = "";
		string[] array = textBox1.Text.Split('\n');
		List<string> list = new List<string>();
		if (textBox1.Text != "")
		{
			string[] array2 = array;
			foreach (string word in array2)
			{
				list.Add("\"" + _sanitiseit(word) + "\"");
			}
		}
		array = textBox2.Text.Split('\n');
		if (textBox2.Text != "")
		{
			string[] array3 = array;
			foreach (string word2 in array3)
			{
				list.Add("\"" + _sanitiseit(word2) + "\"");
			}
		}
		array = textBox3.Text.Split('\n');
		if (textBox3.Text != "")
		{
			string[] array4 = array;
			foreach (string word3 in array4)
			{
				list.Add("\"" + _sanitiseit(word3) + "\"");
			}
		}
		if (materialTextBox21.Text != "")
		{
			list.Add("\"" + _sanitiseit(materialTextBox21.Text) + "\"");
		}
		List<string> values = list.ToList();
		text = string.Join("+AND+", values);
		string text2 = (!string.IsNullOrEmpty(Convert.ToString(materialComboBox1.SelectedValue)) ? ("+site:" + materialComboBox1.SelectedValue) : "");
		finalURL = "https://www.google.com/search?q=" + text + text2 + "/&ei=kXe_ZIPXBv6RseMPx4m04AM&start=";
		try
		{
			WaitFrom = Convert.ToInt32(materialTextBox23.Text.ToString());
			WaitTo = Convert.ToInt32(materialTextBox24.Text.ToString());
		}
		catch (Exception)
		{
		}
		startProgressBar();
		isStopped = true;
		pageIndex = 0;
		Thread.Sleep(1000);
		dataGridView1.Rows.Clear();
		worker.RunWorkerAsync();
		ChangeCampStatus(CampaignStatusEnum.Running);
	}

	private void NavigateBrowser()
	{
		IsLoading = true;
		try
		{
			webBrowser1.Invoke((MethodInvoker)delegate
			{
				if (webBrowser1 != null && webBrowser1.CoreWebView2 != null)
				{
					webBrowser1.CoreWebView2.Navigate(finalURL + pageIndex);
				}
			});
		}
		catch (Exception)
		{
		}
	}

	private void MainForm_Load(object sender, EventArgs e)
	{
		Init();
		initLanguages();
		initBackgroundWorker();
		m_ttip.Create();
	}

	private void initLanguages()
	{
		Text = Strings.SocialMediaDataExtractor;
		materialLabel3.Text = Strings.KeyWords;
		materialLabel4.Text = Strings.Mobile;
		materialTextBox21.Hint = Strings.LocationOptional;
		materialComboBox1.Hint = Strings.SocialMedicaWebsite;
		materialLabel5.Text = Strings.EmailId;
		materialLabel1.Text = Strings.DelayInSecondsAfterEachPage;
		materialLabel2.Text = Strings.to;
		materialButton1.Text = Strings.Start;
		materialButton2.Text = Strings.Stop;
		label1.Text = Strings.Status;
		materialButton3.Text = Strings.Export;
		linkLabel1.Text = "<< " + Strings.ImportNumberinSender;
		dataGridView1.Columns[0].HeaderText = "#";
		dataGridView1.Columns[1].HeaderText = Strings.Title;
		dataGridView1.Columns[2].HeaderText = Strings.EmailId;
		dataGridView1.Columns[3].HeaderText = Strings.MobileNumber;
	}

	private void Init()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("", "(" + Strings.DefaultGoogleSearch + ")");
		dictionary.Add("linkedin.com", "linkedin");
		dictionary.Add("facebook.com", "facebook");
		dictionary.Add("instagram.com/", "instagram");
		dictionary.Add("https://t.me/", "telegram");
		dictionary.Add("https://tiktok.com/", "tiktok");
		dictionary.Add("https://youtube.com/", "youtube");
		materialComboBox1.DataSource = new BindingSource(dictionary, null);
		materialComboBox1.DisplayMember = "Value";
		materialComboBox1.ValueMember = "Key";
		textBox3.Text = "@gmail.com" + Environment.NewLine;
		textBox3.Text += "@yahoo.com";
	}

	private string CleanWebString(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.StartsWith("\"") && s.EndsWith("\""))
		{
			s = s.Substring(1, s.Length - 2);
		}
		return Regex.Unescape(s);
	}

	private string GetHtml()
	{
		string html = "";
		try
		{
			TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
			webBrowser1.Invoke((MethodInvoker)async delegate
			{
				try
				{
					if (webBrowser1 != null && webBrowser1.CoreWebView2 != null)
					{
						html = await webBrowser1.CoreWebView2.ExecuteScriptAsync("document.documentElement.outerHTML");
					}
				}
				catch
				{
				}
				finally
				{
					tcs.SetResult(result: true);
				}
			});
			tcs.Task.Wait();
		}
		catch (Exception)
		{
		}
		return CleanWebString(html);
	}

	private void WaitForPageLoad()
	{
		int num = 15;
		int millisecondsTimeout = 1000;
		for (int i = 0; i < num; i++)
		{
			string html = GetHtml();
			if (html.Contains("Gx5Zad") || html.Contains("xpd") || html.Contains("<h3") || html.Contains("search"))
			{
				break;
			}
			Thread.Sleep(millisecondsTimeout);
		}
		Thread.Sleep(2000);
	}

	private List<DataResultModel> Start()
	{
		WaitForPageLoad();
		List<DataResultModel> list = new List<DataResultModel>();
		string jsonResult = "";
		try
		{
			TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
			webBrowser1.Invoke((MethodInvoker)async delegate
			{
				try
				{
					string javaScript = "\r\n                            (function() {\r\n                                var results = [];\r\n                                var items = document.querySelectorAll('div.g');\r\n                                if (items.length === 0) items = document.querySelectorAll('div[data-hveid]');\r\n                                if (items.length === 0) items = document.querySelectorAll('div.Gx5Zad'); \r\n\r\n                                items.forEach(function(item) {\r\n                                    var titleParams = item.querySelector('h3');\r\n                                    var linkParams = item.querySelector('a');\r\n                                    if (titleParams && linkParams) {\r\n                                        results.push({\r\n                                            title: titleParams.innerText,\r\n                                            info: item.innerText,\r\n                                            link: linkParams.href\r\n                                        });\r\n                                    }\r\n                                });\r\n                                return JSON.stringify(results);\r\n                            })();\r\n                        ";
					jsonResult = await webBrowser1.CoreWebView2.ExecuteScriptAsync(javaScript);
				}
				catch
				{
				}
				finally
				{
					tcs.SetResult(result: true);
				}
			});
			tcs.Task.Wait();
			if (!string.IsNullOrEmpty(jsonResult) && jsonResult != "null")
			{
				string json = JsonSerializer.Deserialize<string>(jsonResult);
				List<Dictionary<string, string>> list2 = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json);
				foreach (Dictionary<string, string> item in list2)
				{
					DataResultModel dataResultModel = new DataResultModel();
					dataResultModel.title = (item.ContainsKey("title") ? item["title"] : "");
					dataResultModel.link = (item.ContainsKey("link") ? item["link"] : "");
					string text = (item.ContainsKey("info") ? item["info"] : "");
					if (dataResultModel.link.Contains("/url?q="))
					{
						dataResultModel.link = dataResultModel.link.Split(new string[1] { "/url?q=" }, StringSplitOptions.None)[1].Split('&')[0];
					}
					dataResultModel.address = text.Replace(";", "-").Replace(",", "-").Replace("...", ".");
					Match match = new Regex("(?:\\+)[0-9\\s.\\/-]{10,17}").Match(dataResultModel.title + " " + text);
					if (match.Success && match.Value.Count(char.IsDigit) > 7)
					{
						dataResultModel.mobileNumber = match.Value.Replace("/", "").Replace(" ", "").Replace(".", "")
							.Replace("-", "");
					}
					match = new Regex("(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*|\"(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21\\x23-\\x5b\\x5d-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])*\")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?|\\[(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?|[a-z0-9-]*[a-z0-9]:(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21-\\x5a\\x53-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])+)\\])").Match(dataResultModel.title + " " + text);
					if (match.Success)
					{
						dataResultModel.email = match.Value;
					}
					if (!string.IsNullOrEmpty(dataResultModel.email) || !string.IsNullOrEmpty(dataResultModel.mobileNumber))
					{
						list.Add(dataResultModel);
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return list;
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		isStopped = false;
		stopProgressbar();
		worker.CancelAsync();
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void pictureBox1_MouseHover(object sender, EventArgs e)
	{
		setToolTip(sender);
	}

	private void pictureBox1_MouseLeave(object sender, EventArgs e)
	{
		m_ttip.Hide();
	}

	private void pictureBox2_MouseHover(object sender, EventArgs e)
	{
		setToolTip(sender);
	}

	private void setToolTip(object sender)
	{
		TooltipInfo tooltipInfo = m_ttipMessages[sender as Control];
		m_ttip.strTitle = tooltipInfo.title;
		m_ttip.icon = tooltipInfo.icon;
		m_ttip.strText = tooltipInfo.message;
		Point pt = PointToClient(Cursor.Position);
		pt.X++;
		pt.Y++;
		m_ttip.Show(pt);
	}

	private void pictureBox2_MouseLeave(object sender, EventArgs e)
	{
		m_ttip.Hide();
	}

	private void pictureBox3_MouseHover(object sender, EventArgs e)
	{
		setToolTip(sender);
	}

	private void pictureBox3_MouseLeave(object sender, EventArgs e)
	{
		m_ttip.Hide();
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "Number_Filter_" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("MemberListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = "#";
			excelWorksheet.Cells[1, 2].Value = Strings.Title;
			excelWorksheet.Cells[1, 3].Value = Strings.EmailId;
			excelWorksheet.Cells[1, 3].Value = Strings.Mobile;
			int num = 0;
			foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
			{
				excelWorksheet.Cells[num + 2, 1].Value = ((item.Cells[0].Value != null) ? item.Cells[0].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 2].Value = ((item.Cells[1].Value != null) ? item.Cells[1].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 3].Value = ((item.Cells[2].Value != null) ? item.Cells[2].Value.ToString() : "");
				excelWorksheet.Cells[num + 2, 4].Value = ((item.Cells[3].Value != null) ? item.Cells[3].Value.ToString() : "");
				num++;
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "SocialMediaData.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void SocialMediaExtractor_FormClosing(object sender, FormClosingEventArgs e)
	{
		waSenderForm.formReturn(success: true);
	}

	private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
	{
		List<string> list = new List<string>();
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			string text = ((item.Cells[3].Value != null) ? item.Cells[3].Value.ToString() : "");
			text = text.Replace(" ", "").Replace("+", "").Replace("-", "");
			if (text != "")
			{
				list.Add(text);
			}
		}
		Close();
		waSenderForm.ImportNumbers(list);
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
		this.pictureBox3 = new System.Windows.Forms.PictureBox();
		this.materialLabel5 = new System.Windows.Forms.Label();
		this.textBox3 = new System.Windows.Forms.TextBox();
		this.textBox2 = new System.Windows.Forms.TextBox();
		this.textBox1 = new System.Windows.Forms.TextBox();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialLabel4 = new System.Windows.Forms.Label();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialLabel3 = new System.Windows.Forms.Label();
		this.materialTextBox21 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.materialTextBox24 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.materialTextBox23 = new MaterialSkin.Controls.MaterialTextBox2();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialComboBox1 = new MaterialSkin.Controls.MaterialComboBox();
		this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.No = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Title = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.EmailId = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.MobileNumber = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.webBrowser1 = new Microsoft.Web.WebView2.WinForms.WebView2();
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.label1 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.linkLabel1 = new System.Windows.Forms.LinkLabel();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.tableLayoutPanel1.SuspendLayout();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		this.materialCard2.SuspendLayout();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.materialCard1.AutoScroll = true;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.pictureBox3);
		this.materialCard1.Controls.Add(this.materialLabel5);
		this.materialCard1.Controls.Add(this.textBox3);
		this.materialCard1.Controls.Add(this.textBox2);
		this.materialCard1.Controls.Add(this.textBox1);
		this.materialCard1.Controls.Add(this.pictureBox2);
		this.materialCard1.Controls.Add(this.materialLabel4);
		this.materialCard1.Controls.Add(this.pictureBox1);
		this.materialCard1.Controls.Add(this.materialLabel3);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Controls.Add(this.materialTextBox24);
		this.materialCard1.Controls.Add(this.materialLabel2);
		this.materialCard1.Controls.Add(this.materialTextBox23);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialComboBox1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 110);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(384, 704);
		this.materialCard1.TabIndex = 0;
		this.pictureBox3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.pictureBox3.Image = HelloWhats.Properties.Resources.icons8_help_24px2;
		this.pictureBox3.Location = new System.Drawing.Point(347, 375);
		this.pictureBox3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox3.Name = "pictureBox3";
		this.pictureBox3.Size = new System.Drawing.Size(36, 27);
		this.pictureBox3.TabIndex = 21;
		this.pictureBox3.TabStop = false;
		this.pictureBox3.MouseLeave += new System.EventHandler(pictureBox3_MouseLeave);
		this.pictureBox3.MouseHover += new System.EventHandler(pictureBox3_MouseHover);
		this.materialLabel5.AutoSize = true;
		this.materialLabel5.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel5.Location = new System.Drawing.Point(17, 378);
		this.materialLabel5.Name = "materialLabel5";
		this.materialLabel5.Size = new System.Drawing.Size(58, 19);
		this.materialLabel5.TabIndex = 20;
		this.materialLabel5.Text = "Email Id";
		this.textBox3.Font = new System.Drawing.Font("Microsoft Sans Serif", 10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.textBox3.Location = new System.Drawing.Point(13, 402);
		this.textBox3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.textBox3.Multiline = true;
		this.textBox3.Name = "textBox3";
		this.textBox3.Size = new System.Drawing.Size(351, 63);
		this.textBox3.TabIndex = 19;
		this.textBox2.Font = new System.Drawing.Font("Microsoft Sans Serif", 10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.textBox2.Location = new System.Drawing.Point(15, 145);
		this.textBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.textBox2.Multiline = true;
		this.textBox2.Name = "textBox2";
		this.textBox2.Size = new System.Drawing.Size(351, 63);
		this.textBox2.TabIndex = 18;
		this.textBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.textBox1.Location = new System.Drawing.Point(15, 39);
		this.textBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.textBox1.Multiline = true;
		this.textBox1.Name = "textBox1";
		this.textBox1.Size = new System.Drawing.Size(351, 63);
		this.textBox1.TabIndex = 17;
		this.pictureBox2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.pictureBox2.Image = HelloWhats.Properties.Resources.icons8_help_24px2;
		this.pictureBox2.Location = new System.Drawing.Point(347, 112);
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(36, 27);
		this.pictureBox2.TabIndex = 16;
		this.pictureBox2.TabStop = false;
		this.pictureBox2.MouseLeave += new System.EventHandler(pictureBox2_MouseLeave);
		this.pictureBox2.MouseHover += new System.EventHandler(pictureBox2_MouseHover);
		this.materialLabel4.AutoSize = true;
		this.materialLabel4.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel4.Location = new System.Drawing.Point(17, 121);
		this.materialLabel4.Name = "materialLabel4";
		this.materialLabel4.Size = new System.Drawing.Size(49, 19);
		this.materialLabel4.TabIndex = 15;
		this.materialLabel4.Text = "Mobile";
		this.pictureBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.pictureBox1.Image = HelloWhats.Properties.Resources.icons8_help_24px2;
		this.pictureBox1.Location = new System.Drawing.Point(349, 6);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(36, 27);
		this.pictureBox1.TabIndex = 14;
		this.pictureBox1.TabStop = false;
		this.pictureBox1.MouseLeave += new System.EventHandler(pictureBox1_MouseLeave);
		this.pictureBox1.MouseHover += new System.EventHandler(pictureBox1_MouseHover);
		this.materialLabel3.AutoSize = true;
		this.materialLabel3.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel3.Location = new System.Drawing.Point(17, 14);
		this.materialLabel3.Name = "materialLabel3";
		this.materialLabel3.Size = new System.Drawing.Size(72, 19);
		this.materialLabel3.TabIndex = 13;
		this.materialLabel3.Text = "KeyWords";
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.AnimateReadOnly = false;
		this.materialTextBox21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox21.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox21.Depth = 0;
		this.materialTextBox21.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox21.HideSelection = true;
		this.materialTextBox21.Hint = "Location (Optional)";
		this.materialTextBox21.LeadingIcon = null;
		this.materialTextBox21.Location = new System.Drawing.Point(13, 228);
		this.materialTextBox21.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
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
		this.materialTextBox21.Size = new System.Drawing.Size(351, 48);
		this.materialTextBox21.TabIndex = 12;
		this.materialTextBox21.TabStop = false;
		this.materialTextBox21.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.materialTextBox21.TrailingIcon = null;
		this.materialTextBox21.UseSystemPasswordChar = false;
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_close_window_24px;
		this.materialButton2.Location = new System.Drawing.Point(187, 615);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(179, 36);
		this.materialButton2.TabIndex = 11;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialTextBox24.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox24.AnimateReadOnly = false;
		this.materialTextBox24.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox24.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox24.Depth = 0;
		this.materialTextBox24.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox24.HideSelection = true;
		this.materialTextBox24.LeadingIcon = null;
		this.materialTextBox24.Location = new System.Drawing.Point(227, 526);
		this.materialTextBox24.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.materialTextBox24.MaxLength = 32767;
		this.materialTextBox24.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox24.Name = "materialTextBox24";
		this.materialTextBox24.PasswordChar = '\0';
		this.materialTextBox24.PrefixSuffixText = null;
		this.materialTextBox24.ReadOnly = false;
		this.materialTextBox24.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox24.SelectedText = "";
		this.materialTextBox24.SelectionLength = 0;
		this.materialTextBox24.SelectionStart = 0;
		this.materialTextBox24.ShortcutsEnabled = true;
		this.materialTextBox24.Size = new System.Drawing.Size(137, 48);
		this.materialTextBox24.TabIndex = 8;
		this.materialTextBox24.TabStop = false;
		this.materialTextBox24.Text = "14";
		this.materialTextBox24.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
		this.materialTextBox24.TrailingIcon = null;
		this.materialTextBox24.UseSystemPasswordChar = false;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.Location = new System.Drawing.Point(179, 540);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(15, 19);
		this.materialLabel2.TabIndex = 7;
		this.materialLabel2.Text = "to";
		this.materialTextBox23.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox23.AnimateReadOnly = false;
		this.materialTextBox23.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.materialTextBox23.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.materialTextBox23.Depth = 0;
		this.materialTextBox23.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialTextBox23.HideSelection = true;
		this.materialTextBox23.LeadingIcon = null;
		this.materialTextBox23.Location = new System.Drawing.Point(19, 526);
		this.materialTextBox23.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.materialTextBox23.MaxLength = 32767;
		this.materialTextBox23.MouseState = MaterialSkin.MouseState.OUT;
		this.materialTextBox23.Name = "materialTextBox23";
		this.materialTextBox23.PasswordChar = '\0';
		this.materialTextBox23.PrefixSuffixText = null;
		this.materialTextBox23.ReadOnly = false;
		this.materialTextBox23.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.materialTextBox23.SelectedText = "";
		this.materialTextBox23.SelectionLength = 0;
		this.materialTextBox23.SelectionStart = 0;
		this.materialTextBox23.ShortcutsEnabled = true;
		this.materialTextBox23.Size = new System.Drawing.Size(136, 48);
		this.materialTextBox23.TabIndex = 6;
		this.materialTextBox23.TabStop = false;
		this.materialTextBox23.Text = "7";
		this.materialTextBox23.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
		this.materialTextBox23.TrailingIcon = null;
		this.materialTextBox23.UseSystemPasswordChar = false;
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(17, 489);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(259, 19);
		this.materialLabel1.TabIndex = 5;
		this.materialLabel1.Text = "Delay (In Seconds - After Each Page)";
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_play_24px;
		this.materialButton1.Location = new System.Drawing.Point(15, 615);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(164, 36);
		this.materialButton1.TabIndex = 4;
		this.materialButton1.Text = "Start";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialComboBox1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialComboBox1.AutoResize = false;
		this.materialComboBox1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialComboBox1.Depth = 0;
		this.materialComboBox1.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
		this.materialComboBox1.DropDownHeight = 174;
		this.materialComboBox1.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
		this.materialComboBox1.DropDownWidth = 121;
		this.materialComboBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
		this.materialComboBox1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialComboBox1.FormattingEnabled = true;
		this.materialComboBox1.Hint = "Social Site";
		this.materialComboBox1.IntegralHeight = false;
		this.materialComboBox1.ItemHeight = 43;
		this.materialComboBox1.Location = new System.Drawing.Point(15, 302);
		this.materialComboBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.materialComboBox1.MaxDropDownItems = 4;
		this.materialComboBox1.MouseState = MaterialSkin.MouseState.OUT;
		this.materialComboBox1.Name = "materialComboBox1";
		this.materialComboBox1.Size = new System.Drawing.Size(349, 49);
		this.materialComboBox1.StartIndex = 0;
		this.materialComboBox1.TabIndex = 2;
		this.tableLayoutPanel1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.tableLayoutPanel1.ColumnCount = 1;
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50f));
		this.tableLayoutPanel1.Controls.Add(this.materialCard3, 0, 1);
		this.tableLayoutPanel1.Controls.Add(this.materialCard2, 0, 0);
		this.tableLayoutPanel1.Location = new System.Drawing.Point(419, 96);
		this.tableLayoutPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.tableLayoutPanel1.Name = "tableLayoutPanel1";
		this.tableLayoutPanel1.RowCount = 2;
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 45.61934f));
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 54.38066f));
		this.tableLayoutPanel1.Size = new System.Drawing.Size(847, 613);
		this.tableLayoutPanel1.TabIndex = 1;
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.dataGridView1);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(13, 293);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.Size = new System.Drawing.Size(821, 306);
		this.materialCard3.TabIndex = 1;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.No, this.Title, this.EmailId, this.MobileNumber);
		this.dataGridView1.Location = new System.Drawing.Point(13, 15);
		this.dataGridView1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.ReadOnly = true;
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(790, 274);
		this.dataGridView1.TabIndex = 0;
		this.No.HeaderText = "No";
		this.No.Name = "No";
		this.No.ReadOnly = true;
		this.Title.HeaderText = "Title";
		this.Title.Name = "Title";
		this.Title.ReadOnly = true;
		this.EmailId.HeaderText = "EmailId";
		this.EmailId.Name = "EmailId";
		this.EmailId.ReadOnly = true;
		this.MobileNumber.HeaderText = "MobileNumber";
		this.MobileNumber.Name = "MobileNumber";
		this.MobileNumber.ReadOnly = true;
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.BackColor = System.Drawing.SystemColors.ControlLightLight;
		this.progressBar1.Location = new System.Drawing.Point(0, 82);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1283, 16);
		this.progressBar1.TabIndex = 19;
		this.progressBar1.Visible = false;
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label1.AutoSize = true;
		this.label1.Location = new System.Drawing.Point(416, 746);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(48, 17);
		this.label1.TabIndex = 21;
		this.label1.Text = "Status";
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(527, 746);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(80, 17);
		this.label2.TabIndex = 22;
		this.label2.Text = "Not Started";
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton3.Location = new System.Drawing.Point(915, 738);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(351, 36);
		this.materialButton3.TabIndex = 23;
		this.materialButton3.Text = "Export";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.linkLabel1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.linkLabel1.AutoSize = true;
		this.linkLabel1.Location = new System.Drawing.Point(912, 792);
		this.linkLabel1.Name = "linkLabel1";
		this.linkLabel1.Size = new System.Drawing.Size(186, 17);
		this.linkLabel1.TabIndex = 24;
		this.linkLabel1.TabStop = true;
		this.linkLabel1.Text = "<< Import Number in Sender";
		this.linkLabel1.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(linkLabel1_LinkClicked);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1283, 903);
		base.Controls.Add(this.linkLabel1);
		base.Controls.Add(this.materialButton3);
		base.Controls.Add(this.label2);
		base.Controls.Add(this.label1);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.tableLayoutPanel1);
		base.Controls.Add(this.materialCard1);
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.Name = "SocialMediaExtractor";
		base.Padding = new System.Windows.Forms.Padding(3, 64, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "MainForm";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(SocialMediaExtractor_FormClosing);
		base.Load += new System.EventHandler(MainForm_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox3).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.tableLayoutPanel1.ResumeLayout(false);
		this.materialCard3.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		this.materialCard2.ResumeLayout(false);
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
