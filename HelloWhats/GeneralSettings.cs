using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.VisualBasic;
using Microsoft.Win32;
using Newtonsoft.Json;
using HelloWhats.Models;
using WASender.Models;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;
using HelloWhats.UI;

namespace HelloWhats;

public class GeneralSettings : MyMaterialPopOp
{
	private WaSenderForm waSenderForm;

	private GeneralSettingsModel generalSettingsModel;

	private Progressbar pgbar;

	private IContainer components;

	private Panel materialCard1;

	private Label lblChromeFolder;

	private TextBox txtChromePath;

	private Button btnSave;

	private Button btnCancel;

	private Button materialButton2;

	private Panel materialCard2;

	private Button materialButton5;

	private Button materialButton4;

	private Button materialButton3;

	private Button materialButton6;

	private Button materialButton7;

	private Button materialButton10;

	private Label materialLabel1;

	private ComboBox materialComboBox1;

	private TabControl materialTabControl1;

	private TabPage tabPage1;

	private TabPage tabPage2;

	private Panel materialCard3;

	private CheckBox materialCheckbox2;

	private CheckBox materialCheckbox3;

	private TabPage tabPage3;

	private TabPage tabPage4;

	private Panel materialCard4;

	private Button materialButton8;

	private TextBox materialMaskedTextBox1;

	private Label materialLabel2;

	private Button materialButton9;

	private ComboBox materialComboBox2;

	private Label materialLabel3;

	private TabPage tabPage5;

	private Panel materialCard5;

	private Label materialLabel4;

	private ComboBox materialComboBox3;

	private Panel cardBrowserDriver;

	private Panel cardBlockList;

	private Panel cardMapsScroll;

	private Panel cardClearFiles;

	private Panel cardAbout;

	public GeneralSettings(WaSenderForm _waSenderForm)
	{
		waSenderForm = _waSenderForm;
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
		initLanguages();
	}

	public GeneralSettings()
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		init();
		initLanguages();
	}

	private void initLanguages()
	{
		Text = "Settings";
		materialButton2.Text = "Open block list";
		btnSave.Text = Strings.Save;
		btnCancel.Text = Strings.Cancel;
		materialButton6.Text = Strings.CheckforInternalUpdate;
		materialButton5.Text = "Close all WhatsApp browser windows";
		materialButton3.Text = "Clear browser profile files";
		materialButton4.Text = "Clear app cache files";
		lblChromeFolder.Text = "Chrome folder (optional)";
		materialButton7.Text = Strings.AboutLicence;
		materialButton10.Text = "Update Chrome driver";
		materialCheckbox2.Text = "Turn off link previews in messages";
		materialCheckbox3.Text = "Skip numbers that are not on WhatsApp (checked first)";
		materialLabel1.Text = "Browser to use";
		tabPage1.Text = "Browser";
		tabPage2.Text = "Sending";
		tabPage3.Text = "Google Maps";
		tabPage4.Text = "Advanced";
		materialLabel3.Text = "Google Maps layout";
		materialLabel2.Text = "Wait between scrolls (seconds)";
	}

	private void init()
	{
		getData();
	}

	private void getData()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("2", "Built-in browser");
		materialComboBox1.DataSource = new BindingSource(dictionary, null);
		materialComboBox1.DisplayMember = "Value";
		materialComboBox1.ValueMember = "Key";
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>();
		dictionary2.Add("1", Strings.NEWUI);
		dictionary2.Add("2", Strings.OldClassicUI);
		materialComboBox2.DataSource = new BindingSource(dictionary2, null);
		materialComboBox2.DisplayMember = "Value";
		materialComboBox2.ValueMember = "Key";
		Dictionary<string, string> dictionary3 = new Dictionary<string, string>();
		dictionary3.Add("English", "English");
		dictionary3.Add("Arabic", "Arabic");
		materialComboBox3.DataSource = new BindingSource(dictionary3, null);
		materialComboBox3.DisplayMember = "Value";
		materialComboBox3.ValueMember = "Key";
		string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
		if (File.Exists(generalSettingsFilePath))
		{
			string value = File.ReadAllText(generalSettingsFilePath);
			generalSettingsModel = JsonConvert.DeserializeObject<GeneralSettingsModel>(value);
			if (generalSettingsModel == null)
			{
				generalSettingsModel = new GeneralSettingsModel();
				generalSettingsModel.filterNumbersBeforeSendingMessage = false;
			}
			if (generalSettingsModel.ChromeProfilePath != null && generalSettingsModel.ChromeProfilePath != "")
			{
				txtChromePath.Text = generalSettingsModel.ChromeProfilePath;
			}
			if (generalSettingsModel.browserType == 0)
			{
				generalSettingsModel.browserType = 2;
			}
			try
			{
				materialCheckbox3.Checked = generalSettingsModel.filterNumbersBeforeSendingMessage;
			}
			catch (Exception)
			{
			}
			try
			{
				materialCheckbox2.Checked = generalSettingsModel.disableLinkPreview;
			}
			catch (Exception)
			{
			}
			materialComboBox1.SelectedValue = generalSettingsModel.browserType.ToString();
		}
		materialComboBox2.SelectedValue = ((generalSettingsModel.crowlingMethod.ToString() == "0") ? "1" : generalSettingsModel.crowlingMethod.ToString());
		materialMaskedTextBox1.Text = ((generalSettingsModel.scollDelay.ToString() == "0") ? "4" : generalSettingsModel.scollDelay.ToString());
		materialComboBox3.SelectedValue = Strings.NormalizeLanguage(generalSettingsModel.selectedLanguage);
	}

	private void GeneralSettings_FormClosing(object sender, FormClosingEventArgs e)
	{
	}

	private void materialButton15_Click(object sender, EventArgs e)
	{
	}

	private void btnSave_Click(object sender, EventArgs e)
	{
		saveSettings();
	}

	private void saveSettings()
	{
		string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
		if (!File.Exists(generalSettingsFilePath))
		{
			File.Create(generalSettingsFilePath).Close();
		}
		if (txtChromePath.Text != "" && !Directory.Exists(txtChromePath.Text))
		{
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.InputPathisnotCorrectfolderpath, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
			return;
		}
		generalSettingsModel.crowlingMethod = Convert.ToInt32(materialComboBox2.SelectedValue);
		generalSettingsModel.scollDelay = Convert.ToInt32(materialMaskedTextBox1.Text);
		generalSettingsModel.filterNumbersBeforeSendingMessage = materialCheckbox3.Checked;
		generalSettingsModel.ChromeProfilePath = ((txtChromePath.Text == null) ? "" : txtChromePath.Text);
		generalSettingsModel.browserType = Convert.ToInt32(materialComboBox1.SelectedValue);
		generalSettingsModel.disableLinkPreview = materialCheckbox2.Checked;
		string previousLanguage = Strings.NormalizeLanguage(Strings.selectedLanguage);
		generalSettingsModel.selectedLanguage = Strings.NormalizeLanguage(Convert.ToString(materialComboBox3.SelectedValue));
		string contents = JsonConvert.SerializeObject(generalSettingsModel, Formatting.Indented);
		File.WriteAllText(generalSettingsFilePath, contents);
		string savedMessage = (generalSettingsModel.selectedLanguage != previousLanguage) ? Strings.LanguageIsSet : Strings.SettingsSavedSuccessfully;
		MaterialSnackBar materialSnackBar2 = new MaterialSnackBar(savedMessage, Strings.OK, UseAccentColor: true);
		materialSnackBar2.Show(this);
		if (waSenderForm != null)
		{
			waSenderForm.checkBrowserType();
		}
	}

	private void materialButton2_Click(object sender, EventArgs e)
	{
		BlockList blockList = new BlockList();
		blockList.ShowDialog();
	}

	private void GeneralSettings_Load(object sender, EventArgs e)
	{
	}

	private void ClearCHromeSessions()
	{
		if (Utils.Driver != null)
		{
			try
			{
				Utils.Driver.Dispose();
				Utils.Driver.Quit();
				Utils.Driver = null;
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
		if (Utils.waSenderBrowser != null)
		{
			Utils.waSenderBrowser.Close();
			Utils.waSenderBrowser = null;
		}
	}

	private void materialButton5_Click_1(object sender, EventArgs e)
	{
		ClearCHromeSessions();
		MaterialSnackBar materialSnackBar = new MaterialSnackBar("Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d", Strings.OK, UseAccentColor: true);
		materialSnackBar.Show(this);
	}

	private void DeleteDirectory(string path)
	{
		if (Directory.Exists(path))
		{
			string[] files = Directory.GetFiles(path);
			foreach (string path2 in files)
			{
				File.Delete(path2);
			}
			string[] directories = Directory.GetDirectories(path);
			foreach (string path3 in directories)
			{
				DeleteDirectory(path3);
			}
			Directory.Delete(path);
		}
	}

	private void materialButton3_Click_1(object sender, EventArgs e)
	{
		try
		{
			string chromeProfileFolder = Config.GetChromeProfileFolder();
			DeleteDirectory(chromeProfileFolder);
			MaterialSnackBar materialSnackBar = new MaterialSnackBar("Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d", Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		catch (Exception ex)
		{
			MaterialSnackBar materialSnackBar2 = new MaterialSnackBar("Not Done \ud83d\udc4e\ud83d\udc4e -" + ex.Message, Strings.OK, UseAccentColor: true);
			materialSnackBar2.Show(this);
		}
	}

	private void materialButton4_Click_1(object sender, EventArgs e)
	{
		try
		{
			string chromeProfileFolderBot = Config.GetChromeProfileFolderBot();
			DeleteDirectory(chromeProfileFolderBot);
			MaterialSnackBar materialSnackBar = new MaterialSnackBar("Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d", Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		catch (Exception ex)
		{
			MaterialSnackBar materialSnackBar2 = new MaterialSnackBar("Not Done \ud83d\udc4e\ud83d\udc4e -" + ex.Message, Strings.OK, UseAccentColor: true);
			materialSnackBar2.Show(this);
		}
	}

	private void materialButton6_Click(object sender, EventArgs e)
	{
		try
		{
			string text = Config.GetTempFolderPath() + "\\" + Guid.NewGuid().ToString() + ".zip";
			string path = Config.WAPIFolderFolder();
			WebClient webClient = new WebClient();
			webClient.DownloadFile("http://shivjagar.in/newupdate/update.zip", text);
			ZipArchive val = ZipFile.Open(text, (ZipArchiveMode)0);
			DirectoryInfo directoryInfo = Directory.CreateDirectory(path);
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
					continue;
				}
				entry.ExtractToFile(fullPath, overwrite: true);
				try
				{
					string text2 = File.ReadAllText(fullPath);
					File.WriteAllText(fullPath, text2 + Environment.NewLine);
				}
				catch (Exception)
				{
				}
			}
			val.Dispose();
			File.Delete(text);
			MaterialSnackBar materialSnackBar = new MaterialSnackBar("Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d", Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		catch (Exception ex2)
		{
			MessageBox.Show("Not Done \ud83d\udc4e\ud83d\udc4e -" + ex2.Message);
		}
	}

	public void ProductDeActivated()
	{
		if (waSenderForm != null)
		{
			Hide();
			waSenderForm.CHeckForActivation();
		}
	}

	private void materialButton7_Click(object sender, EventArgs e)
	{
		About about = new About(this);
		about.ShowDialog();
	}

	public chromeDriverresultModel EdgeDriverUpdate()
	{
		chromeDriverresultModel chromeDriverresultModel2 = new chromeDriverresultModel();
		try
		{
			string text = string.Empty;
			using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Edge\\BLBeacon"))
			{
				if (registryKey != null)
				{
					text = registryKey.GetValue("version").ToString();
				}
			}
			string fileName = Config.GetChromeDriverFolder() + "\\msedgedriver.exe";
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = text;
				text2 = text2.Split('.')[0];
				WebClient webClient = new WebClient();
				webClient.DownloadFile("http://shivjagar.in/edgedriver/" + text2 + ".exe", fileName);
				chromeDriverresultModel2.isDone = true;
				chromeDriverresultModel2.message = "Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d";
			}
			else
			{
				string message = "It seems that you do not have Google Chrome installed in your Program Files in C Drive. This software requires the latest version of Google Chrome installed.";
				chromeDriverresultModel2.isDone = false;
				chromeDriverresultModel2.message = message;
			}
		}
		catch (Exception ex)
		{
			try
			{
				string empty = string.Empty;
				using (RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Edge\\BLBeacon"))
				{
					if (registryKey2 != null)
					{
						empty = registryKey2.GetValue("version").ToString();
					}
				}
				bool flag = false;
				string fileName2 = Config.GetChromeDriverFolder() + "\\msedgedriver.exe";
				FileInfo fileInfo = new FileInfo(fileName2);
				string text3 = Convert.ToString(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\App Paths\\chrome.exe", null, null));
				if (!string.IsNullOrEmpty(text3))
				{
					ServicePointManager.Expect100Continue = true;
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					string fileVersion = FileVersionInfo.GetVersionInfo(text3).FileVersion;
					fileVersion = fileVersion.Split('.')[0];
					WebClient webClient2 = new WebClient();
					webClient2.DownloadFile("https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/ms" + fileVersion + ".exe", fileName2);
					chromeDriverresultModel2.isDone = true;
					chromeDriverresultModel2.message = "Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d";
				}
				else
				{
					string message2 = "It seems that you do not have Google Chrome installed in your Program Files in C Drive. This software requires the latest version of Google Chrome installed.";
					chromeDriverresultModel2.isDone = false;
					chromeDriverresultModel2.message = message2;
				}
			}
			catch (Exception)
			{
				chromeDriverresultModel2.isDone = false;
				chromeDriverresultModel2.message = ex.Message;
			}
		}
		return chromeDriverresultModel2;
	}

	public async Task<chromeDriverresultModel> ChromeDriverUpdate()
	{
		chromeDriverresultModel _chromeDriverresultModel = new chromeDriverresultModel();
		bool useSecondMethod = false;
		try
		{
			string fileName = Config.GetChromeDriverFolder() + "\\chromedriver.exe";
			new FileInfo(fileName);
			string text = Convert.ToString(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\App Paths\\chrome.exe", null, null));
			if (!string.IsNullOrEmpty(text))
			{
				ServicePointManager.Expect100Continue = true;
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
				string fileVersion = FileVersionInfo.GetVersionInfo(text).FileVersion;
				fileVersion = fileVersion.Split('.')[0];
				Uri address = new Uri("https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/" + fileVersion + ".exe");
				WebClient webClient = new WebClient();
				await webClient.DownloadFileTaskAsync(address, fileName);
				_chromeDriverresultModel.isDone = true;
				_chromeDriverresultModel.message = "Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d";
			}
			else
			{
				string chromeVersiontxt = Interaction.InputBox("What Is Your Chrome Version ?", "Chrome Version");
				try
				{
					ServicePointManager.Expect100Continue = true;
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					int num = Convert.ToInt32(chromeVersiontxt);
					WebClient webClient2 = new WebClient();
					Uri address2 = new Uri("https://github.com/bracketsApps007/NewRepo/releases/download/1.0.0/" + num + ".exe");
					await webClient2.DownloadFileTaskAsync(address2, fileName);
					_chromeDriverresultModel.isDone = true;
					_chromeDriverresultModel.message = "Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d";
				}
				catch (Exception)
				{
					_chromeDriverresultModel.isDone = false;
					_chromeDriverresultModel.message = "Not Done \ud83d\udc4e\ud83d\udc4e ! Version  " + chromeVersiontxt.ToString() + " Not found !";
				}
			}
		}
		catch (Exception)
		{
			useSecondMethod = true;
		}
		if (useSecondMethod)
		{
			try
			{
				string fileName2 = Config.GetChromeDriverFolder() + "\\chromedriver.exe";
				new FileInfo(fileName2);
				string text2 = Convert.ToString(Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\App Paths\\chrome.exe", null, null));
				if (!string.IsNullOrEmpty(text2))
				{
					string fileVersion2 = FileVersionInfo.GetVersionInfo(text2).FileVersion;
					fileVersion2 = fileVersion2.Split('.')[0];
					WebClient webClient3 = new WebClient();
					await webClient3.DownloadFileTaskAsync("http://shivjagar.in/driver/" + fileVersion2 + ".exe", fileName2);
					_chromeDriverresultModel.isDone = true;
					_chromeDriverresultModel.message = "Done \ud83d\udc4d\ud83d\udc4d\ud83d\udc4d\ud83d\udc4d";
				}
				else
				{
					string message = "It seems that you do not have Google Chrome installed in your Program Files in C Drive. This software requires the latest version of Google Chrome installed.";
					_chromeDriverresultModel.isDone = false;
					_chromeDriverresultModel.message = message;
				}
			}
			catch (Exception ex3)
			{
				_chromeDriverresultModel.isDone = false;
				_chromeDriverresultModel.message = ex3.Message;
			}
		}
		return _chromeDriverresultModel;
	}

	private async void materialButton10_Click(object sender, EventArgs e)
	{
		try
		{
			ClearCHromeSessions();
			pgbar = new Progressbar();
			pgbar.Show();
			chromeDriverresultModel chromeDriverresultModel2 = await ChromeDriverUpdate();
			pgbar.Hide();
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(chromeDriverresultModel2.message, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		catch (Exception)
		{
		}
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		Close();
	}

	private void materialComboBox1_SelectedIndexChanged(object sender, EventArgs e)
	{
	}

	private void materialButton9_Click(object sender, EventArgs e)
	{
		string text = Strings.NEWUI + " - " + Strings.datawillbescrappedacordingtonewGoogleMapUI + ". " + Environment.NewLine + Environment.NewLine;
		text = text + Strings.OldClassicUI + " -  " + Strings.datawillbescrappedacordingtooldClassicgooglemapUI;
		MessageBox.Show(text, Strings.Info, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialButton8_Click(object sender, EventArgs e)
	{
		MessageBox.Show(Strings.IntheGoogleMapNewUInewdataloadedafterpagescroll, Strings.Info, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void materialComboBox2_SelectedIndexChanged(object sender, EventArgs e)
	{
		try
		{
			int num = Convert.ToInt32(materialComboBox2.SelectedValue);
			if (num == 1)
			{
				visibleScrollSettings(isVisible: true);
			}
			else
			{
				visibleScrollSettings(isVisible: false);
			}
		}
		catch (Exception)
		{
		}
	}

	private void visibleScrollSettings(bool isVisible)
	{
		cardMapsScroll.Visible = isVisible;
		materialLabel2.Visible = isVisible;
		materialMaskedTextBox1.Visible = isVisible;
		materialButton8.Visible = isVisible;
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GeneralSettings));
		this.materialTabControl1 = new System.Windows.Forms.TabControl();
		this.tabPage5 = new System.Windows.Forms.TabPage();
		this.tabPage1 = new System.Windows.Forms.TabPage();
		this.tabPage2 = new System.Windows.Forms.TabPage();
		this.tabPage3 = new System.Windows.Forms.TabPage();
		this.tabPage4 = new System.Windows.Forms.TabPage();
		this.materialCard5 = Theme.CreateCard(708, 108);
		this.materialLabel4 = SettingsStyle.FieldLabel("Language", 16, 16, 676);
		this.materialComboBox3 = SettingsStyle.DropList(16, 42, 320);
		this.materialCard1 = Theme.CreateCard(708, 178);
		this.materialLabel1 = SettingsStyle.FieldLabel("Browser to use", 16, 16, 676);
		this.materialComboBox1 = SettingsStyle.DropList(16, 42, 320);
		this.lblChromeFolder = SettingsStyle.FieldLabel("Chrome folder (optional)", 16, 86, 676);
		this.txtChromePath = SettingsStyle.Input(16, 112, 676);
		this.cardBrowserDriver = Theme.CreateCard(708, 90);
		this.materialButton10 = SettingsStyle.SecondaryButton("Update Chrome driver", 16, 16, 220);
		this.materialCard3 = Theme.CreateCard(708, 84);
		this.materialCheckbox3 = SettingsStyle.CheckOption("Skip numbers that are not on WhatsApp (checked first)", 16, 16, 676);
		this.materialCheckbox2 = SettingsStyle.CheckOption("Turn off link previews in messages", 16, 44, 676);
		this.cardBlockList = Theme.CreateCard(708, 120);
		this.materialButton2 = SettingsStyle.SecondaryButton("Open block list", 16, 46, 180);
		this.materialCard4 = Theme.CreateCard(708, 108);
		this.materialLabel3 = SettingsStyle.FieldLabel("Google Maps layout", 16, 16, 676);
		this.materialComboBox2 = SettingsStyle.DropList(16, 42, 420);
		this.materialButton9 = SettingsStyle.HelpButton(448, 42);
		this.cardMapsScroll = Theme.CreateCard(708, 108);
		this.materialLabel2 = SettingsStyle.FieldLabel("Wait between scrolls (seconds)", 16, 16, 676);
		this.materialMaskedTextBox1 = SettingsStyle.Input(16, 42, 160);
		this.materialButton8 = SettingsStyle.HelpButton(188, 42);
		this.materialCard2 = Theme.CreateCard(708, 90);
		this.materialButton5 = SettingsStyle.SecondaryButton("Close all WhatsApp browser windows", 16, 16, 300);
		this.cardClearFiles = Theme.CreateCard(708, 90);
		this.materialButton3 = SettingsStyle.DangerButton("Clear browser profile files", 16, 16, 220);
		this.materialButton4 = SettingsStyle.DangerButton("Clear app cache files", 248, 16, 190);
		this.cardAbout = Theme.CreateCard(708, 68);
		this.materialButton7 = SettingsStyle.SecondaryButton("About Licence", 16, 16, 220);
		this.materialButton6 = SettingsStyle.SecondaryButton("Check for internal update", 248, 16, 240);
		this.btnSave = SettingsStyle.PrimaryButton("Save", 616, 14, 120);
		this.btnCancel = SettingsStyle.SecondaryButton("Cancel", 484, 14, 120);
		this.materialButton6.Enabled = false;
		this.materialButton6.Visible = false;
		this.materialCard5.Location = new System.Drawing.Point(24, 84);
		this.materialCard5.Controls.Add(this.materialLabel4);
		this.materialCard5.Controls.Add(this.materialComboBox3);
		this.materialCard5.Controls.Add(SettingsStyle.Help("Restart the app to apply the new language.", 16, 76, 676));
		this.materialCard1.Location = new System.Drawing.Point(24, 84);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.materialComboBox1);
		this.materialCard1.Controls.Add(this.lblChromeFolder);
		this.materialCard1.Controls.Add(this.txtChromePath);
		this.materialCard1.Controls.Add(SettingsStyle.Help("Only fill this in if Chrome is installed in a custom folder.", 16, 146, 676));
		this.cardBrowserDriver.Location = new System.Drawing.Point(24, 278);
		this.cardBrowserDriver.Controls.Add(this.materialButton10);
		this.cardBrowserDriver.Controls.Add(SettingsStyle.Help("Use this if the browser fails to open. It downloads the driver that matches your Chrome.", 16, 58, 676));
		this.materialCard3.Location = new System.Drawing.Point(24, 84);
		this.materialCard3.Controls.Add(this.materialCheckbox3);
		this.materialCard3.Controls.Add(this.materialCheckbox2);
		this.cardBlockList.Location = new System.Drawing.Point(24, 184);
		this.cardBlockList.Controls.Add(SettingsStyle.CardTitle("Blocked numbers", 16, 16, 676));
		this.cardBlockList.Controls.Add(this.materialButton2);
		this.cardBlockList.Controls.Add(SettingsStyle.Help("Numbers on the block list will not receive messages.", 16, 88, 676));
		this.materialCard4.Location = new System.Drawing.Point(24, 84);
		this.materialCard4.Controls.Add(this.materialLabel3);
		this.materialCard4.Controls.Add(this.materialComboBox2);
		this.materialCard4.Controls.Add(this.materialButton9);
		this.materialCard4.Controls.Add(SettingsStyle.Help("Keep the default layout unless the extractor stops finding data.", 16, 76, 676));
		this.cardMapsScroll.Location = new System.Drawing.Point(24, 208);
		this.cardMapsScroll.Controls.Add(this.materialLabel2);
		this.cardMapsScroll.Controls.Add(this.materialMaskedTextBox1);
		this.cardMapsScroll.Controls.Add(this.materialButton8);
		this.cardMapsScroll.Controls.Add(SettingsStyle.Help("Time to wait before the next scroll, so new results can load.", 16, 76, 676));
		this.materialCard2.Location = new System.Drawing.Point(24, 84);
		this.materialCard2.Controls.Add(this.materialButton5);
		this.materialCard2.Controls.Add(SettingsStyle.Help("Closes open browser windows. Saved accounts stay, but you may need to scan the QR code again.", 16, 58, 676));
		this.cardClearFiles.Location = new System.Drawing.Point(24, 190);
		this.cardClearFiles.Controls.Add(this.materialButton3);
		this.cardClearFiles.Controls.Add(this.materialButton4);
		this.cardClearFiles.Controls.Add(SettingsStyle.Help("Deleting profile files may mean scanning the QR code again.", 16, 58, 676));
		this.cardAbout.Location = new System.Drawing.Point(24, 296);
		this.cardAbout.Controls.Add(this.materialButton7);
		this.cardAbout.Controls.Add(this.materialButton6);
		this.tabPage5.BackColor = Theme.Canvas;
		this.tabPage5.Controls.Add(SettingsStyle.Heading("General", 24, 16, 708));
		this.tabPage5.Controls.Add(SettingsStyle.Note("Choose the language for the app.", 24, 46, 708, 20));
		this.tabPage5.Controls.Add(this.materialCard5);
		this.tabPage5.Padding = new System.Windows.Forms.Padding(0);
		this.tabPage5.TabIndex = 4;
		this.tabPage5.Text = "General";
		this.tabPage5.UseVisualStyleBackColor = false;
		this.tabPage1.BackColor = Theme.Canvas;
		this.tabPage1.Controls.Add(SettingsStyle.Heading("Browser", 24, 16, 708));
		this.tabPage1.Controls.Add(SettingsStyle.Note("Choose how the bot opens WhatsApp Web.", 24, 46, 708, 20));
		this.tabPage1.Controls.Add(this.materialCard1);
		this.tabPage1.Controls.Add(this.cardBrowserDriver);
		this.tabPage1.Padding = new System.Windows.Forms.Padding(0);
		this.tabPage1.TabIndex = 0;
		this.tabPage1.Text = "Browser";
		this.tabPage1.UseVisualStyleBackColor = false;
		this.tabPage2.BackColor = Theme.Canvas;
		this.tabPage2.Controls.Add(SettingsStyle.Heading("Sending", 24, 16, 708));
		this.tabPage2.Controls.Add(SettingsStyle.Note("Options applied to every message you send.", 24, 46, 708, 20));
		this.tabPage2.Controls.Add(this.materialCard3);
		this.tabPage2.Controls.Add(this.cardBlockList);
		this.tabPage2.Padding = new System.Windows.Forms.Padding(0);
		this.tabPage2.TabIndex = 1;
		this.tabPage2.Text = "Sending";
		this.tabPage2.UseVisualStyleBackColor = false;
		this.tabPage3.BackColor = Theme.Canvas;
		this.tabPage3.Controls.Add(SettingsStyle.Heading("Google Maps extractor", 24, 16, 708));
		this.tabPage3.Controls.Add(SettingsStyle.Note("Settings for collecting business data from Google Maps.", 24, 46, 708, 20));
		this.tabPage3.Controls.Add(this.materialCard4);
		this.tabPage3.Controls.Add(this.cardMapsScroll);
		this.tabPage3.Padding = new System.Windows.Forms.Padding(0);
		this.tabPage3.TabIndex = 2;
		this.tabPage3.Text = "Google Maps";
		this.tabPage3.UseVisualStyleBackColor = false;
		this.tabPage4.BackColor = Theme.Canvas;
		this.tabPage4.Controls.Add(SettingsStyle.Heading("Advanced", 24, 16, 708));
		this.tabPage4.Controls.Add(SettingsStyle.Note("Use these only when an account gets stuck.", 24, 46, 708, 20));
		this.tabPage4.Controls.Add(this.materialCard2);
		this.tabPage4.Controls.Add(this.cardClearFiles);
		this.tabPage4.Controls.Add(this.cardAbout);
		this.tabPage4.Padding = new System.Windows.Forms.Padding(0);
		this.tabPage4.TabIndex = 3;
		this.tabPage4.Text = "Advanced";
		this.tabPage4.UseVisualStyleBackColor = false;
		this.materialTabControl1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialTabControl1.Controls.Add(this.tabPage5);
		this.materialTabControl1.Controls.Add(this.tabPage1);
		this.materialTabControl1.Controls.Add(this.tabPage2);
		this.materialTabControl1.Controls.Add(this.tabPage3);
		this.materialTabControl1.Controls.Add(this.tabPage4);
		this.materialTabControl1.Location = new System.Drawing.Point(0, 64);
		this.materialTabControl1.Name = "materialTabControl1";
		this.materialTabControl1.SelectedIndex = 0;
		this.materialTabControl1.Size = new System.Drawing.Size(760, 452);
		this.materialTabControl1.TabIndex = 0;
		SettingsStyle.StyleTabs(this.materialTabControl1);
		System.Windows.Forms.Panel footer = SettingsStyle.CreateFooter(760);
		footer.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		footer.Location = new System.Drawing.Point(0, 516);
		footer.Controls.Add(this.btnCancel);
		footer.Controls.Add(this.btnSave);
		this.materialButton10.Click += new System.EventHandler(materialButton10_Click);
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.materialButton5.Click += new System.EventHandler(materialButton5_Click_1);
		this.materialButton3.Click += new System.EventHandler(materialButton3_Click_1);
		this.materialButton4.Click += new System.EventHandler(materialButton4_Click_1);
		this.materialButton6.Click += new System.EventHandler(materialButton6_Click);
		this.materialButton7.Click += new System.EventHandler(materialButton7_Click);
		this.materialButton8.Click += new System.EventHandler(materialButton8_Click);
		this.materialButton9.Click += new System.EventHandler(materialButton9_Click);
		this.materialComboBox2.SelectedIndexChanged += new System.EventHandler(materialComboBox2_SelectedIndexChanged);
		this.btnSave.Click += new System.EventHandler(btnSave_Click);
		this.btnCancel.Click += new System.EventHandler(btnCancel_Click);
		base.SuspendLayout();
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(760, 580);
		base.Controls.Add(this.materialTabControl1);
		base.Controls.Add(footer);
		base.Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "GeneralSettings";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Settings";
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(GeneralSettings_FormClosing);
		base.Load += new System.EventHandler(GeneralSettings_Load);
		base.ResumeLayout(false);
	}
}
