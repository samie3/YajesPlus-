using System;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Web.WebView2.WinForms;
using WASender;

namespace YajesPlus;

/// <summary>
/// 1.0.17: WhatsApp connects by itself. 1.0.23: every saved account (WhatsAppAccounts), not only the default one.
/// - On start, when the default account has a saved WhatsApp session (it was signed in before), its WhatsApp window is
///   opened hidden in the background (no window, no QR shown), so the status icon turns green and a campaign starts
///   at once. Never for an account that was never signed in.
/// - After the PC wakes up or the network comes back, and when the page is stuck loading for more than 90 s, the page is
///   reloaded once (WhatsApp Web keeps the session).
/// - Once connected, the recent chats list is refreshed once per app start (a cache only).
/// - Round 3: the group list is synced from WhatsApp in the background (new groups added, nothing removed), once after
///   connecting and every 6 hours. Contacts are never changed without the user.
/// Light: one check every 30 s (one small page script), no extra process.
/// </summary>
public partial class YajesForm
{
	private Timer autoConnectTimer;

	private bool autoConnectTried;

	private bool autoSyncDone;

	private DateTime autoStuckSince = DateTime.MinValue;

	private DateTime autoLastReload = DateTime.MinValue;

	private bool autoBusy;

	private DateTime autoGroupsAt = DateTime.MinValue;

	private bool autoGroupsBusy;

	private void StartAutoConnect()
	{
		if (autoConnectTimer != null)
		{
			return;
		}
		autoConnectTimer = new Timer { Interval = 30000 };
		autoConnectTimer.Tick += async delegate { await AutoConnectTickAsync(false); };
		autoConnectTimer.Start();
		try
		{
			SystemEvents.PowerModeChanged += (sender, e) =>
			{
				if (e.Mode == PowerModes.Resume)
				{
					SendDiagnostics.Write("auto", "PC woke up");
					BeginInvoke((MethodInvoker)async delegate { await Task.Delay(15000); await AutoConnectTickAsync(true); });
				}
			};
			NetworkChange.NetworkAvailabilityChanged += (sender, e) =>
			{
				if (e.IsAvailable)
				{
					SendDiagnostics.Write("auto", "network is back");
					BeginInvoke((MethodInvoker)async delegate { await Task.Delay(5000); await AutoConnectTickAsync(true); });
				}
			};
		}
		catch (Exception ex)
		{
			Utils.LogError("AutoConnect", ex);
		}
		BeginInvoke((MethodInvoker)async delegate { await Task.Delay(1500); await AutoConnectTickAsync(false); });
	}

	/// <summary>True when the account's WhatsApp profile folder holds a saved session (WebView2 data).</summary>
	private static bool HasSavedSession(string sessionId)
	{
		if (string.IsNullOrWhiteSpace(sessionId))
		{
			return false;
		}
		try
		{
			string folder = Path.Combine(Config.GetProfilesFolderPath(), sessionId, "EBWebView");
			return Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any();
		}
		catch (Exception)
		{
			return false;
		}
	}

	private async Task AutoConnectTickAsync(bool woke)
	{
		if (autoBusy || IsDisposed || !mainReady || toolHost == null)
		{
			return;
		}
		autoBusy = true;
		try
		{
			GeneralSettingsModelSafe(out int browserType);
			if (browserType != 2)
			{
				return;
			}
			if (!autoConnectTried)
			{
				// 1.0.23: every saved account with a saved session connects in the background (one after the other),
				// not only the default one. Accounts that were never linked wait for the user (no QR shown by itself).
				autoConnectTried = true;
				InitAccountsRegistry();
				WhatsAppAccounts.Start(connectSaved: true);
				SendDiagnostics.Write("auto", "connecting " + WhatsAppAccounts.List().Count(a => a.HasSession) + " saved account(s) in the background");
				return;
			}
			YajesBrowser browser = WhatsAppSession.Find();
			if (browser == null || browser.IsDisposed)
			{
				return;
			}
			if (woke && WhatsAppAccounts.Container != null)
			{
				// After sleep / network loss every account is looked at again soon (stuck pages are reloaded there).
				foreach (AccountState account in WhatsAppAccounts.List())
				{
					account.CheckedAt = DateTime.MinValue;
				}
			}
			WebView2 view = null;
			try
			{
				view = Utils.GetActiveWebView(browser);
			}
			catch (Exception)
			{
			}
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				return;
			}
			WaStage stage = await WaJs.StageAsync(view);
			if (WaReadiness.IsSignedIn(stage))
			{
				autoStuckSince = DateTime.MinValue;
				if (!autoSyncDone)
				{
					autoSyncDone = true;
					_ = AutoSyncRecentAsync();
				}
				// Round 3: groups come from the connected WhatsApp by themselves (no import). New groups are added; none is
				// removed or renamed. Once after connecting, then every 6 hours while connected.
				if (!autoGroupsBusy && (DateTime.UtcNow - autoGroupsAt).TotalHours >= 6 && ActiveRunningCampaign() == null)
				{
					autoGroupsAt = DateTime.UtcNow;
					_ = AutoSyncGroupsAsync();
				}
				return;
			}
			if (WaReadiness.NeedsUser(stage) || ActiveRunningCampaign() != null && !woke)
			{
				autoStuckSince = DateTime.MinValue;
				return;
			}
			if (autoStuckSince == DateTime.MinValue)
			{
				autoStuckSince = DateTime.UtcNow;
			}
			bool stuck = (DateTime.UtcNow - autoStuckSince).TotalSeconds > 90;
			if ((woke || stuck) && (DateTime.UtcNow - autoLastReload).TotalMinutes > 3 && NetworkInterface.GetIsNetworkAvailable())
			{
				autoLastReload = DateTime.UtcNow;
				autoStuckSince = DateTime.MinValue;
				SendDiagnostics.Write("auto", "WhatsApp " + stage + (woke ? " after wake/network" : " for 90 s") + ": reloading the page");
				view.Reload();
			}
		}
		catch (Exception ex)
		{
			SendDiagnostics.Write("auto", "check failed: " + ex.GetType().Name + " " + ex.Message);
		}
		finally
		{
			autoBusy = false;
		}
	}

	private static void GeneralSettingsModelSafe(out int browserType)
	{
		browserType = 2;
		try
		{
			browserType = Config.GetSettings()?.browserType ?? 2;
		}
		catch (Exception)
		{
		}
	}

	private async Task AutoSyncRecentAsync()
	{
		try
		{
			WebCommandResult result = WhatsAppSyncRecent();
			if (result?.Async != null)
			{
				await result.Async();
				SendDiagnostics.Write("auto", "recent chats refreshed");
				PushWebState();
			}
		}
		catch (Exception ex)
		{
			SendDiagnostics.Write("auto", "recent chats refresh skipped: " + ex.Message);
		}
	}

	private async Task AutoSyncGroupsAsync()
	{
		autoGroupsBusy = true;
		try
		{
			int before = GroupRowCount();
			WebCommandResult result = WhatsAppSyncGroups();
			if (result?.Async != null)
			{
				// Two tries: right after sign-in WhatsApp may not have its group list yet.
				for (int attempt = 1; attempt <= 2; attempt++)
				{
					try
					{
						await result.Async();
						break;
					}
					catch (Exception ex) when (attempt < 2)
					{
						SendDiagnostics.Write("auto", "groups sync try " + attempt + " failed: " + ex.Message);
						await Task.Delay(30000);
						result = WhatsAppSyncGroups();
					}
				}
				SendDiagnostics.Write("auto", "groups synced: " + before + " -> " + GroupRowCount());
			}
		}
		catch (Exception ex)
		{
			// Tried again at the next 6-hour mark; the groups already saved stay as they are.
			autoGroupsAt = DateTime.UtcNow.AddHours(-5);
			SendDiagnostics.Write("auto", "groups sync skipped: " + ex.Message);
		}
		finally
		{
			autoGroupsBusy = false;
		}
	}
}
