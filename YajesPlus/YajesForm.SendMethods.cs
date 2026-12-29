#if !STORE_EDITION
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Contacts;
using YajesPlus.StoreApp;

namespace YajesPlus;

/// <summary>
/// 1.0.36, FULL edition only (not compiled with STORE_EDITION): the Store edition's two official send ways (assisted
/// send and the WhatsApp Business Cloud API, YajesForm.StoreEdition.cs) are offered next to the full app's WhatsApp Web
/// (QR) sending, which is unchanged. The page (WebUI/send-methods.js) uses the same "store.*" commands as the Store
/// page; this file adds what the full edition needs around them (rules in Store/SendMethods.cs):
///  - the audience is the Send screen's own (audience picker or pasted numbers, resolved as for a QR campaign);
///  - one send at a time across the three ways; the Safety Center cooldown is the one "who was messaged" record;
///  - the block list and the opt-out list are read the way the QR engine reads them, before each person too;
///  - the stop line comes from Settings > Sending (compliance.json), as for QR campaigns.
/// Data: store-edition.json / store-consent.json in the data folder (new files; contacts.db, lists, templates and the
/// QR campaign tables are read, never changed in shape).
/// </summary>
public partial class YajesForm
{
	/// <summary>"store.*" commands in the full edition.</summary>
	private WebCommandResult ExecuteFullOfficialCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		if (type == "store.session.start" || type == "store.preview")
		{
			FullOptOutDefaults(payload);
		}
		return ExecuteStoreCommand(type, payload);
	}

	/// <summary>An official send (assisted / Cloud API) is open: it still owns the people in it.</summary>
	internal bool FullOfficialSendOpen()
	{
		try
		{
			StoreSession session = StoreDb().File.Session;
			return session != null && SendMethods.IsOpen(session.Status);
		}
		catch (Exception ex)
		{
			Utils.LogError("SendMethods.Open", ex);
			return false;
		}
	}

	/// <summary>Official send start / Continue: refused while a QR campaign is running or paused in the app.</summary>
	private void FullThrowIfQrSending()
	{
		if (SendMethods.StartBlock(SendMethods.Cloud, FindRunningCampaign() != null, null) == SendMethods.BlockQrSending)
		{
			throw new InvalidOperationException(StoreText("A WhatsApp Web campaign is sending now. Stop it (or let it finish) before sending another way.", "توجد حملة عبر واتساب ويب قيد الإرسال. أوقفها أو انتظر انتهاءها قبل الإرسال بطريقة أخرى."));
		}
	}

	/// <summary>QR campaign start / resume: refused while an official send is open.</summary>
	internal void FullThrowIfOfficialOpen()
	{
		if (FullOfficialSendOpen())
		{
			throw new InvalidOperationException(StoreText("An assisted or Cloud API send is open. Finish or stop it on the Send screen first.", "يوجد إرسال بمساعدتك أو عبر Cloud API مفتوح. أنهِه أو أوقفه من شاشة الإرسال أولًا."));
		}
	}

	/// <summary>The stop line of Settings > Sending (the same one QR campaigns use), unless the page chose one.</summary>
	private static void FullOptOutDefaults(JObject payload)
	{
		ComplianceSettings settings = ComplianceSettingsSnapshot();
		if (payload["addOptOutLine"] == null || payload["addOptOutLine"].Type == JTokenType.Null)
		{
			payload["addOptOutLine"] = settings.AppendOptOutLine;
		}
		if (payload["optOutLine"] == null || payload["optOutLine"].Type == JTokenType.Null)
		{
			payload["optOutLine"] = settings.OptOutLine ?? "";
		}
	}

	/// <summary>Audience "picker": the Send screen's audience picker or pasted numbers, resolved exactly as a QR
	/// campaign resolves them (YajesForm.Audience.cs ApplyContactAudience).</summary>
	private List<KeyValuePair<string, string>> FullPickerPeople(JObject audience)
	{
		JObject recipients = audience?["recipients"] as JObject ?? new JObject();
		string boxText = recipients.Value<string>("text");
		List<ContactListMember> chosen;
		if (!string.IsNullOrWhiteSpace(boxText))
		{
			chosen = AudienceFromText(boxText);
		}
		else
		{
			RefreshRuleLists(force: true);
			ContactListData data = AudienceData();
			AudienceSelection selection = ContactLists.Clean(ParseSelection(recipients), data);
			chosen = ContactLists.Resolve(selection, AudienceContacts(), data);
		}
		return chosen.Select(member => new KeyValuePair<string, string>(member.Phone ?? "", member.Name ?? "")).ToList();
	}

	/// <summary>On the block list or the opt-out list, read the way the QR engine reads them (every way a number is
	/// written, WhatsApp linked ids).</summary>
	private static bool FullExcluded(string phone)
	{
		try
		{
			return SendExclusionsCurrent().Excludes(phone);
		}
		catch (Exception ex)
		{
			Utils.LogError("SendMethods.Excluded", ex);
			return false;
		}
	}

	/// <summary>Takes out of the plan everyone messaged recently by any way (Safety Center cooldown, on by default).
	/// Returns how many.</summary>
	private int FullDropRecent(StorePlan plan)
	{
		int before = plan.Send.Count;
		plan.Send.RemoveAll(person => SendGuardInCooldown(person.Phone));
		return before - plan.Send.Count;
	}

	/// <summary>Right before one person of an official send: opted out / blocked, or messaged recently, means not sent
	/// (the item is marked and its reason written). Returns the gate ("" = send).</summary>
	private string FullItemGate(SessionItem item)
	{
		string gate = SendMethods.ItemGate(FullExcluded(item.Phone), SendGuardInCooldown(item.Phone));
		if (gate.Length == 0)
		{
			return gate;
		}
		item.Status = SendMethods.GatedStatus(gate);
		item.Detail = gate == SendMethods.GateOptOut
			? StoreText("Asked to stop (opt-out list or block list). Not sent.", "طلب الإيقاف (قائمة إلغاء الاشتراك أو قائمة الحظر). لم يُرسل.")
			: StoreText("Messaged recently (Skip numbers already sent). Not sent.", "تمت مراسلته مؤخرًا (تخطي الأرقام المرسل لها). لم يُرسل.");
		item.At = StoreNow();
		return gate;
	}

	/// <summary>A confirmed official send (or a Cloud API request that may have reached Meta): recorded in the Safety
	/// Center cooldown, the record QR campaigns check before every person. The daily count of WhatsApp Web accounts is
	/// not touched (an official send does not use them).</summary>
	private void FullRecordOfficialSend(string phone, string name)
	{
		try
		{
			SafetyEnsureLoaded();
			string key = SafetyNormalizeNumber(phone);
			if (key.Length == 0)
			{
				return;
			}
			lock (safetyLock)
			{
				safetyHistory = safetyHistory ?? SafetyNormalizeHistory(null);
				SendLedger.RecordCooldown(safetyHistory, key, name ?? "", DateTime.UtcNow);
				SafetyTrimHistory(safetyHistory["numbers"] as JObject);
				SafetyPersistHistory();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("SendMethods.Record", ex);
		}
	}

	/// <summary>Cloud API items still "opened" (in flight when the send or the app stopped): Meta may have them, so they
	/// count as messaged before they become "not confirmed".</summary>
	private void FullRecordInFlight(StoreSession session)
	{
		if (session == null)
		{
			return;
		}
		foreach (SessionItem item in session.Items.Where(i => i.Status == "opened" && SendMethods.MayHaveReachedMeta(i.Status, session.Mode == "cloud")).ToList())
		{
			FullRecordOfficialSend(item.Phone, item.Name);
		}
	}
}
#endif
