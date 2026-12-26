using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

public class ActivateOnline : Form
{
	private const string HostName = YajesPlus.UI.WebUiAssets.HostName;

	private const int WM_NCLBUTTONDOWN = 161;

	private const int HTCAPTION = 2;

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private WebView2 webView;

	// The activation screen must never sit on a blank or loading view: if the page has not said "ready" within
	// this time, show a bilingual message with Try again, and log the step it was stuck on.
	private readonly Timer startupWatchdog = new Timer { Interval = StartupStatus.TimeoutMilliseconds };

	private string bootStage = "not started";

	private bool pageReady;

	private readonly Panel fallback;

	// Native start screen over the WebView2 until the activation page has loaded: never an empty window.
	private readonly YajesPlus.UI.StartupSplash splash = new YajesPlus.UI.StartupSplash(showClose: true);

	private readonly Label fallbackTitle;

	private readonly Label fallbackDetail;

	private readonly Button fallbackRetry;

	private readonly Button fallbackClose;

	private bool busy;

	private bool initializing;

	private bool initialized;

	private string language;

	/// <summary>The activation screen. It is shown by the splash screen and, when the main window is opened without a
	/// valid activation, by the main window itself. A valid key turns on LicenseSession and closes it with OK.</summary>
	public ActivateOnline()
	{
		language = ReadLanguage();
		Text = AppTitle(language);
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch (Exception)
		{
		}
		FormBorderStyle = FormBorderStyle.None;
		StartPosition = FormStartPosition.CenterScreen;
		BackColor = Color.FromArgb(245, 246, 248);
		Size = new Size(960, 640);
		ClampToWorkingArea();
		webView = new WebView2
		{
			Dock = DockStyle.Fill,
			DefaultBackgroundColor = Color.FromArgb(245, 246, 248)
		};
		fallback = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = Color.FromArgb(245, 246, 248),
			Visible = false
		};
		fallbackTitle = new Label
		{
			Font = new Font("Segoe UI", 13F, FontStyle.Bold),
			ForeColor = Color.FromArgb(16, 24, 40),
			TextAlign = ContentAlignment.MiddleCenter,
			AutoSize = false
		};
		fallbackDetail = new Label
		{
			Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
			ForeColor = Color.FromArgb(102, 112, 133),
			TextAlign = ContentAlignment.MiddleCenter,
			AutoSize = false
		};
		fallbackRetry = MakeFallbackButton("Try again", primary: true);
		fallbackClose = MakeFallbackButton("Close", primary: false);
		fallbackRetry.Click += async delegate
		{
			StartupStatus.Mark("activation: retry requested");
			if (!pageReady)
			{
				RecreateWebView();
			}
			fallback.Visible = false;
			webView.Visible = true;
			if (!pageReady)
			{
				splash.Visible = true;
				splash.BringToFront();
			}
			await InitializeAsync();
		};
		startupWatchdog.Tick += delegate
		{
			startupWatchdog.Stop();
			if (pageReady || IsDisposed)
			{
				return;
			}
			Utils.LogError("ActivateOnline.StartupTimeout", new TimeoutException("The activation screen did not open within " + startupWatchdog.Interval / 1000 + " s; stuck at: " + bootStage + "."));
			StartupStatus.Mark("startup-timeout: activation stuck at: " + bootStage);
			ShowFallback("The activation screen is taking too long\nتأخر فتح شاشة التفعيل", "Click Try again. If it still does not open, restart Windows and make sure Microsoft Edge WebView2 Runtime is installed. Details: " + StartupStatus.FilePath + "\n\u202Bاضغط \"حاول مرة أخرى\". إذا لم تُفتح، أعد تشغيل ويندوز وتأكد من تثبيت Microsoft Edge WebView2 Runtime.\u202C", canRetry: true);
		};
		fallbackClose.Click += delegate { Close(); };
		splash.CloseRequested += delegate { Close(); };
		splash.MouseDown += delegate
		{
			if (ModifierKeys == Keys.None && Created)
			{
				ReleaseCapture();
				SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
			}
		};
		fallback.Controls.Add(fallbackTitle);
		fallback.Controls.Add(fallbackDetail);
		fallback.Controls.Add(fallbackRetry);
		fallback.Controls.Add(fallbackClose);
		fallback.Resize += delegate { LayoutFallback(); };
		Controls.Add(webView);
		Controls.Add(fallback);
		Controls.Add(splash);
		splash.BringToFront();
	}

	private void HideSplash()
	{
		if (splash.Visible)
		{
			splash.Visible = false;
			StartupStatus.Mark("activation: start screen replaced by the page");
		}
	}

	private static Button MakeFallbackButton(string text, bool primary)
	{
		Button button = new Button
		{
			Text = text,
			FlatStyle = FlatStyle.Flat,
			Font = new Font("Segoe UI", 9F, FontStyle.Regular),
			BackColor = primary ? Color.FromArgb(12, 122, 99) : Color.White,
			ForeColor = primary ? Color.White : Color.FromArgb(52, 64, 84),
			Cursor = Cursors.Hand,
			Size = new Size(110, 34)
		};
		button.FlatAppearance.BorderColor = primary ? Color.FromArgb(12, 122, 99) : Color.FromArgb(208, 213, 221);
		return button;
	}

	protected override async void OnShown(EventArgs e)
	{
		base.OnShown(e);
		await InitializeAsync();
	}

	private async Task InitializeAsync()
	{
		if (initialized || initializing)
		{
			return;
		}
		initializing = true;
		WebView2 view = webView;
		pageReady = false;
		startupWatchdog.Stop();
		startupWatchdog.Start();
		try
		{
			SetStage("checking the WebView2 runtime");
			if (!HasWebView2Runtime())
			{
				ShowFallback(Strings.IsRTL() ? "يلزم Microsoft Edge WebView2" : "Microsoft Edge WebView2 is required", Strings.IsRTL() ? "ثبّت WebView2 Evergreen Runtime المجاني ثم حاول مجددًا." : "Install the free WebView2 Evergreen Runtime, then try again.", canRetry: false);
				return;
			}
			string userData = AppPaths.WebView2Folder();
			Directory.CreateDirectory(userData);
			if (StartupStatus.SimulateHang)
			{
				SetStage("simulated hang (installer test)");
				return;
			}
			SetStage("creating the WebView2 environment (" + userData + ")");
			CoreWebView2Environment environment = await YajesPlus.UI.WebUiAssets.GetEnvironmentAsync(userData, allowPrewarmed: true);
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
			SetStage("loading the activation page");
			if (webView.IsDisposed || webView.CoreWebView2 == null)
			{
				ShowFallback(Strings.IsRTL() ? "تعذر فتح شاشة التفعيل" : "The activation screen could not be opened", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وحاول مجددًا." : "Close any other copy of Yajes Plus and try again.", canRetry: true);
				return;
			}
			CoreWebView2 core = webView.CoreWebView2;
			core.Settings.AreDefaultContextMenusEnabled = false;
			core.Settings.AreDevToolsEnabled = false;
			core.Settings.IsStatusBarEnabled = false;
			core.Settings.IsZoomControlEnabled = false;
			core.Settings.AreBrowserAcceleratorKeysEnabled = false;
			core.Settings.IsSwipeNavigationEnabled = false;
			core.WebMessageReceived += OnWebMessageReceived;
			core.NavigationStarting += OnNavigationStarting;
			core.NewWindowRequested += OnNewWindowRequested;
			core.NavigationCompleted += OnNavigationCompleted;
			await YajesPlus.UI.WebUiAssets.AttachAsync(core, userData, "activation");
			if (view != webView)
			{
				return;
			}
			initialized = true;
			core.Navigate(YajesPlus.UI.WebUiAssets.PageUrl("activate.html", "lang=" + language));
		}
		catch (Exception ex)
		{
			if (view != webView)
			{
				return;
			}
			Utils.LogError("ActivateOnline.Init", ex);
			ShowFallback(Strings.IsRTL() ? "تعذر فتح شاشة التفعيل" : "The activation screen could not be opened", Strings.IsRTL() ? "أغلق أي نسخة أخرى من ياجس بلس وحاول مجددًا." : "Close any other copy of Yajes Plus and try again.", canRetry: true);
		}
		finally
		{
			if (view == webView)
			{
				initializing = false;
			}
		}
	}

	private void SetStage(string stage)
	{
		bootStage = stage;
		StartupStatus.Mark("activation: " + stage);
	}

	private void RecreateWebView()
	{
		try
		{
			WebView2 old = webView;
			webView = new WebView2
			{
				Dock = DockStyle.Fill,
				DefaultBackgroundColor = Color.FromArgb(245, 246, 248)
			};
			Controls.Remove(old);
			Controls.Add(webView);
			fallback.BringToFront();
			initialized = false;
			initializing = false;
			try
			{
				old.Dispose();
			}
			catch (Exception)
			{
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("ActivateOnline.Recreate", ex);
		}
	}

	private static bool HasWebView2Runtime()
	{
		try
		{
			return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
		}
		catch (WebView2RuntimeNotFoundException)
		{
			return false;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void ClampToWorkingArea()
	{
		Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
		int width = Math.Min(960, Math.Max(480, area.Width - 60));
		int height = Math.Min(640, Math.Max(420, area.Height - 60));
		Size = new Size(width, height);
		Location = new Point(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2);
	}

	private void ShowFallback(string title, string detail, bool canRetry)
	{
		startupWatchdog.Stop();
		splash.Visible = false;
		webView.Visible = false;
		fallback.Visible = true;
		fallback.BringToFront();
		fallbackTitle.Text = title;
		fallbackDetail.Text = detail;
		fallbackRetry.Visible = canRetry;
		LayoutFallback();
	}

	private void LayoutFallback()
	{
		int width = fallback.ClientSize.Width;
		int height = fallback.ClientSize.Height;
		int center = height / 2;
		fallbackTitle.SetBounds(24, Math.Max(0, center - 120), Math.Max(0, width - 48), 60);
		fallbackDetail.SetBounds(24, Math.Max(0, center - 54), Math.Max(0, width - 48), 92);
		int buttonsWidth = fallbackRetry.Visible ? 236 : 110;
		int left = Math.Max(0, (width - buttonsWidth) / 2);
		fallbackRetry.SetBounds(left, center + 44, 110, 34);
		fallbackClose.SetBounds(left + (fallbackRetry.Visible ? 126 : 0), center + 44, 110, 34);
	}

	private void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		// The one-time local storage migration page (old host) is never reported as a failed activation screen.
		if (YajesPlus.UI.WebUiAssets.IsLegacyUrl((sender as CoreWebView2)?.Source))
		{
			return;
		}
		if (e.IsSuccess)
		{
			HideSplash();
			return;
		}
		// A navigation replaced by the next one (for example the storage copy page cut short) is not a failure.
		if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled)
		{
			return;
		}
		ShowFallback(Strings.IsRTL() ? "تعذر تحميل شاشة التفعيل" : "The activation screen could not be loaded", Strings.IsRTL() ? "تحقق من التثبيت وحاول مجددًا." : "Check the installation and try again.", canRetry: true);
	}

	private void OnNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
	{
		if (YajesPlus.UI.WebUiAssets.IsAppUrl(e.Uri))
		{
			return;
		}
		e.Cancel = true;
		OpenExternal(e.Uri);
	}

	private void OnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
	{
		e.Handled = true;
		OpenExternal(e.Uri);
	}

	private static void OpenExternal(string uri)
	{
		if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri target) || (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps && target.Scheme != Uri.UriSchemeMailto))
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

	private async void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
		if (e.Source == null || !e.Source.StartsWith("https://" + HostName + "/", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		string id = null;
		try
		{
			JObject message = JObject.Parse(e.WebMessageAsJson);
			id = message.Value<string>("id");
			string type = Convert.ToString(message["type"]);
			JObject payload = message["payload"] as JObject ?? new JObject();
			switch (type)
			{
			case "ready":
				if (!pageReady)
				{
					pageReady = true;
					startupWatchdog.Stop();
					HideSplash();
					StartupStatus.Mark("activation-ready");
				}
				Reply(id, new { language, version = Application.ProductVersion, links = AppLinks.ForWeb(), trial = TrialForWeb(), store = Edition.Store, freeLimit = YajesPlus.StoreApp.StoreLogic.FreeDailyMessages });
				break;
			case "activate":
				await ActivateAsync(id, (payload.Value<string>("key") ?? "").Trim());
				break;
			case "set-language":
				language = payload.Value<string>("language") == "ar" ? "ar" : "en";
				SaveLanguage(language);
				Text = AppTitle(language);
				Reply(id, new { language });
				break;
			case "window-minimize":
				WindowState = FormWindowState.Minimized;
				Reply(id, new { ok = true });
				break;
			case "window-close":
				Reply(id, new { ok = true });
				Close();
				break;
			case "window-drag":
				if (ModifierKeys == Keys.None)
				{
					ReleaseCapture();
					SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
				}
				break;
			case "open-external":
				OpenExternal(payload.Value<string>("url"));
				Reply(id, new { ok = true });
				break;
			default:
				Reply(id, new { ok = false, code = "unknown" });
				break;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("ActivateOnline.Bridge", ex);
			Reply(id, new { ok = false, code = "error" });
		}
	}

	private async Task ActivateAsync(string id, string key)
	{
		if (busy)
		{
			Reply(id, new { ok = false, code = "busy" });
			return;
		}
		if (string.IsNullOrWhiteSpace(key))
		{
			Reply(id, new { ok = false, code = "invalid" });
			return;
		}
		busy = true;
		Dictionary<object, object> result = null;
		try
		{
			result = await Task.Run(() => LicenseControl.CheckLicense(key));
		}
		catch (Exception ex)
		{
			Utils.LogError("ActivateOnline.Check", ex);
		}
		busy = false;
		if (LicenseSession.Accept(result))
		{
			Reply(id, new { ok = true });
			Timer closeTimer = new Timer
			{
				Interval = 700
			};
			closeTimer.Tick += delegate
			{
				closeTimer.Stop();
				closeTimer.Dispose();
				if (!IsDisposed)
				{
					DialogResult = DialogResult.OK;
					Close();
				}
			};
			closeTimer.Start();
			return;
		}
		Reply(id, new { ok = false, code = ErrorCode(LicenseControl.LastError) });
	}

	/// <summary>1.0.30: the device's free 3-day trial for the activation screen (days left, or ended).</summary>
	private static object TrialForWeb()
	{
		try
		{
			return TrialClock.ForWeb();
		}
		catch (Exception ex)
		{
			Utils.LogError("ActivateOnline.Trial", ex);
			return null;
		}
	}

	private static string ErrorCode(string error)
	{
		switch (error)
		{
		case "server_unreachable":
		case "server_no_reply":
			return "serverDown";
		case "server_rejected":
			return "rejected";
		case "server_error":
			return "serverError";
		default:
			return "invalid";
		}
	}

	private void Reply(string id, object data)
	{
		if (string.IsNullOrEmpty(id) || webView.CoreWebView2 == null)
		{
			return;
		}
		try
		{
			webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(new
			{
				type = "bridgeResponse",
				id = id,
				ok = true,
				data = data
			}));
		}
		catch (Exception)
		{
		}
	}

	private static string AppTitle(string lang)
	{
		return lang == "ar" ? "ياجس بلس" : "Yajes Plus";
	}

	private static string ReadLanguage()
	{
		try
		{
			string path = WASender.Config.GetGeneralSettingsFilePath();
			if (!File.Exists(path))
			{
				return "ar";
			}
			string value = JObject.Parse(File.ReadAllText(path)).Value<string>("selectedLanguage");
			if (!string.IsNullOrEmpty(value))
			{
				return value.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
			}
		}
		catch (Exception)
		{
		}
		return "ar";
	}

	private static void SaveLanguage(string language)
	{
		try
		{
			string path = WASender.Config.GetGeneralSettingsFilePath();
			JObject settings = new JObject();
			if (File.Exists(path))
			{
				try
				{
					settings = JObject.Parse(File.ReadAllText(path));
				}
				catch (Exception)
				{
					return;
				}
			}
			settings["selectedLanguage"] = language == "ar" ? "Arabic" : "English";
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			Utils.WriteAllTextAtomic(path, settings.ToString(Formatting.Indented));
		}
		catch (Exception ex)
		{
			Utils.LogError("ActivateOnline.Language", ex);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			try
			{
				webView.Dispose();
			}
			catch (Exception)
			{
			}
		}
		base.Dispose(disposing);
	}
}
