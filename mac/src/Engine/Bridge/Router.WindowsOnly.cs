using System;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace YajesPlus.Mac.Bridge;

/// <summary>
/// Commands of the Windows app that the Mac cannot run yet. Each gets a plain answer: either an empty, honest state for
/// a page that only reads (so it shows "nothing here yet" instead of failing), or an error that names the feature and
/// says it is Windows only. Never a pretend success.
///
/// Google Maps lead search: the Windows engine (google-maps-scraper.exe, its Playwright driver and Chrome headless shell,
/// downloaded from the release feed and checked by SHA-256) is a Windows program. It is reused as it is on Windows and is
/// not changed or imitated here, so on the Mac the Leads page says plainly that Maps search runs in the Windows app.
/// Leads exported there (Excel / CSV) import into Contacts on the Mac with the usual dedup.
/// </summary>
public sealed partial class Router
{
	internal static string MapsNotOnMac => T(
		"Google Maps search runs in the Windows app only for now: its search engine is a Windows program. Search there, export the leads to Excel or CSV, then import the file here in Contacts.",
		"البحث في خرائط Google يعمل في نسخة ويندوز فقط حاليًا، لأن محرك البحث برنامج خاص بويندوز. ابحث هناك، وصدّر العملاء إلى Excel أو CSV، ثم استورد الملف هنا من «جهات الاتصال».");

	private static readonly (string Prefix, string En, string Ar)[] WindowsOnlyFeatures =
	{
		("google.", "Google sign-in (Contacts, Sheets, Calendar)", "ربط Google (جهات الاتصال والجداول والتقويم)"),
		("google-sync.", "Google Contacts sync", "مزامنة جهات اتصال Google"),
		("whatsapp-sync.", "Reading contacts and chats from WhatsApp", "قراءة جهات الاتصال والمحادثات من واتساب"),
		("auto-reply.", "Auto-reply", "الرد التلقائي"),
		("ai-reply.", "AI reply", "الرد الذكي"),
		("inbox.", "The inbox", "صندوق الوارد"),
		("broadcast.", "Broadcast Studio", "استوديو البث"),
		("warm-up.", "Account warm-up", "تهيئة الحساب"),
		("group-warm-up.", "Group warm-up", "التهيئة عبر المجموعات"),
		("templates.", "Message templates", "قوالب الرسائل"),
		("safety.", "The Safety Center", "مركز الأمان"),
		("send-queue.", "The send queue", "قائمة الإرسال"),
		("views.", "Saved views", "العروض المحفوظة"),
		("group-", "WhatsApp group tools", "أدوات مجموعات واتساب"),
		("create-groups.", "Creating groups", "إنشاء المجموعات"),
		("add-members.", "Adding group members", "إضافة أعضاء للمجموعات"),
		("active-members.", "Active group members", "الأعضاء النشطون"),
		("poll-results.", "Poll results", "نتائج التصويت"),
		("chat-export.", "Chat export", "تصدير المحادثات"),
		("save-contacts.", "Saving WhatsApp contacts", "حفظ جهات اتصال واتساب"),
		("number-checker.", "The number checker", "فحص الأرقام"),
		("check-links.", "The group link checker", "فحص روابط المجموعات"),
		("social-finder.", "The social media finder", "البحث في مواقع التواصل"),
		("web-contacts.", "Website contact extractor", "استخراج جهات الاتصال من المواقع"),
		("contacts-file-", "The Google contacts CSV maker", "منشئ ملف جهات اتصال Google"),
		("save-buttons", "Message buttons", "أزرار الرسائل"),
		("import-groups", "Groups", "المجموعات"),
		("clear-groups", "Groups", "المجموعات"),
		("download-", "Sample files", "ملفات النماذج"),
		("open-tool", "This tool", "هذه الأداة")
	};

	internal static string WindowsOnlyText(string feature, string featureAr)
	{
		return T(feature + " is in the Windows app only for now. It is not in the Mac version yet.", featureAr + " متاح في نسخة ويندوز فقط حاليًا، وغير موجود في نسخة الماك بعد.");
	}

	private object WindowsOnlyCommand(string type, JObject payload)
	{
		switch (type)
		{
		// Pages that only read get an honest empty state.
		case "google.status":
			return new { connected = false, configured = false, mac = true };
		case "updates.check":
			return new { available = false, configured = false, current = Version, mac = true };
		case "updates.install":
			throw new InvalidOperationException(T("Updates for the Mac version come as a new disk image on the Yajes Plus releases page. Download it and drag the app to Applications again; your data stays.", "تحديثات نسخة الماك تأتي كملف قرص جديد في صفحة إصدارات ياجس بلس. نزّله واسحب التطبيق إلى «التطبيقات» من جديد؛ تبقى بياناتك كما هي."));
		case "getstarted.state":
			return new { };
		case "getstarted.hide":
			return new { ok = true };
		case "views.list":
			return new { views = new object[0] };
		case "whatsapp-sync.load-cache":
			return new { rows = new object[0], contacts = new object[0], groups = new object[0], recent = new object[0] };
		case "safety.state":
			// No Safety Center on the Mac (daily limit, pause all): what was sent today, no limit set.
			return new { paused = false, sentToday = SentTodayTotal(), dailyCap = 0, mac = true };
		case "warm-up.accounts":
			// The accounts page asks which warm-up windows are open; warm-up is Windows only, so none are.
			return new { accounts = new object[0] };
		case "send-queue.list":
			return new { items = new object[0] };
		case "maps-state":
			return new
			{
				engine = new { installed = false, ready = false, available = false, preparing = false, phase = "", percent = 0, received = 0, total = 0, downloadMb = 0, installMb = 0, version = "", error = "", mac = true },
				schedule = new { enabled = false, time = "" },
				stats = new { places = 0, jobs = 0, runs = 0, lastSeen = "" },
				dailyRunning = false,
				jobs = new object[0],
				mac = true,
				macNote = MapsNotOnMac
			};
		case "leads-view.rows":
			return new { total = 0, rows = new object[0] };
		case "leads-view.facets":
			return new { categories = new object[0], cities = new object[0] };
		case "leads-import.history":
			return new { imports = ContactBook.Store.Imports(50).Select(r => new { id = r.Id, source = r.Source, label = r.Label, at = r.At, total = r.Total, added = r.Added, updated = r.Updated, unchanged = r.Unchanged, invalid = r.Invalid, duplicates = r.Duplicates, listName = r.ListName }).ToList() };
		}
		if (type.StartsWith("maps-", StringComparison.Ordinal) || type.StartsWith("leads-", StringComparison.Ordinal))
		{
			throw new InvalidOperationException(MapsNotOnMac);
		}
		foreach ((string prefix, string en, string ar) in WindowsOnlyFeatures)
		{
			if (type.StartsWith(prefix, StringComparison.Ordinal))
			{
				throw new InvalidOperationException(WindowsOnlyText(en, ar));
			}
		}
		return null;
	}
}
