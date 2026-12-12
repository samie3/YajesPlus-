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
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Newtonsoft.Json;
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

public class OldClassic : UserControl
{
	private InitStatusEnum initStatusEnum;

	private System.Windows.Forms.Timer timerInitChecker;

	public IWebDriver driver;

	private BackgroundWorker worker;

	private CampaignStatusEnum campaignStatusEnum;

	private Logger logger;

	private List<GMapModel> gMapModelList;

	public bool grabEmailId;

	private List<GMapGlobal> inputs;

	private GeneralSettingsModel generalSettingsModel;

	private GmExtractorForm gmExtractorForm;

	private bool isStop;

	private bool _autoMode;

	private System.Windows.Forms.Timer timerRunner;

	private IContainer components;

	private MaterialCard materialCard1;

	private DataGridView dataGridView1;

	private MaterialCard materialCard2;

	private Label lblInitStatus;

	private Label label5;

	private Label materialLabel2;

	private MaterialButton btnInitWA;

	private MaterialCheckbox materialCheckbox2;

	private MaterialCheckbox materialCheckbox1;

	private MaterialButton materialButton2;

	private SaveFileDialog savesampleExceldialog;

	private Label label1;

	private Label label2;

	private Label lblRunStatus;

	private Label label7;

	private Label materialLabel1;

	private MaterialCard materialCard3;

	private MaterialButton materialButton1;

	private MaterialButton materialButton3;

	private DataGridViewTextBoxColumn Org_Name;

	private DataGridViewTextBoxColumn mobilenumber;

	private DataGridViewTextBoxColumn reviewCount;

	private DataGridViewTextBoxColumn Rating;

	private DataGridViewTextBoxColumn category;

	private DataGridViewTextBoxColumn address;

	private DataGridViewTextBoxColumn website;

	private DataGridViewTextBoxColumn EmailID;

	private DataGridViewTextBoxColumn PlusCode;

	private DataGridViewTextBoxColumn ClosingHour;

	private DataGridViewTextBoxColumn Latitude;

	private DataGridViewTextBoxColumn Longitude;

	private DataGridViewTextBoxColumn instagramprofile;

	private DataGridViewTextBoxColumn Facebookprofile;

	private DataGridViewTextBoxColumn linkedinprofile;

	private DataGridViewTextBoxColumn Twitterprofile;

	private DataGridViewTextBoxColumn ImagesFolder;

	private PictureBox pictureBox1;

	private PictureBox pictureBox2;

	private MaterialButton materialButton4;

	private MaterialButton materialButton5;

	public OldClassic(GmExtractorForm _gmExtractorForm)
	{
		InitializeComponent();
		gmExtractorForm = _gmExtractorForm;
	}

	private void OldClassic_Load(object sender, EventArgs e)
	{
		initLanguage();
		logger = new Logger("GMAPExtractor");
		init();
		gMapModelList = new List<GMapModel>();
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

	private void ChangeInitStatus(InitStatusEnum _initStatus)
	{
		logger.WriteLog("ChangeInitStatus = " + _initStatus);
		initStatusEnum = _initStatus;
		AutomationCommon.ChangeInitStatus(_initStatus, lblInitStatus);
		if (_autoMode && _initStatus == InitStatusEnum.Initialised && campaignStatusEnum != CampaignStatusEnum.Running)
		{
			doPerform();
		}
	}

	private void initLanguage()
	{
		getSelectedLanguage();
		materialLabel2.Text = Strings.Clickbellowbuttontoopenbrowser;
		label5.Text = Strings.Status;
		materialLabel1.Text = Strings.Usethatwindowtosearchforbusinessesandwhensearchresultsareshown;
		materialButton1.Text = Strings.StartGrabbing;
		btnInitWA.Text = Strings.Start;
		materialButton2.Text = Strings.Stop;
		materialButton3.Text = Strings.Export;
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
		materialButton4.Text = Strings.ImportNumbers;
		materialButton5.Text = Strings.ExportNumbersOnly;
	}

	private void getSelectedLanguage()
	{
		string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
		if (!File.Exists(generalSettingsFilePath))
		{
			File.Create(generalSettingsFilePath).Close();
		}
		this.generalSettingsModel = new GeneralSettingsModel();
		this.generalSettingsModel.selectedLanguage = "English";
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
				this.generalSettingsModel.selectedLanguage = "English";
			}
			Strings.selectedLanguage = this.generalSettingsModel.selectedLanguage;
		}
		catch (Exception)
		{
		}
	}

	private void btnInitWA_Click(object sender, EventArgs e)
	{
		InputDialog inputDialog = new InputDialog(this);
		inputDialog.ShowDialog();
	}

	public void InputReturnList(List<GMapGlobal> _inputs)
	{
		inputs = _inputs;
		_autoMode = true;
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
			driver = new ChromeDriver(chromeDriverService, Config.GetChromeOptions());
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
				MaterialSnackBar materialSnackBar = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
				materialSnackBar.Show(this);
			}
			else
			{
				Utils.showError(Strings.IsRTL() ? "تعذر بدء المتصفح. يرجى المحاولة مرة أخرى." : "The browser could not start. Please try again.");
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

	private void doPerform()
	{
		if (isStop)
		{
			return;
		}
		if (inputs.Where((GMapGlobal x) => x.isDone).Count() == inputs.Count())
		{
			ChangeCampStatus(CampaignStatusEnum.Finish);
			if (_autoMode)
			{
				AutoExport();
			}
			return;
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
					Utils.showError("Chrome and ChromeDriver versions do not match. Update the browser driver from Settings and try again.");
				}
				else if (ex2.Message.Contains("invalid argument: user data directory is already in use"))
				{
					MaterialSnackBar materialSnackBar = new MaterialSnackBar("Please Close All Previous Sessions and Browsers if open, Then try again", Strings.OK, UseAccentColor: true);
					materialSnackBar.Show(this);
				}
				else
				{
					Utils.showError(Strings.IsRTL() ? "تعذر بدء المتصفح. يرجى المحاولة مرة أخرى." : "The browser could not start. Please try again.");
				}
			}
		}
	}

	private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
	{
		_ = e.Cancelled;
		doPerform();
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

	private string GetString(By by)
	{
		if (AutomationCommon.IsElementPresent(by, driver))
		{
			IWebElement webElement = driver.FindElement(by);
			return webElement.Text;
		}
		return "";
	}

	private bool ispopupopen()
	{
		try
		{
			return driver.FindElement(By.CssSelector("div[jsname = 'qUvFee']")).Displayed;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void worker_DoWork(object sender, DoWorkEventArgs e)
	{
		IJavaScriptExecutor javaScriptExecutor = (IJavaScriptExecutor)driver;
		javaScriptExecutor.ExecuteScript("function getElementByXpath(path) { return document.evaluate(path, document, null, XPathResult.FIRST_ORDERED_NODE_TYPE, null).singleNodeValue; }");
		int num = 0;
		int num2 = 0;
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
				int num3 = 0;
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
							int num4 = gMapModelList.Where((GMapModel x) => x.Name == stringtitle).Count();
							if (num4 > 0)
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
									goto end_IL_01d3;
								}
								catch (Exception)
								{
									flag = true;
								}
								goto end_IL_018b;
								end_IL_01d3:;
							}
							Thread.Sleep(3000);
							int num5 = 0;
							while (driver.FindElements(By.CssSelector("div.rllt__local-item-selected")).Count <= 0)
							{
								if (num5 >= 4)
								{
									flag = true;
									break;
								}
								try
								{
									num5++;
									item.Click();
								}
								catch (Exception)
								{
								}
								Thread.Sleep(3000);
							}
							if (arrayList2.Count > num3)
							{
								gMapModel.latitude = (string)arrayList2[num3];
								gMapModel.longitude = (string)arrayList[num3];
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
								By obj7 = By.XPath(XPathStore.GMap_ReviewCount);
								By obj8 = By.XPath(XPathStore.GMap_Catagory);
								By obj9 = By.XPath(XPathStore.GMap_ClosingHours);
								try
								{
									if (materialCheckbox2.Checked)
									{
										string tempFolderPath = Config.GetTempFolderPath();
										string text = tempFolderPath + "\\" + Guid.NewGuid().ToString();
										Directory.CreateDirectory(text);
										By obj10 = By.XPath("//div[contains(@class,'jls5X')] | //div[contains(@class,'Rbx14')]");
										if (AutomationCommon.IsElementPresent(obj10, driver))
										{
											IWebElement webElement = item.FindElement(obj10);
											webElement.Click();
											By obj11 = By.XPath("//img[contains(@class,'m7eMIc')] ");
											AutomationCommon.WaitUntilElementVisible(driver, obj11, 5);
											ReadOnlyCollection<IWebElement> readOnlyCollection5 = driver.FindElements(obj11);
											int num6 = 1;
											foreach (IWebElement item3 in readOnlyCollection5)
											{
												try
												{
													string attribute3 = item3.GetAttribute("src");
													string[] array = attribute3.Split('=');
													string uriString = array[0] + "=s680-w680-h510";
													using WebClient webClient = new WebClient();
													webClient.DownloadFile(new Uri(uriString), text + "\\" + num6 + ".png");
													num6++;
												}
												catch (Exception)
												{
													try
													{
														string attribute4 = item3.GetAttribute("src");
														string[] array2 = attribute4.Split(new string[1] { "&w=" }, StringSplitOptions.None);
														string uriString2 = array2[0] + "&w=512&h=512";
														using WebClient webClient2 = new WebClient();
														webClient2.DownloadFile(new Uri(uriString2), text + "\\" + num6 + ".png");
														num6++;
													}
													catch (Exception)
													{
													}
												}
											}
											Actions actions4 = new Actions(driver);
											actions4.SendKeys(OpenQA.Selenium.Keys.Escape);
											By obj12 = By.XPath("//div[contains(@class,'hCEX6e')]");
											if (AutomationCommon.IsElementPresent(obj12, driver))
											{
												IWebElement webElement2 = driver.FindElement(obj12);
												By obj13 = By.XPath("//span[contains(@class,'jA3abb')]");
												IWebElement webElement3 = webElement2.FindElement(obj13);
												webElement3.Click();
											}
											gMapModel.imagesFolder = text;
										}
									}
								}
								catch (Exception)
								{
									string text2 = "";
								}
								AutomationCommon.WaitUntilElementVisible(driver, obj, 5);
								gMapModel.Name = GetString(obj);
								string text3 = GetString(obj2);
								if (text3.StartsWith("0"))
								{
									text3 = text3.Substring(1);
								}
								text3 = text3.Replace(" ", "");
								text3 = text3.Replace("(", "");
								text3 = text3.Replace(")", "");
								text3 = text3.Replace("+", "");
								text3 = text3.Replace("-", "");
								gMapModel.mobilenumber = text3;
								gMapModel.address = GetString(obj3);
								gMapModel.website = GetAttributeMulti(obj4, "href");
								gMapModel.PlusCode = GetString(obj5);
								gMapModel.rating = GetString(obj6);
								gMapModel.reviewCount = GetString(obj7);
								gMapModel.category = GetString(obj8);
								try
								{
									if (readOnlyCollection4[0].FindElements(By.CssSelector("span.BTP3Ac")).Count > 0)
									{
										readOnlyCollection4[0].FindElement(By.CssSelector("span.BTP3Ac")).Click();
										string text4 = readOnlyCollection4[0].FindElement(By.XPath("//table[contains(@class,'WgFkxc')]")).Text;
										gMapModel.closingHour = text4.Replace("\r\n", " ");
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
										for (int num7 = 0; num7 < readOnlyCollection6.Count; num7++)
										{
											string text5 = readOnlyCollection6[num7].Text;
											if (text5.Equals("Instagram"))
											{
												gMapModel.instagramprofile = readOnlyCollection6[num7].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
											if (text5.Equals("Facebook"))
											{
												gMapModel.facebookprofile = readOnlyCollection6[num7].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
											if (text5.Equals("LinkedIn"))
											{
												gMapModel.linkedinprofile = readOnlyCollection6[num7].FindElement(By.CssSelector("a")).GetAttribute("href");
											}
											if (text5.Equals("Twitter"))
											{
												gMapModel.twitterprofile = readOnlyCollection6[num7].FindElement(By.CssSelector("a")).GetAttribute("href");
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
							goto IL_0a2a;
							end_IL_018b:;
						}
						catch (Exception ex13)
						{
							string text6 = "";
							logger.WriteLog("ex= " + ex13.Message);
							num3--;
							goto IL_0a2a;
						}
						break;
					}
					goto IL_0a2a;
					IL_0a2a:
					num3++;
				}
				try
				{
					if (!flag)
					{
						logger.WriteLog("checking Next button ");
						if (driver.FindElements(By.CssSelector("a#pnnext")).Count <= 0)
						{
							string text7 = "";
							e.Cancel = true;
							worker.CancelAsync();
							break;
						}
						string text8 = driver.Url.ToString();
						driver.FindElement(By.CssSelector("a#pnnext")).Click();
						Thread.Sleep(3000);
						while (driver.Url.ToString() == text8)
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
				string text9 = "";
				logger.WriteLog("ex= " + ex15.Message);
			}
		}
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		timerRunner.Stop();
		worker.CancelAsync();
		isStop = true;
		ChangeCampStatus(CampaignStatusEnum.Stopped);
	}

	private void materialButton4_Click(object sender, EventArgs e)
	{
		string tempFolderPath = Config.GetTempFolderPath();
		string text = Path.Combine(tempFolderPath, "GMapData" + Guid.NewGuid().ToString() + ".json");
		string text2 = text.ToString();
		string contents = JsonConvert.SerializeObject(gMapModelList.ToArray(), Formatting.Indented);
		File.WriteAllText(text2, contents);
		savesampleExceldialog.FileName = "GMapData.json";
		savesampleExceldialog.Filter = "JSON file (*.json)|*.json";
		if (savesampleExceldialog.ShowDialog() == DialogResult.OK)
		{
			File.Copy(text2, savesampleExceldialog.FileName.EndsWith(".json") ? savesampleExceldialog.FileName : (savesampleExceldialog.FileName + ".json"), overwrite: true);
			Utils.showAlert(Strings.Filedownloadedsuccessfully, Alert.enmType.Success);
		}
	}

	private void AutoExport()
	{
		if (gMapModelList == null || gMapModelList.Count == 0) return;
		try
		{
			string fileName = "GMapData_Auto_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx";
			string tempPath = Path.Combine(Config.GetTempFolderPath(), fileName);
			File.Copy("ChatListTemplate.xlsx", tempPath, overwrite: true);
			ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
			using (ExcelPackage excelPackage = new ExcelPackage(new FileInfo(tempPath)))
			{
				ExcelWorksheet ws = excelPackage.Workbook.Worksheets[0];
				ws.Cells[1, 1].Value = Strings.Name;
				ws.Cells[1, 2].Value = Strings.MobileNumber;
				ws.Cells[1, 3].Value = Strings.ReviewCount;
				ws.Cells[1, 4].Value = Strings.RatingCount;
				ws.Cells[1, 5].Value = Strings.Catagory;
				ws.Cells[1, 6].Value = Strings.Address;
				ws.Cells[1, 7].Value = Strings.Website;
				ws.Cells[1, 8].Value = Strings.EmailId;
				ws.Cells[1, 9].Value = Strings.PlusCode;
				ws.Cells[1, 10].Value = Strings.clossinghour;
				ws.Cells[1, 11].Value = Strings.latitude;
				ws.Cells[1, 12].Value = Strings.longitude;
				ws.Cells[1, 13].Value = Strings.instagramprofile;
				ws.Cells[1, 14].Value = Strings.facebookprofile;
				ws.Cells[1, 15].Value = Strings.linkedinprofile;
				ws.Cells[1, 16].Value = Strings.twitterprofile;
				ws.Cells[1, 17].Value = Strings.ImagesFolder;
				for (int i = 0; i < gMapModelList.Count; i++)
				{
					ws.Cells[i + 2, 1].Value = gMapModelList[i].Name;
					ws.Cells[i + 2, 2].Value = gMapModelList[i].mobilenumber;
					ws.Cells[i + 2, 3].Value = gMapModelList[i].reviewCount;
					ws.Cells[i + 2, 4].Value = gMapModelList[i].rating;
					ws.Cells[i + 2, 5].Value = gMapModelList[i].category;
					ws.Cells[i + 2, 6].Value = gMapModelList[i].address;
					ws.Cells[i + 2, 7].Value = gMapModelList[i].website;
					ws.Cells[i + 2, 8].Value = gMapModelList[i].email;
					ws.Cells[i + 2, 9].Value = gMapModelList[i].PlusCode;
					ws.Cells[i + 2, 10].Value = gMapModelList[i].closingHour;
					ws.Cells[i + 2, 11].Value = gMapModelList[i].latitude;
					ws.Cells[i + 2, 12].Value = gMapModelList[i].longitude;
					ws.Cells[i + 2, 13].Value = gMapModelList[i].instagramprofile;
					ws.Cells[i + 2, 14].Value = gMapModelList[i].facebookprofile;
					ws.Cells[i + 2, 15].Value = gMapModelList[i].linkedinprofile;
					ws.Cells[i + 2, 16].Value = gMapModelList[i].twitterprofile;
				}
				excelPackage.Save();
			}
			Utils.showAlert(Strings.Filedownloadedsuccessfully + ": " + fileName, Alert.enmType.Success);
		}
		catch (Exception ex)
		{
			logger.WriteLog("AutoExport error: " + ex.Message);
		}
		_autoMode = false;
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

	private void materialButton4_Click_1(object sender, EventArgs e)
	{
		gmExtractorForm.importNumbers(gMapModelList);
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
		this.materialCard1 = new MaterialSkin.Controls.MaterialCard();
		this.dataGridView1 = new System.Windows.Forms.DataGridView();
		this.Org_Name = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.mobilenumber = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.reviewCount = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Rating = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.category = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.address = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.website = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.EmailID = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.PlusCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ClosingHour = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Latitude = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Longitude = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.instagramprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Facebookprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.linkedinprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.Twitterprofile = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.ImagesFolder = new System.Windows.Forms.DataGridViewTextBoxColumn();
		this.materialCard2 = new MaterialSkin.Controls.MaterialCard();
		this.lblInitStatus = new System.Windows.Forms.Label();
		this.label5 = new System.Windows.Forms.Label();
		this.materialLabel2 = new System.Windows.Forms.Label();
		this.btnInitWA = new MaterialSkin.Controls.MaterialButton();
		this.materialCheckbox2 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialCheckbox1 = new MaterialSkin.Controls.MaterialCheckbox();
		this.materialButton2 = new MaterialSkin.Controls.MaterialButton();
		this.savesampleExceldialog = new System.Windows.Forms.SaveFileDialog();
		this.label1 = new System.Windows.Forms.Label();
		this.label2 = new System.Windows.Forms.Label();
		this.lblRunStatus = new System.Windows.Forms.Label();
		this.label7 = new System.Windows.Forms.Label();
		this.materialLabel1 = new System.Windows.Forms.Label();
		this.materialCard3 = new MaterialSkin.Controls.MaterialCard();
		this.materialButton1 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton3 = new MaterialSkin.Controls.MaterialButton();
		this.pictureBox1 = new System.Windows.Forms.PictureBox();
		this.pictureBox2 = new System.Windows.Forms.PictureBox();
		this.materialButton4 = new MaterialSkin.Controls.MaterialButton();
		this.materialButton5 = new MaterialSkin.Controls.MaterialButton();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).BeginInit();
		this.materialCard2.SuspendLayout();
		this.materialCard3.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).BeginInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.dataGridView1);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(17, 390);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard1.Size = new System.Drawing.Size(1024, 346);
		this.materialCard1.TabIndex = 26;
		this.dataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
		this.dataGridView1.Columns.AddRange(this.Org_Name, this.mobilenumber, this.reviewCount, this.Rating, this.category, this.address, this.website, this.EmailID, this.PlusCode, this.ClosingHour, this.Latitude, this.Longitude, this.instagramprofile, this.Facebookprofile, this.linkedinprofile, this.Twitterprofile, this.ImagesFolder);
		this.dataGridView1.Location = new System.Drawing.Point(17, 16);
		this.dataGridView1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.dataGridView1.Name = "dataGridView1";
		this.dataGridView1.RowTemplate.Height = 24;
		this.dataGridView1.Size = new System.Drawing.Size(987, 313);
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
		this.EmailID.HeaderText = "EmailID";
		this.EmailID.Name = "EmailID";
		this.EmailID.ReadOnly = true;
		this.PlusCode.HeaderText = "PlusCode";
		this.PlusCode.Name = "PlusCode";
		this.PlusCode.ReadOnly = true;
		this.ClosingHour.HeaderText = "ClosingHour";
		this.ClosingHour.Name = "ClosingHour";
		this.ClosingHour.ReadOnly = true;
		this.Latitude.HeaderText = "Latitude";
		this.Latitude.Name = "Latitude";
		this.Latitude.ReadOnly = true;
		this.Longitude.HeaderText = "Longitude";
		this.Longitude.Name = "Longitude";
		this.Longitude.ReadOnly = true;
		this.instagramprofile.HeaderText = "instagramprofile";
		this.instagramprofile.Name = "instagramprofile";
		this.instagramprofile.ReadOnly = true;
		this.Facebookprofile.HeaderText = "Facebookprofile";
		this.Facebookprofile.Name = "Facebookprofile";
		this.Facebookprofile.ReadOnly = true;
		this.linkedinprofile.HeaderText = "linkedinprofile";
		this.linkedinprofile.Name = "linkedinprofile";
		this.linkedinprofile.ReadOnly = true;
		this.Twitterprofile.HeaderText = "Twitterprofile";
		this.Twitterprofile.Name = "Twitterprofile";
		this.Twitterprofile.ReadOnly = true;
		this.ImagesFolder.HeaderText = "Images Folder";
		this.ImagesFolder.Name = "ImagesFolder";
		this.ImagesFolder.ReadOnly = true;
		this.materialCard2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard2.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard2.Controls.Add(this.pictureBox1);
		this.materialCard2.Controls.Add(this.lblInitStatus);
		this.materialCard2.Controls.Add(this.label5);
		this.materialCard2.Controls.Add(this.materialLabel2);
		this.materialCard2.Controls.Add(this.btnInitWA);
		this.materialCard2.Depth = 0;
		this.materialCard2.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard2.Location = new System.Drawing.Point(17, 28);
		this.materialCard2.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard2.Name = "materialCard2";
		this.materialCard2.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard2.Size = new System.Drawing.Size(1024, 130);
		this.materialCard2.TabIndex = 24;
		this.lblInitStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblInitStatus.AutoSize = true;
		this.lblInitStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblInitStatus.Location = new System.Drawing.Point(893, 57);
		this.lblInitStatus.Name = "lblInitStatus";
		this.lblInitStatus.Size = new System.Drawing.Size(107, 17);
		this.lblInitStatus.TabIndex = 7;
		this.lblInitStatus.Text = "Not Initialised";
		this.label5.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label5.AutoSize = true;
		this.label5.Location = new System.Drawing.Point(831, 57);
		this.label5.Name = "label5";
		this.label5.Size = new System.Drawing.Size(48, 17);
		this.label5.TabIndex = 6;
		this.label5.Text = "Status";
		this.materialLabel2.AutoSize = true;
		this.materialLabel2.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel2.ForeColor = System.Drawing.Color.Black;
		this.materialLabel2.Location = new System.Drawing.Point(148, 33);
		this.materialLabel2.Name = "materialLabel2";
		this.materialLabel2.Size = new System.Drawing.Size(249, 18);
		this.materialLabel2.TabIndex = 2;
		this.materialLabel2.Text = "CLick bellow button to open browser";
		this.btnInitWA.AutoSize = false;
		this.btnInitWA.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.btnInitWA.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.btnInitWA.Depth = 0;
		this.btnInitWA.HighEmphasis = true;
		this.btnInitWA.Icon = null;
		this.btnInitWA.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.btnInitWA.Location = new System.Drawing.Point(148, 66);
		this.btnInitWA.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.btnInitWA.MouseState = MaterialSkin.MouseState.HOVER;
		this.btnInitWA.Name = "btnInitWA";
		this.btnInitWA.NoAccentTextColor = System.Drawing.Color.Empty;
		this.btnInitWA.Size = new System.Drawing.Size(247, 36);
		this.btnInitWA.TabIndex = 1;
		this.btnInitWA.Text = "Start";
		this.btnInitWA.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.btnInitWA.UseAccentColor = false;
		this.btnInitWA.UseVisualStyleBackColor = true;
		this.btnInitWA.Click += new System.EventHandler(btnInitWA_Click);
		this.materialCheckbox2.AutoSize = true;
		this.materialCheckbox2.Depth = 0;
		this.materialCheckbox2.Location = new System.Drawing.Point(431, 76);
		this.materialCheckbox2.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox2.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox2.Name = "materialCheckbox2";
		this.materialCheckbox2.ReadOnly = false;
		this.materialCheckbox2.Ripple = true;
		this.materialCheckbox2.Size = new System.Drawing.Size(125, 37);
		this.materialCheckbox2.TabIndex = 24;
		this.materialCheckbox2.Text = "Grab Images";
		this.materialCheckbox2.UseVisualStyleBackColor = true;
		this.materialCheckbox1.AutoSize = true;
		this.materialCheckbox1.Depth = 0;
		this.materialCheckbox1.Location = new System.Drawing.Point(151, 70);
		this.materialCheckbox1.Margin = new System.Windows.Forms.Padding(0);
		this.materialCheckbox1.MouseLocation = new System.Drawing.Point(-1, -1);
		this.materialCheckbox1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCheckbox1.Name = "materialCheckbox1";
		this.materialCheckbox1.ReadOnly = false;
		this.materialCheckbox1.Ripple = true;
		this.materialCheckbox1.Size = new System.Drawing.Size(130, 37);
		this.materialCheckbox1.TabIndex = 19;
		this.materialCheckbox1.Text = "Grab Email Id";
		this.materialCheckbox1.UseVisualStyleBackColor = true;
		this.materialButton2.AutoSize = false;
		this.materialButton2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton2.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton2.Depth = 0;
		this.materialButton2.HighEmphasis = true;
		this.materialButton2.Icon = HelloWhats.Properties.Resources.icons8_manual_24px;
		this.materialButton2.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton2.Location = new System.Drawing.Point(431, 133);
		this.materialButton2.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton2.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton2.Name = "materialButton2";
		this.materialButton2.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton2.Size = new System.Drawing.Size(247, 36);
		this.materialButton2.TabIndex = 15;
		this.materialButton2.Text = "Stop";
		this.materialButton2.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton2.UseAccentColor = false;
		this.materialButton2.UseVisualStyleBackColor = true;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.label1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label1.AutoSize = true;
		this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.label1.Location = new System.Drawing.Point(893, 78);
		this.label1.Name = "label1";
		this.label1.Size = new System.Drawing.Size(17, 17);
		this.label1.TabIndex = 17;
		this.label1.Text = "0";
		this.label2.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label2.AutoSize = true;
		this.label2.Location = new System.Drawing.Point(831, 76);
		this.label2.Name = "label2";
		this.label2.Size = new System.Drawing.Size(45, 17);
		this.label2.TabIndex = 16;
		this.label2.Text = "Count";
		this.lblRunStatus.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.lblRunStatus.AutoSize = true;
		this.lblRunStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.lblRunStatus.Location = new System.Drawing.Point(893, 44);
		this.lblRunStatus.Name = "lblRunStatus";
		this.lblRunStatus.Size = new System.Drawing.Size(107, 17);
		this.lblRunStatus.TabIndex = 14;
		this.lblRunStatus.Text = "Not Initialised";
		this.label7.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.label7.AutoSize = true;
		this.label7.Location = new System.Drawing.Point(831, 44);
		this.label7.Name = "label7";
		this.label7.Size = new System.Drawing.Size(48, 17);
		this.label7.TabIndex = 13;
		this.label7.Text = "Status";
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.ForeColor = System.Drawing.Color.Black;
		this.materialLabel1.Location = new System.Drawing.Point(148, 23);
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(522, 36);
		this.materialLabel1.TabIndex = 12;
		this.materialLabel1.Text = " use that window to search for businesses and when search results are shown\r\n click on the \"Start Grabing\" button to start the crawler.";
		this.materialCard3.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard3.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard3.Controls.Add(this.pictureBox2);
		this.materialCard3.Controls.Add(this.materialCheckbox2);
		this.materialCard3.Controls.Add(this.materialCheckbox1);
		this.materialCard3.Controls.Add(this.label1);
		this.materialCard3.Controls.Add(this.label2);
		this.materialCard3.Controls.Add(this.materialButton2);
		this.materialCard3.Controls.Add(this.lblRunStatus);
		this.materialCard3.Controls.Add(this.label7);
		this.materialCard3.Controls.Add(this.materialLabel1);
		this.materialCard3.Controls.Add(this.materialButton1);
		this.materialCard3.Depth = 0;
		this.materialCard3.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard3.Location = new System.Drawing.Point(17, 175);
		this.materialCard3.Margin = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard3.Name = "materialCard3";
		this.materialCard3.Padding = new System.Windows.Forms.Padding(13, 14, 13, 14);
		this.materialCard3.Size = new System.Drawing.Size(1024, 188);
		this.materialCard3.TabIndex = 25;
		this.materialButton1.AutoSize = false;
		this.materialButton1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton1.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton1.Depth = 0;
		this.materialButton1.HighEmphasis = true;
		this.materialButton1.Icon = HelloWhats.Properties.Resources.icons8_play_24px;
		this.materialButton1.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton1.Location = new System.Drawing.Point(148, 133);
		this.materialButton1.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton1.Name = "materialButton1";
		this.materialButton1.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton1.Size = new System.Drawing.Size(247, 36);
		this.materialButton1.TabIndex = 5;
		this.materialButton1.Text = "Start Grabbing";
		this.materialButton1.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton1.UseAccentColor = false;
		this.materialButton1.UseVisualStyleBackColor = true;
		this.materialButton1.Click += new System.EventHandler(materialButton1_Click);
		this.materialButton3.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton3.AutoSize = false;
		this.materialButton3.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton3.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton3.Depth = 0;
		this.materialButton3.HighEmphasis = true;
		this.materialButton3.Icon = HelloWhats.Properties.Resources.icons8_export_48px;
		this.materialButton3.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton3.Location = new System.Drawing.Point(721, 782);
		this.materialButton3.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton3.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton3.Name = "materialButton3";
		this.materialButton3.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton3.Size = new System.Drawing.Size(320, 36);
		this.materialButton3.TabIndex = 27;
		this.materialButton3.Text = "Export Excel";
		this.materialButton3.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton3.UseAccentColor = false;
		this.materialButton3.UseVisualStyleBackColor = true;
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click);
		this.pictureBox1.Image = HelloWhats.Properties.Resources.nn1;
		this.pictureBox1.Location = new System.Drawing.Point(21, 36);
		this.pictureBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox1.Name = "pictureBox1";
		this.pictureBox1.Size = new System.Drawing.Size(77, 78);
		this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox1.TabIndex = 9;
		this.pictureBox1.TabStop = false;
		this.pictureBox2.Image = HelloWhats.Properties.Resources.nn2;
		this.pictureBox2.Location = new System.Drawing.Point(21, 35);
		this.pictureBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
		this.pictureBox2.Name = "pictureBox2";
		this.pictureBox2.Size = new System.Drawing.Size(77, 78);
		this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
		this.pictureBox2.TabIndex = 25;
		this.pictureBox2.TabStop = false;
		this.materialButton4.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton4.AutoSize = false;
		this.materialButton4.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton4.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton4.Depth = 0;
		this.materialButton4.HighEmphasis = true;
		this.materialButton4.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton4.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton4.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton4.Location = new System.Drawing.Point(424, 782);
		this.materialButton4.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton4.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton4.Name = "materialButton4";
		this.materialButton4.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton4.Size = new System.Drawing.Size(271, 36);
		this.materialButton4.TabIndex = 34;
		this.materialButton4.Text = "Import numbers ";
		this.materialButton4.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton4.UseAccentColor = false;
		this.materialButton4.UseVisualStyleBackColor = true;
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click_1);
		this.materialButton5.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton5.AutoSize = false;
		this.materialButton5.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.materialButton5.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.materialButton5.Depth = 0;
		this.materialButton5.HighEmphasis = true;
		this.materialButton5.Icon = HelloWhats.Properties.Resources.icons8_import_48px;
		this.materialButton5.Image = HelloWhats.Properties.Resources.icons8_linking_24px;
		this.materialButton5.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
		this.materialButton5.Location = new System.Drawing.Point(52, 782);
		this.materialButton5.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.materialButton5.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialButton5.Name = "materialButton5";
		this.materialButton5.NoAccentTextColor = System.Drawing.Color.Empty;
		this.materialButton5.Size = new System.Drawing.Size(349, 36);
		this.materialButton5.TabIndex = 35;
		this.materialButton5.Text = "Export Numbers Only";
		this.materialButton5.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.materialButton5.UseAccentColor = false;
		this.materialButton5.UseVisualStyleBackColor = true;
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.Controls.Add(this.materialButton5);
		base.Controls.Add(this.materialButton4);
		base.Controls.Add(this.materialCard1);
		base.Controls.Add(this.materialCard2);
		base.Controls.Add(this.materialCard3);
		base.Controls.Add(this.materialButton3);
		base.Name = "OldClassic";
		base.Size = new System.Drawing.Size(1059, 873);
		base.Load += new System.EventHandler(OldClassic_Load);
		this.materialCard1.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)this.dataGridView1).EndInit();
		this.materialCard2.ResumeLayout(false);
		this.materialCard2.PerformLayout();
		this.materialCard3.ResumeLayout(false);
		this.materialCard3.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.pictureBox1).EndInit();
		((System.ComponentModel.ISupportInitialize)this.pictureBox2).EndInit();
		base.ResumeLayout(false);
	}
}

