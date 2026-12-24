(function () {
  "use strict";

  const ui = window.YAJES && window.YAJES.ui;
  if (!ui) return;
  const t = ui.t;
  const esc = ui.esc;
  const icon = ui.icon;
  const num = ui.num;
  const bridge = ui.bridge;

  window.YAJES.i18n.add("en", {
    "checkLinks.title": "Check Group Links",
    "checkLinks.subtitle": "Verify WhatsApp group invite links and see the group name, member count and whether you can send to them.",
    "checkLinks.back": "All tools",
    "checkLinks.refresh": "Refresh",
    "checkLinks.connected": "WhatsApp connected",
    "checkLinks.notConnected": "WhatsApp not connected",
    "checkLinks.notConnectedBody": "Connect WhatsApp from the browser window first.",
    "checkLinks.openWhatsApp": "Open WhatsApp",
    "checkLinks.inputTitle": "Group links",
    "checkLinks.inputBody": "Paste invite links or import any file (Excel, CSV, text). Links are normalized and duplicates are skipped.",
    "checkLinks.inputPlaceholder": "https://chat.whatsapp.com/...",
    "checkLinks.paste": "Paste",
    "checkLinks.upload": "Upload file",
    "checkLinks.import": "Add links",
    "checkLinks.delayTitle": "Pace",
    "checkLinks.delayBody": "Pause between batches to stay within WhatsApp limits.",
    "checkLinks.every": "Links per batch",
    "checkLinks.from": "Wait from (seconds)",
    "checkLinks.to": "Wait to (seconds)",
    "checkLinks.start": "Start checking",
    "checkLinks.stop": "Stop",
    "checkLinks.progressEmpty": "Add group links to begin.",
    "checkLinks.progress": "{done} of {total} checked",
    "checkLinks.running": "Running…",
    "checkLinks.paused": "Paused — waiting for WhatsApp to reconnect",
    "checkLinks.current": "Checking link {current} of {total}",
    "checkLinks.resultsTitle": "Results",
    "checkLinks.resultsBody": "Verified groups appear here as the check runs.",
    "checkLinks.empty": "No links yet",
    "checkLinks.emptyBody": "Paste links or upload a file to start.",
    "checkLinks.export": "Export Excel",
    "checkLinks.exportEmpty": "Check some links before exporting.",
    "checkLinks.clear": "Clear all",
    "checkLinks.clearTitle": "Clear all links?",
    "checkLinks.clearBody": "This removes the links and their results.",
    "checkLinks.columnIndex": "#",
    "checkLinks.columnLink": "Group link",
    "checkLinks.columnStatus": "Status",
    "checkLinks.columnName": "Group name",
    "checkLinks.columnMembers": "Members",
    "checkLinks.columnSend": "Can send",
    "checkLinks.columnAnnouncement": "Announcement",
    "checkLinks.columnDescription": "Description",
    "checkLinks.columnClassification": "Classification",
    "checkLinks.columnAttempts": "Attempts",
    "checkLinks.statusPending": "Pending",
    "checkLinks.statusValid": "Valid",
    "checkLinks.statusInvalid": "Invalid",
    "checkLinks.kindValid": "Valid / joinable",
    "checkLinks.kindFull": "Group full",
    "checkLinks.kindInvalid": "Invalid / revoked",
    "checkLinks.kindApproval": "Needs admin approval",
    "checkLinks.kindTimeout": "Timed out",
    "checkLinks.kindError": "Error",
    "checkLinks.sendYes": "Available",
    "checkLinks.sendNo": "Not available",
    "checkLinks.yes": "Yes",
    "checkLinks.no": "No",
    "checkLinks.imported": "Added {added} links ({duplicates} duplicates, {invalid} invalid skipped).",
    "checkLinks.importedNone": "Nothing new was added.",
    "checkLinks.needText": "Paste or type group links first.",
    "checkLinks.needLinks": "Add group links first.",
    "checkLinks.started": "Link check started",
    "checkLinks.stopped": "Link check stopped",
    "checkLinks.finished": "Link check finished",
    "checkLinks.cleared": "Links cleared",
    "checkLinks.exported": "Exported {count} results to {path}",
    "checkLinks.refreshed": "Up to date",
    "checkLinks.pasteHint": "Press Ctrl+V in the box to paste links.",
    "checkLinks.showing": "Showing {shown} of {total}",
    "checkLinks.statTotal": "Total links",
    "checkLinks.statTotalFoot": "In the queue",
    "checkLinks.statChecked": "Checked",
    "checkLinks.statCheckedFoot": "Links verified",
    "checkLinks.statValid": "Valid",
    "checkLinks.statValidFoot": "Can receive messages",
    "checkLinks.statInvalid": "Needs review",
    "checkLinks.statInvalidFoot": "Full, approval, revoked or timed out",
    "checkLinks.breakdownApproval": "{count} need admin approval",
    "checkLinks.breakdownFull": "{count} full",
    "checkLinks.breakdownInvalid": "{count} invalid",
    "checkLinks.breakdownTimeout": "{count} timed out",
    "checkLinks.breakdownError": "{count} errors"
  });

  window.YAJES.i18n.add("ar", {
    "checkLinks.title": "فحص روابط المجموعات",
    "checkLinks.subtitle": "تحقّق من روابط دعوة مجموعات واتساب واطّلع على اسم المجموعة وعدد الأعضاء وإمكانية الإرسال.",
    "checkLinks.back": "كل الأدوات",
    "checkLinks.refresh": "تحديث",
    "checkLinks.connected": "واتساب متصل",
    "checkLinks.notConnected": "واتساب غير متصل",
    "checkLinks.notConnectedBody": "اربط واتساب من نافذة المتصفح أولًا.",
    "checkLinks.openWhatsApp": "فتح واتساب",
    "checkLinks.inputTitle": "روابط المجموعات",
    "checkLinks.inputBody": "الصق روابط الدعوة أو استورد أي ملف (Excel أو CSV أو نص). تُوحَّد الروابط وتُتخطى المكررة.",
    "checkLinks.inputPlaceholder": "https://chat.whatsapp.com/...",
    "checkLinks.paste": "لصق",
    "checkLinks.upload": "رفع ملف",
    "checkLinks.import": "إضافة الروابط",
    "checkLinks.delayTitle": "وتيرة الفحص",
    "checkLinks.delayBody": "توقّف بين الدفعات للبقاء ضمن حدود واتساب.",
    "checkLinks.every": "روابط في كل دفعة",
    "checkLinks.from": "الانتظار من (ثانية)",
    "checkLinks.to": "الانتظار إلى (ثانية)",
    "checkLinks.start": "بدء الفحص",
    "checkLinks.stop": "إيقاف",
    "checkLinks.progressEmpty": "أضف روابط المجموعات للبدء.",
    "checkLinks.progress": "تم فحص {done} من {total}",
    "checkLinks.running": "جارٍ التشغيل…",
    "checkLinks.paused": "متوقف مؤقتًا — بانتظار إعادة اتصال واتساب",
    "checkLinks.current": "جارٍ فحص الرابط {current} من {total}",
    "checkLinks.resultsTitle": "النتائج",
    "checkLinks.resultsBody": "تظهر المجموعات التي تم فحصها هنا أثناء التشغيل.",
    "checkLinks.empty": "لا توجد روابط بعد",
    "checkLinks.emptyBody": "الصق الروابط أو ارفع ملفًا للبدء.",
    "checkLinks.export": "تصدير Excel",
    "checkLinks.exportEmpty": "افحص بعض الروابط قبل التصدير.",
    "checkLinks.clear": "مسح الكل",
    "checkLinks.clearTitle": "مسح كل الروابط؟",
    "checkLinks.clearBody": "سيؤدي هذا إلى حذف الروابط ونتائجها.",
    "checkLinks.columnIndex": "#",
    "checkLinks.columnLink": "رابط المجموعة",
    "checkLinks.columnStatus": "الحالة",
    "checkLinks.columnName": "اسم المجموعة",
    "checkLinks.columnMembers": "الأعضاء",
    "checkLinks.columnSend": "يمكن الإرسال",
    "checkLinks.columnAnnouncement": "إعلان",
    "checkLinks.columnDescription": "الوصف",
    "checkLinks.columnClassification": "التصنيف",
    "checkLinks.columnAttempts": "المحاولات",
    "checkLinks.statusPending": "بانتظار",
    "checkLinks.statusValid": "صالح",
    "checkLinks.statusInvalid": "غير صالح",
    "checkLinks.kindValid": "صالحة / قابلة للانضمام",
    "checkLinks.kindFull": "المجموعة ممتلئة",
    "checkLinks.kindInvalid": "غير صالحة / ملغاة",
    "checkLinks.kindApproval": "تحتاج موافقة المشرف",
    "checkLinks.kindTimeout": "انتهت المهلة",
    "checkLinks.kindError": "خطأ",
    "checkLinks.sendYes": "متاح",
    "checkLinks.sendNo": "غير متاح",
    "checkLinks.yes": "نعم",
    "checkLinks.no": "لا",
    "checkLinks.imported": "تمت إضافة {added} رابطًا (تم تخطي {duplicates} مكررًا و{invalid} غير صالح).",
    "checkLinks.importedNone": "لم تتم إضافة أي شيء جديد.",
    "checkLinks.needText": "الصق روابط المجموعات أو اكتبها أولًا.",
    "checkLinks.needLinks": "أضف روابط المجموعات أولًا.",
    "checkLinks.started": "بدأ فحص الروابط",
    "checkLinks.stopped": "تم إيقاف فحص الروابط",
    "checkLinks.finished": "انتهى فحص الروابط",
    "checkLinks.cleared": "تم مسح الروابط",
    "checkLinks.exported": "تم تصدير {count} نتيجة إلى {path}",
    "checkLinks.refreshed": "تم التحديث",
    "checkLinks.pasteHint": "اضغط Ctrl+V في المربع للصق الروابط.",
    "checkLinks.showing": "عرض {shown} من {total}",
    "checkLinks.statTotal": "إجمالي الروابط",
    "checkLinks.statTotalFoot": "في القائمة",
    "checkLinks.statChecked": "تم فحصها",
    "checkLinks.statCheckedFoot": "روابط تم التحقق منها",
    "checkLinks.statValid": "صالحة",
    "checkLinks.statValidFoot": "يمكن الإرسال إليها",
    "checkLinks.statInvalid": "تحتاج مراجعة",
    "checkLinks.statInvalidFoot": "ممتلئة أو بانتظار موافقة أو ملغاة أو انتهت مهلتها",
    "checkLinks.breakdownApproval": "{count} تحتاج موافقة المشرف",
    "checkLinks.breakdownFull": "{count} ممتلئة",
    "checkLinks.breakdownInvalid": "{count} غير صالحة",
    "checkLinks.breakdownTimeout": "{count} انتهت مهلتها",
    "checkLinks.breakdownError": "{count} أخطاء"
  });

  const STYLE_ID = "check-links-page-style";
  const CSS = `
    .check-links-layout { display: grid; grid-template-columns: minmax(0, 1.1fr) minmax(300px, 0.9fr); gap: 16px; align-items: start; margin-bottom: 18px; }
    .check-links-input { width: 100%; min-height: 150px; resize: vertical; padding: 12px; border: 1px solid var(--line); border-radius: 10px; background: var(--surface-soft); color: var(--ink); font-size: 12.5px; line-height: 1.6; outline: none; font-family: inherit; }
    .check-links-input:focus { border-color: var(--brand-line); box-shadow: 0 0 0 3px var(--brand-soft); background: var(--surface); }
    .check-links-bar { flex: 1; height: 8px; border-radius: 999px; background: var(--surface-strong); overflow: hidden; }
    .check-links-bar span { display: block; height: 100%; background: var(--brand); border-radius: 999px; transition: width 240ms ease; }
    .check-links-progress-row { display: flex; align-items: center; gap: 10px; }
    .check-links-progress-row strong { font-size: 12px; min-width: 40px; text-align: end; }
    .check-links-progress-meta { margin-top: 7px; color: var(--muted); font-size: 11px; }
    .check-links-error { margin-top: 8px; color: var(--danger); font-size: 11.5px; }
    .check-links-paused { display: flex; align-items: center; gap: 6px; margin-top: 8px; padding: 7px 9px; border-radius: 8px; background: var(--warning-soft); color: var(--warning); font-size: 11.5px; }
    .check-links-paused .icon { width: 13px; height: 13px; }
    .check-links-breakdown { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 8px; }
    .check-links-breakdown span { padding: 2px 7px; border-radius: 999px; background: var(--surface-soft); color: var(--muted); font-size: 10.5px; }
    .check-links-table .badge.ok { background: var(--success-soft); color: var(--success); }
    .check-links-table .badge.warn { background: var(--warning-soft); color: var(--warning); }
    .check-links-table .badge.info { background: var(--brand-soft); color: var(--brand-ink); }
    .check-links-link { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; direction: ltr; text-align: start; }
    .check-links-desc { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: var(--muted); }
    .check-links-table td:nth-child(2) { font-size: 11.5px; }
    .check-links-live { display: inline-flex; align-items: center; gap: 6px; font-size: 11px; color: var(--muted); }
    .check-links-live .dot { width: 7px; height: 7px; border-radius: 50%; background: var(--success, #178a52); }
    @media (max-width: 900px) { .check-links-layout { grid-template-columns: 1fr; } }
  `;
  if (!document.getElementById(STYLE_ID)) {
    const style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = CSS;
    document.head.appendChild(style);
  }

  const PREFS_KEY = "yajes.checkLinks.prefs";
  const MAX_TABLE_ROWS = 300;
  let prefs = loadPrefs();
  let snapshot = emptySnapshot();
  let loaded = false;
  let loading = false;
  let busy = false;
  let stopRequested = false;
  let pollTimer = null;
  let pollBusy = false;
  let draft = "";

  function loadPrefs() {
    try {
      const raw = localStorage.getItem(PREFS_KEY);
      const saved = raw ? JSON.parse(raw) : null;
      if (saved && typeof saved === "object") {
        return {
          every: clampInt(saved.every, 1, 1000, 1),
          from: clampInt(saved.from, 0, 86400, 1),
          to: clampInt(saved.to, 0, 86400, 3)
        };
      }
    } catch (_) { }
    return { every: 1, from: 1, to: 3 };
  }

  function savePrefs() {
    try { localStorage.setItem(PREFS_KEY, JSON.stringify(prefs)); } catch (_) { }
  }

  function clampInt(value, min, max, fallback) {
    const parsed = parseInt(value, 10);
    if (isNaN(parsed)) return fallback;
    return Math.max(min, Math.min(max, parsed));
  }

  function emptySnapshot() {
    return {
      rows: [], running: false, paused: false, done: 0, valid: 0, full: 0, approval: 0, invalid: 0, timeout: 0, errors: 0, failed: 0, total: 0, percent: 0, current: 0, error: "", notice: "",
      delay: { every: 1, from: 1, to: 3 }
    };
  }

  function applyState(data) {
    if (!data || typeof data !== "object") return;
    const done = Number(data.done) || 0;
    const valid = Number(data.valid) || 0;
    snapshot = {
      rows: Array.isArray(data.rows) ? data.rows : [],
      running: !!data.running,
      paused: !!data.paused,
      done: done,
      valid: valid,
      full: Number(data.full) || 0,
      approval: Number(data.approval) || 0,
      invalid: Number(data.invalid) || 0,
      timeout: Number(data.timeout) || 0,
      errors: Number(data.errors) || 0,
      failed: data.failed === undefined || data.failed === null ? Math.max(0, done - valid) : Number(data.failed) || 0,
      total: Number(data.total) || 0,
      percent: Number(data.percent) || 0,
      current: Number(data.current) || 0,
      error: data.error || "",
      notice: data.notice || "",
      delay: data.delay ? {
        every: clampInt(data.delay.every, 1, 1000, 1),
        from: clampInt(data.delay.from, 0, 86400, 0),
        to: clampInt(data.delay.to, 0, 86400, 0)
      } : snapshot.delay
    };
    loaded = true;
    updateView();
  }

  function statsHtml() {
    return [
      stat("layers", t("checkLinks.statTotal"), snapshot.total, t("checkLinks.statTotalFoot")),
      stat("check", t("checkLinks.statChecked"), snapshot.done, t("checkLinks.statCheckedFoot")),
      stat("contacts", t("checkLinks.statValid"), snapshot.valid, t("checkLinks.statValidFoot")),
      stat("alert", t("checkLinks.statInvalid"), snapshot.failed, t("checkLinks.statInvalidFoot"))
    ].join("");
  }

  function stat(iconName, label, value, foot) {
    return `<div class="stat">
      <div class="stat-top"><span>${esc(label)}</span><span class="stat-icon">${icon(iconName)}</span></div>
      <div class="stat-value">${esc(num(value))}</div>
      <div class="stat-foot">${esc(foot)}</div>
    </div>`;
  }

  function breakdownHtml() {
    const items = [
      ["approval", "checkLinks.breakdownApproval"],
      ["full", "checkLinks.breakdownFull"],
      ["invalid", "checkLinks.breakdownInvalid"],
      ["timeout", "checkLinks.breakdownTimeout"],
      ["errors", "checkLinks.breakdownError"]
    ];
    const parts = [];
    items.forEach(function (item) {
      const count = Number(snapshot[item[0]]) || 0;
      if (count > 0) parts.push(t(item[1], { count: num(count) }));
    });
    if (!parts.length) return "";
    return `<div class="check-links-breakdown">${parts.map((part) => `<span>${esc(part)}</span>`).join("")}</div>`;
  }

  function progressHtml() {
    if (!snapshot.total) {
      return `<div class="empty-inline">${esc(t("checkLinks.progressEmpty"))}</div>`;
    }
    const percent = Math.max(0, Math.min(100, snapshot.percent));
    return `<div class="check-links-progress-row">
        <div class="check-links-bar"><span style="width:${percent}%"></span></div>
        <strong>${percent}%</strong>
      </div>
      <div class="check-links-progress-meta">${esc(t("checkLinks.progress", { done: num(snapshot.done), total: num(snapshot.total) }))}${snapshot.running ? " · " + esc(t("checkLinks.running")) : ""}</div>
      ${snapshot.running && snapshot.current ? `<div class="check-links-progress-meta subtle">${esc(t("checkLinks.current", { current: num(snapshot.current), total: num(snapshot.total) }))}</div>` : ""}
      ${breakdownHtml()}
      ${snapshot.paused ? `<div class="check-links-paused">${icon("pause")}<span>${esc(snapshot.notice || t("checkLinks.paused"))}</span></div>` : ""}
      ${snapshot.error && !snapshot.paused ? `<div class="check-links-error">${esc(snapshot.error)}</div>` : ""}`;
  }

  function kindOf(row) {
    if (row.kind) return row.kind;
    if (!row.done) return "pending";
    if (row.canSend) return "valid";
    const status = String(row.status || "");
    if (/full/i.test(status)) return "full";
    if (/approval|approve|request/i.test(status)) return "approval";
    if (/timeout|timed/i.test(status)) return "timeout";
    if (/invalid|revoked|bad-request|not.?found|gone|404|410/i.test(status)) return "invalid";
    return "error";
  }

  function statusBadge(row) {
    if (!row.done) return `<span class="badge proxy">${esc(t("checkLinks.statusPending"))}</span>`;
    const meta = {
      valid: ["ok", "checkLinks.kindValid"],
      full: ["warn", "checkLinks.kindFull"],
      approval: ["info", "checkLinks.kindApproval"],
      invalid: ["danger", "checkLinks.kindInvalid"],
      timeout: ["warn", "checkLinks.kindTimeout"],
      error: ["danger", "checkLinks.kindError"]
    }[kindOf(row)] || ["danger", "checkLinks.kindError"];
    const parts = [];
    if (row.status) parts.push(row.status);
    if (Number(row.attempts) > 1) parts.push(t("checkLinks.columnAttempts") + ": " + num(row.attempts));
    const title = parts.length ? ` title="${esc(parts.join(" · "))}"` : "";
    return `<span class="badge ${meta[0]}"${title}>${esc(t(meta[1]))}</span>`;
  }

  function sendBadge(row) {
    if (!row.done) return `<span class="subtle">—</span>`;
    if (row.canSend) return `<span class="badge ok">${esc(t("checkLinks.sendYes"))}</span>`;
    const kind = kindOf(row);
    const cls = kind === "invalid" || kind === "error" ? "danger" : "warn";
    return `<span class="badge ${cls}">${esc(t("checkLinks.sendNo"))}</span>`;
  }

  function resultsHtml() {
    if (!snapshot.rows.length) {
      return `<div class="card">${ui.emptyState("target", t("checkLinks.empty"), t("checkLinks.emptyBody"), "")}</div>`;
    }
    const shown = snapshot.rows.slice(0, MAX_TABLE_ROWS);
    const body = shown.map((row) => `<tr>
      <td class="mono">${esc(row.index)}</td>
      <td class="check-links-link" title="${esc(row.link)}">${esc(row.link)}</td>
      <td>${statusBadge(row)}</td>
      <td title="${esc(row.name || "")}">${esc(row.name || "—")}</td>
      <td class="mono">${row.done ? esc(num(row.members)) : "—"}</td>
      <td>${sendBadge(row)}</td>
      <td>${row.done ? esc(row.announcement ? t("checkLinks.yes") : t("checkLinks.no")) : "—"}</td>
      <td class="check-links-desc" title="${esc(row.description || "")}">${esc(row.description || "—")}</td>
    </tr>`).join("");
    return `<div class="table-wrap">
      <table class="check-links-table">
        <colgroup>
          <col style="width:42px"><col style="width:26%"><col style="width:110px"><col style="width:18%">
          <col style="width:74px"><col style="width:96px"><col style="width:100px"><col>
        </colgroup>
        <thead><tr>
          <th>${esc(t("checkLinks.columnIndex"))}</th>
          <th>${esc(t("checkLinks.columnLink"))}</th>
          <th>${esc(t("checkLinks.columnStatus"))}</th>
          <th>${esc(t("checkLinks.columnName"))}</th>
          <th>${esc(t("checkLinks.columnMembers"))}</th>
          <th>${esc(t("checkLinks.columnSend"))}</th>
          <th>${esc(t("checkLinks.columnAnnouncement"))}</th>
          <th>${esc(t("checkLinks.columnDescription"))}</th>
        </tr></thead>
        <tbody>${body}</tbody>
      </table>
      <div class="table-footer"><span>${esc(t("checkLinks.showing", { shown: num(shown.length), total: num(snapshot.total) }))}</span><span class="text-xs subtle">${esc(t("checkLinks.resultsBody"))}</span></div>
    </div>`;
  }

  function updateView() {
    const stats = document.getElementById("check-links-stats");
    if (stats) stats.innerHTML = statsHtml();
    const progress = document.getElementById("check-links-progress");
    if (progress) progress.innerHTML = progressHtml();
    const results = document.getElementById("check-links-results");
    if (results) results.innerHTML = resultsHtml();
    const start = document.querySelector("[data-action='check-links-start']");
    if (start) start.disabled = busy || snapshot.running || !snapshot.total || ui.state().connection !== "connected";
    const stop = document.querySelector("[data-action='check-links-stop']");
    if (stop) stop.disabled = busy || !snapshot.running;
    const exportButton = document.querySelector("[data-action='check-links-export']");
    if (exportButton) exportButton.disabled = busy || snapshot.done === 0;
    const clearButton = document.querySelector("[data-action='check-links-clear']");
    if (clearButton) clearButton.disabled = busy || snapshot.total === 0;
    const importButton = document.querySelector("[data-action='check-links-import']");
    if (importButton) importButton.disabled = busy || snapshot.running;
    const uploadButton = document.querySelector("[data-action='check-links-upload']");
    if (uploadButton) uploadButton.disabled = busy || snapshot.running;
    if (snapshot.running && document.getElementById("check-links-results")) ensurePoll(); else stopPoll();
  }

  function ensurePoll() {
    if (pollTimer) return;
    pollTimer = setInterval(pollState, 1500);
  }

  function stopPoll() {
    if (pollTimer) {
      clearInterval(pollTimer);
      pollTimer = null;
    }
  }

  function pollState() {
    if (pollBusy) return;
    if (!document.getElementById("check-links-results")) { stopPoll(); return; }
    pollBusy = true;
    bridge.send("check-links.state", {}, 20000).then((data) => {
      const wasRunning = snapshot.running;
      applyState(data && data.state ? data.state : data);
      if (wasRunning && !snapshot.running) {
        if (snapshot.total > 0) ui.toast(stopRequested ? t("checkLinks.stopped") : t("checkLinks.finished"), "success");
        stopRequested = false;
      }
    }).catch(() => { }).finally(() => { pollBusy = false; });
  }

  function loadState(showToast) {
    if (loading) return;
    loading = true;
    bridge.send("check-links.state", {}, 20000).then((data) => {
      applyState(data && data.state ? data.state : data);
      if (showToast) ui.toast(t("checkLinks.refreshed"), "success");
    }).catch((error) => {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(() => { loading = false; });
  }

  function importLinks(payload, input) {
    if (busy) return;
    busy = true;
    updateView();
    bridge.send("check-links.import", payload, 600000).then((data) => {
      if (data && data.cancelled) return;
      if (data && data.state) applyState(data.state);
      if (input) {
        input.value = "";
        draft = "";
      }
      const added = Number(data && data.added) || 0;
      const duplicates = Number(data && data.duplicates) || 0;
      const invalid = Number(data && data.invalid) || 0;
      ui.toast(added ? t("checkLinks.imported", { added: num(added), duplicates: num(duplicates), invalid: num(invalid) }) : t("checkLinks.importedNone"), added ? "success" : "info");
    }).catch((error) => {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(() => {
      busy = false;
      updateView();
    });
  }

  function startChecking() {
    if (snapshot.running || busy) return;
    if (!snapshot.total) { ui.toast(t("checkLinks.needLinks"), "warning"); return; }
    const everyInput = document.getElementById("check-links-every");
    const fromInput = document.getElementById("check-links-from");
    const toInput = document.getElementById("check-links-to");
    prefs = {
      every: clampInt(everyInput && everyInput.value, 1, 1000, 1),
      from: clampInt(fromInput && fromInput.value, 0, 86400, 1),
      to: clampInt(toInput && toInput.value, 0, 86400, 3)
    };
    if (prefs.to < prefs.from) prefs.to = prefs.from;
    savePrefs();
    stopRequested = false;
    busy = true;
    updateView();
    bridge.send("check-links.start", { every: prefs.every, delay: [prefs.from, prefs.to] }, 60000).then((data) => {
      const state = data && data.state ? data.state : null;
      if (state) applyState(state);
      if (state && state.running) {
        ui.toast(t("checkLinks.started"), "success");
        ensurePoll();
      } else if (state && state.error) {
        ui.toast(state.error, "error");
      }
    }).catch((error) => {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(() => {
      busy = false;
      updateView();
    });
  }

  function stopChecking() {
    if (busy || !snapshot.running) return;
    stopRequested = true;
    busy = true;
    updateView();
    bridge.send("check-links.stop", {}, 30000).then((data) => {
      if (data && data.state) applyState(data.state);
    }).catch((error) => {
      stopRequested = false;
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(() => {
      busy = false;
      updateView();
    });
  }

  function clearLinks() {
    if (busy) return;
    ui.showModal(t("checkLinks.clearTitle"), t("checkLinks.clearBody"), [
      { label: t("common.cancel") },
      { label: t("checkLinks.clear"), kind: "danger", onClick: () => {
        stopRequested = true;
        busy = true;
        updateView();
        bridge.send("check-links.clear", {}, 30000).then((data) => {
          if (data && data.state) applyState(data.state);
          ui.toast(t("checkLinks.cleared"), "success");
        }).catch((error) => {
          ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
        }).finally(() => {
          busy = false;
          updateView();
        });
      } }
    ]);
  }

  function exportResults() {
    if (busy) return;
    if (!snapshot.done) { ui.toast(t("checkLinks.exportEmpty"), "warning"); return; }
    busy = true;
    updateView();
    bridge.send("check-links.export", {}, 600000).then((data) => {
      if (!data || data.cancelled || !data.path) return;
      ui.toast(t("checkLinks.exported", { count: num(data.exported), path: data.path }), "success");
    }).catch((error) => {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(() => {
      busy = false;
      updateView();
    });
  }

  function pasteLinks() {
    const input = document.getElementById("check-links-input");
    if (!input) return;
    if (navigator.clipboard && navigator.clipboard.readText) {
      navigator.clipboard.readText().then((text) => {
        if (text) {
          input.value = input.value ? input.value.replace(/\s*$/, "") + "\n" + text : text;
          draft = input.value;
        }
        input.focus();
      }).catch(() => {
        input.focus();
        ui.toast(t("checkLinks.pasteHint"), "info");
      });
    } else {
      input.focus();
      ui.toast(t("checkLinks.pasteHint"), "info");
    }
  }

  function bindInputs() {
    const input = document.getElementById("check-links-input");
    if (input) {
      input.value = draft;
      input.addEventListener("input", () => { draft = input.value; });
    }
    const every = document.getElementById("check-links-every");
    const from = document.getElementById("check-links-from");
    const to = document.getElementById("check-links-to");
    if (every) every.addEventListener("change", () => { prefs.every = clampInt(every.value, 1, 1000, 1); savePrefs(); });
    if (from) from.addEventListener("change", () => { prefs.from = clampInt(from.value, 0, 86400, 1); savePrefs(); });
    if (to) to.addEventListener("change", () => { prefs.to = clampInt(to.value, 0, 86400, 3); savePrefs(); });
  }

  window.YAJES.registerToolPage("check-links", {
    titleKey: "checkLinks.title",
    render: function () {
      const connected = ui.state().connection === "connected";
      return `<div class="page">
        ${ui.header("checkLinks.title", "checkLinks.subtitle", `
          <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("checkLinks.back"))}</button>
          <button class="button secondary" data-action="check-links-refresh">${icon("refresh")}${esc(t("checkLinks.refresh"))}</button>
          <span class="notice" style="padding:6px 9px;border:0;background:${connected ? "var(--success-soft)" : "var(--surface-soft)"};color:${connected ? "var(--success)" : "var(--muted)"}">${icon(connected ? "check" : "plug")}${esc(connected ? t("checkLinks.connected") : t("checkLinks.notConnected"))}</span>`)}
        <div class="stat-grid" id="check-links-stats">${statsHtml()}</div>
        <div class="check-links-layout">
          <div class="card pad">
            <div class="section-head" style="margin-top:0">
              <div><h2>${esc(t("checkLinks.inputTitle"))}</h2><p>${esc(t("checkLinks.inputBody"))}</p></div>
            </div>
            <textarea id="check-links-input" class="check-links-input" placeholder="${esc(t("checkLinks.inputPlaceholder"))}" spellcheck="false">${esc(draft)}</textarea>
            <div class="toolbar mt-12" style="margin-bottom:0">
              <div class="toolbar-left">
                <button class="button secondary" data-action="check-links-paste">${icon("paste")}${esc(t("checkLinks.paste"))}</button>
                <button class="button secondary" data-action="check-links-upload" ${snapshot.running ? "disabled" : ""}>${icon("upload")}${esc(t("checkLinks.upload"))}</button>
              </div>
              <div class="toolbar-right">
                <button class="button primary" data-action="check-links-import" ${snapshot.running ? "disabled" : ""}>${icon("plus")}${esc(t("checkLinks.import"))}</button>
              </div>
            </div>
          </div>
          <div class="card pad">
            <div class="section-head" style="margin-top:0">
              <div><h2>${esc(t("checkLinks.delayTitle"))}</h2><p>${esc(t("checkLinks.delayBody"))}</p></div>
            </div>
            <div class="field-grid" data-pace-normal='{"batch":1,"waitFrom":1,"waitTo":3}'>
              <label class="field"><span>${esc(t("checkLinks.every"))}</span><input id="check-links-every" type="number" min="1" max="1000" value="${prefs.every}" data-pace="batch"></label>
              <label class="field"><span>${esc(t("checkLinks.from"))}</span><input id="check-links-from" type="number" min="0" max="86400" value="${prefs.from}" data-pace="waitFrom"></label>
              <label class="field"><span>${esc(t("checkLinks.to"))}</span><input id="check-links-to" type="number" min="0" max="86400" value="${prefs.to}" data-pace="waitTo"></label>
            </div>
            <div class="toolbar mt-12" style="margin-bottom:0">
              <div class="toolbar-left">
                <button class="button primary" data-action="check-links-start" ${snapshot.running || !snapshot.total || !connected ? "disabled" : ""}>${icon("play")}${esc(t("checkLinks.start"))}</button>
                <button class="button danger" data-action="check-links-stop" ${snapshot.running ? "" : "disabled"}>${icon("pause")}${esc(t("checkLinks.stop"))}</button>
              </div>
            </div>
            <div class="mt-12" id="check-links-progress">${progressHtml()}</div>
            ${connected ? "" : `<div class="empty-inline">${esc(t("checkLinks.notConnectedBody"))} <button class="button ghost small" data-action="check-links-open">${icon("qr")}${esc(t("checkLinks.openWhatsApp"))}</button></div>`}
          </div>
        </div>
        <div class="section-head">
          <div><h2>${esc(t("checkLinks.resultsTitle"))}</h2><p>${esc(t("checkLinks.resultsBody"))}</p></div>
          <div class="toolbar-right">
            <button class="button secondary" data-action="check-links-export" ${snapshot.done ? "" : "disabled"}>${icon("download")}${esc(t("checkLinks.export"))}</button>
            <button class="button danger" data-action="check-links-clear" ${snapshot.total ? "" : "disabled"}>${icon("trash")}${esc(t("checkLinks.clear"))}</button>
          </div>
        </div>
        <div id="check-links-results">${resultsHtml()}</div>
      </div>`;
    },
    bind: function () {
      bindInputs();
      if (!loaded && !loading) loadState(false);
      if (snapshot.running) ensurePoll();
    },
    actions: {
      "check-links-refresh": function () { loadState(true); },
      "check-links-import": function () {
        const input = document.getElementById("check-links-input");
        const text = input ? input.value : "";
        if (!text || !text.trim()) { ui.toast(t("checkLinks.needText"), "warning"); return; }
        importLinks({ text: text }, input);
      },
      "check-links-upload": function () { importLinks({ pick: true }, null); },
      "check-links-paste": function () { pasteLinks(); },
      "check-links-start": function () { startChecking(); },
      "check-links-stop": function () { stopChecking(); },
      "check-links-clear": function () { clearLinks(); },
      "check-links-export": function () { exportResults(); },
      "check-links-open": function () {
        bridge.send("open-whatsapp", {}).catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
      }
    }
  });
})();
