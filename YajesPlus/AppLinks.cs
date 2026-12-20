namespace YajesPlus;

/// <summary>
/// Every web address the app opens, in one place. The Web UI receives them from <see cref="ForWeb"/> (main window state
/// and the activation page), Google sign-in uses <see cref="Terms"/>, and the installer reads <see cref="Goodbye"/> from
/// this file (Installer\make-wxs.ps1), so a site change is a change here only. All pages are live on plus.yaajes.com
/// (checked 20 Dec 2026); the canonical addresses end with "/" so no redirect is needed.
/// </summary>
internal static class AppLinks
{
	public const string Site = "https://yaajes.com";

	public const string SupportEmail = "help@yaajes.com";

	public const string TermsArabic = "https://plus.yaajes.com/terms/";

	public const string TermsEnglish = "https://plus.yaajes.com/en/terms/";

	// Opened by the installer after a real uninstall (read from this line by Installer\make-wxs.ps1).
	public const string Goodbye = "https://plus.yaajes.com/goodbye/";

	// English goodbye page (the installer does not know the interface language, so it opens the Arabic one, which links to it).
	public const string GoodbyeEnglish = "https://plus.yaajes.com/en/goodbye/";

	/// <summary>Terms and privacy page in the interface language.</summary>
	public static string Terms(bool arabic)
	{
		return arabic ? TermsArabic : TermsEnglish;
	}

	public static object ForWeb()
	{
		return new
		{
			site = Site,
			help = "mailto:" + SupportEmail,
			helpEmail = SupportEmail,
			termsAr = TermsArabic,
			termsEn = TermsEnglish
		};
	}
}
