using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaterialSkin;
using MaterialSkin.Controls;
using YajesPlus.Properties;
using YajesPlus.AutoReply;
using YajesPlus.UI;
using WASender;

namespace YajesPlus;

public class AccountSettings : MyMaterialPopOp
{
	private string accountName;

	private string sessionId;

	private IContainer components = null;

	private TextBox materialTextBox21;

	private TextBox materialTextBox22;

	private TextBox materialTextBox23;

	private TextBox materialTextBox24;

	private Button btnSave;

	private Button btnCancel;

	private CheckBox materialCheckbox1;

	private Button materialButton2;

	private Label label1;

	public AccountSettings(string _accountName, string _sessionId)
	{
		InitializeComponent();
		accountName = _accountName;
		sessionId = _sessionId;
		base.Icon = Strings.AppIcon;
	}

	private void AccountSettings_Load(object sender, EventArgs e)
	{
		initLanguages();
		LoadExistingData();
	}

	private void LoadExistingData()
	{
		DataTable sessionById = new SqLiteBaseRepository().getSessionById(sessionId);
		if (sessionById.Rows.Count == 0)
		{
			MessageBox.Show(Strings.IsRTL() ? "هذا الحساب لم يعد موجودًا." : "This account no longer exists.", Text, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			Close();
			return;
		}
		string text = sessionById.Rows[0]["Proxy_Server"].ToString();
		string text2 = sessionById.Rows[0]["Proxy_Port"].ToString();
		string text3 = sessionById.Rows[0]["Proxy_UserName"].ToString();
		string text4 = UnprotectProxyPassword(sessionById.Rows[0]["Proxy_Password"].ToString());
		int num = 0;
		try
		{
			num = Convert.ToInt32(sessionById.Rows[0]["Proxy_Enabled"]);
		}
		catch (Exception ex)
		{
			Utils.LogError("AccountSettings", ex);
		}
		materialTextBox21.Text = text;
		materialTextBox22.Text = text2;
		materialTextBox23.Text = text3;
		materialTextBox24.Text = text4;
		if (num == 1)
		{
			materialCheckbox1.Checked = true;
		}
	}

	private const string ProxyPasswordDpapiPrefix = "dpapi:";

	private static string ProtectProxyPassword(string password)
	{
		string value = password ?? "";
		if (value.Length == 0 || value.StartsWith(ProxyPasswordDpapiPrefix, StringComparison.Ordinal))
		{
			return value;
		}
		try
		{
			byte[] encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser);
			return ProxyPasswordDpapiPrefix + Convert.ToBase64String(encrypted);
		}
		catch (Exception ex)
		{
			Utils.LogError("AccountSettings.Protect", ex);
			return value;
		}
	}

	private static string UnprotectProxyPassword(string password)
	{
		string value = password ?? "";
		if (!value.StartsWith(ProxyPasswordDpapiPrefix, StringComparison.Ordinal))
		{
			return value;
		}
		try
		{
			byte[] encrypted = Convert.FromBase64String(value.Substring(ProxyPasswordDpapiPrefix.Length));
			byte[] decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
			return Encoding.UTF8.GetString(decrypted);
		}
		catch (Exception ex)
		{
			Utils.LogError("AccountSettings.Unprotect", ex);
			return "";
		}
	}

	private void initLanguages()
	{
		Text = "Proxy settings - " + accountName;
		materialCheckbox1.Text = "Use this proxy for this account";
		materialButton2.Text = "Test connection";
		btnSave.Text = Strings.Save;
		btnCancel.Text = Strings.Cancel;
	}

	private new bool Validate()
	{
		if (materialTextBox21.Text == "" || materialTextBox22.Text == "")
		{
			Utils.showError(Strings.Pleaseproviderequiredinputs);
			return false;
		}
		return true;
	}

	private async Task<bool> testConnection()
	{
		if (Validate())
		{
			label1.Text = Strings.Status + " : " + Strings.Connecting + "...";
			label1.ForeColor = Theme.InkMuted;
			try
			{
				WebClient webClient = new WebClient();
				if (materialTextBox23.Text != "" && materialTextBox24.Text != "")
				{
					NetworkCredential credentials = new NetworkCredential(materialTextBox23.Text, materialTextBox24.Text);
					webClient.Proxy = new WebProxy(materialTextBox21.Text + ":" + materialTextBox22.Text, BypassOnLocal: true, null, credentials);
				}
				else
				{
					webClient.Proxy = new WebProxy(materialTextBox21.Text + ":" + materialTextBox22.Text);
				}
#if STORE_EDITION
				Uri address = new Uri("about:blank");
#else
				Uri address = new Uri("https://web.whatsapp.com/");
#endif
				await webClient.DownloadStringTaskAsync(address);
				label1.Text = Strings.Status + " : " + Strings.OK;
				label1.ForeColor = Theme.Success;
				return true;
			}
			catch (Exception ex)
			{
				Utils.LogError("AccountSettings", ex);
				Utils.showError(Strings.IsRTL() ? "تعذر الاتصال بالخادم عبر إعدادات الوكيل. تحقق من عنوان الوكيل والمنفذ ثم حاول مرة أخرى." : "The server could not be reached through the proxy. Check the proxy address and port, then try again.");
				label1.Text = Strings.Status + " : " + Strings.Error;
				label1.ForeColor = Theme.Danger;
				return false;
			}
		}
		return false;
	}

	private async void materialButton2_Click(object sender, EventArgs e)
	{
		materialButton2.Enabled = false;
		await testConnection();
		materialButton2.Enabled = true;
	}

	private void saveProxySettings()
	{
		string proxy_Server = materialTextBox21.Text;
		string proxy_Port = materialTextBox22.Text;
		string proxy_UserName = materialTextBox23.Text;
		string proxy_Password = ProtectProxyPassword(materialTextBox24.Text);
		int proxy_Enabled = 0;
		if (materialCheckbox1.Checked)
		{
			proxy_Enabled = 1;
		}
		try
		{
			new SqLiteBaseRepository().setProxyDetails(sessionId, proxy_Server, proxy_Port, proxy_UserName, proxy_Password, proxy_Enabled);
			MaterialSnackBar materialSnackBar = new MaterialSnackBar(Strings.ProxySettingsaresavedSuccessfully, Strings.OK, UseAccentColor: true);
			materialSnackBar.Show(this);
		}
		catch (Exception ex)
		{
			Utils.LogError("AccountSettings", ex);
			Utils.showError(Strings.IsRTL() ? "تعذر حفظ إعدادات الوكيل. يرجى المحاولة مرة أخرى." : "The proxy settings could not be saved. Please try again.");
		}
	}

	private async void btnSave_Click(object sender, EventArgs e)
	{
		if (materialCheckbox1.Checked)
		{
			btnSave.Enabled = false;
			if (await testConnection())
			{
				saveProxySettings();
			}
			else
			{
				materialCheckbox1.Checked = false;
			}
			btnSave.Enabled = true;
		}
		else
		{
			saveProxySettings();
		}
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		Close();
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
		this.materialCheckbox1 = SettingsStyle.CheckOption("Use this proxy for this account", 16, 16, 520);
		this.materialTextBox21 = SettingsStyle.Input(16, 82, 360);
		this.materialTextBox22 = SettingsStyle.Input(392, 82, 144);
		this.materialTextBox23 = SettingsStyle.Input(16, 152, 252);
		this.materialTextBox24 = SettingsStyle.Input(284, 152, 252);
		this.materialTextBox24.UseSystemPasswordChar = true;
		this.materialButton2 = SettingsStyle.SecondaryButton("Test connection", 16, 200, 170);
		this.label1 = SettingsStyle.Note("", 202, 208, 318, 20);
		this.btnSave = SettingsStyle.PrimaryButton("Save", 456, 14, 120);
		this.btnCancel = SettingsStyle.SecondaryButton("Cancel", 324, 14, 120);
		System.Windows.Forms.Panel card = Theme.CreateCard(552, 252);
		card.Location = new System.Drawing.Point(24, 168);
		card.Controls.Add(this.materialCheckbox1);
		card.Controls.Add(SettingsStyle.FieldLabel("Proxy address", 16, 56, 360));
		card.Controls.Add(SettingsStyle.FieldLabel("Port", 392, 56, 144));
		card.Controls.Add(this.materialTextBox21);
		card.Controls.Add(this.materialTextBox22);
		card.Controls.Add(SettingsStyle.FieldLabel("Username (optional)", 16, 126, 252));
		card.Controls.Add(SettingsStyle.FieldLabel("Password (optional)", 284, 126, 252));
		card.Controls.Add(this.materialTextBox23);
		card.Controls.Add(this.materialTextBox24);
		card.Controls.Add(this.materialButton2);
		card.Controls.Add(this.label1);
		System.Windows.Forms.Panel footer = SettingsStyle.CreateFooter(600);
		footer.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		footer.Location = new System.Drawing.Point(0, 436);
		footer.Controls.Add(this.btnCancel);
		footer.Controls.Add(this.btnSave);
		System.Windows.Forms.Panel page = SettingsStyle.CreatePage(600, 436);
		page.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialButton2.Click += new System.EventHandler(materialButton2_Click);
		this.btnSave.Click += new System.EventHandler(btnSave_Click);
		this.btnCancel.Click += new System.EventHandler(btnCancel_Click);
		base.SuspendLayout();
		base.Controls.Add(page);
		base.Controls.Add(SettingsStyle.Heading("Proxy for this account", 24, 84, 552));
		base.Controls.Add(SettingsStyle.Note("Only needed if this account must go through a proxy server. Leave empty otherwise.", 24, 116, 552, 36));
		base.Controls.Add(card);
		base.Controls.Add(footer);
		page.SendToBack();
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
		base.ClientSize = new System.Drawing.Size(600, 500);
		base.Name = "AccountSettings";
		base.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
		this.Text = "Proxy settings";
		base.Load += new System.EventHandler(AccountSettings_Load);
		base.ResumeLayout(false);
	}
}
