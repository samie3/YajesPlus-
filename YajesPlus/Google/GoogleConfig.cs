namespace YajesPlus.Google;

/// <summary>OAuth client for the "Yajes Plus Desktop" Google Cloud client (project yajes-plus).
/// The client id and secret are not kept in the repository: the build writes them into GoogleSecrets.g.cs
/// from the YAJES_GOOGLE_CLIENT_ID / YAJES_GOOGLE_CLIENT_SECRET environment variables (GitHub Actions secrets).
/// Desktop-app clients are public clients; security comes from PKCE, the state check and the loopback redirect.</summary>
public static class GoogleConfig
{
	public static string ClientId => GoogleSecrets.ClientId ?? "";

	public static string ClientSecret => GoogleSecrets.ClientSecret ?? "";

	/// <summary>False in a build made without the Google client (for example a local build without the variables).</summary>
	public static bool Available => ClientId.EndsWith(".apps.googleusercontent.com", System.StringComparison.Ordinal) && ClientSecret.Length > 0;

	public const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";

	public const string TokenEndpoint = "https://oauth2.googleapis.com/token";

	public const string RevokeEndpoint = "https://oauth2.googleapis.com/revoke";

	public const string UserInfoEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";

	public const string PeopleApi = "https://people.googleapis.com/v1/";

	public const string CalendarApi = "https://www.googleapis.com/calendar/v3/";

	public const string SheetsApi = "https://sheets.googleapis.com/v4/";

	public const string ScopeContacts = "https://www.googleapis.com/auth/contacts";

	public const string ScopeCalendar = "https://www.googleapis.com/auth/calendar.events";

	public const string ScopeSheets = "https://www.googleapis.com/auth/drive.file";

	public static readonly string[] Scopes =
	{
		"openid", "email", "profile", ScopeContacts, ScopeCalendar, ScopeSheets
	};

	public const string ContactLabel = "Yajes Plus";

	public const string PrivacyUrl = "https://samie3.github.io/YajesPlus-/privacy.html";

	/// <summary>How long the app waits for the browser to come back from Google.</summary>
	public const int SignInWaitSeconds = 240;
}
