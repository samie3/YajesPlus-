using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Contacts;
using YajesPlus.StoreApp;

namespace YajesPlus;

/// <summary>
/// Microsoft Store edition (Edition.Store, see Store/Edition.cs and docs/MICROSOFT-STORE.md): the page store.html and
/// the bridge commands "store.*". In this edition the bridge answers only the commands listed in StoreAllows; every
/// other command (WhatsApp Web automation, Google Maps, group tools, updates) is refused before it runs. The MSI build
/// compiles this file too but never reaches it: "store.*" commands are unknown there.
/// </summary>
public partial class YajesForm
{
	private StoreData storeData;

	private System.Windows.Forms.Timer storeTimer;

	private CancellationTokenSource storeCloudCancel;

	private bool storeCloudRunning;

	/// <summary>Commands of the shared Web UI a Store edition page may still use (none of them loads WhatsApp Web, runs
	/// a script in a web page, downloads code or reads Google Maps).</summary>
	private static readonly HashSet<string> StoreAllowedCommands = new HashSet<string>(StringComparer.Ordinal)
	{
		"get-state", "set-language", "window-minimize", "window-toggle-maximize", "window-close", "open-folder",
		"numbers.file", "numbers.parse", "numbers.clipboard",
		"templates.state", "templates.save", "templates.delete", "templates.duplicate", "templates.preview",
		"blocklist.get", "blocklist.save", "contact-update", "contact-delete", "export-contacts", "updates.check"
	};

	internal static bool StoreAllows(string type)
	{
		return !string.IsNullOrEmpty(type) && (type.StartsWith("store.", StringComparison.Ordinal) || StoreAllowedCommands.Contains(type));
	}

	private static string StoreText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static string StoreNotInEdition()
	{
		return StoreText("This feature is not part of the Microsoft Store edition.", "هذه الميزة ليست ضمن نسخة متجر Microsoft.");
	}

	private StoreData StoreDb()
	{
		return storeData ?? (storeData = new StoreData(Config.GetSysFolderPath()));
	}

	/// <summary>An activation key was accepted this run.</summary>
	private static bool StoreKeyActive => LicenseSession.IsActive;

	/// <summary>No daily cap: a key, or the device's free 3-day trial (1.0.30, <see cref="TrialClock"/>) is still running.
	/// After the trial sending is locked until a key is entered (nothing free after the trial, owner 27 Dec 2026); contacts, templates,
	/// history and backup stay available. Every other safety rule
	/// (consent, opt-out, one chat at a time, the user presses Send) applies in all three cases.</summary>
#if STORE_EDITION
	private static bool StoreUnlocked => StoreKeyActive || TrialLogic.StoreNoDailyCap(StoreKeyActive, TrialClock.Active);
#else
	// 1.0.36, full edition: the official send ways follow the full app's own trial / activation rule (the workspace is
	// open: a key or the 3-day trial); the Store edition's "locked after the trial" rule is not applied here.
	private static bool StoreUnlocked => SendMethods.OfficialSendAllowed(false, StoreKeyActive, TrialClock.Active);
#endif

	/// <summary>Owner, 27 Dec 2026: nothing free after the trial. No key and the trial over = every send path is locked (assisted send,
	/// Cloud API, reminders / scheduled sends); contacts, templates, history and backup stay available.</summary>
	private static bool StoreSendLocked => !StoreUnlocked && StoreLogic.FreeDailyMessages == 0;

	private static void StoreThrowIfSendLocked()
	{
		if (StoreSendLocked)
		{
			throw new InvalidOperationException(StoreFreeLimitText());
		}
	}

	// ----- start, background --------------------------------------------------------------------------------------

	/// <summary>The Store page said it is ready: answer with the Store state (the full app's state is never built).</summary>
	private void StoreReady(string id, JObject payload)
	{
		string lang = payload?.Value<string>("lang") ?? "";
		string dir = payload?.Value<string>("dir") ?? "";
		StartupStatus.Mark("store-ui: lang=" + lang + " dir=" + dir);
		Reply(id, new { state = StoreStateForWeb() });
	}

	private void StoreStartBackground()
	{
		if (storeTimer != null)
		{
			return;
		}
		storeTimer = new System.Windows.Forms.Timer { Interval = 30000 };
		storeTimer.Tick += delegate { StoreReminderTick(); };
		storeTimer.Start();
		StoreReminderTick();
		// A Cloud API send that was running when the app closed waits for Resume (never restarted by itself).
		try
		{
			StoreSession session = StoreDb().File.Session;
			if (session != null && session.Mode == "cloud")
			{
				// 1.0.35: a person whose request was going out when the app stopped (crash, Task Manager, power cut) is
				// saved as "opened". Meta may have it, so it becomes "not confirmed" and is never sent again on Continue.
#if !STORE_EDITION
				// 1.0.36, full edition: Meta may have them, so QR campaigns skip them too (Safety Center cooldown).
				FullRecordInFlight(session);
#endif
				bool changed = StoreRecoverInFlight(session);
				if (session.Status == "running")
				{
					session.Status = "paused";
					session.Problem = StoreText("The app was closed during this send. Press Continue to send to the rest.", "أُغلق التطبيق أثناء هذا الإرسال. اضغط متابعة للإرسال للبقية.");
					changed = true;
				}
				if (changed)
				{
					StoreDb().Save();
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.Start", ex);
		}
	}

	private void StorePost(string kind, object data = null)
	{
		try
		{
			webShell?.PostObject(new { type = "store", kind, data });
		}
		catch (Exception)
		{
		}
	}

	// ----- commands ---------------------------------------------------------------------------------------------

	private WebCommandResult ExecuteStoreCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch (type)
		{
		case "store.state":
			return new WebCommandResult { Data = StoreStateForWeb() };
		case "store.contacts":
			return StoreContacts(payload);
		case "store.contacts.add":
			return StoreContactsAdd(payload);
		case "store.consent.set":
			return StoreConsentSet(payload);
		case "store.optout.set":
			return StoreOptOutSet(payload);
		case "store.optout.list":
			return StoreOptOutList();
		case "store.optout.add":
			return StoreOptOutAdd(payload);
		case "store.settings.save":
			return StoreSettingsSave(payload);
		case "store.cloud.save":
			return StoreCloudSave(payload);
		case "store.cloud.clear":
			return StoreCloudClear();
		case "store.cloud.templates":
			return StoreCloudTemplates();
		case "store.preview":
			return StorePreview(payload);
		case "store.session.start":
			return new WebCommandResult { Data = StoreSessionStart(payload) };
		case "store.session.state":
			return new WebCommandResult { Data = new { session = StoreSessionForWeb(StoreDb().File.Session) } };
		case "store.session.open":
			return StoreSessionOpen(payload);
		case "store.session.mark":
			return StoreSessionMark(payload);
		case "store.session.resume":
			return StoreSessionResume();
		case "store.session.stop":
			return StoreSessionStop();
		case "store.session.close":
			return StoreSessionClose();
		case "store.reminder.save":
			return StoreReminderSave(payload);
		case "store.reminder.delete":
			return StoreReminderDelete(payload);
		case "store.reminder.start":
			return StoreReminderStart(payload);
		case "store.unlock":
			return new WebCommandResult { Data = new { ok = true }, After = StoreShowActivation };
		case "store.open-link":
			return StoreOpenLink(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	// ----- state --------------------------------------------------------------------------------------------------

	private object StoreStateForWeb()
	{
		StoreData db = StoreDb();
		StoreFile file = db.File;
		StoreSettings settings = file.Settings;
		string version = "1.0.0";
		try
		{
			version = new Version(Application.ProductVersion).ToString(3);
		}
		catch (Exception)
		{
		}
		int used = db.UsedToday();
		int remaining = StoreLogic.Remaining(StoreUnlocked, used);
		int contacts = 0;
		int optedIn = 0;
		int optedOut = 0;
		try
		{
			HashSet<string> blocked = StoreBlockedSet();
			foreach (ContactRecord record in ContactsDb().Records())
			{
				if (!record.InList)
				{
					continue;
				}
				contacts++;
				ConsentEntry entry = db.ConsentOf(record.E164);
				if (record.OptOut || blocked.Contains(record.E164) || (entry != null && entry.OptOut))
				{
					optedOut++;
				}
				else if (entry != null && entry.OptIn)
				{
					optedIn++;
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.State", ex);
		}
		return new
		{
			edition = Edition.Name,
			version,
			language = Strings.IsRTL() ? "ar" : "en",
			packaged = PackageIdentity.IsPackaged,
			unlocked = StoreKeyActive,
			noDailyCap = StoreUnlocked,
			// The free trial ended and no key: sending is locked, the page shows "Your free trial has ended".
			locked = !StoreUnlocked,
			trial = TrialClock.ForWeb(),
			freeLimit = StoreLogic.FreeDailyMessages,
			usedToday = used,
			remaining = remaining == int.MaxValue ? -1 : remaining,
			settings = new
			{
				mode = settings.Mode,
				openIn = settings.OpenIn,
				addOptOutLine = settings.AddOptOutLine,
				optOutLine = settings.OptOutLine,
				defaultOptOutAr = StoreLogic.OptOutLineArabic,
				defaultOptOutEn = StoreLogic.OptOutLineEnglish
			},
			cloud = new
			{
				configured = StoreCloudConfigured(settings),
				phoneNumberId = settings.CloudPhoneNumberId,
				businessAccountId = settings.CloudBusinessAccountId,
				apiVersion = StoreLogic.EffectiveApiVersion(settings.CloudApiVersion),
				hasToken = settings.CloudTokenProtected.Length > 0,
				verifiedName = settings.CloudVerifiedName,
				displayNumber = settings.CloudDisplayNumber,
				checkedAt = settings.CloudCheckedAt
			},
			counts = new { contacts, optedIn, optedOut, noConsent = Math.Max(0, contacts - optedIn - optedOut) },
			lists = StoreListsForWeb(),
			session = StoreSessionForWeb(file.Session),
			history = file.History.AsEnumerable().Reverse().Take(10).Select(StoreSessionSummary).ToList(),
			reminders = file.Reminders.Where(r => r.Status != "done" && r.Status != "dismissed").OrderBy(r => r.At, StringComparer.Ordinal).Select(StoreReminderForWeb).ToList(),
			links = AppLinks.ForWeb(),
			support = new { site = StoreLogic.SupportSite, email = StoreLogic.SupportEmail },
			privacyAr = "https://plus.yaajes.com/privacy/",
			privacyEn = "https://plus.yaajes.com/en/privacy/"
		};
	}

	private static bool StoreCloudConfigured(StoreSettings settings)
	{
		return StoreLogic.IsMetaId(settings.CloudPhoneNumberId) && settings.CloudTokenProtected.Length > 0;
	}

	private List<object> StoreListsForWeb()
	{
		List<object> result = new List<object>();
		try
		{
			foreach (ContactList list in AudienceData().Lists)
			{
				result.Add(new { id = list.Id, name = list.Name, count = list.Rule != null ? -1 : list.Members.Count, smart = list.Rule != null });
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.Lists", ex);
		}
		return result;
	}

	private HashSet<string> StoreBlockedSet()
	{
		HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
		foreach (string line in ReadBlockList())
		{
			string phone = StoreLogic.NormalizePhone(line, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			set.Add(phone.Length > 0 ? phone : line);
		}
		return set;
	}

	private static string StoreNow()
	{
		return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
	}

	// ----- contacts and consent -------------------------------------------------------------------------------------

	private WebCommandResult StoreContacts(JObject payload)
	{
		string query = (payload.Value<string>("q") ?? "").Trim();
		string filter = payload.Value<string>("filter") ?? "all";
		int offset = Math.Max(0, payload.Value<int?>("offset") ?? 0);
		int limit = Math.Max(1, Math.Min(500, payload.Value<int?>("limit") ?? 200));
		StoreData db = StoreDb();
		HashSet<string> blocked = StoreBlockedSet();
		List<ContactRecord> records = ContactsDb().Records().Where(record => record.InList).ToList();
		string folded = ContactImportPlanner.Fold(query);
		string digits = StoreLogic.DigitsOnly(query);
		List<object> rows = new List<object>();
		int total = 0;
		foreach (ContactRecord record in records)
		{
			ConsentEntry entry = db.ConsentOf(record.E164);
			bool optOut = record.OptOut || blocked.Contains(record.E164) || (entry != null && entry.OptOut);
			bool optIn = !optOut && entry != null && entry.OptIn;
			if (filter == "optin" && !optIn || filter == "nooptin" && (optIn || optOut) || filter == "optout" && !optOut)
			{
				continue;
			}
			if (query.Length > 0)
			{
				bool match = (digits.Length >= 3 && record.E164.Contains(digits))
					|| ContactImportPlanner.Fold(record.Name).Contains(folded) || ContactImportPlanner.Fold(record.City).Contains(folded);
				if (!match)
				{
					continue;
				}
			}
			total++;
			if (total <= offset || rows.Count >= limit)
			{
				continue;
			}
			rows.Add(new
			{
				phone = record.E164,
				name = record.Name,
				city = record.City,
				optIn,
				optOut,
				source = optIn ? entry.Source : "",
				at = optIn ? entry.At : ""
			});
		}
		return new WebCommandResult { Data = new { rows, total, offset, limit } };
	}

	private static List<string> StorePhones(JObject payload)
	{
		List<string> phones = new List<string>();
		if (payload["phones"] is JArray array)
		{
			foreach (JToken token in array)
			{
				string phone = StoreLogic.NormalizePhone(token?.ToString() ?? "", PhoneRules.CountryCode, PhoneRules.AutoPrefix);
				if (phone.Length > 0 && !phones.Contains(phone))
				{
					phones.Add(phone);
				}
			}
		}
		return phones;
	}

	private static List<string> StorePhonesFromText(string text)
	{
		ContactParseResult parsed = ContactTextParser.Parse(text ?? "", null, ContactLists.MaxMembers, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		return parsed.Contacts.Select(contact => StoreLogic.NormalizePhone(contact.Number, PhoneRules.CountryCode, PhoneRules.AutoPrefix))
			.Where(phone => phone.Length > 0).Distinct(StringComparer.Ordinal).ToList();
	}

	private WebCommandResult StoreContactsAdd(JObject payload)
	{
		string text = payload.Value<string>("text") ?? "";
		bool optIn = payload.Value<bool?>("optIn") ?? false;
		string source = (payload.Value<string>("source") ?? "").Trim();
		if (optIn && source.Length == 0)
		{
			throw new InvalidOperationException(StoreText("Say how these people agreed (for example: booking form, in the shop).", "اكتب كيف وافق هؤلاء (مثال: نموذج الحجز، في المحل)."));
		}
		WebCommandResult added = PasteWebContacts(new JObject { ["text"] = text });
		int marked = 0;
		if (optIn)
		{
			List<string> phones = StorePhonesFromText(text);
			StoreDb().SetOptIn(phones, true, source);
			StoreDb().SaveConsent();
			marked = phones.Count;
		}
		JObject data = added.Data != null ? JObject.FromObject(added.Data) : new JObject();
		data["optedIn"] = marked;
		return new WebCommandResult { Data = data };
	}

	private WebCommandResult StoreConsentSet(JObject payload)
	{
		List<string> phones = StorePhones(payload);
		bool optIn = payload.Value<bool?>("optIn") ?? true;
		string source = (payload.Value<string>("source") ?? "").Trim();
		if (optIn && source.Length == 0)
		{
			throw new InvalidOperationException(StoreText("Say how these people agreed (for example: booking form, in the shop).", "اكتب كيف وافق هؤلاء (مثال: نموذج الحجز، في المحل)."));
		}
		StoreDb().SetOptIn(phones, optIn, source);
		StoreDb().SaveConsent();
		return new WebCommandResult { Data = new { ok = true, count = phones.Count } };
	}

	private WebCommandResult StoreOptOutSet(JObject payload)
	{
		List<string> phones = StorePhones(payload);
		bool optOut = payload.Value<bool?>("optOut") ?? true;
		StoreApplyOptOut(phones, optOut);
		return new WebCommandResult { Data = new { ok = true, count = phones.Count } };
	}

	private void StoreApplyOptOut(List<string> phones, bool optOut)
	{
		StoreDb().SetOptOut(phones, optOut);
		StoreDb().SaveConsent();
		try
		{
			ContactStore store = ContactsDb();
			foreach (string phone in phones)
			{
				store.SetOptOut(phone, optOut, "store", "");
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.OptOut", ex);
		}
		ComplianceChanged();
		if (!optOut)
		{
			// Taken off the opt-out list: also off the block list, or the next send would still skip them.
			try
			{
				string path = Config.getBlocklistFile();
				List<string> kept = ReadBlockList().Where(line => !phones.Contains(StoreLogic.NormalizePhone(line, PhoneRules.CountryCode, PhoneRules.AutoPrefix))).ToList();
				System.IO.File.WriteAllLines(path, kept);
			}
			catch (Exception ex)
			{
				Utils.LogError("Store.BlockList", ex);
			}
		}
	}

	private WebCommandResult StoreOptOutList()
	{
		HashSet<string> all = StoreBlockedSet();
		foreach (KeyValuePair<string, ConsentEntry> pair in StoreDb().Consent)
		{
			if (pair.Value != null && pair.Value.OptOut)
			{
				all.Add(pair.Key);
			}
		}
		try
		{
			foreach (ContactRecord record in ContactsDb().Records())
			{
				if (record.OptOut)
				{
					all.Add(record.E164);
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.OptOutList", ex);
		}
		return new WebCommandResult { Data = new { phones = all.OrderBy(p => p, StringComparer.Ordinal).ToList() } };
	}

	private WebCommandResult StoreOptOutAdd(JObject payload)
	{
		List<string> phones = StorePhonesFromText(payload.Value<string>("text") ?? "");
		StoreApplyOptOut(phones, true);
		return new WebCommandResult { Data = new { ok = true, count = phones.Count } };
	}

	// ----- settings and the Cloud API ------------------------------------------------------------------------------

	private WebCommandResult StoreSettingsSave(JObject payload)
	{
		StoreData db = StoreDb();
		StoreSettings settings = db.File.Settings;
		string mode = payload.Value<string>("mode");
		if (mode == "assisted" || mode == "cloud")
		{
			settings.Mode = mode;
		}
		string openIn = payload.Value<string>("openIn");
		if (openIn == "app" || openIn == "web")
		{
			settings.OpenIn = openIn;
		}
		if (payload["addOptOutLine"] != null)
		{
			settings.AddOptOutLine = payload.Value<bool>("addOptOutLine");
		}
		if (payload["optOutLine"] != null)
		{
			string line = (payload.Value<string>("optOutLine") ?? "").Trim();
			settings.OptOutLine = line.Length > 200 ? line.Substring(0, 200) : line;
		}
		db.Save();
		return new WebCommandResult { Data = new { ok = true } };
	}

	private WebCommandResult StoreCloudSave(JObject payload)
	{
		string phoneNumberId = (payload.Value<string>("phoneNumberId") ?? "").Trim();
		string businessId = (payload.Value<string>("businessAccountId") ?? "").Trim();
		string token = (payload.Value<string>("token") ?? "").Trim();
		string version = (payload.Value<string>("apiVersion") ?? "").Trim();
		if (!StoreLogic.IsMetaId(phoneNumberId))
		{
			throw new InvalidOperationException(StoreText("Paste the Phone number ID from Meta (WhatsApp > API Setup): digits only.", "الصق Phone number ID من Meta (WhatsApp > API Setup): أرقام فقط."));
		}
		if (businessId.Length > 0 && !StoreLogic.IsMetaId(businessId))
		{
			throw new InvalidOperationException(StoreText("The WhatsApp Business account ID is digits only.", "معرّف حساب واتساب للأعمال أرقام فقط."));
		}
		StoreData db = StoreDb();
		StoreSettings settings = db.File.Settings;
		string useToken = token.Length > 0 ? token : StoreData.Unprotect(settings.CloudTokenProtected);
		if (useToken.Length == 0)
		{
			throw new InvalidOperationException(StoreText("Paste the access token from Meta.", "الصق رمز الوصول (Access token) من Meta."));
		}
		string useVersion = StoreLogic.EffectiveApiVersion(version);
		bool arabic = Strings.IsRTL();
		return new WebCommandResult
		{
			Async = async () =>
			{
				CloudApiClient.Answer answer = await CloudApiClient.CheckNumberAsync(useVersion, phoneNumberId, useToken, CancellationToken.None);
				if (answer.Status != 200)
				{
					CloudSendResult failed = StoreLogic.ParseSendResponse(answer.Status, answer.Body, arabic);
					throw new InvalidOperationException(failed.Error);
				}
				JObject json = JObject.Parse(answer.Body);
				lock (db.Gate)
				{
					settings.CloudPhoneNumberId = phoneNumberId;
					settings.CloudBusinessAccountId = businessId;
					settings.CloudApiVersion = useVersion;
					settings.CloudTokenProtected = StoreData.Protect(useToken);
					settings.CloudVerifiedName = json.Value<string>("verified_name") ?? "";
					settings.CloudDisplayNumber = json.Value<string>("display_phone_number") ?? "";
					settings.CloudCheckedAt = StoreNow();
				}
				db.Save();
				return new { ok = true, verifiedName = settings.CloudVerifiedName, displayNumber = settings.CloudDisplayNumber };
			}
		};
	}

	private WebCommandResult StoreCloudClear()
	{
		StoreData db = StoreDb();
		StoreSettings settings = db.File.Settings;
		settings.CloudTokenProtected = "";
		settings.CloudPhoneNumberId = "";
		settings.CloudBusinessAccountId = "";
		settings.CloudVerifiedName = "";
		settings.CloudDisplayNumber = "";
		settings.CloudCheckedAt = "";
		if (settings.Mode == "cloud")
		{
			settings.Mode = "assisted";
		}
		db.Save();
		return new WebCommandResult { Data = new { ok = true } };
	}

	private WebCommandResult StoreCloudTemplates()
	{
		StoreSettings settings = StoreDb().File.Settings;
		if (!StoreCloudConfigured(settings))
		{
			throw new InvalidOperationException(StoreText("Connect the WhatsApp Business Cloud API in Settings first.", "اربط WhatsApp Business Cloud API من الإعدادات أولًا."));
		}
		if (!StoreLogic.IsMetaId(settings.CloudBusinessAccountId))
		{
			throw new InvalidOperationException(StoreText("Add the WhatsApp Business account ID in Settings to list your templates.", "أضف معرّف حساب واتساب للأعمال في الإعدادات لعرض قوالبك."));
		}
		string token = StoreData.Unprotect(settings.CloudTokenProtected);
		string version = settings.CloudApiVersion;
		string business = settings.CloudBusinessAccountId;
		bool arabic = Strings.IsRTL();
		return new WebCommandResult
		{
			Async = async () =>
			{
				CloudApiClient.Answer answer = await CloudApiClient.TemplatesAsync(version, business, token, CancellationToken.None);
				if (answer.Status != 200)
				{
					throw new InvalidOperationException(StoreLogic.ParseSendResponse(answer.Status, answer.Body, arabic).Error);
				}
				List<object> templates = new List<object>();
				JArray data = JObject.Parse(answer.Body)["data"] as JArray ?? new JArray();
				foreach (JToken item in data)
				{
					string body = "";
					int variables = 0;
					foreach (JToken component in item["components"] as JArray ?? new JArray())
					{
						if (string.Equals(component.Value<string>("type"), "BODY", StringComparison.OrdinalIgnoreCase))
						{
							body = component.Value<string>("text") ?? "";
							variables = System.Text.RegularExpressions.Regex.Matches(body, @"\{\{\s*\d+\s*\}\}").Count;
						}
					}
					templates.Add(new
					{
						name = item.Value<string>("name") ?? "",
						language = item.Value<string>("language") ?? "",
						status = item.Value<string>("status") ?? "",
						category = item.Value<string>("category") ?? "",
						body,
						variables
					});
				}
				return new { templates };
			}
		};
	}

	// ----- audience and preview -------------------------------------------------------------------------------------

	/// <summary>Everyone the chosen audience holds, with their consent (before the rules of StoreLogic.Plan).</summary>
	private List<StoreRecipient> StoreAudience(JObject audience)
	{
		audience = audience ?? new JObject();
		string source = audience.Value<string>("source") ?? "optin";
		StoreData db = StoreDb();
		HashSet<string> blocked = StoreBlockedSet();
		Dictionary<string, ContactRecord> records = new Dictionary<string, ContactRecord>(StringComparer.Ordinal);
		List<ContactRecord> all = ContactsDb().Records();
		foreach (ContactRecord record in all)
		{
			if (!records.ContainsKey(record.E164))
			{
				records[record.E164] = record;
			}
		}
		List<KeyValuePair<string, string>> people = new List<KeyValuePair<string, string>>();
		switch (source)
		{
		case "contacts":
		case "optin":
			people.AddRange(all.Where(record => record.InList).Select(record => new KeyValuePair<string, string>(record.E164, record.Name)));
			break;
		case "list":
		{
			string listId = audience.Value<string>("listId") ?? "";
			ContactList list = AudienceData().Lists.FirstOrDefault(item => string.Equals(item.Id, listId, StringComparison.OrdinalIgnoreCase));
			if (list == null)
			{
				throw new InvalidOperationException(StoreText("Choose a list.", "اختر قائمة."));
			}
			IEnumerable<ContactListMember> members = list.Rule != null ? ContactRules.Members(all, list.Rule, DateTime.UtcNow) : list.Members;
			people.AddRange(members.Select(member => new KeyValuePair<string, string>(member.Phone, member.Name)));
			break;
		}
		case "paste":
		{
			ContactParseResult parsed = ContactTextParser.Parse(audience.Value<string>("text") ?? "", null, ContactLists.MaxMembers, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			people.AddRange(parsed.Contacts.Select(contact => new KeyValuePair<string, string>(contact.Number, contact.Name)));
			break;
		}
#if !STORE_EDITION
		case "picker":
			// 1.0.36, full edition: the Send screen's audience picker or pasted numbers.
			people.AddRange(FullPickerPeople(audience));
			break;
#endif
		default:
			throw new InvalidOperationException(StoreText("Choose who gets the message.", "اختر من يستلم الرسالة."));
		}
		List<StoreRecipient> result = new List<StoreRecipient>();
		foreach (KeyValuePair<string, string> person in people)
		{
			string phone = StoreLogic.NormalizePhone(person.Key ?? "", PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			records.TryGetValue(phone, out ContactRecord record);
			ConsentEntry entry = phone.Length > 0 ? db.ConsentOf(phone) : null;
			result.Add(new StoreRecipient
			{
				Phone = phone.Length > 0 ? phone : person.Key ?? "",
				Name = string.IsNullOrWhiteSpace(person.Value) ? record?.Name ?? "" : person.Value,
				City = record?.City ?? "",
				OptIn = entry != null && entry.OptIn,
				OptOut = (entry != null && entry.OptOut) || (record != null && record.OptOut) || (phone.Length > 0 && blocked.Contains(phone))
#if !STORE_EDITION
					// 1.0.36, full edition: also the opt-out list as the QR engine reads it (any way a number is written, linked ids).
					|| FullExcluded(phone.Length > 0 ? phone : person.Key ?? "")
#endif
			});
		}
		return result;
	}

	private StorePlan StorePlanFor(JObject payload)
	{
		JObject audience = payload["audience"] as JObject ?? new JObject();
		bool onlyAgreed = (audience.Value<string>("source") ?? "optin") == "optin";
		bool confirm = !onlyAgreed && (payload.Value<bool?>("confirm") ?? false);
		return StoreLogic.Plan(StoreAudience(audience), confirm, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	private string StoreMessageFor(StoreSession session, SessionItem item)
	{
		string text = MessageVariables.Fill(session.Message ?? "", item.Name, "+" + item.Phone);
		return StoreLogic.WithOptOutLine(text, session.AddOptOutLine, session.OptOutLine);
	}

	private WebCommandResult StorePreview(JObject payload)
	{
		StorePlan plan = StorePlanFor(payload);
#if !STORE_EDITION
		// 1.0.36, full edition: people messaged recently by any way are not in the send (Skip numbers already sent).
		int recent = FullDropRecent(plan);
#endif
		JObject audience = payload["audience"] as JObject ?? new JObject();
		bool onlyAgreed = (audience.Value<string>("source") ?? "optin") == "optin";
		StoreSession sample = StoreSessionFromPayload(payload, StoreDb().File.Settings);
		StoreRecipient first = plan.Send.FirstOrDefault();
		string preview = first == null ? "" : StoreMessageFor(sample, new SessionItem { Phone = first.Phone, Name = first.Name, City = first.City });
		int used = StoreDb().UsedToday();
		int remaining = StoreLogic.Remaining(StoreUnlocked, used);
		// Without the confirmation, the people with no recorded agreement are not in the send; with it, they are.
		StorePlan everyone = onlyAgreed ? plan : StoreLogic.Plan(StoreAudience(audience), true, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
#if !STORE_EDITION
		if (!ReferenceEquals(everyone, plan))
		{
			FullDropRecent(everyone);
		}
#endif
		return new WebCommandResult
		{
			Data = new
			{
				send = plan.Send.Count,
				optedOut = plan.OptedOut,
				noConsent = plan.NoConsent,
				invalid = plan.Invalid,
				duplicates = plan.Duplicates,
#if !STORE_EDITION
				recent,
#endif
				withConfirmation = everyone.Send.Count,
				preview,
				firstName = first?.Name ?? "",
				firstPhone = first?.Phone ?? "",
				remaining = remaining == int.MaxValue ? -1 : remaining
			}
		};
	}

	private static StoreSession StoreSessionFromPayload(JObject payload, StoreSettings settings)
	{
		string mode = payload.Value<string>("mode") ?? settings.Mode;
		if (mode != "cloud")
		{
			mode = "assisted";
		}
		string cloudKind = payload.Value<string>("cloudKind") == "template" ? "template" : "text";
		return new StoreSession
		{
			Id = Guid.NewGuid().ToString("N"),
			Mode = mode,
			Title = (payload.Value<string>("title") ?? "").Trim(),
			Created = StoreNow(),
			Message = (payload.Value<string>("message") ?? "").Trim(),
			AddOptOutLine = payload.Value<bool?>("addOptOutLine") ?? settings.AddOptOutLine,
			OptOutLine = payload.Value<string>("optOutLine") ?? settings.OptOutLine,
			CloudKind = mode == "cloud" ? cloudKind : "text",
			TemplateName = (payload.Value<string>("templateName") ?? "").Trim(),
			TemplateLanguage = (payload.Value<string>("templateLanguage") ?? "ar").Trim(),
			TemplateParameters = payload.Value<string>("templateParameters") ?? ""
		};
	}

	// ----- a send --------------------------------------------------------------------------------------------------

	private object StoreSessionStart(JObject payload)
	{
		StoreData db = StoreDb();
		StoreFile file = db.File;
		if (file.Session != null && (file.Session.Status == "running" || file.Session.Status == "paused" || file.Session.Status == "limit"))
		{
			throw new InvalidOperationException(StoreText("Finish or stop the current send first.", "أنهِ الإرسال الحالي أو أوقفه أولًا."));
		}
#if !STORE_EDITION
		// 1.0.36, full edition: one send at a time across the three ways.
		FullThrowIfQrSending();
#endif
		StoreThrowIfSendLocked();
		StoreSession session = StoreSessionFromPayload(payload, file.Settings);
		if (session.Mode == "cloud" && !StoreCloudConfigured(file.Settings))
		{
			throw new InvalidOperationException(StoreText("Connect the WhatsApp Business Cloud API in Settings first, or use assisted send.", "اربط WhatsApp Business Cloud API من الإعدادات أولًا، أو استخدم الإرسال بمساعدتك."));
		}
		if (session.Mode == "cloud" && session.CloudKind == "template")
		{
			if (session.TemplateName.Length == 0)
			{
				throw new InvalidOperationException(StoreText("Enter the name of an approved template.", "أدخل اسم قالب معتمد."));
			}
		}
		else if (session.Message.Length == 0)
		{
			throw new InvalidOperationException(StoreText("Write the message first.", "اكتب الرسالة أولًا."));
		}
		if (session.Message.Length > StoreLogic.MaxMessageLength)
		{
			throw new InvalidOperationException(StoreText("The message is too long for WhatsApp (4096 characters at most).", "الرسالة أطول مما يقبله واتساب (4096 حرفًا كحد أقصى)."));
		}
		StorePlan plan = StorePlanFor(payload);
#if !STORE_EDITION
		int recent = FullDropRecent(plan);
#endif
		if (plan.Send.Count == 0)
		{
			string why = plan.NoConsent > 0
				? StoreText("Nobody in this audience is marked as agreed. Mark who agreed in Contacts, or confirm that they agreed to hear from you.", "لا يوجد في هذا الجمهور من سُجّلت موافقته. حدد من وافق في جهات الاتصال، أو أكّد أنهم وافقوا على تواصلك.")
				: StoreText("Nobody to send to (opted out, repeated or not a phone number).", "لا يوجد من يُرسل إليه (ألغى الاشتراك أو مكرر أو ليس رقم هاتف).");
			throw new InvalidOperationException(why);
		}
		if (plan.UsesConfirmation)
		{
			// The sender confirmed these people agreed: that statement is recorded as their consent source.
			db.SetOptIn(plan.Send.Where(person => !person.OptIn).Select(person => person.Phone), true, "confirmed-at-send");
			db.SaveConsent();
		}
		session.Items = plan.Send.Select(person => new SessionItem { Phone = person.Phone, Name = person.Name, City = person.City }).ToList();
		session.Index = 0;
		session.Status = "running";
		lock (db.Gate)
		{
			file.Session = session;
		}
		db.Save();
		if (session.Mode == "cloud")
		{
			StoreCloudRun();
		}
		return new
		{
			ok = true,
			session = StoreSessionForWeb(session),
#if STORE_EDITION
			skipped = new { optedOut = plan.OptedOut, noConsent = plan.NoConsent, invalid = plan.Invalid, duplicates = plan.Duplicates }
#else
			skipped = new { optedOut = plan.OptedOut, noConsent = plan.NoConsent, invalid = plan.Invalid, duplicates = plan.Duplicates, recent }
#endif
		};
	}

	private StoreSession StoreCurrentSession()
	{
		StoreSession session = StoreDb().File.Session;
		if (session == null)
		{
			throw new InvalidOperationException(StoreText("No send is open.", "لا يوجد إرسال مفتوح."));
		}
		return session;
	}

	/// <summary>Next person to send to (<see cref="StoreLogic.NextToSend"/>): a Cloud API item left "opened" (in flight
	/// when the app stopped) is never picked again.</summary>
	private static int StoreNextPending(StoreSession session, int from)
	{
		return StoreLogic.NextToSend(session.Items.Select(i => i.Status).ToList(), from, session.Mode == "cloud");
	}

	/// <summary>Cloud API items still "opened" with no request running become "not confirmed" (failed, never sent again).</summary>
	private static bool StoreRecoverInFlight(StoreSession session)
	{
		bool changed = false;
		foreach (SessionItem item in session.Items)
		{
			string recovered = StoreLogic.RecoverStatus(item.Status, session.Mode == "cloud");
			if (recovered != item.Status)
			{
				item.Status = recovered;
				item.Detail = StoreText("Not confirmed by Meta (the send stopped while it was going out). Not sent again.", "لم تؤكده Meta (توقف الإرسال أثناء خروجه). لن يُرسل مرة أخرى.");
				changed = true;
			}
		}
		return changed;
	}

	private void StoreFinish(StoreSession session, string status)
	{
		session.Status = status;
		session.Finished = StoreNow();
	}

	/// <summary>Assisted send: opens the current person's chat in WhatsApp with the message typed in. The user presses
	/// Send in WhatsApp; nothing is clicked or typed by the app.</summary>
	private WebCommandResult StoreSessionOpen(JObject payload)
	{
		StoreData db = StoreDb();
		StoreSession session = StoreCurrentSession();
		if (session.Mode != "assisted")
		{
			throw new InvalidOperationException(StoreNotInEdition());
		}
		int index = payload.Value<int?>("index") ?? session.Index;
		if (index < 0 || index >= session.Items.Count)
		{
			throw new InvalidOperationException(StoreText("Everyone in this send is done.", "تم الانتهاء من جميع من في هذا الإرسال."));
		}
		SessionItem item = session.Items[index];
		if (StoreSendLocked || (!item.Counted && StoreLogic.Remaining(StoreUnlocked, db.UsedToday()) <= 0))
		{
			throw new InvalidOperationException(StoreFreeLimitText());
		}
#if !STORE_EDITION
		// 1.0.36, full edition: asked to stop or messaged by another way since the send was planned: the chat is not
		// opened, the person is marked and the next one is offered.
		if (item.Status != "sent" && FullItemGate(item).Length > 0)
		{
			int after = StoreNextPending(session, index + 1);
			if (after < 0)
			{
				after = StoreNextPending(session, 0);
			}
			if (after < 0)
			{
				StoreFinish(session, "finished");
				session.Index = session.Items.Count;
			}
			else
			{
				session.Index = after;
			}
			db.Save();
			return new WebCommandResult { Data = new { ok = true, gated = item.Status, detail = item.Detail, session = StoreSessionForWeb(session) } };
		}
#endif
		bool inApp = (payload.Value<string>("openIn") ?? db.File.Settings.OpenIn) != "web";
		string url = StoreLogic.ClickToChatUrl(item.Phone, StoreMessageFor(session, item), inApp);
		try
		{
			using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }))
			{
			}
		}
		catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
		{
			Utils.LogError("Store.Open", ex);
			throw new InvalidOperationException(inApp
				? StoreText("WhatsApp did not open. Install WhatsApp for Windows, or choose \"WhatsApp in the browser\" in Settings.", "لم يُفتح واتساب. ثبّت واتساب لويندوز، أو اختر \"واتساب في المتصفح\" من الإعدادات.")
				: StoreText("The browser did not open.", "لم يُفتح المتصفح."));
		}
		if (!item.Counted)
		{
			item.Counted = db.TryUse(StoreUnlocked);
		}
		if (item.Status == "pending")
		{
			item.Status = "opened";
		}
		item.At = StoreNow();
		session.Index = index;
		db.Save();
		return new WebCommandResult { Data = new { ok = true, session = StoreSessionForWeb(session) } };
	}

	private WebCommandResult StoreSessionMark(JObject payload)
	{
		StoreData db = StoreDb();
		StoreSession session = StoreCurrentSession();
		if (session.Mode != "assisted")
		{
			throw new InvalidOperationException(StoreNotInEdition());
		}
		int index = payload.Value<int?>("index") ?? session.Index;
		string status = payload.Value<string>("status") ?? "";
		if (index < 0 || index >= session.Items.Count || (status != "sent" && status != "skipped" && status != "optout"))
		{
			throw new InvalidOperationException(StoreText("That person is not in this send.", "هذا الشخص ليس ضمن هذا الإرسال."));
		}
		SessionItem item = session.Items[index];
		item.Status = status;
		item.At = StoreNow();
		if (status == "optout")
		{
			StoreApplyOptOut(new List<string> { item.Phone }, true);
		}
#if !STORE_EDITION
		else if (status == "sent")
		{
			// 1.0.36, full edition: QR campaigns skip this person too (Safety Center cooldown).
			FullRecordOfficialSend(item.Phone, item.Name);
		}
#endif
		int next = StoreNextPending(session, index + 1);
		if (next < 0)
		{
			next = StoreNextPending(session, 0);
		}
		if (next < 0)
		{
			StoreFinish(session, "finished");
			session.Index = session.Items.Count;
		}
		else
		{
			session.Index = next;
		}
		db.Save();
		return new WebCommandResult { Data = new { ok = true, session = StoreSessionForWeb(session) } };
	}

	private WebCommandResult StoreSessionResume()
	{
		StoreSession session = StoreCurrentSession();
#if !STORE_EDITION
		FullThrowIfQrSending();
#endif
		StoreThrowIfSendLocked();
		if (session.Mode != "cloud")
		{
			session.Status = "running";
			StoreDb().Save();
			return new WebCommandResult { Data = new { ok = true, session = StoreSessionForWeb(session) } };
		}
		if (!StoreCloudConfigured(StoreDb().File.Settings))
		{
			throw new InvalidOperationException(StoreText("Connect the WhatsApp Business Cloud API in Settings first.", "اربط WhatsApp Business Cloud API من الإعدادات أولًا."));
		}
		session.Status = "running";
		session.Problem = "";
		StoreDb().Save();
		StoreCloudRun();
		return new WebCommandResult { Data = new { ok = true, session = StoreSessionForWeb(session) } };
	}

	private WebCommandResult StoreSessionStop()
	{
		StoreSession session = StoreCurrentSession();
		try
		{
			storeCloudCancel?.Cancel();
		}
		catch (Exception)
		{
		}
		if (session.Status != "finished")
		{
			StoreFinish(session, "stopped");
		}
		StoreArchive(session);
		return new WebCommandResult { Data = new { ok = true } };
	}

	private WebCommandResult StoreSessionClose()
	{
		StoreSession session = StoreDb().File.Session;
		if (session != null)
		{
			if (session.Status == "running" && session.Mode == "cloud" && storeCloudRunning)
			{
				throw new InvalidOperationException(StoreText("This send is still running. Stop it first.", "هذا الإرسال ما زال يعمل. أوقفه أولًا."));
			}
			if (session.Status != "finished" && session.Status != "stopped")
			{
				StoreFinish(session, "stopped");
			}
			StoreArchive(session);
		}
		return new WebCommandResult { Data = new { ok = true } };
	}

	private void StoreArchive(StoreSession session)
	{
		StoreData db = StoreDb();
		lock (db.Gate)
		{
			if (db.File.Session == session)
			{
				db.File.Session = null;
			}
			db.File.History.Add(session);
		}
		db.Save();
	}

	private static string StoreFreeLimitText()
	{
		return StoreText("Your free trial has ended. To keep using Yajes Plus, get an activation key from us. Contact us: " + StoreLogic.SupportSite + " or " + StoreLogic.SupportEmail + ". Then enter the key in Settings.",
			"انتهت التجربة المجانية. لمتابعة استخدام ياجس بلس احصل على مفتاح تفعيل منّا. تواصل معنا: " + StoreLogic.SupportSite + " أو " + StoreLogic.SupportEmail + ". ثم أدخل المفتاح من الإعدادات.");
	}

	/// <summary>Cloud API send in the background (one message at a time, official API). Stops on a fatal error, on the
	/// free daily limit and on Stop; never sends one person twice (each item is marked before the next one).</summary>
	private async void StoreCloudRun()
	{
		if (storeCloudRunning)
		{
			return;
		}
		StoreData db = StoreDb();
		StoreSession session = db.File.Session;
		if (session == null || session.Mode != "cloud")
		{
			return;
		}
		storeCloudRunning = true;
		CancellationTokenSource cancel = new CancellationTokenSource();
		storeCloudCancel = cancel;
		StoreSettings settings = db.File.Settings;
		string token = StoreData.Unprotect(settings.CloudTokenProtected);
		string phoneNumberId = settings.CloudPhoneNumberId;
		string version = settings.CloudApiVersion;
		bool arabic = Strings.IsRTL();
		List<string> parameters = StoreLogic.SplitParameters(session.TemplateParameters);
		try
		{
			if (token.Length == 0)
			{
				session.Status = "paused";
				session.Problem = StoreLogic.DescribeError(190, "", 401, arabic);
				return;
			}
			while (!cancel.IsCancellationRequested)
			{
				int index = StoreNextPending(session, 0);
				if (index < 0)
				{
					StoreFinish(session, "finished");
					break;
				}
				SessionItem item = session.Items[index];
				session.Index = index;
#if !STORE_EDITION
				// 1.0.36, full edition: checked again right before the request (a STOP reply read by the inbox, the block
				// list, or a send by another way since the send was planned). Marked and saved; never requested.
				if (FullItemGate(item).Length > 0)
				{
					db.Save();
					StorePost("session", StoreSessionForWeb(session));
					continue;
				}
#endif
				if (StoreSendLocked)
				{
					session.Status = "limit";
					session.Problem = StoreFreeLimitText();
					break;
				}
				if (!item.Counted)
				{
					if (!db.TryUse(StoreUnlocked))
					{
						session.Status = "limit";
						session.Problem = StoreFreeLimitText();
						break;
					}
					item.Counted = true;
				}
				JObject body = session.CloudKind == "template"
					? StoreLogic.CloudTemplatePayload(item.Phone, session.TemplateName, session.TemplateLanguage, parameters.Select(p => MessageVariables.Fill(p, item.Name, "+" + item.Phone)).ToList())
					: StoreLogic.CloudTextPayload(item.Phone, StoreMessageFor(session, item));
				// Marked and SAVED before the request (1.0.35; up to 1.0.34 it was saved only every 5 messages, so after a crash
				// or a kill the last few people sent came back as "pending" and Continue sent them again). If the app stops
				// while this request is out, the saved "opened" becomes "not confirmed" on the next start (StoreRecoverInFlight).
				item.Status = "opened";
				db.Save();
				CloudApiClient.Answer answer = await CloudApiClient.SendAsync(version, phoneNumberId, token, body, cancel.Token);
				CloudSendResult result = StoreLogic.ParseSendResponse(answer.Status, answer.Body, arabic);
				item.At = StoreNow();
				if (result.Ok)
				{
					item.Status = "sent";
					item.MessageId = result.MessageId;
					item.Detail = "";
#if !STORE_EDITION
					FullRecordOfficialSend(item.Phone, item.Name);
#endif
				}
				else
				{
					item.Status = "failed";
					item.Detail = result.Error;
					if (result.Fatal || answer.Status == 0)
					{
						session.Status = "paused";
						session.Problem = result.Error;
						break;
					}
				}
				StorePost("session", StoreSessionForWeb(session));
				await Task.Delay(300, cancel.Token);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.CloudRun", ex);
			session.Status = "paused";
			session.Problem = StoreText("The send stopped because of an error. Press Continue to try the rest.", "توقف الإرسال بسبب خطأ. اضغط متابعة لمحاولة البقية.");
		}
		finally
		{
			// An item still "opened" here was in flight when the send stopped: Meta may or may not have it.
#if !STORE_EDITION
			FullRecordInFlight(session);
#endif
			foreach (SessionItem item in session.Items.Where(i => i.Status == "opened"))
			{
				item.Status = "failed";
				item.Detail = StoreText("Not confirmed by Meta (the send stopped while it was going out). Not sent again.", "لم تؤكده Meta (توقف الإرسال أثناء خروجه). لن يُرسل مرة أخرى.");
			}
			storeCloudRunning = false;
			if (storeCloudCancel == cancel)
			{
				storeCloudCancel = null;
			}
			cancel.Dispose();
			try
			{
				db.Save();
			}
			catch (Exception ex)
			{
				Utils.LogError("Store.CloudRun.Save", ex);
			}
			StorePost("session", StoreSessionForWeb(session));
			// 1.0.35: a new Cloud API send started (or Continue pressed) while this loop was still finishing its last
			// request (Stop, then a new send at once) found the loop busy and was never run: start it now.
			StoreSession next = db.File.Session;
			if (next != null && !ReferenceEquals(next, session) && next.Mode == "cloud" && next.Status == "running")
			{
				StoreCloudRun();
			}
		}
	}

	private object StoreSessionForWeb(StoreSession session)
	{
		if (session == null)
		{
			return null;
		}
		int index = session.Index;
		SessionItem current = index >= 0 && index < session.Items.Count ? session.Items[index] : null;
		return new
		{
			id = session.Id,
			mode = session.Mode,
			title = session.Title,
			status = session.Status,
			problem = session.Problem,
			created = session.Created,
			finished = session.Finished,
			cloudKind = session.CloudKind,
			templateName = session.TemplateName,
			index,
			total = session.Items.Count,
			sent = session.Items.Count(i => i.Status == "sent"),
			skipped = session.Items.Count(i => i.Status == "skipped"),
			failed = session.Items.Count(i => i.Status == "failed"),
			optedOut = session.Items.Count(i => i.Status == "optout"),
			pending = session.Items.Count(i => i.Status == "pending" || i.Status == "opened"),
			current = current == null ? null : new
			{
				phone = current.Phone,
				name = current.Name,
				status = current.Status,
				message = session.Mode == "assisted" || session.CloudKind == "text" ? StoreMessageFor(session, current) : ""
			},
			items = session.Items.Take(2000).Select((item, i) => new { i, phone = item.Phone, name = item.Name, status = item.Status, detail = item.Detail, at = item.At }).ToList()
		};
	}

	private static object StoreSessionSummary(StoreSession session)
	{
		return new
		{
			id = session.Id,
			mode = session.Mode,
			title = session.Title,
			status = session.Status,
			created = session.Created,
			finished = session.Finished,
			total = session.Items.Count,
			sent = session.Items.Count(i => i.Status == "sent"),
			failed = session.Items.Count(i => i.Status == "failed"),
			skipped = session.Items.Count(i => i.Status == "skipped"),
			optedOut = session.Items.Count(i => i.Status == "optout")
		};
	}

	// ----- reminders (scheduled sends) -------------------------------------------------------------------------------

	private static object StoreReminderForWeb(StoreReminder reminder)
	{
		string local = "";
		if (DateTime.TryParse(reminder.At, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime utc))
		{
			local = utc.ToLocalTime().ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
		}
		return new
		{
			id = reminder.Id,
			title = reminder.Title,
			at = local,
			autoStart = reminder.AutoStart,
			status = reminder.Status,
			mode = reminder.Draft?.Value<string>("mode") ?? "assisted"
		};
	}

	private WebCommandResult StoreReminderSave(JObject payload)
	{
		string at = payload.Value<string>("at") ?? "";
		if (!DateTime.TryParseExact(at, new[] { "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime local))
		{
			throw new InvalidOperationException(StoreText("Choose a date and time.", "اختر التاريخ والوقت."));
		}
		if (local <= DateTime.Now.AddMinutes(1))
		{
			throw new InvalidOperationException(StoreText("Choose a time in the future.", "اختر وقتًا في المستقبل."));
		}
		JObject draft = payload["draft"] as JObject ?? new JObject();
		// The audience and consent are checked now as well, so a reminder never waits for a send that cannot start.
		StorePlan plan = StorePlanFor(draft);
		if (plan.Send.Count == 0)
		{
			throw new InvalidOperationException(StoreText("Nobody in this audience can get the message (no consent recorded, or opted out).", "لا يوجد في هذا الجمهور من يمكنه استلام الرسالة (لا موافقة مسجلة أو ألغى الاشتراك)."));
		}
		bool cloud = (draft.Value<string>("mode") ?? StoreDb().File.Settings.Mode) == "cloud";
		StoreReminder reminder = new StoreReminder
		{
			Id = Guid.NewGuid().ToString("N"),
			Title = (payload.Value<string>("title") ?? draft.Value<string>("title") ?? "").Trim(),
			At = local.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
			AutoStart = cloud && (payload.Value<bool?>("autoStart") ?? false),
			Status = "waiting",
			Draft = draft
		};
		StoreData db = StoreDb();
		lock (db.Gate)
		{
			db.File.Reminders.Add(reminder);
		}
		db.Save();
		return new WebCommandResult { Data = new { ok = true, reminder = StoreReminderForWeb(reminder) } };
	}

	private WebCommandResult StoreReminderDelete(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		StoreData db = StoreDb();
		lock (db.Gate)
		{
			db.File.Reminders.RemoveAll(r => r.Id == id);
		}
		db.Save();
		return new WebCommandResult { Data = new { ok = true } };
	}

	private WebCommandResult StoreReminderStart(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		StoreData db = StoreDb();
		StoreReminder reminder = db.File.Reminders.FirstOrDefault(r => r.Id == id);
		if (reminder == null)
		{
			throw new InvalidOperationException(StoreText("That reminder no longer exists.", "هذا التذكير لم يعد موجودًا."));
		}
		if (reminder.Status == "done")
		{
			throw new InvalidOperationException(StoreText("This reminder was already started.", "تم بدء هذا التذكير من قبل."));
		}
		// 1.0.35: marked done and saved BEFORE the send starts, so a second click or a crash right after the start can
		// never start the same reminder (everyone again) a second time; put back to "due" when the start is refused.
		string before = reminder.Status;
		reminder.Status = "done";
		db.Save();
		object started;
		try
		{
			started = StoreSessionStart(reminder.Draft ?? new JObject());
		}
		catch (Exception)
		{
			reminder.Status = before;
			db.Save();
			throw;
		}
		return new WebCommandResult { Data = started };
	}

	private void StoreReminderTick()
	{
		try
		{
			StoreData db = StoreDb();
			DateTime now = DateTime.UtcNow;
			bool changed = false;
			foreach (StoreReminder reminder in db.File.Reminders.Where(r => r.Status == "waiting").ToList())
			{
				if (!DateTime.TryParse(reminder.At, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime at) || at > now)
				{
					continue;
				}
				changed = true;
				StoreSession current = db.File.Session;
				bool busy = current != null && (current.Status == "running" || current.Status == "paused" || current.Status == "limit");
				if (reminder.AutoStart && !busy)
				{
					try
					{
						// Done and saved before the start (see StoreReminderStart).
						reminder.Status = "done";
						db.Save();
						StoreSessionStart(reminder.Draft ?? new JObject());
						StorePost("reminder-started", StoreReminderForWeb(reminder));
						continue;
					}
					catch (Exception ex)
					{
						Utils.LogError("Store.Reminder", ex);
					}
				}
				reminder.Status = "due";
				StorePost("reminder-due", StoreReminderForWeb(reminder));
			}
			if (changed)
			{
				db.Save();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.ReminderTick", ex);
		}
	}

	// ----- activation, links ------------------------------------------------------------------------------------

	/// <summary>3-day full trial, then sending is locked until an activation key from the developer is entered (nothing free after the trial).</summary>
	private void StoreShowActivation()
	{
		try
		{
			using (ActivateOnline activation = new ActivateOnline())
			{
				activation.ShowDialog(this);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Store.Activation", ex);
		}
		StorePost("refresh");
	}

	/// <summary>Opens a link from the Store page in the default browser (or the mail app for the support address):
	/// the rules are <see cref="StoreLogic.ExternalLink"/> (https on our own and Meta's / Microsoft's help hosts only).</summary>
	private WebCommandResult StoreOpenLink(JObject payload)
	{
		string target = StoreLogic.ExternalLink(payload.Value<string>("url"));
		if (target.Length == 0)
		{
			throw new InvalidOperationException(StoreText("That link cannot be opened.", "لا يمكن فتح هذا الرابط."));
		}
		try
		{
			Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
		}
		catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
		{
			Utils.LogError("Store.OpenLink", ex);
			throw new InvalidOperationException(StoreText("The link did not open. Visit " + StoreLogic.SupportSite + " in your browser.", "لم يُفتح الرابط. افتح " + StoreLogic.SupportSite + " في متصفحك."));
		}
		return new WebCommandResult { Data = new { ok = true } };
	}
}
