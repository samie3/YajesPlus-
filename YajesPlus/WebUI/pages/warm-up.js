(function () {
  "use strict";

  const Y = window.YAJES;
  const ui = Y.ui;
  const t = ui.t;
  const esc = ui.esc;
  const icon = ui.icon;
  const bridge = ui.bridge;

  Y.i18n.add("en", {
    "warmUp.title": "Account Warm-up",
    "warmUp.subtitle": "Build up activity safely by chatting between your own WhatsApp accounts.",
    "warmUp.tools": "All tools",
    "warmUp.refresh": "Refresh",
    "warmUp.connect": "Open WhatsApp",
    "warmUp.connected": "WhatsApp connected",
    "warmUp.notConnected": "WhatsApp not connected",
    "warmUp.step.accounts": "Select accounts",
    "warmUp.step.conversation": "Conversation",
    "warmUp.step.pause": "Pace",
    "warmUp.accountsTitle": "Choose the accounts to warm up",
    "warmUp.accountsBody": "Pick two or more accounts. Messages are exchanged between them so every account builds activity.",
    "warmUp.selectAll": "Select all",
    "warmUp.selectNone": "Clear selection",
    "warmUp.selected": "{count} selected",
    "warmUp.default": "Default",
    "warmUp.open": "Open",
    "warmUp.closed": "Closed",
    "warmUp.noAccounts": "No accounts yet. Add one from the Accounts page.",
    "warmUp.openHint": "Accounts marked Closed are not open in the WhatsApp browser yet. Open them from Accounts before starting.",
    "warmUp.conversationTitle": "Conversation lines",
    "warmUp.conversationBody": "These lines are the messages the accounts send to each other. One line per message.",
    "warmUp.messageLabel": "Messages",
    "warmUp.messagePlaceholder": "Write one message per line...",
    "warmUp.loadDataset": "Load default lines",
    "warmUp.clear": "Clear",
    "warmUp.lineCount": "{count} lines",
    "warmUp.method": "Warming method",
    "warmUp.methodOne": "One to one",
    "warmUp.methodOneBody": "Each account chats with the next account in the list. Best for new accounts.",
    "warmUp.methodTwo": "One to many",
    "warmUp.methodTwoBody": "Every pair of accounts exchanges messages in both directions. Best for older accounts.",
    "warmUp.pauseTitle": "Pace",
    "warmUp.paceGap": "between messages",
    "warmUp.pauseBody": "Control how long the accounts wait between messages and after each full round.",
    "warmUp.waitFrom": "Wait from (seconds)",
    "warmUp.waitTo": "Wait to (seconds)",
    "warmUp.pauseFrom": "Round pause from (seconds)",
    "warmUp.pauseTo": "Round pause to (seconds)",
    "warmUp.pauseHint": "Each message waits a random time within this range. The round pause runs after every account has had a turn (0 turns it off). Use 0–600 seconds.",
    "warmUp.back": "Back",
    "warmUp.next": "Next",
    "warmUp.start": "Start warm-up",
    "warmUp.runTitle": "Warm-up session",
    "warmUp.runBody": "The session keeps running if you leave this page. You can pause or stop at any time.",
    "warmUp.startingBadge": "Preparing",
    "warmUp.running": "Running",
    "warmUp.paused": "Paused",
    "warmUp.stopped": "Stopped",
    "warmUp.waitingConnection": "Waiting for WhatsApp",
    "warmUp.pause": "Pause",
    "warmUp.resume": "Resume",
    "warmUp.stop": "Stop",
    "warmUp.sent": "Messages sent",
    "warmUp.failed": "Failed",
    "warmUp.rounds": "Rounds",
    "warmUp.elapsed": "Elapsed",
    "warmUp.currentActivity": "Current activity",
    "warmUp.log": "Activity log",
    "warmUp.logCount": "{count} entries",
    "warmUp.logCapped": "Showing the latest {count} entries.",
    "warmUp.logEmpty": "Nothing has been sent yet.",
    "warmUp.log.sent": "Sent",
    "warmUp.log.error": "Error",
    "warmUp.log.paused": "Paused",
    "warmUp.log.resumed": "Resumed",
    "warmUp.log.stopped": "Stopped",
    "warmUp.log.done": "Finished",
    "warmUp.log.info": "Info",
    "warmUp.selectFirst": "Select at least one account.",
    "warmUp.needTwo": "Select at least two accounts.",
    "warmUp.needMessage": "Write at least one message line.",
    "warmUp.rangeInvalid": "Enter whole numbers between 0 and 600 seconds.",
    "warmUp.pauseInvalid": "The end value must be greater than or equal to the start value.",
    "warmUp.notConnectedToast": "Open WhatsApp and connect an account first.",
    "warmUp.notConnectedInline": "WhatsApp is not connected. Open WhatsApp and connect an account first.",
    "warmUp.connectHint": "WhatsApp is not connected yet. Open the browser, scan the QR code, then come back here.",
    "warmUp.disconnectedHint": "WhatsApp disconnected. The warm-up pauses automatically.",
    "warmUp.disconnectedPaused": "WhatsApp disconnected. Reconnect it, then press Resume.",
    "warmUp.reconnectedHint": "WhatsApp reconnected. Press Resume to continue.",
    "warmUp.resumeBlocked": "WhatsApp is still disconnected. The warm-up stays paused."
  });

  Y.i18n.add("ar", {
    "warmUp.title": "تهيئة الحساب",
    "warmUp.subtitle": "ابنِ نشاطًا آمنًا عبر المحادثة بين حساباتك في واتساب.",
    "warmUp.tools": "كل الأدوات",
    "warmUp.refresh": "تحديث",
    "warmUp.connect": "افتح واتساب",
    "warmUp.connected": "واتساب متصل",
    "warmUp.notConnected": "واتساب غير متصل",
    "warmUp.step.accounts": "اختيار الحسابات",
    "warmUp.step.conversation": "المحادثة",
    "warmUp.step.pause": "الوتيرة",
    "warmUp.accountsTitle": "اختر الحسابات التي ستُهيَّأ",
    "warmUp.accountsBody": "اختر حسابين أو أكثر. تتبادل الحسابات الرسائل بينها لبناء نشاط طبيعي.",
    "warmUp.selectAll": "تحديد الكل",
    "warmUp.selectNone": "إلغاء التحديد",
    "warmUp.selected": "المحدد: {count}",
    "warmUp.default": "افتراضي",
    "warmUp.open": "مفتوح",
    "warmUp.closed": "مغلق",
    "warmUp.noAccounts": "لا توجد حسابات بعد. أضف حسابًا من صفحة الحسابات.",
    "warmUp.openHint": "الحسابات المعلّمة بـ «مغلق» ليست مفتوحة في متصفح واتساب. افتحها من صفحة الحسابات قبل البدء.",
    "warmUp.conversationTitle": "أسطر المحادثة",
    "warmUp.conversationBody": "هذه الأسطر هي الرسائل التي تتبادلها الحسابات. كل سطر رسالة واحدة.",
    "warmUp.messageLabel": "الرسائل",
    "warmUp.messagePlaceholder": "اكتب رسالة في كل سطر...",
    "warmUp.loadDataset": "تحميل الأسطر الافتراضية",
    "warmUp.clear": "مسح",
    "warmUp.lineCount": "الأسطر: {count}",
    "warmUp.method": "طريقة التهيئة",
    "warmUp.methodOne": "واحد إلى واحد",
    "warmUp.methodOneBody": "كل حساب يحادث الحساب التالي في القائمة. الأنسب للحسابات الجديدة.",
    "warmUp.methodTwo": "واحد إلى متعدد",
    "warmUp.methodTwoBody": "كل زوج من الحسابات يتبادل الرسائل في الاتجاهين. الأنسب للحسابات القديمة.",
    "warmUp.pauseTitle": "الوتيرة",
    "warmUp.paceGap": "بين كل رسالة وأخرى",
    "warmUp.pauseBody": "تحكم في مدة الانتظار بين الرسائل وبعد كل دورة كاملة.",
    "warmUp.waitFrom": "الانتظار من (ثانية)",
    "warmUp.waitTo": "الانتظار إلى (ثانية)",
    "warmUp.pauseFrom": "استراحة الدورة من (ثانية)",
    "warmUp.pauseTo": "استراحة الدورة إلى (ثانية)",
    "warmUp.pauseHint": "تنتظر كل رسالة وقتًا عشوائيًا ضمن هذا النطاق. تعمل استراحة الجولة بعد أن يأخذ كل حساب دوره (0 لإيقافها). استخدم من 0 إلى 600 ثانية.",
    "warmUp.back": "السابق",
    "warmUp.next": "التالي",
    "warmUp.start": "ابدأ التهيئة",
    "warmUp.runTitle": "جلسة التهيئة",
    "warmUp.runBody": "تستمر الجلسة حتى لو غادرت هذه الصفحة. يمكنك الإيقاف المؤقت أو الإيقاف في أي وقت.",
    "warmUp.startingBadge": "جارٍ التجهيز",
    "warmUp.running": "قيد التشغيل",
    "warmUp.paused": "متوقف مؤقتًا",
    "warmUp.stopped": "متوقف",
    "warmUp.waitingConnection": "بانتظار واتساب",
    "warmUp.pause": "إيقاف مؤقت",
    "warmUp.resume": "استئناف",
    "warmUp.stop": "إيقاف",
    "warmUp.sent": "الرسائل المرسلة",
    "warmUp.failed": "فشل",
    "warmUp.rounds": "الدورات",
    "warmUp.elapsed": "الوقت المنقضي",
    "warmUp.currentActivity": "النشاط الحالي",
    "warmUp.log": "سجل النشاط",
    "warmUp.logCount": "عدد السجلات: {count}",
    "warmUp.logCapped": "يتم عرض آخر {count} سجل.",
    "warmUp.logEmpty": "لم تُرسل أي رسالة بعد.",
    "warmUp.log.sent": "أُرسلت",
    "warmUp.log.error": "خطأ",
    "warmUp.log.paused": "إيقاف مؤقت",
    "warmUp.log.resumed": "استئناف",
    "warmUp.log.stopped": "إيقاف",
    "warmUp.log.done": "انتهت",
    "warmUp.log.info": "معلومة",
    "warmUp.selectFirst": "اختر حسابًا واحدًا على الأقل.",
    "warmUp.needTwo": "اختر حسابين على الأقل.",
    "warmUp.needMessage": "اكتب سطر رسالة واحدًا على الأقل.",
    "warmUp.rangeInvalid": "أدخل أرقامًا صحيحة بين 0 و600 ثانية.",
    "warmUp.pauseInvalid": "يجب أن تكون قيمة النهاية أكبر من أو تساوي قيمة البداية.",
    "warmUp.notConnectedToast": "افتح واتساب واربط حسابًا أولًا.",
    "warmUp.notConnectedInline": "واتساب غير متصل. افتح واتساب واربط حسابًا أولًا.",
    "warmUp.connectHint": "واتساب غير متصل بعد. افتح المتصفح وامسح رمز QR ثم عد إلى هنا.",
    "warmUp.disconnectedHint": "انقطع الاتصال بواتساب. سيتم إيقاف التهيئة مؤقتًا تلقائيًا.",
    "warmUp.disconnectedPaused": "انقطع الاتصال بواتساب. أعد الاتصال ثم اضغط استئناف.",
    "warmUp.reconnectedHint": "تمت إعادة الاتصال بواتساب. اضغط استئناف للمتابعة.",
    "warmUp.resumeBlocked": "واتساب ما زال غير متصل. تبقى التهيئة متوقفة مؤقتًا."
  });

  const PAGE_ID = "warm-up-page";
  const PREFIX = "warmup";
  const IS_GROUP = false;
  const STEPS = ["accounts", "conversation", "pause"];
  const MAX_SECONDS = 600;
  const LOG_LIMIT = 200;

  const S = {
    ready: false,
    loading: false,
    accounts: [],
    selected: new Set(),
    connected: false,
    connection: "disconnected",
    step: 0,
    message: "",
    messageEdited: false,
    method: 1,
    waitFrom: 5,
    waitTo: 10,
    pauseFrom: 0,
    pauseTo: 0,
    snapshot: null,
    launching: false,
    pollTimer: null,
    pollFailures: 0,
    watchConnection: false,
    watchUntil: 0,
    wasActive: false,
    errors: { accounts: "", message: "", pause: "", connect: "" }
  };

  const STYLE_ID = "warm-up-page-style";

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    const style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = `
      .wu-steps { display:flex; gap:8px; flex-wrap:wrap; margin-bottom:14px; }
      .wu-step { display:flex; align-items:center; gap:8px; padding:8px 12px; border:1px solid var(--line); border-radius:10px; background:var(--surface); color:var(--muted); font-size:12px; font-weight:600; cursor:pointer; }
      .wu-step span { width:20px; height:20px; border-radius:50%; background:var(--surface-soft); display:grid; place-items:center; font-size:10px; }
      .wu-step.active { border-color:var(--brand); color:var(--brand-ink); background:var(--brand-soft); }
      .wu-step.active span { background:var(--brand); color:var(--on-brand); }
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
      .wu-account-main small { color:var(--subtle); font-size:10.5px; font-family:ui-monospace, SFMono-Regular, Consolas, Cairo, monospace; direction:ltr; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }
      .wu-flag { font-size:10.5px; font-weight:600; color:var(--subtle); }
      .wu-flag.ok { color:var(--success); }
      .wu-textarea { width:100%; min-height:220px; padding:10px 11px; border:1px solid var(--line); border-radius:9px; background:var(--surface); color:var(--ink); font-size:12.5px; line-height:1.6; resize:vertical; outline:none; font-family:inherit; }
      .wu-textarea:focus { border-color:var(--brand-line); box-shadow:0 0 0 3px var(--brand-soft); }
      .wu-methods { display:grid; grid-template-columns:1fr 1fr; gap:10px; margin-top:14px; }
      .wu-method { text-align:start; padding:12px; border:1px solid var(--line); border-radius:10px; background:var(--surface); cursor:pointer; }
      .wu-method strong { display:block; font-size:12.5px; }
      .wu-method p { margin:4px 0 0; color:var(--muted); font-size:11.5px; line-height:1.5; }
      .wu-method.active { border-color:var(--brand); background:var(--brand-soft); }
      .wu-nav { margin-top:14px; margin-bottom:0; }
      .wu-error { display:flex; align-items:flex-start; gap:7px; margin-top:10px; padding:8px 10px; border:1px solid #f4c7c3; border-radius:8px; background:var(--danger-soft); color:var(--danger); font-size:11.5px; font-weight:600; line-height:1.45; }
      .wu-error[hidden] { display:none; }
      .wu-error .icon { width:14px; height:14px; flex:0 0 14px; margin-top:1px; }
      .wu-chip { display:inline-flex; align-items:center; gap:5px; padding:5px 9px; border-radius:8px; font-size:11px; font-weight:600; white-space:nowrap; }
      .wu-chip .icon { width:13px; height:13px; }
      .wu-chip.ok { background:var(--success-soft); color:var(--success); }
      .wu-chip.warn { background:var(--surface-soft); color:var(--muted); }
      .wu-run { margin-bottom:16px; }
      .wu-run-head { display:flex; align-items:flex-start; justify-content:space-between; gap:14px; flex-wrap:wrap; }
      .wu-run-head h2 { margin:0; font-size:15px; display:flex; align-items:center; gap:8px; flex-wrap:wrap; }
      .wu-run-head p { margin:3px 0 0; color:var(--muted); font-size:12px; }
      .wu-run-group { display:inline-flex; align-items:center; gap:6px; margin-top:10px; padding:5px 9px; border-radius:8px; background:var(--surface-soft); color:var(--muted); font-size:11px; font-weight:600; }
      .wu-run-group .icon { width:13px; height:13px; }
      .wu-badge.run { background:var(--brand-soft); color:var(--brand-ink); }
      .wu-badge.warn { background:var(--warning-soft); color:var(--warning); }
      .wu-badge.hold { background:var(--surface-soft); color:var(--muted); }
      .wu-badge.done { background:var(--success-soft); color:var(--success); }
      .wu-stats { grid-template-columns:repeat(4,minmax(0,1fr)); margin-top:14px; margin-bottom:14px; }
      .wu-current { display:flex; gap:10px; align-items:flex-start; padding:10px 12px; border:1px solid var(--line); border-radius:9px; background:var(--surface-soft); margin-bottom:14px; }
      .wu-current-dot { width:8px; height:8px; border-radius:50%; background:var(--brand); margin-top:5px; flex:0 0 8px; animation:wu-pulse 1.4s ease-in-out infinite; }
      .wu-current-label { font-size:10px; font-weight:700; text-transform:uppercase; letter-spacing:.04em; color:var(--subtle); margin-bottom:2px; }
      .wu-current strong { font-size:12px; }
      .wu-current p { margin:2px 0 0; color:var(--muted); font-size:11.5px; }
      @keyframes wu-pulse { 0%,100% { opacity:1; } 50% { opacity:.35; } }
      .wu-log-head { display:flex; align-items:center; justify-content:space-between; gap:10px; margin-bottom:8px; flex-wrap:wrap; }
      .wu-log-head strong { font-size:12.5px; }
      .wu-log { max-height:320px; overflow:auto; border:1px solid var(--line); border-radius:10px; background:var(--surface); }
      .wu-log-row { display:flex; gap:9px; align-items:baseline; padding:7px 10px; border-bottom:1px solid var(--line); font-size:11.5px; }
      .wu-log-row:last-child { border-bottom:0; }
      .wu-log-time { color:var(--subtle); flex:0 0 auto; }
      .wu-log-kind { flex:0 0 auto; font-weight:600; color:var(--muted); }
      .wu-log-row.sent .wu-log-kind { color:var(--success); }
      .wu-log-row.error .wu-log-kind { color:var(--danger); }
      .wu-log-row.paused .wu-log-kind { color:var(--warning); }
      .wu-log-row.resumed .wu-log-kind { color:var(--success); }
      .wu-log-text { min-width:0; word-break:break-word; }
      .wu-muted-block { padding:18px; color:var(--muted); font-size:12px; }
    `;
    document.head.appendChild(style);
  }

  function act(name) {
    return PREFIX + "-" + name;
  }

  function mounted() {
    return !!document.getElementById(PAGE_ID);
  }

  function stepFrom(element) {
    const value = Number(element.getAttribute("data-step"));
    return Number.isFinite(value) ? Math.max(0, Math.min(STEPS.length - 1, Math.trunc(value))) : 0;
  }

  function parseRange(id) {
    const element = document.getElementById(id);
    if (!element) return null;
    const raw = String(element.value == null ? "" : element.value).trim();
    if (raw === "") return null;
    const value = Number(raw);
    if (!Number.isFinite(value) || !Number.isInteger(value) || value < 0 || value > MAX_SECONDS) return null;
    return value;
  }

  function lineCount(text) {
    return String(text || "").split("\n").map((line) => line.trim()).filter(Boolean).length;
  }

  function clock(seconds) {
    const total = Math.max(0, Math.trunc(Number(seconds) || 0));
    const hours = Math.floor(total / 3600);
    const minutes = Math.floor((total % 3600) / 60);
    const rest = total % 60;
    if (hours > 0) return hours + ":" + String(minutes).padStart(2, "0") + ":" + String(rest).padStart(2, "0");
    return minutes + ":" + String(rest).padStart(2, "0");
  }

  function selectionNeeded() {
    return IS_GROUP ? 1 : 2;
  }

  function saveStep() {
    if (S.step === 1) {
      const box = document.getElementById(PREFIX + "-message");
      if (box) S.message = box.value;
    } else if (S.step === 2) {
      const waitFrom = parseRange(PREFIX + "-wait-from");
      const waitTo = parseRange(PREFIX + "-wait-to");
      const pauseFrom = parseRange(PREFIX + "-pause-from");
      const pauseTo = parseRange(PREFIX + "-pause-to");
      if (waitFrom !== null) S.waitFrom = waitFrom;
      if (waitTo !== null) S.waitTo = waitTo;
      if (pauseFrom !== null) S.pauseFrom = pauseFrom;
      if (pauseTo !== null) S.pauseTo = pauseTo;
    }
  }

  function validateStep() {
    if (S.step === 0) {
      if (S.selected.size === 0) {
        setError("accounts", t("warmUp.selectFirst"));
        return false;
      }
      if (S.selected.size < selectionNeeded()) {
        setError("accounts", t("warmUp.needTwo"));
        return false;
      }
      setError("accounts", "");
    } else if (S.step === 1) {
      if (!S.message.trim()) {
        setError("message", t("warmUp.needMessage"));
        return false;
      }
      setError("message", "");
    } else if (S.step === 2) {
      const waitFrom = parseRange(PREFIX + "-wait-from");
      const waitTo = parseRange(PREFIX + "-wait-to");
      const pauseFrom = parseRange(PREFIX + "-pause-from");
      const pauseTo = parseRange(PREFIX + "-pause-to");
      if (waitFrom === null || waitTo === null || pauseFrom === null || pauseTo === null) {
        setError("pause", t("warmUp.rangeInvalid"));
        return false;
      }
      if (waitTo < waitFrom || pauseTo < pauseFrom) {
        setError("pause", t("warmUp.pauseInvalid"));
        return false;
      }
      S.waitFrom = waitFrom;
      S.waitTo = waitTo;
      S.pauseFrom = pauseFrom;
      S.pauseTo = pauseTo;
      setError("pause", "");
    }
    return true;
  }

  function setError(key, message) {
    S.errors[key] = message || "";
    const node = document.getElementById(PREFIX + "-error-" + key);
    if (!node) return;
    node.hidden = !S.errors[key];
    const copy = node.querySelector("span");
    if (copy) copy.textContent = S.errors[key];
  }

  function clearErrors() {
    Object.keys(S.errors).forEach((key) => setError(key, ""));
  }

  function validateAll() {
    const current = S.step;
    for (let index = 0; index < STEPS.length; index++) {
      S.step = index;
      if (!validateStep()) {
        ui.render();
        return false;
      }
    }
    S.step = current;
    return true;
  }

  function errorHtml(key) {
    const message = S.errors[key] || "";
    return `<div class="wu-error" id="${PREFIX}-error-${key}"${message ? "" : " hidden"}>${icon("alert")}<span>${esc(message)}</span></div>`;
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
    if (typeof snap.connection === "string") S.connection = snap.connection;
    if (snap.connected === true && S.errors.connect) setError("connect", "");
    if (!S.messageEdited && !S.message && snap.defaultMessage) S.message = snap.defaultMessage;
  }

  // WhatsApp's live state from the app; this page's own check only counts while the app is still unsure.
  function live() {
    return ui.whatsappConnected ? ui.whatsappConnected(S.connected) : S.connected;
  }

  window.addEventListener("yajes:connection", function () { updateHeaderChip(); });

  function connectionChip(connected) {
    return `<span class="wu-chip ${connected ? "ok" : "warn"}" id="${PREFIX}-connection-chip">${icon(connected ? "check" : "plug")}${esc(t(connected ? "warmUp.connected" : "warmUp.notConnected"))}</span>`;
  }

  function updateHeaderChip() {
    const chip = document.getElementById(PREFIX + "-connection-chip");
    if (!chip) return;
    const on = live();
    chip.className = "wu-chip " + (on ? "ok" : "warn");
    chip.innerHTML = `${icon(on ? "check" : "plug")}${esc(t(on ? "warmUp.connected" : "warmUp.notConnected"))}`;
  }

  function pageHeader() {
    return ui.header("warmUp.title", "warmUp.subtitle", `
      <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("warmUp.tools"))}</button>
      <button class="button secondary" data-action="${act("refresh")}">${icon("refresh")}${esc(t("warmUp.refresh"))}</button>
      <button class="button primary" data-action="${act("connect")}">${icon("qr")}${esc(t("warmUp.connect"))}</button>
      ${connectionChip(live())}`);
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
    const steps = STEPS.map((key, index) => `<button class="wu-step ${index === S.step ? "active" : ""} ${index < S.step ? "done" : ""}" data-action="${act("goto")}" data-step="${index}"><span>${index + 1}</span>${esc(t("warmUp.step." + key))}</button>`).join("");
    const last = S.step >= STEPS.length - 1;
    return `<div class="wu-steps">${steps}</div>
      <div class="card pad">${stepBody()}</div>
      <div class="toolbar wu-nav">
        <div class="toolbar-left">${S.step > 0 ? `<button class="button secondary" data-action="${act("back")}">${esc(t("warmUp.back"))}</button>` : ""}</div>
        <div class="toolbar-right">${last
          ? `<button class="button primary" data-action="${act("start")}">${icon("play")}${esc(t("warmUp.start"))}</button>`
          : `<button class="button primary" data-action="${act("next")}">${esc(t("warmUp.next"))}${icon("arrow")}</button>`}</div>
      </div>
      ${last ? errorHtml("connect") : ""}`;
  }

  function stepBody() {
    if (S.step === 0) return accountsStep();
    if (S.step === 1) return conversationStep();
    return pauseStep();
  }

  function accountsStep() {
    // 1.0.28: the shared picker bar (search from 6 numbers, Select all / Clear apply to the rows shown).
    const pk = window.YAJES.pickers;
    if (pk) pk.register("wu-accounts", (values, on) => {
      values.forEach((id) => { if (on) S.selected.add(id); else S.selected.delete(id); });
      setError("accounts", "");
      ui.render();
    });
    const rows = S.accounts.length
      ? S.accounts.map((account) => `<label class="wu-account ${S.selected.has(account.id) ? "selected" : ""}"${pk ? pk.item("wu-accounts", account.name || account.id, account.id) : ""}>
          <input type="checkbox" data-action="${act("toggle-account")}" data-account-id="${esc(account.id)}" ${S.selected.has(account.id) ? "checked" : ""}>
          <span class="wu-account-main"><strong>${esc(account.name || account.id)}</strong></span>
          ${account.isDefault ? `<span class="badge default">${esc(t("warmUp.default"))}</span>` : ""}
          ${account.status && window.YAJES.accounts ? window.YAJES.accounts.statusHtml(window.YAJES.accounts.find(account.id) || account) : `<span class="wu-flag ${account.open ? "ok" : ""}">${esc(t(account.open ? "warmUp.open" : "warmUp.closed"))}</span>`}
        </label>`).join("")
      : !S.ready ? ui.skeleton(3, { card: false })
      : `<div class="empty-inline">${esc(t("warmUp.noAccounts"))}</div><button type="button" class="button secondary small" data-route="accounts">${icon("plus")}${esc(t("launch.addAccount"))}</button>`;
    return `<div class="wu-step-head"><span class="wu-step-num">1</span><div><h2>${esc(t("warmUp.accountsTitle"))}</h2><p>${esc(t("warmUp.accountsBody"))}</p></div></div>
      ${pk ? pk.toolbar("wu-accounts", { total: S.accounts.length, selected: S.selected.size }) : `<div class="toolbar wu-inline-toolbar">
        <div class="toolbar-left">
          <button class="button ghost small" data-action="${act("select-all")}">${esc(t("warmUp.selectAll"))}</button>
          <button class="button ghost small" data-action="${act("select-none")}">${esc(t("warmUp.selectNone"))}</button>
        </div>
        <div class="toolbar-right text-xs subtle">${esc(t("warmUp.selected", { count: ui.num(S.selected.size) }))}</div>
      </div>`}
      <div class="wu-account-list">${rows}</div>
      ${errorHtml("accounts")}
      ${live() ? "" : (ui.whatsappNotice ? ui.whatsappNotice("warmUp.connectHint").replace('class="notice warning', 'class="notice warning mt-12') : `<div class="notice warning mt-12">${icon("wifi")}<span>${esc(t("warmUp.connectHint"))}</span></div>`)}
      <div class="notice mt-12">${icon("info")}<span>${esc(t("warmUp.openHint"))}</span></div>`;
  }

  function conversationStep() {
    return `<div class="wu-step-head"><span class="wu-step-num">2</span><div><h2>${esc(t("warmUp.conversationTitle"))}</h2><p>${esc(t("warmUp.conversationBody"))}</p></div></div>
      <div class="field">
        <label for="${PREFIX}-message">${esc(t("warmUp.messageLabel"))}</label>
        <textarea id="${PREFIX}-message" class="wu-textarea" spellcheck="false" placeholder="${esc(t("warmUp.messagePlaceholder"))}">${esc(S.message)}</textarea>
      </div>
      ${errorHtml("message")}
      <div class="toolbar wu-inline-toolbar">
        <div class="toolbar-left">
          <button class="button ghost small" data-action="${act("load-dataset")}">${icon("spark")}${esc(t("warmUp.loadDataset"))}</button>
          <button class="button ghost small" data-action="${act("clear-message")}">${icon("trash")}${esc(t("warmUp.clear"))}</button>
        </div>
        <div class="toolbar-right text-xs subtle">${esc(t("warmUp.lineCount", { count: ui.num(lineCount(S.message)) }))}</div>
      </div>
      ${IS_GROUP ? "" : methodsHtml()}`;
  }

  function methodsHtml() {
    return `<div class="wu-step-head" style="margin-top:18px"><div><h2>${esc(t("warmUp.method"))}</h2></div></div>
      <div class="wu-methods">
        <button class="wu-method ${S.method === 1 ? "active" : ""}" data-action="${act("method")}" data-method="1"><strong>${esc(t("warmUp.methodOne"))}</strong><p>${esc(t("warmUp.methodOneBody"))}</p></button>
        <button class="wu-method ${S.method === 2 ? "active" : ""}" data-action="${act("method")}" data-method="2"><strong>${esc(t("warmUp.methodTwo"))}</strong><p>${esc(t("warmUp.methodTwoBody"))}</p></button>
      </div>`;
  }

  function pauseStep() {
    const field = (id, key, value, pace) => `<div class="field"><label for="${id}">${esc(t(key))}</label><input id="${id}" type="number" min="0" max="${MAX_SECONDS}" step="1" inputmode="numeric" value="${esc(value)}" data-pace="${pace}"></div>`;
    return `<div class="wu-step-head"><span class="wu-step-num">3</span><div><h2>${esc(t("warmUp.pauseTitle"))}</h2><p>${esc(t("warmUp.pauseBody"))}</p></div></div>
      <div class="field-grid" data-pace-normal='{"waitFrom":5,"waitTo":10,"pauseFrom":0,"pauseTo":0}' data-pace-gap="${esc(t("warmUp.paceGap"))}">
        ${field(PREFIX + "-wait-from", "warmUp.waitFrom", S.waitFrom, "waitFrom")}
        ${field(PREFIX + "-wait-to", "warmUp.waitTo", S.waitTo, "waitTo")}
        ${field(PREFIX + "-pause-from", "warmUp.pauseFrom", S.pauseFrom, "pauseFrom")}
        ${field(PREFIX + "-pause-to", "warmUp.pauseTo", S.pauseTo, "pauseTo")}
        <div class="notice" style="grid-column:1/-1">${icon("info")}<span>${esc(t("warmUp.pauseHint"))}</span></div>
      </div>
      ${errorHtml("pause")}`;
  }

  function statusInfo(snap) {
    const active = !!(snap.running || snap.starting || S.launching);
    const paused = !!snap.paused;
    const connectionPaused = !!snap.connectionPaused;
    const connected = snap.connected !== false;
    if (S.launching || snap.starting) return { key: "warmUp.startingBadge", tone: "run", active, paused, connectionPaused, connected };
    if (paused && connectionPaused && !connected) return { key: "warmUp.waitingConnection", tone: "warn", active, paused, connectionPaused, connected };
    if (paused) return { key: "warmUp.paused", tone: "hold", active, paused, connectionPaused, connected };
    if (active) return { key: "warmUp.running", tone: "run", active, paused, connectionPaused, connected };
    return { key: "warmUp.stopped", tone: "done", active, paused, connectionPaused, connected };
  }

  function connectionNotice(info) {
    if (!info.active) {
      if (info.connectionPaused && info.connected) return `<div class="notice mt-12">${icon("check")}<span>${esc(t("warmUp.reconnectedHint"))}</span></div>`;
      return "";
    }
    if (!info.connected) {
      return `<div class="notice warning mt-12">${icon("wifi")}<span>${esc(t(info.paused ? "warmUp.disconnectedPaused" : "warmUp.disconnectedHint"))}</span></div>`;
    }
    if (info.paused && info.connectionPaused) {
      return `<div class="notice mt-12">${icon("check")}<span>${esc(t("warmUp.reconnectedHint"))}</span></div>`;
    }
    return "";
  }

  function runInner() {
    const snap = S.snapshot || {};
    const info = statusInfo(snap);
    const group = snap.group && snap.group.name ? `<div class="wu-run-group">${icon("contacts")}${esc(snap.group.name)}</div>` : "";
    const stat = (key, value, iconName, raw) => `<div class="stat"><div class="stat-top"><span>${esc(t(key))}</span><span class="stat-icon">${icon(iconName)}</span></div><div class="stat-value">${raw ? esc(value) : ui.num(value)}</div></div>`;
    return `<div class="wu-run-head">
        <div><h2>${esc(t("warmUp.runTitle"))}<span class="badge wu-badge ${info.tone}">${esc(t(info.key))}</span></h2><p>${esc(t("warmUp.runBody"))}</p></div>
        <div class="toolbar-right">
          <button class="button secondary" data-action="${act("pause")}" ${info.active ? "" : "disabled"}>${icon(info.paused ? "play" : "pause")}${esc(t(info.paused ? "warmUp.resume" : "warmUp.pause"))}</button>
          <button class="button danger" data-action="${act("stop")}" ${info.active ? "" : "disabled"}>${icon("x")}${esc(t("warmUp.stop"))}</button>
        </div>
      </div>
      ${group}
      ${connectionNotice(info)}
      <div class="stat-grid wu-stats">
        ${stat("warmUp.sent", snap.sent, "message")}
        ${stat("warmUp.failed", snap.failed, "alert")}
        ${stat("warmUp.rounds", snap.rounds, "refresh")}
        ${stat("warmUp.elapsed", clock(snap.elapsedSeconds), "clock", true)}
      </div>
      ${currentHtml(snap)}
      ${logHtml(snap)}`;
  }

  function currentHtml(snap) {
    const current = snap.current || {};
    if (!current.from && !current.message) return "";
    return `<div class="wu-current"><span class="wu-current-dot"></span><div><div class="wu-current-label">${esc(t("warmUp.currentActivity"))}</div><strong>${esc(current.from || "?")} → ${esc(current.to || "?")}</strong><p>${esc(current.message || "")}</p></div></div>`;
  }

  const KIND_KEYS = { sent: "warmUp.log.sent", error: "warmUp.log.error", paused: "warmUp.log.paused", resumed: "warmUp.log.resumed", stopped: "warmUp.log.stopped", done: "warmUp.log.done", info: "warmUp.log.info" };

  function logHtml(snap) {
    const entries = Array.isArray(snap.log) ? snap.log.slice().reverse() : [];
    const rows = entries.length
      ? entries.map((entry) => `<div class="wu-log-row ${esc(entry.kind || "")}">
          <span class="wu-log-time mono">${esc(entry.time || "")}</span>
          <span class="wu-log-kind">${esc(t(KIND_KEYS[entry.kind] || "warmUp.log.info"))}</span>
          <span class="wu-log-text">${esc(logText(entry))}</span>
        </div>`).join("")
      : `<div class="empty-inline" style="padding:14px">${esc(t("warmUp.logEmpty"))}</div>`;
    const capped = entries.length >= LOG_LIMIT ? `<span class="text-xs subtle">${esc(t("warmUp.logCapped", { count: ui.num(LOG_LIMIT) }))}</span>` : "";
    return `<div class="wu-log-head"><strong>${esc(t("warmUp.log"))}</strong><span class="text-xs subtle">${esc(t("warmUp.logCount", { count: ui.num(entries.length) }))}${capped ? " · " + capped : ""}</span></div>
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
    S.pollFailures = 0;
    S.pollTimer = setInterval(poll, 1500);
  }

  function stopPolling() {
    if (S.pollTimer) {
      clearInterval(S.pollTimer);
      S.pollTimer = null;
    }
  }

  function poll() {
    if (!mounted()) {
      stopPolling();
      return;
    }
    bridge.send("warm-up.state", { isGroup: IS_GROUP }, 15000).then((snap) => {
      S.pollFailures = 0;
      applySnapshot(snap);
      updateHeaderChip();
      const active = !!(snap.running || snap.starting || S.launching);
      if (active) {
        S.wasActive = true;
        updateRunCard();
        return;
      }
      if (S.watchConnection && Date.now() < S.watchUntil) {
        if (snap.connected) {
          S.watchConnection = false;
          refresh();
        }
        return;
      }
      S.watchConnection = false;
      stopPolling();
      if (S.wasActive) {
        S.wasActive = false;
        if (mounted()) ui.render();
      } else {
        updateRunCard();
      }
    }).catch(() => {
      S.pollFailures += 1;
      if (S.pollFailures >= 5) stopPolling();
    });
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
      if (!S.connected) watchForConnection(15000);
      if (mounted()) ui.render();
    }).catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error")).finally(() => {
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
      if (!S.connected) watchForConnection(15000);
      if (mounted()) ui.render();
    }).catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function connect() {
    watchForConnection(10 * 60 * 1000);
    bridge.send("open-whatsapp", {}).catch((error) => {
      S.watchConnection = false;
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
    startPolling();
  }

  function watchForConnection(ms) {
    S.watchConnection = true;
    S.watchUntil = Date.now() + ms;
    startPolling();
  }

  function start() {
    saveStep();
    if (!validateAll()) return;
    if (!live()) {
      setError("connect", t("warmUp.notConnectedInline"));
      ui.toast(t("warmUp.notConnectedToast"), "warning");
      return;
    }
    setError("connect", "");
    const ids = Array.from(S.selected);
    S.launching = true;
    S.wasActive = true;
    if (mounted()) ui.render();
    startPolling();
    bridge.send("warm-up.start", {
      isGroup: IS_GROUP,
      accountId: ids.join(","),
      accountIds: ids,
      message: S.message,
      method: S.method,
      pauseFrom: S.pauseFrom,
      pauseTo: S.pauseTo,
      waitFrom: S.waitFrom,
      waitTo: S.waitTo
    }, 600000).then((snap) => {
      S.launching = false;
      applySnapshot(snap);
      if (mounted()) ui.render();
    }).catch((error) => {
      S.launching = false;
      S.wasActive = false;
      stopPolling();
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
      if (mounted()) ui.render();
    });
  }

  function pause() {
    const wasPaused = !!(S.snapshot && S.snapshot.paused);
    bridge.send("warm-up.pause", {}, 15000).then((snap) => {
      applySnapshot(snap);
      updateHeaderChip();
      updateRunCard();
      if (wasPaused && snap.paused) ui.toast(t("warmUp.resumeBlocked"), "warning");
    }).catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function stop() {
    bridge.send("warm-up.stop", {}, 15000).then((snap) => {
      applySnapshot(snap);
      stopPolling();
      S.wasActive = false;
      if (mounted()) ui.render();
    }).catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function bind() {
    const box = document.getElementById(PREFIX + "-message");
    if (box) {
      box.addEventListener("input", () => {
        S.message = box.value;
        S.messageEdited = true;
        setError("message", "");
      });
    }
    ["wait-from", "wait-to", "pause-from", "pause-to"].forEach((name) => {
      const input = document.getElementById(PREFIX + "-" + name);
      if (input) input.addEventListener("input", () => setError("pause", ""));
    });
    if (!S.ready) {
      load();
      return;
    }
    const snap = S.snapshot;
    if ((snap && (snap.running || snap.starting)) || S.launching || S.watchConnection) {
      startPolling();
    }
  }

  const actions = {};
  actions[act("goto")] = function (element) {
    saveStep();
    clearErrors();
    S.step = stepFrom(element);
    ui.render();
  };
  actions[act("next")] = function () {
    saveStep();
    if (!validateStep()) return;
    clearErrors();
    S.step = Math.min(STEPS.length - 1, S.step + 1);
    ui.render();
  };
  actions[act("back")] = function () {
    saveStep();
    clearErrors();
    S.step = Math.max(0, S.step - 1);
    ui.render();
  };
  actions[act("toggle-account")] = function (element) {
    const id = element.getAttribute("data-account-id");
    if (!id) return;
    if (S.selected.has(id)) S.selected.delete(id);
    else S.selected.add(id);
    setError("accounts", "");
    ui.render();
  };
  actions[act("select-all")] = function () {
    S.accounts.forEach((account) => S.selected.add(account.id));
    setError("accounts", "");
    ui.render();
  };
  actions[act("select-none")] = function () {
    S.selected.clear();
    setError("accounts", "");
    ui.render();
  };
  actions[act("refresh")] = refresh;
  actions[act("connect")] = connect;
  actions[act("method")] = function (element) {
    saveStep();
    S.method = Number(element.getAttribute("data-method")) === 2 ? 2 : 1;
    ui.render();
  };
  actions[act("load-dataset")] = function () {
    const snap = S.snapshot || {};
    if (snap.defaultMessage) {
      S.message = snap.defaultMessage;
      S.messageEdited = false;
      setError("message", "");
      ui.render();
    }
  };
  actions[act("clear-message")] = function () {
    S.message = "";
    S.messageEdited = true;
    setError("message", "");
    ui.render();
  };
  actions[act("start")] = start;
  actions[act("pause")] = pause;
  actions[act("stop")] = stop;

  injectStyle();

  Y.registerToolPage("warm-up", {
    titleKey: "warmUp.title",
    render: render,
    bind: bind,
    actions: actions
  });
})();
