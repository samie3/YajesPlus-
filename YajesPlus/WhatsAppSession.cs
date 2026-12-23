using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using Models;
using WASender;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// One place that answers "which WhatsApp window is the app using right now?" for the connection card, the campaign
/// runs and the tools. A campaign reuses the window that is already connected and only closes it when it cannot send
/// from the accounts the user picked (for example a single-account window while the campaign rotates two accounts).
/// 1.0.23: the accounts container (WhatsAppAccounts) holds every saved account, so it serves every campaign and is never
/// closed for a handover.
/// </summary>
internal static class WhatsAppSession
{
	/// <summary>The WhatsApp window shown inside the main window (open or parked), set by YajesForm.</summary>
	internal static Func<YajesBrowser> HostBrowser;

	/// <summary>Every per-account window the app keeps open, set by YajesForm.</summary>
	internal static Func<IEnumerable<YajesBrowser>> KnownBrowsers;

	private static DateTime handoverUntil = DateTime.MinValue;

	/// <summary>True for a short time after the app itself closed or swapped the WhatsApp window (a campaign that needs
	/// other accounts). The "WhatsApp disconnected" toast is not shown for that.</summary>
	internal static bool InHandover => DateTime.UtcNow < handoverUntil;

	internal static void BeginHandover(int seconds = 45)
	{
		handoverUntil = DateTime.UtcNow.AddSeconds(Math.Max(5, seconds));
	}

	internal static void EndHandover()
	{
		handoverUntil = DateTime.MinValue;
	}

	private static bool Alive(YajesBrowser browser)
	{
		return browser != null && !browser.IsDisposed && !browser.Disposing;
	}

	/// <summary>The shared WhatsApp window: the one the app uses, else the one inside the main window, else any open
	/// WhatsApp window. Remembers what it found as the shared window. Same order as the connection card.</summary>
	internal static YajesBrowser Find()
	{
		YajesBrowser browser = Utils.waSenderBrowser;
		if (Alive(browser))
		{
			return browser;
		}
		browser = null;
		try
		{
			browser = HostBrowser?.Invoke();
		}
		catch (Exception)
		{
		}
		if (!Alive(browser))
		{
			browser = FindOpenWindow();
		}
		if (Alive(browser))
		{
			Utils.waSenderBrowser = browser;
			return browser;
		}
		if (Utils.waSenderBrowser != null && Utils.waSenderBrowser.IsDisposed)
		{
			Utils.waSenderBrowser = null;
		}
		return null;
	}

	private static YajesBrowser FindOpenWindow()
	{
		foreach (Form form in Application.OpenForms)
		{
			if (form is YajesBrowser browser && Alive(browser))
			{
				return browser;
			}
		}
		return null;
	}

	/// <summary>A window that can send from these accounts: the shared one when it can, else another open window that
	/// can. Null when none can (the caller then opens a new one). The found window becomes the shared one.</summary>
	internal static YajesBrowser FindFor(List<ConnectedAccountModel> accounts)
	{
		YajesBrowser registry = WhatsAppAccounts.Container;
		if (registry != null)
		{
			// 1.0.23: every saved account is a tab of the accounts container; a just-added account gets its tab now.
			WhatsAppAccounts.Sync();
			if (CanServe(registry, accounts))
			{
				return registry;
			}
		}
		YajesBrowser shared = Find();
		if (CanServe(shared, accounts))
		{
			return shared;
		}
		List<YajesBrowser> candidates = new List<YajesBrowser>();
		try
		{
			IEnumerable<YajesBrowser> known = KnownBrowsers?.Invoke();
			if (known != null)
			{
				candidates.AddRange(known);
			}
		}
		catch (Exception)
		{
		}
		foreach (Form form in Application.OpenForms)
		{
			if (form is YajesBrowser open)
			{
				candidates.Add(open);
			}
		}
		foreach (YajesBrowser candidate in candidates)
		{
			if (!ReferenceEquals(candidate, shared) && CanServe(candidate, accounts))
			{
				Utils.waSenderBrowser = candidate;
				return candidate;
			}
		}
		return null;
	}

	/// <summary>Whether this window can send from every chosen account. No chosen accounts (groups, the old browser
	/// type) means any WhatsApp window will do.</summary>
	internal static bool CanServe(YajesBrowser browser, List<ConnectedAccountModel> accounts)
	{
		if (!Alive(browser))
		{
			return false;
		}
		List<ConnectedAccountModel> chosen = (accounts ?? new List<ConnectedAccountModel>()).Where(item => item != null).ToList();
		if (chosen.Count == 0)
		{
			return true;
		}
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			// One account without tabs: only a campaign from exactly that account.
			if (chosen.Count != 1)
			{
				return false;
			}
			string profile = browser.singleMainUC.ProfileKey ?? "";
			string session = chosen[0].sesionID ?? "";
			return profile.Length > 0 && string.Equals(profile, session, StringComparison.OrdinalIgnoreCase);
		}
		HashSet<string> tabs = new HashSet<string>(StringComparer.Ordinal);
		try
		{
			foreach (TabPage page in browser.tabControl1.TabPages)
			{
				if (page.Tag is DataRow row)
				{
					tabs.Add(Convert.ToString(row["ID"]) ?? "");
				}
			}
		}
		catch (Exception)
		{
			return false;
		}
		return tabs.Count > 0 && chosen.All(item => tabs.Contains(item.ID ?? ""));
	}

	private static List<YajesBrowser> AllWindows()
	{
		List<YajesBrowser> list = new List<YajesBrowser>();
		void Add(YajesBrowser item)
		{
			if (Alive(item) && !list.Contains(item))
			{
				list.Add(item);
			}
		}
		Add(Utils.waSenderBrowser);
		try
		{
			Add(HostBrowser?.Invoke());
			IEnumerable<YajesBrowser> known = KnownBrowsers?.Invoke();
			if (known != null)
			{
				foreach (YajesBrowser item in known)
				{
					Add(item);
				}
			}
		}
		catch (Exception)
		{
		}
		foreach (Form form in Application.OpenForms)
		{
			Add(form as YajesBrowser);
		}
		return list;
	}

	/// <summary>Whether the window has any of these accounts signed in (two windows must never share one account's
	/// WhatsApp profile).</summary>
	private static bool UsesAny(YajesBrowser browser, List<ConnectedAccountModel> accounts)
	{
		if (browser.singleMainUC != null && !browser.singleMainUC.IsDisposed)
		{
			string profile = browser.singleMainUC.ProfileKey ?? "";
			return accounts.Any(item => string.Equals(item.sesionID ?? "", profile, StringComparison.OrdinalIgnoreCase));
		}
		try
		{
			foreach (TabPage page in browser.tabControl1.TabPages)
			{
				if (page.Tag is DataRow row && accounts.Any(item => (item.ID ?? "") == (Convert.ToString(row["ID"]) ?? "")))
				{
					return true;
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	/// <summary>No open window can send from these accounts: closes, as a handover, the shared window and every
	/// window that has one of these accounts open, so the campaign can open them together.</summary>
	internal static void ReleaseFor(List<ConnectedAccountModel> accounts)
	{
		List<ConnectedAccountModel> chosen = (accounts ?? new List<ConnectedAccountModel>()).Where(item => item != null).ToList();
		YajesBrowser shared = Utils.waSenderBrowser;
		foreach (YajesBrowser window in AllWindows())
		{
			if (WhatsAppAccounts.IsContainer(window))
			{
				// 1.0.23: the accounts container holds every account and is never closed for a handover.
				continue;
			}
			if (ReferenceEquals(window, shared) || (chosen.Count > 0 && UsesAny(window, chosen)))
			{
				CloseForHandover(window);
			}
		}
		Utils.waSenderBrowser = null;
	}

	/// <summary>Called right before the app closes the shared window on purpose, so the drop is not reported as a
	/// lost connection.</summary>
	internal static void CloseForHandover(YajesBrowser browser)
	{
		if (!Alive(browser))
		{
			return;
		}
		BeginHandover();
		try
		{
			browser.Close();
		}
		catch (Exception ex)
		{
			Utils.LogError("WhatsAppSession", ex);
		}
		if (ReferenceEquals(Utils.waSenderBrowser, browser))
		{
			Utils.waSenderBrowser = null;
		}
	}
}
