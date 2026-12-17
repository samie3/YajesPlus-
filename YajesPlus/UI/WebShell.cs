using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace YajesPlus.UI;

public sealed class WebShell : UserControl
{
	private const string HostName = "yajes.local";

	private WebView2 webView = new WebView2();

	private readonly Timer bootWatchdog = new Timer { Interval = 25000 };

	private int bootRecoveryStage;

	private DateTime lastCrashRestart = DateTime.MinValue;

	private readonly Panel loading = new Panel();

	private readonly Panel loadingMark = new Panel();

	private readonly Label loadingTitle = new Label();

	private readonly Label loadingText = new Label();

	private readonly Label loadingTextArabic = new Label();

	private readonly BrandProgress loadingProgress = new BrandProgress();

	private readonly Timer loadingSlowTimer = new Timer { Interval = 12000 };

	private readonly Panel fallback = new Panel();

	private readonly Label fallbackTitle = new Label();

	private readonly Label fallbackDetail = new Label();

	private bool initializing;

	private bool initialized;

	public event EventHandler<string> CommandReceived;

	public string RuntimeVersion { get; private set; } = "";

	public bool IsReady => initialized && webView.CoreWebView2 != null;

	public WebShell()
	{
		BackColor = BrandVisuals.Canvas;
		webView.Dock = DockStyle.Fill;
		webView.DefaultBackgroundColor = Color.FromArgb(245, 246, 248);
		webView.Visible = false;
		webView.NavigationCompleted += WebViewNavigationCompleted;
		webView.CoreWebView2InitializationCompleted += WebViewInitializationCompleted;
		Controls.Add(webView);
		bootWatchdog.Tick += BootWatchdogTick;

		loading.Dock = DockStyle.Fill;
		loading.BackColor = BrandVisuals.Canvas;
		loadingMark.Size = new Size(56, 56);
		loadingMark.BackColor = BrandVisuals.Canvas;
		loadingMark.Paint += (sender, e) => BrandVisuals.DrawLogo(e.Graphics, new Rectangle(0, 0, loadingMark.Width, loadingMark.Height));
		loadingTitle.Text = "Yajes Plus";
		loadingTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
		loadingTitle.ForeColor = BrandVisuals.Ink;
		loadingTitle.BackColor = BrandVisuals.Canvas;
		loadingTitle.TextAlign = ContentAlignment.MiddleCenter;
		loadingTitle.AutoSize = false;
		loadingText.Text = "Preparing your workspace…";
		loadingText.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
		loadingText.ForeColor = BrandVisuals.Muted;
		loadingText.BackColor = BrandVisuals.Canvas;
		loadingText.TextAlign = ContentAlignment.MiddleCenter;
		loadingText.AutoSize = false;
		loadingTextArabic.Text = "جارٍ تجهيز مساحة العمل…";
		loadingTextArabic.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
		loadingTextArabic.ForeColor = BrandVisuals.Muted;
		loadingTextArabic.BackColor = BrandVisuals.Canvas;
		loadingTextArabic.TextAlign = ContentAlignment.MiddleCenter;
		loadingTextArabic.RightToLeft = RightToLeft.Yes;
		loadingTextArabic.AutoSize = false;
		loadingProgress.BackColor = BrandVisuals.Canvas;
		loadingSlowTimer.Tick += (sender, e) =>
		{
			loadingSlowTimer.Stop();
			if (loading.Visible)
			{
				loadingText.Text = "Still preparing. The first start can take up to a minute…";
				loadingTextArabic.Text = "ما زلنا نجهّز مساحة العمل. قد يستغرق التشغيل الأول دقيقة…";
			}
		};
		loading.VisibleChanged += (sender, e) =>
		{
			loadingSlowTimer.Stop();
			if (loading.Visible)
			{
				loadingSlowTimer.Start();
			}
		};
		loading.Controls.Add(loadingTitle);
		loading.Controls.Add(loadingTextArabic);
		loading.Controls.Add(loadingProgress);
		loading.Controls.Add(loadingMark);
		loading.Controls.Add(loadingText);
		loading.Resize += (sender, e) => LayoutLoading();
		Controls.Add(loading);

		fallback.Dock = DockStyle.Fill;
		fallback.BackColor = Color.FromArgb(245, 246, 248);
		fallback.Visible = false;
		fallbackTitle.Text = "The workspace could not be loaded";
		fallbackTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
		fallbackTitle.ForeColor = Color.FromArgb(16, 24, 40);
		fallbackTitle.TextAlign = ContentAlignment.MiddleCenter;
		fallbackTitle.AutoSize = false;
		fallbackDetail.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
		fallbackDetail.ForeColor = Color.FromArgb(102, 112, 133);
		fallbackDetail.TextAlign = ContentAlignment.MiddleCenter;
		fallbackDetail.AutoSize = false;
		fallback.Controls.Add(fallbackTitle);
		fallback.Controls.Add(fallbackDetail);
		fallback.Resize += (sender, e) => LayoutFallback();
		Controls.Add(fallback);
		LayoutLoading();
		LayoutFallback();
	}

	public async Task InitializeAsync()
	{
		if (initialized || initializing)
		{
			return;
		}
		initializing = true;
		try
		{
			StartupTrace.Mark("WebShell.InitializeAsync start");
			if (!Utils.EnsureWebView2Runtime())
			{
				ShowFallback(Strings.IsRTL() ? "يلزم Microsoft Edge WebView2 لفتح مساحة العمل." : "Microsoft Edge WebView2 is required to open the workspace.", Strings.IsRTL() ? "ثبّت WebView2 Evergreen Runtime المجاني ثم أعد فتح ياجس بلس." : "Install the free WebView2 Evergreen Runtime, then reopen Yajes Plus.");
				return;
			}
			string userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YajesPlus", "WebView2");
			Directory.CreateDirectory(userData);
			CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, userData, null);
			StartupTrace.Mark("WebShell environment created");
			await webView.EnsureCoreWebView2Async(environment);
			StartupTrace.Mark("WebShell core ready");
			if (webView.IsDisposed || webView.CoreWebView2 == null)
			{
				ShowFallback(Strings.IsRTL() ? "تعذر تحميل مساحة العمل." : "The workspace could not be loaded.", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وافتحه مجددًا." : "Please close any other copy of Yajes Plus and open it again.");
				return;
			}
			CoreWebView2 core = webView.CoreWebView2;
			RuntimeVersion = CoreWebView2Environment.GetAvailableBrowserVersionString() ?? "";
			core.Settings.AreDefaultContextMenusEnabled = false;
			core.Settings.AreDevToolsEnabled = false;
			core.Settings.IsStatusBarEnabled = false;
			core.Settings.IsZoomControlEnabled = false;
			core.Settings.AreBrowserAcceleratorKeysEnabled = false;
			core.Settings.IsSwipeNavigationEnabled = false;
			core.WebMessageReceived += CoreWebMessageReceived;
			core.NavigationStarting += CoreNavigationStarting;
			core.NewWindowRequested += CoreNewWindowRequested;
			core.ProcessFailed += CoreProcessFailed;
			core.SetVirtualHostNameToFolderMapping(HostName, Path.Combine(AppContext.BaseDirectory, "WebUI"), CoreWebView2HostResourceAccessKind.DenyCors);
			initialized = true;
			core.Navigate("https://" + HostName + "/index.html");
			StartupTrace.Mark("WebShell navigated");
		}
		catch (Exception ex)
		{
			Utils.LogError("WebShell", ex);
			ShowFallback(Strings.IsRTL() ? "تعذر تحميل مساحة العمل." : "The workspace could not be loaded.", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وافتحه مجددًا." : "Please close any other copy of Yajes Plus and open it again.");
		}
		finally
		{
			initializing = false;
		}
	}

	public void PostObject(object payload)
	{
		if (!IsReady)
		{
			return;
		}
		try
		{
			webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(payload));
		}
		catch (Exception ex)
		{
			Utils.LogError("WebShell.Post", ex);
		}
	}

	public void Reload()
	{
		try
		{
			webView.CoreWebView2?.Reload();
		}
		catch (Exception)
		{
		}
	}

	private void CoreWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
		if (e.Source == null || !e.Source.StartsWith("https://" + HostName + "/", StringComparison.OrdinalIgnoreCase))
		{
			Utils.LogError("WebShell.Origin", new InvalidOperationException("Rejected web message from " + (e.Source ?? "(null)")));
			return;
		}
		string json = e.WebMessageAsJson;
		if (string.IsNullOrWhiteSpace(json))
		{
			return;
		}
		bootWatchdog.Stop();
		CommandReceived?.Invoke(this, json);
	}

	private void CoreNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
	{
		if (e.Uri.StartsWith("https://" + HostName + "/", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		e.Cancel = true;
		OpenExternal(e.Uri);
	}

	private void CoreNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
	{
		e.Handled = true;
		OpenExternal(e.Uri);
	}

	private static void OpenExternal(string uri)
	{
		if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri target) || (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps))
		{
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(target.AbsoluteUri) { UseShellExecute = true });
		}
		catch (Exception)
		{
		}
	}

	private void CoreProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs e)
	{
		try
		{
			Utils.LogError("WebShell.ProcessFailed", new InvalidOperationException("WebView2 process failed: " + e.ProcessFailedKind));
			if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
			{
				if ((DateTime.UtcNow - lastCrashRestart).TotalSeconds < 15.0)
				{
					return;
				}
				lastCrashRestart = DateTime.UtcNow;
				BeginInvoke((MethodInvoker)RecreateWebView);
				return;
			}
			if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessUnresponsive)
			{
				return;
			}
			BeginInvoke((MethodInvoker)delegate
			{
				try
				{
					webView.Reload();
				}
				catch (Exception ex)
				{
					Utils.LogError("WebShell.ProcessFailed.Reload", ex);
					ShowFallback(Strings.IsRTL() ? "توقفت مساحة العمل عن الاستجابة." : "The workspace stopped responding.", Strings.IsRTL() ? "تمت إعادة تشغيلها. إذا تكرر ذلك، أعد فتح ياجس بلس." : "It was restarted. If this keeps happening, reopen Yajes Plus.");
				}
			});
		}
		catch (Exception ex)
		{
			Utils.LogError("WebShell.ProcessFailed", ex);
		}
	}

	private void RecreateWebView()
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		try
		{
			Controls.Remove(webView);
			webView.Dispose();
			webView = new WebView2
			{
				Dock = DockStyle.Fill,
				DefaultBackgroundColor = Color.FromArgb(245, 246, 248),
				Visible = false
			};
			webView.NavigationCompleted += WebViewNavigationCompleted;
			webView.CoreWebView2InitializationCompleted += WebViewInitializationCompleted;
			Controls.Add(webView);
			initialized = false;
			initializing = false;
			bootWatchdog.Stop();
			fallback.Visible = false;
			loading.Visible = true;
			loading.BringToFront();
			_ = InitializeAsync();
		}
		catch (Exception ex)
		{
			Utils.LogError("WebShell.Recreate", ex);
			ShowFallback(Strings.IsRTL() ? "تعذر إعادة فتح مساحة العمل." : "The workspace could not be reopened.", Strings.IsRTL() ? "أغلق ياجس بلس وأعد فتحه." : "Please close and reopen Yajes Plus.");
		}
	}

	private void WebViewInitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
	{
		if (!e.IsSuccess)
		{
			Utils.LogError("WebShell.Init", e.InitializationException);
			ShowFallback(Strings.IsRTL() ? "تعذر تحميل مساحة العمل." : "The workspace could not be loaded.", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وافتحه مجددًا." : "Please close any other copy of Yajes Plus and open it again.");
		}
	}

	private void WebViewNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		if (e.IsSuccess)
		{
			loading.Visible = false;
			webView.Visible = true;
			webView.BringToFront();
			bootWatchdog.Stop();
			bootWatchdog.Start();
			return;
		}
		ShowFallback(Strings.IsRTL() ? "تعذر فتح مساحة العمل." : "The workspace could not be opened.", Strings.IsRTL() ? "تعذر تحميل الواجهة. جرّب إعادة فتح التطبيق." : "The local interface failed to load. Try reopening the app.");
	}

	private void BootWatchdogTick(object sender, EventArgs e)
	{
		bootWatchdog.Stop();
		if (bootRecoveryStage >= 2)
		{
			return;
		}
		bootRecoveryStage++;
		if (bootRecoveryStage == 1)
		{
			Utils.LogError("WebShell.BootTimeout", new TimeoutException("The web interface did not start in time; reloading once."));
			try
			{
				webView.CoreWebView2?.Reload();
			}
			catch (Exception ex)
			{
				Utils.LogError("WebShell.BootReload", ex);
			}
			return;
		}
		Utils.LogError("WebShell.BootTimeout", new TimeoutException("The web interface still did not start; recreating the web view."));
		RecreateWebView();
	}

	private void LayoutLoading()
	{
		int width = loading.ClientSize.Width;
		int center = width / 2;
		int y = Math.Max(0, loading.ClientSize.Height / 2 - 92);
		loadingMark.SetBounds(center - 28, y, 56, 56);
		loadingTitle.SetBounds(0, y + 68, width, 30);
		loadingText.SetBounds(0, y + 100, width, 22);
		loadingTextArabic.SetBounds(0, y + 122, width, 22);
		loadingProgress.SetBounds(center - 120, y + 158, 240, 4);
	}

	private void LayoutFallback()
	{
		int width = Math.Max(0, fallback.ClientSize.Width);
		fallbackTitle.SetBounds(0, Math.Max(0, fallback.ClientSize.Height / 2 - 44), width, 34);
		fallbackDetail.SetBounds(24, fallback.ClientSize.Height / 2 + 6, Math.Max(0, width - 48), 56);
	}

	private void ShowFallback(string title, string detail)
	{
		loading.Visible = false;
		webView.Visible = false;
		fallback.Visible = true;
		fallbackTitle.Text = title;
		fallbackDetail.Text = detail;
		fallback.BringToFront();
		LayoutFallback();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			try
			{
				bootWatchdog.Stop();
				bootWatchdog.Dispose();
				loadingSlowTimer.Stop();
				loadingSlowTimer.Dispose();
				webView.Dispose();
			}
			catch (Exception)
			{
			}
		}
		base.Dispose(disposing);
	}
}
