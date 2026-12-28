using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;

namespace YajesPlus.StoreApp;

/// <summary>One person a Store edition send goes to, with what the app knows about their consent.</summary>
public sealed class StoreRecipient
{
	/// <summary>International digits without a plus (966501234567).</summary>
	public string Phone { get; set; } = "";

	public string Name { get; set; } = "";

	public string City { get; set; } = "";

	/// <summary>Marked as "agreed to hear from me" (consent book).</summary>
	public bool OptIn { get; set; }

	/// <summary>On the opt-out list (consent book, block list or the contacts store).</summary>
	public bool OptOut { get; set; }
}

/// <summary>Who a send really goes to after the consent and opt-out rules.</summary>
public sealed class StorePlan
{
	public List<StoreRecipient> Send { get; } = new List<StoreRecipient>();

	public int OptedOut { get; set; }

	public int NoConsent { get; set; }

	public int Invalid { get; set; }

	public int Duplicates { get; set; }

	/// <summary>True when people without a recorded opt-in are in the send because the sender confirmed they agreed.</summary>
	public bool UsesConfirmation { get; set; }
}

/// <summary>What the Cloud API answered for one message.</summary>
public sealed class CloudSendResult
{
	public bool Ok { get; set; }

	public string MessageId { get; set; } = "";

	public int ErrorCode { get; set; }

	public string Error { get; set; } = "";

	/// <summary>True when sending more is pointless (bad token, account blocked, rate limit): the run stops.</summary>
	public bool Fatal { get; set; }
}

/// <summary>
/// Store edition rules without any UI, storage or network, so they are unit tested (tools/tests/store-edition):
/// consent and opt-out filtering, the opt-out line, click-to-chat links, the send counter (locked after the trial), Cloud API requests
/// and answers.
/// </summary>
public static class StoreLogic
{
	/// <summary>Messages a day without an activation key once the free 3-day trial has ended: none. Owner's decision
	/// (27 Dec 2026): nothing free after the trial; after the trial sending is locked until an activation key is entered (contacts,
	/// templates, history and backup stay available). During the trial there is no daily cap (TrialLogic.StoreNoDailyCap).</summary>
	public const int FreeDailyMessages = 0;

	/// <summary>Longest text WhatsApp accepts in one message.</summary>
	public const int MaxMessageLength = 4096;

	/// <summary>Meta Graph API version the Cloud API calls use. v21.0 (the default up to 1.0.34) is retired by Meta on
	/// 21 Jan 2027; v27.0 is the newest stable version (introduced 4 Nov 2026, developers.facebook.com/docs/graph-api/changelog,
	/// checked 28 Dec 2026). A saved version older than this one is moved up to it (<see cref="EffectiveApiVersion"/>).</summary>
	public const string DefaultApiVersion = "v27.0";

	public const string OptOutLineArabic = "لإيقاف هذه الرسائل أرسل: إيقاف";

	public const string OptOutLineEnglish = "Reply STOP to stop these messages.";

	/// <summary>The "Website & support" entry of the Store page (Home, Help, Settings › About) opens this page.</summary>
	public const string SupportSite = "https://plus.yaajes.com/";

	/// <summary>Support address for the "Contact us" entry (same as AppLinks.SupportEmail).</summary>
	public const string SupportEmail = "help@yaajes.com";

	/// <summary>Hosts the Store page may open in the default browser (store.open-link).</summary>
	public static readonly string[] ExternalLinkHosts =
	{
		"yaajes.com", "plus.yaajes.com", "developers.facebook.com", "business.facebook.com", "www.facebook.com", "www.whatsapp.com",
		"faq.whatsapp.com", "business.whatsapp.com", "apps.microsoft.com"
	};

	/// <summary>
	/// The address to hand to the shell for a link the Store page asks to open, or "" when it must not be opened:
	/// https pages on <see cref="ExternalLinkHosts"/> only, and a mail link only to exactly <see cref="SupportEmail"/>
	/// (no other recipient, no cc / bcc).
	/// </summary>
	public static string ExternalLink(string url)
	{
		url = (url ?? "").Trim();
		if (url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
		{
			string rest = url.Substring(7);
			int query = rest.IndexOf('?');
			string to = Uri.UnescapeDataString(query >= 0 ? rest.Substring(0, query) : rest).Trim();
			string parameters = query >= 0 ? rest.Substring(query + 1) : "";
			bool extraRecipient = parameters.Split('&').Any(part => part.StartsWith("to=", StringComparison.OrdinalIgnoreCase) || part.StartsWith("cc=", StringComparison.OrdinalIgnoreCase) || part.StartsWith("bcc=", StringComparison.OrdinalIgnoreCase));
			return string.Equals(to, SupportEmail, StringComparison.OrdinalIgnoreCase) && !extraRecipient ? "mailto:" + SupportEmail + (parameters.Length > 0 ? "?" + parameters : "") : "";
		}
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0 || !uri.IsDefaultPort
			|| !ExternalLinkHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
		{
			return "";
		}
		return uri.AbsoluteUri;
	}

	/// <summary>Words a customer may answer with to stop messages (marked by hand in assisted send).</summary>
	public static readonly string[] StopWords = { "stop", "unsubscribe", "إيقاف", "ايقاف", "الغاء", "إلغاء", "توقف" };

	// ----- the send counter (0 free after the trial) -------------------------------------------------------------------------------

	/// <summary>The local day the allowance counts in, yyyy-MM-dd.</summary>
	public static string DayKey(DateTime local)
	{
		return local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
	}

	/// <summary>Messages used on <paramref name="today"/>: a count saved on another day is 0.</summary>
	public static int UsedToday(string savedDay, int savedCount, string today)
	{
		return string.Equals(savedDay, today, StringComparison.Ordinal) ? Math.Max(0, savedCount) : 0;
	}

	/// <summary>How many more messages may go out today: int.MaxValue with a key or during the trial (unlocked), else 0.</summary>
	public static int Remaining(bool unlocked, int usedToday)
	{
		return unlocked ? int.MaxValue : Math.Max(0, FreeDailyMessages - Math.Max(0, usedToday));
	}

	// ----- numbers -------------------------------------------------------------------------------------------------

	/// <summary>
	/// International digits for a number the Store edition sends to, read the same way as the 1.0.27 contacts code
	/// (WaJid): "9665...@c.us" / "9665...:3@s.whatsapp.net" give the number, while a WhatsApp linked id ("1363...@lid",
	/// "lid:1363...", or 14-15 digits no numbering plan uses), a group, a broadcast list or a channel give "" because
	/// they are not phone numbers and a click-to-chat link or a Cloud API send to them would reach nobody.
	/// </summary>
	public static string NormalizePhone(string raw, string countryCode = PhoneNormalizer.DefaultCountryCode, bool autoPrefix = true)
	{
		string text = (raw ?? "").Trim();
		switch (WaJid.Kind(text))
		{
		case WaJidKind.Empty:
		case WaJidKind.Lid:
		case WaJidKind.Group:
		case WaJidKind.Broadcast:
		case WaJidKind.Status:
		case WaJidKind.Newsletter:
			return "";
		}
		if (text.IndexOf('@') >= 0)
		{
			// WaJid.Kind already told a phone id from a linked id; the device suffix (":12") is not part of the number.
			string phone = WaJid.Phone(text);
			return phone.Length == 0 || WaJid.LooksLikeLidDigits(phone) ? "" : PhoneNormalizer.Normalize(phone, countryCode, false);
		}
		if (WaJid.LooksLikeLidDigits(text))
		{
			return "";
		}
		return PhoneNormalizer.Normalize(text, countryCode, autoPrefix);
	}

	// ----- consent ------------------------------------------------------------------------------------------------

	/// <summary>
	/// The people a send goes to: invalid numbers and repeats dropped, everyone on the opt-out list dropped (always),
	/// and people without a recorded opt-in dropped unless the sender confirmed that everyone agreed.
	/// </summary>
	public static StorePlan Plan(IEnumerable<StoreRecipient> people, bool confirmedAgreed, string countryCode = PhoneNormalizer.DefaultCountryCode, bool autoPrefix = true)
	{
		StorePlan plan = new StorePlan();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (StoreRecipient person in people ?? Enumerable.Empty<StoreRecipient>())
		{
			if (person == null)
			{
				continue;
			}
			string phone = NormalizePhone(person.Phone ?? "", countryCode, autoPrefix);
			if (phone.Length == 0)
			{
				plan.Invalid++;
				continue;
			}
			if (!seen.Add(phone))
			{
				plan.Duplicates++;
				continue;
			}
			if (person.OptOut)
			{
				plan.OptedOut++;
				continue;
			}
			if (!person.OptIn)
			{
				if (!confirmedAgreed)
				{
					plan.NoConsent++;
					continue;
				}
				plan.UsesConfirmation = true;
			}
			plan.Send.Add(new StoreRecipient { Phone = phone, Name = person.Name ?? "", City = person.City ?? "", OptIn = person.OptIn, OptOut = false });
		}
		return plan;
	}

	/// <summary>True when a reply is a request to stop (STOP, إيقاف ...), compared without case and spaces.</summary>
	public static bool IsStopWord(string text)
	{
		string value = (text ?? "").Trim().Trim('.', '!', '؟', '?').Trim().ToLowerInvariant();
		return value.Length > 0 && StopWords.Any(word => string.Equals(word, value, StringComparison.Ordinal));
	}

	// ----- the message ------------------------------------------------------------------------------------------

	/// <summary>The opt-out line in the message's language: Arabic when the message has Arabic letters.</summary>
	public static string DefaultOptOutLine(string message)
	{
		return HasArabic(message) ? OptOutLineArabic : OptOutLineEnglish;
	}

	/// <summary>The message with its opt-out line on its own last line (not added twice).</summary>
	public static string WithOptOutLine(string message, bool add, string customLine = null)
	{
		string text = (message ?? "").TrimEnd();
		if (!add)
		{
			return text;
		}
		string line = string.IsNullOrWhiteSpace(customLine) ? DefaultOptOutLine(text) : customLine.Trim();
		if (text.IndexOf(line, StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return text;
		}
		return text.Length == 0 ? line : text + "\n\n" + line;
	}

	public static bool HasArabic(string text)
	{
		foreach (char c in text ?? "")
		{
			if (c >= '\u0600' && c <= '\u06FF')
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Click-to-chat link for assisted send: the WhatsApp app (whatsapp://send) or wa.me in the browser. Both are
	/// WhatsApp's own public links; they open a chat with the text typed in, and the user presses Send.
	/// </summary>
	public static string ClickToChatUrl(string phone, string text, bool inApp)
	{
		string digits = DigitsOnly(phone);
		if (digits.Length == 0)
		{
			throw new ArgumentException("No phone number.");
		}
		string encoded = EscapeText(text ?? "");
		return inApp
			? "whatsapp://send?phone=" + digits + (encoded.Length > 0 ? "&text=" + encoded : "")
			: "https://wa.me/" + digits + (encoded.Length > 0 ? "?text=" + encoded : "");
	}

	private static string EscapeText(string text)
	{
		StringBuilder builder = new StringBuilder();
		// Uri.EscapeDataString has a length limit on .NET Framework; escape in pieces (never splitting a surrogate pair).
		int index = 0;
		while (index < text.Length)
		{
			int length = Math.Min(8000, text.Length - index);
			if (length < text.Length - index && char.IsHighSurrogate(text[index + length - 1]))
			{
				length--;
			}
			builder.Append(Uri.EscapeDataString(text.Substring(index, length)));
			index += length;
		}
		return builder.ToString();
	}

	public static string DigitsOnly(string value)
	{
		StringBuilder builder = new StringBuilder();
		foreach (char c in value ?? "")
		{
			if (c >= '0' && c <= '9')
			{
				builder.Append(c);
			}
		}
		return builder.ToString();
	}

	/// <summary>"+966 50 123 4567"-like masking for logs: only the last 4 digits are kept.</summary>
	public static string Mask(string phone)
	{
		string digits = DigitsOnly(phone);
		return digits.Length <= 4 ? digits : new string('•', Math.Min(6, digits.Length - 4)) + digits.Substring(digits.Length - 4);
	}

	// ----- WhatsApp Business Cloud API (Meta Graph API) --------------------------------------------------------------

	public static string GraphBase(string apiVersion)
	{
		return "https://graph.facebook.com/" + EffectiveApiVersion(apiVersion) + "/";
	}

	/// <summary>The Graph API version a call really uses: the saved one when it is valid and not older than
	/// <see cref="DefaultApiVersion"/>, else the default. Copies set up before 1.0.35 saved "v21.0" (the old default), which
	/// Meta switches off on 21 Jan 2027; without this they would stop sending that day.</summary>
	public static string EffectiveApiVersion(string apiVersion)
	{
		string version = (apiVersion ?? "").Trim();
		if (!TryApiVersion(version, out int major, out int minor) || !TryApiVersion(DefaultApiVersion, out int defMajor, out int defMinor))
		{
			return DefaultApiVersion;
		}
		if (major < defMajor || (major == defMajor && minor < defMinor))
		{
			return DefaultApiVersion;
		}
		return version;
	}

	private static bool TryApiVersion(string version, out int major, out int minor)
	{
		major = 0;
		minor = 0;
		System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(version ?? "", @"^v(\d{1,3})\.(\d{1,2})$");
		return match.Success && int.TryParse(match.Groups[1].Value, out major) && int.TryParse(match.Groups[2].Value, out minor);
	}

	// ----- Cloud API send state: never send one person twice --------------------------------------------------------

	/// <summary>Status of a Cloud API item whose request was sent but never answered (the app stopped, crashed or was
	/// killed while it was going out). Meta may have delivered it, so it is never sent again.</summary>
	public const string UnconfirmedStatus = "failed";

	/// <summary>Index of the next person to send to, or -1. Assisted send: "pending" and "opened" (a chat opened in WhatsApp
	/// but not marked yet is opened again; the user presses Send there). Cloud API: only "pending"; an "opened" item was in
	/// flight when the app stopped and is never picked again.</summary>
	public static int NextToSend(IReadOnlyList<string> statuses, int from, bool cloud)
	{
		if (statuses == null)
		{
			return -1;
		}
		for (int i = Math.Max(0, from); i < statuses.Count; i++)
		{
			string status = statuses[i];
			if (status == "pending" || (!cloud && status == "opened"))
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>The status a Cloud API item gets when a send is loaded back after the app stopped: "opened" (in flight)
	/// becomes <see cref="UnconfirmedStatus"/>; every other status stays. Assisted items are not changed.</summary>
	public static string RecoverStatus(string status, bool cloud)
	{
		return cloud && status == "opened" ? UnconfirmedStatus : status;
	}

	/// <summary>Phone number id / WhatsApp Business account id: digits only (Meta shows them as long numbers).</summary>
	public static bool IsMetaId(string value)
	{
		string id = (value ?? "").Trim();
		return id.Length >= 5 && id.Length <= 32 && id.All(c => c >= '0' && c <= '9');
	}

	/// <summary>A free-form text message (delivered only inside the customer's 24-hour service window).</summary>
	public static JObject CloudTextPayload(string phone, string text)
	{
		return new JObject
		{
			["messaging_product"] = "whatsapp",
			["recipient_type"] = "individual",
			["to"] = DigitsOnly(phone),
			["type"] = "text",
			["text"] = new JObject { ["preview_url"] = true, ["body"] = text ?? "" }
		};
	}

	/// <summary>An approved template message with its body variables ({{1}}, {{2}} ...) in order.</summary>
	public static JObject CloudTemplatePayload(string phone, string templateName, string languageCode, IList<string> bodyParameters)
	{
		JObject template = new JObject
		{
			["name"] = (templateName ?? "").Trim(),
			["language"] = new JObject { ["code"] = string.IsNullOrWhiteSpace(languageCode) ? "ar" : languageCode.Trim() }
		};
		List<string> values = (bodyParameters ?? new List<string>()).ToList();
		if (values.Count > 0)
		{
			JArray parameters = new JArray();
			foreach (string value in values)
			{
				// Meta refuses an empty parameter; a missing name becomes a dash rather than failing the message.
				string text = string.IsNullOrWhiteSpace(value) ? "-" : value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
				parameters.Add(new JObject { ["type"] = "text", ["text"] = text });
			}
			template["components"] = new JArray { new JObject { ["type"] = "body", ["parameters"] = parameters } };
		}
		return new JObject
		{
			["messaging_product"] = "whatsapp",
			["recipient_type"] = "individual",
			["to"] = DigitsOnly(phone),
			["type"] = "template",
			["template"] = template
		};
	}

	/// <summary>Template body variables written as one line: "[NAME], [CITY]" or one per line.</summary>
	public static List<string> SplitParameters(string text)
	{
		return (text ?? "").Split(new[] { '\n', '\r', '|', '،', ',' }, StringSplitOptions.RemoveEmptyEntries)
			.Select(part => part.Trim()).Where(part => part.Length > 0).Take(20).ToList();
	}

	/// <summary>Reads a Graph API answer to POST /{phone-number-id}/messages.</summary>
	public static CloudSendResult ParseSendResponse(int httpStatus, string body, bool arabic)
	{
		JObject json = null;
		try
		{
			json = string.IsNullOrWhiteSpace(body) ? null : JObject.Parse(body);
		}
		catch (Exception)
		{
		}
		string id = json?["messages"]?[0]?["id"]?.ToString() ?? "";
		if (httpStatus >= 200 && httpStatus < 300 && id.Length > 0)
		{
			return new CloudSendResult { Ok = true, MessageId = id };
		}
		int code = 0;
		string message = "";
		JToken error = json?["error"];
		if (error != null)
		{
			int.TryParse(error["code"]?.ToString() ?? "", NumberStyles.Integer, CultureInfo.InvariantCulture, out code);
			message = error["error_user_msg"]?.ToString() ?? error["message"]?.ToString() ?? "";
		}
		if (code == 0 && (httpStatus == 401 || httpStatus == 403))
		{
			code = 190;
		}
		return new CloudSendResult { Ok = false, ErrorCode = code, Error = DescribeError(code, message, httpStatus, arabic), Fatal = IsFatal(code, httpStatus) };
	}

	/// <summary>Errors after which every next message would fail the same way.</summary>
	public static bool IsFatal(int code, int httpStatus)
	{
		return code == 190 || code == 10 || code == 200 || code == 3 || code == 4 || code == 80007 || code == 130429 || code == 131031
			|| code == 133010 || code == 368 || httpStatus == 401;
	}

	/// <summary>One plain sentence for a Cloud API error code (the common ones), with Meta's own text otherwise.</summary>
	public static string DescribeError(int code, string metaMessage, int httpStatus, bool arabic)
	{
		string en;
		string ar;
		switch (code)
		{
		case 190:
			en = "Meta did not accept the access token (expired or wrong). Paste a new permanent token in Settings.";
			ar = "لم تقبل Meta رمز الوصول (منتهي أو غير صحيح). الصق رمزًا دائمًا جديدًا في الإعدادات.";
			break;
		case 10:
		case 200:
		case 3:
			en = "The token has no permission to send for this number. Give it whatsapp_business_messaging.";
			ar = "رمز الوصول لا يملك صلاحية الإرسال لهذا الرقم. امنحه صلاحية whatsapp_business_messaging.";
			break;
		case 4:
		case 80007:
		case 130429:
			en = "Meta's sending limit was reached. Wait a while and continue.";
			ar = "وصلت إلى حد الإرسال لدى Meta. انتظر قليلًا ثم تابع.";
			break;
		case 131056:
			en = "Too many messages to this person in a short time. Try them later.";
			ar = "رسائل كثيرة لهذا الشخص في وقت قصير. حاول لاحقًا.";
			break;
		case 131047:
			en = "More than 24 hours since this person last wrote to you: use an approved template.";
			ar = "مر أكثر من 24 ساعة منذ آخر رسالة من هذا الشخص: استخدم قالبًا معتمدًا.";
			break;
		case 131030:
			en = "This number is not in your test recipients list in Meta (test numbers can only message listed people).";
			ar = "هذا الرقم ليس في قائمة المستلمين التجريبيين لديك في Meta (الرقم التجريبي يراسل المدرجين فقط).";
			break;
		case 131026:
			en = "Not delivered: the number may not be on WhatsApp or has an old app version.";
			ar = "لم تُسلّم: ربما الرقم ليس على واتساب أو التطبيق لديه قديم.";
			break;
		case 132000:
		case 132001:
		case 132005:
		case 132007:
		case 132012:
			en = "The template name, language or its variables do not match an approved template.";
			ar = "اسم القالب أو لغته أو متغيراته لا تطابق قالبًا معتمدًا.";
			break;
		case 131031:
		case 368:
			en = "Meta has restricted this WhatsApp Business account. Check WhatsApp Manager.";
			ar = "قيّدت Meta حساب واتساب للأعمال هذا. راجع WhatsApp Manager.";
			break;
		case 133010:
			en = "This phone number is not registered with the Cloud API yet.";
			ar = "رقم الهاتف هذا غير مسجل في Cloud API بعد.";
			break;
		case 100:
			en = "Meta refused the request (a wrong id or a wrong value).";
			ar = "رفضت Meta الطلب (معرّف أو قيمة غير صحيحة).";
			break;
		default:
			if (httpStatus == 0)
			{
				en = "No internet connection to Meta. Check the connection and continue.";
				ar = "لا يوجد اتصال بالإنترنت مع Meta. تحقق من الاتصال ثم تابع.";
			}
			else
			{
				en = "Meta did not send it.";
				ar = "لم ترسلها Meta.";
			}
			break;
		}
		string detail = (metaMessage ?? "").Trim();
		if (detail.Length > 160)
		{
			detail = detail.Substring(0, 160) + "…";
		}
		string text = arabic ? ar : en;
		return detail.Length > 0 && code != 190 ? text + " (" + (code > 0 ? code.ToString(CultureInfo.InvariantCulture) + ": " : "") + detail + ")" : text;
	}
}
