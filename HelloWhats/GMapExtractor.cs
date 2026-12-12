using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using OfficeOpenXml;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using HelloWhats.Alerts;
using HelloWhats.Model;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using WASender.enums;
using WASender;

namespace HelloWhats;

public class GMapExtractor : MaterialForm
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	private IWebDriver driver;

	private BackgroundWorker worker;

	private CampaignStatusEnum campaignStatusEnum;

	private WaSenderForm waSenderForm;

	private Logger logger;

	private List<GMapModel> gMapModelList;

	public bool grabEmailId;

	private List<GMapGlobal> inputs;

	private GeneralSettingsModel generalSettingsModel;

	private BackgroundWorker backgroundWorker_productChecker;

	private Progressbar pgbar;

	private bool isStop;

	private System.Windows.Forms.Timer timerRunner;

	private IContainer components;

	private MaterialCard materialCard3;

	private Label materialLabel1;

	private MaterialButton materialButton1;

	private PictureBox pictureBox2;

	private MaterialCard materialCard2;

	private Label lblInitStatus;

	private Label label5;

	private PictureBox pictureBox1;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private SaveFileDialog savesampleExceldialog;

	private MaterialCard materialCard1;

	private DataGridView dataGridView1;

	private Label lblRunStatus;

	private Label label7;

	private MaterialButton materialButton2;

	private MaterialButton materialButton3;

	private MaterialButton materialButton4;

	private Label label1;

	private Label label2;

	private MaterialCheckbox materialCheckbox1;

	private MaterialCheckbox materialCheckbox2;

	private DataGridViewTextBoxColumn Org_Name;

	private DataGridViewTextBoxColumn mobilenumber;

	private DataGridViewTextBoxColumn reviewCount;

	private DataGridViewTextBoxColumn Rating;

	private DataGridViewTextBoxColumn category;

	private DataGridViewTextBoxColumn address;

	private DataGridViewTextBoxColumn website;

	private DataGridViewTextBoxColumn Column1;

	private DataGridViewTextBoxColumn PlusCode;

	private DataGridViewTextBoxColumn clossinghour;

	private DataGridViewTextBoxColumn latitude;

	private DataGridViewTextBoxColumn longitude;

	private DataGridViewTextBoxColumn Instagramprofile;

	private DataGridViewTextBoxColumn facebookprofile;

	private DataGridViewTextBoxColumn linkedinprofile;

	private DataGridViewTextBoxColumn twitterprofile;

	private DataGridViewTextBoxColumn ImagesFolder;

	private MaterialButton materialButton5;

	private LinkLabel linkLabel1;

	public GMapExtractor(WaSenderForm _WASender)
	{
		waSenderForm = _WASender;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		generalSettingsModel = Config.GetSettings();
	}

	private void GMapExtractor_Load(object sender, EventArgs e)
	{
		initLanguage();
		logger = new Logger("ContactGrabber");
		init();
		gMapModelList = new List<GMapModel>();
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

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		logger.WriteLog("ChangeInitStatus = " + _initStatus);
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
	}

	private void init()
	{
		ChangeInitStatus(InitStatusEnum.NotInitialised);
		ChangeCampStatus(CampaignStatusEnum.NotStarted);
	}

	private void ChangeCampStatus(CampaignStatusEnum _campaignStatus)
	{
		AutomationCommon.ChangeCampStatus(_campaignStatus, lblRunStatus);
	}

	private void initLanguage()
	{
		Text = Strings.GoogleMapDataEExtractor;
		materialLabel2.Text = Strings.Clickbellowbuttontoopenbrowser;
		label5.Text = Strings.Status;
		materialLabel1.Text = Strings.Usethatwindowtosearchforbusinessesandwhensearchresultsareshown;
		materialButton1.Text = Strings.StartGrabbing;
		btnInitWA.Text = Strings.Start;
		materialButton2.Text = Strings.Stop;
		materialButton3.Text = Strings.Export;
		materialButton4.Text = Strings.ImportInWaSender;
		label2.Text = Strings.Count;
		dataGridView1.Columns[0].HeaderText = Strings.Name;
		dataGridView1.Columns[1].HeaderText = Strings.MobileNumber;
		dataGridView1.Columns[2].HeaderText = Strings.ReviewCount;
		dataGridView1.Columns[3].HeaderText = Strings.RatingCount;
		dataGridView1.Columns[4].HeaderText = Strings.Catagory;
		dataGridView1.Columns[5].HeaderText = Strings.Address;
		dataGridView1.Columns[6].HeaderText = Strings.Website;
		dataGridView1.Columns[7].HeaderText = Strings.EmailId;
		dataGridView1.Columns[9].HeaderText = Strings.PlusCode;
		dataGridView1.Columns[9].HeaderText = Strings.clossinghour;
		dataGridView1.Columns[10].HeaderText = Strings.latitude;
		dataGridView1.Columns[11].HeaderText = Strings.longitude;
		dataGridView1.Columns[12].HeaderText = Strings.instagramprofile;
		dataGridView1.Columns[13].HeaderText = Strings.facebookprofile;
		dataGridView1.Columns[14].HeaderText = Strings.linkedinprofile;
		dataGridView1.Columns[15].HeaderText = Strings.twitterprofile;
		dataGridView1.Columns[16].HeaderText = Strings.ImagesFolder;
		materialCheckbox1.Text = Strings.GrabEmailId;
		materialCheckbox2.Text = Strings.GrabImages;
		materialButton5.Text = Strings.ExportNumbersOnly;
		linkLabel1.Text = Strings.ImportAllwebsitesinWebsiteEmailMobileExtractor;
		label7.Text = Strings.Status;
	}

	public void InputReturnList(List<GMapGlobal> _inputs)
	{
		inputs = _inputs;
		InputReturn(inputs[0].searchQuery);
	}

	public void InputReturn(string searchTurm)
	{
		logger.WriteLog("btnInitWA_Click");
		ChangeInitStatus(InitStatusEnum.Initialising);
		grabEmailId = materialCheckbox1.Checked;
		try
		{
			ChromeDriverService chromeDriverService = ChromeDriverService.CreateDefaultService(ChromeDriverProvisioner.EnsureDriverFolder());
			chromeDriverService.HideCommandPromptWindow = true;
			driver = new ChromeDriver(chromeDriverService, Config.GetChromeOptionsGMAP());
			try
			{
				driver.Url = "https://www.google.com/search?q=" + searchTurm + "&tbm=lcl&hl=en";
			}
			catch (Exception)
			{
			}
			ChangeInitStatus(InitStatusEnum.Initialised);
		}
		catch (Exception ex2)
		{
			ChangeInitStatus(InitStatusEnum.Unable);
			logger.WriteLog(ex2.Message);
			logger.WriteLog(ex2.StackTrace);
			if (ex2.Message.Contains("session not created"))
			{
				Utils.showError("Chrome and ChromeDriver versions do not match. Update the browser driver from Settings and try again.");
			}
			else if (ex2.Message.Contains("invalid argument: user data directory is already in use"))
			{
				_Config.KillChromeDriverProcess();
				Utils.showError("Close all previous Chrome sessions, then try again.");
			}
			else if (ex2.Message.Contains("The specified executable is not a valid application for this OS platform"))
			{
				Utils.showError(Strings.ChromeDriversarenotDownloadedProperly);
			}
			else
			{
				Utils.showError(Strings.IsRTL() ? "تعذر بدء المتصفح. يرجى المحاولة مرة أخرى." : "The browser could not start. Please try again.");
			}
		}
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		InputDialog inputDialog = new InputDialog(this);
		inputDialog.ShowDialog();
	}

	private bool ispopupopen()
	{
		try
		{
			return driver.FindElement(By.CssSelector(XPathStore.GMap_PopUpOP)).Displayed;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void initBackgroundWorker()
	{
		worker = new BackgroundWorker();
		worker.WorkerReportsProgress = true;
		worker.WorkerSupportsCancellation = true;
		worker.DoWork += worker_DoWork;
		worker.RunWorkerCompleted += worker_RunWorkerCompleted;
		initTimer();
	}

	private string GetAttributeMulti(By by, string attr)
	{
		if (AutomationCommon.IsElementPresent(by, driver))
		{
			ReadOnlyCollection<IWebElement> readOnlyCollection = driver.FindElements(by);
			string result = "";
			{
				foreach (IWebElement item in readOnlyCollection)
				{
					string attribute = item.GetAttribute(attr);
					if (attribute != null && attribute != null && !attribute.Contains("google"))
					{
						result = attribute;
					}
				}
				return result;
			}
		}
		return "";
	}

	private string GetAttribute(By by, string attr)
	{
		if (AutomationCommon.IsElementPresent(by, driver))
		{
			IWebElement webElement = driver.FindElement(by);
			return webElement.GetAttribute(attr);
		}
		return "";
	}

	private string GetString(By by)
	{
		if (AutomationCommon.IsElementPresent(by, driver))
		{
			IWebElement webElement = driver.FindElement(by);
			return webElement.Text;
		}
		return "";
	}

	private void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		IJavaScriptExecutor javaScriptExecutor = (IJavaScriptExecutor)driver;
		javaScriptExecutor.ExecuteScript("function getElementByXpath(path) { return document.evaluate(path, document, null, XPathResult.FIRST_ORDERED_NODE_TYPE, null).singleNodeValue; }");
		while (!isStop)
		{
			try
			{
				ArrayList arrayList = new ArrayList();
				ArrayList arrayList2 = new ArrayList();
				ReadOnlyCollection<IWebElement> readOnlyCollection = driver.FindElements(By.XPath(XPathStore.GMap_Result));
				ReadOnlyCollection<IWebElement> readOnlyCollection2 = driver.FindElements(By.CssSelector("div.rllt__mi"));
				try
				{
					for (int i = 0; i < readOnlyCollection2.Count; i++)
					{
						try
						{
							string attribute = readOnlyCollection2[i].GetAttribute("data-lat");
							string attribute2 = readOnlyCollection2[i].GetAttribute("data-lng");
							arrayList2.Add(attribute);
							arrayList.Add(attribute2);
						}
						catch (Exception)
						{
						}
					}
				}
				catch (Exception)
				{
				}
				int num = 0;
				bool flag = false;
				GMapModel gMapModel;
				foreach (IWebElement item in readOnlyCollection)
				{
					if (isStop)
					{
						break;
					}
					if (!isStop)
					{
						ReadOnlyCollection<IWebElement> readOnlyCollection3 = item.FindElements(By.ClassName("OSrXXb"));
						bool flag2 = false;
						foreach (IWebElement item2 in readOnlyCollection3)
						{
							string stringtitle = item2.Text;
							int num2 = gMapModelList.Where((GMapModel x) => x.Name == stringtitle).Count();
							if (num2 > 0)
							{
								flag2 = true;
							}
						}
						if (flag2)
						{
							continue;
						}
						gMapModel = new GMapModel();
						try
						{
							logger.WriteLog("item Click");
							try
							{
								Actions actions = new Actions(driver);
								IWebElement toElement = item.FindElement(By.CssSelector("a.rllt__link"));
								actions.MoveToElement(toElement).Click().Perform();
							}
							catch (Exception)
							{
								try
								{
									try
									{
										Actions actions2 = new Actions(driver);
										IWebElement toElement2 = item.FindElement(By.CssSelector("div.QU77pf"));
										actions2.MoveToElement(toElement2).Click().Perform();
									}
									catch (Exception)
									{
									}
									Actions actions3 = new Actions(driver);
									IWebElement toElement3 = item.FindElement(By.CssSelector("div.uMdZh"));
									actions3.MoveToElement(toElement3).Click().Perform();
									Thread.Sleep(1000);
									item.Click();
									goto end_IL_01cb;
								}
								catch (Exception)
								{
									flag = true;
								}
								goto end_IL_0183;
								end_IL_01cb:;
							}
							Thread.Sleep(3000);
							int num3 = 0;
							while (driver.FindElements(By.CssSelector("div.rllt__local-item-selected")).Count <= 0)
							{
								if (num3 >= 4)
								{
									flag = true;
									break;
								}
								try
								{
									num3++;
									item.Click();
								}
								catch (Exception)
								{
								}
								Thread.Sleep(3000);
							}
							if (arrayList2.Count > num)
							{
								gMapModel.latitude = (string)arrayList2[num];
								gMapModel.longitude = (string)arrayList[num];
							}
							if (!ispopupopen())
							{
								Thread.Sleep(3000);
								if (!ispopupopen())
								{
									continue;
								}
							}
							ReadOnlyCollection<IWebElement> readOnlyCollection4 = driver.FindElements(By.CssSelector("div.xpdopen"));
							if (readOnlyCollection4.Count > 0)
							{
								if (AutomationCommon.IsElementPresent(By.XPath(XPathStore.GMap_Heading), driver))
								{
									logger.WriteLog("Heading is present");
								}
								else
								{
									logger.WriteLog("Heading is not present");
								}
								By obj = By.XPath(XPathStore.GMap_Heading);
								By obj2 = By.XPath(XPathStore.GMap_MobileNumber);
								By obj3 = By.XPath(XPathStore.GMap_Address);
								By obj4 = By.XPath("//a[contains(@class,'mI8Pwc')] | //a[contains(@class,'n1obkb')]");
								By obj5 = By.XPath(XPathStore.GMap_PlusCode);
								By obj6 = By.XPath(XPathStore.GMap_Rating);
								By obj7 = By.XPath(XPathStore.GMap_RatingSecond);
								By obj8 = By.XPath(XPathStore.GMap_Header);
								By obj9 = By.XPath(XPathStore.GMap_ReviewCount);
								By obj10 = By.XPath(XPathStore.GMap_ReviewCountSecond);
								By obj11 = By.XPath(XPathStore.GMap_Catagory);
								By obj12 = By.XPath(XPathStore.GMap_ClosingHours);
								try
								{
									if (materialCheckbox2.Checked)
									{
										string tempFolderPath = Config.GetTempFolderPath();
										string text = tempFolderPath + "\\" + Guid.NewGuid().ToString();
										Directory.CreateDirectory(text);
										By obj13 = By.XPath("//div[contains(@class,'jls5X')] | //div[contains(@class,'Rbx14')]");
										if (AutomationCommon.IsElementPresent(obj13, driver))
										{
											IWebElement webElement = item.FindElement(obj13);
											webElement.Click();
											By obj14 = By.XPath("//img[contains(@class,'m7eMIc')] ");
											AutomationCommon.WaitUntilElementVisible(driver, obj14, 5);
											ReadOnlyCollection<IWebElement> readOnlyCollection5 = driver.FindElements(obj14);
											int num4 = 1;
											foreach (IWebElement item3 in readOnlyCollection5)
											{
												try
												{
													string attribute3 = item3.GetAttribute("src");
													string[] array = attribute3.Split('=');
													string uriString = array[0] + "=s680-w680-h510";
													using WebClient webClient = new WebClient();
													webClient.DownloadFile(new Uri(uriString), text + "\\" + num4 + ".png");
													num4++;
												}
												catch (Exception)
												{
													try
													{
														string attribute4 = item3.GetAttribute("src");
														string[] array2 = attribute4.Split(new string[1] { "&w=" }, StringSplitOptions.None);
														string uriString2 = array2[0] + "&w=512&h=512";
														using WebClient webClient2 = new WebClient();
														webClient2.DownloadFile(new Uri(uriString2), text + "\\" + num4 + ".png");
														num4++;
													}
													catch (Exception)
													{
													}
												}
											}
											Actions actions4 = new Actions(driver);
											actions4.SendKeys(OpenQA.Selenium.Keys.Escape);
											By obj15 = By.XPath("//div[contains(@class,'hCEX6e')]");
											if (AutomationCommon.IsElementPresent(obj15, driver))
											{
												IWebElement webElement2 = driver.FindElement(obj15);
												By obj16 = By.XPath("//span[contains(@class,'jA3abb')]");
												IWebElement webElement3 = webElement2.FindElement(obj16);
												webElement3.Click();
											}
											gMapModel.imagesFolder = text;
										}
									}
								}
								catch (Exception)
								{
								}
								AutomationCommon.WaitUntilElementVisible(driver, obj, 5);
								gMapModel.Name = GetString(obj);
								string text2 = GetString(obj2);
								if (text2.StartsWith("0"))
								{
									text2 = text2.Substring(1);
								}
								text2 = text2.Replace(" ", "");
								text2 = text2.Replace("(", "");
								text2 = text2.Replace(")", "");
								text2 = text2.Replace("+", "");
								text2 = text2.Replace("-", "");
								gMapModel.mobilenumber = text2;
								gMapModel.address = GetString(obj3);
								gMapModel.website = GetAttributeMulti(obj4, "href");
								gMapModel.PlusCode = GetString(obj5);
								gMapModel.rating = GetString(obj6);
								if (gMapModel.rating == "")
								{
									gMapModel.rating = GetString(obj7);
								}
								gMapModel.reviewCount = GetString(obj9);
								gMapModel.reviewCount = GetString(obj9);
								if (gMapModel.reviewCount == "")
								{
									gMapModel.reviewCount = GetString(obj10);
								}
								gMapModel.category = GetString(obj11);
								try
								{
									if (readOnlyCollection4[0].FindElements(By.CssSelector("span.BTP3Ac")).Count > 0)
									{
										readOnlyCollection4[0].FindElement(By.CssSelector("span.BTP3Ac")).Click();
										string text3 = readOnlyCollection4[0].FindElement(By.XPath("//table[contains(@class,'WgFkxc')]")).Text;
										gMapModel.closingHour = text3.Replace("\r\n", " ");
									}
								}
								catch (Exception)
								{
								}
								if (gMapModel.website != "" && gMapModel.website != null && grabEmailId)
								{
									try
									{
										gMapModel.email = EmailExtractor.GetEmail(gMapModel.website, new string[8] { "contact", "contactus", "contacty", "kontakt", "conta", "contacts", "cont", "contact_us" });
									}
									catch (Exception)
									{
									}
								}
								try
								{
									ReadOnlyCollection<IWebElement> readOnlyCollection6 = driver.FindElements(By.CssSelector("g-link"));
									if (readOnlyCollection6.Count > 0)
									{
										for (int num5 = 0; num5 < readOnlyCollection6.Count; num5++)
										{
											string text4 = readOnlyCollection6[num5].Text;
											if (text4.Equals("Instagram"))
											{
												gMapModel.instagramprofile = readOnlyCollection6[num5].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
											if (text4.Equals("Facebook"))
											{
												gMapModel.facebookprofile = readOnlyCollection6[num5].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
											if (text4.Equals("LinkedIn"))
											{
												gMapModel.linkedinprofile = readOnlyCollection6[num5].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
											if (text4.Equals("Twitter"))
											{
												gMapModel.twitterprofile = readOnlyCollection6[num5].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
										}
									}
								}
								catch (Exception)
								{
								}
								gMapModel.Logged = false;
								if (gMapModelList.Where((GMapModel x) => x.Name == gMapModel.Name && x.mobilenumber == gMapModel.mobilenumber).Count() == 0)
								{
									gMapModelList.Add(gMapModel);
								}
								else
								{
									logger.WriteLog("Same Name Exist");
								}
							}
							goto IL_0aa3;
							end_IL_0183:;
						}
						catch (Exception ex13)
						{
							string text5 = "";
							logger.WriteLog("ex= " + ex13.Message);
							num--;
							goto IL_0aa3;
						}
						break;
					}
					goto IL_0aa3;
					IL_0aa3:
					num++;
				}
				try
				{
					if (!flag)
					{
						logger.WriteLog("checking Next button ");
						if (driver.FindElements(By.CssSelector("a#pnnext")).Count <= 0)
						{
							string text6 = "";
							e.Cancel = true;
							worker.CancelAsync();
							break;
						}
						string text7 = driver.Url.ToString();
						driver.FindElement(By.CssSelector("a#pnnext")).Click();
						Thread.Sleep(3000);
						while (driver.Url.ToString() == text7)
						{
							Thread.Sleep(3000);
							Application.DoEvents();
						}
					}
					else
					{
						flag = false;
						readOnlyCollection = driver.FindElements(By.XPath(XPathStore.GMap_Result));
						readOnlyCollection2 = driver.FindElements(By.CssSelector("div.rllt__mi"));
						Thread.Sleep(3000);
					}
				}
				catch (Exception ex14)
				{
					logger.WriteLog("ex= " + ex14.Message);
				}
			}
			catch (Exception ex15)
			{
				string text8 = "";
				logger.WriteLog("ex= " + ex15.Message);
			}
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
			int num = 1;
			label1.Text = gMapModelList.Count().ToString();
			foreach (GMapModel gMapModel in gMapModelList)
			{
				if (!gMapModel.Logged)
				{
					int index = dataGridView1.Rows.Count - 1;
					dataGridView1.Rows.Add();
					dataGridView1.Rows[index].Cells[0].Value = gMapModel.Name;
					dataGridView1.Rows[index].Cells[1].Value = gMapModel.mobilenumber;
					dataGridView1.Rows[index].Cells[2].Value = gMapModel.reviewCount;
					dataGridView1.Rows[index].Cells[3].Value = gMapModel.rating;
					dataGridView1.Rows[index].Cells[4].Value = gMapModel.category;
					dataGridView1.Rows[index].Cells[5].Value = gMapModel.address;
					dataGridView1.Rows[index].Cells[6].Value = gMapModel.website;
					dataGridView1.Rows[index].Cells[7].Value = gMapModel.email;
					dataGridView1.Rows[index].Cells[8].Value = gMapModel.PlusCode;
					dataGridView1.Rows[index].Cells[9].Value = gMapModel.closingHour;
					dataGridView1.Rows[index].Cells[10].Value = gMapModel.latitude;
					dataGridView1.Rows[index].Cells[11].Value = gMapModel.longitude;
					dataGridView1.Rows[index].Cells[12].Value = gMapModel.instagramprofile;
					dataGridView1.Rows[index].Cells[13].Value = gMapModel.facebookprofile;
					dataGridView1.Rows[index].Cells[14].Value = gMapModel.linkedinprofile;
					dataGridView1.Rows[index].Cells[15].Value = gMapModel.twitterprofile;
					dataGridView1.Rows[index].Cells[16].Value = gMapModel.imagesFolder;
					dataGridView1.FirstDisplayedScrollingRowIndex = dataGridView1.RowCount - 1;
					gMapModel.Logged = true;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		_ = e.Cancelled;
		doPerform();
	}

	private void doPerform()
	{
		if (isStop)
		{
			return;
		}
		if (inputs.Where((GMapGlobal x) => x.isDone).Count() == inputs.Count())
		{
			ChangeCampStatus(CampaignStatusEnum.Finish);
		}
		for (int num = 0; num < inputs.Count(); num++)
		{
			if (inputs[num].isDone)
			{
				continue;
			}
			logger.WriteLog("btnInitWA_Click");
			ChangeInitStatus(InitStatusEnum.Initialising);
			grabEmailId = materialCheckbox1.Checked;
			try
			{
				try
				{
					driver.Url = "https://www.google.com/search?q=" + inputs[num].searchQuery + "&tbm=lcl&hl=en";
					inputs[num].isDone = true;
					Thread.Sleep(2000);
					num = inputs.Count;
					isStop = false;
					grabEmailId = materialCheckbox1.Checked;
					initBackgroundWorker();
					worker.RunWorkerAsync();
					ChangeCampStatus(CampaignStatusEnum.Running);
				}
				catch (Exception)
				{
				}
				ChangeInitStatus(InitStatusEnum.Initialised);
			}
			catch (Exception ex2)
			{
				ChangeInitStatus(InitStatusEnum.Unable);
				logger.WriteLog(ex2.Message);
				logger.WriteLog(ex2.StackTrace);
				string text = "";
				if (ex2.Message.Contains("session not created"))
				{
					DialogResult dialogResult = MessageBox.Show("Your Chrome Driver and Google Chrome Version Is not same, Click 'Yes botton' to Update it from Settings ", "Error ", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Hand);
					if (dialogResult == DialogResult.Yes)
					{
						Hide();
						waSenderForm.Show();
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
	}

	private void materialButton1_Click(object sender, EventArgs e)
	{
		if (initStatusEnum != InitStatusEnum.Initialised)
		{
			Utils.showAlert(Strings.PleasefollowStepNo1FirstInitialiseWhatsapp, Alert.enmType.Error);
		}
		else if (campaignStatusEnum != CampaignStatusEnum.Running)
		{
			doPerform();
		}
		else
		{
			Utils.showAlert(Strings.Processisalreadyrunning, Alert.enmType.Info);
		}
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		if (timerRunner != null)
		{
			timerRunner.Stop();
		}
		try
		{
			worker.CancelAsync();
		}
		catch (Exception)
		{
		}
		isStop = true;
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void GMapExtractor_FormClosing(object sender, FormClosingEventArgs e)
	{
		logger.Complete();
		try
		{
			driver.Quit();
		}
		catch (Exception)
		{
		}
		waSenderForm.formReturn(success: true);
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		logger.Complete();
		try
		{
			driver.Quit();
		}
		catch (Exception)
		{
		}
		Close();
		waSenderForm.gmapDataReturn(gMapModelList);
	}

	private void materialButton3_Click(object sender, EventArgs e)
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
			excelWorksheet.Cells[1, 1].Value = Strings.Name;
			excelWorksheet.Cells[1, 2].Value = Strings.MobileNumber;
			excelWorksheet.Cells[1, 3].Value = Strings.ReviewCount;
			excelWorksheet.Cells[1, 4].Value = Strings.RatingCount;
			excelWorksheet.Cells[1, 5].Value = Strings.Catagory;
			excelWorksheet.Cells[1, 6].Value = Strings.Address;
			excelWorksheet.Cells[1, 7].Value = Strings.Website;
			excelWorksheet.Cells[1, 8].Value = Strings.EmailId;
			excelWorksheet.Cells[1, 9].Value = Strings.PlusCode;
			excelWorksheet.Cells[1, 10].Value = Strings.clossinghour;
			excelWorksheet.Cells[1, 11].Value = Strings.latitude;
			excelWorksheet.Cells[1, 12].Value = Strings.latitude;
			excelWorksheet.Cells[1, 13].Value = Strings.instagramprofile;
			excelWorksheet.Cells[1, 14].Value = Strings.facebookprofile;
			excelWorksheet.Cells[1, 15].Value = Strings.linkedinprofile;
			excelWorksheet.Cells[1, 16].Value = Strings.twitterprofile;
			excelWorksheet.Cells[1, 17].Value = Strings.ImagesFolder;
			for (int i = 0; i < gMapModelList.Count(); i++)
			{
				excelWorksheet.Cells[i + 2, 1].Value = gMapModelList[i].Name;
				excelWorksheet.Cells[i + 2, 2].Value = gMapModelList[i].mobilenumber;
				excelWorksheet.Cells[i + 2, 3].Value = gMapModelList[i].reviewCount;
				excelWorksheet.Cells[i + 2, 4].Value = gMapModelList[i].rating;
				excelWorksheet.Cells[i + 2, 5].Value = gMapModelList[i].category;
				excelWorksheet.Cells[i + 2, 6].Value = gMapModelList[i].address;
				excelWorksheet.Cells[i + 2, 7].Value = gMapModelList[i].website;
				excelWorksheet.Cells[i + 2, 8].Value = gMapModelList[i].email;
				excelWorksheet.Cells[i + 2, 9].Value = gMapModelList[i].PlusCode;
				excelWorksheet.Cells[i + 2, 10].Value = gMapModelList[i].closingHour;
				excelWorksheet.Cells[i + 2, 11].Value = gMapModelList[i].latitude;
				excelWorksheet.Cells[i + 2, 12].Value = gMapModelList[i].longitude;
				excelWorksheet.Cells[i + 2, 13].Value = gMapModelList[i].instagramprofile;
				excelWorksheet.Cells[i + 2, 14].Value = gMapModelList[i].facebookprofile;
				excelWorksheet.Cells[i + 2, 15].Value = gMapModelList[i].linkedinprofile;
				excelWorksheet.Cells[i + 2, 16].Value = gMapModelList[i].twitterprofile;
				if (gMapModelList[i].imagesFolder != null)
				{
					excelWorksheet.Cells[i + 2, 17].Hyperlink = new Uri(gMapModelList[i].imagesFolder);
					excelWorksheet.Cells[i + 2, 17].Style.Font.Color.SetColor(Color.Blue);
					excelWorksheet.Cells[i + 2, 17].Style.Font.UnderLine = true;
					excelWorksheet.Cells[i + 2, 17].Value = gMapModelList[i].imagesFolder;
				}
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "GMapData.xlsx";
		savesampleExceldialog.Filter = "Excel Files (*.xlsx)|*.xlsx";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".xlsx") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".xlsx"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void GMapExtractor_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyData.ToString() == "L, Alt")
		{
			string sourceFileName = logger.CompleteWithPath();
			savesampleExceldialog.FileName = "GMapLogger.json";
			if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
			{
				File.Copy(sourceFileName, savesampleExceldialog.FileName.EndsWith(".json") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".json"), overwrite: true);
				Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
			}
		}
	}

	private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
	{
		List<string> list = new List<string>();
		for (int i = 0; i < gMapModelList.Count(); i++)
		{
			if (gMapModelList[i].website != "")
			{
				list.Add(gMapModelList[i].website);
			}
		}
		if (list.Count() > 0)
		{
			WebScrapper webScrapper = new WebScrapper(waSenderForm, list);
			webScrapper.Show();
			try
			{
				driver.Quit();
			}
			catch (Exception)
			{
			}
			Hide();
		}
		else
		{
			MaterialDialog materialDialog = new MaterialDialog(this, Strings.Error, Strings.Nowbesitefound);
			materialDialog.ShowDialog(this);
		}
	}

	private void materialButton5_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData_Numbers" + Guid.NewGuid().ToString() + ".xlsx");
		string text2 = text.ToString();
		File.Copy("ChatListTemplate.xlsx", text2, overwrite: true);
		FileInfo newFile = new FileInfo(text2);
		ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
		using (ExcelPackage excelPackage = new ExcelPackage(newFile))
		{
			ExcelWorksheet excelWorksheet = excelPackage.Workbook.Worksheets[0];
			excelWorksheet.Cells[1, 1].Value = Strings.MobileNumber;
			int num = 0;
			for (int i = 0; i < gMapModelList.Count(); i++)
			{
				if (gMapModelList[i].mobilenumber != "")
				{
					excelWorksheet.Cells[num + 2, 1].Value = gMapModelList[i].mobilenumber;
					num++;
				}
			}
			excelPackage.Save();
		}
		savesampleExceldialog.FileName = "GMapData.xlsx";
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GMapExtractor));
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialCheckbox2 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.label1 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Org_Name = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.mobilenumber = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.reviewCount = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Rating = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.category = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.address = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.website = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.PlusCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.clossinghour = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.latitude = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.longitude = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Instagramprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.facebookprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.linkedinprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.twitterprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ImagesFolder = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton5 = new MaterialSkin.Controls.MaterialButton();
		this.linkLabel1 = new System.Windows.Forms.LinkLabel();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		this.materialCard2.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		base.SuspendLayout();
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.materialCheckbox2);
		this.materialCard3.Controls.Add(this.materialCheckbox1);
		this.materialCard3.Controls.Add(this.label1);
		this.materialCard3.Controls.Add(this.label2);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialLabel1);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(13, 190);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard3.Size = new System.Drawing.Size(768, 149);
		this.materialCard3.TabIndex = 13;
		this.materialCheckbox2.AutoSize = true;
		this.materialCheckbox2.Depth = 0;
		this.materialCheckbox2.Location = new System.Drawing.Point(323, 55);
		this.materialCheckbox2.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox2.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox2.Name = "materialCheckbox2";
		this.materialCheckbox2.ReadOnly = false;
		this.materialCheckbox2.Ripple = true;
		this.materialCheckbox2.Size = new System.Drawing.Size(125, 37);
		this.materialCheckbox2.TabIndex = 19;
		this.materialCheckbox2.Text = "Grab Images";
		this.materialCheckbox2.UseVisualStyleBackColor = true;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(111, 55);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(130, 37);
		this.materialCheckbox1.TabIndex = 18;
		this.materialCheckbox1.Text = "Grab Email Id";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoSize = true;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(670, 48);
		this.label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(14, 13);
		this.label1.TabIndex = 17;
		this.label1.Text = "0";
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(623, 47);
		this.label2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(35, 13);
		this.label2.TabIndex = 16;
		this.label2.Text = "Count";
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_manual_48px2;
		this.materialButton2.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(323, 106);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(185, 29);
		this.materialButton2.TabIndex = 15;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(670, 21);
		this.lblRunStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(85, 13);
		this.lblRunStatus.TabIndex = 14;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(623, 21);
		this.label7.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(37, 13);
		this.label7.TabIndex = 13;
		this.label7.Text = "Status";
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.ForeColor = System.Drawing.Color.Black;
		this.materialLabel1.Location = new System.Drawing.Point(111, 18);
		this.materialLabel1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(498, 34);
		this.materialLabel1.TabIndex = 12;
		this.materialLabel1.Text = " use that window to search for businesses and when search results are shown\r\n click on the \"Start Grabing\" button to start the crawler.";
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_software_installer_24px;
		this.materialButton1.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(111, 106);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(185, 29);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Start Grabbing";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.pictureBox2.Image = HelloWhats.Properties.Resources.nn2;
		this.pictureBox2.Location = new System.Drawing.Point(16, 14);
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(58, 63);
		this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox2.TabIndex = 4;
		this.pictureBox2.TabStop = false;
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(13, 71);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard2.Size = new System.Drawing.Size(768, 106);
		this.materialCard2.TabIndex = 12;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(670, 46);
		this.lblInitStatus.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(85, 13);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(623, 46);
		this.label5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(37, 13);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.pictureBox1.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(16, 27);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(58, 63);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 3;
		this.pictureBox1.TabStop = false;
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(111, 27);
		this.materialLabel2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(235, 17);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "CLick bellow button to open browser";
		this.btnInitWA.AutoSize = false;
		this.btnInitWA.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnInitWA.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInitWA.Depth = 0;
		this.btnInitWA.HighEmphasis = true;
		this.btnInitWA.Icon = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(111, 54);
		this.btnInitWA.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.btnInitWA.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInitWA.Size = new System.Drawing.Size(185, 29);
		this.btnInitWA.TabIndex = 1;
		this.btnInitWA.Text = "Start";
		this.btnInitWA.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnInitWA.UseAccentColor = false;
		this.btnInitWA.UseVisualStyleBackColor = true;
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(13, 353);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(10, 11, 10, 11);
		this.materialCard1.Size = new System.Drawing.Size(768, 247);
		this.materialCard1.TabIndex = 14;
		this.dataGridView1.AllowUserToAddRows = false;
		this.dataGridView1.AllowUserToDeleteRows = false;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Org_Name, this.mobilenumber, this.reviewCount, this.Rating, this.category, this.address, this.website, this.Column1, this.PlusCode, this.clossinghour, this.latitude, this.longitude, this.Instagramprofile, this.facebookprofile, this.linkedinprofile, this.twitterprofile, this.ImagesFolder);
		this.dataGridView1.Location = new System.Drawing.Point(13, 12);
		this.dataGridView1.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.ReadOnly = true;
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(740, 219);
		this.dataGridView1.TabIndex = 0;
		this.Org_Name.HeaderText = "Name";
		this.Org_Name.Name = "Org_Name";
		this.Org_Name.ReadOnly = true;
		this.mobilenumber.HeaderText = "Mobile Number";
		this.mobilenumber.Name = "mobilenumber";
		this.mobilenumber.ReadOnly = true;
		this.reviewCount.HeaderText = "Review Count";
		this.reviewCount.Name = "reviewCount";
		this.reviewCount.ReadOnly = true;
		this.Rating.HeaderText = "Rating";
		this.Rating.Name = "Rating";
		this.Rating.ReadOnly = true;
		this.category.HeaderText = "Category";
		this.category.Name = "category";
		this.category.ReadOnly = true;
		this.address.HeaderText = "Address";
		this.address.Name = "address";
		this.address.ReadOnly = true;
		this.website.HeaderText = "Website";
		this.website.Name = "website";
		this.website.ReadOnly = true;
		this.Column1.HeaderText = "EmailId";
		this.Column1.Name = "Column1";
		this.Column1.ReadOnly = true;
		this.PlusCode.HeaderText = "PlusCode";
		this.PlusCode.Name = "PlusCode";
		this.PlusCode.ReadOnly = true;
		this.clossinghour.HeaderText = "Clossing hour";
		this.clossinghour.Name = "clossinghour";
		this.clossinghour.ReadOnly = true;
		this.latitude.HeaderText = "Latitude";
		this.latitude.Name = "latitude";
		this.latitude.ReadOnly = true;
		this.longitude.HeaderText = "Longitude";
		this.longitude.Name = "longitude";
		this.longitude.ReadOnly = true;
		this.Instagramprofile.HeaderText = "Instagram Profile";
		this.Instagramprofile.Name = "Instagramprofile";
		this.Instagramprofile.ReadOnly = true;
		this.facebookprofile.HeaderText = "Facebook Profile";
		this.facebookprofile.Name = "facebookprofile";
		this.facebookprofile.ReadOnly = true;
		this.linkedinprofile.HeaderText = "Linkedin Profile";
		this.linkedinprofile.Name = "linkedinprofile";
		this.linkedinprofile.ReadOnly = true;
		this.twitterprofile.HeaderText = "Twitter Profile";
		this.twitterprofile.Name = "twitterprofile";
		this.twitterprofile.ReadOnly = true;
		this.ImagesFolder.HeaderText = "Images Folder";
		this.ImagesFolder.Name = "ImagesFolder";
		this.ImagesFolder.ReadOnly = true;
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton4.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton4.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton4.Location = new System.Drawing.Point(396, 616);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(203, 29);
		this.materialButton4.TabIndex = 16;
		this.materialButton4.Text = "Import numbers ";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click);
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton3.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton3.Location = new System.Drawing.Point(610, 617);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(171, 29);
		this.materialButton3.TabIndex = 15;
		this.materialButton3.Text = "Export Excel";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.materialButton5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton5.Depth = 0;
		this.materialButton5.HighEmphasis = true;
		this.materialButton5.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton5.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton5.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton5.Location = new System.Drawing.Point(126, 617);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
		this.materialButton5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton5.Size = new System.Drawing.Size(262, 29);
		this.materialButton5.TabIndex = 17;
		this.materialButton5.Text = "Export Numbers Only";
		this.materialButton5.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton5.UseAccentColor = false;
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		this.linkLabel1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.linkLabel1.AutoSize = true;
		this.linkLabel1.Location = new System.Drawing.Point(124, 665);
		this.linkLabel1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.linkLabel1.Name = "linkLabel1";
		this.linkLabel1.Size = new System.Drawing.Size(258, 13);
		this.linkLabel1.TabIndex = 18;
		this.linkLabel1.TabStop = true;
		this.linkLabel1.Text = "Import All websites in 'Website Email Mobile Extractor'";
		this.linkLabel1.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(linkLabel1_LinkClicked);
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(794, 773);
		base.Controls.Add(this.linkLabel1);
		base.Controls.Add(this.materialButton5);
		base.Controls.Add(this.materialButton4);
		base.Controls.Add(this.materialButton3);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialCard2);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.KeyPreview = true;
		base.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		base.Name = "GMapExtractor";
		base.Padding = new System.Windows.Forms.Padding(2, 52, 2, 2);
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "GMapExtractor";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GMapExtractor_FormClosing);
		base.Load += new System.EventHandler(GMapExtractor_Load);
		base.KeyDown += new System.Windows.Forms.KeyEventHandler(GMapExtractor_KeyDown);
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
