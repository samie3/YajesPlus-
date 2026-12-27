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

	private IContainer components = null;

	private bool initStarted;

	private DateTime lastCrashRestart = DateTime.MinValue;

	public WebView2 webView21;

	/// <summary>The account (profile) this view signs in as.</summary>
	public string ProfileKey => ProfileId;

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

	/// <summary>1.0.17: starts WhatsApp Web without showing it (auto connect on start with the saved session). The page
	/// loads hidden; showing the view later just shows it.</summary>
	public void InitializeInBackground()
	{
		if (initStarted || IsDisposed || Disposing)
		{
			return;
		}
		try
		{
			_ = Handle;
			_ = webView21.Handle;
		}
		catch (Exception ex)
		{
			Utils.LogError("MainUC.Background", ex);
			return;
		}
		initStarted = true;
		VisibleChanged -= OnVisibleForInit;
		InitBrowser();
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
		if (Edition.Store)
		{
			// Store edition: WhatsApp Web is never opened inside the app and no script is injected into it.
			return;
		}
		await initizated();
		if (webView21.IsDisposed || webView21.CoreWebView2 == null)
		{
			return;
		}
#if STORE_EDITION
		webView21.CoreWebView2.Navigate("about:blank");
#else
		webView21.CoreWebView2.Navigate("https://web.whatsapp.com/");
#endif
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
			// Load the sending helper (wa-js) after every page load, and log page changes (1.0.17).
			WaJs.Watch(webView21);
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
#if STORE_EDITION
	private const string LoginFitScript = "";
#else
	private const string LoginFitScript = @"(function(){
 if(location.hostname!=='web.whatsapp.com'||window.__yjFit)return;window.__yjFit=1;
 var applied=false,pending=0,obs=null,hidden=[],lastCanvas=null,lastSize='';
 function de(){return document.documentElement;}
 function qr(){return document.querySelector('[data-ref] canvas, canvas[aria-label]');}
 function reset(){lastCanvas=null;lastSize='';if(!applied)return;applied=false;de().style.zoom='';hidden.forEach(function(n){n.style.display=n.__yjDisp||'';});hidden=[];}
 function hide(n){if(n.style.display==='none')return;n.__yjDisp=n.style.display;n.style.display='none';hidden.push(n);}
 function cardOf(c){var q=c.getBoundingClientRect(),card=c;while(card.parentElement&&card.parentElement!==document.body){var b=card.getBoundingClientRect();if(b.width>=q.width*2.2&&b.height>=q.height*1.45)break;card=card.parentElement;}return card;}
 function hideBanner(card){var n=card;for(var up=0;up<6&&n&&n.parentElement&&n!==document.body;up++,n=n.parentElement){var sib=n.previousElementSibling;while(sib){var h=sib.getBoundingClientRect().height;if(h>40&&h<260&&!sib.querySelector('canvas')&&sib.querySelector('a[href],button,[role=button]')&&/download|windows|\u062a\u0646\u0632\u064a\u0644|\u0648\u064a\u0646\u062f\u0648\u0632/i.test(sib.textContent||'')){hide(sib);return;}sib=sib.previousElementSibling;}}}
 function fit(){pending=0;
  if(document.getElementById('side')||document.getElementById('pane-side')){reset();if(obs){obs.disconnect();obs=null;}return;}
  var c=qr();if(!c||!c.getBoundingClientRect().width){reset();return;}
  var size=outerWidth+'x'+outerHeight;if(applied&&c===lastCanvas&&size===lastSize)return;
  applied=true;lastCanvas=c;lastSize=size;de().style.zoom='';
  var card=cardOf(c);hideBanner(card);
  var r=card.getBoundingClientRect(),bottom=r.bottom+(window.scrollY||0);if(!r.width||!r.height)return;
  var z=Math.min(2,innerWidth*0.94/r.width,innerHeight*0.97/(bottom+16));
  if(z>1.05)de().style.zoom=String(Math.round(z*100)/100);
 }
 function soon(){if(!pending)pending=setTimeout(fit,150);}
 function start(){obs=new MutationObserver(soon);obs.observe(de(),{childList:true,subtree:true});addEventListener('resize',function(){if(outerWidth+'x'+outerHeight!==lastSize){lastCanvas=null;soon();}});soon();}
 if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',start);else start();
})();";
#endif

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
