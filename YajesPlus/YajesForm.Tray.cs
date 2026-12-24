using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

/// <summary>
/// 1.0.23 (P0.4): Settings > Background (BackgroundOptions): keep running in the tray when the window is closed, start
/// with Windows (hidden in the tray), and optional desktop notifications for schedules. Bridge: "background.state",
/// "background.save".
///
/// Notifications are a tray balloon (no permission prompt, no Windows notification API). When notifications are off in
/// Windows, Focus assist is on, or showing fails, nothing is shown and nothing waits on it: a schedule never depends on
/// a notification.
/// </summary>
public partial class YajesForm
{
	private static readonly bool backgroundCommandsRegistered = RegisterToolCommands("background.", (form, type, payload) => form.ExecuteBackgroundCommand(type, payload));

	private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

	private NotifyIcon trayIcon;

	private bool trayExitRequested;

	private bool trayHintShown;

	private EventWaitHandle showWindowEvent;

	private RegisteredWaitHandle showWindowWait;

	private static string BackgroundOptionsPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), BackgroundOptions.FileName);
	}

	internal static BackgroundOptions LoadBackgroundOptions()
	{
		try
		{
			return BackgroundOptions.Load(BackgroundOptionsPath());
		}
		catch (Exception)
		{
			return new BackgroundOptions();
		}
	}

	private static string TrayText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	/// <summary>Called from Load: the tray icon (when on), the Run entry kept in step with the setting, and the
	/// "show your window" event a second start signals.</summary>
	private void InitBackgroundHost()
	{
		BackgroundOptions options = LoadBackgroundOptions();
		// Store edition: no Windows sign-in entry (it has no background sending to start).
		ApplyStartWithWindows(!Edition.Store && options.StartWithWindows);
		if (options.Tray || options.Notify)
		{
			EnsureTrayIcon();
		}
		try
		{
			showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowWindowEventName);
			showWindowWait = ThreadPool.RegisterWaitForSingleObject(showWindowEvent, delegate
			{
				try
				{
					if (!IsDisposed && IsHandleCreated)
					{
						BeginInvoke((Action)ShowFromTray);
					}
				}
				catch (Exception)
				{
				}
			}, null, Timeout.Infinite, executeOnlyOnce: false);
		}
		catch (Exception ex)
		{
			Utils.LogError("Tray.ShowEvent", ex);
		}
		if (Program.StartedInBackground && options.Tray)
		{
			// Started at Windows sign-in: go to the tray right after the first show.
			WindowState = FormWindowState.Minimized;
			BeginInvoke((Action)HideToTray);
		}
	}

	private void EnsureTrayIcon()
	{
		if (trayIcon != null)
		{
			trayIcon.Visible = true;
			return;
		}
		try
		{
			ContextMenuStrip menu = new ContextMenuStrip();
			menu.Items.Add(TrayText("Open Yajes Plus", "فتح ياجس بلس"), null, delegate { ShowFromTray(); });
			menu.Items.Add(TrayText("Scheduled sends", "الإرسال المجدول"), null, delegate
			{
				ShowFromTray();
				OpenWebPage("schedules");
			});
			menu.Items.Add(new ToolStripSeparator());
			menu.Items.Add(TrayText("Quit", "خروج"), null, delegate { QuitFromTray(); });
			trayIcon = new NotifyIcon
			{
				Icon = Strings.AppIcon ?? Icon,
				Text = "Yajes Plus",
				ContextMenuStrip = menu,
				Visible = true
			};
			trayIcon.DoubleClick += delegate { ShowFromTray(); };
			trayIcon.BalloonTipClicked += delegate { ShowFromTray(); };
		}
		catch (Exception ex)
		{
			Utils.LogError("Tray.Icon", ex);
			trayIcon = null;
		}
	}

	private void DisposeTrayIcon()
	{
		try
		{
			showWindowWait?.Unregister(null);
			showWindowEvent?.Dispose();
		}
		catch (Exception)
		{
		}
		showWindowWait = null;
		showWindowEvent = null;
		if (trayIcon == null)
		{
			return;
		}
		try
		{
			trayIcon.Visible = false;
			trayIcon.Dispose();
		}
		catch (Exception)
		{
		}
		trayIcon = null;
	}

	/// <summary>Called first in FormClosing: with the tray on, a user close hides the window instead (schedules keep
	/// running). True when the close was turned into a hide.</summary>
	private bool TrayInterceptClose(FormClosingEventArgs e)
	{
		if (trayExitRequested || activationRefused || e.CloseReason != CloseReason.UserClosing)
		{
			return false;
		}
		if (!LoadBackgroundOptions().Tray)
		{
			return false;
		}
		EnsureTrayIcon();
		if (trayIcon == null)
		{
			return false;
		}
		e.Cancel = true;
		HideToTray();
		if (!trayHintShown)
		{
			trayHintShown = true;
			Notify(TrayText("Yajes Plus is still running", "ياجس بلس ما زال يعمل"),
				TrayText("Scheduled sends will start on time. Right-click the icon to quit.", "ستبدأ الجداول في موعدها. انقر بزر الفأرة الأيمن على الأيقونة للخروج."),
				force: true);
		}
		return true;
	}

	private void HideToTray()
	{
		try
		{
			EnsureTrayIcon();
			if (trayIcon == null)
			{
				return;
			}
			ShowInTaskbar = false;
			Hide();
		}
		catch (Exception ex)
		{
			Utils.LogError("Tray.Hide", ex);
		}
	}

	private void ShowFromTray()
	{
		try
		{
			if (IsDisposed)
			{
				return;
			}
			ShowInTaskbar = true;
			if (!Visible)
			{
				Show();
			}
			if (WindowState == FormWindowState.Minimized)
			{
				WindowState = FormWindowState.Normal;
			}
			BringAppToFront();
			if (!LoadBackgroundOptions().Tray && !LoadBackgroundOptions().Notify && trayIcon != null)
			{
				trayIcon.Visible = false;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Tray.Show", ex);
		}
	}

	private void QuitFromTray()
	{
		trayExitRequested = true;
		try
		{
			if (!Visible)
			{
				ShowInTaskbar = true;
			}
			Close();
		}
		catch (Exception ex)
		{
			Utils.LogError("Tray.Quit", ex);
		}
	}

	/// <summary>Shows a desktop notification when Settings > Background > Notifications is on (or forced: the one-time
	/// "still running" hint). Never throws, never waits.</summary>
	internal void Notify(string title, string text, bool force = false, bool warning = false)
	{
		try
		{
			if (!force && !LoadBackgroundOptions().Notify)
			{
				return;
			}
			if (IsDisposed || !IsHandleCreated)
			{
				return;
			}
			BeginInvoke((Action)delegate
			{
				try
				{
					EnsureTrayIcon();
					trayIcon?.ShowBalloonTip(8000, title ?? "Yajes Plus", string.IsNullOrWhiteSpace(text) ? " " : text, warning ? ToolTipIcon.Warning : ToolTipIcon.Info);
				}
				catch (Exception)
				{
				}
			});
		}
		catch (Exception)
		{
		}
	}

	/// <summary>Writes or removes the per-user Run entry. Returns whether the registry now matches the wish.</summary>
	private static bool ApplyStartWithWindows(bool enabled)
	{
		try
		{
			using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true))
			{
				if (key == null)
				{
					return false;
				}
				// Store build: the execution alias, not the versioned WindowsApps folder (it changes with every update).
				string exe = PackageIdentity.LaunchPath;
				string current = key.GetValue(BackgroundOptions.RunValueName) as string;
				if (enabled)
				{
					string wanted = BackgroundOptions.RunCommand(exe);
					if (!string.Equals(current, wanted, StringComparison.OrdinalIgnoreCase))
					{
						key.SetValue(BackgroundOptions.RunValueName, wanted, RegistryValueKind.String);
					}
					return string.Equals(key.GetValue(BackgroundOptions.RunValueName) as string, wanted, StringComparison.OrdinalIgnoreCase);
				}
				if (current != null)
				{
					key.DeleteValue(BackgroundOptions.RunValueName, throwOnMissingValue: false);
				}
				return key.GetValue(BackgroundOptions.RunValueName) == null;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Tray.RunKey", ex);
			return false;
		}
	}

	private static bool StartWithWindowsRegistered()
	{
		try
		{
			using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false))
			{
				return BackgroundOptions.RunCommandIsFor(key?.GetValue(BackgroundOptions.RunValueName) as string, PackageIdentity.LaunchPath);
			}
		}
		catch (Exception)
		{
			return false;
		}
	}

	private object BackgroundStateData()
	{
		BackgroundOptions options = LoadBackgroundOptions();
		return new
		{
			tray = options.Tray,
			startWithWindows = options.StartWithWindows,
			// What Windows really has (the setting and the registry can differ when a cleanup tool removed the entry).
			startRegistered = StartWithWindowsRegistered(),
			notify = options.Notify,
			trayVisible = trayIcon != null && trayIcon.Visible
		};
	}

	private WebCommandResult ExecuteBackgroundCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "background.state":
			return new WebCommandResult { Data = BackgroundStateData() };
		case "background.save":
		{
			payload = payload ?? new JObject();
			BackgroundOptions options = LoadBackgroundOptions();
			options.Tray = payload.Value<bool?>("tray") ?? options.Tray;
			options.StartWithWindows = payload.Value<bool?>("startWithWindows") ?? options.StartWithWindows;
			options.Notify = payload.Value<bool?>("notify") ?? options.Notify;
			options.Normalize();
			options.Save(BackgroundOptionsPath());
			bool registryOk = ApplyStartWithWindows(options.StartWithWindows);
			if (options.Tray || options.Notify)
			{
				EnsureTrayIcon();
			}
			else if (trayIcon != null && Visible)
			{
				trayIcon.Visible = false;
			}
			if (!registryOk)
			{
				throw new InvalidOperationException(TrayText("Saved, but Windows did not accept the sign-in entry. Check that no security tool blocks changes to startup apps, then try again.",
					"تم الحفظ، لكن ويندوز لم يقبل إدخال بدء التشغيل. تأكد من أن أداة أمان لا تمنع تغيير تطبيقات بدء التشغيل ثم أعد المحاولة."));
			}
			return new WebCommandResult { Data = BackgroundStateData() };
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}
}
