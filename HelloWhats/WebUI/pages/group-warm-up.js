(function () {
  "use strict";

  const Y = window.YAJES;
  const ui = Y.ui;
  const t = ui.t;
  const esc = ui.esc;
  const icon = ui.icon;
  const bridge = ui.bridge;

  Y.i18n.add("en", {
    "groupWarmUp.title": "Group Warm-up",
    "groupWarmUp.subtitle": "Keep accounts active by chatting inside a WhatsApp group that every selected account shares.",
    "groupWarmUp.tools": "Tools",
    "groupWarmUp.refresh": "Refresh",
    "groupWarmUp.connect": "Open WhatsApp",
    "groupWarmUp.connected": "WhatsApp connected",
    "groupWarmUp.notConnected": "WhatsApp not connected",
    "groupWarmUp.step.accounts": "Select accounts",
    "groupWarmUp.step.conversation": "Conversation",
    "groupWarmUp.step.pause": "Pause settings",
    "groupWarmUp.accountsTitle": "Choose the accounts to warm up",
    "groupWarmUp.accountsBody": "Pick one or more accounts. They chat together in a group that every selected account belongs to.",
    "groupWarmUp.selectAll": "Select all",
    "groupWarmUp.selectNone": "Clear selection",
    "groupWarmUp.selected": "{count} selected",
    "groupWarmUp.default": "Default",
    "groupWarmUp.open": "Open",
    "groupWarmUp.closed": "Closed",
    "groupWarmUp.noAccounts": "No accounts yet. Add one from the Accounts page.",
    "groupWarmUp.openHint": "Accounts marked Closed are not open in the WhatsApp browser yet. Open them from Accounts before starting.",
    "groupWarmUp.conversationTitle": "Conversation lines",
    "groupWarmUp.conversationBody": "These lines are the messages sent to the shared group. One line per message.",
    "groupWarmUp.messageLabel": "Messages",
    "groupWarmUp.messagePlaceholder": "Write one message per line...",
    "groupWarmUp.loadDataset": "Load default lines",
    "groupWarmUp.clear": "Clear",
    "groupWarmUp.lineCount": "{count} lines",
    "groupWarmUp.pauseTitle": "Pause settings",
    "groupWarmUp.pauseBody": "Control how long the accounts wait between messages and after each full round.",
    "groupWarmUp.waitFrom": "Wait from (seconds)",
    "groupWarmUp.waitTo": "Wait to (seconds)",
    "groupWarmUp.pauseFrom": "Round pause from (seconds)",
    "groupWarmUp.pauseTo": "Round pause to (seconds)",
    "groupWarmUp.pauseHint": "A random wait inside the range is used after every message. The round pause runs after every pass over all accounts; set it to 0 to disable it.",
    "groupWarmUp.back": "Back",
    "groupWarmUp.next": "Next",
    "groupWarmUp.start": "Start warm-up",
    "groupWarmUp.runTitle": "Warm-up session",
    "groupWarmUp.runBody": "Keep this page open while the accounts chat. You can pause or stop at any time.",
    "groupWarmUp.startingBadge": "Preparing",
    "groupWarmUp.running": "Running",
    "groupWarmUp.paused": "Paused",
    "groupWarmUp.stopped": "Stopped",
    "groupWarmUp.pause": "Pause",
    "groupWarmUp.resume": "Resume",
    "groupWarmUp.stop": "Stop",
    "groupWarmUp.sent": "Messages sent",
    "groupWarmUp.failed": "Failed",
    "groupWarmUp.rounds": "Rounds",
    "groupWarmUp.elapsed": "Elapsed",
    "groupWarmUp.group": "Group",
    "groupWarmUp.log": "Activity log",
    "groupWarmUp.logCount": "{count} entries",
    "groupWarmUp.logEmpty": "Nothing has been sent yet.",
    "groupWarmUp.log.sent": "Sent",
    "groupWarmUp.log.error": "Error",
    "groupWarmUp.log.paused": "Paused",
    "groupWarmUp.log.resumed": "Resumed",
    "groupWarmUp.log.stopped": "Stopped",
    "groupWarmUp.log.done": "Finished",
    "groupWarmUp.log.info": "Info",
    "groupWarmUp.needOne": "Select at least one account.",
    "groupWarmUp.needMessage": "Write at least one message line.",
    "groupWarmUp.pauseInvalid": "The end value must be greater than or equal to the start value.",
    "groupWarmUp.notConnectedToast": "Open WhatsApp and connect an account first.",
    "groupWarmUp.connectHint": "WhatsApp is not connected yet. Open the browser, scan the QR code, then come back here."
  });

  Y.i18n.add("ar", {
    "groupWarmUp.title": "تهيئة عبر المجموعات",
    "groupWarmUp.subtitle": "حافظ على نشاط الحسابات عبر المحادثة داخل مجموعة واتساب تشترك فيها كل الحسابات المحددة.",
    "groupWarmUp.tools": "الأدوات",
    "groupWarmUp.refresh": "تحديث",
    "groupWarmUp.connect": "افتح واتساب",
    "groupWarmUp.connected": "واتساب متصل",
    "groupWarmUp.notConnected": "واتساب غير متصل",
    "groupWarmUp.step.accounts": "اختيار الحسابات",
    "groupWarmUp.step.conversation": "المحادثة",
    "groupWarmUp.step.pause": "إعدادات الانتظار",
    "groupWarmUp.accountsTitle": "اختر الحسابات التي ستُهيَّأ",
    "groupWarmUp.accountsBody": "اختر حسابًا واحدًا أو أكثر. تتبادل الحسابات الرسائل في مجموعة تشترك فيها جميعًا.",
    "groupWarmUp.selectAll": "تحديد الكل",
    "groupWarmUp.selectNone": "إلغاء التحديد",
    "groupWarmUp.selected": "المحدد: {count}",
    "groupWarmUp.default": "افتراضي",
    "groupWarmUp.open": "مفتوح",
    "groupWarmUp.closed": "مغلق",
    "groupWarmUp.noAccounts": "لا توجد حسابات بعد. أضف حسابًا من صفحة الحسابات.",
    "groupWarmUp.openHint": "الحسابات المعلّمة بـ «مغلق» ليست مفتوحة في متصفح واتساب. افتحها من صفحة الحسابات قبل البدء.",
    "groupWarmUp.conversationTitle": "أسطر المحادثة",
    "groupWarmUp.conversationBody": "هذه الأسطر هي الرسائل المرسلة إلى المجموعة المشتركة. كل سطر رسالة واحدة.",
    "groupWarmUp.messageLabel": "الرسائل",
    "groupWarmUp.messagePlaceholder": "اكتب رسالة في كل سطر...",
    "groupWarmUp.loadDataset": "تحميل الأسطر الافتراضية",
    "groupWarmUp.clear": "مسح",
    "groupWarmUp.lineCount": "الأسطر: {count}",
    "groupWarmUp.pauseTitle": "إعدادات الانتظار",
    "groupWarmUp.pauseBody": "تحكم في مدة الانتظار بين الرسائل وبعد كل دورة كاملة.",
    "groupWarmUp.waitFrom": "الانتظار من (ثانية)",
    "groupWarmUp.waitTo": "الانتظار إلى (ثانية)",
    "groupWarmUp.pauseFrom": "استراحة الدورة من (ثانية)",
    "groupWarmUp.pauseTo": "استراحة الدورة إلى (ثانية)",
    "groupWarmUp.pauseHint": "يُستخدم انتظار عشوائي ضمن النطاق بعد كل رسالة. تُنفَّذ استراحة الدورة بعد كل مرور على الحسابات، واجعلها 0 لتعطيلها.",
    "groupWarmUp.back": "السابق",
    "groupWarmUp.next": "التالي",
    "groupWarmUp.start": "ابدأ التهيئة",
    "groupWarmUp.runTitle": "جلسة التهيئة",
    "groupWarmUp.runBody": "أبقِ هذه الصفحة مفتوحة أثناء المحادثة. يمكنك الإيقاف المؤقت أو الإيقاف في أي وقت.",
    "groupWarmUp.startingBadge": "جارٍ التجهيز",
    "groupWarmUp.running": "قيد التشغيل",
    "groupWarmUp.paused": "متوقف مؤقتًا",
    "groupWarmUp.stopped": "متوقف",
    "groupWarmUp.pause": "إيقاف مؤقت",
    "groupWarmUp.resume": "استئناف",
    "groupWarmUp.stop": "إيقاف",
    "groupWarmUp.sent": "الرسائل المرسلة",
    "groupWarmUp.failed": "فشل",
    "groupWarmUp.rounds": "الدورات",
    "groupWarmUp.elapsed": "الوقت المنقضي",
    "groupWarmUp.group": "المجموعة",
    "groupWarmUp.log": "سجل النشاط",
    "groupWarmUp.logCount": "عدد السجلات: {count}",
    "groupWarmUp.logEmpty": "لم تُرسل أي رسالة بعد.",
    "groupWarmUp.log.sent": "أُرسلت",
    "groupWarmUp.log.error": "خطأ",
    "groupWarmUp.log.paused": "إيقاف مؤقت",
    "groupWarmUp.log.resumed": "استئناف",
    "groupWarmUp.log.stopped": "إيقاف",
    "groupWarmUp.log.done": "انتهت",
    "groupWarmUp.log.info": "معلومة",
    "groupWarmUp.needOne": "اختر حسابًا واحدًا على الأقل.",
    "groupWarmUp.needMessage": "اكتب سطر رسالة واحدًا على الأقل.",
    "groupWarmUp.pauseInvalid": "يجب أن تكون قيمة النهاية أكبر من أو تساوي قيمة البداية.",
    "groupWarmUp.notConnectedToast": "افتح واتساب واربط حسابًا أولًا.",
    "groupWarmUp.connectHint": "واتساب غير متصل بعد. افتح المتصفح وامسح رمز QR ثم عد إلى هنا."
  });

  const PAGE_ID = "group-warm-up-page";
  const PREFIX = "gwarmup";
  const IS_GROUP = true;
  const STEPS = ["accounts", "conversation", "pause"];

  const S = {
    ready: false,
    loading: false,
    accounts: [],
    selected: new Set(),
    connected: false,
    step: 0,
    message: "",
    messageEdited: false,
    waitFrom: 5,
    waitTo: 10,
    pauseFrom: 0,
    pauseTo: 0,
    snapshot: null,
    launching: false,
    pollTimer: null,
    watchConnection: false,
    wasActive: false
  };

  const STYLE_ID = "group-warm-up-page-style";

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    const style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = `
      .wu-steps { display:flex; gap:8px; flex-wrap:wrap; margin-bottom:14px; }
      .wu-step { display:flex; align-items:center; gap:8px; padding:8px 12px; border:1px solid var(--line); border-radius:10px; background:var(--surface); color:var(--muted); font-size:12px; font-weight:600; cursor:pointer; }
      .wu-step span { width:20px; height:20px; border-radius:50%; background:var(--surface-soft); display:grid; place-items:center; font-size:10px; }
      .wu-step.active { border-color:var(--brand); color:var(--brand-ink); background:var(--brand-soft); }
      .wu-step.active span { background:var(--brand); color:#fff; }
      .wu-step.done { color:var(--success); }
      .wu-step.done span { background:var(--success-soft); color:var(--success); }
      .wu-step-head { display:flex; gap:10px; align-items:flex-start; margin-bottom:14px; }
      .wu-step-num { width:26px; height:26px; border-radius:50%; background:var(--brand-soft); color:var(--brand-ink); display:grid; place-items:center; font-size:12px; font-weight:700; flex:0 0 26px; }
      .wu-step-head h2 { margin:0; font-size:15px; font-weight:650; }
      .wu-step-head p { margin:3px 0 0; color:var(--muted); font-size:12px; line-height:1.5; }
      .wu-inline-toolbar { margin:12px 0 0; }
      .wu-account-list { display:flex; flex-direction:column; gap:6px; max-height:380px; overflow:auto; }
      .wu-account { display:flex; align-items:center; gap:10px; padding:9px 11px; border:1px solid var(--line); border-radius:9px; background:var(--surface); cursor:pointer; }
      .wu-account:hover { background:var(--surface-soft); }
      .wu-account.selected { border-color:var(--brand); background:var(--brand-soft); }
      .wu-account input { width:16px; height:16px; accent-color:var(--brand); flex:0 0 16px; }
      .wu-account-main { flex:1; min-width:0; display:flex; flex-direction:column; }
      .wu-account-main strong { font-size:12.5px; font-weight:600; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }
      .wu-account-main small { color:var(--subtle); font-size:10.5px; font-family:ui-monospace, SFMono-Regular, Consolas, monospace; direction:ltr; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }
      .wu-flag { font-size:10.5px; font-weight:600; color:var(--subtle); }
      .wu-flag.ok { color:var(--success); }
      .wu-textarea { width:100%; min-height:220px; padding:10px 11px; border:1px solid var(--line); border-radius:9px; background:var(--surface); color:var(--ink); font-size:12.5px; line-height:1.6; resize:vertical; outline:none; font-family:inherit; }
      .wu-textarea:focus { border-color:#9ed5c9; box-shadow:0 0 0 3px var(--brand-soft); }
      .wu-nav { margin-top:14px; margin-bottom:0; }
      .wu-chip { display:inline-flex; align-items:center; gap:5px; padding:5px 9px; border-radius:8px; font-size:11px; font-weight:600; white-space:nowrap; }
      .wu-chip .icon { width:13px; height:13px; }
      .wu-chip.ok { background:var(--success-soft); color:var(--success); }
      .wu-chip.warn { background:var(--surface-soft); color:var(--muted); }
      .wu-run { margin-bottom:16px; }
      .wu-run-head { display:flex; align-items:flex-start; justify-content:space-between; gap:14px; flex-wrap:wrap; }
      .wu-run-head h2 { margin:0; font-size:15px; display:flex; align-items:center; gap:8px; }
      .wu-run-head p { margin:3px 0 0; color:var(--muted); font-size:12px; }
      .wu-run-group { display:inline-flex; align-items:center; gap:6px; margin-top:10px; padding:5px 9px; border-radius:8px; background:var(--surface-soft); color:var(--muted); font-size:11px; font-weight:600; }
      .wu-run-group .icon { width:13px; height:13px; }
      .wu-stats { grid-template-columns:repeat(4,minmax(0,1fr)); margin-top:14px; margin-bottom:14px; }
      .wu-current { display:flex; gap:10px; align-items:flex-start; padding:10px 12px; border:1px solid var(--line); border-radius:9px; background:var(--surface-soft); margin-bottom:14px; }
      .wu-current-dot { width:8px; height:8px; border-radius:50%; background:var(--brand); margin-top:5px; flex:0 0 8px; animation:wu-pulse 1.4s ease-in-out infinite; }
      .wu-current strong { font-size:12px; }
      .wu-current p { margin:2px 0 0; color:var(--muted); font-size:11.5px; }
      @keyframes wu-pulse { 0%,100% { opacity:1; } 50% { opacity:.35; } }
      .wu-log-head { display:flex; align-items:center; justify-content:space-between; gap:10px; margin-bottom:8px; }
      .wu-log-head strong { font-size:12.5px; }
      .wu-log { max-height:320px; overflow:auto; border:1px solid var(--line); border-radius:10px; background:var(--surface); }
      .wu-log-row { display:flex; gap:9px; align-items:baseline; padding:7px 10px; border-bottom:1px solid var(--line); font-size:11.5px; }
      .wu-log-row:last-child { border-bottom:0; }
      .wu-log-time { color:var(--subtle); flex:0 0 auto; }
      .wu-log-kind { flex:0 0 auto; font-weight:600; color:var(--muted); }
      .wu-log-row.sent .wu-log-kind { color:var(--success); }
      .wu-log-row.error .wu-log-kind { color:var(--danger); }
      .wu-log-text { min-width:0; word-break:break-word; }
    `;
    document.head.appendChild(style);
  }

  function act(name) {
    return PREFIX + "-" + name;
  }

  function stepFrom(element) {
    const value = Number(element.getAttribute("data-step"));
    return Number.isFinite(value) ? Math.max(0, Math.min(STEPS.length - 1, Math.trunc(value))) : 0;
  }

  function readNumber(id, fallback) {
    const element = document.getElementById(id);
    if (!element) return fallback;
    const value = Math.trunc(Number(element.value));
    return Number.isFinite(value) ? Math.max(0, Math.min(86400, value)) : fallback;
  }

  function lineCount(text) {
    return String(text || "").split("\n").map((line) => line.trim()).filter(Boolean).length;
  }

  function clock(seconds) {
    const total = Math.max(0, Math.trunc(Number(seconds) || 0));
    const minutes = Math.floor(total / 60);
    const rest = total % 60;
    return minutes + ":" + String(rest).padStart(2, "0");
  }

  function saveStep() {
    if (S.step === 1) {
      const box = document.getElementById(PREFIX + "-message");
      if (box) S.message = box.value;
    } else if (S.step === 2) {
      S.waitFrom = readNumber(PREFIX + "-wait-from", S.waitFrom);
      S.waitTo = readNumber(PREFIX + "-wait-to", S.waitTo);
      S.pauseFrom = readNumber(PREFIX + "-pause-from", S.pauseFrom);
      S.pauseTo = readNumber(PREFIX + "-pause-to", S.pauseTo);
    }
  }

  function validateStep() {
    if (S.step === 0) {
      if (S.selected.size === 0) {
        ui.toast(t("groupWarmUp.needOne"), "warning");
        return false;
      }
    } else if (S.step === 1) {
      if (!S.message.trim()) {
        ui.toast(t("groupWarmUp.needMessage"), "warning");
        return false;
      }
    } else if (S.step === 2) {
      if (S.waitTo < S.waitFrom || S.pauseTo < S.pauseFrom) {
        ui.toast(t("groupWarmUp.pauseInvalid"), "warning");
        return false;
      }
    }
    return true;
  }

  function pruneSelection() {
    const known = new Set(S.accounts.map((account) => account.id));
    Array.from(S.selected).forEach((id) => {
      if (!known.has(id)) S.selected.delete(id);
    });
  }

  function applySnapshot(snap) {
    if (!snap || typeof snap !== "object") return;
    S.snapshot = snap;
    if (typeof snap.connected === "boolean") S.connected = snap.connected;
    if (!S.messageEdited && !S.message && snap.defaultMessage) S.message = snap.defaultMessage;
  }

  function pageHeader() {
    const connected = S.connected;
    return ui.header("groupWarmUp.title", "groupWarmUp.subtitle", `
      <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("groupWarmUp.tools"))}</button>
      <button class="button secondary" data-action="${act("refresh")}">${icon("refresh")}${esc(t("groupWarmUp.refresh"))}</button>
      <button class="button primary" data-action="${act("connect")}">${icon("qr")}${esc(t("groupWarmUp.connect"))}</button>
      <span class="wu-chip ${connected ? "ok" : "warn"}">${icon(connected ? "check" : "plug")}${esc(t(connected ? "groupWarmUp.connected" : "groupWarmUp.notConnected"))}</span>`);
  }

  function render() {
    const snap = S.snapshot || {};
    const active = !!(snap.running || snap.starting || S.launching);
    const hasRun = S.wasActive || Number(snap.sent) > 0 || Number(snap.failed) > 0 || (Array.isArray(snap.log) && snap.log.length > 0);
    return `<div class="page" id="${PAGE_ID}">
      ${pageHeader()}
      ${active || hasRun ? `<div class="card pad wu-run" id="${PREFIX}-run">${runInner()}</div>` : ""}
      ${active ? "" : wizard()}
    </div>`;
  }

  function wizard() {
    const steps = STEPS.map((key, index) => `<button class="wu-step ${index === S.step ? "active" : ""} ${index < S.step ? "done" : ""}" data-action="${act("goto")}" data-step="${index}"><span>${index + 1}</span>${esc(t("groupWarmUp.step." + key))}</button>`).join("");
    const last = S.step >= STEPS.length - 1;
    return `<div class="wu-steps">${steps}</div>
      <div class="card pad">${stepBody()}</div>
      <div class="toolbar wu-nav">
        <div class="toolbar-left">${S.step > 0 ? `<button class="button secondary" data-action="${act("back")}">${esc(t("groupWarmUp.back"))}</button>` : ""}</div>
        <div class="toolbar-right">${last
          ? `<button class="button primary" data-action="${act("start")}" ${S.connected ? "" : "disabled"}>${icon("play")}${esc(t("groupWarmUp.start"))}</button>`
          : `<button class="button primary" data-action="${act("next")}">${esc(t("groupWarmUp.next"))}${icon("arrow")}</button>`}</div>
      </div>`;
  }

  function stepBody() {
    if (S.step === 0) return accountsStep();
    if (S.step === 1) return conversationStep();
    return pauseStep();
  }

  function accountsStep() {
    const rows = S.accounts.length
      ? S.accounts.map((account) => `<label class="wu-account ${S.selected.has(account.id) ? "selected" : ""}">
          <input type="checkbox" data-action="${act("toggle-account")}" data-account-id="${esc(account.id)}" ${S.selected.has(account.id) ? "checked" : ""}>
          <span class="wu-account-main"><strong>${esc(account.name || account.sessionId || account.id)}</strong><small>${esc(account.sessionId || account.id)}</small></span>
          ${account.isDefault ? `<span class="badge default">${esc(t("groupWarmUp.default"))}</span>` : ""}
          <span class="wu-flag ${account.open ? "ok" : ""}">${esc(t(account.open ? "groupWarmUp.open" : "groupWarmUp.closed"))}</span>
        </label>`).join("")
      : `<div class="empty-inline">${esc(t("groupWarmUp.noAccounts"))}</div>`;
    return `<div class="wu-step-head"><span class="wu-step-num">1</span><div><h2>${esc(t("groupWarmUp.accountsTitle"))}</h2><p>${esc(t("groupWarmUp.accountsBody"))}</p></div></div>
      <div class="toolbar wu-inline-toolbar">
        <div class="toolbar-left">
          <button class="button ghost small" data-action="${act("select-all")}">${esc(t("groupWarmUp.selectAll"))}</button>
          <button class="button ghost small" data-action="${act("select-none")}">${esc(t("groupWarmUp.selectNone"))}</button>
        </div>
        <div class="toolbar-right text-xs subtle">${esc(t("groupWarmUp.selected", { count: ui.num(S.selected.size) }))}</div>
      </div>
      <div class="wu-account-list">${rows}</div>
      ${S.connected ? "" : `<div class="notice warning mt-12">${icon("wifi")}<span>${esc(t("groupWarmUp.connectHint"))}</span></div>`}
      <div class="notice mt-12">${icon("info")}<span>${esc(t("groupWarmUp.openHint"))}</span></div>`;
  }

  function conversationStep() {
    return `<div class="wu-step-head"><span class="wu-step-num">2</span><div><h2>${esc(t("groupWarmUp.conversationTitle"))}</h2><p>${esc(t("groupWarmUp.conversationBody"))}</p></div></div>
      <div class="field">
        <label for="${PREFIX}-message">${esc(t("groupWarmUp.messageLabel"))}</label>
        <textarea id="${PREFIX}-message" class="wu-textarea" spellcheck="false" placeholder="${esc(t("groupWarmUp.messagePlaceholder"))}">${esc(S.message)}</textarea>
      </div>
      <div class="toolbar wu-inline-toolbar">
        <div class="toolbar-left">
          <button class="button ghost small" data-action="${act("load-dataset")}">${icon("spark")}${esc(t("groupWarmUp.loadDataset"))}</button>
          <button class="button ghost small" data-action="${act("clear-message")}">${icon("trash")}${esc(t("groupWarmUp.clear"))}</button>
        </div>
        <div class="toolbar-right text-xs subtle">${esc(t("groupWarmUp.lineCount", { count: ui.num(lineCount(S.message)) }))}</div>
      </div>`;
  }

  function pauseStep() {
    const field = (id, key, value) => `<div class="field"><label for="${id}">${esc(t(key))}</label><input id="${id}" type="number" min="0" max="86400" step="1" value="${esc(value)}"></div>`;
    return `<div class="wu-step-head"><span class="wu-step-num">3</span><div><h2>${esc(t("groupWarmUp.pauseTitle"))}</h2><p>${esc(t("groupWarmUp.pauseBody"))}</p></div></div>
      <div class="field-grid">
        ${field(PREFIX + "-wait-from", "groupWarmUp.waitFrom", S.waitFrom)}
        ${field(PREFIX + "-wait-to", "groupWarmUp.waitTo", S.waitTo)}
        ${field(PREFIX + "-pause-from", "groupWarmUp.pauseFrom", S.pauseFrom)}
        ${field(PREFIX + "-pause-to", "groupWarmUp.pauseTo", S.pauseTo)}
      </div>
      <div class="notice mt-12">${icon("info")}<span>${esc(t("groupWarmUp.pauseHint"))}</span></div>`;
  }

  function runInner() {
    const snap = S.snapshot || {};
    const active = !!(snap.running || snap.starting || S.launching);
    const paused = !!snap.paused;
    const statusKey = S.launching || snap.starting ? "groupWarmUp.startingBadge" : paused ? "groupWarmUp.paused" : active ? "groupWarmUp.running" : "groupWarmUp.stopped";
    const group = snap.group && snap.group.name ? `<div class="wu-run-group">${icon("contacts")}${esc(t("groupWarmUp.group"))}: ${esc(snap.group.name)}</div>` : "";
    const stat = (key, value, iconName, raw) => `<div class="stat"><div class="stat-top"><span>${esc(t(key))}</span><span class="stat-icon">${icon(iconName)}</span></div><div class="stat-value">${raw ? esc(value) : ui.num(value)}</div></div>`;
    return `<div class="wu-run-head">
        <div><h2>${esc(t("groupWarmUp.runTitle"))}<span class="badge ${active ? "default" : ""}">${esc(t(statusKey))}</span></h2><p>${esc(t("groupWarmUp.runBody"))}</p></div>
        <div class="toolbar-right">
          <button class="button secondary" data-action="${act("pause")}" ${active ? "" : "disabled"}>${icon(paused ? "play" : "pause")}${esc(t(paused ? "groupWarmUp.resume" : "groupWarmUp.pause"))}</button>
          <button class="button danger" data-action="${act("stop")}" ${active ? "" : "disabled"}>${icon("x")}${esc(t("groupWarmUp.stop"))}</button>
        </div>
      </div>
      ${group}
      <div class="stat-grid wu-stats">
        ${stat("groupWarmUp.sent", snap.sent, "message")}
        ${stat("groupWarmUp.failed", snap.failed, "alert")}
        ${stat("groupWarmUp.rounds", snap.rounds, "refresh")}
        ${stat("groupWarmUp.elapsed", clock(snap.elapsedSeconds), "clock", true)}
      </div>
      ${currentHtml(snap)}
      ${logHtml(snap)}`;
  }

  function currentHtml(snap) {
    const current = snap.current || {};
    if (!current.from && !current.message) return "";
    return `<div class="wu-current"><span class="wu-current-dot"></span><div><strong>${esc(current.from || "?")} → ${esc(current.to || "?")}</strong><p>${esc(current.message || "")}</p></div></div>`;
  }

  const KIND_KEYS = { sent: "groupWarmUp.log.sent", error: "groupWarmUp.log.error", paused: "groupWarmUp.log.paused", resumed: "groupWarmUp.log.resumed", stopped: "groupWarmUp.log.stopped", done: "groupWarmUp.log.done", info: "groupWarmUp.log.info" };

  function logHtml(snap) {
    const entries = Array.isArray(snap.log) ? snap.log.slice().reverse() : [];
    const rows = entries.length
      ? entries.map((entry) => `<div class="wu-log-row ${esc(entry.kind || "")}">
          <span class="wu-log-time mono">${esc(entry.time || "")}</span>
          <span class="wu-log-kind">${esc(t(KIND_KEYS[entry.kind] || "groupWarmUp.log.info"))}</span>
          <span class="wu-log-text">${esc(logText(entry))}</span>
        </div>`).join("")
      : `<div class="empty-inline" style="padding:14px">${esc(t("groupWarmUp.logEmpty"))}</div>`;
    return `<div class="wu-log-head"><strong>${esc(t("groupWarmUp.log"))}</strong><span class="text-xs subtle">${esc(t("groupWarmUp.logCount", { count: ui.num(entries.length) }))}</span></div>
      <div class="wu-log">${rows}</div>`;
  }

  function logText(entry) {
    if (entry.from || entry.to) {
      return (entry.from ? entry.from + " → " + entry.to + ": " : "") + (entry.message || "");
    }
    return entry.message || "";
  }

  function updateRunCard() {
    const host = document.getElementById(PREFIX + "-run");
    if (host) host.innerHTML = runInner();
  }

  function startPolling() {
    if (S.pollTimer) return;
    S.pollTimer = setInterval(poll, 1500);
  }

  function stopPolling() {
    if (S.pollTimer) {
      clearInterval(S.pollTimer);
      S.pollTimer = null;
    }
  }

  function poll() {
    if (!document.getElementById(PAGE_ID)) {
      stopPolling();
      return;
    }
    bridge.send("warm-up.state", { isGroup: IS_GROUP }, 15000).then((snap) => {
      applySnapshot(snap);
      const active = !!(snap.running || snap.starting || S.launching);
      if (S.watchConnection && snap.connected) {
        S.watchConnection = false;
        refresh();
        return;
      }
      if (active) {
        S.wasActive = true;
        updateRunCard();
        return;
      }
      if (!S.watchConnection) {
        stopPolling();
        if (S.wasActive) {
          S.wasActive = false;
          ui.render();
        } else {
          updateRunCard();
        }
      }
    }).catch(() => stopPolling());
  }

  function load() {
    if (S.loading) return;
    S.loading = true;
    Promise.all([
      bridge.send("warm-up.accounts", {}),
      bridge.send("warm-up.state", { isGroup: IS_GROUP })
    ]).then((results) => {
      const data = results[0] || {};
      const snap = results[1] || {};
      S.accounts = Array.isArray(data.accounts) ? data.accounts : [];
      S.connected = !!data.connected || !!snap.connected;
      applySnapshot(snap);
      pruneSelection();
      S.ready = true;
      ui.render();
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error")).finally(() => {
      S.loading = false;
    });
  }

  function refresh() {
    Promise.all([
      bridge.send("warm-up.accounts", {}),
      bridge.send("warm-up.state", { isGroup: IS_GROUP })
    ]).then((results) => {
      const data = results[0] || {};
      const snap = results[1] || {};
      S.accounts = Array.isArray(data.accounts) ? data.accounts : [];
      S.connected = !!data.connected || !!snap.connected;
      applySnapshot(snap);
      pruneSelection();
      ui.render();
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function connect() {
    S.watchConnection = true;
    bridge.send("open-whatsapp", {}).catch((error) => {
      S.watchConnection = false;
      ui.toast(error.message || t("toast.error"), "error");
    });
    startPolling();
  }

  function start() {
    saveStep();
    if (!validateStep()) return;
    if (!S.connected) {
      ui.toast(t("groupWarmUp.notConnectedToast"), "warning");
      return;
    }
    const ids = Array.from(S.selected);
    S.launching = true;
    ui.render();
    startPolling();
    bridge.send("warm-up.start", {
      isGroup: IS_GROUP,
      accountId: ids.join(","),
      accountIds: ids,
      message: S.message,
      pauseFrom: S.pauseFrom,
      pauseTo: S.pauseTo,
      waitFrom: S.waitFrom,
      waitTo: S.waitTo
    }, 600000).then((snap) => {
      S.launching = false;
      applySnapshot(snap);
      ui.render();
    }).catch((error) => {
      S.launching = false;
      stopPolling();
      ui.toast(error.message || t("toast.error"), "error");
      ui.render();
    });
  }

  function pause() {
    bridge.send("warm-up.pause", {}, 15000).then((snap) => {
      applySnapshot(snap);
      updateRunCard();
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function stop() {
    bridge.send("warm-up.stop", {}, 15000).then((snap) => {
      applySnapshot(snap);
      stopPolling();
      S.wasActive = false;
      ui.render();
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function bind() {
    const box = document.getElementById(PREFIX + "-message");
    if (box) {
      box.addEventListener("input", () => {
        S.message = box.value;
        S.messageEdited = true;
      });
    }
    if (!S.ready) {
      load();
      return;
    }
    const snap = S.snapshot;
    if ((snap && (snap.running || snap.starting)) || S.launching) startPolling();
  }

  const actions = {};
  actions[act("goto")] = function (element) {
    saveStep();
    S.step = stepFrom(element);
    ui.render();
  };
  actions[act("next")] = function () {
    saveStep();
    if (!validateStep()) return;
    S.step = Math.min(STEPS.length - 1, S.step + 1);
    ui.render();
  };
  actions[act("back")] = function () {
    saveStep();
    S.step = Math.max(0, S.step - 1);
    ui.render();
  };
  actions[act("toggle-account")] = function (element) {
    const id = element.getAttribute("data-account-id");
    if (!id) return;
    if (S.selected.has(id)) S.selected.delete(id);
    else S.selected.add(id);
    ui.render();
  };
  actions[act("select-all")] = function () {
    S.accounts.forEach((account) => S.selected.add(account.id));
    ui.render();
  };
  actions[act("select-none")] = function () {
    S.selected.clear();
    ui.render();
  };
  actions[act("refresh")] = refresh;
  actions[act("connect")] = connect;
  actions[act("load-dataset")] = function () {
    const snap = S.snapshot || {};
    if (snap.defaultMessage) {
      S.message = snap.defaultMessage;
      S.messageEdited = false;
      ui.render();
    }
  };
  actions[act("clear-message")] = function () {
    S.message = "";
    S.messageEdited = true;
    ui.render();
  };
  actions[act("start")] = start;
  actions[act("pause")] = pause;
  actions[act("stop")] = stop;

  injectStyle();

  Y.registerToolPage("group-warm-up", {
    titleKey: "groupWarmUp.title",
    render: render,
    bind: bind,
    actions: actions
  });
})();
