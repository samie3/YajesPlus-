(function () {
  "use strict";

  const ui = window.YAJES.ui;
  const esc = ui.esc;
  const icon = ui.icon;
  const num = ui.num;

  window.YAJES.i18n.add("en", {
    "groupJoiner.title": "Group Joiner",
    "groupJoiner.subtitle": "Join many WhatsApp groups from a list of invite links, with safe pauses between joins.",
    "groupJoiner.back": "All tools",
    "groupJoiner.open": "Open WhatsApp",
    "groupJoiner.linksTitle": "Group links",
    "groupJoiner.linksCount": "{count} links loaded",
    "groupJoiner.import": "Import file",
    "groupJoiner.clear": "Clear",
    "groupJoiner.pasteTitle": "Paste group links",
    "groupJoiner.pastePlaceholder": "One invite link per line, e.g. https://chat.whatsapp.com/...",
    "groupJoiner.pasteHint": "Links can be mixed with text. They are cleaned automatically and duplicates are skipped.",
    "groupJoiner.add": "Add links",
    "groupJoiner.noLinks": "No links added yet.",
    "groupJoiner.colNo": "#",
    "groupJoiner.colLink": "Group link",
    "groupJoiner.colStatus": "Status",
    "groupJoiner.colTime": "Time",
    "groupJoiner.colReason": "Details",
    "groupJoiner.delaysTitle": "Pace",
    "groupJoiner.paceGap": "between joins",
    "groupJoiner.paceUnit": "groups",
    "groupJoiner.delaysHint": "Random pauses keep your account safe.",
    "groupJoiner.delayEvery": "Pause after every",
    "groupJoiner.groups": "groups",
    "groupJoiner.delayPauseFrom": "Pause from",
    "groupJoiner.to": "to",
    "groupJoiner.secondsAfterEvery": "seconds after every",
    "groupJoiner.waitFrom": "Wait",
    "groupJoiner.waitTo": "to",
    "groupJoiner.secondsBetween": "seconds between each group",
    "groupJoiner.runTitle": "Start",
    "groupJoiner.runHint": "Press Start. You can pause or stop at any time.",
    "groupJoiner.status.idle": "Not started",
    "groupJoiner.status.running": "Running",
    "groupJoiner.status.paused": "Paused",
    "groupJoiner.status.done": "Finished",
    "groupJoiner.status.stopped": "Stopped",
    "groupJoiner.stopping": "Stopping after the current group…",
    "groupJoiner.progress": "{done} of {total} groups",
    "groupJoiner.start": "Start",
    "groupJoiner.pause": "Pause",
    "groupJoiner.resume": "Resume",
    "groupJoiner.stop": "Stop",
    "groupJoiner.connectedHint": "Joining uses the WhatsApp browser. Open WhatsApp and scan the QR code if needed.",
    "groupJoiner.logTitle": "Log",
    "groupJoiner.logHint": "The result for every group, newest last.",
    "groupJoiner.logEmpty": "The per-group log appears here once you start.",
    "groupJoiner.statusQueued": "Waiting",
    "groupJoiner.statusJoining": "Joining",
    "groupJoiner.statusSuccess": "Joined",
    "groupJoiner.statusFailed": "Failed",
    "groupJoiner.statusInvalid": "Invalid link",
    "groupJoiner.showing": "Showing {count} of {total} links.",
    "groupJoiner.imported": "Imported {count} links.",
    "groupJoiner.importEmpty": "No links were found in that file.",
    "groupJoiner.added": "Added {count} links.",
    "groupJoiner.duplicates": "{count} duplicates skipped.",
    "groupJoiner.invalidDelays": "Check the delay values: the end value must be greater than or equal to the start value.",
    "groupJoiner.invalidEvery": "Pause after every N groups must be between 1 and 86400.",
    "groupJoiner.invalidDelay": "Delays must be whole numbers between 0 and 86400 seconds.",
    "groupJoiner.waitingReconnect": "WhatsApp disconnected. Waiting for it to reconnect…",
    "groupJoiner.started": "Joining started.",
    "groupJoiner.resumed": "Joining resumed.",
    "groupJoiner.pausedToast": "Joining paused.",
    "groupJoiner.stoppedToast": "Joining stopped.",
    "groupJoiner.finished": "Finished. {success} joined, {failed} failed.",
    "groupJoiner.clearConfirmTitle": "Clear the list?",
    "groupJoiner.clearConfirmBody": "This removes every link, the log and all results.",
    "groupJoiner.cleared": "Group list cleared.",
    "groupJoiner.stopFirst": "Stop the current run before changing the list."
  });

  window.YAJES.i18n.add("ar", {
    "groupJoiner.title": "منضم المجموعات",
    "groupJoiner.subtitle": "انضم إلى عدة مجموعات واتساب من قائمة روابط دعوة، مع فواصل آمنة بين كل انضمام.",
    "groupJoiner.back": "كل الأدوات",
    "groupJoiner.open": "فتح واتساب",
    "groupJoiner.linksTitle": "روابط المجموعات",
    "groupJoiner.linksCount": "{count} رابطًا محمّلًا",
    "groupJoiner.import": "استيراد ملف",
    "groupJoiner.clear": "مسح",
    "groupJoiner.pasteTitle": "الصق روابط المجموعات",
    "groupJoiner.pastePlaceholder": "رابط دعوة واحد في كل سطر، مثل https://chat.whatsapp.com/...",
    "groupJoiner.pasteHint": "يمكن خلط الروابط مع نص. تُنظَّف الروابط تلقائيًا وتُتجاهل المكررة.",
    "groupJoiner.add": "إضافة الروابط",
    "groupJoiner.noLinks": "لم تُضف أي روابط بعد.",
    "groupJoiner.colNo": "#",
    "groupJoiner.colLink": "رابط المجموعة",
    "groupJoiner.colStatus": "الحالة",
    "groupJoiner.colTime": "الوقت",
    "groupJoiner.colReason": "التفاصيل",
    "groupJoiner.delaysTitle": "وتيرة الانضمام",
    "groupJoiner.paceGap": "بين كل انضمام وآخر",
    "groupJoiner.paceUnit": "المجموعات",
    "groupJoiner.delaysHint": "الفترات العشوائية تحافظ على أمان حسابك.",
    "groupJoiner.delayEvery": "توقف بعد كل",
    "groupJoiner.groups": "مجموعة",
    "groupJoiner.delayPauseFrom": "توقف من",
    "groupJoiner.to": "إلى",
    "groupJoiner.secondsAfterEvery": "ثانية بعد كل",
    "groupJoiner.waitFrom": "انتظر",
    "groupJoiner.waitTo": "إلى",
    "groupJoiner.secondsBetween": "ثانية بين كل مجموعة وأخرى",
    "groupJoiner.runTitle": "البدء",
    "groupJoiner.runHint": "اضغط بدء. يمكنك الإيقاف المؤقت أو الإيقاف في أي وقت.",
    "groupJoiner.status.idle": "لم يبدأ",
    "groupJoiner.status.running": "قيد التشغيل",
    "groupJoiner.status.paused": "متوقف مؤقتًا",
    "groupJoiner.status.done": "انتهى",
    "groupJoiner.status.stopped": "أُوقف",
    "groupJoiner.stopping": "سيتم الإيقاف بعد المجموعة الحالية…",
    "groupJoiner.progress": "{done} من {total} مجموعة",
    "groupJoiner.start": "بدء",
    "groupJoiner.pause": "إيقاف مؤقت",
    "groupJoiner.resume": "متابعة",
    "groupJoiner.stop": "إيقاف",
    "groupJoiner.connectedHint": "يتم الانضمام عبر متصفح واتساب. افتح واتساب وامسح رمز QR إذا لزم.",
    "groupJoiner.logTitle": "السجل",
    "groupJoiner.logHint": "نتيجة كل مجموعة، الأحدث في الأسفل.",
    "groupJoiner.logEmpty": "يظهر سجل كل مجموعة هنا بعد البدء.",
    "groupJoiner.statusQueued": "بالانتظار",
    "groupJoiner.statusJoining": "جارٍ الانضمام",
    "groupJoiner.statusSuccess": "تم الانضمام",
    "groupJoiner.statusFailed": "فشل",
    "groupJoiner.statusInvalid": "رابط غير صالح",
    "groupJoiner.showing": "عرض {count} من {total} رابطًا.",
    "groupJoiner.imported": "تم استيراد {count} رابطًا.",
    "groupJoiner.importEmpty": "لم يتم العثور على روابط في هذا الملف.",
    "groupJoiner.added": "تمت إضافة {count} رابطًا.",
    "groupJoiner.duplicates": "تم تجاهل {count} رابطًا مكررًا.",
    "groupJoiner.invalidDelays": "تحقق من قيم التأخير: يجب أن تكون القيمة النهائية أكبر من أو تساوي قيمة البداية.",
    "groupJoiner.invalidEvery": "التوقف بعد كل عدد من المجموعات يجب أن يكون بين 1 و86400.",
    "groupJoiner.invalidDelay": "يجب أن تكون قيم التأخير أرقامًا صحيحة بين 0 و86400 ثانية.",
    "groupJoiner.waitingReconnect": "انقطع اتصال واتساب. في انتظار إعادة الاتصال…",
    "groupJoiner.started": "بدأ الانضمام.",
    "groupJoiner.resumed": "تم استئناف الانضمام.",
    "groupJoiner.pausedToast": "تم الإيقاف المؤقت.",
    "groupJoiner.stoppedToast": "تم إيقاف الانضمام.",
    "groupJoiner.finished": "انتهى. تم الانضمام إلى {success} وفشل {failed}.",
    "groupJoiner.clearConfirmTitle": "مسح القائمة؟",
    "groupJoiner.clearConfirmBody": "سيؤدي هذا إلى حذف جميع الروابط والسجل والنتائج.",
    "groupJoiner.cleared": "تم مسح قائمة المجموعات.",
    "groupJoiner.stopFirst": "أوقف التشغيل الحالي قبل تغيير القائمة."
  });

  const POLL_INTERVAL_MS = 1200;
  const MAX_ROWS = 400;

  const state = {
    snapshot: null,
    timer: null,
    pasteText: "",
    delays: { pauseEvery: 10, pauseFrom: 10, pauseTo: 20, waitFrom: 4, waitTo: 8 }
  };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function gjNormalizeDigits(value) {
    return String(value == null ? "" : value)
      .replace(/[\u0660-\u0669]/g, (digit) => String(digit.charCodeAt(0) - 0x0660))
      .replace(/[\u06F0-\u06F9]/g, (digit) => String(digit.charCodeAt(0) - 0x06F0))
      .replace(/\u066B/g, ".")
      .replace(/[\u200E\u200F\u061C]/g, "")
      .replace(/[\u202A-\u202E]/g, "");
  }

  function gjNumber(value) {
    const text = gjNormalizeDigits(value).trim().replace(/(\d)[,\u066C](?=\d{3}\b)/g, "$1");
    if (!text || !/^-?\d+$/.test(text)) return null;
    const number = parseInt(text, 10);
    return isFinite(number) ? number : null;
  }

  function ensureStyle() {
    if (document.getElementById("group-joiner-style")) return;
    const style = document.createElement("style");
    style.id = "group-joiner-style";
    style.textContent = [
      ".gj-columns { display: grid; grid-template-columns: minmax(0, 1.25fr) minmax(0, 1fr); gap: 16px; align-items: start; }",
      "@media (max-width: 1100px) { .gj-columns { grid-template-columns: 1fr; } }",
      ".gj-progress-head { display: flex; align-items: center; justify-content: space-between; gap: 10px; margin-bottom: 8px; }",
      ".gj-bar { height: 10px; border-radius: 999px; background: var(--surface-strong); overflow: hidden; }",
      ".gj-bar span { display: block; height: 100%; width: 0; background: linear-gradient(90deg, var(--brand), var(--whatsapp-accent)); transition: width .35s var(--ease); }",
      ".gj-badge { display: inline-flex; align-items: center; gap: 5px; padding: 3px 9px; border-radius: 999px; font-size: 10.5px; font-weight: 650; background: var(--surface-strong); color: var(--muted); white-space: nowrap; }",
      ".gj-badge.joining, .gj-badge.run { background: var(--brand-soft); color: var(--brand-ink); }",
      ".gj-badge.success { background: var(--success-soft); color: var(--success); }",
      ".gj-badge.failed, .gj-badge.invalid { background: var(--danger-soft); color: var(--danger); }",
      ".gj-dot { width: 6px; height: 6px; border-radius: 50%; background: currentColor; }",
      ".gj-delays { display: grid; grid-template-columns: 1fr; gap: 12px; }",
      "@media (max-width: 700px) { .gj-delays { grid-template-columns: 1fr; } }",
      ".gj-delay-row { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }",
      ".gj-delay-row input { width: 84px; }",
      ".gj-delay-row span { color: var(--muted); font-size: 12px; }",
      ".gj-reason { margin-top: 3px; max-width: 280px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: var(--subtle); font-size: 10.5px; }"
    ].join("\n");
    document.head.appendChild(style);
  }

  function snapshot() {
    return state.snapshot || {
      running: false,
      paused: false,
      pausedManual: false,
      waitingForConnection: false,
      pauseReason: "",
      stopping: false,
      current: "",
      error: "",
      total: 0,
      done: 0,
      success: 0,
      failed: 0,
      invalid: 0,
      percent: 0,
      items: [],
      itemsTruncated: false,
      log: [],
      logTruncated: false
    };
  }

  function statusKey(s) {
    if (s.running && s.paused) return "groupJoiner.status.paused";
    if (s.running) return "groupJoiner.status.running";
    if (Number(s.total) > 0 && Number(s.done) >= Number(s.total)) return "groupJoiner.status.done";
    if (Number(s.done) > 0) return "groupJoiner.status.stopped";
    return "groupJoiner.status.idle";
  }

  function statusBadge(status) {
    const map = {
      queued: ["groupJoiner.statusQueued", "queued"],
      joining: ["groupJoiner.statusJoining", "joining"],
      success: ["groupJoiner.statusSuccess", "success"],
      failed: ["groupJoiner.statusFailed", "failed"],
      invalid: ["groupJoiner.statusInvalid", "invalid"]
    };
    const entry = map[status] || map.queued;
    return `<span class="gj-badge ${entry[1]}"><span class="gj-dot"></span>${esc(t(entry[0]))}</span>`;
  }

  function itemsTable(s) {
    const items = Array.isArray(s.items) ? s.items : [];
    if (!items.length) {
      return `<div class="empty-inline">${esc(t("groupJoiner.noLinks"))}</div>`;
    }
    const visible = items.slice(0, MAX_ROWS);
    const footer = s.itemsTruncated || items.length > MAX_ROWS
      ? `<div class="table-footer"><span>${esc(t("groupJoiner.showing", { count: num(visible.length), total: num(s.total || items.length) }))}</span></div>`
      : "";
    return `<div class="table-wrap">
      <table>
        <colgroup><col style="width:56px"><col><col style="width:150px"></colgroup>
        <thead><tr><th>${esc(t("groupJoiner.colNo"))}</th><th>${esc(t("groupJoiner.colLink"))}</th><th>${esc(t("groupJoiner.colStatus"))}</th></tr></thead>
        <tbody>${visible.map((item) => `<tr>
          <td class="muted">${num(item.index)}</td>
          <td class="mono" dir="ltr">${esc(item.link)}</td>
          <td>${statusBadge(item.status)}${item.reason ? `<div class="gj-reason" title="${esc(item.reason)}">${esc(item.reason)}</div>` : ""}</td>
        </tr>`).join("")}</tbody>
      </table>
      ${footer}
    </div>`;
  }

  function linksCard() {
    const s = snapshot();
    return `<div class="section-head" style="margin-top:0">
        <div><h2>${esc(t("groupJoiner.linksTitle"))}</h2><p id="gj-links-count">${esc(t("groupJoiner.linksCount", { count: num(s.total) }))}</p></div>
        <div class="toolbar-right">
          <button class="button secondary" data-action="group-joiner-import">${icon("upload")}${esc(t("groupJoiner.import"))}</button>
          <button class="button ghost" id="gj-clear" data-action="group-joiner-clear" ${s.items && s.items.length && !s.running ? "" : "disabled"}>${icon("trash")}${esc(t("groupJoiner.clear"))}</button>
        </div>
      </div>
      <label class="field"><span>${esc(t("groupJoiner.pasteTitle"))}</span>
        <textarea id="gj-paste" class="paste-area" rows="4" placeholder="${esc(t("groupJoiner.pastePlaceholder"))}" spellcheck="false"></textarea>
      </label>
      <div class="toolbar mt-12" style="margin-bottom:12px">
        <div class="toolbar-left"><span class="paste-hint">${esc(t("groupJoiner.pasteHint"))}</span></div>
        <div class="toolbar-right"><button class="button primary" data-action="group-joiner-add">${icon("plus")}${esc(t("groupJoiner.add"))}</button></div>
      </div>
      <div id="gj-links-table">${itemsTable(s)}</div>`;
  }

  function delaysCard() {
    const d = state.delays;
    const input = (id, key, value) => `<input id="${id}" type="text" inputmode="numeric" dir="ltr" data-gj-delay="${key}" data-pace="${key}" value="${esc(value)}">`;
    return `<div class="section-head" style="margin-top:0">
        <div><h2>${esc(t("groupJoiner.delaysTitle"))}</h2><p>${esc(t("groupJoiner.delaysHint"))}</p></div>
      </div>
      <div class="gj-delays" data-pace-normal='{"pauseEvery":10,"pauseFrom":10,"pauseTo":20,"waitFrom":4,"waitTo":8}' data-pace-gap="${esc(t("groupJoiner.paceGap"))}" data-pace-unit="${esc(t("groupJoiner.paceUnit"))}">
        <label class="field"><span>${esc(t("groupJoiner.delayEvery"))}</span>
          <div class="gj-delay-row">${input("gj-delay-every", "pauseEvery", d.pauseEvery)}<span>${esc(t("groupJoiner.groups"))}</span></div>
        </label>
        <label class="field"><span>${esc(t("groupJoiner.delayPauseFrom"))}</span>
          <div class="gj-delay-row">
            ${input("gj-delay-pause-from", "pauseFrom", d.pauseFrom)}
            <span>${esc(t("groupJoiner.to"))}</span>
            ${input("gj-delay-pause-to", "pauseTo", d.pauseTo)}
            <span>${esc(t("groupJoiner.secondsAfterEvery"))}</span>
          </div>
        </label>
        <label class="field"><span>${esc(t("groupJoiner.waitFrom"))}</span>
          <div class="gj-delay-row">
            ${input("gj-delay-wait-from", "waitFrom", d.waitFrom)}
            <span>${esc(t("groupJoiner.waitTo"))}</span>
            ${input("gj-delay-wait-to", "waitTo", d.waitTo)}
            <span>${esc(t("groupJoiner.secondsBetween"))}</span>
          </div>
        </label>
      </div>`;
  }

  function runCard() {
    const s = snapshot();
    const percent = Math.max(0, Math.min(100, Number(s.percent) || 0));
    const statusText = s.stopping ? t("groupJoiner.stopping") : t(statusKey(s));
    const waiting = !!(s.running && s.waitingForConnection);
    const pausedManual = !!(s.running && s.pausedManual);
    const reason = s.pauseReason || (waiting ? t("groupJoiner.waitingReconnect") : "");
    return `<div class="card pad">
      <div class="section-head" style="margin-top:0">
        <div><h2>${esc(t("groupJoiner.runTitle"))}</h2><p>${esc(t("groupJoiner.runHint"))}</p></div>
        <span class="gj-badge run">${esc(statusText)}</span>
      </div>
      <div class="gj-progress-head">
        <span class="text-xs muted">${esc(t("groupJoiner.progress", { done: num(s.done), total: num(s.total) }))}</span>
        <span class="text-xs subtle">${num(percent)}%</span>
      </div>
      <div class="gj-bar"><span style="width:${percent}%"></span></div>
      ${s.current ? `<p class="paste-hint mono mt-8">${esc(s.current)}</p>` : ""}
      ${reason ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(reason)}</span></div>` : ""}
      ${s.error ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(s.error)}</span></div>` : ""}
      <div class="toolbar mt-12">
        <div class="toolbar-left">
          <button class="button primary" id="gj-start" data-action="group-joiner-start" ${s.running && !pausedManual ? "disabled" : ""}>${icon("play")}${esc(t(pausedManual ? "groupJoiner.resume" : "groupJoiner.start"))}</button>
          <button class="button secondary" id="gj-pause" data-action="group-joiner-pause" ${s.running && !pausedManual && !waiting ? "" : "disabled"}>${icon("pause")}${esc(t("groupJoiner.pause"))}</button>
          <button class="button danger" id="gj-stop" data-action="group-joiner-stop" ${s.running ? "" : "disabled"}>${icon("x")}${esc(t("groupJoiner.stop"))}</button>
        </div>
      </div>
      <p class="text-xs subtle mt-8">${esc(t("groupJoiner.connectedHint"))}</p>
    </div>`;
  }

  function logCard() {
    const s = snapshot();
    const rows = Array.isArray(s.log) ? s.log : [];
    const body = rows.length
      ? `<div class="table-wrap">
          <table>
            <colgroup><col style="width:70px"><col style="width:60px"><col><col style="width:130px"><col style="width:26%"></colgroup>
            <thead><tr><th>${esc(t("groupJoiner.colTime"))}</th><th>${esc(t("groupJoiner.colNo"))}</th><th>${esc(t("groupJoiner.colLink"))}</th><th>${esc(t("groupJoiner.colStatus"))}</th><th>${esc(t("groupJoiner.colReason"))}</th></tr></thead>
            <tbody>${rows.map((line) => `<tr>
              <td class="muted">${esc(line.time)}</td>
              <td class="muted">${num(line.number)}</td>
              <td class="mono" dir="ltr">${esc(line.link)}</td>
              <td>${statusBadge(line.status)}</td>
              <td class="muted">${esc(line.reason || "—")}</td>
            </tr>`).join("")}</tbody>
          </table>
        </div>`
      : `<div class="empty-inline">${esc(t("groupJoiner.logEmpty"))}</div>`;
    return `<div class="card">
      <div class="card-header"><div><h2>${esc(t("groupJoiner.logTitle"))}</h2><p>${esc(t("groupJoiner.logHint"))}</p></div><span class="badge">${num(rows.length)}</span></div>
      <div class="card-body">${body}</div>
    </div>`;
  }

  function renderPage() {
    ensureStyle();
    return `<div class="page" id="gj-root">
      ${ui.header("groupJoiner.title", "groupJoiner.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("groupJoiner.back"))}</button>
        <button class="button secondary" data-action="group-joiner-open">${icon("qr")}${esc(t("groupJoiner.open"))}</button>`)}
      <div class="gj-columns">
        <div class="card pad">${linksCard()}</div>
        <div class="card pad">${delaysCard()}</div>
      </div>
      <div class="mt-12" id="gj-run">${runCard()}</div>
      <div class="mt-12" id="gj-log">${logCard()}</div>
    </div>`;
  }

  function applySnapshot(data) {
    if (!data) return;
    const snap = data.state && typeof data.state === "object" ? data.state : (data.snapshot && typeof data.snapshot === "object" ? data.snapshot : data);
    if (!snap || typeof snap !== "object" || (snap.running === undefined && snap.total === undefined)) return;
    state.snapshot = snap;
    const count = document.getElementById("gj-links-count");
    if (count) count.textContent = t("groupJoiner.linksCount", { count: num(snap.total) });
    const links = document.getElementById("gj-links-table");
    if (links) links.innerHTML = itemsTable(snap);
    const run = document.getElementById("gj-run");
    if (run) run.innerHTML = runCard();
    const log = document.getElementById("gj-log");
    if (log) log.innerHTML = logCard();
    const clear = document.getElementById("gj-clear");
    if (clear) clear.disabled = !(snap.items && snap.items.length) || !!snap.running;
  }

  function clearPoll() {
    if (state.timer) {
      clearInterval(state.timer);
      state.timer = null;
    }
  }

  function startPoll() {
    clearPoll();
    state.timer = setInterval(() => {
      if (!document.getElementById("gj-run")) {
        clearPoll();
        return;
      }
      ui.bridge.send("group-joiner.state", {}, 20000)
        .then((data) => {
          applySnapshot(data);
          if (!snapshot().running) {
            clearPoll();
            const s = snapshot();
            if (s.error) ui.toast(s.error, "error");
            else if (s.total > 0 && s.done >= s.total) ui.toast(t("groupJoiner.finished", { success: num(s.success), failed: num(s.failed) }), s.failed ? "warning" : "success");
            else if (s.total > 0) ui.toast(t("groupJoiner.stoppedToast"), "info");
          }
        })
        .catch(() => clearPoll());
    }, POLL_INTERVAL_MS);
  }

  function bind() {
    ensureStyle();
    clearPoll();
    const textarea = document.getElementById("gj-paste");
    if (textarea) {
      textarea.value = state.pasteText;
      textarea.addEventListener("input", () => { state.pasteText = textarea.value; });
    }
    document.querySelectorAll("[data-gj-delay]").forEach((input) => {
      const key = input.getAttribute("data-gj-delay");
      if (state.delays[key] != null) input.value = String(state.delays[key]);
      input.addEventListener("input", () => {
        state.delays[key] = input.value;
      });
    });
    ui.bridge.send("group-joiner.state", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        if (snapshot().running) startPoll();
      })
      .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function importLinks() {
    ui.bridge.send("group-joiner.import", {}, 600000)
      .then((data) => {
        if (!data || data.cancelled) return;
        applySnapshot(data);
        ui.toast(data.added
          ? t("groupJoiner.imported", { count: num(data.added) })
          : t("groupJoiner.importEmpty"), data.added ? "success" : "warning");
      })
      .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function addLinks() {
    const textarea = document.getElementById("gj-paste");
    const text = (textarea ? textarea.value : state.pasteText || "").trim();
    if (!text) {
      ui.toast(t("groupJoiner.noLinks"), "warning");
      return;
    }
    ui.bridge.send("group-joiner.paste", { text: text }, 60000)
      .then((data) => {
        applySnapshot(data);
        state.pasteText = "";
        if (textarea) textarea.value = "";
        if (!data || !data.added) {
          ui.toast(t("groupJoiner.noLinks"), "warning");
          return;
        }
        ui.toast(t("groupJoiner.added", { count: num(data.added) }), "success");
        if (data.duplicates) ui.toast(t("groupJoiner.duplicates", { count: num(data.duplicates) }), "info");
      })
      .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function startJoining() {
    const read = (id, min) => {
      const element = document.getElementById(id);
      const value = gjNumber(element ? element.value : "");
      if (value === null || value < min || value > 86400) return null;
      return value;
    };
    const pauseEvery = read("gj-delay-every", 1);
    if (pauseEvery === null) {
      ui.toast(t("groupJoiner.invalidEvery"), "warning");
      return;
    }
    const pauseFrom = read("gj-delay-pause-from", 0);
    const pauseTo = read("gj-delay-pause-to", 0);
    const waitFrom = read("gj-delay-wait-from", 0);
    const waitTo = read("gj-delay-wait-to", 0);
    if (pauseFrom === null || pauseTo === null || waitFrom === null || waitTo === null) {
      ui.toast(t("groupJoiner.invalidDelay"), "warning");
      return;
    }
    const delays = { pauseEvery, pauseFrom, pauseTo, waitFrom, waitTo };
    if (delays.pauseTo < delays.pauseFrom || delays.waitTo < delays.waitFrom) {
      ui.toast(t("groupJoiner.invalidDelays"), "warning");
      return;
    }
    state.delays = delays;
    ui.bridge.send("group-joiner.start", delays, 60000)
      .then((data) => {
        applySnapshot(data);
        ui.toast(t(data && data.resumed ? "groupJoiner.resumed" : "groupJoiner.started"), "info");
        startPoll();
      })
      .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function pauseJoining() {
    ui.bridge.send("group-joiner.pause", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        ui.toast(t(data && data.paused ? "groupJoiner.pausedToast" : "groupJoiner.resumed"), "info");
        if (snapshot().running) startPoll();
      })
      .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function stopJoining() {
    ui.bridge.send("group-joiner.stop", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        ui.toast(t("groupJoiner.stoppedToast"), "info");
        startPoll();
      })
      .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  function clearList() {
    const s = snapshot();
    if (s.running) {
      ui.toast(t("groupJoiner.stopFirst"), "warning");
      return;
    }
    ui.showModal(t("groupJoiner.clearConfirmTitle"), t("groupJoiner.clearConfirmBody"), [
      { label: t("modal.cancel") },
      {
        label: t("groupJoiner.clear"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("group-joiner.clear", {}, 30000)
            .then((data) => {
              applySnapshot(data);
              ui.toast(t("groupJoiner.cleared"), "success");
            })
            .catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
        }
      }
    ]);
  }

  function openBrowser() {
    ui.bridge.send("open-whatsapp", {}).catch((error) => ui.toast(window.YAJES.ui.plainError(error && error.message), "error"));
  }

  window.YAJES.registerToolPage("group-joiner", {
    titleKey: "groupJoiner.title",
    render: renderPage,
    bind: bind,
    actions: {
      "group-joiner-open": openBrowser,
      "group-joiner-import": importLinks,
      "group-joiner-add": addLinks,
      "group-joiner-start": startJoining,
      "group-joiner-pause": pauseJoining,
      "group-joiner-stop": stopJoining,
      "group-joiner-clear": clearList
    }
  });
})();
