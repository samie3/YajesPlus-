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
	private const string HostName = WebUiAssets.HostName;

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

	private readonly Button fallbackRetry = new Button();

	private readonly Button fallbackHelp = new Button();

	// Hard limit for the "Preparing your workspace" screen: if the page has not talked to the app within this time
	// (WebView2 never initialized, navigation never finished, or the page never sent "ready"), show a clear
	// bilingual message with Try again / Get help instead of waiting forever, and log which step it was stuck on.
	private readonly Timer startupWatchdog = new Timer { Interval = StartupStatus.TimeoutMilliseconds };

	private string bootStage = "not started";

	private int startupAttempts;

	private bool pageResponded;

	private bool initializing;

	private bool initialized;

	public event EventHandler<string> CommandReceived;

	public string RuntimeVersion { get; private set; } = "";

	public bool IsReady => initialized && webView.CoreWebView2 != null;

	public WebShell()
	{
		// Start the WebView2 environment now; InitializeAsync picks it up once the window is shown.
		WebUiAssets.Prewarm();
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
		StyleFallbackButton(fallbackRetry, "Try again  /  حاول مرة أخرى", primary: true);
		StyleFallbackButton(fallbackHelp, "Get help  /  المساعدة", primary: false);
		fallbackRetry.Visible = false;
		fallbackHelp.Visible = false;
		fallbackRetry.Click += (sender, e) => RetryStartup();
		fallbackHelp.Click += (sender, e) => OpenExternal(AppLinks.Site);
		startupWatchdog.Tick += StartupWatchdogTick;
		fallback.Controls.Add(fallbackTitle);
		fallback.Controls.Add(fallbackDetail);
		fallback.Controls.Add(fallbackRetry);
		fallback.Controls.Add(fallbackHelp);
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
		pageResponded = false;
		// A retry replaces the WebView2 control; an older attempt that finishes late must not touch the new one.
		WebView2 view = webView;
		if (!startupWatchdog.Enabled)
		{
			startupWatchdog.Start();
		}
		try
		{
			SetStage("checking the WebView2 runtime");
			if (!Utils.EnsureWebView2Runtime())
			{
				ShowFallback(Strings.IsRTL() ? "يلزم Microsoft Edge WebView2 لفتح مساحة العمل." : "Microsoft Edge WebView2 is required to open the workspace.", Strings.IsRTL() ? "ثبّت WebView2 Evergreen Runtime المجاني ثم أعد فتح ياجس بلس." : "Install the free WebView2 Evergreen Runtime, then reopen Yajes Plus.", canRetry: false);
				return;
			}
			// After a start that timed out, use a fresh profile folder: a profile still locked by a stuck WebView2
			// process is the usual reason initialization never completes.
			string userData = AppPaths.WebView2Folder(startupAttempts > 0 ? "WebView2-recovery" : "WebView2");
			Directory.CreateDirectory(userData);
			Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", userData);
			if (StartupStatus.SimulateHang && startupAttempts == 0)
			{
				// Installer tests only (YAJES_SIMULATE_STARTUP_HANG=1): since 1.0.30 the free trial opens the workspace
				// on the test runner, so the workspace loading screen proves the timeout message too (ActivateOnline does
				// the same). Try again (attempt 2) loads normally.
				SetStage("simulated hang (installer test)");
				return;
			}
			SetStage("creating the WebView2 environment (" + userData + ")");
			// No environment options here on purpose: this user data folder is shared with the activation window and with
			// tool WebViews created from WEBVIEW2_USER_DATA_FOLDER, and WebView2 refuses a second environment on the same
			// folder whose options (Language included) differ. Digits and dates are made locale-proof in the page
			// itself instead (Latin digits, explicit Gregorian formats, text fields for numbers, times and dates).
			// The environment started early by WebUiAssets.Prewarm() is reused on a normal start; a recovery retry makes its own.
			CoreWebView2Environment environment = await WebUiAssets.GetEnvironmentAsync(userData, startupAttempts == 0);
			if (view != webView)
			{
				return;
			}
			SetStage("starting WebView2");
			await view.EnsureCoreWebView2Async(environment);
			if (view != webView)
			{
				return;
			}
			SetStage("WebView2 ready");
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
			SetStage("preparing the workspace files");
			await WebUiAssets.AttachAsync(core, userData, "workspace");
			if (view != webView)
			{
				return;
			}
			initialized = true;
			SetStage("loading the workspace page");
			core.Navigate(WebUiAssets.PageUrl(Edition.Store ? "store.html" : "index.html"));
		}
		catch (Exception ex)
		{
			if (view != webView)
			{
				return;
			}
			Utils.LogError("WebShell", ex);
			ShowFallback(Strings.IsRTL() ? "تعذر تحميل مساحة العمل." : "The workspace could not be loaded.", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وافتحه مجددًا." : "Please close any other copy of Yajes Plus and open it again.");
		}
		finally
		{
			if (view == webView)
			{
				initializing = false;
			}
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
		if (!pageResponded)
		{
			pageResponded = true;
			startupWatchdog.Stop();
			SetStage("workspace page responded");
			StartupStatus.Mark("workspace-ready");
		}
		CommandReceived?.Invoke(this, json);
	}

	private void CoreNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
	{
		if (WebUiAssets.IsAppUrl(e.Uri))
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
		if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri target))
		{
			return;
		}
		// Mail links only for the support address; everything else must be a web page.
		bool supportMail = target.Scheme == Uri.UriSchemeMailto && string.Equals(target.UserInfo + "@" + target.Host, AppLinks.SupportEmail, StringComparison.OrdinalIgnoreCase);
		if (!supportMail && target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps)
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
		if (sender != webView)
		{
			return;
		}
		if (!e.IsSuccess)
		{
			Utils.LogError("WebShell.Init", e.InitializationException);
			ShowFallback(Strings.IsRTL() ? "تعذر تحميل مساحة العمل." : "The workspace could not be loaded.", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وافتحه مجددًا." : "Please close any other copy of Yajes Plus and open it again.");
		}
	}

	private void WebViewNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		if (sender != webView)
		{
			return;
		}
		// The one-time local storage migration page (old host) is never shown.
		if (WebUiAssets.IsLegacyUrl(webView.CoreWebView2?.Source))
		{
			return;
		}
		if (e.IsSuccess)
		{
			if (!pageResponded)
			{
				SetStage("workspace page loaded, waiting for it to start");
			}
			loading.Visible = false;
			webView.Visible = true;
			webView.BringToFront();
			bootWatchdog.Stop();
			bootWatchdog.Start();
			return;
		}
		// A navigation replaced by the next one (for example the storage copy page cut short) is not a failure.
		if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled)
		{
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
		ShowStartupTimeout("the workspace page did not start after a reload");
	}

	private void SetStage(string stage)
	{
		bootStage = stage;
		StartupStatus.Mark("workspace: " + stage);
	}

	private void StartupWatchdogTick(object sender, EventArgs e)
	{
		startupWatchdog.Stop();
		if (pageResponded || IsDisposed)
		{
			return;
		}
		ShowStartupTimeout("stuck at: " + bootStage);
	}

	private void ShowStartupTimeout(string cause)
	{
		startupWatchdog.Stop();
		bootWatchdog.Stop();
		string message = "The workspace did not open within " + startupWatchdog.Interval / 1000 + " s (attempt " + (startupAttempts + 1) + "); " + cause + ".";
		Utils.LogError("WebShell.StartupTimeout", new TimeoutException(message));
		StartupStatus.Mark("startup-timeout: " + cause);
		ShowFallback("Yajes Plus is taking too long to open\nتأخر ياجس بلس في الفتح",
			"Click Try again. If it still does not open, restart Windows, make sure Microsoft Edge WebView2 Runtime is installed, then contact support with the file " + StartupStatus.FilePath + ".\n" +
			"\u202Bاضغط \"حاول مرة أخرى\". إذا لم يُفتح، أعد تشغيل ويندوز وتأكد من تثبيت Microsoft Edge WebView2 Runtime، ثم تواصل مع الدعم وأرسل الملف أعلاه.\u202C",
			canRetry: true);
	}

	private void RetryStartup()
	{
		startupAttempts++;
		StartupStatus.Mark("workspace: retry " + startupAttempts + " requested");
		bootRecoveryStage = 0;
		RecreateWebView();
	}

	private static void StyleFallbackButton(Button button, string text, bool primary)
	{
		button.Text = text;
		button.FlatStyle = FlatStyle.Flat;
		button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
		button.BackColor = primary ? BrandVisuals.Navy : Color.White;
		button.ForeColor = primary ? Color.White : BrandVisuals.Ink;
		button.FlatAppearance.BorderColor = primary ? BrandVisuals.Navy : Color.FromArgb(208, 213, 221);
		button.Cursor = Cursors.Hand;
		button.Size = new Size(200, 36);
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
		int middle = fallback.ClientSize.Height / 2;
		bool buttons = fallbackRetry.Visible;
		int top = buttons ? middle - 110 : middle - 44;
		fallbackTitle.SetBounds(0, Math.Max(0, top), width, buttons ? 60 : 34);
		fallbackDetail.SetBounds(24, Math.Max(0, top + (buttons ? 66 : 50)), Math.Max(0, width - 48), buttons ? 90 : 56);
		int left = Math.Max(0, (width - 416) / 2);
		fallbackRetry.SetBounds(left, top + 168, 200, 36);
		fallbackHelp.SetBounds(left + 216, top + 168, 200, 36);
	}

	private void ShowFallback(string title, string detail, bool canRetry = true)
	{
		startupWatchdog.Stop();
		bootWatchdog.Stop();
		StartupStatus.Mark("workspace: showing message: " + title.Replace("\n", " / "));
		fallbackRetry.Visible = canRetry;
		fallbackHelp.Visible = true;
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
				startupWatchdog.Stop();
				startupWatchdog.Dispose();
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
