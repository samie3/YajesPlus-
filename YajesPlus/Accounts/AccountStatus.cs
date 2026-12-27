using System;

namespace YajesPlus;

/// <summary>1.0.23: where one saved WhatsApp account is right now, as the account registry
/// (<see cref="WhatsAppAccounts"/>) reports it to every page.</summary>
internal enum AccountStatus
{
	/// <summary>The account's WhatsApp Web is starting, loading, or waiting for its turn to start.</summary>
	Connecting,
	/// <summary>The page probe confirmed the chats are on the page (signed in). Only a probe sets this.</summary>
	Connected,
	/// <summary>Signed out: the QR code is on the page, or the account was never linked.</summary>
	LoggedOut,
	/// <summary>WhatsApp Web did not open, stopped answering, or is open in another window.</summary>
	Error
}

/// <summary>What the registry knows about one account. Plain data, no WinForms, so the rules are unit tested
/// (tools/tests/campaign-engine).</summary>
internal sealed class AccountState
{
	public string Id = "";

	public string SessionId = "";

	public string Name = "";

	public bool IsDefault;

	/// <summary>The account's WhatsApp profile folder holds a saved session (it was signed in before).</summary>
	public bool HasSession;

	/// <summary>The registry started this account's WhatsApp Web (WebView2 created or being created).</summary>
	public bool Started;

	public AccountStatus Status = AccountStatus.Connecting;

	/// <summary>Short reason for the status, in English (the page translates the status, not this).</summary>
	public string Detail = "";

	/// <summary>The account's own WhatsApp number (digits), read from the page once it is connected.</summary>
	public string Number = "";

	/// <summary>The account's WhatsApp profile name, when the page gives it.</summary>
	public string ProfileName = "";

	/// <summary>When the current status began (UTC).</summary>
	public DateTime Since = DateTime.UtcNow;

	/// <summary>When the account was last looked at (UTC).</summary>
	public DateTime CheckedAt = DateTime.MinValue;

	/// <summary>1.0.23: status checks in a row that threw (the page navigating, WebView2 busy). Reset by a good check.</summary>
	public int ProbeFailures;

	/// <summary>1.0.23: times the registry reloaded this account's page to recover it (WhatsApp keeps the session).</summary>
	public int Recoveries;

	public string StatusName => AccountStatusRules.Name(Status);
}

/// <summary>One look at an account's page, as input to <see cref="AccountStatusRules.Apply"/>.</summary>
internal struct AccountProbe
{
	/// <summary>The WebView2 control exists and its page can run a script.</summary>
	public bool PageReady;

	/// <summary>The stage read from wa-probe.js (Unknown when the probe could not run).</summary>
	public WaStage Stage;
}

internal static class AccountStatusRules
{
	/// <summary>An account that stays "connecting" longer than this is reported as an error (WhatsApp did not
	/// open or stopped answering). It keeps being checked and turns "connected" by itself when it recovers.</summary>
	public const int StuckSeconds = 150;

	public static string Name(AccountStatus status)
	{
		switch (status)
		{
		case AccountStatus.Connected:
			return "connected";
		case AccountStatus.LoggedOut:
			return "logged-out";
		case AccountStatus.Error:
			return "error";
		default:
			return "connecting";
		}
	}

	/// <summary>Seconds without a status check after which a started account's status is shown as out of date.</summary>
	public const int StaleSeconds = 60;

	/// <summary>Failed status checks in a row after which the account is reported as an error (and recovered).</summary>
	public const int MaxProbeFailures = 3;

	/// <summary>1.0.23 connection health for the pages: "good" (connected, checked recently), "idle" (not started),
	/// "action" (needs the user: QR code, open in another window), "failing" (checks keep failing, being retried),
	/// "recovering" (not responding, its page was reloaded), "stale" (no check for a while), "working" (connecting).</summary>
	public static string Health(AccountState state, DateTime now)
	{
		if (state == null || !state.Started)
		{
			return "idle";
		}
		if (state.ProbeFailures >= MaxProbeFailures)
		{
			return "failing";
		}
		if (state.CheckedAt != DateTime.MinValue && (now - state.CheckedAt).TotalSeconds > StaleSeconds)
		{
			return "stale";
		}
		switch (state.Status)
		{
		case AccountStatus.Connected:
			return "good";
		case AccountStatus.LoggedOut:
			return "action";
		case AccountStatus.Error:
			return state.Detail == "not responding" ? "recovering" : "action";
		default:
			return "working";
		}
	}

	/// <summary>A status check threw. After <see cref="MaxProbeFailures"/> in a row the account is no longer shown as
	/// connected (never a false "connected"); the registry keeps checking and recovers it. Returns true when the status
	/// changed.</summary>
	public static bool ProbeFailed(AccountState state, DateTime now)
	{
		state.ProbeFailures++;
		state.CheckedAt = now;
		if (state.ProbeFailures >= MaxProbeFailures && state.Status == AccountStatus.Connected)
		{
			Set(state, AccountStatus.Error, "not responding", now);
			state.Number = "";
			state.ProfileName = "";
			return true;
		}
		return false;
	}

	/// <summary>Only a confirmed sign-in can send.</summary>
	public static bool CanSend(AccountStatus status)
	{
		return status == AccountStatus.Connected;
	}

	/// <summary>The status before the account was started: a saved session will connect by itself; an account that was
	/// never linked needs its QR code scanned.</summary>
	public static void Initial(AccountState state, DateTime now)
	{
		Set(state, state.HasSession ? AccountStatus.Connecting : AccountStatus.LoggedOut, state.HasSession ? "waiting to start" : "not linked yet", now);
	}

	/// <summary>Applies one look at the page. Returns true when anything the pages show changed. "connected" is only ever
	/// set from a probe that saw the chats (never assumed from a started window).</summary>
	public static bool Apply(AccountState state, AccountProbe probe, DateTime now)
	{
		AccountStatus before = state.Status;
		string beforeDetail = state.Detail;
		state.CheckedAt = now;
		state.ProbeFailures = 0;
		if (!state.Started)
		{
			Initial(state, now);
		}
		else if (!probe.PageReady)
		{
#if STORE_EDITION
			Connecting(state, "connecting", now);
#else
			Connecting(state, "starting WhatsApp Web", now);
#endif
		}
		else
		{
			switch (probe.Stage)
			{
			case WaStage.Ready:
			case WaStage.SignedIn:
				Set(state, AccountStatus.Connected, probe.Stage == WaStage.Ready ? "ready" : "signed in", now);
				break;
			case WaStage.QrCode:
#if STORE_EDITION
				Set(state, AccountStatus.LoggedOut, "link the account again", now);
#else
				Set(state, AccountStatus.LoggedOut, "scan the QR code", now);
#endif
				break;
			case WaStage.OtherWindow:
				Set(state, AccountStatus.Error, "open in another window", now);
				break;
			default:
				Connecting(state, probe.Stage == WaStage.Loading ? "loading" : "no answer yet", now);
				break;
			}
		}
		if (state.Status != AccountStatus.Connected && before == AccountStatus.Connected)
		{
			// A different account may be linked after a new QR scan: read the identity again next time.
			state.Number = "";
			state.ProfileName = "";
		}
		return before != state.Status || beforeDetail != state.Detail;
	}

	private static void Connecting(AccountState state, string detail, DateTime now)
	{
		if (state.Status != AccountStatus.Connecting && state.Status != AccountStatus.Error)
		{
			Set(state, AccountStatus.Connecting, detail, now);
			return;
		}
		if (state.Status == AccountStatus.Error && state.Detail != "not responding")
		{
			// Was "open in another window" (or similar) and now loads again.
			Set(state, AccountStatus.Connecting, detail, now);
			return;
		}
		if ((now - state.Since).TotalSeconds > StuckSeconds)
		{
			if (state.Status != AccountStatus.Error)
			{
				state.Status = AccountStatus.Error;
			}
			state.Detail = "not responding";
			return;
		}
		state.Detail = detail;
	}

	private static void Set(AccountState state, AccountStatus status, string detail, DateTime now)
	{
		if (state.Status != status)
		{
			state.Since = now;
		}
		state.Status = status;
		state.Detail = detail;
	}

	/// <summary>Digits of a WhatsApp id ("9665...@c.us" -> "9665..."). Empty when there are none.</summary>
	public static string NumberFromWid(string wid)
	{
		if (string.IsNullOrWhiteSpace(wid))
		{
			return "";
		}
		string text = wid.Trim().Trim('"');
		int at = text.IndexOf('@');
		if (at >= 0)
		{
			text = text.Substring(0, at);
		}
		int colon = text.IndexOf(':');
		if (colon >= 0)
		{
			// Multi-device ids look like "9665xxxxxxx:12@c.us".
			text = text.Substring(0, colon);
		}
		System.Text.StringBuilder digits = new System.Text.StringBuilder();
		foreach (char c in text)
		{
			if (c >= '0' && c <= '9')
			{
				digits.Append(c);
			}
		}
		return digits.Length >= 6 ? digits.ToString() : "";
	}
}
