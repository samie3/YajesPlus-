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
	NotFound,
	NotConfigured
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
	/// <summary>1.0.24 (P1): the code the Web UI gets with the error, so a page can show what fixes it (connect,
	/// reconnect, grant the permission, install a build that has Google) instead of a toast. "" = nothing to fix there.</summary>
	public static string Code(GoogleErrorKind kind)
	{
		switch (kind)
		{
		case GoogleErrorKind.NotConnected:
			return "google.not-connected";
		case GoogleErrorKind.Reconnect:
			return "google.reconnect";
		case GoogleErrorKind.MissingPermission:
			return "google.permission";
		case GoogleErrorKind.ServiceOff:
			return "google.service-off";
		case GoogleErrorKind.NotConfigured:
			return "google.not-configured";
		default:
			return "";
		}
	}

	public static string Message(GoogleErrorKind kind, bool arabic)
	{
		switch (kind)
		{
		case GoogleErrorKind.NotConnected:
			return arabic ? "اربط حساب Google أولًا من الإعدادات ‹ الربط." : "Connect Google first in Settings › Integrations.";
		case GoogleErrorKind.Cancelled:
			return arabic ? "تم إلغاء الربط." : "Connection cancelled.";
		case GoogleErrorKind.StillInReview:
			return arabic
				? "ما زالت Google تراجع ياجس بلس، وسيُتاح الربط للجميع قريبًا. إذا ضغطت «إلغاء» في صفحة Google، يمكنك المحاولة مرة أخرى في أي وقت."
				: "Google is still reviewing Yajes Plus; connection will open for everyone soon. If you pressed Cancel on Google's page, you can try again any time.";
		case GoogleErrorKind.Reconnect:
			return arabic ? "انتهى ربط Google. اضغط «إعادة ربط Google» من الإعدادات ‹ الربط." : "Your Google connection has expired. Press Reconnect Google in Settings › Integrations.";
		case GoogleErrorKind.MissingPermission:
			return arabic ? "لم تمنح Google الإذن لهذه الميزة. حاول مرة أخرى وفعّل خيارها في صفحة Google." : "Google didn't give permission for this. Try again and tick its box on Google's page.";
		case GoogleErrorKind.ServiceOff:
			return arabic ? "هذه الخدمة من Google غير مفعّلة لياجس بلس حاليًا. حاول لاحقًا." : "This Google service isn't switched on for Yajes Plus right now. Please try later.";
		case GoogleErrorKind.Busy:
			return arabic ? "خدمة Google مشغولة الآن. انتظر دقيقة ثم حاول مرة أخرى." : "Google is busy right now. Wait a minute and try again.";
		case GoogleErrorKind.Offline:
			return arabic ? "تعذّر الوصول إلى Google. تحقق من اتصال الإنترنت." : "Can't reach Google. Check your internet connection.";
		case GoogleErrorKind.NotConfigured:
			return arabic ? "ربط Google غير متاح في هذه النسخة من ياجس بلس. ثبّت أحدث إصدار." : "Connect Google isn't available in this copy of Yajes Plus. Install the latest version.";
		case GoogleErrorKind.NotFound:
			return arabic ? "لم يُعثر على هذا العنصر في Google، وربما حُذف." : "Google couldn't find that item. It may have been deleted.";
		default:
			return arabic ? "تعذّر على Google إكمال الطلب. حاول مرة أخرى بعد قليل." : "Google couldn't finish this. Please try again in a moment.";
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
