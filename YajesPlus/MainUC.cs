using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using YajesPlus.Model;
using WASender;

namespace YajesPlus;

public class MainUC : UserControl
{
	private string profileName;

	private string ProfileId;

	private ProxyModel proxyModel;

	private IContainer components;

	private bool initStarted;

	private DateTime lastCrashRestart = DateTime.MinValue;

	public WebView2 webView21;

	public bool _isWPPIJected { get; set; }

	public bool _isFirstMessage { get; set; }

	public MainUC(string _ProfileId, ProxyModel _proxyModel)
	{
		ProfileId = _ProfileId;
		proxyModel = _proxyModel;
		try
		{
			profileName = Path.Combine(Config.GetProfilesFolderPath(), _ProfileId);
			Directory.CreateDirectory(profileName);
		}
		catch (Exception ex)
		{
			Utils.LogError("MainUC.Profile", ex);
		}
		InitializeComponent();
		Controls.Remove(webView21);
		webView21.Dispose();
		webView21 = new WebView2
		{
			Dock = DockStyle.Fill,
			Name = "webView21",
			DefaultBackgroundColor = Color.White,
			Visible = true
		};
		Controls.Add(webView21);
	}

	private void MainUC_Load(object sender, EventArgs e)
	{
		EnsureInitialized();
	}

	public void EnsureInitialized()
	{
		if (initStarted || IsDisposed || Disposing)
		{
			return;
		}
		if (!Visible || !IsHandleCreated)
		{
			VisibleChanged -= OnVisibleForInit;
			VisibleChanged += OnVisibleForInit;
			return;
		}
		initStarted = true;
		VisibleChanged -= OnVisibleForInit;
		BeginInvoke((MethodInvoker)delegate
		{
			if (!Visible || IsDisposed)
			{
				initStarted = false;
				EnsureInitialized();
				return;
			}
			InitBrowser();
		});
	}

	private void OnVisibleForInit(object sender, EventArgs e)
	{
		if (Visible)
		{
			EnsureInitialized();
		}
	}

	public async void InitBrowser()
	{
		await initizated();
		if (webView21.IsDisposed || webView21.CoreWebView2 == null)
		{
			return;
		}
		webView21.CoreWebView2.Navigate("https://web.whatsapp.com/");
	}

	private async Task initizated()
	{
		_ = 2;
		if (!Utils.EnsureWebView2Runtime())
		{
			return;
		}
		try
		{
			string userDataFolder = profileName;
			if (string.IsNullOrWhiteSpace(userDataFolder))
			{
				userDataFolder = Path.Combine(Config.GetProfilesFolderPath(), "DefaultBrowser");
			}
			Directory.CreateDirectory(userDataFolder);
			CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions();
			if (proxyModel != null)
			{
				options.AdditionalBrowserArguments = "--proxy-server=" + proxyModel.Proxy_Server + ":" + proxyModel.Proxy_Port;
			}
			webView21.Visible = true;
			webView21.BringToFront();
			string overrideFolder = Environment.GetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER");
			if (!string.IsNullOrEmpty(overrideFolder))
			{
				Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", null);
			}
			Task<CoreWebView2Environment> creation;
			try
			{
				creation = CoreWebView2Environment.CreateAsync(null, userDataFolder, options);
			}
			finally
			{
				if (!string.IsNullOrEmpty(overrideFolder))
				{
					Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", overrideFolder);
				}
			}
			CoreWebView2Environment environment = await creation;
			await webView21.EnsureCoreWebView2Async(environment);
			if (webView21.IsDisposed || webView21.CoreWebView2 == null)
			{
				return;
			}
			if (proxyModel != null)
			{
				webView21.CoreWebView2.BasicAuthenticationRequested += CoreWebView2_BasicAuthenticationRequested;
			}
			webView21.CoreWebView2.ProcessFailed += CoreWebView2_ProcessFailed;
			ApplyAccountUserAgent();
			_ = webView21.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(LoginFitScript);
		}
		catch (Exception ex)
		{
			Utils.LogError("MainUC", ex);
			if (webView21.IsDisposed)
			{
				return;
			}
			Utils.LogError("MainUC.Init", ex);
			Utils.showError(ex.Message.Contains("compatible Webview2 Runtime") ? Strings.YourComputerdonthaveCompatiblewebviewinstallation : (Strings.IsRTL() ? "تعذر فتح نافذة واتساب. أعد المحاولة." : "The WhatsApp window could not open. Please try again."));
		}
	}

	// WhatsApp Web's sign-in page fills the window: a bigger QR code and no app-download banner. Only while the QR
	// code shows; removed as soon as the chats appear, so the signed-in page is never changed.
	private const string LoginFitScript = @"(function(){
 if(location.hostname!=='web.whatsapp.com'||window.__yjFit)return;window.__yjFit=1;
 var applied=false,pending=0,obs=null,hidden=[],lastCanvas=null,lastSize='';
 function qr(){return document.querySelector('[data-ref] canvas, canvas[aria-label]');}
 function reset(){lastCanvas=null;lastSize='';if(!applied)return;applied=false;document.documentElement.style.zoom='';hidden.forEach(function(n){n.style.display=n.__yjDisp||'';});hidden=[];}
 function hideBanner(c){var links=document.querySelectorAll('a[href*=""/download""]');for(var i=0;i<links.length;i++){var n=links[i];while(n.parentElement&&n.parentElement!==document.body&&!n.parentElement.contains(c))n=n.parentElement;if(n&&!n.contains(c)&&n.style.display!=='none'&&n.getBoundingClientRect().height<260){n.__yjDisp=n.style.display;n.style.display='none';hidden.push(n);}}}
 function fit(){pending=0;
  if(document.getElementById('side')||document.getElementById('pane-side')){reset();if(obs){obs.disconnect();obs=null;}return;}
  var c=qr();if(!c){reset();return;}
  applied=true;hideBanner(c);var size=outerWidth+'x'+outerHeight;if(c===lastCanvas&&size===lastSize)return;lastCanvas=c;lastSize=size;document.documentElement.style.zoom='';
  var cw=c.getBoundingClientRect().width,card=c;if(!cw)return;
  while(card.parentElement&&card.parentElement!==document.body){if(card.getBoundingClientRect().width>=cw*2.2)break;card=card.parentElement;}
  var r=card.getBoundingClientRect();if(!r.width||!r.height)return;
  var z=Math.max(1,Math.min(2.2,Math.min(innerWidth*0.94/r.width,innerHeight*0.88/r.height)));
  if(z>1.03){document.documentElement.style.zoom=String(Math.round(z*100)/100);}
  try{card.scrollIntoView({block:'center',inline:'center'});}catch(e){}
 }
 function soon(){if(!pending)pending=setTimeout(fit,120);}
 function start(){obs=new MutationObserver(soon);obs.observe(document.documentElement,{childList:true,subtree:true});addEventListener('resize',function(){if(outerWidth+'x'+outerHeight!==lastSize){lastCanvas=null;soon();}});soon();}
 if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',start);else start();
})();";

	private void CoreWebView2_BasicAuthenticationRequested(object sender, CoreWebView2BasicAuthenticationRequestedEventArgs e)
	{
		e.Response.UserName = proxyModel.Proxy_UserName;
		e.Response.Password = Utils.UnprotectSecret(proxyModel.Proxy_Password);
	}

	private void ApplyAccountUserAgent()
	{
		try
		{
			if (webView21.IsDisposed || webView21.CoreWebView2 == null || string.IsNullOrWhiteSpace(ProfileId))
			{
				return;
			}
			string current = webView21.CoreWebView2.Settings.UserAgent ?? "";
			if (current.Length == 0 || current.IndexOf("YajesAccount/", StringComparison.Ordinal) >= 0)
			{
				return;
			}
			using SHA256 sha = SHA256.Create();
			byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ProfileId));
			string token = BitConverter.ToString(hash, 0, 4).Replace("-", "").ToLowerInvariant();
			webView21.CoreWebView2.Settings.UserAgent = current + " YajesAccount/" + token;
		}
		catch (Exception ex)
		{
			Utils.LogError("MainUC.UserAgent", ex);
		}
	}

	private void CoreWebView2_ProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs e)
	{
		try
		{
			Utils.LogError("MainUC.ProcessFailed", new InvalidOperationException("WebView2 process failed: " + e.ProcessFailedKind));
			if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
			{
				if ((DateTime.UtcNow - lastCrashRestart).TotalSeconds < 15.0)
				{
					return;
				}
				lastCrashRestart = DateTime.UtcNow;
				BeginInvoke((MethodInvoker)RecreateBrowser);
				return;
			}
			if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessUnresponsive)
			{
				return;
			}
			if ((DateTime.UtcNow - lastCrashRestart).TotalSeconds < 5.0)
			{
				return;
			}
			lastCrashRestart = DateTime.UtcNow;
			BeginInvoke((MethodInvoker)delegate
			{
				try
				{
					if (!IsDisposed && !webView21.IsDisposed && webView21.CoreWebView2 != null)
					{
						webView21.Reload();
					}
				}
				catch (Exception ex)
				{
					Utils.LogError("MainUC.ProcessFailed.Reload", ex);
				}
			});
		}
		catch (Exception ex)
		{
			Utils.LogError("MainUC.ProcessFailed", ex);
		}
	}

	private void RecreateBrowser()
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		try
		{
			Controls.Remove(webView21);
			webView21.Dispose();
			webView21 = new WebView2
			{
				Dock = DockStyle.Fill,
				Name = "webView21",
				DefaultBackgroundColor = Color.White,
				Visible = true
			};
			Controls.Add(webView21);
			initStarted = false;
			InitBrowser();
		}
		catch (Exception ex)
		{
			Utils.LogError("MainUC.Recreate", ex);
			Utils.showError(Strings.IsRTL() ? "تعذر إعادة فتح نافذة واتساب. أعد تشغيل البرنامج." : "The WhatsApp window could not be reopened. Please restart Yajes Plus.");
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
		this.webView21 = new Microsoft.Web.WebView2.WinForms.WebView2();
		((System.ComponentModel.ISupportInitialize)this.webView21).BeginInit();
		base.SuspendLayout();
		this.webView21.AllowExternalDrop = true;
		this.webView21.CreationProperties = null;
		this.webView21.DefaultBackgroundColor = System.Drawing.Color.White;
		this.webView21.Dock = System.Windows.Forms.DockStyle.Fill;
		this.webView21.Location = new System.Drawing.Point(0, 0);
		this.webView21.Name = "webView21";
		this.webView21.Size = new System.Drawing.Size(834, 645);
		this.webView21.TabIndex = 1;
		this.webView21.ZoomFactor = 1.0;
		base.AutoScaleDimensions = new System.Drawing.SizeF(8f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.Controls.Add(this.webView21);
		base.Name = "MainUC";
		base.Size = new System.Drawing.Size(834, 645);
		base.Load += new System.EventHandler(MainUC_Load);
		((System.ComponentModel.ISupportInitialize)this.webView21).EndInit();
		base.ResumeLayout(false);
	}
}
