using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HtmlAgilityPack;
using MaterialSkin;
using MaterialSkin.Controls;
using OfficeOpenXml;
using RestSharp;
using HelloWhats.Alerts;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.UI;
using WASender;

namespace HelloWhats;

public class GroupFinder : MaterialForm
{
	private WaSenderForm waSenderForm;

	private static int group_no;

	private static int cntr;

	private static bool IsRunning;

	private string Searchturm = "";

	private static int attempts;

	private BackgroundWorker backgroundWorker1;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private GeneralSettingsModel generalSettingsModel;

	private IContainer components;

	private Panel materialCard1;

	private Label lblStep1Title;

	private Label label4;

	private Label lblKeyword;

	private TextBox materialTextBox21;

	private Button materialButton1;

	private Button materialButton2;

	private Panel materialCard2;

	private Label lblStep2Title;

	private Label label3;

	private DataGridView dataGridView1;

	private DataGridViewTextBoxColumn GroupName;

	private DataGridViewTextBoxColumn Link;

	private Label label1;

	private Label lblFoundCaption;

	private Panel materialCard3;

	private Label lblStep3Title;

	private Label lblStep3Note;

	private Button materialButton3;

	private Button materialButton4;

	private SaveFileDialog savesampleExceldialog;

	private ProgressBar progressBar1;

	public GroupFinder(WaSenderForm _waSenderForm)
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		waSenderForm = _waSenderForm;
		group_no = 0;
		cntr = 0;
		IsRunning = false;
		Searchturm = "";
		generalSettingsModel = Config.GetSettings();
	}

	private void GroupFinder_Load(object sender, EventArgs e)
	{
		initLanguages();
		attempts = 0;
		backgroundWorker1 = new BackgroundWorker();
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

	private void initLanguages()
	{
		Text = Strings.GroupFinder;
		materialButton1.Text = Strings.Search;
		materialButton2.Text = Strings.Stop;
		label3.Text = Strings.Thissoftwaredoesnothaveitsowngroupdatabase;
		label4.Text = Strings.ItisrecommendedtotrygenerickeywordsinEnglishsuchas;
		GroupName.HeaderText = Strings.GroupName;
		Link.HeaderText = Strings.Link;
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		startProgressBar();
		IsRunning = true;
		Searchturm = materialTextBox21.Text;
		backgroundWorker1.DoWork += backgroundWorker1_DoWork;
		backgroundWorker1.RunWorkerCompleted += backgroundWorker1_RunWorkerCompleted;
		try
		{
			backgroundWorker1.RunWorkerAsync();
		}
		catch (Exception)
		{
		}
	}

	private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
	{
		BackgroundWorker bw = sender as BackgroundWorker;
		e.Result = BackgroundProcessLogicMethod(bw);
		e.Cancel = true;
	}

	private async Task<int> BackgroundProcessLogicMethod(BackgroundWorker bw)
	{
		group_no = 0;
		while (IsRunning)
		{
			try
			{
				if (attempts == 0)
				{
					ServicePointManager.Expect100Continue = true;
					Searchturm = Searchturm.Replace(" ", "-");
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					RestClient restClient = new RestClient("https://groupsor.link/group/searchmore/" + Searchturm + "?group_no=" + group_no);
					restClient.Timeout = -1;
					RestRequest restRequest = new RestRequest(Method.POST);
					restRequest.AddHeader("Content-Type", "application/x-www-form-urlencoded");
					restRequest.AddHeader("Cookie", "groupda=odfdn40d8jp0vo68io532oo09iknrqo6");
					restRequest.AddParameter("group_no", group_no);
					IRestResponse restResponse = restClient.Execute(restRequest);
					string content = restResponse.Content;
					HtmlAgilityPack.HtmlDocument htmlDocument = new HtmlAgilityPack.HtmlDocument();
					htmlDocument.LoadHtml(content);
					HtmlNodeCollection htmlNodeCollection = htmlDocument.DocumentNode.SelectNodes("//a[contains(@class, 'joinbtn')]");
					if (htmlNodeCollection != null)
					{
						foreach (HtmlNode item in htmlNodeCollection.ToList())
						{
							try
							{
								string ttl = item.Attributes["title"].Value;
								ttl = ttl.Replace("Click here to join ", "").Replace(" Whatsapp group", "");
								string value = item.Attributes["href"].Value;
								string text = value.Split('/')[value.Split('/').Length - 1];
								string fullLink = "https://chat.whatsapp.com/invite/" + text;
								dataGridView1.Invoke((Action)delegate
								{
									DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
									dataGridViewRow.Cells[0].Value = ttl;
									dataGridViewRow.Cells[1].Value = fullLink;
									dataGridView1.Rows.Add(dataGridViewRow);
								});
								cntr++;
								label1.Invoke((Action)delegate
								{
									label1.Text = cntr.ToString();
								});
							}
							catch (Exception)
							{
							}
						}
						group_no++;
					}
					else
					{
						attempts++;
						group_no = 1;
					}
				}
				if (attempts == 1)
				{
					ServicePointManager.Expect100Continue = true;
					Searchturm = Searchturm.Replace(" ", "-");
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					RestClient restClient2 = new RestClient("https://groupsor.in/group/searchmore/" + Searchturm + "?group_no=" + group_no);
					restClient2.Timeout = -1;
					RestRequest restRequest2 = new RestRequest(Method.POST);
					restRequest2.AddHeader("Content-Type", "application/x-www-form-urlencoded");
					restRequest2.AddHeader("Cookie", "groupda=odfdn40d8jp0vo68io532oo09iknrqo6");
					restRequest2.AddParameter("group_no", group_no);
					IRestResponse restResponse2 = restClient2.Execute(restRequest2);
					string content2 = restResponse2.Content;
					HtmlAgilityPack.HtmlDocument htmlDocument2 = new HtmlAgilityPack.HtmlDocument();
					htmlDocument2.LoadHtml(content2);
					HtmlNodeCollection htmlNodeCollection2 = htmlDocument2.DocumentNode.SelectNodes("//a[contains(@class, 'joinbtn')]");
					if (htmlNodeCollection2 != null)
					{
						foreach (HtmlNode item2 in htmlNodeCollection2.ToList())
						{
							try
							{
								string ttl2 = item2.Attributes["title"].Value;
								ttl2 = ttl2.Replace("Click here to join ", "").Replace(" Whatsapp group", "");
								string value2 = item2.Attributes["href"].Value;
								string text2 = value2.Split('/')[value2.Split('/').Length - 1];
								string fullLink2 = "https://chat.whatsapp.com/invite/" + text2;
								dataGridView1.Invoke((Action)delegate
								{
									DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
									dataGridViewRow.Cells[0].Value = ttl2;
									dataGridViewRow.Cells[1].Value = fullLink2;
									dataGridView1.Rows.Add(dataGridViewRow);
								});
								cntr++;
								label1.Invoke((Action)delegate
								{
									label1.Text = cntr.ToString();
								});
							}
							catch (Exception)
							{
							}
						}
						group_no++;
					}
					else
					{
						attempts++;
						group_no = 1;
					}
				}
				if (attempts == 2 && IsRunning)
				{
					ServicePointManager.Expect100Continue = true;
					Searchturm = Searchturm.Replace(" ", "-");
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					RestClient restClient3 = new RestClient("https://linkdegrupo.com.br/page/" + group_no + "/?s=" + Searchturm);
					restClient3.Timeout = -1;
					RestRequest restRequest3 = new RestRequest(Method.POST);
					restRequest3.AddHeader("Content-Type", "application/x-www-form-urlencoded");
					restRequest3.AddHeader("Cookie", "groupda=odfdn40d8jp0vo68io532oo09iknrqo6");
					restRequest3.AddParameter("group_no", group_no);
					IRestResponse restResponse3 = restClient3.Execute(restRequest3);
					string content3 = restResponse3.Content;
					HtmlAgilityPack.HtmlDocument htmlDocument3 = new HtmlAgilityPack.HtmlDocument();
					htmlDocument3.LoadHtml(content3);
					HtmlNodeCollection htmlNodeCollection3 = htmlDocument3.DocumentNode.SelectNodes("//a[contains(@class, 'aneTemaQdb4dfc7_C3ae7d')]");
					if (htmlNodeCollection3 != null)
					{
						foreach (HtmlNode item3 in htmlNodeCollection3.ToList())
						{
							try
							{
								if (!IsRunning)
								{
									continue;
								}
								string value3 = item3.Attributes["href"].Value;
								WebClient webClient = new WebClient();
								string html = webClient.DownloadString(value3);
								HtmlAgilityPack.HtmlDocument htmlDocument4 = new HtmlAgilityPack.HtmlDocument();
								htmlDocument4.LoadHtml(html);
								HtmlNodeCollection htmlNodeCollection4 = htmlDocument4.DocumentNode.SelectNodes("//h1[contains(@class, 'aneTemaQdb4dfc7_21f5bc')]");
								HtmlNodeCollection htmlNodeCollection5 = htmlDocument4.DocumentNode.SelectNodes("//a[contains(@class, 'btn-success')]");
								if (htmlNodeCollection4 != null && htmlNodeCollection4.Count() > 0 && htmlNodeCollection5 != null && htmlNodeCollection5.Count() > 0)
								{
									string ttl3 = htmlNodeCollection4[0].InnerText;
									string fullLink3 = htmlNodeCollection5[0].Attributes["href"].Value;
									dataGridView1.Invoke((Action)delegate
									{
										DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
										dataGridViewRow.Cells[0].Value = ttl3;
										dataGridViewRow.Cells[1].Value = fullLink3;
										dataGridView1.Rows.Add(dataGridViewRow);
									});
									cntr++;
									label1.Invoke((Action)delegate
									{
										label1.Text = cntr.ToString();
									});
								}
							}
							catch (Exception)
							{
							}
						}
						group_no++;
					}
					else
					{
						attempts++;
						group_no = 1;
					}
				}
				if (attempts == 3 && IsRunning)
				{
					ServicePointManager.Expect100Continue = true;
					Searchturm = Searchturm.Replace(" ", "-");
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					RestClient restClient4 = new RestClient("https://centraldelinkswhats.com.br/page/" + group_no + "/?s=" + Searchturm);
					restClient4.Timeout = -1;
					RestRequest restRequest4 = new RestRequest(Method.POST);
					restRequest4.AddHeader("Content-Type", "application/x-www-form-urlencoded");
					restRequest4.AddHeader("Cookie", "groupda=odfdn40d8jp0vo68io532oo09iknrqo6");
					restRequest4.AddParameter("group_no", group_no);
					IRestResponse restResponse4 = restClient4.Execute(restRequest4);
					string content4 = restResponse4.Content;
					HtmlAgilityPack.HtmlDocument htmlDocument5 = new HtmlAgilityPack.HtmlDocument();
					htmlDocument5.LoadHtml(content4);
					HtmlNodeCollection htmlNodeCollection6 = htmlDocument5.DocumentNode.SelectNodes("//a[contains(@itemprop, 'URL')]");
					if (htmlNodeCollection6 != null)
					{
						foreach (HtmlNode item4 in htmlNodeCollection6.ToList())
						{
							try
							{
								if (!IsRunning)
								{
									continue;
								}
								string value4 = item4.Attributes["href"].Value;
								WebClient webClient2 = new WebClient();
								string html2 = webClient2.DownloadString(value4);
								HtmlAgilityPack.HtmlDocument htmlDocument6 = new HtmlAgilityPack.HtmlDocument();
								htmlDocument6.LoadHtml(html2);
								HtmlNodeCollection htmlNodeCollection7 = htmlDocument6.DocumentNode.SelectNodes("//h1[contains(@class, 'grupoTitulo')]");
								HtmlNodeCollection htmlNodeCollection8 = htmlDocument6.DocumentNode.SelectNodes("//a[contains(@class, 'btn-entrar')]");
								if (htmlNodeCollection7 != null && htmlNodeCollection7.Count() > 0 && htmlNodeCollection8 != null && htmlNodeCollection8.Count() > 0)
								{
									string ttl4 = htmlNodeCollection7[0].InnerText;
									string fullLink4 = htmlNodeCollection8[0].Attributes["href"].Value;
									dataGridView1.Invoke((Action)delegate
									{
										DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
										dataGridViewRow.Cells[0].Value = ttl4;
										dataGridViewRow.Cells[1].Value = fullLink4;
										dataGridView1.Rows.Add(dataGridViewRow);
									});
									cntr++;
									label1.Invoke((Action)delegate
									{
										label1.Text = cntr.ToString();
									});
								}
							}
							catch (Exception)
							{
							}
						}
						group_no++;
					}
					else
					{
						attempts++;
						group_no = 1;
					}
				}
				if (attempts == 4 && IsRunning)
				{
					ServicePointManager.Expect100Continue = true;
					Searchturm = Searchturm.Replace(" ", "-");
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					RestClient restClient5 = new RestClient("https://linkdegrupo.com/page/" + group_no + "/?s=" + Searchturm);
					restClient5.Timeout = -1;
					RestRequest restRequest5 = new RestRequest(Method.POST);
					restRequest5.AddHeader("Content-Type", "application/x-www-form-urlencoded");
					restRequest5.AddHeader("Cookie", "groupda=odfdn40d8jp0vo68io532oo09iknrqo6");
					restRequest5.AddParameter("group_no", group_no);
					IRestResponse restResponse5 = restClient5.Execute(restRequest5);
					string content5 = restResponse5.Content;
					HtmlAgilityPack.HtmlDocument htmlDocument7 = new HtmlAgilityPack.HtmlDocument();
					htmlDocument7.LoadHtml(content5);
					HtmlNodeCollection htmlNodeCollection9 = htmlDocument7.DocumentNode.SelectNodes("//a[contains(@class, 'aneTemaM37f5149_38d78a')]");
					if (htmlNodeCollection9 != null)
					{
						foreach (HtmlNode item5 in htmlNodeCollection9.ToList())
						{
							try
							{
								if (!IsRunning)
								{
									continue;
								}
								string value5 = item5.Attributes["href"].Value;
								WebClient webClient3 = new WebClient();
								string html3 = webClient3.DownloadString(value5);
								HtmlAgilityPack.HtmlDocument htmlDocument8 = new HtmlAgilityPack.HtmlDocument();
								htmlDocument8.LoadHtml(html3);
								HtmlNodeCollection htmlNodeCollection10 = htmlDocument8.DocumentNode.SelectNodes("//h1[contains(@class, 'aneTemaM37f5149_C8f9ec')]");
								HtmlNodeCollection htmlNodeCollection11 = htmlDocument8.DocumentNode.SelectNodes("//a[contains(@class, 'btn-success')]");
								if (htmlNodeCollection10 == null || htmlNodeCollection10.Count() <= 0 || htmlNodeCollection11 == null || htmlNodeCollection11.Count() <= 0)
								{
									continue;
								}
								string ttl5 = htmlNodeCollection10[0].InnerText;
								string fullLink5 = htmlNodeCollection11[0].Attributes["href"].Value;
								if (fullLink5.StartsWith("https://chat.whatsapp.com"))
								{
									dataGridView1.Invoke((Action)delegate
									{
										DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
										dataGridViewRow.Cells[0].Value = ttl5;
										dataGridViewRow.Cells[1].Value = fullLink5;
										dataGridView1.Rows.Add(dataGridViewRow);
									});
									cntr++;
									label1.Invoke((Action)delegate
									{
										label1.Text = cntr.ToString();
									});
								}
							}
							catch (Exception)
							{
							}
						}
						group_no++;
					}
					else
					{
						attempts++;
						group_no = 1;
					}
				}
				if (attempts != 5 || !IsRunning)
				{
					continue;
				}
				ServicePointManager.Expect100Continue = true;
				Searchturm = Searchturm.Replace(" ", "-");
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
				RestClient restClient6 = new RestClient("https://www.igrupos.com/buscar-ajax.php?categoria=" + Searchturm);
				restClient6.Timeout = -1;
				RestRequest restRequest6 = new RestRequest(Method.POST);
				restRequest6.AddHeader("Content-Type", "application/x-www-form-urlencoded");
				restRequest6.AddHeader("Cookie", "groupda=odfdn40d8jp0vo68io532oo09iknrqo6");
				restRequest6.AddParameter("group_no", group_no);
				IRestResponse restResponse6 = restClient6.Execute(restRequest6);
				string content6 = restResponse6.Content;
				HtmlAgilityPack.HtmlDocument htmlDocument9 = new HtmlAgilityPack.HtmlDocument();
				htmlDocument9.LoadHtml(content6);
				HtmlNodeCollection source = htmlDocument9.DocumentNode.SelectNodes("//a");
				List<HtmlNode> list = source.Where((HtmlNode x) => x.Attributes["href"].Value.Contains("grupo/")).ToList();
				if (list != null)
				{
					foreach (HtmlNode item6 in list.ToList())
					{
						string value6 = item6.Attributes["href"].Value;
						value6 = "https://www.igrupos.com/" + value6;
						try
						{
							if (!IsRunning)
							{
								continue;
							}
							string address = value6;
							WebClient webClient4 = new WebClient();
							string html4 = webClient4.DownloadString(address);
							HtmlAgilityPack.HtmlDocument htmlDocument10 = new HtmlAgilityPack.HtmlDocument();
							htmlDocument10.LoadHtml(html4);
							HtmlNodeCollection htmlNodeCollection12 = htmlDocument10.DocumentNode.SelectNodes("//h1");
							HtmlNodeCollection source2 = htmlDocument10.DocumentNode.SelectNodes("//div[contains(@class, 'apuntarse')]");
							_ = source2.FirstOrDefault().OuterHtml;
							string text3 = null;
							try
							{
								HtmlNodeCollection htmlNodeCollection13 = source2.FirstOrDefault().SelectNodes("//a");
								foreach (HtmlNode item7 in htmlNodeCollection13)
								{
									if (item7.Attributes["onclick"] != null)
									{
										string value7 = item7.Attributes["onclick"].Value;
										text3 = value7.Replace("window.open('", "").Replace("','_blank')", "");
									}
								}
							}
							catch (Exception)
							{
							}
							if (htmlNodeCollection12 == null || htmlNodeCollection12.Count() <= 0 || text3 == null)
							{
								continue;
							}
							string ttl6 = htmlNodeCollection12[0].InnerText;
							string fullLink6 = text3;
							if (fullLink6.StartsWith("https://chat.whatsapp.com"))
							{
								dataGridView1.Invoke((Action)delegate
								{
									DataGridViewRow dataGridViewRow = (DataGridViewRow)dataGridView1.Rows[0].Clone();
									dataGridViewRow.Cells[0].Value = ttl6;
									dataGridViewRow.Cells[1].Value = fullLink6;
									dataGridView1.Rows.Add(dataGridViewRow);
								});
								cntr++;
								label1.Invoke((Action)delegate
								{
									label1.Text = cntr.ToString();
								});
							}
						}
						catch (Exception)
						{
						}
					}
					group_no++;
				}
				else
				{
					attempts++;
					group_no = 1;
				}
			}
			catch (Exception)
			{
				IsRunning = false;
				bw.CancelAsync();
			}
		}
		return 1;
	}

	private void backgroundWorker1_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		stopProgressbar();
		IsRunning = false;
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		stopProgressbar();
		IsRunning = false;
	}

	private void materialButton3_Click(object sender, EventArgs e)
	{
		List<string> list = new List<string>();
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			try
			{
				list.Add(item.Cells[1].Value.ToString());
			}
			catch (Exception)
			{
			}
		}
		GroupsJoiner groupsJoiner = new GroupsJoiner(waSenderForm, list);
		Hide();
		groupsJoiner.ShowDialog();
	}

	private void GroupFinder_FormClosing(object sender, FormClosingEventArgs e)
	{
		waSenderForm.formReturn(success: true);
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		ExcelPackage excelPackage = new ExcelPackage();
		ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets.Add("Sheet1");
		excelWorksheet.Cells[1, 1].Value = Strings.GroupName;
		excelWorksheet.Cells[1, 2].Value = Strings.Link;
		int num = 2;
		List<NVModel> list = new List<NVModel>();
		foreach (DataGridViewRow item in (IEnumerable)dataGridView1.Rows)
		{
			try
			{
				list.Add(new NVModel
				{
					Name = item.Cells[0].Value.ToString(),
					Value = item.Cells[1].Value.ToString()
				});
			}
			catch (Exception)
			{
			}
		}
		foreach (NVModel item2 in list)
		{
			excelWorksheet.Cells[num, 1].Value = item2.Name;
			excelWorksheet.Cells[num, 2].Value = item2.Value;
			num++;
		}
		excelWorksheet.Column(1).AutoFit();
		excelWorksheet.Column(2).AutoFit();
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, materialTextBox21.Text + "_Group_Links" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		FileStream fileStream = File.Create(text2);
		fileStream.Close();
		File.WriteAllBytes(text2, excelPackage.GetAsByteArray());
		excelPackage.Dispose();
		savesampleExceldialog.FileName = Utils.sanitizeFileName(materialTextBox21.Text) + "_Group_Links.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GroupFinder));
		this.progressBar1 = new System.Windows.Forms.ProgressBar();
		this.materialCard1 = Theme.CreateCard(968, 92);
		this.lblStep1Title = new System.Windows.Forms.Label();
		this.label4 = new System.Windows.Forms.Label();
		this.lblKeyword = new System.Windows.Forms.Label();
		this.materialTextBox21 = new System.Windows.Forms.TextBox();
		this.materialButton1 = new System.Windows.Forms.Button();
		this.materialButton2 = new System.Windows.Forms.Button();
		this.materialCard2 = Theme.CreateCard(968, 248);
		this.lblStep2Title = new System.Windows.Forms.Label();
		this.label3 = new System.Windows.Forms.Label();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.GroupName = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Link = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.label1 = new System.Windows.Forms.Label();
		this.lblFoundCaption = new System.Windows.Forms.Label();
		this.materialCard3 = Theme.CreateCard(968, 92);
		this.lblStep3Title = new System.Windows.Forms.Label();
		this.lblStep3Note = new System.Windows.Forms.Label();
		this.materialButton3 = new System.Windows.Forms.Button();
		this.materialButton4 = new System.Windows.Forms.Button();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.progressBar1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.progressBar1.Location = new System.Drawing.Point(0, 0);
		this.progressBar1.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
		this.progressBar1.Name = "progressBar1";
		this.progressBar1.Size = new System.Drawing.Size(1000, 6);
		this.progressBar1.TabIndex = 6;
		this.progressBar1.Visible = false;
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.Controls.Add(this.lblStep1Title);
		this.materialCard1.Controls.Add(this.label4);
		this.materialCard1.Controls.Add(this.lblKeyword);
		this.materialCard1.Controls.Add(this.materialTextBox21);
		this.materialCard1.Controls.Add(this.materialButton1);
		this.materialCard1.Controls.Add(this.materialButton2);
		this.materialCard1.Location = new System.Drawing.Point(16, 16);
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.TabIndex = 0;
		this.lblStep1Title.AutoSize = false;
		this.lblStep1Title.AutoEllipsis = true;
		this.lblStep1Title.Font = ToolStyle.TitleFont;
		this.lblStep1Title.ForeColor = ToolStyle.Navy;
		this.lblStep1Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep1Title.Name = "lblStep1Title";
		this.lblStep1Title.Size = new System.Drawing.Size(147, 22);
		this.lblStep1Title.TabIndex = 7;
		this.lblStep1Title.Text = "1  Search keyword";
		this.lblStep1Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.label4.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.label4.AutoSize = false;
		this.label4.Font = ToolStyle.BodyFont;
		this.label4.ForeColor = ToolStyle.Muted;
		this.label4.Location = new System.Drawing.Point(163, 12);
		this.label4.Name = "label4";
		this.label4.Size = new System.Drawing.Size(789, 22);
		this.label4.TabIndex = 9;
		this.label4.Text = "It is recommended to try generic keywords in English, such as 'Digital Marketing'";
		this.label4.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblKeyword.AutoSize = false;
		this.lblKeyword.Font = ToolStyle.BodyFont;
		this.lblKeyword.ForeColor = ToolStyle.Muted;
		this.lblKeyword.Location = new System.Drawing.Point(16, 44);
		this.lblKeyword.Name = "lblKeyword";
		this.lblKeyword.Size = new System.Drawing.Size(64, 36);
		this.lblKeyword.TabIndex = 10;
		this.lblKeyword.Text = "Keyword";
		this.lblKeyword.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialTextBox21.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTextBox21.Font = ToolStyle.BodyFont;
		this.materialTextBox21.Location = new System.Drawing.Point(84, 50);
		this.materialTextBox21.Name = "materialTextBox21";
		this.materialTextBox21.Size = new System.Drawing.Size(620, 24);
		this.materialTextBox21.TabIndex = 0;
		this.materialButton1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton1.Location = new System.Drawing.Point(716, 44);
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.Size = new System.Drawing.Size(120, 36);
		this.materialButton1.TabIndex = 1;
		this.materialButton1.Text = "Search";
		this.materialButton1.UseVisualStyleBackColor = false;
		Theme.StylePrimary(this.materialButton1);
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialButton2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.Location = new System.Drawing.Point(844, 44);
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.Size = new System.Drawing.Size(108, 36);
		this.materialButton2.TabIndex = 2;
		this.materialButton2.Text = "Stop";
		this.materialButton2.UseVisualStyleBackColor = false;
		Theme.StyleDanger(this.materialButton2);
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.Controls.Add(this.lblStep2Title);
		this.materialCard2.Controls.Add(this.label3);
		this.materialCard2.Controls.Add(this.dataGridView1);
		this.materialCard2.Controls.Add(this.label1);
		this.materialCard2.Controls.Add(this.lblFoundCaption);
		this.materialCard2.Location = new System.Drawing.Point(16, 124);
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.TabIndex = 1;
		this.lblStep2Title.AutoSize = false;
		this.lblStep2Title.AutoEllipsis = true;
		this.lblStep2Title.Font = ToolStyle.TitleFont;
		this.lblStep2Title.ForeColor = ToolStyle.Navy;
		this.lblStep2Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep2Title.Name = "lblStep2Title";
		this.lblStep2Title.Size = new System.Drawing.Size(88, 22);
		this.lblStep2Title.TabIndex = 11;
		this.lblStep2Title.Text = "2  Results";
		this.lblStep2Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.label3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.label3.AutoSize = false;
		this.label3.Font = ToolStyle.BodyFont;
		this.label3.ForeColor = ToolStyle.Muted;
		this.label3.Location = new System.Drawing.Point(104, 12);
		this.label3.Name = "label3";
		this.label3.Size = new System.Drawing.Size(848, 22);
		this.label3.TabIndex = 8;
		this.label3.Text = "This software does not have its own group database; it collects data from various search engine websites";
		this.label3.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
		this.dataGridView1.Columns.AddRange(this.GroupName, this.Link);
		this.dataGridView1.Location = new System.Drawing.Point(16, 44);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.ReadOnly = true;
		this.dataGridView1.Size = new System.Drawing.Size(936, 162);
		this.dataGridView1.TabIndex = 3;
		ToolStyle.StyleGrid(this.dataGridView1);
		this.GroupName.FillWeight = 35F;
		this.GroupName.HeaderText = "Group name";
		this.GroupName.Name = "GroupName";
		this.GroupName.ReadOnly = true;
		this.Link.FillWeight = 65F;
		this.Link.HeaderText = "Link";
		this.Link.Name = "Link";
		this.Link.ReadOnly = true;
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.label1.AutoSize = false;
		this.label1.Font = ToolStyle.BoldFont;
		this.label1.ForeColor = Theme.Ink;
		this.label1.Location = new System.Drawing.Point(16, 214);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(40, 22);
		this.label1.TabIndex = 4;
		this.label1.Text = "0";
		this.label1.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
		this.lblFoundCaption.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
		this.lblFoundCaption.AutoSize = false;
		this.lblFoundCaption.Font = ToolStyle.BodyFont;
		this.lblFoundCaption.ForeColor = ToolStyle.Muted;
		this.lblFoundCaption.Location = new System.Drawing.Point(60, 214);
		this.lblFoundCaption.Name = "lblFoundCaption";
		this.lblFoundCaption.Size = new System.Drawing.Size(160, 22);
		this.lblFoundCaption.TabIndex = 12;
		this.lblFoundCaption.Text = "groups found";
		this.lblFoundCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.Controls.Add(this.lblStep3Title);
		this.materialCard3.Controls.Add(this.lblStep3Note);
		this.materialCard3.Controls.Add(this.materialButton4);
		this.materialCard3.Controls.Add(this.materialButton3);
		this.materialCard3.Location = new System.Drawing.Point(16, 388);
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.TabIndex = 2;
		this.lblStep3Title.AutoSize = false;
		this.lblStep3Title.AutoEllipsis = true;
		this.lblStep3Title.Font = ToolStyle.TitleFont;
		this.lblStep3Title.ForeColor = ToolStyle.Navy;
		this.lblStep3Title.Location = new System.Drawing.Point(16, 12);
		this.lblStep3Title.Name = "lblStep3Title";
		this.lblStep3Title.Size = new System.Drawing.Size(118, 22);
		this.lblStep3Title.TabIndex = 13;
		this.lblStep3Title.Text = "3  Save or join";
		this.lblStep3Title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.lblStep3Note.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.lblStep3Note.AutoEllipsis = true;
		this.lblStep3Note.AutoSize = false;
		this.lblStep3Note.Font = ToolStyle.BodyFont;
		this.lblStep3Note.ForeColor = ToolStyle.Muted;
		this.lblStep3Note.Location = new System.Drawing.Point(134, 12);
		this.lblStep3Note.Name = "lblStep3Note";
		this.lblStep3Note.Size = new System.Drawing.Size(818, 22);
		this.lblStep3Note.TabIndex = 14;
		this.lblStep3Note.Text = "Save the list to an Excel file, or send it to Groups Joiner to join the groups.";
		this.lblStep3Note.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton4.Location = new System.Drawing.Point(16, 44);
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.Size = new System.Drawing.Size(150, 36);
		this.materialButton4.TabIndex = 4;
		this.materialButton4.Text = "Save to Excel";
		this.materialButton4.UseVisualStyleBackColor = false;
		Theme.StyleSecondary(this.materialButton4);
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.materialButton3.Location = new System.Drawing.Point(178, 44);
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.Size = new System.Drawing.Size(190, 36);
		this.materialButton3.TabIndex = 5;
		this.materialButton3.Text = "Send to Groups Joiner";
		this.materialButton3.UseVisualStyleBackColor = false;
		Theme.StyleSecondary(this.materialButton3);
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
		base.ClientSize = new System.Drawing.Size(1000, 560);
		base.MinimumSize = new System.Drawing.Size(960, 560);
		base.Controls.Add(this.progressBar1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard1);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.Name = "GroupFinder";
		base.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GroupFinder";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GroupFinder_FormClosing);
		base.Load += new System.EventHandler(GroupFinder_Load);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
