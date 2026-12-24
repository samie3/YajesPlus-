// Leads: businesses collected from Google Maps. Saved searches run on demand or every day; results are merged
// by Google's place id so a refresh updates places instead of adding copies. The Maps engine is downloaded on
// first use (maps-engine-prepare); progress arrives as "maps" events with kind "engine".
(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t;
  var esc = ui.esc;
  var icon = ui.icon;

  YAJES.i18n.add("en", {
    "leads.title": "Google Maps leads",
    "leads.subtitle": "Find businesses on Google Maps and keep them in one list. Running a search again updates places instead of adding copies.",
    "leads.newJob": "New search",
    "leads.places": "{count} places",
    "leads.placesOne": "1 place",
    "leads.searches": "{count} searches",
    "leads.searchesOne": "1 search",
    "leads.updated": "Updated {date}",
    "leads.daily": "Daily refresh",
    "leads.dailyAt": "at",
    "leads.dailyTip": "Runs the searches marked for daily refresh at this time, while this PC is on and you are signed in. A missed run starts when the PC is available again.",
    "leads.dailyOn": "Daily refresh is on at {time}.",
    "leads.dailyOff": "Daily refresh is off.",
    "leads.dailyRunning": "Daily refresh is running",
    "leads.jobsTitle": "Searches",
    "leads.start": "Start",
    "leads.resume": "Resume",
    "leads.runAgain": "Run again",
    "leads.pause": "Pause",
    "leads.stop": "Stop",
    "leads.edit": "Edit search",
    "leads.delete": "Delete search",
    "leads.deleteTitle": "Delete this search?",
    "leads.deleteBody": "\"{name}\" will be removed. The places it found stay in your leads.",
    "leads.deleted": "Search deleted.",
    "leads.lastRun": "Last run {date}",
    "leads.neverRun": "Not run yet",
    "leads.found": "{count} found",
    "leads.new": "{count} new",
    "leads.changed": "{count} updated",
    "leads.searching": "Searching… {count} found so far",
    "leads.moreQueries": "{count} more",
    "leads.status.idle": "Ready",
    "leads.status.running": "Running",
    "leads.status.paused": "Paused",
    "leads.status.cancelled": "Stopped",
    "leads.status.done": "Done",
    "leads.status.failed": "Stopped with an error",
    "leads.resultsTitle": "Leads",
    "leads.resultsSearch": "Search leads",
    "leads.resultsEmpty": "No leads yet",
    "leads.resultsEmptyBody": "Run a search and the businesses it finds appear here.",
    "leads.noMatch": "No leads match \"{query}\"",
    "leads.noMatchBody": "Try a shorter word, a phone number or a category.",
    "leads.resultsCount": "{from}–{to} of {total}",
    "leads.prev": "Previous page",
    "leads.next": "Next page",
    "leads.loading": "Loading leads…",
    "leads.toContacts": "Add to contacts",
    "leads.toContactsTip": "Adds every lead with a phone number in this list to your contacts.",
    "leads.toContactsDone": "{count} leads added to contacts.",
    "leads.toContactsNone": "These leads are already in your contacts.",
    "leads.export": "Export",
    "leads.exportCsv": "CSV file",
    "leads.exportCsvDesc": "Opens in Excel or Google Sheets.",
    "leads.exportSheets": "Google Sheets",
    "leads.exportSheetsDesc": "Creates a new sheet with these leads.",
    "leads.exportContacts": "Google Contacts",
    "leads.exportContactsDesc": "Saves leads with a phone number to your Google account.",
    "leads.exported": "{count} leads exported.",
    "leads.colBusiness": "Business",
    "leads.colStatus": "Status",
    "leads.st.ready": "Ready",
    "leads.st.noPhone": "No phone",
    "leads.selectShown": "Select the rows shown",
    "leads.sendSelected": "Send to selected",
    "leads.mapJump": "Map",
    "leads.colPhone": "Phone",
    "leads.colRating": "Rating",
    "leads.colAddress": "Address",
    "leads.colLastSeen": "Last seen",
    "leads.reviews": "{count} reviews",
    "leads.reviewsOne": "1 review",
    "leads.noPhone": "No phone",
    "leads.openChat": "Open WhatsApp chat",
    "leads.copyNumber": "Copy number",
    "leads.noWhatsApp": "This number cannot have WhatsApp (toll-free, unified or incomplete).",
    "leads.kind.landline": "Landline",
    "leads.kind.service": "Toll-free",
    "leads.kind.invalid": "Check number",
    "leads.kindTip.landline": "Landline: it may not have WhatsApp.",
    "leads.kindTip.service": "Toll-free or unified number: it usually has no WhatsApp.",
    "leads.kindTip.invalid": "The length or prefix does not fit this country.",
    "leads.toContactsLandlines": "{count} are landlines or toll-free numbers and may not have WhatsApp.",
    "leads.copied": "Copied.",
    "leads.openWebsite": "Open website",
    "leads.openMaps": "Open in Google Maps",
    "leads.details": "Details",
    "leads.close": "Close",
    "leads.dPhone": "Phone",
    "leads.dWebsite": "Website",
    "leads.dEmails": "Email",
    "leads.dAddress": "Address",
    "leads.dRating": "Rating",
    "leads.dFirstSeen": "First found",
    "leads.dLastSeen": "Last seen",
    "leads.dSeenRuns": "Found in",
    "leads.dSeenRunsValue": "{count} runs",
    "leads.dSeenRunsOne": "1 run",
    "leads.addOne": "Add to contacts",
    "leads.addedOne": "Added to contacts.",
    "leads.alreadyContact": "This number is already in your contacts.",
    "leads.followUp": "Follow-up reminder",
    "leads.newTitle": "New search",
    "leads.editTitle": "Edit search",
    "leads.formHint": "Write what you are looking for and where. Each line is one Google Maps search.",
    "leads.formQueries": "What are you looking for?",
    "leads.formQueriesPlaceholder": "Dentists in Riyadh\nCoffee shops in Jeddah",
    "leads.formAdvanced": "More options",
    "leads.formName": "Name",
    "leads.formNamePlaceholder": "Uses the first search",
    "leads.formLang": "Results language",
    "leads.formDepth": "Search depth",
    "leads.formDepthHint": "Higher finds more places and takes longer. 10 suits most searches.",
    "leads.formEmail": "Look for email addresses on business websites (slower)",
    "leads.formDaily": "Include in the daily refresh",
    "leads.startSearch": "Start search",
    "leads.save": "Save",
    "leads.saved": "Search saved.",
    "leads.queriesRequired": "Write at least one search.",
    "leads.startedToast": "Search started.",
    "leads.resumedToast": "Search resumed from where it stopped.",
    "leads.finishedToast": "Search finished: {count} new leads.",
    "leads.finishedNone": "Search finished: no new leads this time.",
    "leads.scheduleSaved": "Daily refresh saved.",
    "leads.emptyTitle": "Find businesses on Google Maps",
    "leads.emptyBody": "Search for a kind of business in a city, such as dentists in Riyadh. Names, phone numbers, websites and ratings are saved here, without duplicates.",
    "leads.engineTitle": "Set up Google Maps search",
    "leads.engineBody": "Google Maps search needs a one-time download of about {size} MB. It is checked and installed automatically, and kept when you update Yajes Plus.",
    "leads.engineBodyNoSize": "Google Maps search needs a one-time download. It is checked and installed automatically, and kept when you update Yajes Plus.",
    "leads.engineDownload": "Download ({size} MB)",
    "leads.engineDownloadNoSize": "Download",
    "leads.engineBusyTitle": "Setting up Google Maps search",
    "leads.engineBusyBody": "You can keep using Yajes Plus while this finishes.",
    "leads.engineBusyPending": "Your search starts by itself when this finishes.",
    "leads.enginePhase.check": "Checking…",
    "leads.enginePhase.download": "Downloading {percent}%",
    "leads.enginePhase.downloadSize": "Downloading {percent}% · {done} of {total} MB",
    "leads.enginePhase.verify": "Checking the download…",
    "leads.enginePhase.extract": "Installing…",
    "leads.enginePhase.ready": "Ready",
    "leads.enginePhase.wait": "Preparing in the background…",
    "leads.engineContinue": "Continue download",
    "leads.enginePartial": "{done} of {total} MB is already downloaded, so it continues from there.",
    "leads.waitingEngine": "Setting up Google Maps search first…",
    "leads.waitingEnginePercent": "Setting up Google Maps search first… {percent}%",
    "leads.engineFailedTitle": "The download did not finish",
    "leads.engineFailedBody": "Check your internet connection, then try again. The part already downloaded is kept.",
    "leads.engineRetry": "Try again",
    "leads.engineReady": "Google Maps search is ready.",
    "leads.engineUnavailableTitle": "Google Maps search is not available",
    "leads.engineUnavailableBody": "Google Maps search is missing from this installation. Reinstall Yajes Plus to restore it."
  });

  YAJES.i18n.add("ar", {
    "leads.title": "عملاء خرائط Google",
    "leads.subtitle": "ابحث عن الأنشطة التجارية في خرائط Google واحفظها في قائمة واحدة. إعادة تشغيل البحث تحدّث الأماكن بدل تكرارها.",
    "leads.newJob": "بحث جديد",
    "leads.places": "الأماكن: {count}",
    "leads.placesOne": "مكان واحد",
    "leads.searches": "عمليات البحث: {count}",
    "leads.searchesOne": "بحث واحد",
    "leads.updated": "آخر تحديث {date}",
    "leads.daily": "التحديث اليومي",
    "leads.dailyAt": "الساعة",
    "leads.dailyTip": "يشغّل عمليات البحث المحددة للتحديث اليومي في هذا الوقت، ما دام الجهاز يعمل وأنت مسجّل الدخول. وإذا فات موعد التشغيل يبدأ عند توفر الجهاز.",
    "leads.dailyOn": "التحديث اليومي مفعّل الساعة {time}.",
    "leads.dailyOff": "التحديث اليومي متوقف.",
    "leads.dailyRunning": "التحديث اليومي يعمل الآن",
    "leads.jobsTitle": "عمليات البحث",
    "leads.start": "بدء",
    "leads.resume": "متابعة",
    "leads.runAgain": "تشغيل مجددًا",
    "leads.pause": "إيقاف مؤقت",
    "leads.stop": "إيقاف",
    "leads.edit": "تعديل البحث",
    "leads.delete": "حذف البحث",
    "leads.deleteTitle": "حذف هذا البحث؟",
    "leads.deleteBody": "سيُحذف «{name}»، وتبقى الأماكن التي وجدها في قائمة العملاء.",
    "leads.deleted": "حُذف البحث.",
    "leads.lastRun": "آخر تشغيل {date}",
    "leads.neverRun": "لم يُشغَّل بعد",
    "leads.found": "وُجد: {count}",
    "leads.new": "جديد: {count}",
    "leads.changed": "محدَّث: {count}",
    "leads.searching": "جارٍ البحث… وُجد حتى الآن: {count}",
    "leads.moreQueries": "عمليات أخرى: {count}",
    "leads.status.idle": "جاهز",
    "leads.status.running": "يعمل",
    "leads.status.paused": "متوقف مؤقتًا",
    "leads.status.cancelled": "متوقف",
    "leads.status.done": "اكتمل",
    "leads.status.failed": "توقف بسبب خطأ",
    "leads.resultsTitle": "العملاء",
    "leads.resultsSearch": "ابحث في العملاء",
    "leads.resultsEmpty": "لا يوجد عملاء بعد",
    "leads.resultsEmptyBody": "شغّل بحثًا وستظهر هنا الأنشطة التي يجدها.",
    "leads.noMatch": "لا توجد نتائج لـ «{query}»",
    "leads.noMatchBody": "جرّب كلمة أقصر أو رقم هاتف أو تصنيفًا.",
    "leads.resultsCount": "{from}–{to} من {total}",
    "leads.prev": "الصفحة السابقة",
    "leads.next": "الصفحة التالية",
    "leads.loading": "جارٍ تحميل العملاء…",
    "leads.toContacts": "إضافة إلى جهات الاتصال",
    "leads.toContactsTip": "يضيف كل عميل لديه رقم هاتف في هذه القائمة إلى جهات الاتصال.",
    "leads.toContactsDone": "أُضيف إلى جهات الاتصال: {count}.",
    "leads.toContactsNone": "هؤلاء العملاء موجودون في جهات الاتصال مسبقًا.",
    "leads.export": "تصدير",
    "leads.exportCsv": "ملف CSV",
    "leads.exportCsvDesc": "يفتح في Excel أو Google Sheets.",
    "leads.exportSheets": "Google Sheets",
    "leads.exportSheetsDesc": "ينشئ جدولًا جديدًا بهؤلاء العملاء.",
    "leads.exportContacts": "جهات اتصال Google",
    "leads.exportContactsDesc": "يحفظ العملاء الذين لديهم أرقام في حساب Google.",
    "leads.exported": "صُدّر العملاء: {count}.",
    "leads.colBusiness": "النشاط التجاري",
    "leads.colStatus": "الحالة",
    "leads.st.ready": "جاهز",
    "leads.st.noPhone": "بلا رقم",
    "leads.selectShown": "تحديد الصفوف المعروضة",
    "leads.sendSelected": "إرسال للمحدد",
    "leads.mapJump": "الخريطة",
    "leads.colPhone": "الهاتف",
    "leads.colRating": "التقييم",
    "leads.colAddress": "العنوان",
    "leads.colLastSeen": "آخر ظهور",
    "leads.reviews": "المراجعات: {count}",
    "leads.reviewsOne": "مراجعة واحدة",
    "leads.noPhone": "بلا رقم",
    "leads.openChat": "فتح محادثة واتساب",
    "leads.copyNumber": "نسخ الرقم",
    "leads.noWhatsApp": "لا يمكن أن يكون لهذا الرقم واتساب (رقم مجاني أو موحّد أو ناقص).",
    "leads.kind.landline": "هاتف ثابت",
    "leads.kind.service": "رقم مجاني",
    "leads.kind.invalid": "تحقق من الرقم",
    "leads.kindTip.landline": "هاتف ثابت: قد لا يكون عليه واتساب.",
    "leads.kindTip.service": "رقم مجاني أو موحّد: غالبًا ليس عليه واتساب.",
    "leads.kindTip.invalid": "طول الرقم أو بدايته لا يناسب هذه الدولة.",
    "leads.toContactsLandlines": "منها {count} هاتف ثابت أو رقم مجاني وقد لا يكون عليها واتساب.",
    "leads.copied": "تم النسخ.",
    "leads.openWebsite": "فتح الموقع",
    "leads.openMaps": "فتح في خرائط Google",
    "leads.details": "التفاصيل",
    "leads.close": "إغلاق",
    "leads.dPhone": "الهاتف",
    "leads.dWebsite": "الموقع",
    "leads.dEmails": "البريد",
    "leads.dAddress": "العنوان",
    "leads.dRating": "التقييم",
    "leads.dFirstSeen": "أول ظهور",
    "leads.dLastSeen": "آخر ظهور",
    "leads.dSeenRuns": "ظهر في",
    "leads.dSeenRunsValue": "{count} تشغيلات",
    "leads.dSeenRunsOne": "تشغيل واحد",
    "leads.addOne": "إضافة إلى جهات الاتصال",
    "leads.addedOne": "أُضيف إلى جهات الاتصال.",
    "leads.alreadyContact": "هذا الرقم موجود في جهات الاتصال مسبقًا.",
    "leads.followUp": "تذكير بالمتابعة",
    "leads.newTitle": "بحث جديد",
    "leads.editTitle": "تعديل البحث",
    "leads.formHint": "اكتب ما تبحث عنه وأين. كل سطر بحث مستقل في خرائط Google.",
    "leads.formQueries": "عمّ تبحث؟",
    "leads.formQueriesPlaceholder": "أطباء أسنان في الرياض\nمقاهي في جدة",
    "leads.formAdvanced": "خيارات أخرى",
    "leads.formName": "الاسم",
    "leads.formNamePlaceholder": "يُستخدم أول بحث",
    "leads.formLang": "لغة النتائج",
    "leads.formDepth": "عمق البحث",
    "leads.formDepthHint": "القيمة الأعلى تجد أماكن أكثر وتستغرق وقتًا أطول. القيمة 10 تناسب معظم عمليات البحث.",
    "leads.formEmail": "البحث عن عناوين البريد في مواقع الأنشطة (أبطأ)",
    "leads.formDaily": "تضمين في التحديث اليومي",
    "leads.startSearch": "بدء البحث",
    "leads.save": "حفظ",
    "leads.saved": "حُفظ البحث.",
    "leads.queriesRequired": "اكتب بحثًا واحدًا على الأقل.",
    "leads.startedToast": "بدأ البحث.",
    "leads.resumedToast": "استُؤنف البحث من حيث توقف.",
    "leads.finishedToast": "اكتمل البحث. العملاء الجدد: {count}.",
    "leads.finishedNone": "اكتمل البحث، ولا يوجد عملاء جدد هذه المرة.",
    "leads.scheduleSaved": "حُفظ التحديث اليومي.",
    "leads.emptyTitle": "ابحث عن الأنشطة التجارية في خرائط Google",
    "leads.emptyBody": "ابحث عن نوع نشاط في مدينة، مثل أطباء أسنان في الرياض. تُحفظ هنا الأسماء وأرقام الهواتف والمواقع والتقييمات دون تكرار.",
    "leads.engineTitle": "تجهيز البحث في خرائط Google",
    "leads.engineBody": "يحتاج البحث في خرائط Google إلى تنزيل لمرة واحدة بحجم {size} ميجابايت تقريبًا. يُفحص ويُثبَّت تلقائيًا، ويبقى عند تحديث ياجس بلس.",
    "leads.engineBodyNoSize": "يحتاج البحث في خرائط Google إلى تنزيل لمرة واحدة. يُفحص ويُثبَّت تلقائيًا، ويبقى عند تحديث ياجس بلس.",
    "leads.engineDownload": "تنزيل ({size} ميجابايت)",
    "leads.engineDownloadNoSize": "تنزيل",
    "leads.engineBusyTitle": "جارٍ تجهيز البحث في خرائط Google",
    "leads.engineBusyBody": "يمكنك متابعة استخدام ياجس بلس حتى يكتمل.",
    "leads.engineBusyPending": "سيبدأ بحثك تلقائيًا عند اكتمال التجهيز.",
    "leads.enginePhase.check": "جارٍ التحقق…",
    "leads.enginePhase.download": "جارٍ التنزيل {percent}%",
    "leads.enginePhase.downloadSize": "جارٍ التنزيل {percent}% · {done} من {total} ميجابايت",
    "leads.enginePhase.verify": "جارٍ فحص الملف…",
    "leads.enginePhase.extract": "جارٍ التثبيت…",
    "leads.enginePhase.ready": "جاهز",
    "leads.enginePhase.wait": "جارٍ التجهيز في الخلفية…",
    "leads.engineContinue": "متابعة التنزيل",
    "leads.enginePartial": "نُزّل {done} من {total} ميجابايت، وسيكمل التنزيل من حيث توقف.",
    "leads.waitingEngine": "جارٍ تجهيز البحث في خرائط Google أولًا…",
    "leads.waitingEnginePercent": "جارٍ تجهيز البحث في خرائط Google أولًا… {percent}%",
    "leads.engineFailedTitle": "لم يكتمل التنزيل",
    "leads.engineFailedBody": "تأكد من اتصالك بالإنترنت ثم أعد المحاولة. يُحتفظ بالجزء الذي نُزّل.",
    "leads.engineRetry": "إعادة المحاولة",
    "leads.engineReady": "البحث في خرائط Google جاهز.",
    "leads.engineUnavailableTitle": "البحث في خرائط Google غير متاح",
    "leads.engineUnavailableBody": "البحث في خرائط Google غير موجود في هذا التثبيت. أعد تثبيت ياجس بلس لاستعادته."
  });

  // Saved views and filters for the results (contacts-plus.js draws the view chips; leads-view.* in YajesForm.SavedViews.cs).
  YAJES.i18n.add("en", {
    "leads.allCategories": "All categories",
    "leads.cityFilter": "City",
    "leads.anyStatus": "Any status",
    "leads.notContacted": "Not contacted",
    "leads.contacted": "Contacted",
    "leads.sortNew": "Newest first",
    "leads.sortName": "Name A–Z",
    "leads.sortRating": "Top rated",
    "leads.sortReviews": "Most reviews",
    "leads.reset": "Reset",
    "leads.count": "{total} leads",
    "leads.noFilterMatch": "No leads match this view."
  });
  YAJES.i18n.add("ar", {
    "leads.allCategories": "كل التصنيفات",
    "leads.cityFilter": "المدينة",
    "leads.anyStatus": "أي حالة",
    "leads.notContacted": "لم تتم مراسلتهم",
    "leads.contacted": "تمت مراسلتهم",
    "leads.sortNew": "الأحدث أولًا",
    "leads.sortName": "الاسم أ–ي",
    "leads.sortRating": "الأعلى تقييمًا",
    "leads.sortReviews": "الأكثر مراجعات",
    "leads.reset": "إعادة ضبط",
    "leads.count": "{total} نتيجة",
    "leads.noFilterMatch": "لا توجد نتائج تطابق هذا العرض."
  });

  var STYLE = `
.lx-summary{display:flex;align-items:center;justify-content:space-between;gap:12px 20px;flex-wrap:wrap;padding:12px 16px;margin-bottom:16px}
.lx-facts{display:flex;align-items:center;gap:8px 18px;flex-wrap:wrap;min-width:0;font-size:12.5px;color:var(--muted)}
.lx-facts strong{color:var(--ink);font-size:13.5px;font-weight:700}
.lx-fact{display:inline-flex;align-items:center;gap:7px;white-space:nowrap}
.lx-fact .icon{width:15px;height:15px;color:var(--subtle)}
.lx-daily{display:flex;align-items:center;gap:10px;font-size:12.5px;color:var(--ink-soft)}
.lx-daily label.lx-daily-toggle{display:inline-flex;align-items:center;gap:8px;cursor:pointer;font-weight:600}
.lx-daily input[type=time],.lx-daily input.lx-time{width:104px;min-height:30px;padding:4px 8px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font:inherit;font-size:12.5px;direction:ltr}
.lx-daily .lx-info{display:inline-flex;color:var(--subtle);cursor:help}
.lx-daily .lx-info .icon{width:15px;height:15px}
.lx-daily-running{display:inline-flex;align-items:center;gap:6px;color:var(--brand-ink);font-weight:600}
.lx-section{display:flex;align-items:center;justify-content:space-between;gap:10px;margin:18px 0 8px}
.lx-section h2{margin:0;font-size:14px}
.lx-jobs{display:flex;flex-direction:column;padding:0;overflow:hidden}
.lx-job{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:6px 14px;align-items:center;padding:11px 16px;border-bottom:1px solid var(--line)}
.lx-job:last-child{border-bottom:0}
.lx-job-main{min-width:0;display:flex;flex-direction:column;gap:3px}
.lx-job-title{display:flex;align-items:center;gap:8px;min-width:0}
.lx-job-title strong{font-size:13.5px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.lx-job-meta{display:flex;gap:4px 12px;flex-wrap:wrap;font-size:11.5px;color:var(--muted)}
.lx-job-meta .lx-q{overflow:hidden;text-overflow:ellipsis;white-space:nowrap;max-width:420px;color:var(--ink-soft)}
.lx-job-actions{display:flex;align-items:center;gap:4px}
.lx-job-error{grid-column:1/-1;font-size:11.5px;color:var(--danger)}
.lx-job-bar{grid-column:1/-1;height:4px;border-radius:999px;background:var(--surface-strong);overflow:hidden}
.lx-job-bar span{display:block;height:100%;width:35%;border-radius:999px;background:var(--brand);animation:lx-slide 1.3s var(--ease) infinite}
@keyframes lx-slide{0%{margin-inline-start:-35%}100%{margin-inline-start:100%}}
.lx-status{display:inline-flex;align-items:center;gap:5px;font-size:11px;font-weight:600;padding:2px 8px;border-radius:999px;background:var(--surface-strong);color:var(--ink-soft);white-space:nowrap}
.lx-status::before{content:"";width:6px;height:6px;border-radius:50%;background:currentColor;opacity:.7}
.lx-status.running{background:var(--brand-soft);color:var(--brand-ink)}
.lx-status.done{background:var(--success-soft);color:var(--success)}
.lx-status.failed{background:var(--danger-soft);color:var(--danger)}
.lx-status.paused,.lx-status.cancelled{background:var(--warning-soft);color:var(--warning)}
.lx-chip{display:inline-flex;align-items:center;gap:4px;font-size:11px;color:var(--muted);white-space:nowrap}
.lx-chip .icon{width:13px;height:13px}
.lx-toolbar{display:flex;align-items:center;gap:8px;flex-wrap:wrap}
.lx-toolbar .search-field{min-width:280px}
.lx-table{table-layout:fixed;width:100%}
.lx-table tbody tr{cursor:pointer}
.lx-table tbody tr:hover td{background:var(--surface-soft)}
.lx-table tbody tr:focus-visible{outline:2px solid var(--brand-line);outline-offset:-2px}
.lx-table td{vertical-align:middle}
.lx-biz{display:flex;align-items:center;gap:10px;min-width:0}
.lx-biz-copy{flex:1;min-width:0;display:flex;flex-direction:column;gap:2px}
.lx-biz-name{font-weight:600;color:var(--ink);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.lx-biz-cat{font-size:11.5px;color:var(--muted);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.lx-avatar{flex:0 0 30px;width:30px;height:30px;border-radius:8px;display:grid;place-items:center;background:var(--brand-soft);color:var(--brand-ink);font-weight:700;font-size:12px}
.lx-phone{display:inline-flex;align-items:center;gap:2px;max-width:100%}
.lx-phone-link{display:inline-flex;align-items:center;gap:6px;border:0;background:none;padding:4px 6px;margin-inline-start:-6px;border-radius:7px;color:var(--ink);font:inherit;font-size:12.5px;cursor:pointer;white-space:nowrap;font-variant-numeric:tabular-nums}
.lx-phone-link:hover{background:#e7f8ee;color:#0a6b3b}
.lx-phone-link .lx-wa{width:15px;height:15px;color:#1faa53;flex:0 0 15px}
.lx-phone-link bdi{direction:ltr;unicode-bidi:isolate}
.lx-kind{display:inline-flex;align-items:center;height:18px;padding:0 6px;margin-inline-start:4px;border-radius:999px;font-size:10.5px;font-weight:650;white-space:nowrap;background:var(--warning-soft);color:var(--warning);cursor:default}
.lx-kind-invalid{background:var(--danger-soft,#fef3f2);color:var(--danger,#b42318)}
.lmap-kind{display:flex;gap:8px;align-items:center;margin:0 0 10px;padding:8px 10px;border-radius:8px;font-size:12.5px;background:var(--warning-soft);color:var(--ink)}
.lmap-kind .icon{width:16px;height:16px;color:var(--warning);flex:0 0 16px}
.lx-icon-btn{display:inline-grid;place-items:center;width:28px;height:28px;border:0;border-radius:7px;background:none;color:var(--muted);cursor:pointer;text-decoration:none}
.lx-icon-btn:hover{background:var(--surface-strong);color:var(--ink)}
.lx-icon-btn .icon{width:15px;height:15px}
.lx-icon-btn.danger:hover{background:var(--danger-soft);color:var(--danger)}
.lx-copy{opacity:0;transition:opacity 120ms}
tr:hover .lx-copy,.lx-copy:focus-visible{opacity:1}
.lx-rating{display:inline-flex;align-items:center;gap:4px;white-space:nowrap;direction:ltr;unicode-bidi:isolate;font-size:12.5px;font-weight:600;color:var(--ink)}
.lx-rating .lx-star{width:14px;height:14px;color:#f5a524;flex:0 0 14px}
.lx-rating small{font-weight:400;color:var(--muted);font-size:11px}
.lx-address{display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden;font-size:12px;color:var(--ink-soft);line-height:1.5}
.lx-date{white-space:nowrap;font-size:12px;color:var(--muted)}
.lx-none{color:var(--subtle)}
.lx-empty{padding:34px 20px;text-align:center;display:flex;flex-direction:column;align-items:center;gap:8px}
.lx-empty .lx-empty-icon{width:46px;height:46px;border-radius:12px;display:grid;place-items:center;background:var(--brand-soft);color:var(--brand)}
.lx-empty .lx-empty-icon .icon{width:22px;height:22px}
.lx-empty h3{margin:6px 0 0;font-size:15px}
.lx-empty p{margin:0;max-width:460px;color:var(--muted);font-size:12.5px;line-height:1.6}
.lx-empty .button{margin-top:8px}
.lx-engine{display:flex;gap:14px;align-items:flex-start;padding:16px 18px;margin-bottom:16px;border-color:var(--brand-line-soft);background:var(--brand-wash)}
.lx-engine.failed{border-color:#f4c7c3;background:var(--danger-soft)}
.lx-engine.unavailable{background:var(--surface-soft);border-color:var(--line)}
.lx-engine-icon{flex:0 0 38px;width:38px;height:38px;border-radius:10px;display:grid;place-items:center;background:var(--surface);color:var(--brand);box-shadow:var(--shadow-xs)}
.lx-engine.failed .lx-engine-icon{color:var(--danger)}
.lx-engine-copy{flex:1;min-width:0}
.lx-engine-copy h3{margin:0 0 3px;font-size:14px}
.lx-engine-copy p{margin:0;font-size:12.5px;color:var(--ink-soft);line-height:1.6}
.lx-engine-copy .lx-engine-error{margin-top:4px;color:var(--danger);font-weight:600}
.lx-engine-progress{margin-top:10px;display:flex;flex-direction:column;gap:6px;max-width:520px}
.lx-engine-bar{height:8px;border-radius:999px;background:var(--surface);overflow:hidden;border:1px solid var(--brand-line-soft)}
.lx-engine-bar span{display:block;height:100%;background:var(--brand);border-radius:999px;transition:width 300ms var(--ease)}
.lx-engine-bar.indeterminate span{width:30%;animation:lx-slide 1.2s var(--ease) infinite}
.lx-engine-phase{font-size:12px;color:var(--ink-soft);font-variant-numeric:tabular-nums}
.lx-engine-actions{display:flex;gap:8px;align-items:center;flex:0 0 auto}
.lx-menu{position:fixed;z-index:210;min-width:250px;padding:6px;border:1px solid var(--line);border-radius:12px;background:var(--surface);box-shadow:var(--shadow-md);display:flex;flex-direction:column}
.lx-menu button{display:flex;align-items:flex-start;gap:10px;width:100%;padding:8px 10px;border:0;border-radius:8px;background:none;text-align:start;font:inherit;color:var(--ink);cursor:pointer}
.lx-menu button:hover,.lx-menu button:focus-visible{background:var(--surface-soft);outline:none}
.lx-menu .lx-menu-icon{flex:0 0 28px;width:28px;height:28px;border-radius:8px;display:grid;place-items:center;background:var(--surface-strong);color:var(--ink-soft)}
.lx-menu .lx-menu-icon .icon,.lx-menu .lx-menu-icon svg{width:16px;height:16px}
.lx-menu .lx-menu-copy{display:flex;flex-direction:column;gap:1px;min-width:0}
.lx-menu .lx-menu-copy strong{font-size:12.5px;font-weight:600}
.lx-menu .lx-menu-copy small{font-size:11px;color:var(--muted)}
.lx-drawer-layer{position:fixed;inset:0;z-index:180;background:rgba(16,24,40,.28);display:flex;justify-content:flex-end;animation:lx-fade 140ms ease}
.lx-drawer{width:min(420px,100%);height:100%;background:var(--surface);box-shadow:var(--shadow-lg);display:flex;flex-direction:column;animation:lx-in 180ms var(--ease)}
html[dir=rtl] .lx-drawer{animation-name:lx-in-rtl}
@keyframes lx-fade{from{opacity:0}to{opacity:1}}
@keyframes lx-in{from{transform:translateX(24px);opacity:.4}to{transform:none;opacity:1}}
@keyframes lx-in-rtl{from{transform:translateX(-24px);opacity:.4}to{transform:none;opacity:1}}
.lx-drawer-head{display:flex;gap:12px;align-items:flex-start;padding:18px 18px 14px;border-bottom:1px solid var(--line)}
.lx-drawer-head .lx-avatar{flex-basis:40px;width:40px;height:40px;font-size:15px;border-radius:10px}
.lx-drawer-title{flex:1;min-width:0}
.lx-drawer-title h3{margin:0;font-size:15.5px;line-height:1.4;overflow-wrap:anywhere}
.lx-drawer-title p{margin:2px 0 0;font-size:12px;color:var(--muted)}
.lx-drawer-title .lx-rating{margin-top:6px}
.lx-drawer-actions{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:6px;padding:12px 18px;border-bottom:1px solid var(--line)}
.lx-action{display:flex;flex-direction:column;align-items:center;gap:5px;padding:9px 4px;border:1px solid var(--line);border-radius:10px;background:var(--surface);color:var(--ink-soft);font:inherit;font-size:11px;cursor:pointer;text-decoration:none;text-align:center;line-height:1.3}
.lx-action:hover{border-color:var(--brand-line);color:var(--ink);background:var(--brand-wash)}
.lx-action[disabled]{opacity:.45;cursor:default;pointer-events:none}
.lx-action .icon,.lx-action svg{width:18px;height:18px}
.lx-action.wa{color:#0a6b3b}
.lx-action.wa svg{color:#1faa53}
.lx-drawer-body{flex:1;overflow:auto;padding:6px 18px 18px}
.lx-dl{margin:0;display:flex;flex-direction:column}
.lx-dl div{display:grid;grid-template-columns:110px minmax(0,1fr);gap:10px;padding:10px 0;border-bottom:1px solid var(--line);font-size:12.5px}
.lx-dl dt{color:var(--muted)}
.lx-dl dd{margin:0;color:var(--ink);overflow-wrap:anywhere;line-height:1.55}
.lx-dl dd a{color:var(--brand-ink);text-decoration:none}
.lx-dl dd a:hover{text-decoration:underline}
.lx-drawer-foot{display:flex;gap:8px;padding:12px 18px;border-top:1px solid var(--line)}
.lx-drawer-foot .button{flex:1;justify-content:center}
.lx-form .lx-hint{margin:6px 0 0;font-size:11.5px;color:var(--muted);line-height:1.55}
.lx-form textarea{min-height:92px;resize:vertical;line-height:1.6}
.lx-form .check-row{display:flex;align-items:flex-start;gap:8px;font-size:12.5px;margin-top:8px;line-height:1.5}
.lx-form .check-row input{width:auto;margin-top:3px}
.lx-form .field-grid{margin-top:10px}
body.dark .lx-phone-link:hover{background:#0f2f22;color:#7ee2a8}
body.dark .lx-engine.failed{border-color:#5c2420}
@media (max-width:900px){.lx-toolbar .search-field{min-width:0;flex:1}.lx-job-meta .lx-q{max-width:220px}}
`;

  var SVG = {
    whatsapp: '<svg class="lx-wa" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M17.47 14.38c-.3-.15-1.76-.87-2.03-.97-.27-.1-.47-.15-.67.15-.2.3-.77.97-.94 1.16-.17.2-.35.22-.64.07-.3-.15-1.26-.46-2.39-1.47-.88-.79-1.48-1.76-1.65-2.06-.17-.3-.02-.46.13-.61.13-.13.3-.35.45-.52.15-.17.2-.3.3-.5.1-.2.05-.37-.03-.52-.07-.15-.67-1.61-.92-2.21-.24-.58-.49-.5-.67-.51h-.57c-.2 0-.52.07-.79.37-.27.3-1.04 1.02-1.04 2.48s1.07 2.88 1.21 3.07c.15.2 2.1 3.2 5.08 4.49.71.31 1.26.49 1.7.63.71.23 1.36.19 1.87.12.57-.09 1.76-.72 2-1.41.25-.69.25-1.29.18-1.41-.08-.12-.28-.2-.57-.35m-5.42 7.4h-.01a9.87 9.87 0 0 1-5.03-1.38l-.36-.21-3.74.98 1-3.65-.24-.37a9.86 9.86 0 0 1-1.51-5.26c0-5.45 4.44-9.88 9.89-9.88 2.64 0 5.12 1.03 6.99 2.9a9.83 9.83 0 0 1 2.89 6.99c0 5.45-4.44 9.88-9.88 9.88m8.41-18.3A11.82 11.82 0 0 0 12.05 0C5.5 0 .16 5.34.16 11.89c0 2.1.55 4.14 1.59 5.95L.06 24l6.3-1.65a11.88 11.88 0 0 0 5.68 1.45h.01c6.55 0 11.89-5.34 11.89-11.89 0-3.18-1.24-6.16-3.48-8.41"/></svg>',
    star: '<svg class="lx-star" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="m12 2.8 2.83 5.73 6.32.92-4.57 4.46 1.08 6.3L12 17.24l-5.66 2.97 1.08-6.3L2.85 9.45l6.32-.92Z"/></svg>'
  };

  function svg(name) {
    var paths = {
      copy: '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"/>',
      globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18"/><path d="M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
      pin: '<path d="M12 21s-7-6.2-7-11.5A7 7 0 0 1 19 9.5C19 14.8 12 21 12 21Z"/><circle cx="12" cy="9.5" r="2.5"/>',
      stop: '<rect x="6" y="6" width="12" height="12" rx="2"/>',
      sheet: '<rect x="4" y="3" width="16" height="18" rx="2"/><path d="M4 9h16M4 15h16M10 3v18"/>',
      file: '<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8Z"/><path d="M14 3v5h5"/><path d="M9 13h6M9 17h6"/>',
      chevronDown: '<path d="m6 9 6 6 6-6"/>',
      cloud: '<path d="M7 18h10a4 4 0 0 0 .7-7.94A6 6 0 0 0 6.1 9.1 4.5 4.5 0 0 0 7 18Z"/><path d="M12 11v6M9.5 14.5 12 17l2.5-2.5"/>'
    };
    return '<svg class="icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + (paths[name] || "") + "</svg>";
  }

  var S = {
    loaded: false,
    loading: false,
    data: null,
    query: "",
    offset: 0,
    limit: 50,
    results: [],
    rows: [],
    blocks: {},
    version: 0,
    list: null,
    scrollTop: 0,
    filter: { category: "", city: "", contacted: "", sort: "" },
    viewId: "",
    facets: null,
    total: 0,
    resultsLoaded: false,
    resultsLoading: false,
    searchTimer: null,
    renderedLang: "",
    drawerClose: null,
    menuClose: null,
    exportJob: "",
    map: null,
    mapLayer: null,
    mapKeys: {},
    mapCount: 0,
    mapMode: "all",
    liveJob: "",
    liveRefresh: null,
    liveLast: 0,
    mapFitTimer: null,
    mapTilesFailed: false,
    mapFailed: false,
    leafletPromise: null,
    mapPoints: [],
    mapDrawn: {},
    mapLoaded: false,
    mapLoading: false,
    freshKeys: {},
    mapCollapsed: readMapCollapsed(),
    // ux20: rows ticked in the list (by key, with the row kept so a campaign can use it without reading again).
    selected: {},
    selCount: 0,
    // ux20: the search that just finished, for the "next step" banner.
    finished: null,
    quickWhat: "",
    quickWhere: ""
  };
  function readMapCollapsed() {
    try { return localStorage.getItem("yajes.leads.mapHidden") === "1"; } catch (error) { return false; }
  }

  function ensureStyle() {
    if (document.getElementById("lx-style")) return;
    var style = document.createElement("style");
    style.id = "lx-style";
    style.textContent = STYLE;
    document.head.appendChild(style);
  }

  function lang() {
    var state = typeof ui.state === "function" ? ui.state() : {};
    return state && state.language === "ar" ? "ar" : "en";
  }

  function locale() {
    return lang() === "ar" ? "ar-SA-u-ca-gregory-nu-latn" : "en-GB";
  }

  function plural(count, oneKey, manyKey) {
    return Number(count) === 1 ? t(oneKey) : t(manyKey, { count: ui.num(count) });
  }

  function parseDate(value) {
    if (!value) return null;
    var date = new Date(String(value).replace(" ", "T"));
    return isNaN(date.getTime()) ? null : date;
  }

  // "17 Dec 2026" / "17 ديسمبر 2026": month names avoid the d/m/y order problem in right-to-left text.
  function formatDay(value) {
    var date = parseDate(value);
    if (!date) return "";
    if (ui.formatDate) return ui.formatDate(date, "date");
    try {
      return new Intl.DateTimeFormat(locale(), { day: "numeric", month: "short", year: "numeric" }).format(date);
    } catch (error) {
      return date.toISOString().slice(0, 10);
    }
  }

  function formatDateTime(value) {
    var date = parseDate(value);
    if (!date) return "";
    if (ui.formatDate) return ui.formatDate(date, "dateTime");
    try {
      return new Intl.DateTimeFormat(locale(), { day: "numeric", month: "short", year: "numeric", hour: "numeric", minute: "2-digit" }).format(date);
    } catch (error) {
      return formatDay(value);
    }
  }

  // UX 2.0 Audience: the Contacts page shows the number of map leads in its chips and tabs (app.js audienceTabs).
  function publishStats() {
    if (!S.data) return;
    var places = Number(S.data.stats && S.data.stats.places) || 0;
    if (YAJES.leadsStats && YAJES.leadsStats.places === places) return;
    YAJES.leadsStats = { places: places };
    try { window.dispatchEvent(new CustomEvent("yajes:leads-stats")); } catch (error) { /* old engines */ }
  }

  function snapshot() {
    publishStats();
    var data = S.data || {};
    return {
      schedule: data.schedule || { enabled: false, time: "09:00" },
      stats: data.stats || { places: 0, jobs: 0, runs: 0, lastSeen: "" },
      dailyRunning: !!data.dailyRunning,
      autosync: data.autosync && typeof data.autosync === "object" ? data.autosync : {},
      jobs: Array.isArray(data.jobs) ? data.jobs : []
    };
  }

  // ---- Maps engine (downloaded on first use) ----
  // state.engine and the "engine" events follow ENGINE-API: installed/ready, available, preparing, phase, percent,
  // received, total, downloadMb, installMb, version, error. Starting a search while the engine is missing also works:
  // the job downloads it first and then searches by itself.

  function engineInfo() {
    var raw = (S.data && S.data.engine) || {};
    var ready = !!(raw.ready || raw.installed);
    var preparing = !ready && !!raw.preparing;
    var percent = Number(raw.percent);
    return {
      ready: ready,
      available: ready || !!raw.available,
      preparing: preparing,
      phase: String(raw.phase || ""),
      percent: isNaN(percent) ? 0 : Math.max(0, Math.min(100, percent)),
      received: Number(raw.received) || 0,
      total: Number(raw.total) || 0,
      size: Number(raw.downloadMb) || (raw.total ? Math.ceil(Number(raw.total) / 1000000) : 0),
      error: ready || preparing ? "" : String(raw.error || "")
    };
  }

  function megabytes(bytes, up) {
    return ui.num(up ? Math.ceil(bytes / 1000000) : Math.floor(bytes / 1000000));
  }

  function phaseText(engine) {
    if (engine.phase === "download") {
      var percent = ui.num(Math.floor(engine.percent));
      return engine.total > 0
        ? t("leads.enginePhase.downloadSize", { percent: percent, done: megabytes(engine.received), total: megabytes(engine.total, true) })
        : t("leads.enginePhase.download", { percent: percent });
    }
    var key = "leads.enginePhase." + (engine.phase || "check");
    var text = t(key);
    return text === key ? t("leads.enginePhase.check") : text;
  }

  function searchWaiting() {
    return snapshot().jobs.some(function (job) { return job.status === "running"; });
  }

  function engineCard() {
    var engine = engineInfo();
    if (engine.ready) return "";
    if (!engine.available) {
      return '<div class="card lx-engine unavailable"><span class="lx-engine-icon">' + icon("alert") + "</span>" +
        '<div class="lx-engine-copy"><h3>' + esc(t("leads.engineUnavailableTitle")) + "</h3><p>" + esc(t("leads.engineUnavailableBody")) + "</p></div></div>";
    }
    if (engine.preparing) {
      var determinate = (engine.phase === "download" || engine.phase === "check") && engine.percent > 0;
      return '<div class="card lx-engine" role="status" aria-live="polite">' +
        '<span class="lx-engine-icon">' + svg("cloud") + "</span>" +
        '<div class="lx-engine-copy"><h3>' + esc(t("leads.engineBusyTitle")) + "</h3><p>" + esc(t(searchWaiting() ? "leads.engineBusyPending" : "leads.engineBusyBody")) + "</p>" +
        '<div class="lx-engine-progress"><div class="lx-engine-bar' + (determinate ? "" : " indeterminate") + '"' +
        (determinate ? ' role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="' + Math.floor(engine.percent) + '"' : "") + '><span style="' + (determinate ? "width:" + engine.percent + "%" : "") + '"></span></div>' +
        '<span class="lx-engine-phase">' + esc(phaseText(engine)) + "</span></div></div></div>";
    }
    var partial = engine.received > 0 && engine.total > 0 && engine.received < engine.total;
    if (engine.error) {
      return '<div class="card lx-engine failed" role="alert"><span class="lx-engine-icon">' + icon("alert") + "</span>" +
        '<div class="lx-engine-copy"><h3>' + esc(t("leads.engineFailedTitle")) + "</h3><p>" + esc(engine.error) + "</p></div>" +
        '<div class="lx-engine-actions"><button class="button primary" data-leads-action="engine-prepare">' + icon("refresh") + esc(t(partial ? "leads.engineContinue" : "leads.engineRetry")) + "</button></div></div>";
    }
    var size = engine.size > 0 ? ui.num(engine.size) : "";
    var body = size ? t("leads.engineBody", { size: size }) : t("leads.engineBodyNoSize");
    if (partial) body += " " + t("leads.enginePartial", { done: megabytes(engine.received), total: megabytes(engine.total, true) });
    var label = partial ? t("leads.engineContinue") : size ? t("leads.engineDownload", { size: size }) : t("leads.engineDownloadNoSize");
    return '<div class="card lx-engine"><span class="lx-engine-icon">' + svg("cloud") + "</span>" +
      '<div class="lx-engine-copy"><h3>' + esc(t("leads.engineTitle")) + "</h3><p>" + esc(body) + "</p></div>" +
      '<div class="lx-engine-actions"><button class="button primary" data-leads-action="engine-prepare">' + icon("download") + esc(label) + "</button></div></div>";
  }

  function setEngine(values) {
    S.data = S.data || {};
    S.data.engine = Object.assign({}, S.data.engine || {}, values);
  }

  function prepareEngine() {
    var engine = engineInfo();
    if (engine.ready || engine.preparing) return;
    // Show the bar at once; the real phase arrives with the first event.
    setEngine({ preparing: true, phase: "check", percent: 0, error: "" });
    updateEngine();
    ui.bridge.send("maps-engine-prepare", {}).then(function (data) {
      if (data && data.state) {
        var live = engineInfo();
        S.data = data.state;
        // An event may already have moved the bar further than the snapshot taken when the command returned.
        if (live.preparing && !engineInfo().ready && !engineInfo().error) setEngine({ preparing: true, phase: live.phase, percent: live.percent, received: live.received });
      }
      updateEngine();
    }).catch(function (error) {
      setEngine({ preparing: false, phase: "failed", error: window.YAJES.ui.plainError(error && error.message) });
      updateEngine();
    });
  }

  function handleEngineEvent(message) {
    var phase = String(message.phase || "");
    if (phase === "ready" || message.ready === true) {
      var wasPreparing = engineInfo().preparing;
      setEngine({ ready: true, installed: true, preparing: false, phase: "ready", percent: 100, error: "" });
      updateEngine();
      if (wasPreparing) ui.toast(message.message || t("leads.engineReady"), "success");
      loadState(true);
      return;
    }
    if (phase === "failed") {
      setEngine({ preparing: false, phase: "failed", error: String(message.error || "") || t("leads.engineFailedBody") });
      updateEngine();
      return;
    }
    if (phase === "stopped") {
      // The job that started the download was paused or cancelled; the part already downloaded is kept.
      setEngine({ preparing: false, phase: "", error: "" });
      updateEngine();
      loadState(true);
      return;
    }
    var values = { preparing: true, phase: phase, error: "" };
    if (message.percent !== undefined) values.percent = Number(message.percent) || 0;
    if (message.received !== undefined) values.received = Number(message.received) || 0;
    if (message.total) values.total = Number(message.total) || 0;
    setEngine(values);
    updateEngine();
    if (message.message && !onPage()) ui.toast(message.message, "info");
  }

  function updateEngine() {
    var host = document.getElementById("leads-engine");
    if (host) host.innerHTML = engineCard();
    var header = document.getElementById("leads-head-actions");
    if (header) header.innerHTML = headerActions();
    var quick = document.getElementById("leads-quick-host");
    var typing = document.activeElement && (document.activeElement.id === "m20-what" || document.activeElement.id === "m20-where");
    if (quick && !typing) { readQuick(); quick.innerHTML = quickCard(); }
  }

  // ---- Data ----

  function loadState(force, quiet) {
    if (S.loading || (S.loaded && !force)) return;
    S.loading = true;
    ui.bridge.send("maps-state").then(function (data) {
      S.loading = false;
      S.loaded = true;
      S.data = data.state || {};
      publishStats();
      renderLive();
    }).catch(function (error) {
      S.loading = false;
      if (!quiet) ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  // Results are read in blocks of 200 for the filter in use; the table draws only the rows on screen (YAJES.vlist).
  var BLOCK = 200;

  function filterPayload() {
    return { q: S.query, category: S.filter.category, city: S.filter.city, contacted: S.filter.contacted, sort: S.filter.sort };
  }

  function activeViewName() {
    var view = S.viewId && YAJES.savedViews ? YAJES.savedViews.find("leads", S.viewId) : null;
    return view ? view.name : "";
  }

  function filterActive() {
    return !!(S.query || S.filter.category || S.filter.city || S.filter.contacted);
  }

  function loadResults(fresh) {
    S.resultsLoading = true;
    S.version++;
    var before = {};
    if (fresh) for (var i = 0; i < BLOCK && i < S.rows.length; i++) if (S.rows[i]) before[S.rows[i].key] = true;
    S.rows = [];
    S.blocks = {};
    S.freshKeys = {};
    fetchBlock(0, function () {
      S.resultsLoading = false;
      S.resultsLoaded = true;
      if (fresh) {
        S.results.forEach(function (row) { if (!before[row.key]) S.freshKeys[row.key] = true; });
      }
      updateResults();
    });
    if (!S.facets) loadFacets();
  }

  function fetchBlock(block, done) {
    if (S.blocks[block]) return;
    S.blocks[block] = true;
    var version = S.version;
    ui.bridge.send("leads-view.rows", { filter: filterPayload(), offset: block * BLOCK, limit: BLOCK }, 120000).then(function (data) {
      if (version !== S.version) return;
      var rows = Array.isArray(data.rows) ? data.rows : [];
      S.total = Number(data.total) || 0;
      for (var i = 0; i < rows.length; i++) S.rows[block * BLOCK + i] = rows[i];
      S.results = S.rows.slice(0, BLOCK).filter(Boolean);
      if (done) done();
      else if (S.list) S.list.refresh();
    }).catch(function (error) {
      if (version !== S.version) return;
      S.blocks[block] = false;
      S.resultsLoading = false;
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function loadFacets() {
    ui.bridge.send("leads-view.facets", {}, 120000).then(function (data) {
      S.facets = data || { categories: [], cities: [] };
      var bar = document.getElementById("leads-filter-bar");
      if (bar) bar.innerHTML = filterBarInner();
    }).catch(function () { });
  }

  // ---- Live map (Leaflet + OpenStreetMap, bundled in vendor/, loaded only when this page shows a map) ----
  // While a search runs, every place the engine reads arrives with its coordinates in the "progress" events and is
  // pinned at once; afterwards the map shows the saved places of the list (or of the search that just finished).
  var LEAFLET_DIR = "vendor/leaflet-1.9.4/";
  function ensureLeaflet() {
    if (window.L && window.L.map) return Promise.resolve(window.L);
    if (S.leafletPromise) return S.leafletPromise;
    S.leafletPromise = new Promise(function (resolve, reject) {
      if (!document.getElementById("lmap-leaflet-css")) {
        var link = document.createElement("link");
        link.id = "lmap-leaflet-css";
        link.rel = "stylesheet";
        link.href = LEAFLET_DIR + "leaflet.css";
        document.head.appendChild(link);
      }
      var script = document.createElement("script");
      var timer = setTimeout(function () { reject(new Error("timeout")); }, 20000);
      script.src = LEAFLET_DIR + "leaflet.js";
      script.onload = function () {
        clearTimeout(timer);
        if (window.L && window.L.map) resolve(window.L);
        else reject(new Error("leaflet"));
      };
      script.onerror = function () {
        clearTimeout(timer);
        reject(new Error("leaflet"));
      };
      document.head.appendChild(script);
    }).catch(function (error) {
      S.leafletPromise = null;
      throw error;
    });
    return S.leafletPromise;
  }
  function anyRunning() {
    return snapshot().jobs.some(function (job) { return job.status === "running" && job.phase !== "engine"; });
  }
  function mapCard(force) {
    var places = Number(snapshot().stats.places) || 0;
    if (!force && !places && !S.liveJob && !anyRunning() && !S.mapPoints.length) return "";
    var collapsed = S.mapCollapsed;
    return '<div class="card lmap-card' + (collapsed ? " collapsed" : "") + '" id="leads-map-card">' +
      '<div class="lmap-head"><div class="lmap-head-main">' + svg("pin") + "<h2>" + esc(t("lmap.title")) + "</h2>" +
      '<span class="lmap-live" id="lmap-live"' + (S.liveJob ? "" : " hidden") + ">" + esc(t("lmap.live")) + "</span>" +
      '<span class="lmap-meta" id="lmap-meta" aria-live="polite">' + esc(mapMetaText()) + "</span></div>" +
      '<div class="lmap-tools">' +
      '<button class="lx-icon-btn" data-leads-action="map-fit" aria-label="' + esc(t("lmap.fit")) + '" data-tip="' + esc(t("lmap.fit")) + '"' + (collapsed ? " hidden" : "") + ">" + svg("globe") + "</button>" +
      '<button class="button ghost small" data-leads-action="map-toggle" aria-expanded="' + (collapsed ? "false" : "true") + '" aria-controls="leads-map">' + esc(t(collapsed ? "lmap.show" : "lmap.hide")) + "</button>" +
      "</div></div>" +
      '<div class="lmap-body"><div class="lmap-canvas" id="leads-map" role="region" aria-label="' + esc(t("lmap.title")) + '"></div>' +
      '<div class="lmap-note" id="lmap-note" hidden></div></div></div>';
  }
  function mapMetaText() {
    var count = S.mapPoints.length;
    if (S.liveJob) return count ? t("lmap.liveFound", { count: ui.num(count) }) : t("lmap.liveWaiting");
    if (!count) return S.mapLoaded ? t("lmap.none") : "";
    return count === 1 ? t("lmap.countOne") : t("lmap.count", { count: ui.num(count) });
  }
  function updateMapMeta() {
    var meta = document.getElementById("lmap-meta");
    if (meta) meta.textContent = mapMetaText();
    var live = document.getElementById("lmap-live");
    if (live) live.hidden = !S.liveJob;
  }
  function mapNote(text) {
    var note = document.getElementById("lmap-note");
    if (!note) return;
    note.textContent = text || "";
    note.hidden = !text;
  }
  function ensureMapCard() {
    var host = document.getElementById("leads-map-host");
    if (!host) return false;
    if (!document.getElementById("leads-map-card")) {
      host.innerHTML = mapCard(true);
      mountMap();
    }
    return true;
  }
  function brandColor() {
    var value = "";
    try { value = getComputedStyle(document.body).getPropertyValue("--brand").trim(); } catch (error) { value = ""; }
    return value || "#c8102e";
  }
  function mountMap() {
    var canvas = document.getElementById("leads-map");
    if (!canvas || S.mapCollapsed) return;
    if (S.map && S.map.getContainer() === canvas) {
      S.map.invalidateSize();
      return;
    }
    if (S.map) {
      try { S.map.remove(); } catch (error) { }
      S.map = null;
      S.mapLayer = null;
    }
    if (!S.mapLoaded && !S.mapLoading && !S.liveJob) loadMapPoints();
    ensureLeaflet().then(function (L) {
      var target = document.getElementById("leads-map");
      if (!target || target !== canvas || S.map) return;
      var map = L.map(target, { zoomControl: true, attributionControl: true, worldCopyJump: true, minZoom: 2 });
      map.attributionControl.setPrefix('<a href="https://leafletjs.com" target="_blank" rel="noopener">Leaflet</a>');
      var tiles = L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>'
      });
      var failed = 0;
      tiles.on("tileerror", function () {
        failed++;
        if (failed === 3) mapNote(t("lmap.offline"));
      });
      tiles.on("tileload", function () {
        if (failed) { failed = 0; mapNote(""); }
      });
      tiles.addTo(map);
      map.setView([24.7136, 46.6753], 5);
      S.map = map;
      S.mapLayer = L.featureGroup().addTo(map);
      S.mapDrawn = {};
      map.on("popupopen", function (event) {
        var root = event.popup && event.popup.getElement ? event.popup.getElement() : null;
        var button = root && root.querySelector("[data-lmap-chat]");
        if (button) {
          button.addEventListener("click", function (click) {
            click.preventDefault();
            click.stopPropagation();
            map.closePopup();
            openChat({ phone: button.getAttribute("data-number") || "", title: button.getAttribute("data-name") || "" });
          });
        }
      });
      if (typeof ResizeObserver === "function") {
        var observer = new ResizeObserver(function () {
          if (S.map === map && document.body.contains(target)) map.invalidateSize();
          else observer.disconnect();
        });
        observer.observe(target);
      }
      drawPoints(S.mapPoints, false);
      fitMap(true);
    }).catch(function () {
      S.mapFailed = true;
      mapNote(t("lmap.loadFailed"));
    });
  }
  function popupHtml(point) {
    var phone = String(point.p || "").trim();
    return '<div class="lmap-pop"><strong><bdi>' + esc(point.t || "") + "</bdi></strong>" +
      (point.c ? "<small><bdi>" + esc(point.c) + "</bdi></small>" : "") +
      (phone ? '<span class="lmap-pop-phone">' + esc(phone) + "</span>" +
        '<button type="button" data-lmap-chat data-number="' + esc(phone) + '" data-name="' + esc(point.t || "") + '">' + SVG.whatsapp.replace('class="lx-wa"', "") + esc(t("lmap.message")) + "</button>" : "") +
      "</div>";
  }
  function drawPoints(points, pulse) {
    if (!S.map || !S.mapLayer || !window.L) return;
    var color = brandColor();
    points.forEach(function (point) {
      if (S.mapDrawn[point.k]) return;
      S.mapDrawn[point.k] = true;
      var marker = window.L.circleMarker([point.la, point.lo], {
        radius: 7,
        color: "#ffffff",
        weight: 2,
        fillColor: color,
        fillOpacity: 0.92,
        className: pulse ? "lmap-pulse" : ""
      });
      marker.bindPopup(popupHtml(point), { autoPanPadding: [24, 24] });
      marker.bindTooltip(String(point.t || ""), { direction: "top", offset: [0, -6] });
      S.mapLayer.addLayer(marker);
    });
  }
  function fitMap(force) {
    if (!S.map || !S.mapLayer || !S.mapPoints.length) return;
    var bounds = S.mapLayer.getBounds();
    if (!bounds.isValid()) return;
    if (!force) {
      // Follow the pins: zoom out when one lands outside the view, zoom in while they all sit in a small corner of it.
      var inside = S.map.getBounds().pad(-0.05).contains(bounds);
      var target = Math.min(15, S.map.getBoundsZoom(bounds, false, window.L.point(56, 56)));
      if (inside && target <= S.map.getZoom() + 1) return;
    }
    S.map.fitBounds(bounds, { padding: [28, 28], maxZoom: 15, animate: !force });
  }
  function scheduleFit() {
    if (S.mapFitTimer) return;
    S.mapFitTimer = setTimeout(function () {
      S.mapFitTimer = null;
      fitMap(false);
    }, 1200);
  }
  function normalizePoint(raw) {
    if (!raw) return null;
    var la = Number(String(raw.la).replace(",", "."));
    var lo = Number(String(raw.lo).replace(",", "."));
    if (!isFinite(la) || !isFinite(lo) || Math.abs(la) > 90 || Math.abs(lo) > 180 || (la === 0 && lo === 0)) return null;
    return { k: String(raw.k || la + "," + lo), t: String(raw.t || ""), c: String(raw.c || ""), p: String(raw.p || ""), la: la, lo: lo };
  }
  function addMapPoints(list, live) {
    var fresh = [];
    list.forEach(function (raw) {
      var point = normalizePoint(raw);
      if (!point || S.mapKeys[point.k]) return;
      S.mapKeys[point.k] = true;
      S.mapPoints.push(point);
      fresh.push(point);
    });
    if (!fresh.length) {
      updateMapMeta();
      return;
    }
    if (onPage()) ensureMapCard();
    drawPoints(fresh, live);
    updateMapMeta();
    if (live) scheduleFit();
  }
  function clearMap() {
    S.mapPoints = [];
    S.mapKeys = {};
    S.mapDrawn = {};
    if (S.mapLayer) S.mapLayer.clearLayers();
  }
  function loadMapPoints(jobId) {
    S.mapLoading = true;
    var query = jobId ? "" : S.query;
    ui.bridge.send("maps-points", { q: query, jobId: jobId || "", max: 1500 }).then(function (data) {
      S.mapLoading = false;
      if (S.liveJob) return;
      S.mapLoaded = true;
      clearMap();
      addMapPoints(Array.isArray(data && data.points) ? data.points : [], false);
      updateMapMeta();
      fitMap(true);
    }).catch(function () {
      S.mapLoading = false;
    });
  }
  function startLiveMap(jobId) {
    S.liveJob = jobId;
    S.mapLoaded = true;
    clearMap();
    if (onPage()) {
      ensureMapCard();
      if (S.map) S.map.setView([24.7136, 46.6753], 5);
    }
    updateMapMeta();
  }
  function toggleMap() {
    S.mapCollapsed = !S.mapCollapsed;
    try { localStorage.setItem("yajes.leads.mapHidden", S.mapCollapsed ? "1" : "0"); } catch (error) { }
    var host = document.getElementById("leads-map-host");
    if (S.map) {
      try { S.map.remove(); } catch (error) { }
      S.map = null;
      S.mapLayer = null;
    }
    if (host) host.innerHTML = mapCard(true);
    mountMap();
  }
  // The list follows the search while it runs: the first page is re-read every few seconds (newest first), and the
  // rows that just arrived are highlighted. Paging or filtering the list pauses this so the rows do not jump.
  function scheduleLiveResults() {
    if (S.liveRefresh) return;
    var wait = Math.max(0, 2500 - (Date.now() - S.liveLast));
    S.liveRefresh = setTimeout(function () {
      S.liveRefresh = null;
      S.liveLast = Date.now();
      if (!onPage() || filterActive() || S.scrollTop > 400 || S.resultsLoading) return;
      var before = {};
      S.results.forEach(function (row) { before[row.key] = true; });
      var hadRows = S.results.length > 0;
      S.version++;
      var version = S.version;
      ui.bridge.send("leads-view.rows", { filter: filterPayload(), offset: 0, limit: BLOCK }, 120000).then(function (data) {
        if (version !== S.version || filterActive()) return;
        S.rows = Array.isArray(data.rows) ? data.rows.slice() : [];
        S.blocks = { 0: true };
        S.results = S.rows.slice();
        S.total = Number(data.total) || 0;
        S.resultsLoaded = true;
        S.freshKeys = {};
        S.facets = null;
        if (hadRows) S.results.forEach(function (row) { if (!before[row.key]) S.freshKeys[row.key] = true; });
        if (S.data && S.data.stats && !filterActive()) {
          S.data.stats.places = S.total;
          var stats = document.getElementById("leads-stats");
          var active = document.activeElement;
          if (stats && !(active && stats.contains(active))) {
            stats.innerHTML = summary(snapshot());
            bindSchedule();
          }
        }
        updateResults();
      }).catch(function () { });
    }, wait);
  }
  // ---- Page ----

  // ux20: the search run most recently (its last-run counts feed the tiles).
  function latestJob(snap) {
    var running = snap.jobs.filter(function (job) { return job.status === "running"; })[0];
    if (running) return running;
    var best = null;
    snap.jobs.forEach(function (job) {
      if (job.lastRunAt && (!best || String(job.lastRunAt) > String(best.lastRunAt))) best = job;
    });
    return best;
  }

  function statTile(iconHtml, value, label, tone, tipText) {
    return '<div class="m20-stat' + (tone ? " " + tone : "") + '"' + (tipText ? ' data-tip="' + esc(tipText) + '"' : "") + '><span class="m20-stat-icon">' + iconHtml + "</span>" +
      '<span class="m20-stat-copy"><strong>' + esc(value) + "</strong><small>" + esc(label) + "</small></span></div>";
  }

  function statTiles(snap) {
    var last = latestJob(snap);
    var merged = last ? (Number(last.updated) || 0) + (Number(last.unchanged) || 0) : 0;
    return statTile(icon("map"), ui.num(Number(snap.stats.places) || 0), t("maps20.statPlaces"), "brand") +
      (last ? statTile(icon("search"), ui.num(Number(last.found) || 0), t("maps20.statFound"), "", last.name || "") +
        statTile(icon("plus"), ui.num(Number(last.inserted) || 0), t("maps20.statNew"), "success") +
        statTile(svg("copy"), ui.num(merged), t("maps20.statMerged"), "", t("maps20.statMergedTip")) : "");
  }

  function summary(snap) {
    var stats = snap.stats;
    var facts = '<div class="m20-stats" id="leads-tiles">' + statTiles(snap) + "</div>" +
      '<div class="m20-facts"><span class="lx-fact">' + icon("search") + esc(plural(snap.jobs.length, "leads.searchesOne", "leads.searches")) + "</span>" +
      (stats.lastSeen ? '<span class="lx-fact">' + icon("clock") + esc(t("leads.updated", { date: formatDateTime(stats.lastSeen) })) + "</span>" : "") + "</div>";
    var schedule = snap.schedule;
    var daily = snap.dailyRunning
      ? '<span class="lx-daily-running"><span class="spinner" style="width:14px;height:14px"></span>' + esc(t("leads.dailyRunning")) + "</span>"
      : '<label class="lx-daily-toggle"><span class="switch"><input id="leads-schedule-enabled" type="checkbox" ' + (schedule.enabled ? "checked" : "") + '><span></span></span>' + esc(t("leads.daily")) + "</label>" +
        '<span>' + esc(t("leads.dailyAt")) + '</span><input id="leads-schedule-time" class="lx-time" type="time" value="' + esc(schedule.time || "09:00") + '" aria-label="' + esc(t("leads.daily")) + '"' + (schedule.enabled ? "" : " disabled") + ">" +
        '<span class="lx-info" tabindex="0" data-tip="' + esc(t("leads.dailyTip")) + '" aria-label="' + esc(t("leads.dailyTip")) + '">' + icon("info") + "</span>";
    return '<div class="lx-facts m20-summary-main">' + facts + '</div><div class="lx-daily leads-schedule">' + daily + "</div>";
  }

  function statusLabel(status) {
    var key = "leads.status." + (status || "idle");
    var value = t(key);
    return value === key ? String(status || "") : value;
  }

  function queriesSummary(job) {
    var queries = String(job.queries || "").split("\n").map(function (line) { return line.trim(); }).filter(Boolean);
    if (!queries.length) return "";
    return "<bdi>" + esc(queries[0]) + "</bdi>" + (queries.length > 1 ? " · " + esc(t("leads.moreQueries", { count: ui.num(queries.length - 1) })) : "");
  }

  function jobProgress(job) {
    if (job.status === "running") {
      // While the one-time engine download runs, the job waits for it and then searches by itself.
      if (job.phase === "engine" || (!job.phase && engineInfo().preparing)) return esc(job.percent > 0 ? t("leads.waitingEnginePercent", { percent: ui.num(Math.floor(job.percent)) }) : t("leads.waitingEngine"));
      return esc(t("leads.searching", { count: ui.num(job.found || 0) }));
    }
    var parts = [];
    if (Number(job.found)) parts.push(t("leads.found", { count: ui.num(job.found) }));
    if (Number(job.inserted)) parts.push(t("leads.new", { count: ui.num(job.inserted) }));
    if (Number(job.updated)) parts.push(t("leads.changed", { count: ui.num(job.updated) }));
    return esc(parts.join(" · "));
  }

  function jobRow(job) {
    var running = job.status === "running";
    var resume = ["paused", "failed", "cancelled"].indexOf(job.status) >= 0;
    var startLabel = resume ? t("leads.resume") : job.lastRunAt ? t("leads.runAgain") : t("leads.start");
    var actions = running
      ? '<button class="button secondary small" data-leads-action="pause" data-job="' + esc(job.id) + '">' + icon("pause") + esc(t("leads.pause")) + "</button>" +
        '<button class="button secondary small" data-leads-action="cancel" data-job="' + esc(job.id) + '">' + svg("stop") + esc(t("leads.stop")) + "</button>"
      : '<button class="button secondary small" data-leads-action="start" data-job="' + esc(job.id) + '">' + icon(resume ? "play" : job.lastRunAt ? "refresh" : "play") + esc(startLabel) + "</button>" +
        (Number(job.found) || job.lastRunAt ? '<button class="lx-icon-btn m20-job-campaign" data-leads-action="campaign-job" data-job="' + esc(job.id) + '" aria-label="' + esc(t("maps20.campaignJob")) + '" data-tip="' + esc(t("maps20.campaignJob")) + '">' + icon("campaigns") + "</button>" : "") +
        (Number(job.found) || job.lastRunAt ? '<button class="lx-icon-btn" data-leads-action="export-job" data-job="' + esc(job.id) + '" aria-haspopup="menu" aria-label="' + esc(t("lmap.exportJob")) + '" data-tip="' + esc(t("lmap.exportJob")) + '">' + icon("download") + "</button>" : "") +
        '<button class="lx-icon-btn" data-leads-action="edit" data-job="' + esc(job.id) + '" aria-label="' + esc(t("leads.edit")) + '" data-tip="' + esc(t("leads.edit")) + '">' + icon("compose") + "</button>" +
        '<button class="lx-icon-btn danger" data-leads-action="delete" data-job="' + esc(job.id) + '" aria-label="' + esc(t("leads.delete")) + '" data-tip="' + esc(t("leads.delete")) + '">' + icon("trash") + "</button>";
    var progress = jobProgress(job);
    return '<div class="lx-job" id="leads-job-' + esc(job.id) + '">' +
      '<div class="lx-job-main"><div class="lx-job-title"><strong><bdi>' + esc(job.name || String(job.queries || "").split("\n")[0]) + "</bdi></strong>" +
      '<span class="lx-status ' + esc(job.status || "idle") + '">' + esc(statusLabel(job.status)) + "</span>" +
      (job.daily ? '<span class="lx-chip" data-tip="' + esc(t("leads.formDaily")) + '">' + icon("clock") + esc(t("leads.daily")) + "</span>" : "") + autoChip(job) + "</div>" +
      '<div class="lx-job-meta"><span class="lx-q">' + queriesSummary(job) + "</span>" +
      "<span>" + esc(job.lastRunAt ? t("leads.lastRun", { date: formatDateTime(job.lastRunAt) }) : t("leads.neverRun")) + "</span>" +
      '<span id="leads-progress-' + esc(job.id) + '">' + progress + "</span></div></div>" +
      '<div class="lx-job-actions">' + actions + "</div>" +
      (running ? '<div class="lx-job-bar"><span></span></div>' : "") +
      (job.lastError && !running ? '<div class="lx-job-error">' + esc(job.lastError) + "</div>" : "") +
      "</div>";
  }

  // 1.0.26: a saved search that adds its new leads to the contacts (and a list) by itself after every run.
  function autoInfo(job) {
    var all = snapshot().autosync || {};
    var entry = job && all[job.id];
    return entry && entry.on ? entry : null;
  }

  function autoChip(job) {
    var entry = autoInfo(job);
    if (!entry) return "";
    var tipText = entry.lastError ? entry.lastError : entry.lastAt ? t("la.chipLast", { count: ui.num(Number(entry.lastAdded) || 0), date: formatDateTime(entry.lastAt) }) : t("la.chipTip");
    return '<span class="lx-chip la-chip' + (entry.lastError ? " warn" : "") + '" data-tip="' + esc(tipText) + '">' + icon(entry.lastError ? "alert" : "contacts") +
      "<bdi>" + esc(entry.list ? t("la.chipList", { list: entry.list }) : t("la.chip")) + "</bdi></span>";
  }

  function jobsSection(snap) {
    if (!snap.jobs.length) return "";
    return '<div class="lx-section"><h2>' + esc(t("leads.jobsTitle")) + "</h2></div>" +
      '<div class="card lx-jobs" id="leads-jobs">' + snap.jobs.map(jobRow).join("") + "</div>";
  }

  function initial(name) {
    var text = String(name || "").trim().replace(/^(ال|شركة\s+|مؤسسة\s+)(?=\S{2,})/, "");
    var letter = Array.from(text.replace(/^[^\p{L}\p{N}]+/u, ""))[0] || "#";
    return letter.toUpperCase();
  }

  function websiteUrl(value) {
    var text = String(value || "").trim();
    if (!text) return "";
    if (!/^https?:\/\//i.test(text)) text = "https://" + text.replace(/^\/+/, "");
    try {
      var url = new URL(text);
      return url.protocol === "http:" || url.protocol === "https:" ? url.href : "";
    } catch (error) {
      return "";
    }
  }

  function websiteLabel(value) {
    var url = websiteUrl(value);
    if (!url) return String(value || "");
    try {
      var parsed = new URL(url);
      var path = parsed.pathname && parsed.pathname !== "/" ? parsed.pathname : "";
      return parsed.hostname.replace(/^www\./, "") + (path.length > 24 ? path.slice(0, 22) + "…" : path);
    } catch (error) {
      return url;
    }
  }

  // Google Maps link of a place (only http/https links are opened).
  function mapsUrl(value) {
    var text = String(value || "").trim();
    return /^https?:\/\//i.test(text) ? websiteUrl(text) : "";
  }

  function phoneText(row) {
    return String(row.phone || "").trim();
  }

  // 1.0.19: landlines, toll-free / unified numbers and numbers that do not fit the country are flagged (label only).
  function kindBadge(kind) {
    if (kind !== "landline" && kind !== "service" && kind !== "invalid") return "";
    return '<span class="lx-kind lx-kind-' + kind + '" data-tip="' + esc(t("leads.kindTip." + kind)) + '" title="' + esc(t("leads.kindTip." + kind)) + '">' + esc(t("leads.kind." + kind)) + "</span>";
  }

  function ratingHtml(row, withReviews) {
    var rating = Number(String(row.rating || "").replace(",", "."));
    if (!rating) return '<span class="lx-none">—</span>';
    var reviews = Number(row.reviews) || 0;
    return '<span class="lx-rating" aria-label="' + esc(t("leads.dRating") + " " + rating.toFixed(1)) + '">' + SVG.star + esc(rating.toFixed(1)) +
      (withReviews && reviews ? " <small>(" + esc(ui.num(reviews)) + ")</small>" : "") + "</span>";
  }

  // 1.0.21: one 36px line per lead; the number kind and "contacted" are a status dot in their own column.
  function leadStatus(row, phone) {
    var kind = row.phoneKind;
    if (!phone) return '<span class="x21-dot none">' + esc(t("leads.st.noPhone")) + "</span>";
    if (kind === "landline" || kind === "service" || kind === "invalid") {
      return '<span class="x21-dot warn" data-tip="' + esc(t("leads.kindTip." + kind)) + '" title="' + esc(t("leads.kindTip." + kind)) + '">' + esc(t("leads.kind." + kind)) + "</span>";
    }
    if (row.contacted) return '<span class="x21-dot done lx-contacted">' + esc(t("leads.contacted")) + "</span>";
    return '<span class="x21-dot ok">' + esc(t("leads.st.ready")) + "</span>";
  }

  function leadRow(index) {
    var row = S.rows[index];
    if (!row) {
      fetchBlock(Math.floor(index / BLOCK));
      return '<tr class="lx-pending"><td colspan="7"><span class="lx-none">…</span></td></tr>';
    }
    var phone = phoneText(row);
    var site = websiteUrl(row.website);
    var picked = !!S.selected[row.key];
    var classes = (S.freshKeys[row.key] ? "lmap-fresh" : "") + (picked ? " m20-picked" : "");
    var maps = mapsUrl(row.link);
    return '<tr data-leads-row="' + index + '" tabindex="0"' + (classes.trim() ? ' class="' + classes.trim() + '"' : "") + ">" +
      '<td class="m20-check"><input type="checkbox" data-leads-select="' + index + '"' + (picked ? " checked" : "") + ' aria-label="' + esc(t("maps20.selectRow", { name: row.title || phone })) + '"></td>' +
      '<td><div class="lx-biz"><span class="lx-biz-copy"><span class="lx-biz-name"><bdi>' + esc(row.title || "") + "</bdi></span>" +
      (row.category ? '<span class="lx-biz-cat"><bdi>' + esc(row.category) + "</bdi></span>" : "") + "</span>" +
      (site ? '<a class="lx-icon-btn" href="' + esc(site) + '" target="_blank" rel="noopener noreferrer" data-tip="' + esc(t("leads.openWebsite")) + '" aria-label="' + esc(t("leads.openWebsite")) + '">' + svg("globe") + "</a>" : "") + "</div></td>" +
      "<td>" + (phone
        ? '<span class="lx-phone"><button class="lx-phone-link" data-leads-action="chat" data-row="' + index + '" data-tip="' + esc(t("leads.openChat")) + '"><bdi>' + esc(phone) + "</bdi></button>" +
          '<button class="lx-icon-btn lx-copy" data-leads-action="copy" data-row="' + index + '" aria-label="' + esc(t("leads.copyNumber")) + '" data-tip="' + esc(t("leads.copyNumber")) + '">' + svg("copy") + "</button></span>"
        : '<span class="lx-none">—</span>') + "</td>" +
      "<td>" + leadStatus(row, phone) + "</td>" +
      "<td>" + ratingHtml(row, true) + "</td>" +
      '<td><span class="lx-address"><bdi>' + esc(row.address || "") + "</bdi></span></td>" +
      '<td class="m20-actions">' +
      (maps ? '<a class="lx-icon-btn" href="' + esc(maps) + '" target="_blank" rel="noopener noreferrer" data-tip="' + esc(t("leads.openMaps")) + '" aria-label="' + esc(t("leads.openMaps")) + '">' + svg("pin") + "</a>" : "") +
      (phone ? '<button class="lx-icon-btn m20-wa" data-leads-action="chat" data-row="' + index + '" data-tip="' + esc(t("lmap.message")) + '" aria-label="' + esc(t("lmap.message")) + '">' + SVG.whatsapp + "</button>" : "") +
      "</td>" +
      "</tr>";
  }

  function resultsTable() {
    if (S.resultsLoading && !S.total) {
      return '<div class="card"><div class="lx-empty"><span class="spinner"></span><p>' + esc(t("leads.loading")) + "</p></div></div>";
    }
    if (!S.total) {
      if (S.query) {
        return '<div class="card"><div class="lx-empty"><span class="lx-empty-icon">' + icon("search") + "</span><h3>" + esc(t("leads.noMatch", { query: S.query })) + "</h3><p>" + esc(t("leads.noMatchBody")) + "</p></div></div>";
      }
      if (filterActive()) {
        return '<div class="card"><div class="lx-empty"><span class="lx-empty-icon">' + icon("search") + "</span><h3>" + esc(t("leads.noFilterMatch")) + "</h3></div></div>";
      }
      return '<div class="card"><div class="lx-empty"><span class="lx-empty-icon">' + icon("map") + "</span><h3>" + esc(t("leads.resultsEmpty")) + "</h3><p>" + esc(t("leads.resultsEmptyBody")) + "</p></div></div>";
    }
    return '<div class="table-wrap cp-wrap"><div class="cp-scroll" id="leads-scroll"><table class="lx-table cp-vt lx-vt">' +
      '<colgroup><col style="width:40px"><col style="width:28%"><col style="width:150px"><col style="width:104px"><col style="width:96px"><col><col style="width:72px"></colgroup>' +
      '<thead><tr><th class="m20-check"><input type="checkbox" data-leads-select-all aria-label="' + esc(t("leads.selectShown")) + '" title="' + esc(t("leads.selectShown")) + '"></th><th>' + esc(t("leads.colBusiness")) + "</th><th>" + esc(t("leads.colPhone")) + "</th><th>" + esc(t("leads.colStatus")) + "</th><th>" + esc(t("leads.colRating")) + "</th><th>" + esc(t("leads.colAddress")) + '</th><th class="m20-actions">' + esc(t("maps20.colActions")) + "</th></tr></thead>" +
      '<tbody id="leads-tbody"></tbody></table></div>' +
      '<div class="table-footer"><span>' + esc(t("leads.count", { total: ui.num(S.total) })) + "</span></div></div>";
  }

  function mountList() {
    S.list = null;
    var scroller = document.getElementById("leads-scroll");
    if (!scroller || typeof YAJES.vlist !== "function") {
      // The list helper loads with contacts-plus.js; until then draw the first block.
      var body = document.getElementById("leads-tbody");
      if (body) body.innerHTML = S.rows.slice(0, BLOCK).map(function (row, index) { return leadRow(index); }).join("");
      return;
    }
    S.list = YAJES.vlist(scroller, {
      rowHeight: 36,
      columns: 7,
      count: function () { return S.total; },
      row: leadRow,
      onScroll: function (top) { S.scrollTop = top; }
    });
    scroller.scrollTop = S.scrollTop;
    S.list.refresh();
  }

  function facetOptions(list, current) {
    return (list || []).map(function (item) {
      return '<option value="' + esc(item.name) + '"' + (String(current || "").toLowerCase() === String(item.name).toLowerCase() ? " selected" : "") + ">" + esc(item.name) + " (" + esc(ui.num(item.count)) + ")</option>";
    }).join("");
  }

  function filterBarInner() {
    var f = S.filter;
    var facets = S.facets || { categories: [], cities: [] };
    var opt = function (value, label, current) { return '<option value="' + esc(value) + '"' + (current === value ? " selected" : "") + ">" + esc(label) + "</option>"; };
    var views = YAJES.savedViews ? YAJES.savedViews.bar("leads", S.viewId) : "";
    var categoryKnown = !f.category || (facets.categories || []).some(function (item) { return String(item.name).toLowerCase() === f.category.toLowerCase(); });
    return views + '<span class="cp-filters">' +
      '<select class="cp-select" data-leads-filter="category" aria-label="' + esc(t("leads.allCategories")) + '"><option value="">' + esc(t("leads.allCategories")) + "</option>" +
      (categoryKnown ? "" : opt(f.category, f.category, f.category)) + facetOptions(facets.categories, f.category) + "</select>" +
      '<input class="cp-input" type="search" list="leads-city-list" data-leads-filter="city" value="' + esc(f.city) + '" placeholder="' + esc(t("leads.cityFilter")) + '" aria-label="' + esc(t("leads.cityFilter")) + '" autocomplete="off">' +
      '<datalist id="leads-city-list">' + (facets.cities || []).map(function (item) { return '<option value="' + esc(item.name) + '"></option>'; }).join("") + "</datalist>" +
      '<select class="cp-select" data-leads-filter="contacted" aria-label="' + esc(t("leads.anyStatus")) + '">' + opt("", t("leads.anyStatus"), f.contacted) + opt("no", t("leads.notContacted"), f.contacted) + opt("yes", t("leads.contacted"), f.contacted) + "</select>" +
      '<select class="cp-select" data-leads-filter="sort" aria-label="' + esc(t("leads.sortNew")) + '">' + opt("", t("leads.sortNew"), f.sort) + opt("name", t("leads.sortName"), f.sort) + opt("rating", t("leads.sortRating"), f.sort) + opt("reviews", t("leads.sortReviews"), f.sort) + "</select>" +
      "</span>" +
      '<span class="cp-bar-end"><button type="button" class="button ghost small" data-leads-action="filter-reset"' + (filterActive() || S.viewId || f.sort ? "" : " hidden") + ">" + esc(t("leads.reset")) + "</button></span>";
  }

  function applyLeadsView(filter, id) {
    var f = filter || {};
    S.viewId = id || "";
    S.query = String(f.q || "");
    S.filter = { category: String(f.category || ""), city: String(f.city || ""), contacted: String(f.contacted || ""), sort: String(f.sort || "") };
    var search = document.getElementById("leads-results-search");
    if (search) search.value = S.query;
    var bar = document.getElementById("leads-filter-bar");
    if (bar) bar.innerHTML = filterBarInner();
    S.scrollTop = 0;
    loadResults();
    if (!S.liveJob) loadMapPoints();
  }

  function bindViews() {
    if (!YAJES.savedViews) return;
    YAJES.savedViews.register("leads", {
      get: function () { return { q: S.query, category: S.filter.category, city: S.filter.city, contacted: S.filter.contacted, sort: S.filter.sort }; },
      activeId: function () { return S.viewId; },
      apply: applyLeadsView,
      saved: function (id) { S.viewId = id || S.viewId; var bar = document.getElementById("leads-filter-bar"); if (bar) bar.innerHTML = filterBarInner(); },
      deleted: function (id) { if (S.viewId === id) S.viewId = ""; var bar = document.getElementById("leads-filter-bar"); if (bar) bar.innerHTML = filterBarInner(); }
    });
    YAJES.savedViews.load("leads").then(function () {
      var bar = document.getElementById("leads-filter-bar");
      if (bar) bar.innerHTML = filterBarInner();
    }).catch(function () { });
  }

  function updateResults() {
    var host = document.getElementById("leads-results");
    if (host) {
      host.innerHTML = resultsTable();
      mountList();
    }
    var tools = document.getElementById("leads-results-tools");
    if (tools) tools.hidden = !S.total && !filterActive();
    var bar = document.getElementById("leads-filter-bar");
    if (bar) bar.hidden = !S.total && !filterActive() && !S.viewId;
  }

  // One primary action per screen: the engine download when it is needed, otherwise New search.
  function engineNeedsAction() {
    var engine = engineInfo();
    return !engine.ready && !engine.preparing && engine.available;
  }

  function emptyHero() {
    var engine = engineInfo();
    var canSearch = engine.available;
    return '<div class="card"><div class="lx-empty"><span class="lx-empty-icon">' + icon("map") + "</span><h3>" + esc(t("leads.emptyTitle")) + "</h3><p>" + esc(t("leads.emptyBody")) + "</p>" +
      (canSearch ? '<button class="button secondary" data-leads-action="new">' + icon("plus") + esc(t("leads.newJob")) + "</button>" : "") + "</div></div>";
  }

  // ---- ux20: header actions, quick search, next step, selection and campaign ----

  // One primary action: the engine download when needed, else Start a campaign once there are leads, else New search.
  function headerActions() {
    var places = Number(snapshot().stats.places) || 0;
    var engineFirst = engineNeedsAction();
    var campaign = places > 0
      ? '<button class="button ' + (engineFirst ? "secondary" : "primary") + '" data-leads-action="campaign" data-tip="' + esc(t("maps20.campaignTip")) + '">' + icon("campaigns") + esc(t("maps20.campaign")) + "</button>"
      : "";
    // New search stays secondary: the quick search bar right below is the way in.
    return '<button class="button secondary" data-leads-action="new">' + icon("plus") + esc(t("leads.newJob")) + "</button>" + campaign;
  }

  var PRESETS = ["dental", "restaurants", "realEstate", "carRepair", "coffee", "salons"];
  var CITY_HINTS = {
    en: ["Riyadh", "Jeddah", "Mecca", "Medina", "Dammam", "Khobar", "Taif", "Abha", "Buraidah", "Tabuk", "Dubai", "Abu Dhabi", "Kuwait City", "Doha", "Manama", "Muscat", "Cairo", "Amman"],
    ar: ["الرياض", "جدة", "مكة المكرمة", "المدينة المنورة", "الدمام", "الخبر", "الطائف", "أبها", "بريدة", "تبوك", "دبي", "أبوظبي", "مدينة الكويت", "الدوحة", "المنامة", "مسقط", "القاهرة", "عمّان"]
  };

  function quickCard() {
    var engine = engineInfo();
    if (!engine.available) return "";
    var cities = (CITY_HINTS[lang()] || CITY_HINTS.en).slice();
    ((S.facets && S.facets.cities) || []).forEach(function (item) { if (cities.indexOf(item.name) < 0) cities.push(item.name); });
    return '<section class="card m20-quick" aria-labelledby="m20-quick-title"><h2 class="sr-only" id="m20-quick-title">' + esc(t("maps20.quickTitle")) + "</h2>" +
      '<div class="m20-quick-row">' +
      '<label class="m20-field"><span class="m20-field-icon">' + icon("search") + '</span><span class="sr-only">' + esc(t("maps20.oneBoxLabel")) + "</span>" +
      '<input id="m20-what" type="text" dir="auto" maxlength="160" autocomplete="off" value="' + esc(S.quickWhat) + '" placeholder="' + esc(t("maps20.oneBox")) + '" aria-label="' + esc(t("maps20.oneBoxLabel")) + '" aria-describedby="m20-parse"></label>' +
      '<button class="button ' + (engineNeedsAction() || Number(snapshot().stats.places) > 0 ? "secondary" : "primary") + ' m20-go" data-leads-action="quick-search">' + icon("search") + esc(t("maps20.search")) + "</button>" +
      "</div>" +
      '<p class="m20-parse" id="m20-parse" aria-live="polite">' + esc(parseHint()) + "</p>" +
      '<details class="m20-where-more"' + (S.quickWhere ? " open" : "") + "><summary>" + esc(t("maps20.whereSeparate")) + "</summary>" +
      '<input id="m20-where" type="text" dir="auto" maxlength="80" autocomplete="off" list="m20-cities" value="' + esc(S.quickWhere) + '" placeholder="' + esc(t("maps20.wherePlaceholder")) + '" aria-label="' + esc(t("maps20.where")) + '">' +
      '<datalist id="m20-cities">' + cities.map(function (name) { return '<option value="' + esc(name) + '"></option>'; }).join("") + "</datalist></details>" +
      '<div class="m20-quick-foot"><div class="m20-presets" role="group" aria-label="' + esc(t("maps20.presets")) + '">' + icon("spark") +
      PRESETS.map(function (id) { return '<button type="button" class="m20-chip" data-leads-action="preset" data-preset="' + id + '">' + esc(t("maps20.preset." + id)) + "</button>"; }).join("") +
      '<button type="button" class="m20-link" data-leads-action="quick-more">' + esc(t("maps20.moreOptions")) + "</button></div>" +
      '<div class="m20-notes"><span class="m20-note">' + icon("check") + esc(t("maps20.noCopies")) + '</span><span class="m20-note">' + icon("info") + esc(t("maps20.kindsFlagged")) + "</span></div></div>" +
      "</section>";
  }

  // 1.0.24 (P1): one box. "dentists in Riyadh" is split by YAJES.leadQuery; the optional City field wins when filled.
  function quickParts() {
    var parsed = YAJES.leadQuery ? YAJES.leadQuery.parse(S.quickWhat) : { what: String(S.quickWhat || "").trim(), where: "" };
    var where = String(S.quickWhere || "").trim() || parsed.where;
    return { what: where && !String(S.quickWhere || "").trim() ? parsed.what : String(S.quickWhat || "").trim(), where: where };
  }

  function parseHint() {
    var parts = quickParts();
    if (!parts.what) return "";
    return parts.where ? t("maps20.parsed", { what: parts.what, where: parts.where }) : t("maps20.parsedNoCity", { what: parts.what });
  }

  function quickQuery() {
    var parts = quickParts();
    if (!parts.what) return "";
    return parts.where ? t("maps20.queryIn", { what: parts.what, where: parts.where }) : parts.what;
  }

  function readQuick() {
    var what = document.getElementById("m20-what");
    var where = document.getElementById("m20-where");
    if (what) S.quickWhat = what.value;
    if (where) S.quickWhere = where.value;
  }

  // Saves the typed search with the usual defaults (depth 10, results in the app language) and starts it.
  function quickSearch() {
    readQuick();
    var query = quickQuery();
    if (!query) {
      ui.toast(t("maps20.whatRequired"), "warning");
      var field = document.getElementById("m20-what");
      if (field) field.focus();
      return;
    }
    if (!engineInfo().available) {
      ui.toast(t("leads.engineUnavailableBody"), "error");
      return;
    }
    var payload = { id: "", name: query.slice(0, 80), queries: query, depth: 10, lang: lang(), email: false, daily: false };
    ui.bridge.send("maps-save-job", payload).then(function (data) {
      S.data = data.state || S.data;
      S.quickWhat = "";
      S.quickWhere = "";
      var host = document.getElementById("leads-quick-host");
      if (host) host.innerHTML = quickCard();
      renderLive();
      if (data.id) runJob(data.id);
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  function stepsCard() {
    return '<div class="card m20-steps"><h3>' + esc(t("maps20.stepsTitle")) + "</h3><ol>" +
      ["step1", "step2", "step3"].map(function (key, index) { return '<li><span class="m20-step-n">' + ui.num(index + 1) + "</span><span>" + esc(t("maps20." + key)) + "</span></li>"; }).join("") +
      "</ol></div>";
  }

  function finishedBanner() {
    var done = S.finished;
    if (!done) return "";
    var title = done.inserted > 0 ? t("maps20.finishedTitle", { name: done.name, count: ui.num(done.inserted) }) : t("maps20.finishedTitleNone", { name: done.name, count: ui.num(done.found) });
    return '<div class="card m20-next" role="status"><span class="m20-next-icon">' + icon("check") + "</span>" +
      '<div class="m20-next-copy"><strong><bdi>' + esc(title) + "</bdi></strong><p>" + esc(t("maps20.finishedBody")) + "</p></div>" +
      '<div class="m20-next-actions"><button class="button ghost small" data-leads-action="finished-dismiss">' + esc(t("maps20.dismiss")) + "</button>" +
      '<button class="button secondary small" data-leads-action="import-job" data-job="' + esc(done.jobId) + '">' + icon("contacts") + esc(t("leads.toContacts")) + "</button>" +
      '<button class="button primary small" data-keep-primary data-leads-action="campaign-job" data-job="' + esc(done.jobId) + '">' + icon("campaigns") + esc(t("maps20.campaignJob")) + "</button></div></div>";
  }

  function selectionBar() {
    var count = S.selCount;
    return '<div class="m20-selbar" id="leads-selbar"' + (count ? "" : " hidden") + ' role="region" aria-live="polite">' +
      '<span class="m20-selbar-count">' + icon("check") + "<strong>" + esc(count === 1 ? t("maps20.selectedOne") : t("maps20.selected", { count: ui.num(count) })) + "</strong></span>" +
      '<button type="button" class="button ghost small" data-leads-action="sel-clear">' + esc(t("maps20.clearSelection")) + "</button>" +
      '<span class="m20-selbar-end">' +
      '<button type="button" class="button secondary small" data-leads-action="sel-list">' + icon("bookmark") + esc(t("maps20.saveList")) + "</button>" +
      '<button type="button" class="button primary small" data-keep-primary data-leads-action="sel-campaign" title="' + esc(t("maps20.campaignSelected")) + '">' + icon("send") + esc(t("leads.sendSelected")) + "</button>" +
      "</span></div>";
  }

  function updateSelection() {
    var bar = document.getElementById("leads-selbar");
    if (bar) bar.outerHTML = selectionBar();
  }

  function toggleSelect(index, on) {
    var row = rowAt(index);
    if (!row || !row.key) return;
    if (on && !S.selected[row.key]) { S.selected[row.key] = row; S.selCount++; }
    if (!on && S.selected[row.key]) { delete S.selected[row.key]; S.selCount--; }
    var tr = document.querySelector('[data-leads-row="' + index + '"]');
    if (tr) tr.classList.toggle("m20-picked", !!on);
    updateSelection();
  }

  function clearSelection() {
    S.selected = {};
    S.selCount = 0;
    document.querySelectorAll("[data-leads-select]").forEach(function (box) { box.checked = false; });
    document.querySelectorAll("tr.m20-picked").forEach(function (tr) { tr.classList.remove("m20-picked"); });
    updateSelection();
  }

  function render() {
    ensureStyle();
    S.renderedLang = lang();
    var snap = snapshot();
    var empty = S.loaded && !snap.jobs.length && !Number(snap.stats.places) && !S.query;
    var hasResults = S.total > 0 || filterActive() || Number(snap.stats.places) > 0;
    var headActions = '<span class="m20-head-actions" id="leads-head-actions">' + headerActions() + "</span>";
    // 1.0.21: compact order: one-line Maps search, a one-line summary, then the leads table (search, filters, bulk
    // select and send inline); the searches and the (foldable) map sit side by side under the table.
    return '<div class="page m20-page x21-leads">' +
      (typeof ui.audienceHeader === "function"
        ? ui.audienceHeader("leads", "leads.title", "leads.subtitle", headActions) + '<div class="toolbar aud-toolbar"><div class="toolbar-left">' + ui.audienceTabs("leads") + "</div></div>"
        : ui.header("leads.title", "leads.subtitle", headActions)) +
      '<div id="leads-engine">' + engineCard() + "</div>" +
      '<div id="leads-quick-host">' + quickCard() + "</div>" +
      (empty ? '<div id="leads-body">' + (engineInfo().available ? stepsCard() : emptyHero()) + "</div>" :
        '<div id="leads-body"><div class="card lx-summary m20-summary" id="leads-stats">' + summary(snap) + "</div>" +
        '<div id="leads-next-host">' + finishedBanner() + "</div>" +
        '<div class="lx-section x21-leads-results"><h2 class="sr-only">' + esc(t("leads.resultsTitle")) + "</h2>" +
        '<div class="lx-toolbar x21-leads-bar" id="leads-results-tools"' + (hasResults ? "" : " hidden") + ">" +
        '<label class="search-field">' + icon("search") + '<input id="leads-results-search" type="search" value="' + esc(S.query) + '" placeholder="' + esc(t("leads.resultsSearch")) + '" autocomplete="off"></label>' +
        '<div class="cp-bar x21-leads-filters" id="leads-filter-bar"' + (hasResults ? "" : " hidden") + ">" + filterBarInner() + "</div>" +
        '<span class="x21-leads-bar-end">' +
        '<button class="button ghost small icon-only" data-leads-action="map-jump" data-tip="' + esc(t("lmap.title")) + '" aria-label="' + esc(t("leads.mapJump")) + '">' + icon("map") + "</button>" +
        '<button class="button secondary small icon-only" data-leads-action="to-contacts" data-tip="' + esc(t("leads.toContacts")) + " — " + esc(t("leads.toContactsTip")) + '" aria-label="' + esc(t("leads.toContacts")) + '">' + icon("contacts") + "</button>" +
        '<button class="button secondary small" data-leads-action="export" aria-haspopup="menu" aria-expanded="false">' + icon("download") + esc(t("leads.export")) + svg("chevronDown") + "</button>" +
        "</span></div></div>" +
        selectionBar() +
        '<div id="leads-results">' + resultsTable() + "</div>" +
        '<div class="x21-leads-below">' +
        '<div id="leads-jobs-host">' + jobsSection(snap) + "</div>" +
        '<div id="leads-map-host">' + mapCard() + "</div>" +
        "</div></div>") +
      "</div>";
  }

  function renderLive() {
    if (!onPage()) return;
    var body = document.getElementById("leads-body");
    var snap = snapshot();
    var empty = !snap.jobs.length && !Number(snap.stats.places) && !S.query;
    var wasEmpty = body && !document.getElementById("leads-stats");
    if (!body || empty !== wasEmpty) {
      ui.render();
      return;
    }
    updateEngine();
    if (empty) return;
    var stats = document.getElementById("leads-stats");
    var active = document.activeElement;
    if (stats && !(active && stats.contains(active) && active.id === "leads-schedule-time")) {
      stats.innerHTML = summary(snap);
      bindSchedule();
    }
    var next = document.getElementById("leads-next-host");
    if (next) next.innerHTML = finishedBanner();
    var jobs = document.getElementById("leads-jobs-host");
    if (jobs) jobs.innerHTML = jobsSection(snap);
    var mapHost = document.getElementById("leads-map-host");
    if (mapHost && !document.getElementById("leads-map-card")) {
      var card = mapCard(false);
      if (card) {
        mapHost.innerHTML = card;
        mountMap();
      }
    }
    var tools = document.getElementById("leads-results-tools");
    if (tools) tools.hidden = !(S.total > 0 || filterActive() || Number(snap.stats.places) > 0);
  }

  function onPage() {
    return location.hash.replace(/^#/, "") === "leads" && !!document.getElementById("leads-engine");
  }

  function bind() {
    loadState(false);
    if (!S.resultsLoaded && !S.resultsLoading) loadResults();
    else mountList();
    bindViews();
    mountMap();
    var search = document.getElementById("leads-results-search");
    if (search) {
      search.addEventListener("input", function () {
        S.query = search.value.trim();
        clearTimeout(S.searchTimer);
        S.searchTimer = setTimeout(function () {
          S.offset = 0;
          S.scrollTop = 0;
          loadResults();
          if (!S.liveJob) loadMapPoints();
        }, 300);
      });
    }
    bindSchedule();
  }

  function bindSchedule() {
    var enabled = document.getElementById("leads-schedule-enabled");
    var time = document.getElementById("leads-schedule-time");
    var save = function () {
      if (time) time.disabled = !(enabled && enabled.checked);
      ui.bridge.send("maps-schedule-set", { enabled: !!(enabled && enabled.checked), time: (time && time.value) || "09:00" }).then(function (data) {
        S.data = data.state || S.data;
        var schedule = snapshot().schedule;
        ui.toast(schedule.enabled ? t("leads.dailyOn", { time: schedule.time }) : t("leads.dailyOff"), "success");
      }).catch(function (error) {
        ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
        renderLive();
      });
    };
    if (enabled) enabled.addEventListener("change", save);
    if (time) time.addEventListener("change", save);
  }

  // State pushes (contacts changed, connection) do not need a redraw here; a language change does.
  function onState() {
    if (lang() !== S.renderedLang) ui.render();
  }

  // ---- New / edit search ----

  function openJobModal(job) {
    var body = ui.showModal(job ? t("leads.editTitle") : t("leads.newTitle"), t("leads.formHint"), [
      { label: t("modal.cancel") },
      { label: job ? t("leads.save") : t("leads.startSearch"), kind: "primary", onClick: function (element) { return saveJob(element, job); } }
    ]);
    var language = job ? job.lang : lang();
    body.classList.add("lx-form");
    body.innerHTML =
      '<label class="field"><span>' + esc(t("leads.formQueries")) + '</span><textarea id="leads-job-queries" rows="3" dir="auto" placeholder="' + esc(t("leads.formQueriesPlaceholder")) + '">' + esc(job ? job.queries : "") + "</textarea></label>" +
      autoFields(job) +
      '<details class="advanced-box"><summary>' + esc(t("leads.formAdvanced")) + "</summary>" +
      '<div class="field-grid">' +
      '<label class="field"><span>' + esc(t("leads.formName")) + '</span><input id="leads-job-name" type="text" maxlength="80" dir="auto" placeholder="' + esc(t("leads.formNamePlaceholder")) + '" value="' + esc(job ? job.name : "") + '"></label>' +
      '<label class="field"><span>' + esc(t("leads.formLang")) + '</span><select id="leads-job-lang"><option value="ar"' + (language === "ar" ? " selected" : "") + '>العربية</option><option value="en"' + (language !== "ar" ? " selected" : "") + ">English</option></select></label>" +
      "</div>" +
      '<label class="field mt-12"><span>' + esc(t("leads.formDepth")) + '</span><input id="leads-job-depth" type="number" min="1" max="200" step="1" value="' + (job ? Number(job.depth) || 10 : 10) + '" style="max-width:120px"></label>' +
      '<p class="lx-hint">' + esc(t("leads.formDepthHint")) + "</p>" +
      '<label class="check-row"><input id="leads-job-daily" type="checkbox"' + (job && job.daily ? " checked" : "") + "><span>" + esc(t("leads.formDaily")) + "</span></label>" +
      '<label class="check-row"><input id="leads-job-email" type="checkbox"' + (job && job.email ? " checked" : "") + "><span>" + esc(t("leads.formEmail")) + "</span></label>" +
      "</details>";
    bindAutoFields(body, job);
    var queries = body.querySelector("#leads-job-queries");
    if (queries) {
      queries.focus();
      queries.addEventListener("keydown", function (event) {
        if (event.key === "Enter" && (event.ctrlKey || event.metaKey)) {
          event.preventDefault();
          var primary = body.closest(".modal").querySelector(".modal-actions .button.primary");
          if (primary) primary.click();
        }
      });
    }
  }

  function autoFields(job) {
    var entry = autoInfo(job);
    var on = !!entry;
    return '<div class="la-box">' +
      '<label class="check-row"><input id="leads-job-auto" type="checkbox"' + (on ? " checked" : "") + "><span><strong>" + esc(t("la.toggle")) + "</strong></span></label>" +
      '<p class="lx-hint">' + esc(t("la.hint")) + "</p>" +
      '<label class="field la-list"' + (on ? "" : ' hidden style="display:none"') + '><span>' + esc(t("la.list")) + '</span><input id="leads-job-auto-list" type="text" maxlength="60" dir="auto" list="leads-auto-lists" placeholder="' + esc(t("la.listPlaceholder")) + '" value="' + esc(entry ? entry.list || "" : "") + '"><datalist id="leads-auto-lists"></datalist></label>' +
      "</div>";
  }

  function bindAutoFields(body, job) {
    var box = body.querySelector("#leads-job-auto");
    var wrap = body.querySelector(".la-list");
    var input = body.querySelector("#leads-job-auto-list");
    if (!box || !wrap) return;
    box.addEventListener("change", function () {
      wrap.hidden = !box.checked;
      wrap.style.display = box.checked ? "" : "none";
      if (box.checked && input && !input.value) {
        var queries = body.querySelector("#leads-job-queries");
        var first = queries ? String(queries.value || "").split("\n")[0].trim() : "";
        input.value = (job && job.name) || first.slice(0, 60);
      }
    });
    ui.bridge.send("audience.state", {}, 30000).then(function (data) {
      var list = body.querySelector("#leads-auto-lists");
      if (!list) return;
      list.innerHTML = ((data && data.lists) || []).filter(function (item) { return !item.rule; }).map(function (item) { return '<option value="' + esc(item.name) + '"></option>'; }).join("");
    }).catch(function () { /* a new list name still works */ });
  }

  function saveJob(element, job) {
    var value = function (id) {
      var input = element.querySelector("#" + id);
      return input ? input.value : "";
    };
    var checked = function (id) {
      var input = element.querySelector("#" + id);
      return !!(input && input.checked);
    };
    var queries = value("leads-job-queries").split("\n").map(function (line) { return line.trim(); }).filter(Boolean);
    if (!queries.length) {
      ui.toast(t("leads.queriesRequired"), "warning");
      var area = element.querySelector("#leads-job-queries");
      if (area) area.focus();
      return false;
    }
    var depth = Number(String(value("leads-job-depth")).replace(/[٠-٩]/g, function (d) { return "٠١٢٣٤٥٦٧٨٩".indexOf(d); }));
    var payload = {
      id: job ? job.id : "",
      name: value("leads-job-name").trim() || queries[0].slice(0, 80),
      queries: queries.join("\n"),
      depth: depth >= 1 && depth <= 200 ? Math.round(depth) : 10,
      lang: value("leads-job-lang") || lang(),
      email: checked("leads-job-email"),
      daily: checked("leads-job-daily") || checked("leads-job-auto"),
      autoAdd: checked("leads-job-auto"),
      autoList: value("leads-job-auto-list").trim()
    };
    ui.bridge.send("maps-save-job", payload).then(function (data) {
      S.data = data.state || S.data;
      renderLive();
      if (data.note) ui.toast(data.note, "warning");
      if (job) {
        ui.toast(t("leads.saved"), "success");
        return;
      }
      if (data.id) runJob(data.id);
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
    return true;
  }

  function findJob(id) {
    return snapshot().jobs.filter(function (item) { return item.id === id; })[0];
  }

  function runJob(id) {
    if (!engineInfo().available) {
      ui.toast(t("leads.engineUnavailableBody"), "error");
      return;
    }
    ui.bridge.send("maps-start", { id: id }).then(function (data) {
      if (data.state) S.data = data.state;
      renderLive();
      ui.toast(data.resumed ? t("leads.resumedToast") : t("leads.startedToast"), "success");
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  // ---- Lead actions ----

  function rowAt(index) {
    return S.rows[Number(index)] || null;
  }

  function openChat(row) {
    var phone = phoneText(row);
    if (!phone) return;
    ui.bridge.send("numbers.parse", { text: phone }).then(function (data) {
      var first = data && Array.isArray(data.numbers) && data.numbers[0];
      if (!first || !/^\d{8,15}$/.test(first.number)) {
        ui.toast(t("leads.noWhatsApp"), "warning");
        return;
      }
      openChatComposer(first.number, row.title || "", first.kind || row.phoneKind || "");
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }
  // WhatsApp from a lead stays in the app: a message box that sends through the connected account, or the chat
  // opened in the app's own WhatsApp window. Without a connection it says so, with one button to connect.
  function whatsAppConnected() {
    var state = typeof ui.state === "function" ? ui.state() : null;
    return !!(state && (state.connection === "connected" || (state.connection === undefined && state.connected)));
  }
  function runAppAction(action) {
    var proxy = document.createElement("button");
    proxy.setAttribute("data-action", action);
    proxy.hidden = true;
    document.body.appendChild(proxy);
    proxy.click();
    proxy.remove();
  }
  function openChatComposer(number, name, kind) {
    var title = name ? t("lmap.chatTitle", { name: name }) : t("lmap.chatTitleNoName");
    var to = '<div class="lmap-chat-to">' + SVG.whatsapp.replace('class="lx-wa"', "") + "<div><strong><bdi>" + esc(name || ("+" + number)) + "</bdi></strong><bdi>+" + esc(number) + "</bdi></div></div>";
    if (!whatsAppConnected()) {
      var notice = ui.showModal(title, "", [
        { label: t("modal.cancel") },
        { label: t("lmap.connect"), kind: "primary", onClick: function () { setTimeout(function () { runAppAction("connect"); }, 0); return true; } }
      ]);
      notice.innerHTML = '<div class="lmap-chat">' + to + '<div class="lmap-connect" role="alert">' + icon("plug") +
        "<div><strong>" + esc(t("lmap.notConnectedTitle")) + "</strong><p>" + esc(t("lmap.notConnectedBody")) + "</p></div></div></div>";
      return;
    }
    var body = ui.showModal(title, t("lmap.chatHint"), [
      { label: t("lmap.chatOpen"), onClick: function () {
        ui.bridge.send("maps-chat-open", { number: number }).then(function () {
          ui.toast(t("lmap.chatOpened"), "success");
        }).catch(function (error) { chatError(error, number, name); });
        return true;
      } },
      { label: t("lmap.chatSend"), kind: "primary", onClick: function (element) {
        var area = element.querySelector("#lmap-chat-text");
        var text = area ? area.value.trim() : "";
        if (!text) {
          ui.toast(t("lmap.chatEmpty"), "warning");
          if (area) area.focus();
          return false;
        }
        ui.toast(t("lmap.chatSending"), "info");
        ui.bridge.send("maps-chat-send", { number: number, text: text, name: name }, 120000).then(function () {
          ui.toast(t("lmap.chatSent"), "success");
        }).catch(function (error) { chatError(error, number, name, text); });
        return true;
      } }
    ], { wide: true });
    var flag = kind === "landline" || kind === "service" || kind === "invalid" ? '<div class="lmap-kind" role="note">' + icon("alert") + "<span>" + esc(t("leads.kindTip." + kind)) + "</span></div>" : "";
    body.innerHTML = '<div class="lmap-chat">' + to + flag + '<textarea id="lmap-chat-text" rows="5" dir="auto" placeholder="' + esc(t("lmap.chatPlaceholder")) + '"></textarea></div>';
    var area = body.querySelector("#lmap-chat-text");
    if (area) {
      area.focus();
      area.addEventListener("keydown", function (event) {
        if (event.key === "Enter" && (event.ctrlKey || event.metaKey)) {
          event.preventDefault();
          var primary = body.closest(".modal").querySelector(".modal-actions .button.primary");
          if (primary) primary.click();
        }
      });
    }
  }
  function chatError(error, number, name, text) {
    var message = window.YAJES.ui.plainError(error && error.message);
    // The connection dropped between opening the box and sending: show the connect step instead of a bare error.
    if (!whatsAppConnected()) {
      openChatComposer(number, name);
      return;
    }
    ui.toast(message, "error");
    if (text) {
      openChatComposer(number, name);
      var area = document.getElementById("lmap-chat-text");
      if (area) area.value = text;
    }
  }

  function copyText(text) {
    var done = function () { ui.toast(t("leads.copied"), "success"); };
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).then(done).catch(function () { legacyCopy(text) && done(); });
    } else if (legacyCopy(text)) {
      done();
    }
  }

  function legacyCopy(text) {
    var area = document.createElement("textarea");
    area.value = text;
    area.setAttribute("readonly", "");
    area.style.position = "fixed";
    area.style.opacity = "0";
    document.body.appendChild(area);
    area.select();
    var ok = false;
    try { ok = document.execCommand("copy"); } catch (error) { ok = false; }
    area.remove();
    return ok;
  }

  function addOne(row) {
    var phone = phoneText(row);
    if (!phone) return;
    ui.bridge.send("paste-contacts", { text: phone + "\t" + (row.title || "") }).then(function (data) {
      if (Number(data.added) > 0) ui.toast(t("leads.addedOne"), "success");
      else if (Number(data.existing) > 0 || Number(data.duplicates) > 0) ui.toast(t("leads.alreadyContact"), "info");
      else ui.toast(t("leads.noWhatsApp"), "warning");
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  // ---- Layers (drawer, menu): Esc and a click outside close them ----

  function asLayer(element, backdrop, trigger, onClose) {
    if (typeof ui.layer === "function") {
      return ui.layer(element, { backdrop: backdrop || null, trigger: trigger || null, onClose: onClose });
    }
    var closed = false;
    var focusBefore = document.activeElement;
    var keydown = function (event) {
      if (event.key !== "Escape" || document.querySelector(".modal-layer.open")) return;
      event.preventDefault();
      event.stopPropagation();
      close("escape");
    };
    var pointer = function (event) {
      if (document.querySelector(".modal-layer.open")) return;
      if (backdrop ? event.target === backdrop : !(element.contains(event.target) || (trigger && trigger.contains(event.target)))) close("outside");
    };
    function close(reason) {
      if (closed) return;
      closed = true;
      document.removeEventListener("keydown", keydown, true);
      document.removeEventListener("pointerdown", pointer, true);
      onClose(reason || "close");
      if (reason !== "outside" && focusBefore && document.contains(focusBefore)) {
        try { focusBefore.focus(); } catch (error) { }
      }
    }
    document.addEventListener("keydown", keydown, true);
    document.addEventListener("pointerdown", pointer, true);
    return close;
  }

  function closeDrawer() {
    if (S.drawerClose) S.drawerClose("close");
  }

  function openDrawer(index) {
    var row = rowAt(index);
    if (!row) return;
    closeDrawer();
    var phone = phoneText(row);
    var site = websiteUrl(row.website);
    var maps = /^https:\/\/(www\.)?google\.[a-z.]+\/maps/i.test(String(row.link || "")) ? row.link : "";
    var googleState = typeof ui.google === "function" ? ui.google() : null;
    var detail = function (label, value) {
      return value ? "<div><dt>" + esc(label) + "</dt><dd>" + value + "</dd></div>" : "";
    };
    var emails = String(row.emails || "").split(/[,;\s]+/).filter(function (item) { return /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(item); });
    var runs = Number(row.seenRuns) || 0;
    var layer = document.createElement("div");
    layer.className = "lx-drawer-layer";
    layer.innerHTML = '<aside class="lx-drawer" role="dialog" aria-modal="true" aria-labelledby="lx-drawer-title">' +
      '<div class="lx-drawer-head"><span class="lx-avatar" aria-hidden="true">' + esc(initial(row.title)) + "</span>" +
      '<div class="lx-drawer-title"><h3 id="lx-drawer-title"><bdi>' + esc(row.title || "") + "</bdi></h3>" + (row.category ? "<p><bdi>" + esc(row.category) + "</bdi></p>" : "") +
      (Number(String(row.rating || "").replace(",", ".")) ? ratingHtml(row, true) : "") + "</div>" +
      '<button class="lx-icon-btn" data-drawer="close" aria-label="' + esc(t("leads.close")) + '">' + icon("x") + "</button></div>" +
      '<div class="lx-drawer-actions">' +
      '<button class="lx-action wa" data-drawer="chat"' + (phone ? "" : " disabled") + ">" + SVG.whatsapp + "<span>" + esc(t("leads.openChat")) + "</span></button>" +
      '<button class="lx-action" data-drawer="copy"' + (phone ? "" : " disabled") + ">" + svg("copy") + "<span>" + esc(t("leads.copyNumber")) + "</span></button>" +
      (site ? '<a class="lx-action" href="' + esc(site) + '" target="_blank" rel="noopener noreferrer">' + svg("globe") + "<span>" + esc(t("leads.openWebsite")) + "</span></a>"
        : '<button class="lx-action" disabled>' + svg("globe") + "<span>" + esc(t("leads.openWebsite")) + "</span></button>") +
      (maps ? '<a class="lx-action" href="' + esc(maps) + '" target="_blank" rel="noopener noreferrer">' + svg("pin") + "<span>" + esc(t("leads.openMaps")) + "</span></a>"
        : '<button class="lx-action" disabled>' + svg("pin") + "<span>" + esc(t("leads.openMaps")) + "</span></button>") +
      "</div>" +
      '<div class="lx-drawer-body"><dl class="lx-dl">' +
      detail(t("leads.dPhone"), phone ? '<bdi dir="ltr">' + esc(phone) + "</bdi>" + kindBadge(row.phoneKind) : "") +
      detail(t("leads.dWebsite"), site ? '<a href="' + esc(site) + '" target="_blank" rel="noopener noreferrer" dir="ltr">' + esc(websiteLabel(row.website)) + "</a>" : "") +
      detail(t("leads.dEmails"), emails.map(function (mail) { return '<bdi dir="ltr">' + esc(mail) + "</bdi>"; }).join("<br>")) +
      detail(t("leads.dAddress"), row.address ? "<bdi>" + esc(row.address) + "</bdi>" : "") +
      detail(t("leads.dFirstSeen"), esc(formatDay(row.firstSeen))) +
      detail(t("leads.dLastSeen"), esc(formatDay(row.lastSeen))) +
      detail(t("leads.dSeenRuns"), runs ? esc(plural(runs, "leads.dSeenRunsOne", "leads.dSeenRunsValue")) : "") +
      "</dl></div>" +
      '<div class="lx-drawer-foot">' +
      '<button class="button primary" data-drawer="add"' + (phone ? "" : " disabled") + ">" + icon("contacts") + esc(t("leads.addOne")) + "</button>" +
      (phone && googleState && googleState.connected ? '<button class="button secondary" data-action="google-follow" data-name="' + esc(row.title || "") + '" data-phone="' + esc(phone) + '">' + icon("clock") + esc(t("leads.followUp")) + "</button>" : "") +
      "</div></aside>";
    document.body.appendChild(layer);
    var drawer = layer.querySelector(".lx-drawer");
    S.drawerClose = asLayer(drawer, layer, null, function () {
      S.drawerClose = null;
      layer.remove();
    });
    layer.addEventListener("click", function (event) {
      if (event.target === layer) {
        closeDrawer();
        return;
      }
      var button = event.target.closest("[data-drawer]");
      if (!button) return;
      var action = button.getAttribute("data-drawer");
      if (action === "close") closeDrawer();
      else if (action === "chat") openChat(row);
      else if (action === "copy") copyText(phone);
      else if (action === "add") addOne(row);
    });
    var focus = drawer.querySelector('[data-drawer="chat"]:not([disabled])') || drawer.querySelector('[data-drawer="close"]');
    if (focus) focus.focus();
  }

  function openExportMenu(trigger) {
    if (S.menuClose) {
      S.menuClose("toggle");
      return;
    }
    var menu = document.createElement("div");
    menu.className = "lx-menu";
    menu.setAttribute("role", "menu");
    var item = function (action, iconHtml, title, desc) {
      return '<button role="menuitem" data-export="' + action + '"><span class="lx-menu-icon">' + iconHtml + '</span><span class="lx-menu-copy"><strong>' + esc(title) + "</strong><small>" + esc(desc) + "</small></span></button>";
    };
    menu.innerHTML = item("csv", svg("file"), t("leads.exportCsv"), t("leads.exportCsvDesc")) +
      item("sheets", svg("sheet"), t("leads.exportSheets"), t("leads.exportSheetsDesc")) +
      item("contacts", icon("contacts"), t("leads.exportContacts"), t("leads.exportContactsDesc"));
    document.body.appendChild(menu);
    var box = trigger.getBoundingClientRect();
    var rtl = document.documentElement.dir === "rtl";
    var width = menu.offsetWidth;
    var left = rtl ? box.left : box.right - width;
    menu.style.left = Math.max(8, Math.min(left, window.innerWidth - width - 8)) + "px";
    var top = box.bottom + 6;
    if (top + menu.offsetHeight > window.innerHeight - 8) top = Math.max(8, box.top - menu.offsetHeight - 6);
    menu.style.top = top + "px";
    trigger.setAttribute("aria-expanded", "true");
    S.menuClose = asLayer(menu, null, trigger, function () {
      S.menuClose = null;
      trigger.setAttribute("aria-expanded", "false");
      menu.remove();
    });
    menu.addEventListener("click", function (event) {
      var button = event.target.closest("[data-export]");
      if (!button) return;
      var kind = button.getAttribute("data-export");
      if (S.menuClose) S.menuClose("select");
      exportLeads(kind);
    });
    menu.addEventListener("keydown", function (event) {
      if (event.key !== "ArrowDown" && event.key !== "ArrowUp") return;
      var items = Array.prototype.slice.call(menu.querySelectorAll("button"));
      var index = items.indexOf(document.activeElement);
      event.preventDefault();
      items[(index + (event.key === "ArrowDown" ? 1 : items.length - 1)) % items.length].focus();
    });
    var first = menu.querySelector("button");
    if (first) first.focus();
  }

  function exportLeads(kind) {
    if (kind === "csv") {
      var activeView = S.viewId && YAJES.savedViews ? YAJES.savedViews.find("leads", S.viewId) : null;
      var request = S.exportJob ? ui.bridge.send("maps-export", { q: "", jobId: S.exportJob }, 300000)
        : ui.bridge.send("leads-view.export", { filter: filterPayload(), name: activeView ? activeView.name : "" }, 300000);
      request.then(function (data) {
        if (data && data.cancelled) return;
        ui.toast(t("leads.exported", { count: ui.num((data && data.count) || 0) }), "success");
      }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
      return;
    }
    // Google Sheets / Contacts go through the shared Google flow (sign-in check, progress, summary).
    var proxy = document.createElement("button");
    proxy.setAttribute("data-action", kind === "sheets" ? "google-sheets-leads" : "google-save-leads");
    proxy.hidden = true;
    document.body.appendChild(proxy);
    proxy.click();
    proxy.remove();
  }

  // ---- ux20: campaign (or list) from leads ----
  // The leads are read in pages (leads-view.rows for the list as filtered, maps-results for one search), sorted by
  // the 1.0.19 phone kind, saved with audience.list-from-text (new numbers also join the contacts) and selected in
  // the Campaigns launch panel. Landlines / toll-free are left out unless the user ticks them in.

  function digitsKey(phone) {
    return String(phone || "").replace(/[٠-٩]/g, function (d) { return String(d.charCodeAt(0) - 0x0660); }).replace(/\D/g, "").replace(/^00/, "");
  }

  function collectLeads(source, progress) {
    if (source.kind === "selection") {
      return Promise.resolve(Object.keys(S.selected).map(function (key) { return S.selected[key]; }));
    }
    var out = [];
    var size = source.kind === "job" ? 200 : 500;
    function page(offset) {
      var request = source.kind === "job"
        ? ui.bridge.send("maps-results", { q: "", jobId: source.jobId, offset: offset, limit: size }, 120000)
        : ui.bridge.send("leads-view.rows", { filter: filterPayload(), offset: offset, limit: size }, 120000);
      return request.then(function (data) {
        var rows = (data && Array.isArray(data.rows)) ? data.rows : [];
        out = out.concat(rows);
        var total = Number(data && data.total) || 0;
        if (progress) progress(out.length, total);
        if (rows.length && out.length < total && out.length < 100000) return page(offset + rows.length);
        return out;
      });
    }
    return page(0);
  }

  function analyzeLeads(rows) {
    var a = { total: rows.length, ok: [], fixed: [], invalid: 0, noPhone: 0, repeats: 0, contacted: 0 };
    var seen = {};
    rows.forEach(function (row) {
      var phone = phoneText(row);
      if (!phone) { a.noPhone++; return; }
      var key = digitsKey(phone);
      if (key.length < 6) { a.invalid++; return; }
      if (seen[key]) { a.repeats++; return; }
      seen[key] = true;
      var kind = String(row.phoneKind || "");
      if (kind === "invalid") { a.invalid++; return; }
      var item = { phone: phone, name: String(row.title || ""), contacted: !!row.contacted };
      if (kind === "landline" || kind === "service") a.fixed.push(item); else a.ok.push(item);
    });
    a.contacted = a.ok.concat(a.fixed).filter(function (item) { return item.contacted; }).length;
    return a;
  }

  function chosenLeads(a, body) {
    var fixed = body.querySelector("#m20-include-fixed");
    var skip = body.querySelector("#m20-skip-contacted");
    var list = a.ok.concat(fixed && fixed.checked ? a.fixed : []);
    if (skip && skip.checked) list = list.filter(function (item) { return !item.contacted; });
    return list;
  }

  // Names go next to the number; long digit runs are taken out so a name is never read as a second number.
  function listText(items) {
    return items.map(function (item) {
      var name = item.name.replace(/[\t\r\n]+/g, " ").replace(/[0-9٠-٩][0-9٠-٩\s\-]{4,}[0-9٠-٩]/g, "").trim();
      return item.phone + (name ? "\t" + name : "");
    }).join("\n");
  }

  function defaultListName(source) {
    var base = source.name || S.query || t("maps20.listDefault");
    var stamp = "";
    try { stamp = ui.formatDate ? ui.formatDate(new Date(), "dateTime") : new Date().toLocaleString(); } catch (error) { stamp = ""; }
    stamp = String(stamp || "").replace(/[\u200e\u200f\u2066-\u2069]/g, "");
    return (base + (stamp ? " · " + stamp : "")).slice(0, 80);
  }

  function openCampaignDialog(source, listOnly) {
    var state = { analysis: null, busy: false };
    var actions = [{ label: t("modal.cancel") }];
    if (!listOnly) actions.push({ label: t("maps20.saveOnly"), onClick: function (body) { return submit(body, false); } });
    actions.push({ label: listOnly ? t("maps20.saveList") : t("maps20.campaign"), kind: "primary", onClick: function (body) { return submit(body, !listOnly); } });
    var body = ui.showModal(t(listOnly ? "maps20.dlgTitleList" : "maps20.dlgTitle"), t("maps20.dlgSub"), actions);
    body.classList.add("m20-dlg");
    var primary = function () { var modal = body.closest(".modal"); return modal ? modal.querySelector(".modal-actions .button.primary") : null; };
    var setButtons = function (enabled) {
      var modal = body.closest(".modal");
      if (!modal) return;
      modal.querySelectorAll(".modal-actions .button").forEach(function (button, index) { if (index > 0) button.disabled = !enabled; });
    };
    body.innerHTML = '<div class="m20-dlg-wait"><span class="spinner"></span><span id="m20-dlg-progress">' + esc(t("maps20.checking", { count: "" })) + "</span></div>";
    setButtons(false);

    function refresh() {
      var a = state.analysis;
      var count = chosenLeads(a, body).length;
      var big = body.querySelector("#m20-dlg-count");
      if (big) big.textContent = ui.num(count);
      var caption = body.querySelector("#m20-dlg-caption");
      if (caption) caption.textContent = count === 1 ? t("maps20.readyOne") : t("maps20.ready");
      var empty = body.querySelector("#m20-dlg-empty");
      if (empty) {
        empty.hidden = count > 0;
        empty.textContent = a.fixed.length && !count ? t("maps20.nothingFixed") : t("maps20.nothing");
      }
      var button = primary();
      if (button && !listOnly) button.textContent = t("maps20.openCampaign", { count: ui.num(count) });
      setButtons(count > 0 && !state.busy);
    }

    function paint(a) {
      var from = source.kind === "selection" ? t("maps20.fromSelection", { count: ui.num(a.total) })
        : source.kind === "job" ? t("maps20.fromJob", { count: ui.num(a.total), name: source.name || "" })
        : t("maps20.fromFilter", { count: ui.num(a.total) });
      var chips = [];
      if (a.fixed.length) chips.push('<span class="m20-pill warn">' + esc(t("maps20.fixed", { count: ui.num(a.fixed.length) })) + "</span>");
      if (a.invalid) chips.push('<span class="m20-pill bad">' + esc(t("maps20.invalid", { count: ui.num(a.invalid) })) + "</span>");
      if (a.noPhone) chips.push('<span class="m20-pill">' + esc(t("maps20.noPhone", { count: ui.num(a.noPhone) })) + "</span>");
      if (a.repeats) chips.push('<span class="m20-pill">' + esc(t("maps20.repeats", { count: ui.num(a.repeats) })) + "</span>");
      body.innerHTML =
        '<div class="m20-dlg-hero"><span class="m20-dlg-icon">' + SVG.whatsapp + '</span><div><strong id="m20-dlg-count">0</strong><span id="m20-dlg-caption"></span><small><bdi>' + esc(from) + "</bdi></small></div></div>" +
        (chips.length ? '<div class="m20-pills">' + chips.join("") + "</div>" : "") +
        (a.fixed.length ? '<label class="check-row"><input type="checkbox" id="m20-include-fixed"><span>' + esc(t("maps20.includeFixed", { count: ui.num(a.fixed.length) })) + "</span></label>" : "") +
        (a.contacted ? '<label class="check-row"><input type="checkbox" id="m20-skip-contacted"><span>' + esc(t("maps20.skipContacted", { count: ui.num(a.contacted) })) + "</span></label>" : "") +
        '<p class="m20-dlg-empty notice warning" id="m20-dlg-empty" hidden></p>' +
        '<label class="field mt-12"><span>' + esc(t("maps20.listName")) + '</span><input id="m20-list-name" type="text" maxlength="80" dir="auto" value="' + esc(defaultListName(source)) + '"></label>';
      body.querySelectorAll("input[type=checkbox]").forEach(function (box) { box.addEventListener("change", refresh); });
      refresh();
    }

    function submit(element, toCampaign) {
      var a = state.analysis;
      if (!a || state.busy) return false;
      var items = chosenLeads(a, element);
      if (!items.length) return false;
      var nameInput = element.querySelector("#m20-list-name");
      var name = String(nameInput ? nameInput.value : "").trim();
      if (!name) {
        ui.toast(t("maps20.nameRequired"), "warning");
        if (nameInput) nameInput.focus();
        return false;
      }
      state.busy = true;
      setButtons(false);
      ui.bridge.send("audience.list-from-text", { name: name, text: listText(items) }, 120000).then(function (data) {
        state.busy = false;
        var count = Number(data && data.count) || items.length;
        var added = Number(data && data.addedToContacts) || 0;
        ui.closeModal();
        var savedText = added ? t("maps20.listSavedNew", { name: name, count: ui.num(count), added: ui.num(added) }) : t("maps20.listSaved", { name: name, count: ui.num(count) });
        if (!toCampaign) ui.toast(savedText, "success");
        if (source.kind === "selection") clearSelection();
        var selection = { mode: "pick", lists: [data.id], add: [], remove: [] };
        var picker = YAJES.audiencePicker;
        if (!toCampaign) { if (picker && picker.reload) picker.reload(); return; }
        ui.bridge.send("audience.last-save", { kind: "contacts", selection: selection }).catch(function () { /* the picker still holds it */ });
        if (picker && typeof picker.select === "function") picker.select(selection);
        else if (picker && picker.reload) picker.reload();
        if (typeof ui.openLaunch === "function") ui.openLaunch("contacts"); else ui.navigate("campaigns");
        ui.toast(t("maps20.campaignReady", { name: name }) + " " + savedText, "success");
      }).catch(function (error) {
        state.busy = false;
        refresh();
        ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
      });
      return false;
    }

    collectLeads(source, function (done, total) {
      var line = document.getElementById("m20-dlg-progress");
      if (line) line.textContent = t("maps20.checking", { count: total ? ui.num(done) + " / " + ui.num(total) : ui.num(done) });
    }).then(function (rows) {
      if (!body.isConnected) return;
      state.analysis = analyzeLeads(rows);
      paint(state.analysis);
    }).catch(function () {
      if (!body.isConnected) return;
      body.innerHTML = '<p class="notice warning">' + icon("alert") + "<span>" + esc(t("maps20.loadFailed")) + "</span></p>";
    });
  }

  // ---- Clicks ----

  document.addEventListener("click", function (event) {
    var button = event.target.closest && event.target.closest("[data-leads-action]");
    if (button && !button.disabled) {
      event.preventDefault();
      handleAction(button.getAttribute("data-leads-action"), button);
      return;
    }
    var row = event.target.closest && event.target.closest("[data-leads-row]");
    // ux20: a click anywhere in the tick cell ticks the row instead of opening its details.
    var cell = row && event.target.closest(".m20-check");
    if (cell && !event.target.closest("input")) {
      var box = cell.querySelector("input[data-leads-select]");
      if (box) { box.checked = !box.checked; toggleSelect(box.getAttribute("data-leads-select"), box.checked); }
      return;
    }
    if (row && !event.target.closest("a, button, input")) openDrawer(row.getAttribute("data-leads-row"));
  });

  // Filters: selects apply at once, the city box after a short pause.
  var filterTimer = null;
  function onFilter(event) {
    var target = event.target;
    if (!target || !target.getAttribute || !target.hasAttribute("data-leads-filter")) return;
    var key = target.getAttribute("data-leads-filter");
    var value = String(target.value || "").trim();
    clearTimeout(filterTimer);
    filterTimer = setTimeout(function () {
      if (S.filter[key] === value) return;
      S.filter[key] = value;
      S.scrollTop = 0;
      loadResults();
      if (!S.liveJob) loadMapPoints();
      var reset = document.querySelector('[data-leads-action="filter-reset"]');
      if (reset) reset.hidden = !(filterActive() || S.viewId || S.filter.sort);
    }, key === "city" && event.type === "input" ? 350 : 0);
  }
  document.addEventListener("change", onFilter);
  document.addEventListener("change", function (event) {
    var box = event.target;
    if (box && box.hasAttribute && box.hasAttribute("data-leads-select")) toggleSelect(box.getAttribute("data-leads-select"), box.checked);
    // 1.0.21: the header box ticks (or clears) every row drawn in the list.
    if (box && box.hasAttribute && box.hasAttribute("data-leads-select-all")) {
      document.querySelectorAll("#leads-tbody input[data-leads-select]").forEach(function (rowBox) {
        if (rowBox.checked !== box.checked) { rowBox.checked = box.checked; toggleSelect(rowBox.getAttribute("data-leads-select"), box.checked); }
      });
    }
  });
  // Enter in the quick search runs it; typing keeps the text when the page redraws.
  document.addEventListener("keydown", function (event) {
    var target = event.target;
    if (!target || (target.id !== "m20-what" && target.id !== "m20-where")) return;
    if (event.key === "Enter" && !event.isComposing) { event.preventDefault(); quickSearch(); }
  });
  document.addEventListener("input", function (event) {
    var target = event.target;
    if (target && target.id === "m20-what") S.quickWhat = target.value;
    if (target && target.id === "m20-where") S.quickWhere = target.value;
    if (target && (target.id === "m20-what" || target.id === "m20-where")) { var hint = document.getElementById("m20-parse"); if (hint) hint.textContent = parseHint(); }
  });
  document.addEventListener("input", onFilter);

  document.addEventListener("keydown", function (event) {
    if (event.key !== "Enter" && event.key !== " ") return;
    var row = event.target && event.target.matches && event.target.matches("[data-leads-row]") ? event.target : null;
    if (!row) return;
    event.preventDefault();
    openDrawer(row.getAttribute("data-leads-row"));
  });

  function handleAction(action, element) {
    var jobId = element.getAttribute("data-job") || "";
    var index = element.getAttribute("data-row");
    switch (action) {
      case "new":
        openJobModal(null);
        return;
      case "edit":
        if (findJob(jobId)) openJobModal(findJob(jobId));
        return;
      case "delete": {
        var job = findJob(jobId);
        if (!job) return;
        ui.showModal(t("leads.deleteTitle"), t("leads.deleteBody", { name: job.name }), [
          { label: t("modal.cancel") },
          { label: t("leads.delete"), kind: "danger", onClick: function () {
            ui.bridge.send("maps-delete-job", { id: jobId }).then(function (data) {
              S.data = data.state || S.data;
              renderLive();
              ui.toast(t("leads.deleted"), "success");
            }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
          } }
        ]);
        return;
      }
      case "start":
        if (findJob(jobId)) runJob(jobId);
        return;
      case "pause":
      case "cancel":
        ui.bridge.send(action === "pause" ? "maps-pause" : "maps-cancel", { id: jobId }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
        return;
      case "engine-prepare":
        prepareEngine();
        return;
      case "filter-reset":
        applyLeadsView(null, "");
        return;
      case "prev":
        S.offset = Math.max(0, S.offset - S.limit);
        loadResults();
        return;
      case "next":
        S.offset += S.limit;
        loadResults();
        return;
      case "chat":
        if (rowAt(index)) openChat(rowAt(index));
        return;
      case "copy":
        if (rowAt(index)) copyText(phoneText(rowAt(index)));
        return;
      case "to-contacts":
        // 1.0.24 (P1): a short preview first (who is new, who is already saved), then one Add.
        if (YAJES.leadsImport) YAJES.leadsImport.open({ filter: filterPayload() });
        return;
      case "import-job":
        if (YAJES.leadsImport) YAJES.leadsImport.open({ jobId: jobId });
        return;
      case "export":
        S.exportJob = "";
        openExportMenu(element);
        return;
      case "export-job":
        S.exportJob = jobId;
        openExportMenu(element);
        return;
      case "map-toggle":
        toggleMap();
        return;
      case "quick-search":
        quickSearch();
        return;
      case "quick-more": {
        readQuick();
        var draft = quickQuery();
        openJobModal(null);
        var area = document.getElementById("leads-job-queries");
        if (area && draft) area.value = draft;
        return;
      }
      case "preset": {
        var what = document.getElementById("m20-what");
        S.quickWhat = t("maps20.preset." + (element.getAttribute("data-preset") || ""));
        if (what) what.value = S.quickWhat;
        var where = document.getElementById("m20-where");
        if (where) where.focus();
        return;
      }
      case "campaign":
        openCampaignDialog(S.selCount ? { kind: "selection" } : { kind: "filter", name: activeViewName() });
        return;
      case "campaign-job": {
        var source = findJob(jobId);
        openCampaignDialog({ kind: "job", jobId: jobId, name: source ? source.name : "" });
        return;
      }
      case "sel-campaign":
        if (S.selCount) openCampaignDialog({ kind: "selection" });
        return;
      case "sel-list":
        if (S.selCount) openCampaignDialog({ kind: "selection" }, true);
        return;
      case "sel-clear":
        clearSelection();
        var all = document.querySelector("[data-leads-select-all]");
        if (all) all.checked = false;
        return;
      case "map-jump": {
        if (S.mapCollapsed || !document.getElementById("leads-map-card")) {
          if (!S.mapCollapsed) S.mapCollapsed = true;
          toggleMap();
        }
        var mapHost = document.getElementById("leads-map-host");
        if (mapHost) mapHost.scrollIntoView({ block: "nearest", behavior: "smooth" });
        return;
      }
      case "finished-dismiss":
        S.finished = null;
        renderLive();
        return;
      case "map-fit":
        fitMap(true);
        return;
      case "chat-number": {
        var number = element.getAttribute("data-number") || "";
        var label = element.getAttribute("data-name") || "";
        if (S.map) S.map.closePopup();
        openChat({ phone: number, title: label });
        return;
      }
      default:
        return;
    }
  }

  // ---- Events from the app ----

  function handleMapsEvent(message) {
    if (message.kind === "engine") {
      handleEngineEvent(message);
      return;
    }
    var jobs = snapshot().jobs;
    var job = jobs.filter(function (item) { return item.id === message.jobId; })[0];
    if (job) {
      var statusChanged = job.status !== (message.status || job.status);
      job.status = message.status || job.status;
      job.found = Number(message.found) || 0;
      job.inserted = Number(message.inserted) || 0;
      job.updated = Number(message.updated) || 0;
      job.unchanged = Number(message.unchanged) || 0;
      job.phase = message.phase || "";
      job.percent = Number(message.percent);
      if (message.error) job.lastError = message.error;
      var progress = document.getElementById("leads-progress-" + job.id);
      if (statusChanged || !progress) renderLive();
      else {
        progress.innerHTML = jobProgress(job);
        var tiles = document.getElementById("leads-tiles");
        if (tiles) tiles.innerHTML = statTiles(snapshot());
      }
    }
    if (message.kind === "progress" && message.status === "running" && message.phase !== "engine") {
      if (S.liveJob !== message.jobId) startLiveMap(message.jobId);
      if (Array.isArray(message.points) && message.points.length) addMapPoints(message.points, true);
      if (Number(message.found) > 0) scheduleLiveResults();
    }
    if (message.kind === "finished") {
      var finishedJob = message.jobId;
      clearTimeout(S.liveRefresh);
      S.liveRefresh = null;
      if (S.liveJob === finishedJob) {
        S.liveJob = "";
        // Keep this search's pins on the map, now read back from the saved list.
        loadMapPoints(finishedJob);
      }
      loadState(true);
      S.facets = null;
      loadResults();
      if (message.status === "done") {
        var inserted = Number(message.inserted) || 0;
        var doneJob = findJob(finishedJob);
        var foundCount = Number(message.found) || 0;
        S.finished = foundCount > 0 ? { jobId: finishedJob, name: doneJob ? doneJob.name : "", inserted: inserted, found: foundCount } : null;
        ui.toast(inserted ? t("leads.finishedToast", { count: ui.num(inserted) }) : t("leads.finishedNone"), "success");
        // 1.0.26: the search adds its leads to the contacts by itself.
        if (Number(message.autoAdded) > 0) ui.toast(t("la.added", { count: ui.num(Number(message.autoAdded)) }), "success");
      } else if (message.status === "failed") {
        ui.toast(message.error || t("toast.error"), "error");
      }
    }
  }

  // Leaving the page closes the drawer and the export menu.
  window.addEventListener("hashchange", function () {
    if (S.menuClose) S.menuClose("close");
    closeDrawer();
  });

  YAJES.events = YAJES.events || {};
  YAJES.events.maps = handleMapsEvent;
  YAJES.leads = {
    // UX 2.0: read the number of places once for the Audience chips on Contacts, without toasts.
    loadStats: function () { if (!S.loaded) loadState(false, true); else publishStats(); },
    query: function () { return S.exportJob ? "" : S.query; },
    jobId: function () { return S.exportJob || ""; },
    // 1.0.21: the Audience screen's one-line Maps search; fills the quick search and runs it as if typed here.
    quickStart: function (what, where) {
      S.quickWhat = String(what || "");
      S.quickWhere = String(where || "");
      var whatField = document.getElementById("m20-what");
      var whereField = document.getElementById("m20-where");
      if (whatField) whatField.value = S.quickWhat;
      if (whereField) whereField.value = S.quickWhere;
      quickSearch();
    }
  };

  YAJES.registerToolPage("leads", {
    titleKey: "leads.title",
    render: render,
    bind: bind,
    onState: onState
  });
})();
