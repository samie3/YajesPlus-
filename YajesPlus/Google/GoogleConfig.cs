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

	// 1.0.18: Connect asks only for the account email and "files this app creates" (drive.file, used by Sheets
	// export). Both are non-sensitive, so connecting shows no "unverified app" screen. Contacts and Calendar are
	// sensitive: each is asked for the first time its feature is used (incremental authorization).

	/// <summary>Read, create and label contacts (Save to Google Contacts). Sensitive; asked on first save.</summary>
	public const string ScopeContacts = "https://www.googleapis.com/auth/contacts";

	/// <summary>Read contacts only (Import from Google Contacts). Sensitive; asked on first import. Covered by ScopeContacts.</summary>
	public const string ScopeContactsRead = "https://www.googleapis.com/auth/contacts.readonly";

	/// <summary>Create, change and delete calendar events (follow-up reminders, campaign dates). Sensitive; asked on first use.</summary>
	public const string ScopeCalendar = "https://www.googleapis.com/auth/calendar.events";

	/// <summary>Only the files Yajes Plus creates (new Google Sheets). Non-sensitive; asked at connect.</summary>
	public const string ScopeSheets = "https://www.googleapis.com/auth/drive.file";

	/// <summary>What "Connect Google" asks for. "profile" is no longer asked: the email is enough to show the account.</summary>
	public static readonly string[] BaseScopes =
	{
		"openid", "email", ScopeSheets
	};

	/// <summary>Every scope the app can ask for (for the Google Cloud consent screen and docs/google-verification.md).</summary>
	public static readonly string[] AllScopes =
	{
		"openid", "email", ScopeSheets, ScopeContactsRead, ScopeContacts, ScopeCalendar
	};

	/// <summary>Scopes for one sign-in: the base scopes plus the ones a feature needs now, without repeats.</summary>
	public static string[] ScopesFor(params string[] extra)
	{
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>(BaseScopes);
		foreach (string scope in extra ?? new string[0])
		{
			if (!string.IsNullOrEmpty(scope) && !list.Contains(scope))
			{
				list.Add(scope);
			}
		}
		return list.ToArray();
	}

	public const string ContactLabel = "Yajes Plus";


	/// <summary>How long the app waits for the browser to come back from Google.</summary>
	public const int SignInWaitSeconds = 240;
}
