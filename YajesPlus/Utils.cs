using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using YajesPlus.Alerts;
using YajesPlus.Model;
using YajesPlus.UI;
using YajesPlus.Models;
using WASender.Models;
using WASender;

namespace YajesPlus;

public static class Utils
{
	private static IWebDriver _driver;

	private static StatusNotifier _statusNotifierInstance;

	public static ColorSchemeenum? currentColorscheme;

	private static YajesBrowser _waSenderBrowser { get; set; }

	public static StatusNotifier statusNotifier
	{
		get
		{
			if (_statusNotifierInstance == null)
			{
				_statusNotifierInstance = new StatusNotifier();
			}
			return _statusNotifierInstance;
		}
		set
		{
			_statusNotifierInstance = value;
		}
	}

	/// <summary>The WhatsApp window the old code paths use. 1.0.23: when nothing else was set (or it was closed), this is
	/// the accounts container that keeps every saved account open (WhatsAppAccounts), so setting it to null no longer
	/// "disconnects" the other modules.</summary>
	public static YajesBrowser waSenderBrowser
	{
		get
		{
			YajesBrowser browser = _waSenderBrowser;
			if (browser != null && !browser.IsDisposed)
			{
				return browser;
			}
			return WhatsAppAccounts.Container;
		}
		set
		{
			_waSenderBrowser = value != null && value.IsAccountsContainer ? null : value;
		}
	}

	public static IWebDriver Driver
	{
		get
		{
			return _driver;
		}
		set
		{
			_driver = value;
		}
	}

	public static TabPage GetTabPageById(YajesBrowser browser, string id)
	{
		TabPage result = null;
		foreach (TabPage tabPage in browser.tabControl1.TabPages)
		{
			DataRow dataRow = (DataRow)tabPage.Tag;
			if (dataRow["ID"].ToString() == id)
			{
				result = tabPage;
			}
		}
		return result;
	}

	public static void showError(string messgae)
	{
		ToastHost host = ToastHost.Current;
		if (host != null && !host.IsDisposed)
		{
			host.Show(messgae, Alert.enmType.Error);
			return;
		}
		MessageBox.Show(messgae, Strings.Error, MessageBoxButtons.OK, MessageBoxIcon.Hand);
	}

	/// <summary>Chrome was updated and the driver no longer matches: fetch the matching driver in the background and say so in the app.</summary>
	public static void ChromeDriverOutOfDate()
	{
		if (!ChromeDriverProvisioner.RefreshInBackground(delegate(bool ok)
		{
			if (ok)
			{
				YajesForm.Toast("Chrome support is up to date. Start again.", "تم تحديث دعم Google Chrome. ابدأ من جديد.", "success");
			}
			else
			{
				YajesForm.Notice("Could not update Chrome support", "تعذّر تحديث دعم Google Chrome",
					"Check your internet connection, make sure Google Chrome is up to date, then start again.",
					"تحقق من اتصالك بالإنترنت وأن Google Chrome محدَّث، ثم ابدأ من جديد.");
			}
		}))
		{
			return;
		}
		YajesForm.Notice("Google Chrome was updated", "تم تحديث Google Chrome",
			"Yajes Plus is getting the matching Chrome support now. This takes about a minute. Start again when you see that it is ready.",
			"يجهّز ياجس بلس الآن ما يتوافق مع إصدار Google Chrome الجديد، ويستغرق ذلك نحو دقيقة. ابدأ من جديد عند ظهور رسالة الجاهزية.", "info");
	}

	/// <summary>The Chrome profile of this account is still held by another window or an earlier run that did not close.</summary>
	public static void ChromeProfileBusy()
	{
		_Config.KillChromeDriverProcess();
		YajesForm.Notice("This account is still open", "هذا الحساب ما زال مفتوحًا",
			"An earlier session of this WhatsApp account was still running and has now been closed. If Google Chrome is open with this account, close it, then start again.",
			"كانت جلسة سابقة لحساب واتساب هذا ما زالت تعمل وقد أُغلقت الآن. إن كان Google Chrome مفتوحًا بهذا الحساب فأغلقه، ثم ابدأ من جديد.");
	}

	public const string WebView2RuntimeMissingMessage = "Microsoft Edge WebView2 Runtime is not installed. Install it from https://go.microsoft.com/fwlink/p/?LinkId=2124703 and restart Yajes Plus.";

	private const string SecretDpapiPrefix = "dpapi:";

	public static string ProtectSecret(string value)
	{
		string text = value ?? "";
		if (text.Length == 0 || text.StartsWith(SecretDpapiPrefix, StringComparison.Ordinal))
		{
			return text;
		}
		try
		{
			byte[] encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser);
			return SecretDpapiPrefix + Convert.ToBase64String(encrypted);
		}
		catch (Exception ex)
		{
			LogError("Utils.ProtectSecret", ex);
			return text;
		}
	}

	public static string UnprotectSecret(string value)
	{
		string text = value ?? "";
		if (!text.StartsWith(SecretDpapiPrefix, StringComparison.Ordinal))
		{
			return text;
		}
		try
		{
			byte[] encrypted = Convert.FromBase64String(text.Substring(SecretDpapiPrefix.Length));
			byte[] decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
			return Encoding.UTF8.GetString(decrypted);
		}
		catch (Exception ex)
		{
			LogError("Utils.UnprotectSecret", ex);
			return "";
		}
	}

	public static void LogError(string source, Exception ex)
	{
		Logger logger = new Logger(source);
		logger.WriteLog(ex?.ToString() ?? "Unknown error");
		logger.Complete();
	}

	public static void WriteAllTextAtomic(string path, string content, Encoding encoding = null)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return;
		}
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrWhiteSpace(folder) && !Directory.Exists(folder))
		{
			Directory.CreateDirectory(folder);
		}
		Encoding effective = encoding ?? new UTF8Encoding(false);
		string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		File.WriteAllText(temp, content ?? "", effective);
		try
		{
			if (File.Exists(path))
			{
				File.Replace(temp, path, null);
			}
			else
			{
				File.Move(temp, path);
			}
		}
		catch (Exception)
		{
			try
			{
				File.Copy(temp, path, true);
			}
			finally
			{
				try
				{
					File.Delete(temp);
				}
				catch (Exception)
				{
				}
			}
		}
	}

	public static bool EnsureWebView2Runtime()
	{
		try
		{
			if (!string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()))
			{
				return true;
			}
		}
		catch (WebView2RuntimeNotFoundException)
		{
		}
		catch (Exception ex)
		{
			LogError("WebView2", ex);
			showError(ex.Message);
			return false;
		}
		showError(WebView2RuntimeMissingMessage);
		return false;
	}

	public static bool isWaLoaded(IWebDriver driver)
	{
		try
		{
			if (AutomationCommon.IsElementPresent(By.ClassName("_1XkO3"), driver))
			{
				return true;
			}
		}
		catch (Exception)
		{
			throw;
		}
		try
		{
			if (AutomationCommon.IsElementPresent(By.ClassName("_1jJ70"), driver))
			{
				return true;
			}
		}
		catch (Exception)
		{
			throw;
		}
		try
		{
			if (AutomationCommon.IsElementPresent(By.ClassName("_aigu"), driver))
			{
				return true;
			}
		}
		catch (Exception)
		{
			throw;
		}
		try
		{
			if (WAPIHelper.isWaInited(driver))
			{
				return true;
			}
		}
		catch (Exception)
		{
			throw;
		}
		return false;
	}

	public static string sanitizeNumber(string number)
	{
		return number.Replace(" ", "").Replace(Environment.NewLine, "").Replace("+", "")
			.Trim()
			.Replace("-", "");
	}

	public static WebView2 GetWebViewById(YajesBrowser browser, string id)
	{
		if (browser == null)
		{
			return null;
		}
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			return browser.singleMainUC.webView21;
		}
		WebView2 result = null;
		foreach (TabPage tabPage in browser.tabControl1.TabPages)
		{
			DataRow dataRow = tabPage.Tag as DataRow;
			if (dataRow != null && dataRow["ID"].ToString() == id)
			{
				result = FindNamedControl<WebView2>(tabPage, "webView21");
			}
		}
		return result;
	}

	public static string sanitizeFileName(string currentName)
	{
		string text = currentName.Replace("/", "_").Replace("\\", "");
		return currentName.Replace("/", "_").Replace("\\", "");
	}

	public static bool IsValidEmail(string emailId)
	{
		EmailAddressAttribute emailAddressAttribute = new EmailAddressAttribute();
		bool flag = emailAddressAttribute.IsValid(emailId);
		if (flag)
		{
			if (Regex.IsMatch(emailId, "\\A(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*@(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?)\\Z", RegexOptions.IgnoreCase))
			{
				if (emailId.Contains("\\") || emailId.Contains("~") || emailId.Contains("^") || emailId.Contains("`") || emailId.Contains("#") || emailId.Contains("!") || emailId.Contains("%") || emailId.Contains("//") || emailId.Contains("|") || emailId.Contains("*") || emailId.Contains("{") || emailId.Contains("}") || emailId.Length > 100)
				{
					return false;
				}
				return true;
			}
			return false;
		}
		return flag;
	}

	public static string Base64Encode(string plainText)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(plainText);
		return Convert.ToBase64String(bytes);
	}

	public static string Base64Decode(string base64EncodedData)
	{
		byte[] bytes = Convert.FromBase64String(base64EncodedData);
		return Encoding.UTF8.GetString(bytes);
	}

	public static MainUC GetMainUCId(YajesBrowser browser, string id)
	{
		if (browser == null)
		{
			return null;
		}
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			return browser.singleMainUC;
		}
		MainUC result = null;
		foreach (TabPage tabPage in browser.tabControl1.TabPages)
		{
			DataRow dataRow = tabPage.Tag as DataRow;
			if (dataRow != null && dataRow["ID"].ToString() == id)
			{
				result = FindNamedControl<MainUC>(tabPage, "MainUC");
			}
		}
		return result;
	}

	public static WebView2 GetActiveWebView(YajesBrowser browser)
	{
		if (browser == null)
		{
			return null;
		}
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			return browser.singleMainUC.webView21;
		}
		TabPage selectedTab = browser.tabControl1.SelectedTab;
		if (selectedTab == null)
		{
			return null;
		}
		return FindNamedControl<WebView2>(selectedTab, "webView21");
	}

	private static T FindNamedControl<T>(Control parent, string name) where T : Control
	{
		Control[] array = parent.Controls.Find(name, searchAllChildren: true);
		if (array.Length == 0)
		{
			return null;
		}
		return array[0] as T;
	}

	public static void SetDriver()
	{
		if (_driver == null)
		{
			ChromeDriverService chromeDriverService = ChromeDriverService.CreateDefaultService(ChromeDriverProvisioner.EnsureDriverFolder());
			chromeDriverService.HideCommandPromptWindow = true;
			_driver = new ChromeDriver(chromeDriverService, Config.GetChromeOptions());
			try
			{
#if STORE_EDITION
				_driver.Url = "about:blank";
#else
				_driver.Url = "https://web.whatsapp.com";
#endif
			}
			catch (Exception)
			{
			}
		}
	}

	public static void showAlert(string message, Alert.enmType alertType)
	{
		ToastHost host = ToastHost.Current;
		if (host != null && !host.IsDisposed)
		{
			host.Show(message, alertType);
			return;
		}
		Alert alert = new Alert();
		alert.showAlert(message, alertType);
	}

	public static string ExtractBetweenTwoStrings(string FullText, string StartString, string EndString, bool IncludeStartString, bool IncludeEndString)
	{
		try
		{
			int num = FullText.IndexOf(StartString) + StartString.Length;
			int num2 = FullText.IndexOf(EndString, num);
			return (IncludeStartString ? StartString : "") + FullText.Substring(num, num2 - num) + (IncludeEndString ? EndString : "");
		}
		catch (Exception ex)
		{
			return ex.ToString();
		}
	}

	public static int getRandom(int min, int max)
	{
		try
		{
			return new Random().Next(min, max);
		}
		catch (Exception)
		{
			return min;
		}
	}

	public static string SanitizeNumber(this string number)
	{
		number = number.Replace("+", "");
		number = number.Replace(" ", "");
		number = number.Replace(",", "");
		number = number.Replace("-", "");
		number = number.Replace("(", "");
		number = number.Replace(")", "");
		number = Regex.Replace(number, "[^a-zA-Z0-9_.@]+", "", RegexOptions.Compiled);
		return number;
	}

	public static string exactDatetime()
	{
		DateTime now = DateTime.Now;
		return now.Year + "-" + now.Month + "-" + now.Day + " " + now.Hour + ":" + now.Minute + ":" + now.Second;
	}

	public static void setTooltiop(Control control, string caption)
	{
		ToolTip toolTip = new ToolTip();
		toolTip.BackColor = Color.Black;
		toolTip.ForeColor = Color.Wheat;
		toolTip.SetToolTip(control, caption);
	}

	public static void selectFileForMessage(MaterialListView lstView)
	{
		OpenFileDialog openFileDialog = DialogHelper.Prepare(new OpenFileDialog());
		openFileDialog.Title = Strings.SelectExcel;
		openFileDialog.DefaultExt = "";
		openFileDialog.Multiselect = false;
		if (openFileDialog.ShowDialog() == DialogResult.OK)
		{
			string fileName = openFileDialog.FileName;
			string[] items = new string[2] { fileName, "[No Caption]" };
			ListViewItem value = new ListViewItem(items);
			lstView.Items.Add(value);
		}
	}

	public static string getatachmenttype(string type)
	{
		string result = "";
		if (type == StaticMethods.media)
		{
			result = Strings.Media;
		}
		else if (type == StaticMethods.location)
		{
			result = Strings.Location;
		}
		else if (type == StaticMethods.contact)
		{
			result = Strings.Contact;
		}
		else if (type == StaticMethods.audio)
		{
			result = Strings.Audio;
		}
		else if (type == StaticMethods.sticker)
		{
			result = Strings.Sticker;
		}
		else if (type == StaticMethods.videoNote)
		{
			result = Strings.VideoNote;
		}
		return result;
	}

	public static void selectFileForMessage(DataGridView lstView, string fileType = "")
	{
		OpenFileDialog openFileDialog = DialogHelper.Prepare(new OpenFileDialog());
		openFileDialog.DefaultExt = "";
		openFileDialog.Multiselect = true;
		if (!(fileType == ""))
		{
			if (fileType == StaticMethods.audio)
			{
				openFileDialog.Filter = "Audio Files (*.ogg, *.mp3)| *.ogg;*.mp3";
			}
			else if (fileType == StaticMethods.sticker)
			{
				openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.tif;*.webp";
			}
			else if (fileType == StaticMethods.videoNote)
			{
				openFileDialog.Filter = "Video Files|*.mp4;";
			}
		}
		if (openFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		string[] fileNames = openFileDialog.FileNames;
		foreach (string text in fileNames)
		{
			long length = new FileInfo(text).Length;
			double num = (float)length / 1024f / 1024f;
			if (num > 12.0)
			{
				MessageBox.Show(Strings.YouraretryingtosendLargefile, Strings.Warning, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
			FilesModel filesModel = new FilesModel();
			filesModel.Id = Guid.NewGuid().ToString();
			filesModel.filePath = text;
			filesModel.attachWithMainMessage = false;
			if (fileType == "")
			{
				filesModel.type = StaticMethods.media;
				filesModel.Caption = "";
				lstView.Rows.Add(getatachmenttype(StaticMethods.media), text, "");
			}
			else if (fileType == StaticMethods.audio)
			{
				filesModel.type = fileType;
				filesModel.Caption = "";
				lstView.Rows.Add(getatachmenttype(fileType), text, "");
			}
			else if (fileType == StaticMethods.sticker)
			{
				filesModel.type = fileType;
				filesModel.Caption = "";
				lstView.Rows.Add(getatachmenttype(fileType), text, "");
			}
			else if (fileType == StaticMethods.videoNote)
			{
				filesModel.type = fileType;
				filesModel.Caption = "";
				lstView.Rows.Add(getatachmenttype(fileType), text, "");
			}
			lstView.Rows[lstView.Rows.Count - 2].Tag = filesModel;
		}
	}

	public static void removeListViewItem(KeyEventArgs e, MaterialListView lstView)
	{
		if (e.KeyCode != System.Windows.Forms.Keys.Delete)
		{
			return;
		}
		List<ListViewItem> list = new List<ListViewItem>();
		foreach (ListViewItem selectedItem in lstView.SelectedItems)
		{
			list.Add(selectedItem);
		}
		foreach (ListViewItem item in list)
		{
			lstView.Items.Remove(item);
		}
	}

	public static MaterialSkinManager SetColorScheme(MaterialSkinManager materialSkinManager, MaterialForm materialForm, ColorSchemeenum? colorSchemeenum = null)
	{
		currentColorscheme = colorSchemeenum;
		materialSkinManager = MaterialSkinManager.Instance;
		materialSkinManager.AddFormToManage(materialForm);
		ColorScheme scheme;
		MaterialSkinManager.Themes theme;
		if (!colorSchemeenum.HasValue)
		{
			theme = MaterialSkinManager.Themes.LIGHT;
			scheme = new ColorScheme(Primary.Indigo700, Primary.Indigo900, Primary.Indigo300, Accent.Blue200, TextShade.BLACK);
		}
		else if (colorSchemeenum == ColorSchemeenum.Green)
		{
			theme = MaterialSkinManager.Themes.LIGHT;
			scheme = new ColorScheme(Primary.Green700, Primary.Green900, Primary.Green300, Accent.LightGreen200, TextShade.BLACK);
		}
		else
		{
			theme = MaterialSkinManager.Themes.DARK;
			scheme = colorSchemeenum switch
			{
				ColorSchemeenum.Red => new ColorScheme(Primary.Red700, Primary.Red400, Primary.Red900, Accent.Red700, TextShade.WHITE),
				ColorSchemeenum.Amber => new ColorScheme(Primary.Amber700, Primary.Amber400, Primary.Amber900, Accent.Amber700, TextShade.WHITE),
				ColorSchemeenum.Blue => new ColorScheme(Primary.Blue700, Primary.Blue400, Primary.Blue900, Accent.Blue700, TextShade.WHITE),
				ColorSchemeenum.BlueGrey => new ColorScheme(Primary.BlueGrey700, Primary.BlueGrey400, Primary.BlueGrey900, Accent.Blue700, TextShade.WHITE),
				ColorSchemeenum.Brown => new ColorScheme(Primary.Brown700, Primary.Brown400, Primary.Brown900, Accent.Blue700, TextShade.WHITE),
				ColorSchemeenum.Cyan => new ColorScheme(Primary.Cyan700, Primary.Cyan400, Primary.Cyan900, Accent.Cyan700, TextShade.WHITE),
				ColorSchemeenum.DeepOrange => new ColorScheme(Primary.DeepOrange700, Primary.DeepOrange400, Primary.DeepOrange900, Accent.DeepOrange700, TextShade.WHITE),
				ColorSchemeenum.DeepPurple => new ColorScheme(Primary.DeepPurple700, Primary.DeepPurple400, Primary.DeepPurple900, Accent.DeepPurple700, TextShade.WHITE),
				ColorSchemeenum.Grey => new ColorScheme(Primary.Grey700, Primary.Grey400, Primary.Grey900, Accent.Blue700, TextShade.WHITE),
				ColorSchemeenum.Indigo => new ColorScheme(Primary.Indigo700, Primary.Indigo400, Primary.Indigo900, Accent.Indigo700, TextShade.WHITE),
				ColorSchemeenum.LightBlue => new ColorScheme(Primary.LightBlue700, Primary.LightBlue400, Primary.LightBlue900, Accent.LightBlue700, TextShade.WHITE),
				ColorSchemeenum.Lime => new ColorScheme(Primary.Lime700, Primary.Lime400, Primary.Lime900, Accent.Lime700, TextShade.WHITE),
				ColorSchemeenum.Orange => new ColorScheme(Primary.Orange700, Primary.Orange400, Primary.Orange900, Accent.Orange700, TextShade.WHITE),
				ColorSchemeenum.Pink => new ColorScheme(Primary.Pink700, Primary.Pink400, Primary.Pink900, Accent.Pink700, TextShade.WHITE),
				ColorSchemeenum.Purple => new ColorScheme(Primary.Purple700, Primary.Purple400, Primary.Purple900, Accent.Purple700, TextShade.WHITE),
				ColorSchemeenum.Teal => new ColorScheme(Primary.Teal700, Primary.Teal400, Primary.Teal900, Accent.Teal700, TextShade.WHITE),
				ColorSchemeenum.Yellow => new ColorScheme(Primary.Yellow700, Primary.Yellow400, Primary.Yellow900, Accent.Yellow700, TextShade.WHITE),
				_ => new ColorScheme(Primary.Indigo700, Primary.Indigo400, Primary.Indigo900, Accent.Indigo700, TextShade.WHITE),
			};
		}
		materialSkinManager.Theme = theme;
		materialSkinManager.ColorScheme = scheme;
		return materialSkinManager;
	}

	public static void ApplyBranding(Form form, string titleSuffix = null)
	{
		form.Text = string.IsNullOrWhiteSpace(titleSuffix) ? Strings.AppTitle : (Strings.AppTitle + " " + titleSuffix);
		form.Icon = Strings.AppIcon;
	}
}

public static class DialogHelper
{
	public static string StartFolder { get; } = GetStartFolder();

	private static string GetStartFolder()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
		if (Directory.Exists(text))
		{
			return text;
		}
		string text2 = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
		if (Directory.Exists(text2))
		{
			return text2;
		}
		string text3 = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
		if (Directory.Exists(text3))
		{
			return text3;
		}
		return "";
	}

	public static T Prepare<T>(T dialog) where T : System.Windows.Forms.FileDialog
	{
		if (dialog != null && !string.IsNullOrEmpty(StartFolder))
		{
			dialog.InitialDirectory = StartFolder;
		}
		return dialog;
	}
}

