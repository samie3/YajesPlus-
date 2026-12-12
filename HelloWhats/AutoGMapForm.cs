using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using OfficeOpenXml;
using WASender;
using WASender.Models;
using HelloWhats.Models;
using MaterialSkin;
using MaterialSkin.Controls;

namespace HelloWhats;

public class AutoGMapForm : MaterialForm
{
    private readonly WaSenderForm waSenderForm;
    private MaterialSkinManager materialSkinManager;
    private IContainer components;
    private MaterialMultiLineTextBox2 txtSearchTerms;
    private MaterialButton btnStart;
    private MaterialButton btnOpenFolder;
    private MaterialProgressBar progressBar;
    private Label lblStatus;
    private Label lblProgress;
    private IWebDriver driver;
    private List<GMapModel> allResults;
    private string lastExportPath;
    private bool isStop;

    public AutoGMapForm(WaSenderForm _waSenderForm, string autoSearch = null)
    {
        waSenderForm = _waSenderForm;
        InitializeComponent();
        base.Icon = Strings.AppIcon;
        Text = "GMap Auto Extractor";
        allResults = new List<GMapModel>();
        base.FormClosing += AutoGMapForm_FormClosing;
        if (!string.IsNullOrEmpty(autoSearch))
        {
            txtSearchTerms.Text = autoSearch;
            Shown += (_, _) => BtnStart_Click(null, null);
        }
    }

    private void AutoGMapForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        isStop = true;
        try { driver?.Quit(); } catch { }
        try { driver?.Dispose(); } catch { }
        waSenderForm.formReturn(success: true);
    }

    private void InitializeComponent()
    {
        components = new Container();
        materialSkinManager = MaterialSkinManager.Instance;
        materialSkinManager.AddFormToManage(this);
        materialSkinManager.Theme = MaterialSkinManager.Themes.LIGHT;
        materialSkinManager.ColorScheme = new ColorScheme(Primary.Indigo500, Primary.Indigo700, Primary.Indigo200, Accent.Blue400, TextShade.WHITE);

        Size = new Size(700, 520);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        lblStatus = new Label { Text = "Paste search terms below (one per line)", Location = new Point(16, 80), Size = new Size(650, 20), ForeColor = Color.Gray };

        txtSearchTerms = new MaterialMultiLineTextBox2 { Location = new Point(16, 105), Size = new Size(650, 200), Text = "pizza in New York\n" };

        btnStart = new MaterialButton { Text = "START AUTO EXTRACT", Location = new Point(16, 320), Size = new Size(200, 36), AutoSize = false };
        btnStart.Click += BtnStart_Click;

        btnOpenFolder = new MaterialButton { Text = "OPEN FOLDER", Location = new Point(232, 320), Size = new Size(150, 36), AutoSize = false, Enabled = false };
        btnOpenFolder.Click += (_, _) =>
        {
            string path = string.IsNullOrEmpty(lastExportPath) ? Config.GetTempFolderPath() : Path.GetDirectoryName(lastExportPath);
            System.Diagnostics.Process.Start("explorer.exe", path);
        };

        lblProgress = new Label { Text = "", Location = new Point(16, 370), Size = new Size(650, 20), ForeColor = Color.DimGray };

        progressBar = new MaterialProgressBar { Location = new Point(16, 395), Size = new Size(650, 8), Style = ProgressBarStyle.Continuous };

        Controls.Add(lblStatus);
        Controls.Add(txtSearchTerms);
        Controls.Add(btnStart);
        Controls.Add(btnOpenFolder);
        Controls.Add(lblProgress);
        Controls.Add(progressBar);
    }

    private void BtnStart_Click(object sender, EventArgs e)
    {
        string[] terms = txtSearchTerms.Text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).Where(t => t.Length > 0).ToArray();
        if (terms.Length == 0) { Utils.showError("Enter at least one search term."); return; }

        btnStart.Enabled = false;
        btnOpenFolder.Enabled = false;
        allResults.Clear();
        progressBar.Value = 0;
        isStop = false;

        BackgroundWorker worker = new BackgroundWorker { WorkerReportsProgress = true, WorkerSupportsCancellation = true };
        worker.DoWork += Worker_DoWork;
        worker.ProgressChanged += Worker_ProgressChanged;
        worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
        worker.RunWorkerAsync(terms);
    }

    private void Worker_DoWork(object sender, DoWorkEventArgs e)
    {
        BackgroundWorker bgWorker = (BackgroundWorker)sender;
        string[] terms = (string[])e.Argument;
        List<GMapModel> results = new List<GMapModel>();

        ChromeDriverService service = ChromeDriverService.CreateDefaultService(ChromeDriverProvisioner.EnsureDriverFolder());
        service.HideCommandPromptWindow = true;

        try
        {
            driver = new ChromeDriver(service, Config.GetChromeOptionsGMAP());
        }
        catch (Exception ex)
        {
            e.Result = results;
            Utils.LogError("AutoGMapForm", ex);
            Utils.showError(Strings.IsRTL() ? "تعذر بدء Chrome. أغلق نوافذ Chrome الأخرى وحاول مرة أخرى." : "Chrome could not start. Close other Chrome windows and try again.");
            return;
        }

        try
        {
            for (int t = 0; t < terms.Length; t++)
            {
                if (isStop) break;
                string term = terms[t];
                bgWorker.ReportProgress((t * 100) / terms.Length, $"[{t + 1}/{terms.Length}] Searching: {term}");

                try
                {
                    string url = "https://www.google.com/search?q=" + term + "&tbm=lcl&hl=en";
                    driver.Navigate().GoToUrl(url);
                    Thread.Sleep(3000);

                    IJavaScriptExecutor js = (IJavaScriptExecutor)driver;
                    js.ExecuteScript("function getElementByXpath(path) { return document.evaluate(path, document, null, XPathResult.FIRST_ORDERED_NODE_TYPE, null).singleNodeValue; }");

                    bool hasNextPage = true;
                    while (hasNextPage && !isStop)
                    {
                        ReadOnlyCollection<IWebElement> resultItems = driver.FindElements(By.XPath(XPathStore.GMap_Result));
                        ArrayList latList = new ArrayList();
                        ArrayList lngList = new ArrayList();

                        try
                        {
                            ReadOnlyCollection<IWebElement> latLngElements = driver.FindElements(By.CssSelector("div.rllt__mi"));
                            for (int i = 0; i < latLngElements.Count; i++)
                            {
                                try
                                {
                                    latList.Add(latLngElements[i].GetAttribute("data-lat"));
                                    lngList.Add(latLngElements[i].GetAttribute("data-lng"));
                                }
                                catch { }
                            }
                        }
                        catch { }

                        int idx = 0;
                        foreach (IWebElement item in resultItems)
                        {
                            if (isStop) break;

                            GMapModel model = new GMapModel();
                            try
                            {
                                // Click result to open detail panel
                                try
                                {
                                    new Actions(driver).MoveToElement(item.FindElement(By.CssSelector("a.rllt__link"))).Click().Perform();
                                }
                                catch
                                {
                                    try
                                    {
                                        new Actions(driver).MoveToElement(item.FindElement(By.CssSelector("div.QU77pf"))).Click().Perform();
                                    }
                                    catch { }
                                    try
                                    {
                                        new Actions(driver).MoveToElement(item.FindElement(By.CssSelector("div.uMdZh"))).Click().Perform();
                                        Thread.Sleep(1000);
                                        item.Click();
                                    }
                                    catch { continue; }
                                }

                                Thread.Sleep(3000);

                                // Wait for selected state
                                int waitCount = 0;
                                while (driver.FindElements(By.CssSelector("div.rllt__local-item-selected")).Count <= 0)
                                {
                                    if (waitCount >= 4) break;
                                    try { waitCount++; item.Click(); } catch { }
                                    Thread.Sleep(3000);
                                }

                                // Get lat/lng
                                if (latList.Count > idx)
                                {
                                    model.latitude = (string)latList[idx];
                                    model.longitude = (string)lngList[idx];
                                }

                                // Wait for popup
                                bool popupOpen = false;
                                try { popupOpen = driver.FindElement(By.CssSelector("div[jsname='qUvFee']")).Displayed; } catch { }
                                if (!popupOpen)
                                {
                                    Thread.Sleep(3000);
                                    try { popupOpen = driver.FindElement(By.CssSelector("div[jsname='qUvFee']")).Displayed; } catch { }
                                    if (!popupOpen) { idx++; continue; }
                                }

                                ReadOnlyCollection<IWebElement> detailPanels = driver.FindElements(By.CssSelector("div.xpdopen"));
                                if (detailPanels.Count > 0)
                                {
                                    // Extract using XPathStore selectors
                                    By heading = By.XPath(XPathStore.GMap_Heading);
                                    By phone = By.XPath(XPathStore.GMap_MobileNumber);
                                    By address = By.XPath(XPathStore.GMap_Address);
                                    By website = By.XPath("//a[contains(@class,'mI8Pwc')] | //a[contains(@class,'n1obkb')]");
                                    By plusCode = By.XPath(XPathStore.GMap_PlusCode);
                                    By rating = By.XPath(XPathStore.GMap_Rating);
                                    By rating2 = By.XPath(XPathStore.GMap_RatingSecond);
                                    By header = By.XPath(XPathStore.GMap_Header);
                                    By reviews = By.XPath(XPathStore.GMap_ReviewCount);
                                    By reviews2 = By.XPath(XPathStore.GMap_ReviewCountSecond);
                                    By category = By.XPath(XPathStore.GMap_Catagory);
                                    By closingHours = By.XPath(XPathStore.GMap_ClosingHours);

                                    AutomationCommon.WaitUntilElementVisible(driver, heading, 5);
                                    model.Name = GetString(heading);

                                    string phoneText = GetString(phone);
                                    if (phoneText.StartsWith("0")) phoneText = phoneText.Substring(1);
                                    phoneText = phoneText.Replace(" ", "").Replace("(", "").Replace(")", "").Replace("+", "").Replace("-", "");
                                    model.mobilenumber = phoneText;

                                    model.address = GetString(address);
                                    model.website = GetAttributeMulti(website, "href");
                                    model.PlusCode = GetString(plusCode);
                                    model.rating = GetString(rating);
                                    if (string.IsNullOrEmpty(model.rating)) model.rating = GetString(rating2);
                                    model.reviewCount = GetString(reviews);
                                    if (string.IsNullOrEmpty(model.reviewCount)) model.reviewCount = GetString(reviews2);
                                    model.category = GetString(category);

                                    try
                                    {
                                        if (detailPanels[0].FindElements(By.CssSelector("span.BTP3Ac")).Count > 0)
                                        {
                                            detailPanels[0].FindElement(By.CssSelector("span.BTP3Ac")).Click();
                                            string hours = detailPanels[0].FindElement(By.XPath("//table[contains(@class,'WgFkxc')]")).Text;
                                            model.closingHour = hours.Replace("\r\n", " ");
                                        }
                                    }
                                    catch { }

                                    // Social profiles
                                    try
                                    {
                                        var socialLinks = driver.FindElements(By.CssSelector("g-link"));
                                        foreach (var link in socialLinks)
                                        {
                                            string text = link.Text;
                                            string href = link.FindElement(By.CssSelector("a")).GetAttribute("href");
                                            if (text.Equals("Instagram")) model.instagramprofile = href;
                                            else if (text.Equals("Facebook")) model.facebookprofile = href;
                                            else if (text.Equals("LinkedIn")) model.linkedinprofile = href;
                                            else if (text.Equals("Twitter")) model.twitterprofile = href;
                                        }
                                    }
                                    catch { }

                                    model.Logged = false;
                                    if (!results.Any(x => x.Name == model.Name && x.mobilenumber == model.mobilenumber))
                                    {
                                        results.Add(model);
                                        bgWorker.ReportProgress(((t + 1) * 100) / terms.Length, $"[{results.Count}] {model.Name}");
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                try { } catch { }
                            }
                            idx++;
                        }

                        // Next page
                        try
                        {
                            ReadOnlyCollection<IWebElement> nextBtn = driver.FindElements(By.CssSelector("a#pnnext"));
                            if (nextBtn.Count > 0)
                            {
                                nextBtn[0].Click();
                                Thread.Sleep(3000);
                            }
                            else
                            {
                                hasNextPage = false;
                            }
                        }
                        catch { hasNextPage = false; }
                    }
                }
                catch (Exception ex)
                {
                    bgWorker.ReportProgress(((t + 1) * 100) / terms.Length, $"Error: {ex.Message}");
                }
            }
            e.Result = results;
        }
        finally
        {
            try { driver.Quit(); } catch { }
            try { driver.Dispose(); } catch { }
        }
    }

    private string GetString(By by)
    {
        try
        {
            if (AutomationCommon.IsElementPresent(by, driver))
                return driver.FindElement(by).Text;
        }
        catch { }
        return "";
    }

    private string GetAttributeMulti(By by, string attr)
    {
        try
        {
            if (AutomationCommon.IsElementPresent(by, driver))
            {
                ReadOnlyCollection<IWebElement> elements = driver.FindElements(by);
                foreach (var el in elements)
                {
                    string val = el.GetAttribute(attr);
                    if (!string.IsNullOrEmpty(val) && !val.Contains("google"))
                        return val;
                }
            }
        }
        catch { }
        return "";
    }

    private void Worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
    {
        progressBar.Value = Math.Min(e.ProgressPercentage, 100);
        if (e.UserState is string msg) lblProgress.Text = msg;
    }

    private void Worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
    {
        if (e.Result is List<GMapModel> results && results.Count > 0)
        {
            allResults = results;
            string filePath = Path.Combine(Config.GetTempFolderPath(), "GMapData_Auto_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx");

            try
            {
                string template = Path.Combine(Application.StartupPath, "ChatListTemplate.xlsx");
                if (!File.Exists(template)) template = "ChatListTemplate.xlsx";
                File.Copy(template, filePath, overwrite: true);

                FileInfo fi = new FileInfo(filePath);
                ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                using (ExcelPackage pkg = new ExcelPackage(fi))
                {
                    ExcelWorksheet ws = pkg.Workbook.Worksheets[0];
                    ws.Cells[1, 1].Value = "Name"; ws.Cells[1, 2].Value = "Phone";
                    ws.Cells[1, 3].Value = "Reviews"; ws.Cells[1, 4].Value = "Rating";
                    ws.Cells[1, 5].Value = "Category"; ws.Cells[1, 6].Value = "Address";
                    ws.Cells[1, 7].Value = "Website"; ws.Cells[1, 8].Value = "PlusCode";
                    ws.Cells[1, 9].Value = "Closing Hours"; ws.Cells[1, 10].Value = "Latitude";
                    ws.Cells[1, 11].Value = "Longitude"; ws.Cells[1, 12].Value = "Instagram";
                    ws.Cells[1, 13].Value = "Facebook"; ws.Cells[1, 14].Value = "LinkedIn";
                    ws.Cells[1, 15].Value = "Twitter";

                    for (int i = 0; i < results.Count; i++)
                    {
                        ws.Cells[i + 2, 1].Value = results[i].Name;
                        ws.Cells[i + 2, 2].Value = results[i].mobilenumber;
                        ws.Cells[i + 2, 3].Value = results[i].reviewCount;
                        ws.Cells[i + 2, 4].Value = results[i].rating;
                        ws.Cells[i + 2, 5].Value = results[i].category;
                        ws.Cells[i + 2, 6].Value = results[i].address;
                        ws.Cells[i + 2, 7].Value = results[i].website;
                        ws.Cells[i + 2, 8].Value = results[i].PlusCode;
                        ws.Cells[i + 2, 9].Value = results[i].closingHour;
                        ws.Cells[i + 2, 10].Value = results[i].latitude;
                        ws.Cells[i + 2, 11].Value = results[i].longitude;
                        ws.Cells[i + 2, 12].Value = results[i].instagramprofile;
                        ws.Cells[i + 2, 13].Value = results[i].facebookprofile;
                        ws.Cells[i + 2, 14].Value = results[i].linkedinprofile;
                        ws.Cells[i + 2, 15].Value = results[i].twitterprofile;
                    }
                    pkg.Save();
                }
                lastExportPath = filePath;
                lblStatus.Text = $"Done! {results.Count} businesses exported.";
                lblStatus.ForeColor = Color.Green;
                btnOpenFolder.Enabled = true;
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Export error: " + ex.Message;
                lblStatus.ForeColor = Color.Red;
            }
        }
        else
        {
            lblStatus.Text = "No results found.";
            lblStatus.ForeColor = Color.OrangeRed;
        }
        progressBar.Value = 100;
        btnStart.Enabled = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }
}

