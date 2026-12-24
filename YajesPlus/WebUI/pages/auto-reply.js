(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "autoReply.title": "Auto reply",
    "autoReply.subtitle": "Reply automatically to incoming WhatsApp messages using the rules saved by the bot.",
    "autoReply.add": "Add rule",
    "autoReply.editTitle": "Edit rule",
    "autoReply.addTitle": "New rule",
    "autoReply.sender": "When the contact sends",
    "autoReply.type": "Trigger type",
    "autoReply.message": "Reply message",
    "autoReply.messageHint": "Only the first reply message is edited here.",
    "autoReply.moreMessages": "This rule has {count} reply messages. Editing here updates the first one and keeps the rest.",
    "autoReply.fallback": "Use as fallback",
    "autoReply.fallbackHint": "Replies when no other rule matches.",
    "autoReply.fallbackName": "Fallback",
    "autoReply.trigger": "Trigger",
    "autoReply.replies": "Reply",
    "autoReply.active": "Active",
    "autoReply.enabled": "Enabled",
    "autoReply.disabled": "Disabled",
    "autoReply.actions": "Actions",
    "autoReply.edit": "Edit",
    "autoReply.delete": "Delete",
    "autoReply.deleteTitle": "Delete rule?",
    "autoReply.deleteBody": "Delete \"{name}\"? This cannot be undone.",
    "autoReply.deleted": "Rule deleted",
    "autoReply.saved": "Rule saved",
    "autoReply.toggledOn": "Rule enabled",
    "autoReply.toggledOff": "Rule disabled",
    "autoReply.empty": "No auto reply rules yet",
    "autoReply.emptyBody": "Add a rule to reply automatically when a contact writes to you.",
    "autoReply.noMessage": "No reply message",
    "autoReply.loading": "Loading rules…",
    "autoReply.statRules": "Rules",
    "autoReply.statActive": "Enabled",
    "autoReply.statFallback": "Fallback",
    "autoReply.statMessages": "Reply messages",
    "autoReply.file": "Rules file",
    "autoReply.loadFailed": "The rules could not be loaded.",
    "autoReply.senderRequired": "Enter the text the contact sends.",
    "autoReply.messageRequired": "Add the reply message.",
    "autoReply.note": "Enabled state is saved with each rule. Restart the bot after changing rules.",
    "autoReply.type.Exact": "Exact match",
    "autoReply.type.Contains": "Contains",
    "autoReply.type.StartFrom": "Starts with",
    "autoReply.type.EndsWith": "Ends with",
    "autoReply.type.Fallback": "Fallback",
    "autoReply.search": "Search rules",
    "autoReply.noMatch": "No matching rules",
    "autoReply.noMatchBody": "Try another search or clear the search box.",
    "autoReply.toggleAllOn": "Enable all",
    "autoReply.toggleAllOff": "Disable all",
    "autoReply.allEnabled": "All rules enabled",
    "autoReply.allDisabled": "All rules disabled",
    "autoReply.enterToSave": "Press Enter to save. Use Shift+Enter for a new line.",
    "autoReply.activeOfTotal": "{active} of {total} rules enabled",
    "autoReply.engineTitle": "Reply engine",
    "autoReply.engineHint": "Runs in the background while Yajes Plus is open. Numbers are saved even when replies are paused.",
    "autoReply.engineStatus": "Status",
    "autoReply.engineRunning": "Running",
    "autoReply.engineStopped": "Paused",
    "autoReply.engineConnected": "WhatsApp connected",
    "autoReply.engineDisconnected": "WhatsApp not connected",
    "autoReply.engineStart": "Start",
    "autoReply.engineStop": "Pause",
    "autoReply.engineCheck": "Check now",
    "autoReply.engineLastPoll": "Last check",
    "autoReply.engineReplies": "Replies sent",
    "autoReply.engineSaved": "Saved numbers",
    "autoReply.enginePolls": "Checks",
    "autoReply.engineNever": "Not checked yet",
    "autoReply.engineBusy": "Checking messages…",
    "autoReply.engineIdle": "Waiting for messages",
    "autoReply.engineStarted": "Auto reply started",
    "autoReply.engineStoppedToast": "Auto reply paused",
    "autoReply.engineCheckDone": "Messages checked",
    "autoReply.engineCheckFailed": "The messages could not be checked.",
    "autoReply.engineSaveFailed": "The engine settings could not be saved.",
    "autoReply.aiToggle": "AI replies when no rule matches",
    "autoReply.aiHint": "Only used when no auto reply rule matches the message.",
    "autoReply.cooldown": "Cooldown per number (days)",
    "autoReply.cooldownHint": "0 disables the cooldown.",
    "autoReply.maxPerHour": "Max replies per hour",
    "autoReply.autoSave": "Save numbers automatically",
    "autoReply.autoSaveHint": "Saves incoming and outgoing numbers in Saved numbers.",
    "autoReply.quietFrom": "Quiet hours from",
    "autoReply.quietTo": "Quiet hours to",
    "autoReply.quietHint": "No replies during these hours. Leave both empty to disable.",
    "autoReply.voiceReply": "Reply with voice notes",
    "autoReply.voiceReplyHint": "Uses the AI voice from AI Reply. Falls back to text when unavailable.",
    "autoReply.groups": "Reply in groups",
    "autoReply.groupsHint": "Off by default. Rules and AI replies are skipped in group chats.",
    "autoReply.senderShort": "Trigger word",
    "autoReply.short.ai": "AI fallback",
    "autoReply.short.save": "Save numbers",
    "autoReply.short.voice": "Voice notes",
    "autoReply.short.groups": "Groups",
    "autoReply.addShort": "Add",
    "autoReply.advancedLimits": "Advanced limits",
    "autoReply.aiLink": "AI settings",
    "autoReply.savedLink": "Saved numbers",
    "autoReply.recentLink": "Recent replies",
    "autoReply.today": "{count} replies today",
    "autoReply.waiting": "Waiting for WhatsApp",
    "autoReply.checking": "Checking…"
  });

  YAJES.i18n.add("ar", {
    "autoReply.title": "الرد التلقائي",
    "autoReply.subtitle": "رد تلقائيًا على رسائل واتساب الواردة باستخدام القواعد المحفوظة في البوت.",
    "autoReply.add": "إضافة قاعدة",
    "autoReply.editTitle": "تعديل القاعدة",
    "autoReply.addTitle": "قاعدة جديدة",
    "autoReply.sender": "عندما ترسل جهة الاتصال",
    "autoReply.type": "نوع التشغيل",
    "autoReply.message": "رسالة الرد",
    "autoReply.messageHint": "يتم تعديل أول رسالة رد فقط من هنا.",
    "autoReply.moreMessages": "تحتوي هذه القاعدة على {count} رسائل رد. التعديل هنا يحدّث الأولى ويحتفظ بالباقي.",
    "autoReply.fallback": "استخدامها كرد احتياطي",
    "autoReply.fallbackHint": "يرد عندما لا تتطابق أي قاعدة أخرى.",
    "autoReply.fallbackName": "احتياطي",
    "autoReply.trigger": "المشغّل",
    "autoReply.replies": "الرد",
    "autoReply.active": "مفعّلة",
    "autoReply.enabled": "مفعّلة",
    "autoReply.disabled": "معطّلة",
    "autoReply.actions": "الإجراءات",
    "autoReply.edit": "تعديل",
    "autoReply.delete": "حذف",
    "autoReply.deleteTitle": "حذف القاعدة؟",
    "autoReply.deleteBody": "هل تريد حذف \"{name}\"؟ لا يمكن التراجع عن ذلك.",
    "autoReply.deleted": "تم حذف القاعدة",
    "autoReply.saved": "تم حفظ القاعدة",
    "autoReply.toggledOn": "تم تفعيل القاعدة",
    "autoReply.toggledOff": "تم تعطيل القاعدة",
    "autoReply.empty": "لا توجد قواعد رد تلقائي بعد",
    "autoReply.emptyBody": "أضف قاعدة للرد تلقائيًا عندما تراسلك جهة اتصال.",
    "autoReply.noMessage": "لا توجد رسالة رد",
    "autoReply.loading": "جارٍ تحميل القواعد…",
    "autoReply.statRules": "القواعد",
    "autoReply.statActive": "المفعّلة",
    "autoReply.statFallback": "الاحتياطية",
    "autoReply.statMessages": "رسائل الرد",
    "autoReply.file": "ملف القواعد",
    "autoReply.loadFailed": "تعذر تحميل القواعد.",
    "autoReply.senderRequired": "أدخل النص الذي ترسله جهة الاتصال.",
    "autoReply.messageRequired": "أضف رسالة الرد.",
    "autoReply.note": "تُحفظ حالة التفعيل مع كل قاعدة. أعد تشغيل البوت بعد تغيير القواعد.",
    "autoReply.type.Exact": "تطابق تام",
    "autoReply.type.Contains": "يحتوي على",
    "autoReply.type.StartFrom": "يبدأ بـ",
    "autoReply.type.EndsWith": "ينتهي بـ",
    "autoReply.type.Fallback": "احتياطي",
    "autoReply.search": "بحث في القواعد",
    "autoReply.noMatch": "لا توجد قواعد مطابقة",
    "autoReply.noMatchBody": "جرّب بحثًا آخر أو امسح مربع البحث.",
    "autoReply.toggleAllOn": "تفعيل الكل",
    "autoReply.toggleAllOff": "تعطيل الكل",
    "autoReply.allEnabled": "تم تفعيل كل القواعد",
    "autoReply.allDisabled": "تم تعطيل كل القواعد",
    "autoReply.enterToSave": "اضغط Enter للحفظ. استخدم Shift+Enter لسطر جديد.",
    "autoReply.activeOfTotal": "{active} من {total} قاعدة مفعّلة",
    "autoReply.engineTitle": "محرك الرد",
    "autoReply.engineHint": "يعمل في الخلفية ما دام ياجس بلس مفتوحًا، وتُحفظ الأرقام حتى عند إيقاف الردود.",
    "autoReply.engineStatus": "الحالة",
    "autoReply.engineRunning": "يعمل",
    "autoReply.engineStopped": "متوقف",
    "autoReply.engineConnected": "واتساب متصل",
    "autoReply.engineDisconnected": "واتساب غير متصل",
    "autoReply.engineStart": "تشغيل",
    "autoReply.engineStop": "إيقاف",
    "autoReply.engineCheck": "فحص الآن",
    "autoReply.engineLastPoll": "آخر فحص",
    "autoReply.engineReplies": "الردود المرسلة",
    "autoReply.engineSaved": "الأرقام المحفوظة",
    "autoReply.enginePolls": "الفحوصات",
    "autoReply.engineNever": "لم يُفحص بعد",
    "autoReply.engineBusy": "جارٍ فحص الرسائل…",
    "autoReply.engineIdle": "بانتظار الرسائل",
    "autoReply.engineStarted": "تم تشغيل الرد التلقائي",
    "autoReply.engineStoppedToast": "تم إيقاف الرد التلقائي",
    "autoReply.engineCheckDone": "تم فحص الرسائل",
    "autoReply.engineCheckFailed": "تعذر فحص الرسائل.",
    "autoReply.engineSaveFailed": "تعذر حفظ إعدادات المحرك.",
    "autoReply.aiToggle": "ردود الذكاء الاصطناعي عند عدم تطابق قاعدة",
    "autoReply.aiHint": "تُستخدم فقط عندما لا تتطابق أي قاعدة رد تلقائي مع الرسالة.",
    "autoReply.cooldown": "مهلة لكل رقم (أيام)",
    "autoReply.cooldownHint": "0 يعطّل المهلة.",
    "autoReply.maxPerHour": "أقصى ردود في الساعة",
    "autoReply.autoSave": "حفظ الأرقام تلقائيًا",
    "autoReply.autoSaveHint": "يحفظ أرقام الوارد والصادر في الأرقام المحفوظة.",
    "autoReply.quietFrom": "ساعات الهدوء من",
    "autoReply.quietTo": "ساعات الهدوء إلى",
    "autoReply.quietHint": "لا ردود خلال هذه الساعات. اتركهما فارغتين للتعطيل.",
    "autoReply.voiceReply": "الرد برسائل صوتية",
    "autoReply.voiceReplyHint": "يستخدم صوت الذكاء الاصطناعي من إعدادات AI. يعود إلى النص عند عدم توفره.",
    "autoReply.groups": "الرد في المجموعات",
    "autoReply.groupsHint": "معطّل افتراضيًا. تُتجاوز القواعد وردود الذكاء الاصطناعي في محادثات المجموعات.",
    "autoReply.senderShort": "كلمة التشغيل",
    "autoReply.short.ai": "رد ذكي احتياطي",
    "autoReply.short.save": "حفظ الأرقام",
    "autoReply.short.voice": "رسائل صوتية",
    "autoReply.short.groups": "المجموعات",
    "autoReply.addShort": "إضافة",
    "autoReply.advancedLimits": "الحدود المتقدمة",
    "autoReply.aiLink": "إعدادات الذكاء الاصطناعي",
    "autoReply.savedLink": "الأرقام المحفوظة",
    "autoReply.recentLink": "الردود الأخيرة",
    "autoReply.today": "الردود اليوم: {count}",
    "autoReply.waiting": "بانتظار واتساب",
    "autoReply.checking": "جارٍ التحقق…"
  });

  var STYLE_ID = "auto-reply-page-style";
  var TYPES = ["Exact", "Contains", "StartFrom", "EndsWith"];
  var ENGINE_POLL_MS = 4000;
  var state = { loaded: false, loading: false, rules: [], path: "", error: "", query: "", togglingAll: false, engine: null, engineTimer: null, engineBusy: false };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name) {
    return ui.icon(name);
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  // UX 2.0 styles shared with AI Reply (status chip); same cache stamp as the page scripts.
  function injectSharedStyle() {
    if (document.getElementById("ux20-ai-css")) return;
    var stamp = "";
    try { stamp = new URLSearchParams(location.search).get("v") || ""; } catch (error) { stamp = ""; }
    var link = document.createElement("link");
    link.id = "ux20-ai-css";
    link.rel = "stylesheet";
    link.href = "ux20-ai.css" + (stamp ? "?v=" + encodeURIComponent(stamp) : "");
    document.head.appendChild(link);
  }

  // Engine status next to the page title: running (with today's replies), waiting for WhatsApp, or paused.
  function chipHtml() {
    var data = state.engine;
    var title = ' title="' + esc(t("autoReply.engineHint")) + '"';
    if (!data) return '<span class="ux20-chip"' + title + ">" + esc(t("autoReply.checking")) + "</span>";
    if (!data.running) return '<span class="ux20-chip paused" role="status"' + title + '><span class="ux20-dot"></span>' + esc(t("autoReply.engineStopped")) + "</span>";
    if (!data.connected) return '<span class="ux20-chip warn" role="status"' + title + '><span class="ux20-dot"></span>' + esc(t("autoReply.engineRunning")) + " · " + esc(t("autoReply.waiting")) + "</span>";
    return '<span class="ux20-chip ok" role="status"' + title + '><span class="ux20-dot"></span>' + esc(t("autoReply.engineRunning")) + " · " + esc(t("autoReply.today", { count: ui.num(Number(data.repliesToday) || 0) })) + "</span>";
  }

  function headerHtml() {
    return '<div class="page-header"><div><div class="ux20-title-row"><h1>' + esc(t("autoReply.title")) + ui.tip(t("autoReply.subtitle")) + "</h1>" +
      '<span id="ar-engine-chip">' + chipHtml() + "</span></div></div>" +
      '<div class="header-actions">' + (window.YAJES.accounts ? window.YAJES.accounts.pickerHtml("autoReply") : "") + headerActionsHtml() + "</div></div>";
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".ar-page .ar-reply{max-width:360px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".ar-page .ar-type{background:var(--surface-soft);color:var(--muted)}",
      ".ar-page .ar-type.fallback{background:#fef0c7;color:#93370d}",
      ".ar-page .ar-switch{position:relative;width:36px;height:20px;border-radius:999px;border:1px solid var(--line-strong);background:var(--surface-strong);padding:0;cursor:pointer;transition:background 140ms ease,border-color 140ms ease}",
      ".ar-page .ar-switch::after{content:'';position:absolute;top:2px;inset-inline-start:2px;width:14px;height:14px;border-radius:50%;background:#fff;box-shadow:0 1px 2px rgba(16,24,40,.25);transition:transform 140ms ease}",
      ".ar-page .ar-switch.on{background:var(--brand);border-color:var(--brand)}",
      ".ar-page .ar-switch.on::after{transform:translateX(16px)}",
      "html[dir=\"rtl\"] .ar-page .ar-switch.on::after{transform:translateX(-16px)}",
      ".ar-page .ar-actions{display:flex;gap:4px;justify-content:flex-end}",
      ".ar-page .ar-actions .button.icon-only{width:30px;min-height:30px}",
      ".ar-page .ar-actions .icon{width:14px;height:14px}",
      ".ar-page .ar-trigger{min-width:0}",
      ".ar-page .ar-trigger strong{display:block;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".ar-page .ar-toolbar{margin-top:2px}",
      ".ar-page .ar-toolbar .search-field input{width:220px}",
      ".ar-form .field textarea{width:100%;min-height:92px;resize:vertical;padding:9px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font:inherit;font-size:12.5px;outline:none}",
      ".ar-form .field textarea:focus{border-color:var(--brand-line);box-shadow:0 0 0 3px var(--brand-soft)}",
      ".ar-form .ar-check{display:flex;align-items:center;gap:8px;font-size:12.5px;color:var(--ink-soft);cursor:pointer}",
      ".ar-form .ar-check input{width:15px;height:15px;accent-color:var(--brand)}",
      ".ar-form .ar-error{display:none;margin:1px 0 0;color:var(--danger);font-size:11px;font-weight:500}",
      ".ar-form .ar-error.show{display:block}",
      ".ar-form .field input.invalid,.ar-form .field select.invalid,.ar-form .field textarea.invalid{border-color:var(--danger);box-shadow:0 0 0 3px var(--danger-soft)}",
      ".ar-form .ar-form-error{display:none;margin-bottom:10px}",
      ".ar-form .ar-form-error.show{display:flex}",
      ".ar-page .ar-engine{margin-bottom:10px}",
      ".ar-page .ar-summary{display:flex;align-items:center;flex-wrap:wrap;gap:6px 16px;padding:2px 0 10px;border-bottom:1px solid var(--line);margin-bottom:6px}",
      ".ar-page .ar-summary .badge{display:inline-flex;align-items:center;gap:5px}",
      ".ar-page .ar-summary .badge .icon{width:12px;height:12px}",
      ".ar-page .ar-summary-item{display:inline-flex;align-items:center;gap:5px;color:var(--muted);font-size:11px;white-space:nowrap}",
      ".ar-page .ar-summary-item .icon{width:13px;height:13px;flex:none}",
      ".ar-page .ar-summary-item strong{color:var(--ink);font-weight:600}",
      ".ar-page #ar-stats{display:inline-flex;align-items:center;flex-wrap:wrap;gap:6px 16px}",
      ".ar-page .ar-summary-sep{flex:1}",
      ".ar-page .ar-summary-check{width:26px;min-height:26px;padding:0}",
      ".ar-page .ar-summary-check .icon{width:13px;height:13px}",
      ".ar-page .ar-toggle-grid{display:grid;grid-template-columns:1fr 1fr;gap:0 18px;margin:8px 0 0}",
      ".ar-page .ar-toggle{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:8px 0}",
      ".ar-page .ar-toggle-copy strong{display:block;font-size:12px;font-weight:600}",
      ".ar-page .ar-toggle-copy small{display:block;color:var(--muted);font-size:10.5px;margin-top:2px;line-height:1.4}",
      ".ar-page .ar-links{display:flex;align-items:center;gap:16px;margin-top:6px}",
      ".ar-page .ar-links .text-link{display:inline-flex;align-items:center;gap:5px;font-size:11.5px}",
      ".ar-page .ar-links .icon{width:13px;height:13px}",
      ".ar-page .ar-advanced{margin-top:12px;border-top:1px solid var(--line);padding-top:4px}",
      ".ar-page .ar-advanced summary{display:flex;align-items:center;gap:6px;padding:6px 0;cursor:pointer;color:var(--muted);font-size:11.5px;font-weight:600;list-style:none}",
      ".ar-page .ar-advanced summary::-webkit-details-marker{display:none}",
      ".ar-page .ar-advanced summary .icon{width:13px;height:13px}",
      ".ar-page .ar-advanced .ar-limits{padding-top:6px}",
      ".ar-page .ar-limits{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px 14px;align-items:start}",
      ".ar-page .ar-limits .field input{max-width:150px}",
      ".ar-page .ar-limits p{grid-column:1/-1;margin:0}",
      ".ar-page .ar-engine .notice{margin-top:10px}",
      "@media (max-width:820px){.ar-page .ar-toggle-grid{grid-template-columns:1fr}.ar-page .ar-limits{grid-template-columns:1fr 1fr}}"
    ].join("\n");
    document.head.appendChild(style);
  }

  function activeCount() {
    return state.rules.filter(function (rule) { return rule.active; }).length;
  }

  function ratioText() {
    return ui.num(activeCount()) + " / " + ui.num(state.rules.length);
  }

  function activeOfTotalText() {
    return t("autoReply.activeOfTotal", { active: ui.num(activeCount()), total: ui.num(state.rules.length) });
  }

  function summaryItem(iconName, label, value, id, title) {
    return '<span class="ar-summary-item"' + (title ? ' title="' + esc(title) + '"' : "") + ">" + icon(iconName) +
      "<span>" + esc(label) + " <strong" + (id ? ' id="' + id + '"' : "") + ">" + esc(value) + "</strong></span></span>";
  }

  function statsHtml() {
    return summaryItem("message", t("autoReply.statRules"), ui.num(state.rules.length), "", activeOfTotalText()) +
      summaryItem("check", t("autoReply.statActive"), ratioText(), "", activeOfTotalText());
  }

  function typeLabel(type, fallback) {
    if (fallback) return t("autoReply.type.Fallback");
    var key = "autoReply.type." + type;
    var label = t(key);
    return label === key ? (type || "—") : label;
  }

  function engineSettings() {
    var data = state.engine;
    return data && data.settings ? data.settings : {
      enabled: false,
      aiEnabled: false,
      cooldownDays: 14,
      autoSave: true,
      quietFrom: "",
      quietTo: "",
      maxPerHour: 30,
      replyToGroups: false,
      voiceReply: false
    };
  }

  function stampText(value) {
    if (!value) return t("autoReply.engineNever");
    return ui.formatDate(value, "dateTime") || String(value);
  }

  function headerActionsHtml() {
    var running = !!(state.engine && state.engine.running);
    return '<button class="button ' + (running ? "secondary" : "primary") + '" id="ar-engine-toggle" data-action="inbox-engine-toggle">' + icon(running ? "pause" : "play") + esc(running ? t("autoReply.engineStop") : t("autoReply.engineStart")) + "</button>" +
      '<button class="button secondary" data-action="auto-reply-refresh">' + icon("refresh") + esc(t("common.refresh")) + "</button>" +
      '<button class="button primary" data-action="auto-reply-add">' + icon("plus") + esc(t("autoReply.add")) + "</button>";
  }

  // 1.0.21: one compact row of toggles: an icon and a 1-2 word label; the full name and hint are the tooltip and the
  // switch's accessible name.
  function engineToggleHtml(setting, titleKey, hintKey, shortKey, iconName) {
    var settings = engineSettings();
    var full = t(titleKey) + " — " + t(hintKey);
    return '<label class="ar-toggle" title="' + esc(full) + '">' + (iconName ? '<span class="ar-toggle-icon">' + icon(iconName) + "</span>" : "") +
      '<span class="ar-toggle-copy"><strong>' + esc(t(shortKey || titleKey)) + '</strong><small>' + esc(t(hintKey)) + "</small></span>" +
      '<span class="switch"><input type="checkbox" data-engine-toggle="' + setting + '" aria-label="' + esc(t(titleKey)) + '"' + (settings[setting] ? " checked" : "") + "><span></span></span></label>";
  }

  function enginePanelHtml() {
    var data = state.engine;
    if (!data) {
      return '<div class="ar-summary"><span class="muted text-xs">' + esc(t("autoReply.loading")) + "</span></div>";
    }
    var settings = engineSettings();
    return '<div class="ar-summary" title="' + esc(t("autoReply.engineHint")) + '">' +
        summaryItem("clock", t("autoReply.engineLastPoll"), stampText(data.lastPoll), "ar-engine-lastpoll") +
        summaryItem("message", t("autoReply.engineReplies"), ui.num(data.replies || 0), "ar-engine-replies", t("autoReply.enginePolls") + ": " + ui.num(data.polls || 0)) +
        summaryItem("contacts", t("autoReply.engineSaved"), ui.num(data.saved || 0), "ar-engine-saved") +
        '<span id="ar-stats">' + statsHtml() + "</span>" +
        '<span class="ar-summary-sep"></span>' +
        '<button class="button ghost small icon-only ar-summary-check" data-action="inbox-engine-check" title="' + esc(t("autoReply.engineCheck")) + '" aria-label="' + esc(t("autoReply.engineCheck")) + '">' + icon("refresh") + "</button>" +
      "</div>" +
      '<div class="ar-toggle-grid">' +
        engineToggleHtml("aiEnabled", "autoReply.aiToggle", "autoReply.aiHint", "autoReply.short.ai", "spark") +
        engineToggleHtml("autoSave", "autoReply.autoSave", "autoReply.autoSaveHint", "autoReply.short.save", "contacts") +
        engineToggleHtml("voiceReply", "autoReply.voiceReply", "autoReply.voiceReplyHint", "autoReply.short.voice", "audio") +
        engineToggleHtml("replyToGroups", "autoReply.groups", "autoReply.groupsHint", "autoReply.short.groups", "group") +
      "</div>" +
      '<div class="ar-links">' +
        '<button class="text-link" data-action="inbox-engine-open-recent">' + icon("message") + esc(t("autoReply.recentLink")) + "</button>" +
        '<button class="text-link" data-action="inbox-engine-open-ai">' + icon("spark") + esc(t("autoReply.aiLink")) + "</button>" +
        '<button class="text-link" data-action="inbox-engine-open-saved">' + icon("contacts") + esc(t("autoReply.savedLink")) + "</button>" +
      "</div>" +
      '<details class="ar-advanced">' +
        "<summary>" + icon("settings") + esc(t("autoReply.advancedLimits")) + "</summary>" +
        '<div class="field-grid ar-limits">' +
          '<label class="field"><span>' + esc(t("autoReply.cooldown")) + '</span><input id="ar-cooldown" type="number" min="0" max="365" value="' + esc(settings.cooldownDays) + '"><small class="muted text-xs">' + esc(t("autoReply.cooldownHint")) + "</small></label>" +
          '<label class="field"><span>' + esc(t("autoReply.maxPerHour")) + '</span><input id="ar-max" type="number" min="0" max="600" value="' + esc(settings.maxPerHour) + '"></label>' +
          '<label class="field"><span>' + esc(t("autoReply.quietFrom")) + '</span><input id="ar-quiet-from" type="time" value="' + esc(settings.quietFrom || "") + '"></label>' +
          '<label class="field"><span>' + esc(t("autoReply.quietTo")) + '</span><input id="ar-quiet-to" type="time" value="' + esc(settings.quietTo || "") + '"></label>' +
          '<p class="muted text-xs">' + esc(t("autoReply.quietHint")) + "</p>" +
        "</div>" +
      "</details>" +
      (data.lastError ? '<div class="notice warning">' + icon("alert") + "<span>" + esc(data.lastError) + "</span></div>" : "");
  }

  function setText(id, value) {
    var element = document.getElementById(id);
    if (element) element.textContent = value;
  }

  function paintEngine() {
    var data = state.engine;
    if (!data || !document.getElementById("ar-engine")) return;
    var running = !!data.running;
    var chip = document.getElementById("ar-engine-chip");
    if (chip) chip.innerHTML = chipHtml();
    var toggle = document.getElementById("ar-engine-toggle");
    if (toggle) {
      toggle.className = "button " + (running ? "secondary" : "primary");
      toggle.innerHTML = icon(running ? "pause" : "play") + esc(running ? t("autoReply.engineStop") : t("autoReply.engineStart"));
    }
    setText("ar-engine-lastpoll", stampText(data.lastPoll));
    setText("ar-engine-replies", ui.num(data.replies || 0));
    setText("ar-engine-saved", ui.num(data.saved || 0));
    var settings = engineSettings();
    Array.prototype.forEach.call(document.querySelectorAll("[data-engine-toggle]"), function (input) {
      var key = input.getAttribute("data-engine-toggle");
      if (document.activeElement !== input) input.checked = !!settings[key];
    });
  }

  function stopEnginePoll() {
    if (state.engineTimer) {
      clearInterval(state.engineTimer);
      state.engineTimer = null;
    }
  }

  function startEnginePoll() {
    stopEnginePoll();
    state.engineTimer = setInterval(function () {
      if (!document.getElementById("ar-engine")) {
        stopEnginePoll();
        return;
      }
      if (document.hidden || state.engineBusy) return;
      state.engineBusy = true;
      ui.bridge.send("inbox.state", {}, 15000).then(function (data) {
        state.engine = data || state.engine;
        paintEngine();
      }).catch(function () {
      }).finally(function () {
        state.engineBusy = false;
      });
    }, ENGINE_POLL_MS);
  }

  function refreshEngineCard() {
    var host = document.getElementById("ar-engine");
    if (!host) return;
    host.innerHTML = enginePanelHtml();
    bindEngineControls();
    // The header's Start / Pause button and the status chip follow the engine at once, not on the next poll.
    paintEngine();
  }

  function loadEngine() {
    ui.bridge.send("inbox.state", {}, 15000).then(function (data) {
      state.engine = data || null;
      refreshEngineCard();
      startEnginePoll();
    }).catch(function (error) {
      var host = document.getElementById("ar-engine");
      if (host) host.innerHTML = '<div class="notice warning">' + icon("alert") + "<span>" + esc(error.message || t("autoReply.loadFailed")) + "</span></div>";
    });
  }

  function saveEngine(payload) {
    ui.bridge.send("inbox.save", payload, 20000).then(function (data) {
      state.engine = data || state.engine;
      paintEngine();
    }).catch(function (error) {
      ui.toast(error.message || t("autoReply.engineSaveFailed"), "error");
      loadEngine();
    });
  }

  function bindEngineControls() {
    Array.prototype.forEach.call(document.querySelectorAll("[data-engine-toggle]"), function (input) {
      input.addEventListener("change", function () {
        var payload = {};
        payload[input.getAttribute("data-engine-toggle")] = !!input.checked;
        saveEngine(payload);
      });
    });
    ["ar-cooldown", "ar-max", "ar-quiet-from", "ar-quiet-to"].forEach(function (id) {
      var input = document.getElementById(id);
      if (!input) return;
      input.addEventListener("change", function () {
        var cooldown = document.getElementById("ar-cooldown");
        var maxPerHour = document.getElementById("ar-max");
        var from = document.getElementById("ar-quiet-from");
        var to = document.getElementById("ar-quiet-to");
        var days = cooldown ? Math.round(Number(cooldown.value)) : 14;
        var max = maxPerHour ? Math.round(Number(maxPerHour.value)) : 30;
        if (!isFinite(days) || days < 0) days = 0;
        if (days > 365) days = 365;
        if (!isFinite(max) || max < 0) max = 0;
        if (max > 600) max = 600;
        saveEngine({
          cooldownDays: days,
          maxPerHour: max,
          quietFrom: from ? from.value : "",
          quietTo: to ? to.value : ""
        });
      });
    });
  }

  function toggleEngine() {
    var running = !!(state.engine && state.engine.running);
    ui.bridge.send(running ? "inbox.stop" : "inbox.start", {}, 30000).then(function (data) {
      state.engine = data || state.engine;
      refreshEngineCard();
      ui.toast(running ? t("autoReply.engineStoppedToast") : t("autoReply.engineStarted"), "success");
      startEnginePoll();
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function checkEngineNow() {
    ui.toast(t("autoReply.engineBusy"), "info");
    ui.bridge.send("inbox.poll-now", {}, 120000).then(function (data) {
      state.engine = data || state.engine;
      refreshEngineCard();
      startEnginePoll();
      ui.toast(t("autoReply.engineCheckDone"), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("autoReply.engineCheckFailed"), "error");
    });
  }

  function rowHtml(rule) {
    var trigger = rule.fallback
      ? '<span class="badge ar-type fallback">' + esc(t("autoReply.fallbackName")) + "</span>"
      : '<div class="ar-trigger"><strong title="' + esc(rule.sender) + '">' + esc(rule.sender || "—") + "</strong></div>";
    var message = rule.message
      ? esc(rule.message)
      : '<span class="subtle">' + esc(t("autoReply.noMessage")) + "</span>";
    var extra = rule.messageCount > 1 ? ' <span class="badge proxy">+' + ui.num(rule.messageCount - 1) + "</span>" : "";
    var attachments = rule.attachments ? ' <span class="badge proxy">' + icon("folder") + ui.num(rule.attachments) + "</span>" : "";
    return "<tr>" +
      "<td>" + trigger + "</td>" +
      '<td><span class="badge ar-type' + (rule.fallback ? " fallback" : "") + '">' + esc(typeLabel(rule.type, rule.fallback)) + "</span></td>" +
      '<td><div class="ar-reply" title="' + esc(rule.message) + '">' + message + extra + attachments + "</div></td>" +
      '<td><button class="ar-switch' + (rule.active ? " on" : "") + '" role="switch" aria-checked="' + (rule.active ? "true" : "false") + '" title="' + esc(rule.active ? t("autoReply.enabled") : t("autoReply.disabled")) + '" data-action="auto-reply-toggle" data-index="' + rule.index + '"></button></td>' +
      '<td><div class="ar-actions">' +
        '<button class="button ghost small icon-only" data-action="auto-reply-edit" data-index="' + rule.index + '" title="' + esc(t("autoReply.edit")) + '" aria-label="' + esc(t("autoReply.edit")) + '">' + icon("compose") + "</button>" +
        '<button class="button danger small icon-only" data-action="auto-reply-delete" data-index="' + rule.index + '" title="' + esc(t("autoReply.delete")) + '" aria-label="' + esc(t("autoReply.delete")) + '">' + icon("trash") + "</button>" +
      "</div></td>" +
    "</tr>";
  }

  function ruleByIndex(index) {
    if (index < 0) return null;
    for (var i = 0; i < state.rules.length; i++) {
      if (Number(state.rules[i].index) === index) return state.rules[i];
    }
    return state.rules[index] || null;
  }

  function filteredRules() {
    var query = state.query.trim().toLowerCase();
    if (!query) return state.rules;
    return state.rules.filter(function (rule) {
      return [rule.sender, rule.message, rule.type, typeLabel(rule.type, rule.fallback), rule.fallback ? t("autoReply.fallbackName") : ""].some(function (value) {
        return String(value == null ? "" : value).toLowerCase().indexOf(query) >= 0;
      });
    });
  }

  function tableHtml(rules) {
    return '<div class="table-wrap"><table>' +
      '<colgroup><col style="width:24%"><col style="width:16%"><col><col style="width:76px"><col style="width:110px"></colgroup>' +
      "<thead><tr>" +
        "<th>" + esc(t("autoReply.trigger")) + "</th>" +
        "<th>" + esc(t("autoReply.type")) + "</th>" +
        "<th>" + esc(t("autoReply.replies")) + "</th>" +
        "<th>" + esc(t("autoReply.active")) + "</th>" +
        '<th class="align-end">' + esc(t("autoReply.actions")) + "</th>" +
      "</tr></thead><tbody>" + rules.map(rowHtml).join("") + "</tbody></table></div>";
  }

  function contentHtml() {
    if (state.error) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
    }
    if (!state.loaded) {
      return '<div class="card"><div class="empty-state"><div class="empty-icon">' + icon("refresh") + "</div><p>" + esc(t("autoReply.loading")) + "</p></div></div>";
    }
    if (!state.rules.length) {
      return '<div class="card">' + ui.emptyState("message", t("autoReply.empty"), t("autoReply.emptyBody"),
        '<button class="button primary" data-action="auto-reply-add">' + icon("plus") + esc(t("autoReply.add")) + "</button>") + "</div>";
    }
    var visible = filteredRules();
    if (!visible.length) {
      return '<div class="card">' + ui.emptyState("search", t("autoReply.noMatch"), t("autoReply.noMatchBody"), "") + "</div>";
    }
    return tableHtml(visible);
  }

  function toolbarHtml() {
    var allActive = state.rules.length > 0 && state.rules.every(function (rule) { return rule.active; });
    return '<div class="toolbar ar-toolbar">' +
      '<div class="toolbar-left"><label class="search-field">' + icon("search") +
        '<input id="ar-search" type="search" value="' + esc(state.query) + '" placeholder="' + esc(t("autoReply.search")) + '" autocomplete="off">' +
      "</label></div>" +
      '<div class="toolbar-right">' +
        '<button class="button secondary" id="ar-toggle-all" data-action="auto-reply-toggle-all" data-active="' + (allActive ? "false" : "true") + '"' + (state.rules.length ? "" : " disabled") + ">" +
          toggleAllLabel(allActive) +
        "</button>" +
      "</div></div>";
  }

  function toggleAllLabel(allActive) {
    return icon(allActive ? "x" : "check") + esc(allActive ? t("autoReply.toggleAllOff") : t("autoReply.toggleAllOn"));
  }

  // 1.0.21: add a rule in one row on the page (same fields, checks and auto-reply.save as the dialog).
  function inlineHtml() {
    var options = TYPES.map(function (item) {
      return '<option value="' + item + '"' + (item === "Contains" ? " selected" : "") + ">" + esc(t("autoReply.type." + item)) + "</option>";
    }).join("");
    return '<form class="card ar-inline" id="ar-inline" autocomplete="off">' +
      '<div class="notice warning ar-form-error" id="ar-form-error"></div>' +
      '<div class="ar-inline-row">' +
        '<span class="ar-inline-icon">' + icon("plus") + "</span>" +
        '<label class="ar-inline-field ar-inline-key"><span class="sr-only">' + esc(t("autoReply.sender")) + '</span><input id="ar-sender" type="text" maxlength="50" dir="auto" placeholder="' + esc(t("autoReply.senderShort")) + '" title="' + esc(t("autoReply.sender")) + '"><small class="ar-error" id="ar-sender-error"></small></label>' +
        '<label class="ar-inline-field ar-inline-type"><span class="sr-only">' + esc(t("autoReply.type")) + '</span><select id="ar-type">' + options + "</select></label>" +
        '<label class="ar-inline-field ar-inline-msg"><span class="sr-only">' + esc(t("autoReply.message")) + '</span><input id="ar-message" type="text" dir="auto" placeholder="' + esc(t("autoReply.message")) + '"><small class="ar-error" id="ar-message-error"></small></label>' +
        '<label class="ar-check ar-inline-fb" title="' + esc(t("autoReply.fallbackHint")) + '"><input id="ar-fallback" type="checkbox"><span>' + esc(t("autoReply.fallbackName")) + "</span></label>" +
        '<button type="submit" class="button primary small ar-inline-add" data-keep-label title="' + esc(t("autoReply.add")) + '">' + icon("plus") + esc(t("autoReply.addShort")) + "</button>" +
      "</div></form>";
  }

  function pageHtml() {
    return '<div class="page ar-page">' +
      headerHtml() +
      '<div id="ar-engine" class="ar-engine">' + enginePanelHtml() + "</div>" +
      inlineHtml() +
      toolbarHtml() +
      '<div id="ar-content">' + contentHtml() + "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("autoReply.note")) + "</p>" +
      '<p class="muted text-xs mt-8" id="ar-path">' + esc(t("autoReply.file")) + ': <span class="mono">' + esc(state.path || "…") + "</span></p>" +
    "</div>";
  }

  function paint() {
    var stats = document.getElementById("ar-stats");
    if (stats) stats.innerHTML = statsHtml();
    var content = document.getElementById("ar-content");
    if (content) content.innerHTML = contentHtml();
    var path = document.getElementById("ar-path");
    if (path) path.innerHTML = esc(t("autoReply.file")) + ': <span class="mono">' + esc(state.path || "…") + "</span>";
    var toggleAll = document.getElementById("ar-toggle-all");
    if (toggleAll) {
      var allActive = state.rules.length > 0 && state.rules.every(function (rule) { return rule.active; });
      toggleAll.disabled = !state.rules.length;
      toggleAll.setAttribute("data-active", allActive ? "false" : "true");
      toggleAll.innerHTML = toggleAllLabel(allActive);
    }
    paintEngine();
  }

  function reload(force) {
    if (state.loading) return;
    if (state.loaded && !force) return;
    state.loading = true;
    ui.bridge.send("auto-reply.list", {}).then(function (data) {
      state.rules = data && Array.isArray(data.rules) ? data.rules : [];
      state.path = (data && data.path) || "";
      state.loaded = true;
      state.error = "";
    }).catch(function (error) {
      state.loaded = true;
      state.error = error.message || t("autoReply.loadFailed");
    }).finally(function () {
      state.loading = false;
      if (currentRoute() === "auto-reply") paint();
    });
  }

  function setFieldError(input, errorElement, message) {
    if (input) {
      input.classList.add("invalid");
      input.setAttribute("aria-invalid", "true");
    }
    if (errorElement) {
      errorElement.textContent = message;
      errorElement.classList.add("show");
    }
  }

  function clearFieldError(input, errorElement) {
    if (input) {
      input.classList.remove("invalid");
      input.removeAttribute("aria-invalid");
    }
    if (errorElement) {
      errorElement.textContent = "";
      errorElement.classList.remove("show");
    }
  }

  function showFormError(body, message) {
    var notice = body.querySelector("#ar-form-error");
    if (!notice) return;
    notice.innerHTML = icon("alert") + "<span>" + esc(message) + "</span>";
    notice.classList.add("show");
  }

  function clearFormError(body) {
    var notice = body.querySelector("#ar-form-error");
    if (!notice) return;
    notice.classList.remove("show");
    notice.innerHTML = "";
  }

  function openEditor(index) {
    var rule = ruleByIndex(index);
    var body = ui.showModal(rule ? t("autoReply.editTitle") : t("autoReply.addTitle"), "", [
      { label: t("common.cancel") },
      { label: t("common.save"), kind: "primary", onClick: function (element) { return saveEditor(index, element); } }
    ]);
    body.innerHTML = editorHtml(rule);
    var fallback = body.querySelector("#ar-fallback");
    var sender = body.querySelector("#ar-sender");
    var senderError = body.querySelector("#ar-sender-error");
    var messageInput = body.querySelector("#ar-message");
    var messageError = body.querySelector("#ar-message-error");
    if (fallback && sender) {
      fallback.addEventListener("change", function () {
        sender.disabled = fallback.checked;
        if (fallback.checked) {
          sender.value = "";
          clearFieldError(sender, senderError);
        }
      });
    }
    [sender, messageInput].forEach(function (input) {
      if (!input) return;
      input.addEventListener("input", function () {
        clearFieldError(input, input === sender ? senderError : messageError);
        clearFormError(body);
      });
    });
    body.addEventListener("keydown", function (event) {
      if (event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        ui.closeModal();
        return;
      }
      if (event.key !== "Enter" || event.isComposing || event.keyCode === 229) return;
      if (event.target && event.target.tagName === "TEXTAREA" && event.shiftKey) return;
      event.preventDefault();
      saveEditor(index, body);
    });
    if (sender && !sender.disabled) sender.focus();
    else if (fallback) fallback.focus();
  }

  function editorHtml(rule) {
    var fallback = !!(rule && rule.fallback);
    var sender = rule && !rule.fallback ? rule.sender : "";
    var type = rule && rule.type ? rule.type : "Exact";
    var message = rule ? rule.message : "";
    var options = TYPES.map(function (item) {
      return '<option value="' + item + '"' + (item === type ? " selected" : "") + ">" + esc(t("autoReply.type." + item)) + "</option>";
    }).join("");
    return '<div class="ar-form">' +
      '<div class="notice warning ar-form-error" id="ar-form-error"></div>' +
      '<div class="field-grid">' +
        '<label class="field"><span>' + esc(t("autoReply.sender")) + '</span><input id="ar-sender" type="text" maxlength="50" value="' + esc(sender) + '"' + (fallback ? " disabled" : "") + '><small class="ar-error" id="ar-sender-error"></small></label>' +
        '<label class="field"><span>' + esc(t("autoReply.type")) + '</span><select id="ar-type">' + options + "</select></label>" +
      "</div>" +
      '<label class="field mt-12"><span>' + esc(t("autoReply.message")) + '</span><textarea id="ar-message" rows="4">' + esc(message) + '</textarea><small class="ar-error" id="ar-message-error"></small></label>' +
      '<p class="muted text-xs">' + esc(t("autoReply.messageHint")) + "</p>" +
      '<p class="muted text-xs">' + esc(t("autoReply.enterToSave")) + "</p>" +
      '<label class="ar-check mt-12"><input id="ar-fallback" type="checkbox"' + (fallback ? " checked" : "") + "><span>" + esc(t("autoReply.fallback")) + "</span></label>" +
      '<p class="muted text-xs">' + esc(t("autoReply.fallbackHint")) + "</p>" +
      (rule && rule.messageCount > 1 ? '<div class="notice mt-12">' + icon("info") + "<span>" + esc(t("autoReply.moreMessages", { count: ui.num(rule.messageCount) })) + "</span></div>" : "") +
    "</div>";
  }

  function saveEditor(index, body) {
    if (!body || body.getAttribute("data-saving") === "1") return false;
    var senderInput = body.querySelector("#ar-sender");
    var typeInput = body.querySelector("#ar-type");
    var messageInput = body.querySelector("#ar-message");
    var fallbackInput = body.querySelector("#ar-fallback");
    var senderError = body.querySelector("#ar-sender-error");
    var messageError = body.querySelector("#ar-message-error");
    var fallback = !!(fallbackInput && fallbackInput.checked);
    var sender = senderInput ? senderInput.value.trim() : "";
    var message = messageInput ? messageInput.value : "";
    var existing = ruleByIndex(index);
    clearFieldError(senderInput, senderError);
    clearFieldError(messageInput, messageError);
    clearFormError(body);
    var valid = true;
    if (!fallback && !sender) {
      setFieldError(senderInput, senderError, t("autoReply.senderRequired"));
      valid = false;
    }
    if (!message.trim() && !(existing && Number(existing.messageCount) > 0)) {
      setFieldError(messageInput, messageError, t("autoReply.messageRequired"));
      valid = false;
    }
    if (!valid) {
      var firstInvalid = body.querySelector(".invalid");
      if (firstInvalid) firstInvalid.focus();
      return false;
    }
    var payload = {
      sender: sender,
      type: typeInput ? typeInput.value : "Exact",
      message: message,
      fallback: fallback
    };
    if (index >= 0) payload.index = index;
    body.setAttribute("data-saving", "1");
    ui.bridge.send("auto-reply.save", payload).then(function () {
      if (body.id === "ar-inline") {
        // 1.0.21: the inline add row stays on the page, emptied for the next rule.
        body.removeAttribute("data-saving");
        if (senderInput) senderInput.value = "";
        if (messageInput) messageInput.value = "";
        if (fallbackInput) { fallbackInput.checked = false; if (senderInput) senderInput.disabled = false; }
        if (senderInput) senderInput.focus();
      } else {
        ui.closeModal();
      }
      ui.toast(t("autoReply.saved"), "success");
      reload(true);
    }).catch(function (error) {
      body.removeAttribute("data-saving");
      showFormError(body, window.YAJES.ui.plainError(error && error.message));
    });
    return false;
  }

  function toggle(index) {
    var rule = ruleByIndex(index);
    if (!rule) return;
    ui.bridge.send("auto-reply.toggle", { index: index, active: !rule.active }).then(function (data) {
      rule.active = !!(data && data.active);
      ui.toast(rule.active ? t("autoReply.toggledOn") : t("autoReply.toggledOff"), "success");
      paint();
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function toggleAll(active) {
    if (state.togglingAll || !state.rules.length) return;
    state.togglingAll = true;
    ui.bridge.send("auto-reply.toggle-all", { active: active }).then(function (data) {
      var next = data && typeof data.active === "boolean" ? data.active : active;
      state.rules.forEach(function (rule) { rule.active = next; });
      ui.toast(next ? t("autoReply.allEnabled") : t("autoReply.allDisabled"), "success");
      paint();
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      state.togglingAll = false;
    });
  }

  function confirmDelete(index) {
    var rule = ruleByIndex(index);
    if (!rule) return;
    var label = rule.fallback ? t("autoReply.fallbackName") : (rule.sender || "—");
    ui.showModal(t("autoReply.deleteTitle"), t("autoReply.deleteBody", { name: label }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("auto-reply.delete", { index: index }).then(function () {
            ui.closeModal();
            ui.toast(t("autoReply.deleted"), "success");
            reload(true);
          }).catch(function (error) {
            ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
          return false;
        }
      }
    ]);
  }

  injectStyle();
  injectSharedStyle();

  YAJES.registerToolPage("auto-reply", {
    titleKey: "autoReply.title",
    render: pageHtml,
    bind: function () {
      var search = document.getElementById("ar-search");
      if (search) {
        // 1.0.28: the rules redraw once typing pauses; Esc clears at once.
        var searchLater = ui.debounce(function () {
          state.query = search.value;
          paint();
        }, 120);
        search.addEventListener("input", searchLater);
        search.addEventListener("keydown", function (event) {
          if (event.key === "Escape" && search.value) {
            searchLater.cancel();
            event.stopPropagation();
            search.value = "";
            state.query = "";
            paint();
          }
        });
      }
      var inline = document.getElementById("ar-inline");
      if (inline) {
        inline.addEventListener("submit", function (event) { event.preventDefault(); saveEditor(-1, inline); });
        var inlineFallback = inline.querySelector("#ar-fallback");
        var inlineSender = inline.querySelector("#ar-sender");
        if (inlineFallback && inlineSender) {
          inlineFallback.addEventListener("change", function () {
            inlineSender.disabled = inlineFallback.checked;
            if (inlineFallback.checked) { inlineSender.value = ""; clearFieldError(inlineSender, inline.querySelector("#ar-sender-error")); }
          });
        }
        [inlineSender, inline.querySelector("#ar-message")].forEach(function (input) {
          if (input) input.addEventListener("input", function () { clearFieldError(input, inline.querySelector(input.id === "ar-sender" ? "#ar-sender-error" : "#ar-message-error")); clearFormError(inline); });
        });
      }
      reload(false);
      stopEnginePoll();
      loadEngine();
    },
    actions: {
      "auto-reply-refresh": function () { reload(true); },
      "auto-reply-add": function () { openEditor(-1); },
      "auto-reply-edit": function (element) { openEditor(Number(element.getAttribute("data-index"))); },
      "auto-reply-toggle": function (element) { toggle(Number(element.getAttribute("data-index"))); },
      "auto-reply-toggle-all": function (element) { toggleAll(element.getAttribute("data-active") === "true"); },
      "auto-reply-delete": function (element) { confirmDelete(Number(element.getAttribute("data-index"))); },
      "inbox-engine-toggle": function () { toggleEngine(); },
      "inbox-engine-check": function () { checkEngineNow(); },
      "inbox-engine-open-ai": function () { location.hash = "ai-reply"; },
      "inbox-engine-open-recent": function () { location.hash = "ai-reply"; },
      "inbox-engine-open-saved": function () { location.hash = "saved-numbers"; }
    }
  });
})();
