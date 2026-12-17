using System;
using Newtonsoft.Json.Linq;

namespace YajesPlus.Google;

public enum GoogleErrorKind
{
	Unknown,
	NotConnected,
	Cancelled,
	StillInReview,
	Reconnect,
	MissingPermission,
	ServiceOff,
	Busy,
	Offline,
	NotFound
}

/// <summary>A Google failure that already carries a plain message for the user.</summary>
public sealed class GoogleException : InvalidOperationException
{
	public GoogleException(GoogleErrorKind kind, bool arabic, string detail = "")
		: base(GoogleErrors.Message(kind, arabic))
	{
		Kind = kind;
		Detail = detail ?? "";
	}

	public GoogleErrorKind Kind { get; }

	public string Detail { get; }
}

public static class GoogleErrors
{
	public static string Message(GoogleErrorKind kind, bool arabic)
	{
		switch (kind)
		{
		case GoogleErrorKind.NotConnected:
			return arabic ? "اربط حساب قوقل أولًا من الإعدادات ‹ الربط." : "Connect Google first in Settings › Integrations.";
		case GoogleErrorKind.Cancelled:
			return arabic ? "تم إلغاء الربط." : "Connection cancelled.";
		case GoogleErrorKind.StillInReview:
			return arabic
				? "قوقل ما زالت تراجع ياجس بلس، وبيفتح الربط للجميع قريبًا. إذا ضغطت «إلغاء» في صفحة قوقل، تقدر تحاول مرة ثانية متى ما بغيت."
				: "Google is still reviewing Yajes Plus; connection will open for everyone soon. If you pressed Cancel on Google's page, you can try again any time.";
		case GoogleErrorKind.Reconnect:
			return arabic ? "انتهى ربط قوقل. اضغط «إعادة ربط قوقل» من الإعدادات ‹ الربط." : "Your Google connection has expired. Press Reconnect Google in Settings › Integrations.";
		case GoogleErrorKind.MissingPermission:
			return arabic ? "قوقل ما أعطت الإذن لهذي الميزة. أعد ربط قوقل وفعّل كل الخيارات في صفحة الموافقة." : "Google didn't give permission for this. Reconnect Google and tick every box on the consent page.";
		case GoogleErrorKind.ServiceOff:
			return arabic ? "هذي الخدمة من قوقل غير مفعّلة لياجس بلس حاليًا. جرّب لاحقًا." : "This Google service isn't switched on for Yajes Plus right now. Please try later.";
		case GoogleErrorKind.Busy:
			return arabic ? "قوقل مشغولة الحين. انتظر دقيقة وحاول مرة ثانية." : "Google is busy right now. Wait a minute and try again.";
		case GoogleErrorKind.Offline:
			return arabic ? "ما قدرنا نوصل لقوقل. تأكد من اتصال الإنترنت." : "Can't reach Google. Check your internet connection.";
		case GoogleErrorKind.NotFound:
			return arabic ? "ما لقينا هذا العنصر في قوقل. ربما انحذف." : "Google couldn't find that item. It may have been deleted.";
		default:
			return arabic ? "قوقل ما قدرت تكمل الطلب. حاول بعد شوي." : "Google couldn't finish this. Please try again in a moment.";
		}
	}

	/// <summary>Errors returned to the loopback redirect or by the token endpoint.</summary>
	public static GoogleErrorKind FromOAuth(string error, string description)
	{
		string code = (error ?? "").Trim().ToLowerInvariant();
		string text = (description ?? "").ToLowerInvariant();
		switch (code)
		{
		case "access_denied":
		case "org_internal":
		case "admin_policy_enforced":
		case "unauthorized_client":
		case "disallowed_useragent":
			return GoogleErrorKind.StillInReview;
		case "invalid_grant":
			return GoogleErrorKind.Reconnect;
		case "invalid_scope":
			return GoogleErrorKind.MissingPermission;
		case "temporarily_unavailable":
		case "slow_down":
			return GoogleErrorKind.Busy;
		}
		if (text.Contains("verif") || text.Contains("blocked") || text.Contains("test user") || text.Contains("testing"))
		{
			return GoogleErrorKind.StillInReview;
		}
		return GoogleErrorKind.Unknown;
	}

	/// <summary>Errors from People, Calendar and Sheets ({"error":{"code","status","errors":[{"reason"}],"details":[{"reason"}]}}).</summary>
	public static GoogleErrorKind FromApi(int status, string body)
	{
		string reason = "";
		string state = "";
		string oauth = "";
		string message = "";
		try
		{
			JObject json = string.IsNullOrWhiteSpace(body) ? null : JObject.Parse(body);
			JToken error = json?["error"];
			if (error is JValue)
			{
				oauth = error.ToString();
			}
			else if (error is JObject obj)
			{
				state = obj.Value<string>("status") ?? "";
				message = obj.Value<string>("message") ?? "";
				reason = (obj["errors"] as JArray)?.First?.Value<string>("reason") ?? "";
				foreach (JToken detail in (obj["details"] as JArray) ?? new JArray())
				{
					string r = detail.Value<string>("reason");
					if (!string.IsNullOrEmpty(r))
					{
						reason = reason.Length == 0 ? r : reason + " " + r;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		string all = (reason + " " + state + " " + oauth + " " + message).ToLowerInvariant();
		if (oauth.Length > 0)
		{
			GoogleErrorKind kind = FromOAuth(oauth, message);
			if (kind != GoogleErrorKind.Unknown)
			{
				return kind;
			}
		}
		if (status == 401 || all.Contains("invalid_grant") || all.Contains("unauthenticated"))
		{
			return GoogleErrorKind.Reconnect;
		}
		if (all.Contains("service_disabled") || all.Contains("accessnotconfigured") || all.Contains("has not been used") || all.Contains("is disabled"))
		{
			return GoogleErrorKind.ServiceOff;
		}
		if (status == 429 || all.Contains("ratelimit") || all.Contains("rate_limit") || all.Contains("resource_exhausted") || all.Contains("quota"))
		{
			return GoogleErrorKind.Busy;
		}
		if (all.Contains("insufficient") || all.Contains("scope") || (status == 403 && all.Contains("permission")))
		{
			return GoogleErrorKind.MissingPermission;
		}
		if (status == 404 || status == 410)
		{
			return GoogleErrorKind.NotFound;
		}
		if (status >= 500)
		{
			return GoogleErrorKind.Busy;
		}
		return GoogleErrorKind.Unknown;
	}
}
