(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "broadcast.title": "Broadcast Studio",
    "broadcast.subtitle": "Build safe WhatsApp marketing campaigns with audiences, templates, schedules, and daily limits.",
    "broadcast.newCampaign": "New campaign",
    "broadcast.refresh": "Refresh",
    "broadcast.safetyTitle": "Safe sending",
    "broadcast.safetySubtitle": "Limits apply to every campaign and protect your number from spam reports.",
    "broadcast.safetyPaused": "Sending is paused in the Safety Center. Resume it there to continue.",
    "broadcast.safetyCenterPaused": "Sending is paused in the Safety Center. Resume it there to continue.",
    "broadcast.dailyCap": "Daily cap",
    "broadcast.delay": "Random delay",
    "broadcast.delayValue": "{min}–{max} sec",
    "broadcast.validateNumbers": "Validate numbers",
    "broadcast.validateOn": "On · invalid numbers skipped",
    "broadcast.validateOff": "Off · every number is tried",
    "broadcast.pauseOnDisconnect": "Pause on disconnect",
    "broadcast.pauseOnDisconnectOn": "On · stop when WhatsApp drops",
    "broadcast.pauseOnDisconnectOff": "Off · retry in 5 minutes",
    "broadcast.today": "Today",
    "broadcast.todaySent": "{sent} of {cap} sent",
    "broadcast.remaining": "{count} left today",
    "broadcast.remainingLabel": "Remaining today",
    "broadcast.capReached": "Daily cap reached. Campaigns pause until tomorrow.",
    "broadcast.editLimits": "Adjust limits",
    "broadcast.connected": "WhatsApp connected",
    "broadcast.offline": "WhatsApp is offline. Open the connection before running a campaign.",
    "broadcast.connect": "Connect",
    "broadcast.statsCampaigns": "Campaigns",
    "broadcast.statsRunning": "Running",
    "broadcast.statsScheduled": "Scheduled",
    "broadcast.statsSentToday": "Sent today",
    "broadcast.campaignsTitle": "Campaigns",
    "broadcast.campaignsSubtitle": "Every campaign keeps its own audience, message, attachment, and schedule.",
    "broadcast.campaignCount": "{count} total",
    "broadcast.emptyTitle": "No campaigns yet",
    "broadcast.emptyBody": "Create a campaign, import your audience, and choose when it should run.",
    "broadcast.loading": "Loading campaigns…",
    "broadcast.loadFailed": "The campaigns could not be loaded.",
    "broadcast.status.idle": "Idle",
    "broadcast.status.running": "Running",
    "broadcast.status.done": "Done",
    "broadcast.status.paused": "Paused",
    "broadcast.status.error": "Needs attention",
    "broadcast.kind.broadcast": "Numbers",
    "broadcast.kind.group": "Groups",
    "broadcast.kind.status": "Status",
    "broadcast.kind.broadcastHint": "Send to a list of phone numbers.",
    "broadcast.kind.groupHint": "Send to WhatsApp groups.",
    "broadcast.kind.statusHint": "Post one image to your WhatsApp status.",
    "broadcast.targets": "Targets",
    "broadcast.targetCount": "{count} targets",
    "broadcast.oneTarget": "1 target",
    "broadcast.statusPost": "1 status post",
    "broadcast.everyDay": "Every day",
    "broadcast.nextRun": "Next",
    "broadcast.lastRun": "Last",
    "broadcast.noNextRun": "Not scheduled",
    "broadcast.sent": "Sent",
    "broadcast.failed": "Failed",
    "broadcast.skipped": "Skipped",
    "broadcast.run": "Run now",
    "broadcast.pause": "Pause",
    "broadcast.cancelRetry": "Cancel retry",
    "broadcast.edit": "Edit",
    "broadcast.delete": "Delete",
    "broadcast.disabled": "Off",
    "broadcast.editBlocked": "Pause the campaign before editing",
    "broadcast.deleteBlocked": "Pause the campaign before deleting",
    "broadcast.schedule.once": "Once",
    "broadcast.schedule.daily": "Daily",
    "broadcast.schedule.weekly": "Weekly",
    "broadcast.logs": "Log",
    "broadcast.export": "Export report",
    "broadcast.selectForLog": "Select a campaign to see its activity.",
    "broadcast.logTitle": "Activity log",
    "broadcast.logHint": "The last 200 events for this campaign.",
    "broadcast.logEmpty": "No activity yet.",
    "broadcast.logFor": "Activity · {name}",
    "broadcast.exportSaved": "Report saved: {path}",
    "broadcast.exportEmpty": "There are no campaigns to export.",
    "broadcast.deleteTitle": "Delete campaign?",
    "broadcast.deleteBody": "Delete \"{name}\"? This cannot be undone.",
    "broadcast.deleted": "Campaign deleted",
    "broadcast.runStarted": "Campaign started",
    "broadcast.runFailed": "The campaign could not be started.",
    "broadcast.stopRequested": "Stopping after the current message…",
    "broadcast.stopped": "Campaign paused",
    "broadcast.retryCancelled": "Automatic retry cancelled",
    "broadcast.editorNew": "New campaign",
    "broadcast.editorEdit": "Edit campaign",
    "broadcast.editorHint": "Messages go out one by one with a random delay. Keep every message personal and useful.",
    "broadcast.basics": "Basics",
    "broadcast.name": "Campaign name",
    "broadcast.namePlaceholder": "Friday offer",
    "broadcast.kind": "Campaign type",
    "broadcast.enabled": "Campaign enabled",
    "broadcast.enabledHint": "Scheduled campaigns run automatically while WhatsApp is connected.",
    "broadcast.audience": "Audience",
    "broadcast.numbersHint": "One phone number per line. Saudi numbers such as 05… become +966… automatically.",
    "broadcast.groupsHint": "One group per line. Paste a group link or pick groups from Contacts.",
    "broadcast.statusAudienceHint": "A status campaign posts one image to your status. Targets are not used.",
    "broadcast.targetsPlaceholder": "Paste numbers here…",
    "broadcast.groupsPlaceholder": "Paste group links here…",
    "broadcast.import": "Normalize & dedupe",
    "broadcast.importCsv": "Import file",
    "broadcast.imported": "{count} numbers ready",
    "broadcast.importedDuplicates": "{count} duplicates removed",
    "broadcast.importedInvalid": "{count} invalid lines skipped",
    "broadcast.importedGroups": "{count} groups ready",
    "broadcast.noNumbers": "No valid numbers found.",
    "broadcast.noGroups": "No groups found.",
    "broadcast.message": "Message",
    "broadcast.messageHint": "Personalize with variables. Templates open with sample copy you can edit.",
    "broadcast.messagePlaceholder": "Hello [NAME], …",
    "broadcast.template": "Built-in template",
    "broadcast.chooseTemplate": "Choose a template…",
    "broadcast.loadingTemplates": "Loading templates…",
    "broadcast.noTemplates": "No templates available",
    "broadcast.variables": "Variables",
    "broadcast.varChoice": "Choice",
    "broadcast.attachment": "Attachment",
    "broadcast.attachmentImage": "Image",
    "broadcast.attachmentAudio": "Audio",
    "broadcast.chooseFile": "Choose image or audio",
    "broadcast.chooseStatusImage": "Choose status image",
    "broadcast.changeFile": "Change file",
    "broadcast.removeFile": "Remove",
    "broadcast.noFile": "No file attached",
    "broadcast.fileHint": "Images send with the message as a caption. Audio sends as a voice note.",
    "broadcast.statusFileHint": "Status needs a JPG, PNG, or WebP image.",
    "broadcast.attachSize": "{size}",
    "broadcast.schedule": "Schedule",
    "broadcast.mode": "Repeat",
    "broadcast.scheduleHint": "The scheduler checks every 30 seconds while WhatsApp is connected.",
    "broadcast.date": "Date",
    "broadcast.time": "Time",
    "broadcast.days": "Days",
    "broadcast.preview": "Preview",
    "broadcast.previewHint": "See the final message with sample data before saving.",
    "broadcast.sampleName": "Sample name",
    "broadcast.samplePhone": "Sample phone",
    "broadcast.previewButton": "Preview message",
    "broadcast.previewEmpty": "Write a message to preview it.",
    "broadcast.save": "Save campaign",
    "broadcast.saveSettings": "Save limits",
    "broadcast.nameRequired": "Enter a campaign name.",
    "broadcast.targetsRequired": "Add at least one target.",
    "broadcast.messageRequired": "Write a message or attach a file.",
    "broadcast.statusImageRequired": "Choose an image for the status.",
    "broadcast.dateRequired": "Choose a date.",
    "broadcast.timeRequired": "Choose a time.",
    "broadcast.daysRequired": "Choose at least one day.",
    "broadcast.saved": "Campaign saved",
    "broadcast.settingsSaved": "Safety limits saved",
    "broadcast.limitsTitle": "Safety limits",
    "broadcast.limitsSubtitle": "These limits apply to every campaign.",
    "broadcast.limitsCapHint": "Maximum successful messages per day (1–1000).",
    "broadcast.limitsPace": "The wait between messages follows the sending pace in Settings.",
    "broadcast.limitsPaceChange": "Change sending pace",
    "broadcast.limitsInvalid": "Enter a daily cap between 1 and 1000.",
    "broadcast.statusCaveat": "Status posting does not work on every WhatsApp Web version. If it fails, the campaign stops and shows the error.",
    "broadcast.listSeparator": ", ",
    "broadcast.day.sun": "Sun",
    "broadcast.day.mon": "Mon",
    "broadcast.day.tue": "Tue",
    "broadcast.day.wed": "Wed",
    "broadcast.day.thu": "Thu",
    "broadcast.day.fri": "Fri",
    "broadcast.day.sat": "Sat"
  });

  YAJES.i18n.add("ar", {
    "broadcast.title": "استوديو الحملات",
    "broadcast.subtitle": "أنشئ حملات تسويق آمنة على واتساب مع الجمهور والقوالب والجدولة والحدود اليومية.",
    "broadcast.newCampaign": "حملة جديدة",
    "broadcast.refresh": "تحديث",
    "broadcast.safetyTitle": "إرسال آمن",
    "broadcast.safetySubtitle": "تُطبّق الحدود على كل الحملات وتحمي رقمك من إشارات الرسائل المزعجة.",
    "broadcast.safetyPaused": "الإرسال متوقف من مركز الأمان. استأنفه من هناك للمتابعة.",
    "broadcast.safetyCenterPaused": "الإرسال متوقف في مركز الأمان. أعد تفعيله هناك للمتابعة.",
    "broadcast.dailyCap": "الحد اليومي",
    "broadcast.delay": "الفاصل العشوائي",
    "broadcast.delayValue": "{min}–{max} ثانية",
    "broadcast.validateNumbers": "التحقق من الأرقام",
    "broadcast.validateOn": "مفعّل · تُتجاهل الأرقام غير الصحيحة",
    "broadcast.validateOff": "متوقف · تُجرّب كل الأرقام",
    "broadcast.pauseOnDisconnect": "الإيقاف عند الانقطاع",
    "broadcast.pauseOnDisconnectOn": "مفعّل · يتوقف عند خروج واتساب",
    "broadcast.pauseOnDisconnectOff": "متوقف · إعادة المحاولة بعد 5 دقائق",
    "broadcast.today": "اليوم",
    "broadcast.todaySent": "أُرسل {sent} من {cap}",
    "broadcast.remaining": "بقي {count} اليوم",
    "broadcast.remainingLabel": "المتبقي اليوم",
    "broadcast.capReached": "تم بلوغ الحد اليومي. تتوقف الحملات حتى الغد.",
    "broadcast.editLimits": "تعديل الحدود",
    "broadcast.connected": "واتساب متصل",
    "broadcast.offline": "واتساب غير متصل. افتح الاتصال قبل تشغيل الحملة.",
    "broadcast.connect": "اتصال",
    "broadcast.statsCampaigns": "الحملات",
    "broadcast.statsRunning": "قيد التشغيل",
    "broadcast.statsScheduled": "مجدولة",
    "broadcast.statsSentToday": "أُرسل اليوم",
    "broadcast.campaignsTitle": "الحملات",
    "broadcast.campaignsSubtitle": "لكل حملة جمهورها ورسالتها ومرفقها وجدولها.",
    "broadcast.campaignCount": "{count} إجمالًا",
    "broadcast.emptyTitle": "لا توجد حملات بعد",
    "broadcast.emptyBody": "أنشئ حملة، واستورد جمهورك، واختر وقت تشغيلها.",
    "broadcast.loading": "جارٍ تحميل الحملات…",
    "broadcast.loadFailed": "تعذر تحميل الحملات.",
    "broadcast.status.idle": "خاملة",
    "broadcast.status.running": "قيد التشغيل",
    "broadcast.status.done": "مكتملة",
    "broadcast.status.paused": "متوقفة",
    "broadcast.status.error": "تحتاج مراجعة",
    "broadcast.kind.broadcast": "أرقام",
    "broadcast.kind.group": "مجموعات",
    "broadcast.kind.status": "حالة",
    "broadcast.kind.broadcastHint": "أرسل إلى قائمة أرقام هواتف.",
    "broadcast.kind.groupHint": "أرسل إلى مجموعات واتساب.",
    "broadcast.kind.statusHint": "انشر صورة واحدة على حالة واتساب.",
    "broadcast.targets": "الأهداف",
    "broadcast.targetCount": "{count} هدفًا",
    "broadcast.oneTarget": "هدف واحد",
    "broadcast.statusPost": "منشور حالة واحد",
    "broadcast.everyDay": "كل يوم",
    "broadcast.nextRun": "القادم",
    "broadcast.lastRun": "الأخير",
    "broadcast.noNextRun": "غير مجدولة",
    "broadcast.sent": "أُرسل",
    "broadcast.failed": "فشل",
    "broadcast.skipped": "تجاوز",
    "broadcast.run": "تشغيل الآن",
    "broadcast.pause": "إيقاف مؤقت",
    "broadcast.cancelRetry": "إلغاء الإعادة",
    "broadcast.edit": "تعديل",
    "broadcast.delete": "حذف",
    "broadcast.disabled": "معطّلة",
    "broadcast.editBlocked": "أوقف الحملة قبل التعديل",
    "broadcast.deleteBlocked": "أوقف الحملة قبل الحذف",
    "broadcast.schedule.once": "مرة واحدة",
    "broadcast.schedule.daily": "يوميًا",
    "broadcast.schedule.weekly": "أسبوعيًا",
    "broadcast.logs": "السجل",
    "broadcast.export": "تصدير التقرير",
    "broadcast.selectForLog": "اختر حملة لعرض سجلها.",
    "broadcast.logTitle": "سجل النشاط",
    "broadcast.logHint": "آخر 200 حدث لهذه الحملة.",
    "broadcast.logEmpty": "لا يوجد نشاط بعد.",
    "broadcast.logFor": "النشاط · {name}",
    "broadcast.exportSaved": "تم حفظ التقرير: {path}",
    "broadcast.exportEmpty": "لا توجد حملات للتصدير.",
    "broadcast.deleteTitle": "حذف الحملة؟",
    "broadcast.deleteBody": "هل تريد حذف \"{name}\"؟ لا يمكن التراجع عن ذلك.",
    "broadcast.deleted": "تم حذف الحملة",
    "broadcast.runStarted": "بدأ تشغيل الحملة",
    "broadcast.runFailed": "تعذر تشغيل الحملة.",
    "broadcast.stopRequested": "سيتوقف بعد الرسالة الحالية…",
    "broadcast.stopped": "تم إيقاف الحملة",
    "broadcast.retryCancelled": "تم إلغاء الإعادة التلقائية",
    "broadcast.editorNew": "حملة جديدة",
    "broadcast.editorEdit": "تعديل الحملة",
    "broadcast.editorHint": "تُرسل الرسائل واحدة تلو الأخرى بفاصل عشوائي. اجعل كل رسالة شخصية ومفيدة.",
    "broadcast.basics": "الأساسيات",
    "broadcast.name": "اسم الحملة",
    "broadcast.namePlaceholder": "عرض الجمعة",
    "broadcast.kind": "نوع الحملة",
    "broadcast.enabled": "تشغيل الحملة",
    "broadcast.enabledHint": "تُشغّل الحملات المجدولة تلقائيًا أثناء اتصال واتساب.",
    "broadcast.audience": "الجمهور",
    "broadcast.numbersHint": "رقم هاتف واحد في كل سطر. تتحول الأرقام السعودية مثل 05… إلى +966… تلقائيًا.",
    "broadcast.groupsHint": "مجموعة واحدة في كل سطر. الصق رابط المجموعة أو اختر المجموعات من جهات الاتصال.",
    "broadcast.statusAudienceHint": "حملة الحالة تنشر صورة واحدة على حالتك. لا تُستخدم الأهداف.",
    "broadcast.targetsPlaceholder": "الصق الأرقام هنا…",
    "broadcast.groupsPlaceholder": "الصق روابط المجموعات هنا…",
    "broadcast.import": "تنسيق وإزالة التكرار",
    "broadcast.importCsv": "استيراد ملف",
    "broadcast.imported": "{count} رقمًا جاهزًا",
    "broadcast.importedDuplicates": "أُزيل {count} مكررًا",
    "broadcast.importedInvalid": "تُخطّي {count} سطرًا غير صالح",
    "broadcast.importedGroups": "{count} مجموعة جاهزة",
    "broadcast.noNumbers": "لم يُعثر على أرقام صالحة.",
    "broadcast.noGroups": "لم يُعثر على مجموعات.",
    "broadcast.message": "الرسالة",
    "broadcast.messageHint": "خصّص الرسالة بالمتغيرات. تفتح القوالب نصًا تجريبيًا يمكنك تعديله.",
    "broadcast.messagePlaceholder": "مرحبًا [NAME]، …",
    "broadcast.template": "قالب جاهز",
    "broadcast.chooseTemplate": "اختر قالبًا…",
    "broadcast.loadingTemplates": "جارٍ تحميل القوالب…",
    "broadcast.noTemplates": "لا توجد قوالب متاحة",
    "broadcast.variables": "المتغيرات",
    "broadcast.varChoice": "اختيار",
    "broadcast.attachment": "المرفق",
    "broadcast.attachmentImage": "صورة",
    "broadcast.attachmentAudio": "صوت",
    "broadcast.chooseFile": "اختر صورة أو صوتًا",
    "broadcast.chooseStatusImage": "اختر صورة الحالة",
    "broadcast.changeFile": "تغيير الملف",
    "broadcast.removeFile": "إزالة",
    "broadcast.noFile": "لا يوجد مرفق",
    "broadcast.fileHint": "تُرسل الصور مع الرسالة كتعليق، ويُرسل الصوت كملاحظة صوتية.",
    "broadcast.statusFileHint": "تحتاج الحالة إلى صورة JPG أو PNG أو WebP.",
    "broadcast.attachSize": "{size}",
    "broadcast.schedule": "الجدولة",
    "broadcast.mode": "التكرار",
    "broadcast.scheduleHint": "يتحقق المجدول كل 30 ثانية أثناء اتصال واتساب.",
    "broadcast.date": "التاريخ",
    "broadcast.time": "الوقت",
    "broadcast.days": "الأيام",
    "broadcast.preview": "معاينة",
    "broadcast.previewHint": "شاهد الرسالة النهائية ببيانات تجريبية قبل الحفظ.",
    "broadcast.sampleName": "اسم تجريبي",
    "broadcast.samplePhone": "رقم تجريبي",
    "broadcast.previewButton": "معاينة الرسالة",
    "broadcast.previewEmpty": "اكتب رسالة لمعاينتها.",
    "broadcast.save": "حفظ الحملة",
    "broadcast.saveSettings": "حفظ الحدود",
    "broadcast.nameRequired": "أدخل اسم الحملة.",
    "broadcast.targetsRequired": "أضف هدفًا واحدًا على الأقل.",
    "broadcast.messageRequired": "اكتب رسالة أو أرفق ملفًا.",
    "broadcast.statusImageRequired": "اختر صورة للحالة.",
    "broadcast.dateRequired": "اختر تاريخًا.",
    "broadcast.timeRequired": "اختر وقتًا.",
    "broadcast.daysRequired": "اختر يومًا واحدًا على الأقل.",
    "broadcast.saved": "تم حفظ الحملة",
    "broadcast.settingsSaved": "تم حفظ حدود الأمان",
    "broadcast.limitsTitle": "حدود الأمان",
    "broadcast.limitsSubtitle": "تُطبّق هذه الحدود على كل الحملات.",
    "broadcast.limitsCapHint": "أقصى عدد رسائل ناجحة في اليوم (1–1000).",
    "broadcast.limitsPace": "الانتظار بين الرسائل يتبع سرعة الإرسال المحددة في الإعدادات.",
    "broadcast.limitsPaceChange": "تغيير سرعة الإرسال",
    "broadcast.limitsInvalid": "أدخل حدًا يوميًا بين 1 و1000.",
    "broadcast.statusCaveat": "نشر الحالة لا يعمل على كل إصدارات واتساب ويب. إذا فشل، تتوقف الحملة وتعرض الخطأ.",
    "broadcast.listSeparator": "، ",
    "broadcast.day.sun": "الأحد",
    "broadcast.day.mon": "الاثنين",
    "broadcast.day.tue": "الثلاثاء",
    "broadcast.day.wed": "الأربعاء",
    "broadcast.day.thu": "الخميس",
    "broadcast.day.fri": "الجمعة",
    "broadcast.day.sat": "السبت"
  });

  var STYLE_ID = "broadcast-page-style";
  var DEFAULT_SETTINGS = { dailyCap: 80, minDelay: 20, maxDelay: 45, validateNumbers: true, pauseOnDisconnect: true };
  var state = {
    loaded: false,
    loading: false,
    error: "",
    campaigns: [],
    settings: DEFAULT_SETTINGS,
    daily: { date: "", sent: 0, capReached: false },
    safety: { paused: false, filePaused: false, centerPaused: false, file: "" },
    engine: { running: false, busy: false, campaignId: "", stopRequested: false },
    connected: false,
    templates: [],
    templatesLoaded: false,
    templatesLoading: false,
    templateWaiters: [],
    selectedId: "",
    scrollLogBottom: true,
    pollTimer: 0,
    visibilityBound: false
  };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name, className) {
    return ui.icon(name, className);
  }

  function ltr(value) {
    return '<span class="bc-ltr">' + esc(value == null ? "" : value) + "</span>";
  }

  function activeRoute() {
    return (location.hash || "").replace(/^#/, "") === "broadcast";
  }

  function num(value) {
    return ui.num(value);
  }

  function settingsValue() {
    return Object.assign({}, DEFAULT_SETTINGS, state.settings || {});
  }

  function dailyValue() {
    return Object.assign({ date: "", sent: 0, capReached: false }, state.daily || {});
  }

  function normalizedStatus(value) {
    var status = String(value || "idle").toLowerCase();
    return ["idle", "running", "done", "paused", "error"].indexOf(status) >= 0 ? status : "idle";
  }

  function normalizedKind(value) {
    var kind = String(value || "broadcast").toLowerCase();
    return ["broadcast", "group", "status"].indexOf(kind) >= 0 ? kind : "broadcast";
  }

  function statusLabel(status) {
    var key = "broadcast.status." + normalizedStatus(status);
    var label = t(key);
    return label === key ? normalizedStatus(status) : label;
  }

  function kindLabel(kind) {
    var key = "broadcast.kind." + normalizedKind(kind);
    var label = t(key);
    return label === key ? normalizedKind(kind) : label;
  }

  function kindIcon(kind) {
    var value = normalizedKind(kind);
    if (value === "group") return "contacts";
    if (value === "status") return "spark";
    return "target";
  }

  function statusIcon(status) {
    var value = normalizedStatus(status);
    if (value === "running") return "play";
    if (value === "paused") return "pause";
    if (value === "done") return "check";
    if (value === "error") return "alert";
    return "clock";
  }

  function campaignById(id) {
    for (var index = 0; index < state.campaigns.length; index++) {
      if (state.campaigns[index].id === id) return state.campaigns[index];
    }
    return null;
  }

  function selectedCampaign() {
    return campaignById(state.selectedId);
  }

  function pad(value) {
    return String(value).length < 2 ? "0" + value : String(value);
  }

  function dateValue(date) {
    return date.getFullYear() + "-" + pad(date.getMonth() + 1) + "-" + pad(date.getDate());
  }

  function defaultDate() {
    return dateValue(new Date(Date.now() + 24 * 60 * 60 * 1000));
  }

  function defaultTime() {
    return "10:00";
  }

  function dayName(index) {
    var names = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];
    return t("broadcast.day." + names[Number(index) || 0]);
  }

  function googleOn() {
    var g = typeof ui.google === "function" ? ui.google() : null;
    return !!(g && g.connected);
  }

  function calendarRowHtml(campaign) {
    var on = googleOn();
    var checked = on && !!campaign.calendar;
    var badge = typeof ui.googleBadge === "function" ? " " + ui.googleBadge() : "";
    return '<label class="bc-switch-row mt-12' + (on ? "" : " is-off") + '" title="' + esc(on ? t("google.calendarTip") : t("google.calendarOffTip")) + '"><input id="bc-f-calendar" type="checkbox"' + (checked ? " checked" : "") + (on ? "" : " disabled") + '><span><strong>' + esc(t("google.calendarToggle")) + badge + "</strong><small>" + esc(on ? t("google.calendarHint") : t("google.calendarOff")) + "</small></span></label>";
  }

  function scheduleText(campaign) {
    var schedule = campaign.schedule || {};
    var mode = String(schedule.mode || "once").toLowerCase();
    var time = schedule.time || "";
    if (mode === "daily") {
      return t("broadcast.everyDay") + " " + ltr(time);
    }
    if (mode === "weekly") {
      var days = Array.isArray(schedule.days) ? schedule.days.slice().sort(function (a, b) { return Number(a) - Number(b); }) : [];
      var labels = days.map(function (day) { return esc(dayName(day)); });
      return (labels.length ? labels.join(t("broadcast.listSeparator")) + " " : "") + ltr(time);
    }
    if (!schedule.date && !time) return t("broadcast.noNextRun");
    return ltr((schedule.date || "") + " " + time);
  }

  function targetText(campaign) {
    if (normalizedKind(campaign.kind) === "status") return t("broadcast.statusPost");
    var total = Number(campaign.total);
    if (!total && Array.isArray(campaign.targets)) total = campaign.targets.length;
    if (total === 1) return t("broadcast.oneTarget");
    return t("broadcast.targetCount", { count: num(total) });
  }

  function scheduleActive(campaign) {
    return campaign.enabled && !!campaign.nextRun;
  }

  function formattedSize(size) {
    var bytes = Number(size) || 0;
    if (bytes >= 1024 * 1024) return (bytes / (1024 * 1024)).toFixed(1) + " MB";
    if (bytes >= 1024) return Math.round(bytes / 1024) + " KB";
    return bytes + " B";
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".bc-page .bc-safety{padding:18px 20px;margin-bottom:14px}",
      ".bc-page .bc-safety-top{display:flex;align-items:flex-start;justify-content:space-between;gap:14px;flex-wrap:wrap}",
      ".bc-page .bc-safety-title{display:flex;align-items:flex-start;gap:12px}",
      ".bc-page .bc-safety-mark{width:38px;height:38px;border-radius:11px;background:var(--brand-soft);color:var(--brand);display:grid;place-items:center;flex:0 0 38px}",
      ".bc-page .bc-safety-mark .icon{width:19px;height:19px}",
      ".bc-page .bc-safety-title h2{margin:0;font-size:15px;font-weight:650;letter-spacing:-.01em}",
      ".bc-page .bc-safety-title p{margin:3px 0 0;color:var(--muted);font-size:12px;line-height:1.5;max-width:620px}",
      ".bc-page .bc-safety-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin-top:15px}",
      ".bc-page .bc-metric{background:var(--surface-soft);border:1px solid var(--line);border-radius:10px;padding:10px 11px;min-width:0}",
      ".bc-page .bc-metric span{display:block;color:var(--muted);font-size:10.5px;font-weight:500}",
      ".bc-page .bc-metric strong{display:block;margin-top:3px;font-size:14px;font-weight:650;letter-spacing:-.01em;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".bc-page .bc-cap{margin-top:12px}",
      ".bc-page .bc-cap-head{display:flex;align-items:center;justify-content:space-between;gap:10px;color:var(--muted);font-size:11px;margin-bottom:5px}",
      ".bc-page .bc-cap-head strong{color:var(--ink-soft);font-size:11px}",
      ".bc-page .bc-progress{height:6px;border-radius:999px;background:var(--surface-strong, #eef1f4);overflow:hidden;direction:ltr}",
      ".bc-page .bc-progress>span{display:block;height:100%;border-radius:999px;background:linear-gradient(90deg,var(--brand),var(--brand-hover));transition:width 240ms ease}",
      ".bc-page .bc-cap-foot{display:flex;align-items:center;justify-content:space-between;gap:10px;margin-top:5px;color:var(--muted);font-size:10.5px;flex-wrap:wrap}",
      ".bc-page .bc-flags{display:flex;gap:6px;flex-wrap:wrap;margin-top:10px}",
      ".bc-page .bc-flag{display:inline-flex;align-items:center;gap:5px;border:1px solid var(--line);background:var(--surface);border-radius:999px;padding:3px 8px;color:var(--muted);font-size:10px}",
      ".bc-page .bc-flag.on{background:var(--brand-soft);border-color:var(--brand-line-soft);color:var(--brand-ink)}",
      ".bc-page .bc-flag.off{background:var(--surface-soft);color:var(--subtle)}",
      ".bc-page .bc-notice{margin-top:9px}",
      ".bc-page .bc-stats{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px;margin-bottom:18px}",
      ".bc-page .bc-stat{display:flex;align-items:center;gap:10px;background:var(--surface);border:1px solid var(--line);border-radius:var(--radius-lg);padding:12px 14px;box-shadow:var(--shadow-xs);min-width:0}",
      ".bc-page .bc-stat-icon{width:32px;height:32px;border-radius:9px;display:grid;place-items:center;background:var(--brand-soft);color:var(--brand);flex:0 0 32px}",
      ".bc-page .bc-stat-icon .icon{width:16px;height:16px}",
      ".bc-page .bc-stat strong{display:block;font-size:20px;line-height:1.1;letter-spacing:-.03em}",
      ".bc-page .bc-stat span{display:block;color:var(--muted);font-size:10.5px;margin-top:2px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".bc-page .bc-list-head{display:flex;align-items:flex-end;justify-content:space-between;gap:12px;margin:22px 0 10px;flex-wrap:wrap}",
      ".bc-page .bc-list-head h2{margin:0;font-size:15px;font-weight:650;letter-spacing:-.01em}",
      ".bc-page .bc-list-head p{margin:2px 0 0;color:var(--muted);font-size:12px}",
      ".bc-page .bc-campaign{display:grid;grid-template-columns:44px minmax(0,1fr) auto;gap:14px;align-items:start;background:var(--surface);border:1px solid var(--line);border-radius:var(--radius-lg);padding:14px 16px;margin-bottom:10px;box-shadow:var(--shadow-xs);transition:border-color 140ms ease,box-shadow 140ms ease}",
      ".bc-page .bc-campaign:hover{border-color:var(--line-strong)}",
      ".bc-page .bc-campaign.selected{border-color:var(--brand);box-shadow:0 0 0 3px var(--brand-soft)}",
      ".bc-page .bc-kind-icon{width:44px;height:44px;border-radius:12px;display:grid;place-items:center;background:var(--surface-soft);color:var(--muted);flex:0 0 44px}",
      ".bc-page .bc-kind-icon.broadcast{background:#eef4ff;color:#175cd3}",
      ".bc-page .bc-kind-icon.group{background:var(--brand-soft);color:var(--brand)}",
      ".bc-page .bc-kind-icon.status{background:#fff4e5;color:#b54708}",
      ".bc-page .bc-kind-icon .icon{width:20px;height:20px}",
      ".bc-page .bc-campaign-main{min-width:0}",
      ".bc-page .bc-campaign-title{display:flex;align-items:center;gap:8px;flex-wrap:wrap}",
      ".bc-page .bc-campaign-title h3{margin:0;font-size:13.5px;font-weight:650;letter-spacing:-.01em;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;max-width:100%}",
      ".bc-page .bc-status{display:inline-flex;align-items:center;gap:5px;border-radius:999px;padding:2px 8px;font-size:10px;font-weight:600;background:var(--surface-soft);color:var(--muted);white-space:nowrap}",
      ".bc-page .bc-status i{width:5px;height:5px;border-radius:50%;background:currentColor;opacity:.8}",
      ".bc-page .bc-status.running{background:var(--brand-soft);color:var(--brand-ink)}",
      ".bc-page .bc-status.running i{animation:bc-pulse 1.4s ease-in-out infinite}",
      ".bc-page .bc-status.done{background:#e8f5ee;color:#067647}",
      ".bc-page .bc-status.paused{background:#fff4e5;color:#b54708}",
      ".bc-page .bc-status.error{background:#fde8e7;color:#b42318}",
      "@keyframes bc-pulse{0%,100%{opacity:.35;transform:scale(.85)}50%{opacity:1;transform:scale(1.15)}}",
      ".bc-page .bc-meta{display:flex;align-items:center;gap:5px 13px;flex-wrap:wrap;color:var(--muted);font-size:11px;margin-top:4px}",
      ".bc-page .bc-meta span{display:inline-flex;align-items:center;gap:4px;min-width:0}",
      ".bc-page .bc-meta .icon{width:12px;height:12px;color:var(--subtle);flex:0 0 12px}",
      ".bc-page .bc-runline{display:flex;align-items:center;gap:9px;margin-top:10px;max-width:520px}",
      ".bc-page .bc-runline .bc-progress{flex:1}",
      ".bc-page .bc-progress-label{color:var(--subtle);font-size:10px;white-space:nowrap;font-variant-numeric:tabular-nums}",
      ".bc-page .bc-campaign-foot{display:flex;align-items:center;gap:6px 12px;flex-wrap:wrap;margin-top:9px;color:var(--subtle);font-size:10.5px}",
      ".bc-page .bc-campaign-foot strong{color:var(--ink-soft);font-weight:600;font-variant-numeric:tabular-nums}",
      ".bc-page .bc-foot-item{display:inline-flex;align-items:center;gap:4px;white-space:nowrap}",
      ".bc-page .bc-campaign-actions{display:flex;align-items:center;justify-content:flex-end;gap:5px;flex-wrap:wrap;max-width:230px}",
      ".bc-page .bc-campaign-actions .button{min-height:30px;padding:4px 9px;font-size:11px}",
      ".bc-page .bc-campaign-actions .button.icon-only{width:30px;padding:0}",
      ".bc-page .bc-campaign-actions .icon{width:14px;height:14px}",
      ".bc-page .bc-campaign-actions .button.primary .icon{width:13px;height:13px}",
      ".bc-page .bc-log-card{margin-top:18px;overflow:hidden}",
      ".bc-page .bc-log-head{display:flex;align-items:flex-start;justify-content:space-between;gap:12px;padding:16px 18px 12px;flex-wrap:wrap}",
      ".bc-page .bc-log-head h2{margin:0;font-size:14px;font-weight:650}",
      ".bc-page .bc-log-head p{margin:2px 0 0;color:var(--muted);font-size:11.5px}",
      ".bc-page .bc-log-list{max-height:330px;overflow:auto;background:var(--surface-soft);border-top:1px solid var(--line)}",
      ".bc-page .bc-log-line{display:flex;align-items:flex-start;gap:10px;padding:7px 15px;border-bottom:1px solid var(--line);font-size:11.5px;line-height:1.5}",
      ".bc-page .bc-log-line:last-child{border-bottom:0}",
      ".bc-page .bc-log-time{flex:0 0 auto;color:var(--subtle);font-family:'Cascadia Mono',Consolas, Cairo, monospace;font-size:10px;direction:ltr;padding-top:1px}",
      ".bc-page .bc-log-text{min-width:0;overflow-wrap:anywhere;white-space:pre-wrap}",
      ".bc-page .bc-log-empty{padding:30px 18px;text-align:center;color:var(--muted);font-size:12px}",
      ".bc-page .bc-log-empty .icon{width:22px;height:22px;color:var(--subtle);display:block;margin:0 auto 7px}",
      ".bc-page .bc-ltr{direction:ltr;unicode-bidi:isolate;display:inline-block}",
      ".bc-page .bc-status-caveat{margin-top:10px}",
      ".bc-page .bc-campaign-actions button:disabled{opacity:.45;cursor:not-allowed}",
      ".bc-page .bc-actions{display:flex;align-items:center;gap:6px;flex-wrap:wrap}",
      ".modal.bc-modal{width:min(900px,100%);max-height:calc(100vh - 32px);display:flex;flex-direction:column}",
      ".modal.bc-modal .modal-body{overflow:auto;max-height:calc(100vh - 172px);padding:16px 20px}",
      ".modal.bc-limits-modal{width:min(520px,100%)}",
      ".bc-editor{display:flex;flex-direction:column;gap:0}",
      ".bc-form-section{border-top:1px solid var(--line);padding-top:14px;margin-top:14px}",
      ".bc-form-section:first-child{border-top:0;padding-top:0;margin-top:0}",
      ".bc-form-title{display:flex;align-items:center;gap:8px;margin-bottom:10px;font-size:11.5px;font-weight:650;color:var(--ink-soft)}",
      ".bc-form-title .bc-step{width:20px;height:20px;border-radius:6px;background:var(--brand-soft);color:var(--brand-ink);display:grid;place-items:center;font-size:10px;font-weight:700}",
      ".bc-editor .field input,.bc-editor .field select,.bc-editor .field textarea{width:100%}",
      ".bc-editor .field textarea{min-height:96px;resize:vertical;line-height:1.55}",
      ".bc-editor .bc-message-area{min-height:150px!important}",
      ".bc-editor .bc-targets{min-height:112px!important;font-family:'Cascadia Mono',Consolas, Cairo, monospace;font-size:12px;line-height:1.65}",
      ".bc-editor-row{display:grid;grid-template-columns:1fr 1fr;gap:12px}",
      ".bc-seg{display:inline-flex;align-items:center;gap:2px;padding:2px;border:1px solid var(--line);border-radius:9px;background:var(--surface-soft);flex-wrap:wrap}",
      ".bc-seg button{border:0;border-radius:7px;background:transparent;color:var(--muted);font-size:11.5px;font-weight:600;padding:6px 12px;display:inline-flex;align-items:center;gap:6px;cursor:pointer}",
      ".bc-seg button .icon{width:13px;height:13px}",
      ".bc-seg button.active{background:var(--surface);color:var(--ink);box-shadow:var(--shadow-xs)}",
      ".bc-chips{display:flex;align-items:center;gap:5px;flex-wrap:wrap;margin-top:7px}",
      ".bc-chip{border:1px solid var(--line);background:var(--surface-soft);color:var(--ink-soft);border-radius:6px;padding:3px 7px;font-size:10px;font-family:'Cascadia Mono',Consolas, Cairo, monospace;cursor:pointer}",
      ".bc-chip:hover{border-color:var(--brand);background:var(--brand-soft);color:var(--brand-ink)}",
      ".bc-inline{display:flex;align-items:center;gap:8px;flex-wrap:wrap;margin-top:8px}",
      ".bc-inline select{height:32px;border:1px solid var(--line);border-radius:8px;background:var(--surface);padding:0 8px;font-size:11.5px;max-width:100%}",
      ".bc-count{color:var(--muted);font-size:10.5px;margin-inline-start:auto}",
      ".bc-import-info{font-size:10.5px;color:var(--muted);margin-top:4px;min-height:14px}",
      ".bc-target-tools{display:flex;align-items:center;gap:6px;flex-wrap:wrap;margin-top:7px}",
      ".bc-attach{display:flex;align-items:center;gap:10px;padding:10px 11px;border:1px dashed var(--line-strong);border-radius:10px;background:var(--surface-soft);flex-wrap:wrap}",
      ".bc-attach-icon{width:34px;height:34px;border-radius:9px;display:grid;place-items:center;background:var(--surface);color:var(--muted);flex:0 0 34px}",
      ".bc-attach-copy{min-width:0;flex:1}",
      ".bc-attach-copy strong{display:block;font-size:11.5px;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".bc-attach-copy small{display:block;color:var(--muted);font-size:10px;margin-top:1px}",
      ".bc-attach-actions{display:flex;gap:5px;flex-wrap:wrap}",
      ".bc-attach-preview{margin-top:7px}",
      ".bc-attach-preview img{max-height:130px;max-width:100%;border-radius:9px;border:1px solid var(--line);background:#fff}",
      ".bc-days{display:flex;gap:6px;flex-wrap:wrap;margin-top:5px}",
      ".bc-day{display:inline-flex;align-items:center;gap:5px;border:1px solid var(--line);border-radius:7px;background:var(--surface);padding:5px 8px;font-size:11px;cursor:pointer;user-select:none}",
      ".bc-day input{accent-color:var(--brand);margin:0}",
      ".bc-hint{color:var(--muted);font-size:10.5px;line-height:1.5;margin:4px 0 0}",
      ".bc-preview-controls{display:grid;grid-template-columns:1fr 1fr auto;gap:8px;align-items:end}",
      ".bc-preview-out{white-space:pre-wrap;min-height:58px;background:var(--brand-soft);border:1px solid var(--brand-line-soft);border-radius:10px;padding:11px 13px;font-size:12.5px;line-height:1.65;color:var(--brand-ink);margin-top:8px;overflow-wrap:anywhere}",
      ".bc-preview-out.empty{background:var(--surface-soft);border-color:var(--line);color:var(--muted);font-size:11.5px}",
      ".bc-switch-row{display:flex;align-items:flex-start;gap:9px;padding:9px 10px;border:1px solid var(--line);border-radius:9px;background:var(--surface-soft);cursor:pointer}",
      ".bc-switch-row input{width:16px;height:16px;margin:2px 0 0;accent-color:var(--brand);flex:0 0 16px}",
      ".bc-switch-row span{display:flex;flex-direction:column;gap:1px}",
      ".bc-switch-row strong{font-size:11.5px;font-weight:600}",
      ".bc-switch-row small{color:var(--muted);font-size:10px;line-height:1.4}",
      ".bc-banner{margin-bottom:10px}",
      "html[dir=\"rtl\"] .bc-page .bc-play{transform:scaleX(-1)}",
      "html[dir=\"rtl\"] .bc-page .bc-campaign-actions{justify-content:flex-start}",
      "html[dir=\"rtl\"] .bc-page .bc-safety-title p{text-align:right}",
      "@media(max-width:860px){.bc-page .bc-safety-grid,.bc-page .bc-stats{grid-template-columns:repeat(2,minmax(0,1fr))}.bc-page .bc-campaign{grid-template-columns:40px minmax(0,1fr)}.bc-page .bc-campaign-actions{grid-column:1/-1;max-width:none;justify-content:flex-start}.bc-editor-row{grid-template-columns:1fr}.bc-preview-controls{grid-template-columns:1fr 1fr}.bc-preview-controls .button{grid-column:1/-1}}",
      "@media(max-width:560px){.bc-page{padding:20px 16px 48px}.bc-page .bc-safety-grid,.bc-page .bc-stats{grid-template-columns:1fr}.bc-page .bc-campaign-actions .button span{display:none}.bc-preview-controls{grid-template-columns:1fr}.bc-page .bc-log-head{flex-direction:column}.modal.bc-modal .modal-body{max-height:calc(100vh - 150px)}}",
      "@media(prefers-reduced-motion:reduce){.bc-page .bc-status.running i{animation:none}.bc-page .bc-progress>span{transition:none}}"
    ].join("\n");
    document.head.appendChild(style);
  }

  // WhatsApp's live state from the app (the snapshot's copy is only a fallback for older hosts).
  function waConnected() {
    if (ui.whatsapp) return ui.whatsapp().connected;
    return !state.loaded || state.connected;
  }

  window.addEventListener("yajes:connection", function () {
    if (activeRoute()) paint();
  });

  function safetyHtml() {
    var settings = settingsValue();
    var daily = dailyValue();
    var paused = !!(state.safety && state.safety.paused);
    var centerPaused = !!(state.safety && state.safety.centerPaused);
    var connected = waConnected();
    var cap = Number(settings.dailyCap) || 80;
    var sent = Number(daily.sent) || 0;
    var remaining = Math.max(0, cap - sent);
    var pct = cap > 0 ? Math.min(100, Math.round((sent / cap) * 100)) : 0;
    var capReached = sent >= cap;
    var validateOn = !!settings.validateNumbers;
    var disconnectOn = !!settings.pauseOnDisconnect;
    var notices = "";
    if (centerPaused) {
      notices += '<div class="notice warning bc-notice">' + icon("pause") + "<span>" + esc(t("broadcast.safetyCenterPaused")) + "</span></div>";
    } else if (paused) {
      notices += '<div class="notice warning bc-notice">' + icon("pause") + "<span>" + esc(t("broadcast.safetyPaused")) + "</span></div>";
    }
    if (!connected) {
      // Said once, with the button that fixes it (the flags below do not repeat it).
      notices += ui.whatsappNotice ? ui.whatsappNotice("broadcast.offline").replace('class="notice warning', 'class="notice warning bc-notice') : '<div class="notice warning bc-notice">' + icon("wifi") + "<span>" + esc(t("broadcast.offline")) + ' <button class="text-link" data-action="connect">' + esc(t("broadcast.connect")) + "</button></span></div>";
    }
    if (capReached) {
      notices += '<div class="notice warning bc-notice">' + icon("alert") + "<span>" + esc(t("broadcast.capReached")) + "</span></div>";
    }
    return '<div class="card bc-safety">' +
      '<div class="bc-safety-top">' +
        '<div class="bc-safety-title">' +
          '<span class="bc-safety-mark">' + icon(paused ? "pause" : "target") + "</span>" +
          "<div><h2>" + esc(t("broadcast.safetyTitle")) + "</h2><p>" + esc(t("broadcast.safetySubtitle")) + "</p></div>" +
        "</div>" +
        '<button class="button secondary small" data-action="broadcast-limits">' + icon("settings") + esc(t("broadcast.editLimits")) + "</button>" +
      "</div>" +
      notices +
      '<div class="bc-safety-grid">' +
        '<div class="bc-metric"><span>' + esc(t("broadcast.dailyCap")) + "</span><strong>" + num(cap) + "</strong></div>" +
        '<div class="bc-metric"><span>' + esc(t("broadcast.delay")) + "</span><strong>" + esc(t("broadcast.delayValue", { min: num(settings.minDelay), max: num(settings.maxDelay) })) + "</strong></div>" +
        '<div class="bc-metric"><span>' + esc(t("broadcast.today")) + "</span><strong>" + esc(t("broadcast.todaySent", { sent: num(sent), cap: num(cap) })) + "</strong></div>" +
        '<div class="bc-metric"><span>' + esc(t("broadcast.remainingLabel")) + "</span><strong>" + esc(t("broadcast.remaining", { count: num(remaining) })) + "</strong></div>" +
      "</div>" +
      '<div class="bc-flags">' +
        (connected ? '<span class="bc-flag on">' + icon("wifi") + esc(t("broadcast.connected")) + "</span>" : "") +
        '<span class="bc-flag ' + (validateOn ? "on" : "off") + '">' + icon("check") + esc(validateOn ? t("broadcast.validateOn") : t("broadcast.validateOff")) + "</span>" +
        '<span class="bc-flag ' + (disconnectOn ? "on" : "off") + '">' + icon("pause") + esc(disconnectOn ? t("broadcast.pauseOnDisconnectOn") : t("broadcast.pauseOnDisconnectOff")) + "</span>" +
      "</div>" +
      '<div class="bc-cap">' +
        '<div class="bc-cap-head"><span>' + esc(t("broadcast.today")) + "</span><strong>" + ltr(num(sent) + " / " + num(cap)) + "</strong></div>" +
        '<div class="bc-progress"><span style="width:' + pct + '%"></span></div>' +
        '<div class="bc-cap-foot"><span>' + esc(t("broadcast.remaining", { count: num(remaining) })) + "</span><span>" + esc(t("broadcast.delay")) + ": " + esc(t("broadcast.delayValue", { min: num(settings.minDelay), max: num(settings.maxDelay) })) + "</span></div>" +
      "</div>" +
    "</div>";
  }

  function statsHtml() {
    var running = state.campaigns.filter(function (campaign) { return normalizedStatus(campaign.status) === "running"; }).length;
    var scheduled = state.campaigns.filter(scheduleActive).length;
    var daily = dailyValue();
    return '<div class="bc-stat"><span class="bc-stat-icon">' + icon("campaigns") + "</span><div><strong>" + num(state.campaigns.length) + "</strong><span>" + esc(t("broadcast.statsCampaigns")) + "</span></div></div>" +
      '<div class="bc-stat"><span class="bc-stat-icon">' + icon("play") + "</span><div><strong>" + num(running) + "</strong><span>" + esc(t("broadcast.statsRunning")) + "</span></div></div>" +
      '<div class="bc-stat"><span class="bc-stat-icon">' + icon("clock") + "</span><div><strong>" + num(scheduled) + "</strong><span>" + esc(t("broadcast.statsScheduled")) + "</span></div></div>" +
      '<div class="bc-stat"><span class="bc-stat-icon">' + icon("check") + "</span><div><strong>" + num(daily.sent) + "</strong><span>" + esc(t("broadcast.statsSentToday")) + "</span></div></div>";
  }

  function statusBadge(status) {
    var value = normalizedStatus(status);
    return '<span class="bc-status ' + value + '"><i></i>' + esc(statusLabel(value)) + "</span>";
  }

  function campaignHtml(campaign) {
    var status = normalizedStatus(campaign.status);
    var kind = normalizedKind(campaign.kind);
    var selected = campaign.id === state.selectedId;
    var running = status === "running";
    var total = Number(campaign.total);
    if (!total && Array.isArray(campaign.targets)) total = campaign.targets.length;
    if (kind === "status") total = 1;
    var cursor = Number(campaign.cursor) || 0;
    if (cursor > total) cursor = total;
    var progress = Number(campaign.progress);
    if (isNaN(progress)) progress = total > 0 ? Math.round((cursor / total) * 100) : 0;
    var showProgress = running || status === "paused" || cursor > 0;
    var canEdit = !running;
    var next = campaign.nextRun ? ltr(campaign.nextRun) : esc(t("broadcast.noNextRun"));
    var last = campaign.lastRun ? ltr(campaign.lastRun) : esc("—");
    var safetyPaused = !!(state.safety && state.safety.paused);
    var centerPaused = !!(state.safety && state.safety.centerPaused);
    var editTitle = canEdit ? t("broadcast.edit") : t("broadcast.editBlocked");
    var deleteTitle = running ? t("broadcast.deleteBlocked") : t("broadcast.delete");
    var runTitle = centerPaused ? t("broadcast.safetyCenterPaused") : (safetyPaused ? t("broadcast.safetyPaused") : t("broadcast.run"));
    var runButton = running
      ? '<button class="button secondary" data-action="broadcast-stop" data-id="' + esc(campaign.id) + '" title="' + esc(t("broadcast.pause")) + '">' + icon("pause") + esc(t("broadcast.pause")) + "</button>"
      : '<button class="button primary" data-action="broadcast-run" data-id="' + esc(campaign.id) + '" title="' + esc(runTitle) + '"' + (safetyPaused ? " disabled" : "") + ">" + icon("play", "bc-play") + esc(t("broadcast.run")) + "</button>";
    // 1.0.21: "Send a test to me" (ux19.js), the rendered message to your own WhatsApp number.
    var testButton = YAJES.ux19
      ? '<button class="button ghost icon-only" data-action="broadcast-test" data-id="' + esc(campaign.id) + '" title="' + esc(t("ux19.test")) + '" aria-label="' + esc(t("ux19.test")) + '"' + (running ? " disabled" : "") + ">" + icon("device") + "</button>"
      : "";
    var retryButton = status === "paused" && campaign.nextRun
      ? '<button class="button ghost" data-action="broadcast-stop" data-id="' + esc(campaign.id) + '" title="' + esc(t("broadcast.cancelRetry")) + '">' + icon("x") + esc(t("broadcast.cancelRetry")) + "</button>"
      : "";
    return '<article class="bc-campaign' + (selected ? " selected" : "") + '" data-campaign-id="' + esc(campaign.id) + '">' +
      '<div class="bc-kind-icon ' + kind + '">' + icon(kindIcon(kind)) + "</div>" +
      '<div class="bc-campaign-main">' +
        '<div class="bc-campaign-title"><h3 dir="auto" title="' + esc(campaign.name) + '">' + esc(campaign.name || "—") + "</h3>" + statusBadge(status) +
          (campaign.enabled ? "" : '<span class="badge proxy">' + esc(t("broadcast.disabled")) + "</span>") +
        "</div>" +
        '<div class="bc-meta">' +
          "<span>" + icon(kindIcon(kind)) + esc(kindLabel(kind)) + "</span>" +
          "<span>" + icon("target") + esc(targetText(campaign)) + "</span>" +
          "<span>" + icon("clock") + scheduleText(campaign) + "</span>" +
        "</div>" +
        (showProgress ? '<div class="bc-runline"><div class="bc-progress"><span style="width:' + Math.max(0, Math.min(100, progress)) + '%"></span></div><span class="bc-progress-label">' + ltr(cursor + " / " + total) + "</span></div>" : "") +
        '<div class="bc-campaign-foot">' +
          '<span class="bc-foot-item">' + esc(t("broadcast.sent")) + ": <strong>" + num(campaign.sent) + "</strong></span>" +
          '<span class="bc-foot-item">' + esc(t("broadcast.failed")) + ": <strong>" + num(campaign.failed) + "</strong></span>" +
          '<span class="bc-foot-item">' + esc(t("broadcast.skipped")) + ": <strong>" + num(campaign.skipped) + "</strong></span>" +
          '<span class="bc-foot-item">' + esc(t("broadcast.lastRun")) + ": " + last + "</span>" +
          '<span class="bc-foot-item">' + esc(t("broadcast.nextRun")) + ": " + next + "</span>" +
        "</div>" +
      "</div>" +
      '<div class="bc-campaign-actions">' +
        runButton +
        retryButton +
        testButton +
        '<button class="button ghost" data-action="broadcast-edit" data-id="' + esc(campaign.id) + '" title="' + esc(editTitle) + '"' + (canEdit ? "" : " disabled") + ">" + icon("compose") + esc(t("broadcast.edit")) + "</button>" +
        '<button class="button ghost" data-action="broadcast-log" data-id="' + esc(campaign.id) + '" title="' + esc(t("broadcast.logs")) + '">' + icon("message") + esc(t("broadcast.logs")) + "</button>" +
        '<button class="button ghost icon-only" data-action="broadcast-export" data-id="' + esc(campaign.id) + '" title="' + esc(t("broadcast.export")) + '" aria-label="' + esc(t("broadcast.export")) + '">' + icon("download") + "</button>" +
        '<button class="button danger icon-only" data-action="broadcast-delete" data-id="' + esc(campaign.id) + '" title="' + esc(deleteTitle) + '" aria-label="' + esc(t("broadcast.delete")) + '"' + (running ? " disabled" : "") + ">" + icon("trash") + "</button>" +
      "</div>" +
    "</article>";
  }

  function listHtml() {
    if (!state.loaded) {
      return '<div class="card"><div class="empty-state"><div class="empty-icon">' + icon("refresh") + "</div><p>" + esc(t("broadcast.loading")) + "</p></div></div>";
    }
    if (state.error && !state.campaigns.length) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
    }
    if (!state.campaigns.length) {
      return '<div class="card">' + ui.emptyState("campaigns", t("broadcast.emptyTitle"), t("broadcast.emptyBody"),
        '<button class="button primary" data-action="broadcast-new">' + icon("plus") + esc(t("broadcast.newCampaign")) + "</button>") + "</div>";
    }
    return state.campaigns.map(campaignHtml).join("");
  }

  function logLineHtml(line) {
    var text = String(line || "");
    var match = text.match(/^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})\s+([\s\S]*)$/);
    if (!match) {
      return '<div class="bc-log-line"><span class="bc-log-time">·</span><span class="bc-log-text" dir="auto">' + esc(text) + "</span></div>";
    }
    return '<div class="bc-log-line"><span class="bc-log-time">' + esc(match[1].substring(5)) + '</span><span class="bc-log-text" dir="auto">' + esc(match[2]) + "</span></div>";
  }

  function logHtml() {
    var campaign = selectedCampaign();
    if (!campaign) {
      return '<div class="card bc-log-card" id="bc-log-card">' +
        '<div class="bc-log-head"><div><h2>' + esc(t("broadcast.logTitle")) + "</h2><p>" + esc(t("broadcast.selectForLog")) + "</p></div></div>" +
        '<div class="bc-log-empty">' + icon("message") + esc(t("broadcast.selectForLog")) + "</div>" +
      "</div>";
    }
    var log = Array.isArray(campaign.log) ? campaign.log : [];
    var body = log.length ? log.map(logLineHtml).join("") : '<div class="bc-log-empty">' + icon("clock") + esc(t("broadcast.logEmpty")) + "</div>";
    return '<div class="card bc-log-card" id="bc-log-card">' +
      '<div class="bc-log-head">' +
        "<div><h2>" + esc(t("broadcast.logFor", { name: campaign.name || "—" })) + "</h2><p>" + esc(t("broadcast.logHint")) + "</p></div>" +
        '<div class="bc-actions"><button class="button secondary small" data-action="broadcast-export" data-id="' + esc(campaign.id) + '">' + icon("download") + esc(t("broadcast.export")) + "</button></div>" +
      "</div>" +
      '<div class="bc-log-list" id="bc-log-list">' + body + "</div>" +
    "</div>";
  }

  function bannerHtml() {
    if (!state.error || !state.campaigns.length) return "";
    return '<div class="notice warning bc-banner">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
  }

  function paintLog() {
    var host = document.getElementById("bc-log-card");
    if (!host) return;
    var old = document.getElementById("bc-log-list");
    var pinned = state.scrollLogBottom;
    var position = 0;
    if (old) {
      position = old.scrollTop;
      if (!pinned) pinned = old.scrollHeight - old.scrollTop - old.clientHeight < 28;
    }
    host.innerHTML = logHtml();
    var next = document.getElementById("bc-log-list");
    if (next) {
      next.scrollTop = pinned ? next.scrollHeight : position;
      next.onscroll = function () {
        state.scrollLogBottom = next.scrollHeight - next.scrollTop - next.clientHeight < 28;
      };
    }
    state.scrollLogBottom = false;
  }

  function paint() {
    var banner = document.getElementById("bc-banner");
    if (banner) banner.innerHTML = bannerHtml();
    var safety = document.getElementById("bc-safety");
    if (safety) safety.innerHTML = safetyHtml();
    var stats = document.getElementById("bc-stats");
    if (stats) stats.innerHTML = statsHtml();
    var count = document.getElementById("bc-count");
    if (count) count.textContent = t("broadcast.campaignCount", { count: num(state.campaigns.length) });
    var list = document.getElementById("bc-list");
    if (list) list.innerHTML = listHtml();
    paintLog();
  }

  function applySnapshot(data) {
    data = data || {};
    state.campaigns = Array.isArray(data.campaigns) ? data.campaigns : [];
    state.settings = Object.assign({}, DEFAULT_SETTINGS, data.settings || {});
    state.daily = Object.assign({ date: "", sent: 0, capReached: false }, data.daily || {});
    state.safety = Object.assign({ paused: false, filePaused: false, centerPaused: false, file: "" }, data.safety || {});
    state.engine = Object.assign({ running: false, busy: false, campaignId: "", stopRequested: false }, data.engine || {});
    state.connected = !!data.connected;
    if (state.selectedId && !campaignById(state.selectedId)) state.selectedId = "";
  }

  function refreshState(silent) {
    if (state.loading) return;
    state.loading = true;
    ui.bridge.send("broadcast.state", {}, 15000).then(function (data) {
      applySnapshot(data);
      state.loaded = true;
      state.error = "";
      if (activeRoute()) paint();
    }).catch(function (error) {
      if (!silent || !state.loaded) {
        state.error = error.message || t("broadcast.loadFailed");
        state.loaded = true;
      }
      if (activeRoute()) paint();
    }).finally(function () {
      state.loading = false;
    });
  }

  function loadTemplates(after) {
    if (typeof after === "function") state.templateWaiters.push(after);
    if (state.templatesLoaded || state.templatesLoading) {
      if (state.templatesLoaded) flushTemplateWaiters();
      return;
    }
    state.templatesLoading = true;
    ui.bridge.send("broadcast.templates", {}, 15000).then(function (data) {
      state.templates = Array.isArray(data && data.templates) ? data.templates : [];
      state.templatesLoaded = true;
    }).catch(function () {
      state.templates = [];
      state.templatesLoaded = true;
    }).finally(function () {
      state.templatesLoading = false;
      flushTemplateWaiters();
    });
  }

  function flushTemplateWaiters() {
    var waiters = state.templateWaiters.slice();
    state.templateWaiters = [];
    for (var index = 0; index < waiters.length; index++) {
      try { waiters[index](); } catch (_) { }
    }
  }

  function templateName(template) {
    var arabic = (ui.state().language || "en") === "ar";
    return arabic ? (template.nameAr || template.nameEn || "") : (template.nameEn || template.nameAr || "");
  }

  function templateText(template) {
    var arabic = (ui.state().language || "en") === "ar";
    return arabic ? (template.textAr || template.textEn || "") : (template.textEn || template.textAr || "");
  }

  function templateOptionsHtml() {
    if (!state.templatesLoaded) return '<option value="">' + esc(t("broadcast.loadingTemplates")) + "</option>";
    if (!state.templates.length) return '<option value="">' + esc(t("broadcast.noTemplates")) + "</option>";
    return '<option value="">' + esc(t("broadcast.chooseTemplate")) + "</option>" + state.templates.map(function (template, index) {
      return '<option value="' + index + '">' + esc(templateName(template)) + "</option>";
    }).join("");
  }

  function attachObject(editor) {
    if (editor.removeAttach) return null;
    return editor.newAttach || editor.existingAttach || null;
  }

  function attachIsImage(attach) {
    if (!attach) return false;
    var mime = String(attach.mime || "").toLowerCase();
    var name = String(attach.fileName || "").toLowerCase();
    if (mime.indexOf("image/") === 0) return true;
    return /\.(png|jpe?g|webp|gif)$/.test(name);
  }

  function attachBoxHtml(editor) {
    var attach = attachObject(editor);
    var statusMode = editor.kind === "status";
    if (!attach) {
      return '<div class="bc-attach">' +
        '<span class="bc-attach-icon">' + icon(statusMode ? "spark" : "upload") + "</span>" +
        '<div class="bc-attach-copy"><strong>' + esc(t("broadcast.noFile")) + "</strong><small>" + esc(statusMode ? t("broadcast.statusFileHint") : t("broadcast.fileHint")) + "</small></div>" +
        '<div class="bc-attach-actions"><button type="button" class="button secondary small" data-bc-attach="choose">' + icon("upload") + esc(statusMode ? t("broadcast.chooseStatusImage") : t("broadcast.chooseFile")) + "</button></div>" +
      "</div>";
    }
    var kind = attachIsImage(attach) ? "image" : "audio";
    var preview = "";
    if (kind === "image" && editor.newAttach && (Number(editor.newAttach.size) || 0) < 2 * 1024 * 1024) {
      preview = '<div class="bc-attach-preview"><img src="data:' + esc(editor.newAttach.mime || "image/jpeg") + ";base64," + esc(editor.newAttach.base64) + '" alt=""></div>';
    }
    return '<div class="bc-attach">' +
      '<span class="bc-attach-icon">' + icon(kind === "image" ? "upload" : "activity") + "</span>" +
      '<div class="bc-attach-copy"><strong title="' + esc(attach.fileName) + '">' + esc(attach.fileName || "—") + "</strong><small>" + esc(kind === "image" ? t("broadcast.attachmentImage") : t("broadcast.attachmentAudio")) + (attach.size ? " · " + esc(formattedSize(attach.size)) : "") + "</small></div>" +
      '<div class="bc-attach-actions"><button type="button" class="button ghost small" data-bc-attach="choose">' + esc(t("broadcast.changeFile")) + '</button><button type="button" class="button danger small" data-bc-attach="remove">' + esc(t("broadcast.removeFile")) + "</button></div>" +
      "</div>" + preview;
  }

  function refreshAttachBox(body, editor) {
    var box = body.querySelector("#bc-attach-box");
    if (!box) return;
    box.innerHTML = attachBoxHtml(editor);
    bindAttachBox(body, editor);
    var hint = body.querySelector("#bc-attach-hint");
    if (hint) hint.textContent = editor.kind === "status" ? t("broadcast.statusFileHint") : t("broadcast.fileHint");
  }

  function bindAttachBox(body, editor) {
    var choose = body.querySelector('[data-bc-attach="choose"]');
    if (choose) choose.onclick = function () { pickAttachment(body, editor); };
    var remove = body.querySelector('[data-bc-attach="remove"]');
    if (remove) remove.onclick = function () {
      editor.newAttach = null;
      if (editor.existingAttach) editor.removeAttach = true;
      refreshAttachBox(body, editor);
    };
  }

  function editorHtml(campaign, editor) {
    var kind = editor.kind;
    var schedule = Object.assign({ mode: "once", date: defaultDate(), time: defaultTime(), days: [1, 3, 5] }, campaign.schedule || {});
    if (!Array.isArray(schedule.days)) schedule.days = [1, 3, 5];
    var targets = Array.isArray(campaign.targets) ? campaign.targets.join("\n") : "";
    var mode = String(schedule.mode || "once").toLowerCase();
    var days = [0, 1, 2, 3, 4, 5, 6];
    return '<div class="bc-editor">' +
      '<div class="bc-form-section">' +
        '<div class="bc-form-title"><span class="bc-step">1</span>' + esc(t("broadcast.basics")) + "</div>" +
        '<div class="bc-editor-row">' +
          '<label class="field"><span>' + esc(t("broadcast.name")) + '</span><input id="bc-f-name" type="text" dir="auto" maxlength="120" value="' + esc(campaign.name || "") + '" placeholder="' + esc(t("broadcast.namePlaceholder")) + '"></label>' +
          '<div class="field"><span>' + esc(t("broadcast.kind")) + "</span>" +
            '<div class="bc-seg" id="bc-kind">' +
              '<button type="button" data-bc-kind="broadcast" class="' + (kind === "broadcast" ? "active" : "") + '">' + icon("target") + esc(t("broadcast.kind.broadcast")) + "</button>" +
              '<button type="button" data-bc-kind="group" class="' + (kind === "group" ? "active" : "") + '">' + icon("contacts") + esc(t("broadcast.kind.group")) + "</button>" +
              '<button type="button" data-bc-kind="status" class="' + (kind === "status" ? "active" : "") + '">' + icon("spark") + esc(t("broadcast.kind.status")) + "</button>" +
            "</div>" +
            '<p class="bc-hint" id="bc-kind-hint">' + esc(t("broadcast.kind." + kind + "Hint")) + "</p>" +
          "</div>" +
        "</div>" +
        '<label class="bc-switch-row mt-12"><input id="bc-f-enabled" type="checkbox"' + (campaign.enabled !== false ? " checked" : "") + '><span><strong>' + esc(t("broadcast.enabled")) + "</strong><small>" + esc(t("broadcast.enabledHint")) + "</small></span></label>" +
      "</div>" +
      '<div class="bc-form-section" id="bc-targets-wrap">' +
        '<div class="bc-form-title"><span class="bc-step">2</span>' + esc(t("broadcast.audience")) + "</div>" +
        '<label class="field"><span id="bc-targets-label">' + esc(t("broadcast.targets")) + '</span><textarea id="bc-f-targets" class="paste-area bc-targets" dir="ltr" spellcheck="false" placeholder="' + esc(t("broadcast.targetsPlaceholder")) + '">' + esc(targets) + "</textarea></label>" +
        '<div class="bc-target-tools" id="bc-target-tools">' +
          '<button type="button" class="button secondary small" id="bc-import">' + icon("refresh") + esc(t("broadcast.import")) + "</button>" +
          '<button type="button" class="button ghost small" id="bc-csv">' + icon("upload") + esc(t("broadcast.importCsv")) + "</button>" +
          '<span class="bc-count" id="bc-target-count"></span>' +
        "</div>" +
        '<p class="bc-hint" id="bc-target-hint">' + esc(t("broadcast.numbersHint")) + "</p>" +
        '<div class="bc-import-info" id="bc-import-info"></div>' +
      "</div>" +
      '<div class="bc-form-section">' +
        '<div class="bc-form-title"><span class="bc-step">3</span>' + esc(t("broadcast.message")) + "</div>" +
        '<label class="field"><textarea id="bc-f-message" class="paste-area bc-message-area" dir="auto" spellcheck="false" placeholder="' + esc(t("broadcast.messagePlaceholder")) + '">' + esc(campaign.message || "") + "</textarea></label>" +
        '<p class="bc-hint">' + esc(t("broadcast.messageHint")) + "</p>" +
        '<div class="bc-chips" id="bc-chips"><span class="text-xs subtle">' + esc(t("broadcast.variables")) + "</span>" +
          ["[NAME]", "[PHONE]", "[DATE]", "[TIME]", "[DAY]", "[RANDOM]"].map(function (token) {
            return '<button type="button" class="bc-chip" data-token="' + esc(token) + '">' + esc(token) + "</button>";
          }).join("") +
          '<button type="button" class="bc-chip" data-token="{a|b}" data-label="' + esc(t("broadcast.varChoice")) + '">{a|b}</button>' +
        "</div>" +
        '<div id="bc-kit"></div>' +
        '<div class="bc-inline"><span class="text-xs subtle">' + esc(t("broadcast.template")) + '</span><select id="bc-f-template">' + templateOptionsHtml() + "</select></div>" +
      "</div>" +
      '<div class="bc-form-section">' +
        '<div class="bc-form-title"><span class="bc-step">4</span>' + esc(t("broadcast.attachment")) + "</div>" +
        '<div id="bc-attach-box">' + attachBoxHtml(editor) + "</div>" +
        '<p class="bc-hint" id="bc-attach-hint">' + esc(editor.kind === "status" ? t("broadcast.statusFileHint") : t("broadcast.fileHint")) + "</p>" +
      "</div>" +
      '<div class="bc-form-section">' +
        '<div class="bc-form-title"><span class="bc-step">5</span>' + esc(t("broadcast.schedule")) + "</div>" +
        '<div class="bc-editor-row">' +
          '<div class="field"><span>' + esc(t("broadcast.mode")) + "</span>" +
            '<div class="bc-seg" id="bc-mode">' +
              '<button type="button" data-bc-mode="once" class="' + (mode === "once" ? "active" : "") + '">' + esc(t("broadcast.schedule.once")) + "</button>" +
              '<button type="button" data-bc-mode="daily" class="' + (mode === "daily" ? "active" : "") + '">' + esc(t("broadcast.schedule.daily")) + "</button>" +
              '<button type="button" data-bc-mode="weekly" class="' + (mode === "weekly" ? "active" : "") + '">' + esc(t("broadcast.schedule.weekly")) + "</button>" +
            "</div>" +
          "</div>" +
          '<div class="bc-editor-row">' +
            '<label class="field" id="bc-date-wrap"><span>' + esc(t("broadcast.date")) + '</span><input id="bc-f-date" type="date" value="' + esc(schedule.date || defaultDate()) + '"></label>' +
            '<label class="field"><span>' + esc(t("broadcast.time")) + '</span><input id="bc-f-time" type="time" value="' + esc(schedule.time || defaultTime()) + '"></label>' +
          "</div>" +
        "</div>" +
        '<div class="mt-12" id="bc-days-wrap"><span class="text-xs subtle">' + esc(t("broadcast.days")) + '</span><div class="bc-days">' + days.map(function (day) {
          return '<label class="bc-day"><input type="checkbox" value="' + day + '"' + (schedule.days.indexOf(day) >= 0 ? " checked" : "") + ">" + esc(dayName(day)) + "</label>";
        }).join("") + "</div></div>" +
        '<p class="bc-hint">' + esc(t("broadcast.scheduleHint")) + "</p>" +
        calendarRowHtml(campaign) +
      "</div>" +
      '<div class="bc-form-section">' +
        '<div class="bc-form-title"><span class="bc-step">6</span>' + esc(t("broadcast.preview")) + "</div>" +
        '<p class="bc-hint" style="margin-top:-4px">' + esc(t("broadcast.previewHint")) + "</p>" +
        '<div class="bc-preview-controls mt-8">' +
          '<label class="field"><span>' + esc(t("broadcast.sampleName")) + '</span><input id="bc-preview-name" type="text" value="' + esc((ui.state().language || "en") === "ar" ? "أحمد" : "Ahmed") + '"></label>' +
          '<label class="field"><span>' + esc(t("broadcast.samplePhone")) + '</span><input id="bc-preview-phone" type="text" dir="ltr" value="+966500000000"></label>' +
          '<button type="button" class="button secondary" id="bc-preview-button">' + icon("spark") + esc(t("broadcast.previewButton")) + "</button>" +
        "</div>" +
        '<div class="bc-preview-out empty" id="bc-preview-out" dir="auto">' + esc(t("broadcast.previewEmpty")) + "</div>" +
        (YAJES.ux19 ? '<div class="mt-8"><button type="button" class="button secondary" id="bc-test-button">' + icon("device") + esc(t("ux19.test")) + "</button></div>" : "") +
      "</div>" +
      '<p class="bc-hint bc-status-caveat">' + esc(t("broadcast.statusCaveat")) + "</p>" +
    "</div>";
  }

  function synchronizeKindUi(body, editor) {
    var kind = editor.kind;
    body.querySelectorAll("[data-bc-kind]").forEach(function (button) {
      button.classList.toggle("active", button.getAttribute("data-bc-kind") === kind);
    });
    var wrap = body.querySelector("#bc-targets-wrap");
    if (wrap) wrap.style.display = kind === "status" ? "none" : "";
    var hint = body.querySelector("#bc-target-hint");
    if (hint) hint.textContent = kind === "group" ? t("broadcast.groupsHint") : t("broadcast.numbersHint");
    var kindHint = body.querySelector("#bc-kind-hint");
    if (kindHint) kindHint.textContent = t("broadcast.kind." + kind + "Hint");
    var textarea = body.querySelector("#bc-f-targets");
    if (textarea) textarea.placeholder = kind === "group" ? t("broadcast.groupsPlaceholder") : t("broadcast.targetsPlaceholder");
    var importButton = body.querySelector("#bc-import");
    if (importButton) importButton.style.display = kind === "broadcast" ? "" : "none";
    var csvButton = body.querySelector("#bc-csv");
    if (csvButton) csvButton.style.display = kind === "status" ? "none" : "";
    refreshAttachBox(body, editor);
    updateTargetCount(body);
  }

  function synchronizeScheduleUi(body) {
    var mode = getMode(body);
    body.querySelectorAll("[data-bc-mode]").forEach(function (button) {
      button.classList.toggle("active", button.getAttribute("data-bc-mode") === mode);
    });
    var dateWrap = body.querySelector("#bc-date-wrap");
    if (dateWrap) dateWrap.style.display = mode === "once" ? "" : "none";
    var daysWrap = body.querySelector("#bc-days-wrap");
    if (daysWrap) daysWrap.style.display = mode === "weekly" ? "" : "none";
  }

  function getMode(body) {
    var active = body.querySelector("[data-bc-mode].active");
    return active ? active.getAttribute("data-bc-mode") : "once";
  }

  function updateTargetCount(body) {
    var textarea = body.querySelector("#bc-f-targets");
    var target = body.querySelector("#bc-target-count");
    if (!textarea || !target) return;
    var lines = textarea.value.split(/\r?\n/).map(function (line) { return line.trim(); }).filter(Boolean);
    target.textContent = lines.length ? t("broadcast.targetCount", { count: num(lines.length) }) : "";
  }

  function insertAtCursor(textarea, token) {
    if (!textarea) return;
    var start = textarea.selectionStart || 0;
    var end = textarea.selectionEnd || 0;
    var text = textarea.value;
    textarea.value = text.slice(0, start) + token + text.slice(end);
    var position = start + token.length;
    textarea.focus();
    try { textarea.setSelectionRange(position, position); } catch (_) { }
    textarea.dispatchEvent(new Event("input", { bubbles: true }));
  }

  function setPreviewOut(body, text, empty) {
    var out = body.querySelector("#bc-preview-out");
    if (!out) return;
    out.classList.toggle("empty", !!empty);
    out.textContent = text || "";
  }

  function pickAttachment(body, editor) {
    var purpose = editor.kind === "status" ? "status" : "attach";
    ui.bridge.send("broadcast.pick-file", { purpose: purpose }, 600000).then(function (data) {
      if (!data || data.cancelled) return;
      if (!data.base64) return;
      if (editor.kind === "status" && data.kind !== "image") {
        ui.toast(t("broadcast.statusImageRequired"), "warning");
        return;
      }
      editor.newAttach = {
        base64: data.base64,
        fileName: data.fileName || "",
        mime: data.mime || "",
        kind: data.kind || "",
        size: data.size || 0
      };
      editor.removeAttach = false;
      refreshAttachBox(body, editor);
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function importTargets(body, editor) {
    var textarea = body.querySelector("#bc-f-targets");
    if (!textarea) return;
    var text = textarea.value;
    if (!text.trim()) {
      ui.toast(t("broadcast.targetsRequired"), "warning");
      return;
    }
    var info = body.querySelector("#bc-import-info");
    if (editor.kind === "group") {
      var seen = {};
      var groups = [];
      text.split(/\r?\n/).forEach(function (line) {
        var value = line.trim();
        if (!value) return;
        if (value.indexOf(",") >= 0) value = value.substring(value.lastIndexOf(",") + 1).trim();
        if (!value) return;
        var key = value.toLowerCase();
        if (seen[key]) return;
        seen[key] = true;
        groups.push(value);
      });
      textarea.value = groups.join("\n");
      updateTargetCount(body);
      if (info) info.textContent = groups.length ? t("broadcast.importedGroups", { count: num(groups.length) }) : t("broadcast.noGroups");
      if (!groups.length) ui.toast(t("broadcast.noGroups"), "warning");
      return;
    }
    ui.bridge.send("broadcast.import-numbers", { text: text }, 20000).then(function (data) {
      var numbers = Array.isArray(data && data.numbers) ? data.numbers : [];
      textarea.value = numbers.join("\n");
      updateTargetCount(body);
      var parts = [];
      if (numbers.length) parts.push(t("broadcast.imported", { count: num(numbers.length) }));
      if (data && data.duplicates) parts.push(t("broadcast.importedDuplicates", { count: num(data.duplicates) }));
      if (data && data.invalid) parts.push(t("broadcast.importedInvalid", { count: num(data.invalid) }));
      if (info) info.textContent = parts.join(" · ");
      if (!numbers.length) ui.toast(t("broadcast.noNumbers"), "warning");
      else ui.toast(t("broadcast.imported", { count: num(numbers.length) }), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function importCsv(body, editor) {
    ui.bridge.send("broadcast.pick-file", { purpose: "csv", kind: editor.kind }, 600000).then(function (data) {
      if (!data || data.cancelled) return;
      var textarea = body.querySelector("#bc-f-targets");
      if (!textarea || !data.text) return;
      textarea.value = data.text;
      updateTargetCount(body);
      importTargets(body, editor);
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function bindEditor(body, editor) {
    body.querySelectorAll("[data-bc-kind]").forEach(function (button) {
      button.onclick = function () {
        editor.kind = button.getAttribute("data-bc-kind");
        synchronizeKindUi(body, editor);
      };
    });
    body.querySelectorAll("[data-bc-mode]").forEach(function (button) {
      button.onclick = function () {
        button.parentNode.querySelectorAll("[data-bc-mode]").forEach(function (item) { item.classList.remove("active"); });
        button.classList.add("active");
        synchronizeScheduleUi(body);
      };
    });
    var textarea = body.querySelector("#bc-f-targets");
    if (textarea) textarea.addEventListener("input", function () { updateTargetCount(body); });
    var importButton = body.querySelector("#bc-import");
    if (importButton) importButton.onclick = function () { importTargets(body, editor); };
    var csvButton = body.querySelector("#bc-csv");
    if (csvButton) csvButton.onclick = function () { importCsv(body, editor); };
    body.querySelectorAll("[data-token]").forEach(function (button) {
      button.onclick = function () {
        var message = body.querySelector("#bc-f-message");
        var token = button.getAttribute("data-token") || "";
        insertAtCursor(message, token);
      };
    });
    // Phrase library, uniqueness hint and sample variations (composer-kit.js), filled for the sample recipient.
    if (YAJES.composerKit) {
      YAJES.composerKit.mount(body.querySelector("#bc-kit"), body.querySelector("#bc-f-message"), {
        context: function () {
          var sampleName = body.querySelector("#bc-preview-name");
          var samplePhone = body.querySelector("#bc-preview-phone");
          var result = {};
          if (sampleName && sampleName.value.trim()) result.name = sampleName.value.trim();
          if (samplePhone && samplePhone.value.trim()) result.number = samplePhone.value.trim();
          return result;
        }
      });
    }
    var templateSelect = body.querySelector("#bc-f-template");
    if (templateSelect) {
      templateSelect.onchange = function () {
        if (templateSelect.value === "") return;
        var index = Number(templateSelect.value);
        if (isNaN(index) || !state.templates[index]) return;
        var message = body.querySelector("#bc-f-message");
        if (message) {
          message.value = templateText(state.templates[index]);
          message.dispatchEvent(new Event("input", { bubbles: true }));
        }
        templateSelect.value = "";
      };
    }
    var previewButton = body.querySelector("#bc-preview-button");
    if (previewButton) previewButton.onclick = function () { previewMessage(body, editor); };
    var testButton = body.querySelector("#bc-test-button");
    if (testButton) testButton.onclick = function () { testFromEditor(body, editor, testButton); };
    bindAttachBox(body, editor);
    synchronizeKindUi(body, editor);
    synchronizeScheduleUi(body);
    updateTargetCount(body);
    var nameInput = body.querySelector("#bc-f-name");
    if (nameInput) nameInput.focus();

    var select = body.querySelector("#bc-f-template");
    if (select && !state.templatesLoaded) {
      loadTemplates(function () {
        if (!document.body.contains(select)) return;
        select.innerHTML = templateOptionsHtml();
      });
    }
  }

  function previewMessage(body, editor) {
    var message = body.querySelector("#bc-f-message");
    var name = body.querySelector("#bc-preview-name");
    var phone = body.querySelector("#bc-preview-phone");
    var text = message ? message.value : "";
    if (!text.trim()) {
      ui.toast(t("broadcast.previewEmpty"), "warning");
      setPreviewOut(body, t("broadcast.previewEmpty"), true);
      return;
    }
    ui.bridge.send("broadcast.preview", {
      campaignId: editor.campaign.id || "",
      message: text,
      name: name ? name.value.trim() : "",
      number: phone ? phone.value.trim() : ""
    }, 15000).then(function (data) {
      setPreviewOut(body, data && data.text ? data.text : t("broadcast.previewEmpty"), !(data && data.text));
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  // "Send a test to me" from the editor: what is typed now (message, attachment), filled for the sample name and number.
  function testFromEditor(body, editor, button) {
    var message = body.querySelector("#bc-f-message");
    var name = body.querySelector("#bc-preview-name");
    var phone = body.querySelector("#bc-preview-phone");
    var request = {
      id: editor.campaign.id || "",
      kind: editor.kind,
      name: readValue(body, "#bc-f-name"),
      message: message ? message.value : "",
      sampleName: name ? name.value.trim() : "",
      sampleNumber: phone ? phone.value.trim() : ""
    };
    if (editor.newAttach) request.attach = { base64: editor.newAttach.base64, fileName: editor.newAttach.fileName, mime: editor.newAttach.mime };
    else if (editor.removeAttach) request.removeAttachment = true;
    YAJES.ux19.test(request, button, null, "broadcast.test-send");
  }

  function openEditor(campaign) {
    var source = campaign || {
      id: "",
      name: "",
      kind: "broadcast",
      message: "",
      targets: [],
      enabled: true,
      schedule: { mode: "once", date: defaultDate(), time: defaultTime(), days: [] },
      status: "idle",
      sent: 0,
      failed: 0,
      skipped: 0,
      cursor: 0,
      total: 0,
      log: [],
      attach: null,
      createdAt: ""
    };
    var editor = {
      campaign: source,
      kind: normalizedKind(source.kind),
      existingAttach: source.attach || null,
      newAttach: null,
      removeAttach: false,
      saving: false
    };
    var title = campaign ? t("broadcast.editorEdit") : t("broadcast.editorNew");
    var body = ui.showModal(title, t("broadcast.editorHint"), [
      { label: t("common.cancel") },
      {
        label: t("broadcast.save"),
        kind: "primary",
        onClick: function () {
          saveEditor(editor, body);
          return false;
        }
      }
    ]);
    var modal = document.querySelector("#modal-layer .modal");
    if (modal) modal.classList.add("bc-modal");
    body.innerHTML = editorHtml(source, editor);
    bindEditor(body, editor);
    if (campaign) state.selectedId = campaign.id;
  }

  function readCheckbox(body, selector) {
    var input = body.querySelector(selector);
    return !!(input && input.checked);
  }

  function readValue(body, selector) {
    var input = body.querySelector(selector);
    return input ? input.value : "";
  }

  function readDays(body) {
    var result = [];
    body.querySelectorAll("#bc-days-wrap input[type=checkbox]").forEach(function (input) {
      if (input.checked) result.push(Number(input.value));
    });
    return result.sort(function (a, b) { return a - b; });
  }

  function saveEditor(editor, body) {
    if (editor.saving) return false;
    var nameInput = body.querySelector("#bc-f-name");
    var name = readValue(body, "#bc-f-name").trim();
    if (!name) {
      ui.toast(t("broadcast.nameRequired"), "warning");
      if (nameInput) nameInput.focus();
      return false;
    }
    var kind = editor.kind;
    var textarea = body.querySelector("#bc-f-targets");
    var targets = [];
    if (kind !== "status" && textarea) {
      targets = textarea.value.split(/\r?\n/).map(function (line) { return line.trim(); }).filter(Boolean);
    }
    if (kind !== "status" && !targets.length) {
      ui.toast(t("broadcast.targetsRequired"), "warning");
      if (textarea) textarea.focus();
      return false;
    }
    var message = readValue(body, "#bc-f-message");
    var attach = attachObject(editor);
    if (!message.trim() && !attach) {
      ui.toast(t("broadcast.messageRequired"), "warning");
      return false;
    }
    if (kind === "status" && !attachIsImage(attach)) {
      ui.toast(t("broadcast.statusImageRequired"), "warning");
      return false;
    }
    var mode = getMode(body);
    var date = readValue(body, "#bc-f-date");
    var time = readValue(body, "#bc-f-time");
    if (!time) {
      ui.toast(t("broadcast.timeRequired"), "warning");
      return false;
    }
    if (mode === "once" && !date) {
      ui.toast(t("broadcast.dateRequired"), "warning");
      return false;
    }
    var days = readDays(body);
    if (mode === "weekly" && !days.length) {
      ui.toast(t("broadcast.daysRequired"), "warning");
      return false;
    }
    var payload = {
      id: editor.campaign.id || "",
      name: name,
      kind: kind,
      message: message,
      targets: targets,
      enabled: readCheckbox(body, "#bc-f-enabled"),
      calendar: googleOn() ? readCheckbox(body, "#bc-f-calendar") : undefined,
      schedule: {
        mode: mode,
        date: mode === "once" ? date : "",
        time: time,
        days: mode === "weekly" ? days : []
      }
    };
    if (editor.newAttach) {
      payload.attach = {
        base64: editor.newAttach.base64,
        fileName: editor.newAttach.fileName,
        mime: editor.newAttach.mime
      };
    } else if (editor.removeAttach) {
      payload.attach = null;
      payload.removeAttachment = true;
    }
    editor.saving = true;
    var buttons = document.querySelectorAll("#modal-layer [data-modal-index]");
    if (buttons.length) buttons[buttons.length - 1].disabled = true;
    ui.bridge.send("broadcast.save", { campaign: payload }, 120000).then(function (data) {
      ui.closeModal();
      var saved = data && data.campaign ? data.campaign : null;
      if (saved && saved.id) state.selectedId = saved.id;
      state.scrollLogBottom = true;
      ui.toast(t("broadcast.saved"), "success");
      refreshState(true);
    }).catch(function (error) {
      editor.saving = false;
      if (buttons.length) buttons[buttons.length - 1].disabled = false;
      ui.toast(error.message || t("toast.error"), "error");
    });
    return false;
  }

  function openLimits() {
    var settings = settingsValue();
    var body = ui.showModal(t("broadcast.limitsTitle"), t("broadcast.limitsSubtitle"), [
      { label: t("common.cancel") },
      {
        label: t("broadcast.saveSettings"),
        kind: "primary",
        onClick: function () {
          var cap = Number(readValue(body, "#bc-l-cap"));
          if (!cap || cap < 1 || cap > 1000) {
            ui.toast(t("broadcast.limitsInvalid"), "warning");
            return false;
          }
          ui.bridge.send("broadcast.save", {
            settings: {
              dailyCap: Math.round(cap),
              validateNumbers: readCheckbox(body, "#bc-l-validate"),
              pauseOnDisconnect: readCheckbox(body, "#bc-l-disconnect")
            }
          }, 15000).then(function () {
            ui.closeModal();
            ui.toast(t("broadcast.settingsSaved"), "success");
            refreshState(true);
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
          });
          return false;
        }
      }
    ]);
    var modal = document.querySelector("#modal-layer .modal");
    if (modal) modal.classList.add("bc-modal", "bc-limits-modal");
    body.innerHTML = '<div class="bc-editor">' +
      '<label class="field"><span>' + esc(t("broadcast.dailyCap")) + '</span><input id="bc-l-cap" type="number" min="1" max="1000" step="1" value="' + esc(settings.dailyCap) + '"><small class="bc-hint">' + esc(t("broadcast.limitsCapHint")) + "</small></label>" +
      '<div class="bc-pace-row mt-12"><span>' + esc(t("broadcast.delay")) + ": <strong>" + esc(t("broadcast.delayValue", { min: num(settings.minDelay), max: num(settings.maxDelay) })) + "</strong><small>" + esc(t("broadcast.limitsPace")) + '</small></span><button type="button" class="text-link" data-action="open-pace-settings">' + esc(t("broadcast.limitsPaceChange")) + "</button></div>" +
      '<label class="bc-switch-row mt-12"><input id="bc-l-validate" type="checkbox"' + (settings.validateNumbers ? " checked" : "") + '><span><strong>' + esc(t("broadcast.validateNumbers")) + "</strong><small>" + esc(settings.validateNumbers ? t("broadcast.validateOn") : t("broadcast.validateOff")) + "</small></span></label>" +
      '<label class="bc-switch-row mt-12"><input id="bc-l-disconnect" type="checkbox"' + (settings.pauseOnDisconnect ? " checked" : "") + '><span><strong>' + esc(t("broadcast.pauseOnDisconnect")) + "</strong><small>" + esc(settings.pauseOnDisconnect ? t("broadcast.pauseOnDisconnectOn") : t("broadcast.pauseOnDisconnectOff")) + "</small></span></label>" +
    "</div>";
  }

  function confirmDelete(campaign) {
    ui.showModal(t("broadcast.deleteTitle"), t("broadcast.deleteBody", { name: campaign.name }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("broadcast.delete", { id: campaign.id }, 15000).then(function () {
            ui.closeModal();
            if (state.selectedId === campaign.id) state.selectedId = "";
            ui.toast(t("broadcast.deleted"), "success");
            refreshState(true);
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
          });
          return false;
        }
      }
    ]);
  }

  function runCampaign(campaign) {
    if (state.safety && state.safety.centerPaused) {
      ui.toast(t("broadcast.safetyCenterPaused"), "warning");
      return;
    }
    if (state.safety && state.safety.paused) {
      ui.toast(t("broadcast.safetyPaused"), "warning");
      return;
    }
    if (!waConnected()) {
      ui.toast(t("broadcast.offline"), "warning");
      return;
    }
    // 1.0.21: the same review as Campaigns and Send (ux19.js): who gets it, who is skipped and why, how long, a preview.
    if (YAJES.ux19) {
      YAJES.ux19.review({ id: campaign.id }, { command: "broadcast.review", onStart: function () { startCampaign(campaign); } });
      return;
    }
    startCampaign(campaign);
  }

  function startCampaign(campaign) {
    state.selectedId = campaign.id;
    state.scrollLogBottom = true;
    ui.bridge.send("broadcast.run", { id: campaign.id }, 20000).then(function () {
      ui.toast(t("broadcast.runStarted"), "success");
      refreshState(true);
    }).catch(function (error) {
      ui.toast(error.message || t("broadcast.runFailed"), "error");
    });
  }

  function stopCampaign(campaign) {
    ui.bridge.send("broadcast.stop", { id: campaign.id }, 15000).then(function (data) {
      if (data && data.retryCancelled) ui.toast(t("broadcast.retryCancelled"), "success");
      else ui.toast(data && data.stopping ? t("broadcast.stopRequested") : t("broadcast.stopped"), data && data.stopping ? "warning" : "success");
      refreshState(true);
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function exportReport(campaign) {
    ui.bridge.send("broadcast.export-report", { id: campaign.id }, 600000).then(function (data) {
      if (data && data.saved && data.path) ui.toast(t("broadcast.exportSaved", { path: data.path }), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function selectLog(campaign) {
    state.selectedId = campaign.id;
    state.scrollLogBottom = true;
    paint();
    var log = document.getElementById("bc-log-card");
    if (log && typeof log.scrollIntoView === "function") log.scrollIntoView({ behavior: "smooth", block: "nearest" });
  }

  function pageHtml() {
    return '<div class="page bc-page">' +
      ui.header("broadcast.title", "broadcast.subtitle",
        '<button class="button secondary" data-action="broadcast-refresh">' + icon("refresh") + esc(t("broadcast.refresh")) + "</button>" +
        '<button class="button primary" data-action="broadcast-new">' + icon("plus") + esc(t("broadcast.newCampaign")) + "</button>") +
      '<div id="bc-banner">' + bannerHtml() + "</div>" +
      '<div id="bc-safety">' + safetyHtml() + "</div>" +
      '<div class="bc-stats" id="bc-stats">' + statsHtml() + "</div>" +
      '<div class="bc-list-head"><div><h2>' + esc(t("broadcast.campaignsTitle")) + "</h2><p>" + esc(t("broadcast.campaignsSubtitle")) + '</p></div><span class="badge proxy" id="bc-count">' + esc(t("broadcast.campaignCount", { count: num(state.campaigns.length) })) + "</span></div>" +
      '<div id="bc-list">' + listHtml() + "</div>" +
      '<div id="bc-log-card">' + logHtml() + "</div>" +
    "</div>";
  }

  function stopPolling() {
    if (state.pollTimer) {
      clearInterval(state.pollTimer);
      state.pollTimer = 0;
    }
  }

  function startPolling() {
    stopPolling();
    if (!activeRoute()) return;
    state.pollTimer = setInterval(function () {
      if (!activeRoute()) {
        stopPolling();
        return;
      }
      if (document.visibilityState !== "visible") return;
      refreshState(true);
    }, 3000);
  }

  function onVisibilityChange() {
    if (document.visibilityState === "visible" && activeRoute()) {
      startPolling();
      refreshState(true);
    } else {
      stopPolling();
    }
  }

  injectStyle();

  YAJES.registerToolPage("broadcast", {
    titleKey: "broadcast.title",
    render: pageHtml,
    bind: function () {
      if (!state.visibilityBound) {
        document.addEventListener("visibilitychange", onVisibilityChange);
        state.visibilityBound = true;
      }
      loadTemplates();
      refreshState(false);
      startPolling();
    },
    actions: {
      "broadcast-new": function () { openEditor(null); },
      "broadcast-refresh": function () { refreshState(false); },
      "broadcast-run": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign) runCampaign(campaign); },
      "broadcast-test": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign && YAJES.ux19) YAJES.ux19.test({ id: campaign.id }, element, null, "broadcast.test-send"); },
      "broadcast-stop": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign) stopCampaign(campaign); },
      "broadcast-edit": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign) openEditor(campaign); },
      "broadcast-delete": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign) confirmDelete(campaign); },
      "broadcast-log": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign) selectLog(campaign); },
      "broadcast-export": function (element) { var campaign = campaignById(element.getAttribute("data-id")); if (campaign) exportReport(campaign); },
      "broadcast-limits": function () { openLimits(); }
    }
  });
})();
