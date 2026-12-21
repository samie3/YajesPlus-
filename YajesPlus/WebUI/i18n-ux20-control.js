/* UX 2.0 strings: Control center (Settings › Control center) and the account health chips on Accounts. Merged into i18n.js dictionaries. */
(function () {
  "use strict";
  var I = window.YAJES && window.YAJES.i18n;
  if (!I || typeof I.add !== "function") return;

  I.add("en", {
    "cc.tab": "Control center",
    "cc.addWhatsApp": "Add WhatsApp",

    "cc.chip.protect": "Auto-protect on",
    "cc.chip.paused": "Automation paused",
    "cc.chip.googleOn": "Google connected",
    "cc.chip.update": "Update {version}",

    "cc.accounts.title": "WhatsApp accounts",
    "cc.accounts.one": "1 account",
    "cc.accounts.count": "{count} accounts",
    "cc.accounts.open": "Window open",
    "cc.accounts.closed": "Not open",
    "cc.accounts.openBtn": "Open",
    "cc.accounts.more": "+{count} more on the Accounts page",
    "cc.accounts.manage": "Manage accounts",
    "cc.accounts.empty": "No WhatsApp account yet",
    "cc.accounts.emptyBody": "Add an account, then scan the QR code with your phone.",

    "cc.safety.title": "Safety & pace",
    "cc.safety.active": "Automation is running",
    "cc.safety.activeBody": "Campaigns, schedules and auto-replies send within your limits.",
    "cc.safety.pausedTitle": "All automation is paused",
    "cc.safety.pausedBody": "Nothing is sent until you resume.",
    "cc.safety.pause": "Pause all",
    "cc.safety.resume": "Resume",
    "cc.safety.resumeAll": "Resume automation",
    "cc.safety.today": "Sent today",
    "cc.safety.capLeft": "{count} left before today's cap",
    "cc.safety.capReached": "Today's cap is reached; bulk sending waits until tomorrow.",
    "cc.safety.unavailable": "Safety status isn't available right now.",
    "cc.safety.open": "Safety Center",
    "cc.pace": "Sending pace",
    "cc.paceMore": "Custom pace, typing and block list",
    "cc.rules": "Smart rules",
    "cc.rule.missingDesc": "Checks each number first",
    "cc.rule.sentDesc": "Messaged in the last {days} days",
    "cc.rule.prefixDesc": "05… becomes international",
    "cc.autoPrefix": "Auto +{code} code",

    "cc.google.off": "Google not connected",
    "cc.google.later": "asked on first use",
    "cc.google.missing": "not allowed",
    "cc.google.manage": "Google settings",

    "cc.warm.title": "Warm-up",
    "cc.warm.body": "Warm new numbers with friendly chats between your own accounts or in a group before a big campaign.",
    "cc.warm.runningChip": "Running",
    "cc.warm.pausedChip": "Paused",
    "cc.warm.idleChip": "Not running",
    "cc.warm.running": "Warm-up running · {sent} sent",
    "cc.warm.paused": "Warm-up paused · {sent} sent",
    "cc.warm.idle": "No warm-up running",
    "cc.warm.openCount": "{open} of {total} account windows open",
    "cc.warm.needTwo": "Account warm-up needs two accounts; group warm-up works with one.",
    "cc.warm.accounts": "Account warm-up",
    "cc.warm.groups": "Group warm-up",

    "cc.workspace": "Workspace",
    "cc.workspaceMore": "Profile, photo and colour",

    "cc.all": "All settings",
    "cc.all.sending": "Pace, skip rules, typing and block list",
    "cc.all.integrations": "WhatsApp accounts and Google",
    "cc.all.maps": "Google Maps layout and scroll speed",
    "cc.all.advanced": "Activity log and campaign reports",
    "cc.all.about": "Version, updates, data folder and support",

    "cc.tile.warm": "Get new numbers ready before big sends",
    "cc.tile.safety": "Pause everything, daily cap, send history",
    "cc.tile.control": "Accounts, safety and setup in one place"
  });

  I.add("ar", {
    "cc.tab": "مركز التحكم",
    "cc.addWhatsApp": "إضافة واتساب",

    "cc.chip.protect": "الحماية التلقائية مفعّلة",
    "cc.chip.paused": "الأتمتة متوقفة",
    "cc.chip.googleOn": "Google متصل",
    "cc.chip.update": "تحديث {version}",

    "cc.accounts.title": "حسابات واتساب",
    "cc.accounts.one": "حساب واحد",
    "cc.accounts.count": "الحسابات: {count}",
    "cc.accounts.open": "النافذة مفتوحة",
    "cc.accounts.closed": "غير مفتوح",
    "cc.accounts.openBtn": "فتح",
    "cc.accounts.more": "+{count} في صفحة الحسابات",
    "cc.accounts.manage": "إدارة الحسابات",
    "cc.accounts.empty": "لا يوجد حساب واتساب بعد",
    "cc.accounts.emptyBody": "أضف حسابًا ثم امسح رمز QR بهاتفك.",

    "cc.safety.title": "الأمان وسرعة الإرسال",
    "cc.safety.active": "الأتمتة تعمل",
    "cc.safety.activeBody": "ترسل الحملات والجدولة والردود التلقائية ضمن حدودك.",
    "cc.safety.pausedTitle": "كل الأتمتة متوقفة",
    "cc.safety.pausedBody": "لن يُرسل شيء حتى تستأنف.",
    "cc.safety.pause": "إيقاف الكل",
    "cc.safety.resume": "استئناف",
    "cc.safety.resumeAll": "استئناف الأتمتة",
    "cc.safety.today": "أُرسل اليوم",
    "cc.safety.capLeft": "بقي {count} قبل حد اليوم",
    "cc.safety.capReached": "وصلت إلى حد اليوم؛ ينتظر الإرسال الجماعي حتى الغد.",
    "cc.safety.unavailable": "حالة الأمان غير متاحة الآن.",
    "cc.safety.open": "مركز الأمان",
    "cc.pace": "سرعة الإرسال",
    "cc.paceMore": "سرعة مخصصة والكتابة وقائمة الحظر",
    "cc.rules": "قواعد ذكية",
    "cc.rule.missingDesc": "يتحقق من كل رقم أولًا",
    "cc.rule.sentDesc": "راسلتها خلال آخر {days} يومًا",
    "cc.rule.prefixDesc": "تتحوّل 05… إلى الصيغة الدولية",
    "cc.autoPrefix": "رمز ‎+{code}‎ تلقائيًا",

    "cc.google.off": "Google غير متصل",
    "cc.google.later": "يُطلب عند أول استخدام",
    "cc.google.missing": "غير مسموح",
    "cc.google.manage": "إعدادات Google",

    "cc.warm.title": "التهيئة",
    "cc.warm.body": "هيّئ الأرقام الجديدة بمحادثات ودية بين حساباتك أو في مجموعة قبل أي حملة كبيرة.",
    "cc.warm.runningChip": "تعمل",
    "cc.warm.pausedChip": "متوقفة مؤقتًا",
    "cc.warm.idleChip": "لا تعمل",
    "cc.warm.running": "التهيئة تعمل · أُرسل {sent}",
    "cc.warm.paused": "التهيئة متوقفة مؤقتًا · أُرسل {sent}",
    "cc.warm.idle": "لا توجد تهيئة قيد التشغيل",
    "cc.warm.openCount": "النوافذ المفتوحة: {open} من {total}",
    "cc.warm.needTwo": "تهيئة الحساب تحتاج حسابين؛ تهيئة المجموعة تعمل بحساب واحد.",
    "cc.warm.accounts": "تهيئة الحساب",
    "cc.warm.groups": "تهيئة المجموعة",

    "cc.workspace": "مساحة العمل",
    "cc.workspaceMore": "الملف الشخصي والصورة واللون",

    "cc.all": "كل الإعدادات",
    "cc.all.sending": "السرعة وقواعد التخطي والكتابة وقائمة الحظر",
    "cc.all.integrations": "حسابات واتساب وGoogle",
    "cc.all.maps": "تخطيط خرائط Google وسرعة التمرير",
    "cc.all.advanced": "سجل النشاط وتقارير الحملات",
    "cc.all.about": "الإصدار والتحديثات ومجلد البيانات والدعم",

    "cc.tile.warm": "جهّز الأرقام الجديدة قبل الإرسال الكبير",
    "cc.tile.safety": "إيقاف الكل والحد اليومي وسجل الإرسال",
    "cc.tile.control": "الحسابات والأمان والإعداد في مكان واحد"
  });
})();
