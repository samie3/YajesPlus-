#if !STORE_EDITION
namespace YajesPlus.StoreApp;

/// <summary>
/// 1.0.36, FULL edition only (MSI / ZIP; this file is not compiled with STORE_EDITION): the three ways the Send screen
/// can send, and the pure rules that keep them from sending one person the same message twice. Unit tested in
/// tools/tests/store-edition ("full edition send ways").
///
///  - "qr": WhatsApp Web, linked with a QR code (the full app's own engine, RunSingle / RunGroup), unchanged.
///  - "assisted": the Store edition's click-to-chat send: the app opens the person's chat with the message typed in and
///    the user presses Send in WhatsApp (YajesForm.StoreEdition.cs, store.session.*).
///  - "cloud": the Store edition's WhatsApp Business Cloud API send with the user's own Meta credentials.
///
/// Rules shared by the three ways in the full edition:
///  - one send at a time across ways: an official send (assisted / Cloud API) cannot start while a QR campaign is running
///    or paused in the app, and a QR campaign cannot start (or resume, or start from a schedule) while an official send
///    is open (running, paused or stopped at a limit). Switching the method on the Send screen never changes a send
///    that is already open;
///  - who was messaged is one record for all three ways (the Safety Center cooldown, Settings > Sending "Skip numbers
///    already sent"): a confirmed official send is recorded there, and an official send skips everyone the cooldown
///    holds, exactly as a QR campaign does;
///  - opt-out: the block list and the opt-out list (every way a number is written, WhatsApp linked ids) are checked when
///    the send is planned AND again right before each person is sent, so a STOP reply that arrives mid-send is honoured;
///  - a Cloud API request that was going out when the app stopped is never sent again (1.0.35 Store rule) and also
///    counts as messaged for the cooldown, because Meta may have delivered it;
///  - the full edition's trial / activation rules apply (the workspace opens with a key or during the 3-day trial);
///    the Store edition's "sending locked after the trial" rule does not.
/// </summary>
public static class SendMethods
{
	public const string WhatsAppWeb = "qr";

	public const string Assisted = "assisted";

	public const string Cloud = "cloud";

	/// <summary>Why the person is not sent right now: opted out / blocked.</summary>
	public const string GateOptOut = "optout";

	/// <summary>Why the person is not sent right now: messaged recently by any way (cooldown).</summary>
	public const string GateRecent = "recent";

	/// <summary>Another send is in the way: a QR campaign is running or paused.</summary>
	public const string BlockQrSending = "qr-sending";

	/// <summary>Another send is in the way: an official (assisted / Cloud API) send is open.</summary>
	public const string BlockOfficialOpen = "official-open";

	/// <summary>The method as saved or sent by the page; anything unknown is the full app's own QR way.</summary>
	public static string Normalize(string method)
	{
		return method == Assisted || method == Cloud ? method : WhatsAppWeb;
	}

	public static bool IsOfficial(string method)
	{
		return method == Assisted || method == Cloud;
	}

	/// <summary>An official send in this state still owns the people in it (it can go on sending).</summary>
	public static bool IsOpen(string sessionStatus)
	{
		return sessionStatus == "running" || sessionStatus == "paused" || sessionStatus == "limit";
	}

	/// <summary>Why a send by <paramref name="method"/> cannot start now ("" = it can). One send at a time across the
	/// three ways; the QR way also keeps its own rule (one campaign at a time), checked by CampaignStart.</summary>
	public static string StartBlock(string method, bool qrSending, string officialSessionStatus)
	{
		if (qrSending)
		{
			return BlockQrSending;
		}
		if (IsOpen(officialSessionStatus))
		{
			return BlockOfficialOpen;
		}
		return "";
	}

	/// <summary>Full edition: sending through an official way follows the full app's own rule (the workspace is open, so
	/// a key is active or the trial runs). The Store edition's rule (locked after the trial without a key) is unchanged
	/// and lives in YajesForm.StoreEdition.cs.</summary>
	public static bool OfficialSendAllowed(bool storeEdition, bool keyActive, bool trialActive)
	{
		return !storeEdition || keyActive || trialActive;
	}

	/// <summary>Checked right before each person of an official send: "" = send, <see cref="GateOptOut"/> = on the
	/// opt-out / block list (never sent), <see cref="GateRecent"/> = messaged recently by any way (cooldown on).</summary>
	public static string ItemGate(bool excluded, bool inCooldown)
	{
		if (excluded)
		{
			return GateOptOut;
		}
		return inCooldown ? GateRecent : "";
	}

	/// <summary>The session status a gated person gets: "optout" or "skipped".</summary>
	public static string GatedStatus(string gate)
	{
		return gate == GateOptOut ? "optout" : "skipped";
	}

	/// <summary>A Cloud API item in this status may have reached Meta and must count as messaged for the cooldown.</summary>
	public static bool MayHaveReachedMeta(string status, bool cloud)
	{
		return cloud && (status == "sent" || status == "opened");
	}
}
#endif
