(function () {
  "use strict";

  window.YAJES = window.YAJES || {};

  var i18n = window.YAJES.i18n;
  var ui = window.YAJES.ui;
  var t = ui.t;
  var esc = ui.esc;
  var icon = ui.icon;
  var header = ui.header;
  var emptyState = ui.emptyState;
  var toast = ui.toast;
  var num = ui.num;
  var bridge = ui.bridge;

  i18n.add("en", {
    "createGroups.title": "Create Groups in Bulk",
    "createGroups.subtitle": "Build group names from a pattern and create them one by one in WhatsApp with safe pauses.",
    "createGroups.back": "All tools",
    "createGroups.connect": "Connect WhatsApp",
    "createGroups.connecting": "Connecting…",
    "createGroups.connectedToast": "WhatsApp is ready",
    "createGroups.start": "Create groups",
    "createGroups.stop": "Stop",
    "createGroups.namesTitle": "Group names",
    "createGroups.namesBody": "The name is the text before, the number, then the text after.",
    "createGroups.before": "Text before the number",
    "createGroups.beforeHint": "Example: Team",
    "createGroups.step": "Number step",
    "createGroups.stepHint": "1 gives 1, 2, 3…",
    "createGroups.after": "Text after the number (optional)",
    "createGroups.numbers": "Number to add to each group",
    "createGroups.count": "How many groups to create",
    "createGroups.moreNaming": "More naming options",
    "createGroups.preview": "First names: {names}",
    "createGroups.previewEmpty": "Type a name pattern to preview the first names.",
    "createGroups.waitsTitle": "Pace",
    "createGroups.paceGap": "between groups",
    "createGroups.paceUnit": "groups",
    "createGroups.waitsBody": "Random waits keep the account safe while groups are created.",
    "createGroups.pauseEvery": "Pause after every N groups",
    "createGroups.pauseFrom": "Pause from (seconds)",
    "createGroups.pauseTo": "Pause to (seconds)",
    "createGroups.waitFrom": "Wait between groups from (seconds)",
    "createGroups.waitTo": "Wait between groups to (seconds)",
    "createGroups.runTitle": "Run",
    "createGroups.runBody": "Connect first, then start. You can stop at any time.",
    "createGroups.progress": "{done} of {total} groups",
    "createGroups.stoppingHint": "Finishing the current group…",
    "createGroups.status.idle": "Ready",
    "createGroups.status.running": "Creating",
    "createGroups.status.stopping": "Stopping",
    "createGroups.status.finished": "Finished",
    "createGroups.status.stopped": "Stopped",
    "createGroups.status.failed": "Failed",
    "createGroups.logTitle": "Log",
    "createGroups.logSubtitle": "One row per group with its result.",
    "createGroups.colName": "Group name",
    "createGroups.colStatus": "Status",
    "createGroups.colTime": "Time",
    "createGroups.logEmpty": "No groups yet",
    "createGroups.logEmptyBody": "Start a run and each group will appear here with its status.",
    "createGroups.clear": "Clear log",
    "createGroups.statusSuccess": "Created",
    "createGroups.statusFailed": "Failed",
    "createGroups.notConnected": "WhatsApp is not connected",
    "createGroups.notConnectedBody": "Open WhatsApp from the connection card, finish signing in, then press Connect WhatsApp.",
    "createGroups.openWhatsApp": "Open WhatsApp",
    "createGroups.connected": "WhatsApp is connected",
    "createGroups.qrBody": "Scan the QR code in the WhatsApp window, then press Connect WhatsApp.",
    "createGroups.validationBefore": "Enter the text before the number.",
    "createGroups.validationStep": "Number step must be between 1 and 1000000.",
    "createGroups.validationNumbers": "Enter the number to add to each group.",
    "createGroups.validationCount": "How many groups must be between 1 and 10000.",
    "createGroups.validationPauseEvery": "Pause after every N groups must be between 1 and 86400.",
    "createGroups.validationPause": "Pause seconds must be whole numbers between 0 and 86400.",
    "createGroups.validationWait": "Wait seconds must be whole numbers between 0 and 86400.",
    "createGroups.validationOrder": "The end value must be greater than or equal to the start value.",
    "createGroups.validationNameControl": "The group name cannot contain line breaks.",
    "createGroups.validationNameLength": "Group names must be 100 characters or fewer.",
    "createGroups.previewCount": "Count must be between 1 and 10000.",
    "createGroups.status.paused": "Paused",
    "createGroups.retried": "Retried",
    "createGroups.startedToast": "Creating {count} groups…",
    "createGroups.finishedToast": "Run finished: {success} created, {failed} failed.",
    "createGroups.stoppedToast": "Run stopped",
    "createGroups.clearedToast": "Log cleared"
  });

  i18n.add("ar", {
    "createGroups.title": "إنشاء مجموعات متعددة",
    "createGroups.subtitle": "أنشئ أسماء المجموعات من نمط جاهز ثم أنشئها واحدة تلو الأخرى في واتساب مع فترات توقف آمنة.",
    "createGroups.back": "كل الأدوات",
    "createGroups.connect": "ربط واتساب",
    "createGroups.connecting": "جارٍ الربط…",
    "createGroups.connectedToast": "واتساب جاهز",
    "createGroups.start": "إنشاء المجموعات",
    "createGroups.stop": "إيقاف",
    "createGroups.namesTitle": "أسماء المجموعات",
    "createGroups.namesBody": "الاسم هو النص قبل الرقم ثم الرقم ثم النص بعده.",
    "createGroups.before": "النص قبل الرقم",
    "createGroups.beforeHint": "مثال: فريق",
    "createGroups.step": "خطوة الرقم",
    "createGroups.stepHint": "1 يعطي 1، 2، 3…",
    "createGroups.after": "النص بعد الرقم (اختياري)",
    "createGroups.numbers": "الرقم المراد إضافته لكل مجموعة",
    "createGroups.count": "كم مجموعة تريد إنشاءها",
    "createGroups.moreNaming": "خيارات تسمية إضافية",
    "createGroups.preview": "أول الأسماء: {names}",
    "createGroups.previewEmpty": "اكتب نمط الاسم لمعاينة أول الأسماء.",
    "createGroups.waitsTitle": "الوتيرة",
    "createGroups.paceGap": "بين كل مجموعة وأخرى",
    "createGroups.paceUnit": "المجموعات",
    "createGroups.waitsBody": "فترات الانتظار العشوائية تحافظ على أمان الحساب أثناء إنشاء المجموعات.",
    "createGroups.pauseEvery": "عدد المجموعات قبل كل توقف",
    "createGroups.pauseFrom": "التوقف من (ثانية)",
    "createGroups.pauseTo": "التوقف إلى (ثانية)",
    "createGroups.waitFrom": "الانتظار بين المجموعات من (ثانية)",
    "createGroups.waitTo": "الانتظار بين المجموعات إلى (ثانية)",
    "createGroups.runTitle": "التشغيل",
    "createGroups.runBody": "اربط واتساب أولًا ثم ابدأ. يمكنك الإيقاف في أي وقت.",
    "createGroups.progress": "{done} من {total} مجموعة",
    "createGroups.stoppingHint": "جارٍ إكمال المجموعة الحالية…",
    "createGroups.status.idle": "جاهز",
    "createGroups.status.running": "جارٍ الإنشاء",
    "createGroups.status.stopping": "جارٍ الإيقاف",
    "createGroups.status.finished": "اكتمل",
    "createGroups.status.stopped": "متوقف",
    "createGroups.status.failed": "فشل",
    "createGroups.logTitle": "السجل",
    "createGroups.logSubtitle": "صف لكل مجموعة مع نتيجتها.",
    "createGroups.colName": "اسم المجموعة",
    "createGroups.colStatus": "الحالة",
    "createGroups.colTime": "الوقت",
    "createGroups.logEmpty": "لا توجد مجموعات بعد",
    "createGroups.logEmptyBody": "ابدأ التشغيل وستظهر كل مجموعة هنا مع حالتها.",
    "createGroups.clear": "مسح السجل",
    "createGroups.statusSuccess": "تم الإنشاء",
    "createGroups.statusFailed": "فشل",
    "createGroups.notConnected": "واتساب غير متصل",
    "createGroups.notConnectedBody": "افتح واتساب من بطاقة الاتصال وأكمل تسجيل الدخول ثم اضغط ربط واتساب.",
    "createGroups.openWhatsApp": "فتح واتساب",
    "createGroups.connected": "واتساب متصل",
    "createGroups.qrBody": "امسح رمز QR في نافذة واتساب ثم اضغط ربط واتساب.",
    "createGroups.validationBefore": "أدخل النص قبل الرقم.",
    "createGroups.validationStep": "خطوة الرقم يجب أن تكون بين 1 و1000000.",
    "createGroups.validationNumbers": "أدخل الرقم المراد إضافته لكل مجموعة.",
    "createGroups.validationCount": "عدد المجموعات يجب أن يكون بين 1 و10000.",
    "createGroups.validationPauseEvery": "التوقف بعد كل عدد من المجموعات يجب أن يكون بين 1 و86400.",
    "createGroups.validationPause": "ثواني التوقف يجب أن تكون أرقامًا صحيحة بين 0 و86400.",
    "createGroups.validationWait": "ثواني الانتظار يجب أن تكون أرقامًا صحيحة بين 0 و86400.",
    "createGroups.validationOrder": "يجب أن تكون القيمة النهائية أكبر من أو تساوي قيمة البداية.",
    "createGroups.validationNameControl": "لا يمكن أن يحتوي اسم المجموعة على أسطر جديدة.",
    "createGroups.validationNameLength": "يجب أن تكون أسماء المجموعات 100 حرف أو أقل.",
    "createGroups.previewCount": "العدد يجب أن يكون بين 1 و10000.",
    "createGroups.status.paused": "متوقف مؤقتًا",
    "createGroups.retried": "أُعيدت المحاولة",
    "createGroups.startedToast": "جارٍ إنشاء {count} مجموعة…",
    "createGroups.finishedToast": "انتهى التشغيل: تم إنشاء {success} وفشل {failed}.",
    "createGroups.stoppedToast": "تم إيقاف التشغيل",
    "createGroups.clearedToast": "تم مسح السجل"
  });

  var CSS = [
    ".cg-grid { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); gap: 16px; margin-bottom: 16px; }",
    ".cg-actions { display: inline-flex; gap: 8px; flex-wrap: wrap; }",
    ".cg-step-head { display: flex; align-items: flex-start; gap: 12px; margin-bottom: 14px; }",
    ".cg-step { width: 26px; height: 26px; flex: 0 0 26px; border-radius: 8px; background: var(--brand-soft); color: var(--brand-ink); display: inline-flex; align-items: center; justify-content: center; font-size: 12px; font-weight: 700; }",
    ".cg-step-head h2 { margin: 0; font-size: 14px; font-weight: 650; letter-spacing: -0.01em; }",
    ".cg-step-head p { margin: 2px 0 0; color: var(--muted); font-size: 12px; }",
    ".cg-preview { margin-top: 12px; padding: 9px 11px; border: 1px dashed var(--line-strong); border-radius: 9px; color: var(--muted); font-size: 11.5px; word-break: break-word; }",
    ".cg-preview-warn { display: block; margin-top: 4px; color: var(--warning); }",
    ".cg-attempt { margin-inline-start: 6px; padding: 1px 6px; border-radius: 99px; background: var(--warning-soft); color: var(--warning); font-size: 9.5px; font-weight: 600; }",
    ".cg-run-head { display: flex; align-items: flex-start; justify-content: space-between; gap: 12px; }",
    ".cg-status { display: inline-flex; align-items: center; gap: 5px; padding: 3px 9px; border-radius: 99px; font-size: 10.5px; font-weight: 600; background: var(--surface-strong); color: var(--muted); white-space: nowrap; }",
    ".cg-status-running { background: var(--brand-soft); color: var(--brand-ink); }",
    ".cg-status-paused { background: var(--warning-soft); color: var(--warning); }",
    ".cg-status-stopping { background: var(--warning-soft); color: var(--warning); }",
    ".cg-status-finished { background: var(--success-soft); color: var(--success); }",
    ".cg-status-failed { background: var(--danger-soft); color: var(--danger); }",
    ".cg-progress { height: 8px; border-radius: 99px; background: var(--surface-strong); overflow: hidden; margin: 0 0 10px; }",
    ".cg-progress > div { height: 100%; background: var(--brand); border-radius: 99px; transition: width 0.25s ease; }",
    ".cg-run-stats { display: flex; align-items: center; gap: 14px; flex-wrap: wrap; font-size: 12px; color: var(--muted); }",
    ".cg-run-stats strong { color: var(--ink); }",
    ".cg-ok, .cg-fail, .cg-entry { display: inline-flex; align-items: center; gap: 4px; }",
    ".cg-ok { color: var(--success); }",
    ".cg-fail { color: var(--danger); }",
    ".cg-entry.ok { color: var(--success); }",
    ".cg-entry.fail { color: var(--danger); }",
    ".cg-entry .icon { width: 13px; height: 13px; }",
    ".cg-log { max-height: 380px; overflow: auto; }",
    ".cg-log table { width: 100%; border-collapse: collapse; font-size: 12px; }",
    ".cg-log th { position: sticky; top: 0; background: var(--surface); text-align: start; font-size: 10.5px; text-transform: uppercase; letter-spacing: 0.04em; color: var(--subtle); padding: 10px 12px; border-bottom: 1px solid var(--line); z-index: 1; }",
    ".cg-log td { padding: 8px 12px; border-bottom: 1px solid var(--line); vertical-align: top; }",
    ".cg-log tr:last-child td { border-bottom: 0; }",
    ".cg-detail { margin-top: 2px; max-width: 420px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: var(--subtle); font-size: 10.5px; }",
    ".cg-section-title { margin: 0; font-size: 13px; font-weight: 650; }",
    ".cg-notice-action { margin-inline-start: auto; align-self: center; flex: 0 0 auto; }",
    "@media (max-width: 900px) { .cg-grid { grid-template-columns: 1fr; } }"
  ].join("\n");

  if (!document.getElementById("create-groups-style")) {
    var style = document.createElement("style");
    style.id = "create-groups-style";
    style.textContent = CSS;
    document.head.appendChild(style);
  }

  var cg = {
    form: {
      before: "",
      step: "1",
      after: "",
      numbersPerGroup: "",
      count: "10",
      pauseEvery: "10",
      pauseFrom: "10",
      pauseTo: "20",
      waitFrom: "1",
      waitTo: "10"
    },
    snapshot: null,
    busy: false,
    connecting: false,
    fetching: false,
    poll: null
  };

  var FIELD_KEYS = {
    "cg-before": "before",
    "cg-step": "step",
    "cg-after": "after",
    "cg-numbers": "numbersPerGroup",
    "cg-count": "count",
    "cg-pause-every": "pauseEvery",
    "cg-pause-from": "pauseFrom",
    "cg-pause-to": "pauseTo",
    "cg-wait-from": "waitFrom",
    "cg-wait-to": "waitTo"
  };

  var CG_STORE_KEY = "yajes.createGroups.v1";

  function cgNormalizeDigits(value) {
    return String(value == null ? "" : value)
      .replace(/[\u0660-\u0669]/g, function (digit) { return String(digit.charCodeAt(0) - 0x0660); })
      .replace(/[\u06F0-\u06F9]/g, function (digit) { return String(digit.charCodeAt(0) - 0x06F0); })
      .replace(/\u066B/g, ".")
      .replace(/[\u200E\u200F\u061C]/g, "")
      .replace(/[\u202A-\u202E]/g, "");
  }

  function cgNormalizeNumbersList(value) {
    return cgNormalizeDigits(value).replace(/\u066C/g, "").trim();
  }

  function cgNumber(value) {
    var text = cgNormalizeDigits(value).trim()
      .replace(/(\d)[,\u066C](?=\d{3}\b)/g, "$1");
    if (!text || !/^-?\d+$/.test(text)) return null;
    var number = parseInt(text, 10);
    return isFinite(number) ? number : null;
  }

  function cgSaveState() {
    try {
      var snap = cg.snapshot ? {
        status: cg.snapshot.status,
        running: false,
        paused: false,
        stopping: false,
        connection: cg.snapshot.connection,
        total: cg.snapshot.total,
        done: cg.snapshot.done,
        success: cg.snapshot.success,
        failed: cg.snapshot.failed,
        error: cg.snapshot.error,
        pauseReason: cg.snapshot.pauseReason,
        log: (cg.snapshot.log || []).slice(-200)
      } : null;
      sessionStorage.setItem(CG_STORE_KEY, JSON.stringify({ form: cg.form, snapshot: snap }));
    } catch (error) {
    }
  }

  function cgRestoreState() {
    try {
      var raw = sessionStorage.getItem(CG_STORE_KEY);
      if (!raw) return;
      var saved = JSON.parse(raw);
      if (saved && saved.form) {
        Object.keys(cg.form).forEach(function (key) {
          if (saved.form[key] != null) cg.form[key] = String(saved.form[key]);
        });
      }
      if (saved && saved.snapshot) cg.snapshot = saved.snapshot;
    } catch (error) {
    }
  }

  cgRestoreState();

  function cgIsConnected() {
    var snap = cg.snapshot || {};
    if (snap.connection) return snap.connection === "connected";
    var app = ui.state();
    return !!(app && app.connection === "connected");
  }

  function cgStatusLabel(status) {
    var key = "createGroups.status." + (status || "idle");
    var text = t(key);
    return text === key ? status : text;
  }

  function cgActionButtons() {
    var running = !!(cg.snapshot && cg.snapshot.running);
    var connect = '<button class="button secondary" data-action="create-groups-connect" ' + (cg.connecting ? "disabled" : "") + ">" + icon("qr") + esc(t(cg.connecting ? "createGroups.connecting" : "createGroups.connect")) + "</button>";
    var run = running
      ? '<button class="button danger" data-action="create-groups-stop">' + icon("pause") + esc(t("createGroups.stop")) + "</button>"
      : '<button class="button primary" data-action="create-groups-start" ' + (cg.busy || cg.connecting ? "disabled" : "") + ">" + icon("play") + esc(t("createGroups.start")) + "</button>";
    return connect + run;
  }

  function cgConnectionNotice() {
    if (cgIsConnected()) {
      return '<div class="notice success mb-16">' + icon("check") + "<span>" + esc(t("createGroups.connected")) + "</span></div>";
    }
    var snap = cg.snapshot || {};
    var body = snap.connection === "qr" ? t("createGroups.qrBody") : t("createGroups.notConnectedBody");
    return '<div class="notice warning mb-16">' + icon("plug") +
      "<span>" + esc(t("createGroups.notConnected")) + " — " + esc(body) + "</span>" +
      '<button class="button secondary small cg-notice-action" data-action="create-groups-open">' + icon("external") + esc(t("createGroups.openWhatsApp")) + "</button>" +
      "</div>";
  }

  function cgPreview() {
    var before = cg.form.before || "";
    var after = cg.form.after || "";
    var step = cgNumber(cg.form.step);
    var count = cgNumber(cg.form.count);
    if (!before.trim()) return esc(t("createGroups.previewEmpty"));
    var warnings = [];
    if (step === null || step < 1 || step > 1000000) {
      step = 1;
      warnings.push(t("createGroups.validationStep"));
    }
    var countOk = count !== null && count >= 1 && count <= 10000;
    if (!countOk) warnings.push(t("createGroups.previewCount"));
    var limit = countOk ? Math.min(3, count) : 3;
    var names = [];
    for (var i = 1; i <= limit; i++) names.push(before + step * i + after);
    var lastNumber = step * (countOk ? count : limit);
    if ((before + lastNumber + after).length > 100) warnings.push(t("createGroups.validationNameLength"));
    if (/[\u0000-\u001F\u007F]/.test(before + after)) warnings.push(t("createGroups.validationNameControl"));
    var html = esc(t("createGroups.preview", { names: names.join(", ") }));
    if (warnings.length) {
      html += '<span class="cg-preview-warn">' + warnings.map(esc).join("<br>") + "</span>";
    }
    return html;
  }

  function cgField(id, label, value, type, extra) {
    return '<label class="field"><span>' + esc(label) + '</span><input id="' + id + '" type="' + (type || "text") + '" value="' + esc(value) + '" autocomplete="off" ' + (extra || "") + "></label>";
  }

  function cgNumField(id, label, value, extra) {
    return cgField(id, label, value, "text", 'inputmode="numeric" dir="ltr" ' + (extra || ""));
  }

  function cgNamesCard() {
    return '<div class="card pad">' +
      '<div class="cg-step-head"><span class="cg-step">1</span><div><h2>' + esc(t("createGroups.namesTitle")) + "</h2><p>" + esc(t("createGroups.namesBody")) + "</p></div></div>" +
      '<div class="field-grid">' +
      cgField("cg-before", t("createGroups.before"), cg.form.before, "text", 'placeholder="' + esc(t("createGroups.beforeHint")) + '"') +
      cgNumField("cg-count", t("createGroups.count"), cg.form.count) +
      cgField("cg-numbers", t("createGroups.numbers"), cg.form.numbersPerGroup, "text", 'dir="ltr"') +
      "</div>" +
      // Step and trailing text are rarely changed, so they wait behind More naming options (open when already set).
      '<details class="advanced-box"' + (String(cg.form.step || "1") !== "1" || String(cg.form.after || "").trim() ? " open" : "") + "><summary>" + esc(t("createGroups.moreNaming")) + "</summary>" +
      '<div class="field-grid">' +
      cgNumField("cg-step", t("createGroups.step") + " — " + t("createGroups.stepHint"), cg.form.step) +
      cgField("cg-after", t("createGroups.after"), cg.form.after, "text") +
      "</div></details>" +
      '<div class="cg-preview" id="cg-preview">' + cgPreview() + "</div>" +
      "</div>";
  }

  function cgWaitsCard() {
    return '<div class="card pad">' +
      '<div class="cg-step-head"><span class="cg-step">2</span><div><h2>' + esc(t("createGroups.waitsTitle")) + "</h2><p>" + esc(t("createGroups.waitsBody")) + "</p></div></div>" +
      "<div class=\"field-grid\" data-pace-normal='{\"pauseEvery\":10,\"pauseFrom\":10,\"pauseTo\":20,\"waitFrom\":1,\"waitTo\":10}' data-pace-gap=\"" + esc(t("createGroups.paceGap")) + "\" data-pace-unit=\"" + esc(t("createGroups.paceUnit")) + "\">" +
      cgNumField("cg-pause-every", t("createGroups.pauseEvery"), cg.form.pauseEvery, 'data-pace="pauseEvery"') +
      cgNumField("cg-pause-from", t("createGroups.pauseFrom"), cg.form.pauseFrom, 'data-pace="pauseFrom"') +
      cgNumField("cg-pause-to", t("createGroups.pauseTo"), cg.form.pauseTo, 'data-pace="pauseTo"') +
      cgNumField("cg-wait-from", t("createGroups.waitFrom"), cg.form.waitFrom, 'data-pace="waitFrom"') +
      cgNumField("cg-wait-to", t("createGroups.waitTo"), cg.form.waitTo, 'data-pace="waitTo"') +
      "</div>" +
      "</div>";
  }

  function cgStatusCard() {
    var snap = cg.snapshot || {};
    var status = snap.status || "idle";
    var total = Number(snap.total) || 0;
    var done = Number(snap.done) || 0;
    var pct = total ? Math.min(100, Math.round((done / total) * 100)) : 0;
    return '<div class="card pad mb-16">' +
      '<div class="cg-run-head">' +
      '<div class="cg-step-head" style="margin-bottom:0"><span class="cg-step">3</span><div><h2>' + esc(t("createGroups.runTitle")) + "</h2><p>" + esc(t("createGroups.runBody")) + "</p></div></div>" +
      '<span class="cg-status cg-status-' + esc(status) + '">' + esc(cgStatusLabel(status)) + "</span>" +
      "</div>" +
      '<div class="cg-progress mt-12"><div style="width:' + pct + '%"></div></div>' +
      '<div class="cg-run-stats">' +
      "<span><strong>" + num(done) + "</strong> / " + num(total) + "</span>" +
      '<span class="cg-ok">' + icon("check") + num(snap.success || 0) + "</span>" +
      '<span class="cg-fail">' + icon("x") + num(snap.failed || 0) + "</span>" +
      (snap.stopping ? '<span class="subtle">' + esc(t("createGroups.stoppingHint")) + "</span>" : "") +
      "</div>" +
      (snap.paused && snap.pauseReason ? '<div class="notice warning mt-12">' + icon("alert") + "<span>" + esc(snap.pauseReason) + "</span></div>" : "") +
      (snap.error ? '<div class="notice warning mt-12">' + icon("alert") + "<span>" + esc(snap.error) + "</span></div>" : "") +
      "</div>";
  }

  function cgLogBlock() {
    var log = (cg.snapshot && cg.snapshot.log) || [];
    var running = !!(cg.snapshot && cg.snapshot.running);
    var toolbar = '<div class="toolbar">' +
      '<div class="toolbar-left"><h2 class="cg-section-title">' + esc(t("createGroups.logTitle")) + '</h2><span class="text-xs subtle">' + esc(t("createGroups.logSubtitle")) + "</span></div>" +
      '<div class="toolbar-right"><button class="button ghost small" data-action="create-groups-clear" ' + (log.length && !running ? "" : "disabled") + ">" + icon("trash") + esc(t("createGroups.clear")) + "</button></div>" +
      "</div>";
    if (!log.length) {
      return toolbar + '<div class="card">' + emptyState("activity", t("createGroups.logEmpty"), t("createGroups.logEmptyBody"), "") + "</div>";
    }
    var rows = log.map(function (entry) {
      var ok = entry.status === "success";
      return "<tr>" +
        '<td class="mono">' + esc(entry.index) + "</td>" +
        "<td>" + esc(entry.name) + "</td>" +
        '<td><span class="cg-entry ' + (ok ? "ok" : "fail") + '">' + icon(ok ? "check" : "x") + esc(t(ok ? "createGroups.statusSuccess" : "createGroups.statusFailed")) + "</span>" +
        (Number(entry.attempts) > 1 ? '<span class="cg-attempt">' + esc(t("createGroups.retried")) + "</span>" : "") +
        (entry.detail ? '<div class="cg-detail" title="' + esc(entry.detail) + '">' + esc(entry.detail) + "</div>" : "") +
        "</td>" +
        '<td class="mono muted">' + esc(entry.time) + "</td>" +
        "</tr>";
    }).join("");
    return toolbar +
      '<div class="table-wrap cg-log" id="cg-log-scroll"><table>' +
      "<thead><tr><th>#</th><th>" + esc(t("createGroups.colName")) + "</th><th>" + esc(t("createGroups.colStatus")) + "</th><th>" + esc(t("createGroups.colTime")) + "</th></tr></thead>" +
      "<tbody>" + rows + "</tbody></table></div>";
  }

  function cgRender() {
    return '<div class="page" id="cg-page">' +
      header("createGroups.title", "createGroups.subtitle",
        '<button class="button ghost" data-route="tools">' + icon("arrow") + esc(t("createGroups.back")) + "</button>" +
        '<span class="cg-actions" id="cg-actions-slot">' + cgActionButtons() + "</span>") +
      '<div id="cg-notice-slot">' + cgConnectionNotice() + "</div>" +
      '<div class="cg-grid">' + cgNamesCard() + cgWaitsCard() + "</div>" +
      '<div id="cg-status-slot">' + cgStatusCard() + "</div>" +
      '<div id="cg-log-slot">' + cgLogBlock() + "</div>" +
      "</div>";
  }

  function cgPaint() {
    var actions = document.getElementById("cg-actions-slot");
    if (actions) actions.innerHTML = cgActionButtons();
    var notice = document.getElementById("cg-notice-slot");
    if (notice) notice.innerHTML = cgConnectionNotice();
    var status = document.getElementById("cg-status-slot");
    if (status) status.innerHTML = cgStatusCard();
    var log = document.getElementById("cg-log-slot");
    if (log) log.innerHTML = cgLogBlock();
    var scroll = document.getElementById("cg-log-scroll");
    if (scroll) scroll.scrollTop = scroll.scrollHeight;
  }

  function cgApply(data) {
    if (!data) return;
    var previous = cg.snapshot;
    if (data.state) cg.snapshot = data.state;
    cgPaint();
    cgSaveState();
    if (previous && previous.running && cg.snapshot && !cg.snapshot.running) {
      if (cg.snapshot.status === "finished") {
        toast(t("createGroups.finishedToast", { success: num(cg.snapshot.success), failed: num(cg.snapshot.failed) }), cg.snapshot.failed ? "warning" : "success");
      } else if (cg.snapshot.status === "stopped") {
        toast(t("createGroups.stoppedToast"), "info");
      } else if (cg.snapshot.status === "failed") {
        toast(cg.snapshot.error || t("createGroups.status.failed"), "error");
      }
    }
    if (cg.snapshot && cg.snapshot.running) cgEnsurePoll();
  }

  function cgRefresh() {
    if (cg.fetching) {
      if (cg.snapshot && cg.snapshot.running) cgEnsurePoll();
      return Promise.resolve();
    }
    cg.fetching = true;
    return bridge.send("create-groups.state", {}, 30000).then(function (data) {
      cgApply(data);
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      cg.fetching = false;
    });
  }

  function cgEnsurePoll() {
    if (cg.poll) return;
    cg.poll = setInterval(function () {
      if (!document.getElementById("cg-page")) {
        cgStopPoll();
        return;
      }
      var snap = cg.snapshot || {};
      if (snap.running || cg.busy) cgRefresh();
      else cgStopPoll();
    }, 1500);
  }

  function cgStopPoll() {
    if (cg.poll) {
      clearInterval(cg.poll);
      cg.poll = null;
    }
  }

  function cgInt(key, min, max, messageKey) {
    var value = cgNumber(cg.form[key]);
    if (value === null || value < min || value > max) {
      toast(t(messageKey), "warning");
      return null;
    }
    return value;
  }

  function cgReadForm() {
    var before = cg.form.before || "";
    var after = cg.form.after || "";
    if (!before.trim()) {
      toast(t("createGroups.validationBefore"), "warning");
      return null;
    }
    if (/[\u0000-\u001F\u007F]/.test(before + after)) {
      toast(t("createGroups.validationNameControl"), "warning");
      return null;
    }
    var step = cgInt("step", 1, 1000000, "createGroups.validationStep");
    if (step === null) return null;
    var numbers = cgNormalizeNumbersList(cg.form.numbersPerGroup || "");
    if (!numbers) {
      toast(t("createGroups.validationNumbers"), "warning");
      return null;
    }
    var count = cgInt("count", 1, 10000, "createGroups.validationCount");
    if (count === null) return null;
    if ((before + step * count + after).length > 100) {
      toast(t("createGroups.validationNameLength"), "warning");
      return null;
    }
    var pauseEvery = cgInt("pauseEvery", 1, 86400, "createGroups.validationPauseEvery");
    if (pauseEvery === null) return null;
    var pauseFrom = cgInt("pauseFrom", 0, 86400, "createGroups.validationPause");
    if (pauseFrom === null) return null;
    var pauseTo = cgInt("pauseTo", 0, 86400, "createGroups.validationPause");
    if (pauseTo === null) return null;
    var waitFrom = cgInt("waitFrom", 0, 86400, "createGroups.validationWait");
    if (waitFrom === null) return null;
    var waitTo = cgInt("waitTo", 0, 86400, "createGroups.validationWait");
    if (waitTo === null) return null;
    if (pauseTo < pauseFrom || waitTo < waitFrom) {
      toast(t("createGroups.validationOrder"), "warning");
      return null;
    }
    return {
      before: before,
      step: step,
      after: after,
      numbersPerGroup: numbers,
      count: count,
      pauseEvery: pauseEvery,
      pauseFrom: pauseFrom,
      pauseTo: pauseTo,
      waitFrom: waitFrom,
      waitTo: waitTo
    };
  }

  function cgEnsureConnected() {
    return bridge.send("create-groups.connect", {}, 120000).then(function (data) {
      cgApply(data);
      return data;
    });
  }

  function cgConnect() {
    if (cg.connecting) return;
    cg.connecting = true;
    cgPaint();
    cgEnsureConnected().then(function () {
      toast(t("createGroups.connectedToast"), "success");
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      cg.connecting = false;
      cgPaint();
    });
  }

  function cgStart() {
    if (cg.busy) return;
    var payload = cgReadForm();
    if (!payload) return;
    cg.busy = true;
    cgPaint();
    cgEnsureConnected().then(function () {
      return bridge.send("create-groups.start", payload, 60000);
    }).then(function (data) {
      cgApply(data);
      toast(t("createGroups.startedToast", { count: num(payload.count) }), "success");
      cgEnsurePoll();
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      cg.busy = false;
      cgPaint();
    });
  }

  function cgStop() {
    bridge.send("create-groups.stop", {}, 30000).then(function (data) {
      cgApply(data);
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function cgClear() {
    bridge.send("create-groups.clear", {}, 30000).then(function (data) {
      cgApply(data);
      toast(t("createGroups.clearedToast"), "success");
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function cgOnInput(event) {
    var target = event.target;
    if (!target || !target.id) return;
    var key = FIELD_KEYS[target.id];
    if (!key) return;
    cg.form[key] = target.value;
    if (key === "before" || key === "step" || key === "after" || key === "count") {
      var preview = document.getElementById("cg-preview");
      if (preview) preview.innerHTML = cgPreview();
    }
    cgSaveState();
  }

  window.YAJES.registerToolPage("create-groups", {
    titleKey: "createGroups.title",
    render: cgRender,
    bind: function () {
      var page = document.getElementById("cg-page");
      if (page) page.addEventListener("input", cgOnInput);
      cgRefresh();
    },
    actions: {
      "create-groups-connect": function () {
        cgConnect();
      },
      "create-groups-open": function () {
        bridge.send("open-whatsapp", {}).catch(function (error) {
          toast(window.YAJES.ui.plainError(error && error.message), "error");
        });
      },
      "create-groups-start": function () {
        cgStart();
      },
      "create-groups-stop": function () {
        cgStop();
      },
      "create-groups-clear": function () {
        cgClear();
      }
    }
  });
})();
