using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using HtmlAgilityPack;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using HelloWhats.Model;
using HelloWhats.Properties;
using HelloWhats.AutoReply;
using WASender;

namespace HelloWhats;

public class Browser : MyMaterialPopOp
{
	public string url = "";

	public int scollDelay = 4;

	public bool isGmap;

	private bool isWPPInjected;

	private List<_DataItem_GoogleMap> _DataItem_GoogleMapList;

	private readonly HashSet<string> _seenGmapKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private string[] protocols = new string[11]
	{
		"http:", "https:", "ftp:", "sftp:", "scp:", "edge:", "javascript:", "chrome-search:", "data:", "about:",
		"file:"
	};

	private const string home = "https://ntp.msn.com/edge/ntp?locale=en&dsp=0&sp=Google";

	private const string googlePrefix = "https://www.google.com/search?q=";

	private const string prompt = "Where do you want to go today?";

	private const string goBack = "window.history.back();";

	private const string goForward = "window.history.forward();";

	private const string refreshScript = "location.reload();";

	private List<string> userscripts = new List<string>();

	private bool isEnd;

	private List<string> chatNames;

	private IContainer components;

	private MaterialCard materialCard1;

	private WebView2 webView;

	private MaterialButton back;

	private MaterialButton next;

	private MaterialButton refresh;

	private MaterialTextBox2 addressBar;

	private MaterialLabel materialLabel1;

	public event EventHandler browserInitDoneEvnet;

	public event EventHandler browserCloseEvent;

	public event EventHandler browserWAPI_InjectedEvent;

	public event EventHandler browserWAPI_do_Counter_increment;

	public event Action<Browser, _DataItem_GoogleMap> on_DataItem_GoogleMap;

	protected virtual void do_add_new_data_row(_DataItem_GoogleMap e)
	{
		if (this.on_DataItem_GoogleMap != null)
		{
			this.on_DataItem_GoogleMap(this, e);
		}
	}

	protected virtual void OnSearch_Completed(EventArgs e)
	{
		if (this.browserWAPI_do_Counter_increment != null)
		{
			this.browserWAPI_do_Counter_increment(this, e);
		}
	}

	protected virtual void OnWAPI_Injected(EventArgs e)
	{
		if (this.browserWAPI_InjectedEvent != null)
		{
			this.browserWAPI_InjectedEvent(this, e);
		}
	}

	protected virtual void OnbroserClose(EventArgs e)
	{
		if (this.browserCloseEvent != null)
		{
			this.browserCloseEvent(this, e);
		}
	}

	protected virtual void OnbroserInitDoneEvnet(EventArgs e)
	{
		if (this.browserInitDoneEvnet != null)
		{
			this.browserInitDoneEvnet(this, e);
		}
	}

	public Browser()
	{
		InitializeComponent();
		base.Icon = Strings.AppIcon;
		Utils.ApplyBranding(this, Strings.Browser);
		webView.NavigationStarting += UrlCheck;
		webView.NavigationCompleted += RunUserscripts;
		webView.NavigationCompleted += NavigationComplete;
		webView.NavigationCompleted += NavigationResult;
		webView.NavigationStarting += webView_NavigationStarting;
	}

	private void webView_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
	{
		string text = e.Uri.ToString();
		addressBar.Text = text;
		materialLabel1.Visible = false;
		webView.Visible = true;
	}

	private void NavigationResult(object sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		webView.Visible = e.IsSuccess;
		materialLabel1.Text = "This page could not be opened. Check your internet connection and try again.";
		materialLabel1.Visible = !e.IsSuccess;
	}

	private async void NavigationComplete(object sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		if (!e.IsSuccess || webView.CoreWebView2 == null)
		{
			return;
		}
		await webView.ExecuteScriptAsync("window.chrome.webview.postMessage(\"title=\" + window.document.title);");
		if (isGmap)
		{
			await injectWPP();
		}
		OnWAPI_Injected(e);
	}

	private async Task<bool> injectWPP()
	{
		if (webView.CoreWebView2 == null)
		{
			return false;
		}
		if (!isWPPInjected)
		{
			string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wapi.js");
			if (File.Exists(path))
			{
				string script = File.ReadAllText(path);
				await webView.ExecuteScriptAsync(script);
			}
			webView.CoreWebView2.WebMessageReceived += ReceiveLoginData;
			isWPPInjected = true;
		}
		_DataItem_GoogleMapList = new List<_DataItem_GoogleMap>();
		await Task.Delay(2000);
		return true;
	}

	private string sanitizeNumber(string MobileNumber)
	{
		if (MobileNumber.StartsWith("0"))
		{
			MobileNumber = MobileNumber.Substring(1);
		}
		MobileNumber = MobileNumber.Replace(" ", "");
		MobileNumber = MobileNumber.Replace("(", "");
		MobileNumber = MobileNumber.Replace(")", "");
		MobileNumber = MobileNumber.Replace("+", "");
		MobileNumber = MobileNumber.Replace("-", "");
		return MobileNumber;
	}

	private void ReceiveLoginData(object sender, CoreWebView2WebMessageReceivedEventArgs args)
	{
		string webMessageAsJson = args.WebMessageAsJson;
		if (!webMessageAsJson.StartsWith("{"))
		{
			return;
		}
		try
		{
			_DataItem_GoogleMap dataItem_GoogleMap = JsonConvert.DeserializeObject<_DataItem_GoogleMap>(webMessageAsJson);
			dataItem_GoogleMap.Phone = sanitizeNumber(dataItem_GoogleMap.Phone);
			_DataItem_GoogleMapList.Add(dataItem_GoogleMap);
			EventArgs e = new EventArgs();
			do_add_new_data_row(dataItem_GoogleMap);
		}
		catch (Exception ex)
		{
			Utils.LogError("Browser", ex);
		}
	}

	private async void RunUserscripts(object sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		if (!e.IsSuccess || webView.CoreWebView2 == null)
		{
			return;
		}
		foreach (string userscript in userscripts)
		{
			await webView.ExecuteScriptAsync(userscript);
		}
	}

	public void stop()
	{
		isEnd = true;
	}

	private void UrlCheck(object sender, CoreWebView2NavigationStartingEventArgs e)
	{
		string uri = e.Uri;
		if (!uri.StartsWith("https:") && !uri.StartsWith("sftp:") && !uri.StartsWith("edge:"))
		{
			addressBar.Text.StartsWith("sv:");
		}
	}

	private void Browser_Load(object sender, EventArgs e)
	{
		initLanguages();
		InitializeAsync();
	}

	private void initLanguages()
	{
		Utils.ApplyBranding(this, Strings.Browser);
	}

	private async void InitializeAsync()
	{
		webView.Visible = false;
		materialLabel1.Visible = true;
		materialLabel1.Text = Strings.Loading;
		if (!Utils.EnsureWebView2Runtime())
		{
			materialLabel1.Text = Utils.WebView2RuntimeMissingMessage;
			return;
		}
		try
		{
			webView.CreationProperties = new CoreWebView2CreationProperties();
			webView.CreationProperties.UserDataFolder = Config.GetProfilesFolderPath() + "\\PrivateBrowserProfile";
			await webView.EnsureCoreWebView2Async(null);
			if (webView.IsDisposed || webView.CoreWebView2 == null)
			{
				return;
			}
			webView.Visible = true;
			materialLabel1.Visible = false;
			webView.CoreWebView2.WebMessageReceived += UpdateAddressBar;
			webView.CoreWebView2.WebMessageReceived += ReadPayload;
			await webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync("window.chrome.webview.postMessage(\"uri=\" + window.document.URL);");
			string uri = ((url == "") ? "https://www.google.com/search?q=whatsapp+group+links&oq=whatsapp+group+links&aqs=chrome.0.69i59j0i433i512j0i512j0i457i512j0i402j69i60l3.2696j0j7&sourceid=chrome&ie=UTF-8" : url);
			webView.CoreWebView2.Navigate(uri);
		}
		catch (Exception ex)
		{
			Utils.LogError("Browser", ex);
			if (webView.IsDisposed)
			{
				return;
			}
			materialLabel1.Text = Strings.IsRTL() ? "تعذر فتح المتصفح. يرجى المحاولة مرة أخرى." : "The browser could not open. Please try again.";
			Utils.showError(Strings.IsRTL() ? "تعذر فتح المتصفح. يرجى المحاولة مرة أخرى." : "The browser could not open. Please try again.");
			return;
		}
		OnbroserInitDoneEvnet(null);
	}

	private void ReadPayload(object sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
	}

	public async void start(string searchQuery)
	{
		isEnd = false;
		if (isGmap)
		{
			_seenGmapKeys.Clear();
			if (_DataItem_GoogleMapList != null)
			{
				_DataItem_GoogleMapList.Clear();
			}
		}
		try
		{
			if (isGmap && webView.CoreWebView2 != null)
			{
				string mapsUrl = "https://www.google.com/maps/search/" + Uri.EscapeDataString(searchQuery ?? "") + "/";
				webView.CoreWebView2.Navigate(mapsUrl);
				await Task.Delay(6000);
			}
			else
			{
				await webView.ExecuteScriptAsync("document.querySelector('input[name=\"q\"]').value='" + (searchQuery ?? "").Replace("'", "\\'") + "'");
				await Task.Delay(4000);
				await webView.ExecuteScriptAsync("document.getElementsByClassName('mL3xi')[0].click()");
				await Task.Delay(4000);
				await webView.ExecuteScriptAsync("document.getElementsByClassName('mL3xi')[0].click()");
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Browser", ex);
		}
		perfotmScroller();
	}

	private async Task ScrapeGoogleMapsAsync()
	{
		try
		{
			if (webView.CoreWebView2 == null || webView.IsDisposed)
			{
				return;
			}
			string script = "(function(){try{" +
				"var feed=document.querySelector('div[role=\"feed\"]');if(!feed)return '[]';" +
				"var cards=feed.querySelectorAll(':scope > div');var out=[];" +
				"cards.forEach(function(card){try{" +
				"var nameEl=card.querySelector('.qBF1Pd,.fontHeadlineSmall');if(!nameEl)return;" +
				"var name=nameEl.textContent.trim();if(!name)return;" +
				"var ratingEl=card.querySelector('.MW4etd');var reviewEl=card.querySelector('.UY7F9');" +
				"var info=[].slice.call(card.querySelectorAll('.W4Efsd')).map(function(e){return e.textContent.trim();}).filter(Boolean);" +
				"var websiteEl=card.querySelector('a[data-value=\"Website\"]')||card.querySelector('a[data-item-id=\"authority\"]');" +
				"var phoneEl=card.querySelector('button[data-item-id^=\"phone\"]');" +
				"var linkEl=card.querySelector('a.hfpxzc');" +
				"var addr='';for(var i=0;i<info.length;i++){if(info[i].indexOf(',')>=0){addr=info[i];break;}}" +
				"out.push({Business_name:name,Phone:phoneEl?(phoneEl.getAttribute('aria-label')||phoneEl.textContent||''):''," +
				"Review:reviewEl?reviewEl.textContent.replace(/[()]/g,'').trim():'',Rating:ratingEl?ratingEl.textContent.trim():''," +
				"Category:info.length?info[0]:'',Address:addr,Website_url:websiteEl?websiteEl.href:''," +
				"MapLink:linkEl?linkEl.href:'',City:'',State:'',Country:'',Email:'',ClosingHour:''});}catch(e){}});" +
				"return JSON.stringify(out);}catch(e){return '[]';}})()";
			string raw = await webView.ExecuteScriptAsync(script);
			if (string.IsNullOrWhiteSpace(raw) || raw == "null" || raw == "\"[]\"")
			{
				return;
			}
			string json = raw;
			try
			{
				json = JsonConvert.DeserializeObject<string>(raw) ?? raw;
			}
			catch (Exception)
			{
			}
			List<_DataItem_GoogleMap> items = JsonConvert.DeserializeObject<List<_DataItem_GoogleMap>>(json);
			if (items == null || items.Count == 0)
			{
				return;
			}
			if (_DataItem_GoogleMapList == null)
			{
				_DataItem_GoogleMapList = new List<_DataItem_GoogleMap>();
			}
			foreach (_DataItem_GoogleMap item in items)
			{
				if (item == null || string.IsNullOrWhiteSpace(item.Business_name))
				{
					continue;
				}
				item.Phone = sanitizeNumber(Convert.ToString(item.Phone).Replace("Phone:", "").Trim());
				string key = item.Business_name.Trim() + "|" + item.Phone + "|" + Convert.ToString(item.Address).Trim();
				if (!_seenGmapKeys.Add(key))
				{
					continue;
				}
				_DataItem_GoogleMapList.Add(item);
				do_add_new_data_row(item);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Browser.ScrapeGoogleMaps", ex);
		}
	}

	private async void perfotmScroller()
	{
		int scrollTopValue = 0;
		int _sameCOunter = 0;
		try
		{
			while (!isEnd)
			{
				if (isGmap)
				{
					await ScrapeGoogleMapsAsync();
				}
				string scrollScript = "(function(){try{" +
					"var pane=[...document.querySelectorAll('.m6QErb.DxyBCb.kA9KIf')].find(function(e){return e&&e.scrollHeight>e.clientHeight;})||document.querySelector('div[role=\"feed\"]');" +
					"if(!pane)return 'none';pane.scrollTop=pane.scrollHeight;return String(pane.scrollTop);}catch(e){return 'none';}})()";
				string text = await webView.ExecuteScriptAsync(scrollScript);
				await Task.Delay(((scollDelay == 0) ? 4 : scollDelay) * 1000);
				int num = scrollTopValue;
				string clean = (text ?? "").Trim('"');
				if (clean != "none" && double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
				{
					scrollTopValue = (int)result;
				}
				if (scrollTopValue == num)
				{
					_sameCOunter++;
				}
				if (_sameCOunter > 7)
				{
					if (isGmap)
					{
						await ScrapeGoogleMapsAsync();
					}
					isEnd = true;
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Browser", ex);
		}
		OnSearch_Completed(null);
	}

	private void UpdateAddressBar(object sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
		try
		{
			string text = e.TryGetWebMessageAsString();
			if (text.StartsWith(":svpl:"))
			{
				return;
			}
			if (text.StartsWith("url="))
			{
				string text2 = text.Replace("url=", "");
				if (!text2.Contains(AppContext.BaseDirectory.TrimEnd('\\').Replace('\\', '/') + "/config/"))
				{
					if (text2 != "https://ntp.msn.com/edge/ntp?locale=en&dsp=0&sp=Google")
					{
						addressBar.Text = text2;
					}
					else
					{
						addressBar.Text = "Where do you want to go today?";
					}
				}
			}
			text.StartsWith("title=");
		}
		catch (Exception)
		{
			string source = e.Source;
			addressBar.Text = source;
		}
	}

	private bool IsValidURL(string URL)
	{
		string pattern = "^(?:http(s)?:\\/\\/)?[\\w.-]+(?:\\.[\\w\\.-]+)+[\\w\\-\\._~:/?#[\\]@!\\$&'\\(\\)\\*\\+,;=.]+$";
		Regex regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
		return regex.IsMatch(URL);
	}

	private bool hasProtocol(string url)
	{
		string[] array = protocols;
		foreach (string value in array)
		{
			if (url.StartsWith(value))
			{
				return true;
			}
		}
		return false;
	}

	private bool isUrl(string url)
	{
		Regex regex = new Regex("^(^|\\s)((https?:\\/\\/)?[\\w-]+(\\.[\\w-]+)+\\.?(:\\d+)?(\\/\\S*)?)$");
		return regex.IsMatch(url);
	}

	private void addressBar_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Return && webView != null && webView.CoreWebView2 != null)
		{
			addressBar.Text = addressBar.Text.Replace("\u202d", "");
			if (hasProtocol(addressBar.Text))
			{
				webView.CoreWebView2.Navigate(addressBar.Text);
			}
			else if (isUrl(addressBar.Text))
			{
				webView.CoreWebView2.Navigate("http://" + addressBar.Text);
			}
			else if (addressBar.Text.StartsWith("sv:"))
			{
				webView.CoreWebView2.Navigate(AppContext.BaseDirectory.TrimEnd('\\') + "/config/" + addressBar.Text.Replace("sv:", "") + ".html");
			}
			else
			{
				webView.CoreWebView2.Navigate("https://www.google.com/search?q=" + addressBar.Text.Replace(' ', '+'));
			}
		}
	}

	private void back_Click(object sender, EventArgs e)
	{
		webView.CoreWebView2?.ExecuteScriptAsync("window.history.back();");
	}

	private void next_Click(object sender, EventArgs e)
	{
		webView.CoreWebView2?.ExecuteScriptAsync("window.history.forward();");
	}

	private void refresh_Click(object sender, EventArgs e)
	{
		webView.CoreWebView2?.ExecuteScriptAsync("location.reload();");
	}

	public async Task<List<string>> GetAllLinks()
	{
		if (webView.CoreWebView2 == null)
		{
			return new List<string>();
		}
		string html = System.Text.Json.JsonSerializer.Deserialize<string>(await webView.ExecuteScriptAsync("document.documentElement.outerHTML;"));
		HtmlAgilityPack.HtmlDocument htmlDocument = new HtmlAgilityPack.HtmlDocument();
		htmlDocument.LoadHtml(html);
		return (from href in htmlDocument.DocumentNode.SelectNodes("//a[@href]")?.Select((HtmlNode a) => a.GetAttributeValue("href", string.Empty).Trim())
			where !string.IsNullOrEmpty(href) && href.StartsWith("https://chat.whatsapp.com/")
			select href).ToList() ?? new List<string>();
	}

	private void Browser_FormClosed(object sender, FormClosedEventArgs e)
	{
		OnbroserClose(e);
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
		this.addressBar = new MaterialSkin.Controls.MaterialTextBox2();
		this.refresh = new MaterialSkin.Controls.MaterialButton();
		this.next = new MaterialSkin.Controls.MaterialButton();
		this.back = new MaterialSkin.Controls.MaterialButton();
		this.webView = new Microsoft.Web.WebView2.WinForms.WebView2();
		this.materialLabel1 = new MaterialSkin.Controls.MaterialLabel();
		this.materialCard1.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.webView).BeginInit();
		base.SuspendLayout();
		this.materialCard1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.materialCard1.BackColor = System.Drawing.Color.FromArgb(255, 255, 255);
		this.materialCard1.Controls.Add(this.materialLabel1);
		this.materialCard1.Controls.Add(this.addressBar);
		this.materialCard1.Controls.Add(this.refresh);
		this.materialCard1.Controls.Add(this.next);
		this.materialCard1.Controls.Add(this.back);
		this.materialCard1.Controls.Add(this.webView);
		this.materialCard1.Depth = 0;
		this.materialCard1.ForeColor = System.Drawing.Color.FromArgb(222, 0, 0, 0);
		this.materialCard1.Location = new System.Drawing.Point(7, 92);
		this.materialCard1.Margin = new System.Windows.Forms.Padding(14);
		this.materialCard1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialCard1.Name = "materialCard1";
		this.materialCard1.Padding = new System.Windows.Forms.Padding(14);
		this.materialCard1.Size = new System.Drawing.Size(1026, 669);
		this.materialCard1.TabIndex = 0;
		this.addressBar.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.addressBar.AnimateReadOnly = false;
		this.addressBar.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
		this.addressBar.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
		this.addressBar.Depth = 0;
		this.addressBar.Font = new System.Drawing.Font("Microsoft Sans Serif", 16f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.addressBar.HideSelection = true;
		this.addressBar.LeadingIcon = null;
		this.addressBar.Location = new System.Drawing.Point(186, 7);
		this.addressBar.MaxLength = 32767;
		this.addressBar.MouseState = MaterialSkin.MouseState.OUT;
		this.addressBar.Name = "addressBar";
		this.addressBar.PasswordChar = '\0';
		this.addressBar.PrefixSuffixText = null;
		this.addressBar.ReadOnly = false;
		this.addressBar.RightToLeft = System.Windows.Forms.RightToLeft.No;
		this.addressBar.SelectedText = "";
		this.addressBar.SelectionLength = 0;
		this.addressBar.SelectionStart = 0;
		this.addressBar.ShortcutsEnabled = true;
		this.addressBar.Size = new System.Drawing.Size(823, 48);
		this.addressBar.TabIndex = 5;
		this.addressBar.TabStop = false;
		this.addressBar.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
		this.addressBar.TrailingIcon = null;
		this.addressBar.UseSystemPasswordChar = false;
		this.addressBar.KeyDown += new System.Windows.Forms.KeyEventHandler(addressBar_KeyDown);
		this.refresh.AutoSize = false;
		this.refresh.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.refresh.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.refresh.Depth = 0;
		this.refresh.HighEmphasis = true;
		this.refresh.Icon = HelloWhats.Properties.Resources.icons8_refresh_24px;
		this.refresh.Location = new System.Drawing.Point(121, 11);
		this.refresh.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.refresh.MouseState = MaterialSkin.MouseState.HOVER;
		this.refresh.Name = "refresh";
		this.refresh.NoAccentTextColor = System.Drawing.Color.Empty;
		this.refresh.Size = new System.Drawing.Size(50, 50);
		this.refresh.TabIndex = 4;
		this.refresh.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.refresh.UseAccentColor = false;
		this.refresh.UseVisualStyleBackColor = true;
		this.refresh.Click += new System.EventHandler(refresh_Click);
		this.next.AutoSize = false;
		this.next.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.next.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.next.Depth = 0;
		this.next.HighEmphasis = true;
		this.next.Icon = HelloWhats.Properties.Resources.icons8_fwd_24px;
		this.next.Location = new System.Drawing.Point(67, 11);
		this.next.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.next.MouseState = MaterialSkin.MouseState.HOVER;
		this.next.Name = "next";
		this.next.NoAccentTextColor = System.Drawing.Color.Empty;
		this.next.Size = new System.Drawing.Size(50, 50);
		this.next.TabIndex = 3;
		this.next.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.next.UseAccentColor = false;
		this.next.UseVisualStyleBackColor = true;
		this.next.Click += new System.EventHandler(next_Click);
		this.back.AutoSize = false;
		this.back.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this.back.Density = MaterialSkin.Controls.MaterialButton.MaterialButtonDensity.Default;
		this.back.Depth = 0;
		this.back.HighEmphasis = true;
		this.back.Icon = HelloWhats.Properties.Resources.icons8_back_24px;
		this.back.Location = new System.Drawing.Point(14, 11);
		this.back.Margin = new System.Windows.Forms.Padding(4, 6, 4, 6);
		this.back.MouseState = MaterialSkin.MouseState.HOVER;
		this.back.Name = "back";
		this.back.NoAccentTextColor = System.Drawing.Color.Empty;
		this.back.Size = new System.Drawing.Size(50, 50);
		this.back.TabIndex = 2;
		this.back.Type = MaterialSkin.Controls.MaterialButton.MaterialButtonType.Contained;
		this.back.UseAccentColor = false;
		this.back.UseVisualStyleBackColor = true;
		this.back.Click += new System.EventHandler(back_Click);
		this.webView.AllowExternalDrop = true;
		this.webView.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		this.webView.CreationProperties = null;
		this.webView.DefaultBackgroundColor = System.Drawing.Color.White;
		this.webView.Location = new System.Drawing.Point(14, 67);
		this.webView.Name = "webView";
		this.webView.Size = new System.Drawing.Size(998, 585);
		this.webView.TabIndex = 1;
		this.webView.ZoomFactor = 1.0;
		this.materialLabel1.AutoSize = true;
		this.materialLabel1.Depth = 0;
		this.materialLabel1.Font = new System.Drawing.Font("Roboto", 14f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
		this.materialLabel1.Location = new System.Drawing.Point(18, 71);
		this.materialLabel1.MouseState = MaterialSkin.MouseState.HOVER;
		this.materialLabel1.Name = "materialLabel1";
		this.materialLabel1.Size = new System.Drawing.Size(107, 19);
		this.materialLabel1.TabIndex = 6;
		this.materialLabel1.Text = "materialLabel1";
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.ClientSize = new System.Drawing.Size(1040, 778);
		base.Controls.Add(this.materialCard1);
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "Browser";
		this.Text = "Browser";
		base.FormClosed += new System.Windows.Forms.FormClosedEventHandler(Browser_FormClosed);
		base.Load += new System.EventHandler(Browser_Load);
		this.materialCard1.ResumeLayout(false);
		this.materialCard1.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.webView).EndInit();
		base.ResumeLayout(false);
	}
}
