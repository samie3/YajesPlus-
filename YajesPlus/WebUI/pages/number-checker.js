(function () {
  "use strict";

  const ui = window.YAJES.ui;

  window.YAJES.i18n.add("en", {
    "numberChecker.title": "Number Checker",
    "numberChecker.subtitle": "Check which numbers are registered on WhatsApp before you message them.",
    "numberChecker.import": "Import Excel",
    "numberChecker.paste": "Paste numbers",
    "numberChecker.clear": "Clear",
    "numberChecker.exportAvailable": "Export available",
    "numberChecker.exportUnavailable": "Export not available",
    "numberChecker.exportAll": "Export all",
    "numberChecker.total": "Numbers",
    "numberChecker.checked": "Checked",
    "numberChecker.available": "Available",
    "numberChecker.unavailable": "Not available",
    "numberChecker.delay": "Delay between checks (seconds)",
    "numberChecker.delayHint": "Each number is checked on WhatsApp, then the checker waits this long.",
    "numberChecker.normalizeHint": "Saudi numbers are normalized automatically (05... becomes 9665...).",
    "numberChecker.start": "Start checking",
    "numberChecker.stop": "Stop",
    "numberChecker.running": "Checking {done} of {total}...",
    "numberChecker.stopping": "Stopping after the current number...",
    "numberChecker.paused": "Paused - waiting for WhatsApp to reconnect...",
    "numberChecker.idle": "Ready to check.",
    "numberChecker.finished": "Checking finished.",
    "numberChecker.progress": "{percent}% complete",
    "numberChecker.results": "Results",
    "numberChecker.resultsHint": "Status for every number in the list.",
    "numberChecker.connected": "WhatsApp is connected.",
    "numberChecker.notConnected": "WhatsApp is not connected. Open it and scan the QR code first.",
    "numberChecker.open": "Open WhatsApp",
    "numberChecker.number": "Number",
    "numberChecker.normalized": "Normalized",
    "numberChecker.status": "Status",
    "numberChecker.empty": "No numbers yet",
    "numberChecker.emptyBody": "Import an Excel file or paste a list of numbers to begin.",
    "numberChecker.pasteTitle": "Paste numbers",
    "numberChecker.pasteLabel": "One number per line (commas, spaces, dashes and + signs are fine)",
    "numberChecker.pastePlaceholder": "0501234567\n+966 50 123 4567\n966501234567@c.us",
    "numberChecker.pasteAction": "Add numbers",
    "numberChecker.pasted": "{count} numbers added.",
    "numberChecker.pasteEmpty": "No numbers found in that text.",
    "numberChecker.imported": "{count} numbers added from the file.",
    "numberChecker.importEmpty": "No numbers were found in that file.",
    "numberChecker.cleared": "Number list cleared.",
    "numberChecker.clearTitle": "Clear all numbers?",
    "numberChecker.clearBody": "This removes the list and all results.",
    "numberChecker.exported": "Exported to {path}",
    "numberChecker.needDelay": "Enter a delay between 0 and 300 seconds.",
    "numberChecker.showing": "Showing {shown} of {total} rows",
    "numberChecker.lastError": "Last error: {message}",
    "numberChecker.business": "Business",
    "numberChecker.statusPending": "Pending",
    "numberChecker.statusChecking": "Checking",
    "numberChecker.statusAvailable": "Available",
    "numberChecker.statusUnavailable": "Not available",
    "numberChecker.statusInvalid": "Invalid",
    "numberChecker.statusError": "Error"
  });

  window.YAJES.i18n.add("ar", {
    "numberChecker.title": "فاحص الأرقام",
    "numberChecker.subtitle": "تحقق من الأرقام المسجّلة على واتساب قبل إرسال الرسائل إليها.",
    "numberChecker.import": "استيراد Excel",
    "numberChecker.paste": "لصق الأرقام",
    "numberChecker.clear": "مسح",
    "numberChecker.exportAvailable": "تصدير المتاحة",
    "numberChecker.exportUnavailable": "تصدير غير المتاحة",
    "numberChecker.exportAll": "تصدير الكل",
    "numberChecker.total": "الأرقام",
    "numberChecker.checked": "تم فحصها",
    "numberChecker.available": "متاح",
    "numberChecker.unavailable": "غير متاح",
    "numberChecker.delay": "التأخير بين الفحوصات (ثانية)",
    "numberChecker.delayHint": "يُفحص كل رقم على واتساب، ثم ينتظر الفاحص هذه المدة.",
    "numberChecker.normalizeHint": "تُوحَّد الأرقام السعودية تلقائيًا (05... تصبح 9665...).",
    "numberChecker.start": "بدء الفحص",
    "numberChecker.stop": "إيقاف",
    "numberChecker.running": "جارٍ الفحص {done} من {total}...",
    "numberChecker.stopping": "سيتم الإيقاف بعد الرقم الحالي...",
    "numberChecker.paused": "متوقف مؤقتًا - بانتظار إعادة اتصال واتساب...",
    "numberChecker.idle": "جاهز للفحص.",
    "numberChecker.finished": "اكتمل الفحص.",
    "numberChecker.progress": "اكتمل {percent}%",
    "numberChecker.results": "النتائج",
    "numberChecker.resultsHint": "حالة كل رقم في القائمة.",
    "numberChecker.connected": "واتساب متصل.",
    "numberChecker.notConnected": "واتساب غير متصل. افتحه وامسح رمز QR أولًا.",
    "numberChecker.open": "فتح واتساب",
    "numberChecker.number": "الرقم",
    "numberChecker.normalized": "بعد التوحيد",
    "numberChecker.status": "الحالة",
    "numberChecker.empty": "لا توجد أرقام بعد",
    "numberChecker.emptyBody": "استورد ملف Excel أو الصق قائمة أرقام للبدء.",
    "numberChecker.pasteTitle": "لصق الأرقام",
    "numberChecker.pasteLabel": "رقم واحد في كل سطر (يمكن استخدام الفواصل والمسافات والشرطات وعلامة +)",
    "numberChecker.pastePlaceholder": "0501234567\n+966 50 123 4567\n966501234567@c.us",
    "numberChecker.pasteAction": "إضافة الأرقام",
    "numberChecker.pasted": "تمت إضافة {count} رقمًا.",
    "numberChecker.pasteEmpty": "لم يُعثر على أرقام في هذا النص.",
    "numberChecker.imported": "تمت إضافة {count} رقمًا من الملف.",
    "numberChecker.importEmpty": "لم يُعثر على أرقام في هذا الملف.",
    "numberChecker.cleared": "تم مسح قائمة الأرقام.",
    "numberChecker.clearTitle": "مسح كل الأرقام؟",
    "numberChecker.clearBody": "سيؤدي هذا إلى حذف القائمة وكل النتائج.",
    "numberChecker.exported": "تم التصدير إلى {path}",
    "numberChecker.needDelay": "أدخل تأخيرًا بين 0 و300 ثانية.",
    "numberChecker.showing": "عرض {shown} من {total} صفًا",
    "numberChecker.lastError": "آخر خطأ: {message}",
    "numberChecker.business": "نشاط تجاري",
    "numberChecker.statusPending": "بالانتظار",
    "numberChecker.statusChecking": "جارٍ الفحص",
    "numberChecker.statusAvailable": "متاح",
    "numberChecker.statusUnavailable": "غير متاح",
    "numberChecker.statusInvalid": "غير صالح",
    "numberChecker.statusError": "خطأ"
  });

  const MAX_VISIBLE_ROWS = 500;
  const POLL_INTERVAL_MS = 1200;
  const state = { snapshot: null, timer: null, busy: false, failures: 0 };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function ensureStyle() {
    if (document.getElementById("number-checker-style")) return;
    const style = document.createElement("style");
    style.id = "number-checker-style";
    style.textContent = [
      ".nc-progress-head { display: flex; align-items: center; justify-content: space-between; gap: 10px; margin-bottom: 8px; }",
      ".nc-bar { height: 10px; border-radius: 999px; background: var(--surface-strong); overflow: hidden; }",
      ".nc-bar span { display: block; height: 100%; width: 0; background: linear-gradient(90deg, var(--brand), var(--whatsapp-accent)); transition: width .35s var(--ease); }",
      ".nc-badge { display: inline-flex; align-items: center; gap: 5px; padding: 3px 9px; border-radius: 999px; font-size: 10.5px; font-weight: 650; }",
      ".nc-badge.pending { background: var(--surface-strong); color: var(--muted); }",
      ".nc-badge.checking { background: var(--brand-soft); color: var(--brand-ink); }",
      ".nc-badge.available { background: var(--success-soft); color: var(--success); }",
      ".nc-badge.unavailable { background: var(--danger-soft); color: var(--danger); }",
      ".nc-badge.invalid, .nc-badge.error { background: var(--warning-soft); color: var(--warning); }",
      ".nc-badge.business { background: var(--brand-soft); color: var(--brand-ink); }",
      ".nc-dot { width: 6px; height: 6px; border-radius: 50%; background: currentColor; }",
      ".nc-row-detail { display: block; color: var(--muted); font-size: 10.5px; margin-top: 2px; word-break: break-word; }",
      ".nc-status { display: flex; flex-wrap: wrap; align-items: center; gap: 5px; }",
      ".nc-export { justify-content: flex-end; }",
      ".nc-sub { display: block; color: var(--muted); font-size: 10.5px; margin-top: 2px; }",
      ".nc-stat-available .stat-icon { background: var(--success-soft); color: var(--success); }",
      ".nc-stat-unavailable .stat-icon { background: var(--danger-soft); color: var(--danger); }"
    ].join("\n");
    document.head.appendChild(style);
  }

  function snapshot() {
    return state.snapshot || {
      running: false,
      stopping: false,
      paused: false,
      pauseReason: "",
      connected: null,
      delay: 5,
      total: 0,
      checkedCount: 0,
      available: 0,
      unavailable: 0,
      lastError: "",
      truncated: false,
      rows: []
    };
  }

  function isConnected(snap) {
    const s = snap || snapshot();
    if (s.connected === true || s.connected === false) return s.connected;
    return !!ui.state().connected;
  }

  function statusLabel(status) {
    switch (status) {
      case "checking": return t("numberChecker.statusChecking");
      case "available": return t("numberChecker.statusAvailable");
      case "unavailable": return t("numberChecker.statusUnavailable");
      case "invalid": return t("numberChecker.statusInvalid");
      case "error": return t("numberChecker.statusError");
      default: return t("numberChecker.statusPending");
    }
  }

  function statusBadge(status) {
    const key = ["pending", "checking", "available", "unavailable", "invalid", "error"].indexOf(status) >= 0 ? status : "pending";
    return `<span class="nc-badge ${key}"><span class="nc-dot"></span>${ui.esc(statusLabel(status))}</span>`;
  }

  function statCard(iconName, label, value, tone) {
    return `<div class="stat${tone ? " nc-stat-" + tone : ""}">
      <div class="stat-top"><span>${ui.esc(label)}</span><span class="stat-icon">${ui.icon(iconName)}</span></div>
      <div class="stat-value">${ui.esc(value)}</div>
    </div>`;
  }

  function statsHtml(snap) {
    const s = snap || snapshot();
    return `<div class="stat-grid">
      ${statCard("layers", t("numberChecker.total"), ui.num(s.total))}
      ${statCard("check", t("numberChecker.checked"), ui.num(s.checkedCount))}
      ${statCard("target", t("numberChecker.available"), ui.num(s.available), "available")}
      ${statCard("alert", t("numberChecker.unavailable"), ui.num(s.unavailable), "unavailable")}
    </div>`;
  }

  function progressHtml(snap) {
    const s = snap || snapshot();
    const total = Number(s.total) || 0;
    const done = Number(s.checkedCount) || 0;
    const percent = total > 0 ? Math.min(100, Math.round((done * 100) / total)) : 0;
    const statusText = s.running
      ? (s.stopping ? t("numberChecker.stopping") : (s.paused ? t("numberChecker.paused") : t("numberChecker.running", { done: ui.num(done), total: ui.num(total) })))
      : t("numberChecker.idle");
    return `<div class="nc-progress-head">
        <span class="text-xs muted">${ui.esc(statusText)}</span>
        <span class="text-xs subtle">${ui.esc(t("numberChecker.progress", { percent: ui.num(percent) }))}</span>
      </div>
      <div class="nc-bar"><span style="width:${percent}%"></span></div>
      ${s.running && s.paused && !s.stopping ? `<div class="notice warning mt-12">${ui.icon("pause")}<span>${ui.esc(s.pauseReason || t("numberChecker.paused"))}</span></div>` : ""}
      ${s.lastError ? `<div class="notice warning mt-12">${ui.icon("alert")}<span>${ui.esc(t("numberChecker.lastError", { message: s.lastError }))}</span></div>` : ""}`;
  }

  function resultsHtml(snap) {
    const s = snap || snapshot();
    const rows = Array.isArray(s.rows) ? s.rows : [];
    if (!rows.length) {
      return `<div class="card">${ui.emptyState("contacts", t("numberChecker.empty"), t("numberChecker.emptyBody"), "")}</div>`;
    }
    const visible = rows.slice(0, MAX_VISIBLE_ROWS);
    const body = visible.map((row, index) => {
      const normalized = row.normalized || row.number || "";
      const original = row.number || normalized;
      return `<tr>
        <td class="muted">${ui.num(index + 1)}</td>
        <td class="mono" dir="ltr">${ui.esc(original)}</td>
        <td class="mono" dir="ltr">${ui.esc(normalized)}</td>
        <td><div class="nc-status">${statusBadge(row.status)}${row.business ? `<span class="nc-badge business"><span class="nc-dot"></span>${ui.esc(t("numberChecker.business"))}</span>` : ""}</div>${row.detail ? `<span class="nc-row-detail">${ui.esc(row.detail)}</span>` : ""}</td>
      </tr>`;
    }).join("");
    const footer = (s.truncated || rows.length > MAX_VISIBLE_ROWS)
      ? `<div class="table-footer"><span>${ui.esc(t("numberChecker.showing", { shown: ui.num(visible.length), total: ui.num(s.total || rows.length) }))}</span></div>`
      : "";
    const exportBar = `<div class="toolbar-right nc-export">
        <button class="button ghost small" data-action="number-checker-export-available" ${Number(s.available) > 0 ? "" : "disabled"}>${ui.icon("download")}${ui.esc(t("numberChecker.exportAvailable"))}</button>
        <button class="button ghost small" data-action="number-checker-export-unavailable" ${Number(s.unavailable) > 0 ? "" : "disabled"}>${ui.icon("download")}${ui.esc(t("numberChecker.exportUnavailable"))}</button>
        <button class="button secondary small" data-action="number-checker-export-all" ${Number(s.total) > 0 ? "" : "disabled"}>${ui.icon("download")}${ui.esc(t("numberChecker.exportAll"))}</button>
      </div>`;
    return `<div class="toolbar">
        <div class="toolbar-left"><strong>${ui.esc(t("numberChecker.results"))}</strong><span class="text-xs subtle">${ui.esc(t("numberChecker.resultsHint"))}</span></div>
        ${exportBar}
      </div>
      <div class="table-wrap">
        <table>
          <colgroup><col style="width:56px"><col style="width:28%"><col style="width:28%"><col></colgroup>
          <thead><tr><th>#</th><th>${ui.esc(t("numberChecker.number"))}</th><th>${ui.esc(t("numberChecker.normalized"))}</th><th>${ui.esc(t("numberChecker.status"))}</th></tr></thead>
          <tbody>${body}</tbody>
        </table>
        ${footer}
      </div>`;
  }

  function renderPage() {
    const s = snapshot();
    const connected = isConnected(s);
    return `<div class="page" id="nc-root">
      ${ui.header("numberChecker.title", "numberChecker.subtitle", `
        <button class="button ghost" data-action="number-checker-open">${ui.icon("qr")}${ui.esc(t("numberChecker.open"))}</button>
        <button class="button secondary" data-action="number-checker-import">${ui.icon("upload")}${ui.esc(t("numberChecker.import"))}</button>`)}
      <div id="nc-stats">${statsHtml(s)}</div>
      <div class="card pad mt-12">
        <div id="nc-connection" class="notice ${connected ? "success" : "warning"}" style="margin-bottom:12px">${ui.icon(connected ? "check" : "plug")}<span>${ui.esc(connected ? t("numberChecker.connected") : t("numberChecker.notConnected"))}</span></div>
        <div class="toolbar" style="margin-bottom:0">
          <div class="toolbar-left">
            <label class="field"><span>${ui.esc(t("numberChecker.delay"))}</span><input id="nc-delay" type="number" min="0" max="300" step="1" value="${ui.esc(String(s.delay != null ? s.delay : 5))}" style="width:130px" ${s.running ? "disabled" : ""}></label>
            <button class="button primary" id="nc-start" data-action="number-checker-start" ${s.running || !(Number(s.total) > 0) || !connected ? "disabled" : ""}>${ui.icon("play")}${ui.esc(t("numberChecker.start"))}</button>
            <button class="button danger" id="nc-stop" data-action="number-checker-stop" ${!s.running || s.stopping ? "disabled" : ""}>${ui.icon("x")}${ui.esc(t("numberChecker.stop"))}</button>
          </div>
          <div class="toolbar-right">
            <button class="button ghost" data-action="number-checker-paste">${ui.icon("paste")}${ui.esc(t("numberChecker.paste"))}</button>
            <button class="button ghost" data-action="number-checker-clear" ${Number(s.total) > 0 ? "" : "disabled"}>${ui.icon("trash")}${ui.esc(t("numberChecker.clear"))}</button>
          </div>
        </div>
        <p class="text-xs subtle mt-12">${ui.esc(t("numberChecker.delayHint"))}</p>
        <p class="text-xs subtle mt-8">${ui.esc(t("numberChecker.normalizeHint"))}</p>
        <div class="mt-12" id="nc-progress">${progressHtml(s)}</div>
      </div>
      <div class="mt-12" id="nc-results">${resultsHtml(s)}</div>
    </div>`;
  }

  function applySnapshot(data, options) {
    if (!data) return;
    const snap = data.snapshot && typeof data.snapshot === "object" ? data.snapshot : data;
    if (!snap || typeof snap !== "object" || snap.running === undefined && snap.total === undefined) return;
    state.snapshot = snap;
    const stats = document.getElementById("nc-stats");
    if (stats) stats.innerHTML = statsHtml(snap);
    const progress = document.getElementById("nc-progress");
    if (progress) progress.innerHTML = progressHtml(snap);
    const results = document.getElementById("nc-results");
    if (results) results.innerHTML = resultsHtml(snap);
    const connection = document.getElementById("nc-connection");
    if (connection && snap.connected !== undefined) {
      const connected = !!snap.connected;
      connection.className = "notice " + (connected ? "success" : "warning");
      connection.innerHTML = `${ui.icon(connected ? "check" : "plug")}<span>${ui.esc(connected ? t("numberChecker.connected") : t("numberChecker.notConnected"))}</span>`;
    }
    const delayInput = document.getElementById("nc-delay");
    if (delayInput) {
      delayInput.disabled = !!snap.running;
      if (options && options.syncDelay) delayInput.value = String(snap.delay != null ? snap.delay : 5);
    }
    const start = document.getElementById("nc-start");
    if (start) start.disabled = !!snap.running || !(Number(snap.total) > 0) || snap.connected === false;
    const stop = document.getElementById("nc-stop");
    if (stop) stop.disabled = !snap.running || !!snap.stopping;
    const clear = document.querySelector("[data-action='number-checker-clear']");
    if (clear) clear.disabled = !(Number(snap.total) > 0);
  }

  function clearPoll() {
    if (state.timer) {
      clearInterval(state.timer);
      state.timer = null;
    }
  }

  function startPoll() {
    clearPoll();
    state.failures = 0;
    state.timer = setInterval(() => {
      if (!document.getElementById("nc-root")) {
        clearPoll();
        return;
      }
      if (state.busy) return;
      state.busy = true;
      ui.bridge.send("number-checker.state", {}, 20000)
        .then((data) => {
          state.failures = 0;
          const wasRunning = !!(state.snapshot && state.snapshot.running);
          applySnapshot(data);
          if (wasRunning && state.snapshot && !state.snapshot.running && !state.snapshot.lastError) {
            ui.toast(t("numberChecker.finished"), "success");
          }
          if (!state.snapshot || !state.snapshot.running) clearPoll();
        })
        .catch(() => {
          state.failures++;
          if (state.failures >= 3) clearPoll();
        })
        .finally(() => {
          state.busy = false;
        });
    }, POLL_INTERVAL_MS);
  }

  function bind() {
    ensureStyle();
    clearPoll();
    ui.bridge.send("number-checker.state", {}, 30000)
      .then((data) => {
        applySnapshot(data, { syncDelay: true });
        if (state.snapshot && state.snapshot.running) startPoll();
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function importNumbers() {
    ui.bridge.send("number-checker.import", {}, 600000)
      .then((data) => {
        if (!data || data.cancelled) return;
        applySnapshot(data.snapshot || data);
        ui.toast(data.added
          ? t("numberChecker.imported", { count: ui.num(data.added) })
          : t("numberChecker.importEmpty"), data.added ? "success" : "warning");
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function openPaste() {
    const body = ui.showModal(t("numberChecker.pasteTitle"), "", [
      { label: t("modal.cancel") },
      {
        label: t("numberChecker.pasteAction"),
        kind: "primary",
        onClick: function () {
          const area = document.getElementById("nc-paste-text");
          const text = area ? area.value : "";
          if (!text.trim()) {
            ui.toast(t("numberChecker.pasteEmpty"), "warning");
            return false;
          }
          ui.bridge.send("number-checker.paste", { text: text }, 60000)
            .then((data) => {
              applySnapshot(data.snapshot || data);
              ui.toast(data.added
                ? t("numberChecker.pasted", { count: ui.num(data.added) })
                : t("numberChecker.pasteEmpty"), data.added ? "success" : "warning");
            })
            .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
        }
      }
    ]);
    body.innerHTML = `<label class="field"><span>${ui.esc(t("numberChecker.pasteLabel"))}</span><textarea id="nc-paste-text" class="paste-area" rows="8" placeholder="${ui.esc(t("numberChecker.pastePlaceholder"))}" spellcheck="false"></textarea></label>`;
  }

  function startChecking() {
    const input = document.getElementById("nc-delay");
    const raw = input ? Number(input.value) : 5;
    const delay = Math.round(raw);
    if (!Number.isFinite(delay) || delay < 0 || delay > 300) {
      ui.toast(t("numberChecker.needDelay"), "warning");
      return;
    }
    ui.bridge.send("number-checker.start", { delay: delay }, 60000)
      .then((data) => {
        applySnapshot(data);
        startPoll();
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function stopChecking() {
    ui.bridge.send("number-checker.stop", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        startPoll();
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function clearNumbers() {
    ui.showModal(t("numberChecker.clearTitle"), t("numberChecker.clearBody"), [
      { label: t("modal.cancel") },
      {
        label: t("numberChecker.clear"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("number-checker.clear", {}, 30000)
            .then((data) => {
              applySnapshot(data);
              if (state.snapshot && state.snapshot.running) startPoll(); else clearPoll();
              ui.toast(t("numberChecker.cleared"), "success");
            })
            .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
        }
      }
    ]);
  }

  function exportResults(filter) {
    ui.bridge.send("number-checker.export", { filter: filter || "all" }, 600000)
      .then((data) => {
        if (!data || data.cancelled || !data.path) return;
        ui.toast(t("numberChecker.exported", { path: data.path }), "success");
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  window.YAJES.registerToolPage("number-checker", {
    titleKey: "numberChecker.title",
    render: renderPage,
    bind: bind,
    actions: {
      "number-checker-open": function () {
        ui.bridge.send("open-whatsapp", {}).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
      },
      "number-checker-import": importNumbers,
      "number-checker-paste": openPaste,
      "number-checker-start": startChecking,
      "number-checker-stop": stopChecking,
      "number-checker-clear": clearNumbers,
      "number-checker-export": function () { exportResults("all"); },
      "number-checker-export-available": function () { exportResults("available"); },
      "number-checker-export-unavailable": function () { exportResults("unavailable"); },
      "number-checker-export-all": function () { exportResults("all"); }
    }
  });
})();
