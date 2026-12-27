namespace YajesPlus;

/// <summary>
/// Which edition this build is. The Microsoft Store edition is the same app compiled with the STORE_EDITION constant
/// (dotnet build -p:StoreEdition=true, CI job "store-edition"); it ships only as the Store .msixupload. The MSI / ZIP
/// build never defines it, so every <c>if (Edition.Store)</c> branch is compiled out of it and the MSI behaves exactly
/// as before.
///
/// Store edition rules (docs/MICROSOFT-STORE.md, "Store edition"):
///  - no executable code downloaded at run time: no Google Maps engine, no ChromeDriver;
///  - no Google Maps scraping (leads search, Maps power tools, the daily Maps task);
///  - WhatsApp Web is never loaded inside the app and no script is ever injected into it: messages go out through the
///    official WhatsApp Business Cloud API (the user's own Meta credentials) or "assisted send" (the app opens a
///    click-to-chat link in WhatsApp and the user presses Send);
///  - consent: only people marked as agreed, or a sender who confirms they agreed; the opt-out list is always honoured;
///  - 3-day full trial without a key; afterwards sending is locked until an activation key from the developer is entered (data stays viewable).
/// </summary>
internal static class Edition
{
#if STORE_EDITION
	public const bool Store = true;
#else
	public const bool Store = false;
#endif

	/// <summary>"store" or "full" (startup-status.txt, the Web UI, logs).</summary>
	public static string Name => Store ? "store" : "full";
}
