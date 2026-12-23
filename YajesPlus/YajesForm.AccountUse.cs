using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

/// <summary>
/// 1.0.23: which WhatsApp account each single-account module works with (auto reply, WhatsApp sync, Broadcast Studio),
/// chosen on its page and kept in SysFiles\account-use.json. No choice (or a deleted account) = the primary account.
/// Before 1.0.23 these modules used whichever account's window happened to be the "current" one.
/// </summary>
public partial class YajesForm
{
	private static readonly string[] AccountUseKinds = { "autoReply", "sync", "broadcast" };

	private static string AccountUsePath()
	{
		return Path.Combine(Config.GetSysFolderPath(), "account-use.json");
	}

	private static JObject AccountUseLoad()
	{
		try
		{
			string path = AccountUsePath();
			if (File.Exists(path))
			{
				return JObject.Parse(File.ReadAllText(path)) ?? new JObject();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("AccountUse", ex);
		}
		return new JObject();
	}

	/// <summary>The account id a module uses: its saved choice when that account still exists, else the primary.</summary>
	internal static string AccountFor(string kind)
	{
		string chosen = AccountUseLoad().Value<string>(kind) ?? "";
		if (chosen.Length > 0 && WhatsAppAccounts.StateOf(chosen) != null)
		{
			return chosen;
		}
		return WhatsAppAccounts.DefaultId();
	}

	private object AccountUseSnapshot()
	{
		Dictionary<string, string> map = new Dictionary<string, string>();
		foreach (string kind in AccountUseKinds)
		{
			map[kind] = AccountFor(kind);
		}
		return map;
	}

	private void AccountUseSet(string kind, string id)
	{
		if (Array.IndexOf(AccountUseKinds, kind) < 0)
		{
			throw new InvalidOperationException("Unknown module: " + kind);
		}
		WhatsAppAccounts.Sync();
		if (!string.IsNullOrEmpty(id) && WhatsAppAccounts.StateOf(id) == null)
		{
			throw new InvalidOperationException(Strings.IsRTL() ? "هذا الحساب لم يعد موجودًا." : "That account no longer exists.");
		}
		JObject saved = AccountUseLoad();
		saved[kind] = id ?? "";
		Directory.CreateDirectory(Path.GetDirectoryName(AccountUsePath()));
		Utils.WriteAllTextAtomic(AccountUsePath(), saved.ToString(Formatting.Indented));
	}

	/// <summary>The WhatsApp view of the account a module uses. With the account registry: that account's own view
	/// (null when it is not open). Without it (old Chrome mode): the active view, as before.</summary>
	internal WebView2 AccountViewFor(string kind)
	{
		if (WhatsAppAccounts.Container != null)
		{
			string id = AccountFor(kind);
			if (WhatsAppAccounts.StateOf(id) != null && !WhatsAppAccounts.StateOf(id).Started)
			{
				WhatsAppAccounts.Connect(id);
			}
			return WhatsAppAccounts.ViewFor(id);
		}
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return null;
		}
		try
		{
			return Utils.GetActiveWebView(browser);
		}
		catch (Exception)
		{
			return null;
		}
	}

	/// <summary>Whether the account a module uses is confirmed connected (registry), else the old single status.</summary>
	internal bool AccountConnectedFor(string kind)
	{
		if (WhatsAppAccounts.Container != null)
		{
			return WhatsAppAccounts.IsConnected(AccountFor(kind));
		}
		return string.Equals(webConnection, "connected", StringComparison.Ordinal);
	}
}
