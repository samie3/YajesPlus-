(function () {
  "use strict";

  const ui = window.YAJES.ui;
  const i18n = window.YAJES.i18n;

  i18n.add("en", {
    "addMembers.title": "Add Members in Bulk",
    "addMembers.subtitle": "Import phone numbers and add them to one of your WhatsApp groups with a safe random delay.",
    "addMembers.connection": "WhatsApp connection",
    "addMembers.connectionBody": "This tool works through the shared embedded browser. Connect WhatsApp before loading your groups.",
    "addMembers.connected": "Connected",
    "addMembers.notConnected": "Not connected",
    "addMembers.openWhatsapp": "Open WhatsApp",
    "addMembers.groups": "Target group",
    "addMembers.groupsBody": "Only groups owned by the connected account can receive new members.",
    "addMembers.loadGroups": "Load groups",
    "addMembers.groupsLoaded": "Loaded {count} groups",
    "addMembers.groupLabel": "Group",
    "addMembers.chooseGroup": "Choose a group",
    "addMembers.noGroups": "No groups found. Make sure this WhatsApp account owns at least one group.",
    "addMembers.numbers": "Phone numbers",
    "addMembers.numbersBody": "Import an Excel file or paste numbers. Saudi numbers are normalized automatically (05… → 9665…), and a header row is skipped.",
    "addMembers.importExcel": "Import Excel",
    "addMembers.imported": "Imported {added} numbers ({duplicates} duplicates skipped)",
    "addMembers.importInvalid": "{invalid} invalid rows skipped",
    "addMembers.paste": "Paste numbers",
    "addMembers.pasteTitle": "Paste phone numbers",
    "addMembers.pasteBody": "One number per line. Commas, semicolons and tabs also work.",
    "addMembers.pasteLabel": "Phone numbers",
    "addMembers.pastePlaceholder": "0551234567\n+966 55 765 4321\n966501234567",
    "addMembers.pasteAction": "Add numbers",
    "addMembers.pasteEmpty": "Paste at least one number.",
    "addMembers.pasted": "Added {added} numbers ({duplicates} duplicates, {invalid} invalid skipped)",
    "addMembers.numbersCount": "{count} numbers ready",
    "addMembers.noNumbers": "No numbers imported yet.",
    "addMembers.delays": "Delay settings",
    "addMembers.delaysBody": "Random waits keep the account safe. All values are in seconds.",
    "addMembers.waitFrom": "Wait from",
    "addMembers.waitTo": "Wait to",
    "addMembers.checkEvery": "Pause after (numbers)",
    "addMembers.pauseFrom": "Pause from",
    "addMembers.pauseTo": "Pause to",
    "addMembers.invite": "Send the group invite link when a member cannot be added",
    "addMembers.start": "Start",
    "addMembers.pause": "Pause",
    "addMembers.resume": "Resume",
    "addMembers.stop": "Stop",
    "addMembers.clear": "Clear",
    "addMembers.started": "Run started",
    "addMembers.progress": "Progress",
    "addMembers.processed": "{done} of {total}",
    "addMembers.remaining": "{count} remaining",
    "addMembers.status.idle": "Ready",
    "addMembers.status.running": "Running",
    "addMembers.status.paused": "Paused",
    "addMembers.status.disconnected": "Waiting for WhatsApp…",
    "addMembers.status.stopping": "Stopping…",
    "addMembers.status.finished": "Finished",
    "addMembers.status.stopped": "Stopped",
    "addMembers.status.failed": "Failed",
    "addMembers.added": "Added",
    "addMembers.already": "Already in group",
    "addMembers.invalid": "Invalid number",
    "addMembers.failed": "Failed",
    "addMembers.total": "Total",
    "addMembers.skipped": "Skipped",
    "addMembers.breakdown": "Already in group: {already} · Invalid: {invalid} · Remaining: {remaining}",
    "addMembers.autoResume": "Resume automatically after WhatsApp reconnects",
    "addMembers.log": "Log",
    "addMembers.logEmpty": "Results appear here while the run is going.",
    "addMembers.colNumber": "Number",
    "addMembers.colStatus": "Status",
    "addMembers.colMessage": "Message",
    "addMembers.clearTitle": "Clear the imported numbers?",
    "addMembers.clearBody": "This removes the imported numbers and the current log. It cannot be undone.",
    "addMembers.groupRequired": "Choose a target group first.",
    "addMembers.numbersRequired": "Import at least one number first.",
    "addMembers.genericError": "Something went wrong."
  });

  i18n.add("ar", {
    "addMembers.title": "إضافة الأعضاء دفعة واحدة",
    "addMembers.subtitle": "استورد أرقام الهاتف وأضفها إلى إحدى مجموعات واتساب بفاصل زمني عشوائي آمن.",
    "addMembers.connection": "اتصال واتساب",
    "addMembers.connectionBody": "تعمل هذه الأداة عبر المتصفح المدمج المشترك. اربط واتساب قبل تحميل المجموعات.",
    "addMembers.connected": "متصل",
    "addMembers.notConnected": "غير متصل",
    "addMembers.openWhatsapp": "فتح واتساب",
    "addMembers.groups": "المجموعة المستهدفة",
    "addMembers.groupsBody": "تستقبل المجموعات المملوكة للحساب المتصل الأعضاء الجدد فقط.",
    "addMembers.loadGroups": "تحميل المجموعات",
    "addMembers.groupsLoaded": "تم تحميل {count} من المجموعات",
    "addMembers.groupLabel": "المجموعة",
    "addMembers.chooseGroup": "اختر مجموعة",
    "addMembers.noGroups": "لا توجد مجموعات. تأكد أن حساب واتساب يملك مجموعة واحدة على الأقل.",
    "addMembers.numbers": "أرقام الهاتف",
    "addMembers.numbersBody": "استورد ملف Excel أو الصق الأرقام. تُوحَّد الأرقام السعودية تلقائيًا (05… ← 9665…) ويُتخطى صف العنوان.",
    "addMembers.importExcel": "استيراد Excel",
    "addMembers.imported": "تم استيراد {added} رقمًا (تم تخطي {duplicates} مكررًا)",
    "addMembers.importInvalid": "تم تخطي {invalid} صفًا غير صالح",
    "addMembers.paste": "لصق الأرقام",
    "addMembers.pasteTitle": "لصق أرقام الهاتف",
    "addMembers.pasteBody": "رقم واحد في كل سطر. تدعم الفواصل والفواصل المنقوطة وعلامات الجدولة أيضًا.",
    "addMembers.pasteLabel": "أرقام الهاتف",
    "addMembers.pastePlaceholder": "0551234567\n+966 55 765 4321\n966501234567",
    "addMembers.pasteAction": "إضافة الأرقام",
    "addMembers.pasteEmpty": "الصق رقمًا واحدًا على الأقل.",
    "addMembers.pasted": "تمت إضافة {added} رقمًا ({duplicates} مكررًا و{invalid} غير صالح تم تخطيه)",
    "addMembers.numbersCount": "{count} رقمًا جاهزًا",
    "addMembers.noNumbers": "لم يتم استيراد أي أرقام بعد.",
    "addMembers.delays": "إعدادات التأخير",
    "addMembers.delaysBody": "الفترات العشوائية تحافظ على أمان الحساب. جميع القيم بالثواني.",
    "addMembers.waitFrom": "الانتظار من",
    "addMembers.waitTo": "إلى",
    "addMembers.checkEvery": "التوقف بعد (رقمًا)",
    "addMembers.pauseFrom": "التوقف من",
    "addMembers.pauseTo": "إلى",
    "addMembers.invite": "إرسال رابط دعوة المجموعة عند تعذّر إضافة العضو",
    "addMembers.start": "بدء",
    "addMembers.pause": "إيقاف مؤقت",
    "addMembers.resume": "متابعة",
    "addMembers.stop": "إيقاف",
    "addMembers.clear": "مسح",
    "addMembers.started": "بدأ التشغيل",
    "addMembers.progress": "التقدم",
    "addMembers.processed": "{done} من {total}",
    "addMembers.remaining": "متبقي {count}",
    "addMembers.status.idle": "جاهز",
    "addMembers.status.running": "قيد التشغيل",
    "addMembers.status.paused": "متوقف مؤقتًا",
    "addMembers.status.disconnected": "بانتظار واتساب…",
    "addMembers.status.stopping": "جارٍ الإيقاف…",
    "addMembers.status.finished": "اكتمل",
    "addMembers.status.stopped": "أُوقف",
    "addMembers.status.failed": "فشل",
    "addMembers.added": "تمت الإضافة",
    "addMembers.already": "موجود في المجموعة",
    "addMembers.invalid": "رقم غير صالح",
    "addMembers.failed": "فشل",
    "addMembers.total": "الإجمالي",
    "addMembers.skipped": "تم تخطيه",
    "addMembers.breakdown": "موجود في المجموعة: {already} · غير صالح: {invalid} · متبقي: {remaining}",
    "addMembers.autoResume": "المتابعة تلقائيًا بعد إعادة اتصال واتساب",
    "addMembers.log": "السجل",
    "addMembers.logEmpty": "تظهر النتائج هنا أثناء التشغيل.",
    "addMembers.colNumber": "الرقم",
    "addMembers.colStatus": "الحالة",
    "addMembers.colMessage": "الرسالة",
    "addMembers.clearTitle": "مسح الأرقام المستوردة؟",
    "addMembers.clearBody": "سيؤدي هذا إلى حذف الأرقام المستوردة والسجل الحالي، ولا يمكن التراجع عنه.",
    "addMembers.groupRequired": "اختر المجموعة المستهدفة أولًا.",
    "addMembers.numbersRequired": "استورد رقمًا واحدًا على الأقل أولًا.",
    "addMembers.genericError": "حدث خطأ ما."
  });

  const st = {
    snapshot: null,
    groups: [],
    busy: false,
    loadingGroups: false,
    loadingState: false,
    polling: false,
    pollErrorShown: false,
    timer: null,
    form: {
      groupId: "",
      delayFrom: 4,
      delayTo: 8,
      checkEvery: 10,
      pauseFrom: 10,
      pauseTo: 20,
      invite: true,
      autoResume: true
    }
  };

  let lastGroupsKey = "";
  let lastNumbersKey = "";

  // The tool page is re-created on every navigation; keep the imported numbers,
  // group list and per-number log so nothing disappears when the user leaves the page.
  const CACHE_KEY = "yajes.add-members.v1";

  function saveCache() {
    try {
      sessionStorage.setItem(CACHE_KEY, JSON.stringify({ snapshot: st.snapshot, groups: st.groups, form: st.form }));
    } catch (_) {
      /* storage can be full or disabled; the backend still keeps the real state */
    }
  }

  function loadCache() {
    try {
      const raw = sessionStorage.getItem(CACHE_KEY);
      if (!raw) return false;
      const cached = JSON.parse(raw);
      if (!cached || typeof cached !== "object") return false;
      if (!st.snapshot && cached.snapshot) st.snapshot = cached.snapshot;
      if (!st.groups.length && Array.isArray(cached.groups)) st.groups = cached.groups;
      if (cached.form && typeof cached.form === "object") Object.assign(st.form, cached.form);
      return true;
    } catch (_) {
      return false;
    }
  }

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function ensureStyle() {
    if (document.getElementById("add-members-style")) return;
    const style = document.createElement("style");
    style.id = "add-members-style";
    style.textContent = `
      .add-members-grid { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); gap: 16px; }
      .add-members-delay-grid { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 10px; }
      .add-members-progress { height: 10px; border-radius: 999px; background: var(--surface-soft, #eef1f4); overflow: hidden; }
      .add-members-progress > span { display: block; height: 100%; width: 0; border-radius: inherit; background: var(--brand); transition: width 220ms ease; }
      .add-members-log-wrap { max-height: 420px; overflow: auto; }
      .add-members-log-wrap table { table-layout: fixed; }
      .add-members-num-wrap { max-height: 190px; overflow: auto; margin-top: 8px; border: 1px solid var(--line); border-radius: 8px; }
      .add-members-num-wrap table { width: 100%; border-collapse: collapse; }
      .add-members-num-wrap th, .add-members-num-wrap td { padding: 5px 9px; text-align: start; border-bottom: 1px solid var(--line); font-size: 11.5px; }
      .add-members-num-wrap th { position: sticky; top: 0; background: var(--surface); font-weight: 600; color: var(--muted); }
      .add-members-num-wrap tr:last-child td { border-bottom: 0; }
      .add-members-numbers summary { cursor: pointer; }
      .add-members-switch { display: flex; align-items: center; gap: 9px; color: var(--muted); font-size: 12px; }
      .add-members-breakdown { display: flex; flex-wrap: wrap; gap: 6px 14px; margin-top: 6px; }
      .add-members-progress.is-waiting > span { background: var(--warning, #dc6803); }
      @media (max-width: 900px) {
        .add-members-grid, .add-members-delay-grid { grid-template-columns: 1fr; }
      }
    `;
    document.head.appendChild(style);
  }

  ensureStyle();

  function percent(snapshot) {
    const value = Number(snapshot && snapshot.percent);
    return Math.max(0, Math.min(100, isNaN(value) ? 0 : value));
  }

  function statusLabel(snapshot) {
    const status = (snapshot && snapshot.status) || "idle";
    if (status === "disconnected" || (snapshot && snapshot.autoPaused && snapshot.paused)) {
      return t("addMembers.status.disconnected");
    }
    if (snapshot && snapshot.paused) return t("addMembers.status.paused");
    return t("addMembers.status." + status);
  }

  function statusBadgeClass(snapshot) {
    const status = (snapshot && snapshot.status) || "idle";
    if (status === "failed") return "danger";
    if (status === "running" || status === "finished") return "default";
    return "proxy";
  }

  function processedLabel(snapshot) {
    return t("addMembers.processed", {
      done: ui.num((snapshot && snapshot.processed) || 0),
      total: ui.num((snapshot && snapshot.total) || 0)
    });
  }

  function remainingLabel(snapshot) {
    return t("addMembers.remaining", { count: ui.num((snapshot && snapshot.remaining) || 0) });
  }

  function breakdownLabel(snapshot) {
    return t("addMembers.breakdown", {
      already: ui.num((snapshot && snapshot.already) || 0),
      invalid: ui.num((snapshot && snapshot.invalid) || 0),
      remaining: ui.num((snapshot && snapshot.remaining) || 0)
    });
  }

  function statCard(iconName, label, value, id) {
    return `<div class="stat">
      <div class="stat-top"><span>${esc(label)}</span><span class="stat-icon">${ui.icon(iconName)}</span></div>
      <div class="stat-value" id="${id}">${ui.num(value || 0)}</div>
    </div>`;
  }

  function statsHtml(snapshot) {
    const value = snapshot || {};
    const skipped = (Number(value.already) || 0) + (Number(value.invalid) || 0);
    return statCard("layers", t("addMembers.total"), value.total, "add-members-stat-total")
      + statCard("check", t("addMembers.added"), value.added, "add-members-stat-added")
      + statCard("x", t("addMembers.failed"), value.failed, "add-members-stat-failed")
      + statCard("clock", t("addMembers.skipped"), skipped, "add-members-stat-skipped");
  }

  function numbersHtml(snapshot) {
    const total = Number(snapshot && snapshot.total) || 0;
    if (!total) return `<div class="empty-inline">${esc(t("addMembers.noNumbers"))}</div>`;
    const numbers = Array.isArray(snapshot.numbers) ? snapshot.numbers : [];
    const rows = numbers.map(function (number, index) {
      return `<tr><td class="muted">${index + 1}</td><td class="mono">${esc(number)}</td></tr>`;
    }).join("");
    return `<details class="add-members-numbers">
      <summary class="muted text-xs">${esc(t("addMembers.numbersCount", { count: ui.num(total) }))}</summary>
      <div class="add-members-num-wrap">
        <table>
          <thead><tr><th style="width:52px">#</th><th>${esc(t("addMembers.colNumber"))}</th></tr></thead>
          <tbody>${rows}${total > numbers.length ? `<tr><td class="muted">…</td><td class="muted">${ui.num(total - numbers.length)} +</td></tr>` : ""}</tbody>
        </table>
      </div>
    </details>`;
  }

  function entryStatusLabel(status) {
    const key = "addMembers." + status;
    const label = t(key);
    return label === key ? (status || "") : label;
  }

  function entryBadgeClass(status) {
    if (status === "added") return "default";
    if (status === "failed") return "danger";
    return "proxy";
  }

  function logHtml(snapshot) {
    const entries = Array.isArray(snapshot && snapshot.log) ? snapshot.log.slice(-100).reverse() : [];
    if (!entries.length) {
      return `<tr><td colspan="3"><div class="empty-inline">${esc(t("addMembers.logEmpty"))}</div></td></tr>`;
    }
    return entries.map(function (entry) {
      return `<tr>
        <td class="mono">${esc(entry.number || "")}</td>
        <td><span class="badge ${entryBadgeClass(entry.status)}">${esc(entryStatusLabel(entry.status))}</span></td>
        <td class="muted">${esc(entry.message || "")}</td>
      </tr>`;
    }).join("");
  }

  function groupOptions(snapshot) {
    const selected = st.form.groupId || "";
    let html = `<option value="">${esc(t("addMembers.chooseGroup"))}</option>`;
    const seen = {};
    st.groups.forEach(function (group) {
      if (!group || !group.id) return;
      seen[group.id] = true;
      html += `<option value="${esc(group.id)}"${group.id === selected ? " selected" : ""}>${esc(group.name || group.id)}</option>`;
    });
    if (selected && !seen[selected]) {
      const name = (snapshot && snapshot.groupName) || selected;
      html += `<option value="${esc(selected)}" selected>${esc(name)}</option>`;
    }
    return html;
  }

  function renderGroupOptions(force) {
    const select = document.getElementById("add-members-group");
    if (!select) return;
    const snapshot = st.snapshot || {};
    const key = st.groups.map(function (group) { return group.id; }).join("|") + "#" + (st.form.groupId || "") + "#" + (snapshot.groupName || "");
    if (!force && key === lastGroupsKey) return;
    lastGroupsKey = key;
    select.innerHTML = groupOptions(snapshot);
  }

  function render() {
    const snapshot = st.snapshot || {};
    const connected = !!(ui.state() && ui.state().connected);
    return `<div class="page" id="add-members-page">
      ${ui.header("addMembers.title", "addMembers.subtitle", `
        <button class="button secondary" data-action="add-members-open">${ui.icon("qr")}${esc(t("addMembers.openWhatsapp"))}</button>
        <button class="button primary" id="add-members-groups" data-action="add-members-groups">${ui.icon("refresh")}${esc(t("addMembers.loadGroups"))}</button>
      `)}
      <div class="stat-grid" id="add-members-stats">${statsHtml(snapshot)}</div>
      <div class="card pad mb-16">
        <div class="toolbar" style="margin-bottom:8px">
          <div class="toolbar-left">
            <strong>${esc(t("addMembers.progress"))}</strong>
            <span class="badge ${statusBadgeClass(snapshot)}" id="add-members-status">${esc(statusLabel(snapshot))}</span>
          </div>
          <div class="toolbar-right">
            <span class="muted text-xs" id="add-members-progress-count">${esc(processedLabel(snapshot))}</span>
          </div>
        </div>
        <div class="add-members-progress${snapshot.status === "disconnected" ? " is-waiting" : ""}" id="add-members-progress" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${percent(snapshot)}">
          <span id="add-members-progress-bar" style="width:${percent(snapshot)}%"></span>
        </div>
        <div class="toolbar mt-8" style="margin-bottom:0">
          <span class="muted text-xs" id="add-members-remaining">${esc(remainingLabel(snapshot))}</span>
          <span class="mono" id="add-members-progress-label">${percent(snapshot)}%</span>
        </div>
        <div class="muted text-xs add-members-breakdown" id="add-members-breakdown">${esc(breakdownLabel(snapshot))}</div>
        <div class="notice warning mt-8" id="add-members-error" style="display:none">${ui.icon("alert")}<span id="add-members-error-text"></span></div>
      </div>
      <div class="add-members-grid">
        <div class="card pad">
          <div class="toolbar">
            <div>
              <h2 style="margin:0;font-size:14px">${esc(t("addMembers.connection"))}</h2>
              <p class="muted text-xs" style="margin:3px 0 0">${esc(t("addMembers.connectionBody"))}</p>
            </div>
            <span class="badge ${connected ? "default" : "proxy"}" id="add-members-connection">${esc(connected ? t("addMembers.connected") : t("addMembers.notConnected"))}</span>
          </div>
          <div class="field">
            <label for="add-members-group">${esc(t("addMembers.groupLabel"))}</label>
            <select class="select" id="add-members-group" data-field="groupId">${groupOptions(snapshot)}</select>
          </div>
          <p class="muted text-xs mt-8">${esc(t("addMembers.groupsBody"))}</p>
          <label class="add-members-switch mt-12">
            <span class="switch"><input type="checkbox" data-field="autoResume"${st.form.autoResume ? " checked" : ""}><span></span></span>
            <span>${esc(t("addMembers.autoResume"))}</span>
          </label>
        </div>
        <div class="card pad">
          <div class="toolbar">
            <div>
              <h2 style="margin:0;font-size:14px">${esc(t("addMembers.numbers"))}</h2>
              <p class="muted text-xs" style="margin:3px 0 0">${esc(t("addMembers.numbersBody"))}</p>
            </div>
            <div class="toolbar-right">
              <button class="button secondary" id="add-members-paste" data-action="add-members-paste">${ui.icon("paste")}${esc(t("addMembers.paste"))}</button>
              <button class="button secondary" id="add-members-import" data-action="add-members-import">${ui.icon("upload")}${esc(t("addMembers.importExcel"))}</button>
            </div>
          </div>
          <div id="add-members-numbers">${numbersHtml(snapshot)}</div>
        </div>
      </div>
      <div class="card pad mt-16">
        <div class="toolbar">
          <div>
            <h2 style="margin:0;font-size:14px">${esc(t("addMembers.delays"))}</h2>
            <p class="muted text-xs" style="margin:3px 0 0">${esc(t("addMembers.delaysBody"))}</p>
          </div>
          <label class="add-members-switch">
            <span class="switch"><input type="checkbox" data-field="invite"${st.form.invite ? " checked" : ""}><span></span></span>
            <span>${esc(t("addMembers.invite"))}</span>
          </label>
        </div>
        <div class="add-members-delay-grid">
          ${fieldHtml("delayFrom", "addMembers.waitFrom", 0, 86400)}
          ${fieldHtml("delayTo", "addMembers.waitTo", 0, 86400)}
          ${fieldHtml("checkEvery", "addMembers.checkEvery", 1, 100000)}
          ${fieldHtml("pauseFrom", "addMembers.pauseFrom", 0, 86400)}
          ${fieldHtml("pauseTo", "addMembers.pauseTo", 0, 86400)}
        </div>
        <div class="toolbar mt-12" style="margin-bottom:0">
          <div class="toolbar-left">
            <button class="button primary" id="add-members-start" data-action="add-members-start">${ui.icon("play")}${esc(t("addMembers.start"))}</button>
            <button class="button secondary" id="add-members-pause" data-action="add-members-pause">${ui.icon("pause")}${esc(t("addMembers.pause"))}</button>
            <button class="button danger" id="add-members-stop" data-action="add-members-stop">${ui.icon("x")}${esc(t("addMembers.stop"))}</button>
          </div>
          <button class="button ghost" id="add-members-clear" data-action="add-members-clear">${ui.icon("trash")}${esc(t("addMembers.clear"))}</button>
        </div>
      </div>
      <div class="card mt-16">
        <div class="card-header"><div><h2>${esc(t("addMembers.log"))}</h2></div></div>
        <div class="table-wrap add-members-log-wrap">
          <table>
            <thead><tr>
              <th style="width:34%">${esc(t("addMembers.colNumber"))}</th>
              <th style="width:22%">${esc(t("addMembers.colStatus"))}</th>
              <th>${esc(t("addMembers.colMessage"))}</th>
            </tr></thead>
            <tbody id="add-members-log-body">${logHtml(snapshot)}</tbody>
          </table>
        </div>
      </div>
    </div>`;
  }

  function fieldHtml(field, labelKey, min, max) {
    return `<div class="field">
      <label for="add-members-${field}">${esc(t(labelKey))}</label>
      <input id="add-members-${field}" data-field="${field}" type="number" min="${min}" max="${max}" value="${esc(st.form[field])}">
    </div>`;
  }

  function setText(id, value) {
    const element = document.getElementById(id);
    if (element) element.textContent = value;
  }

  function setHtml(id, value) {
    const element = document.getElementById(id);
    if (element) element.innerHTML = value;
  }

  function setDisabled(id, disabled) {
    const element = document.getElementById(id);
    if (element) element.disabled = !!disabled;
  }

  function selectedGroup() {
    const select = document.getElementById("add-members-group");
    return select ? select.value : (st.form.groupId || "");
  }

  function syncControls() {
    const snapshot = st.snapshot || {};
    const running = !!snapshot.running;
    const busy = st.busy || st.loadingGroups;
    const connected = !!(ui.state() && ui.state().connected);
    setDisabled("add-members-import", busy || running);
    setDisabled("add-members-paste", busy || running);
    setDisabled("add-members-groups", busy || !connected);
    setDisabled("add-members-start", busy || running || !connected || !(Number(snapshot.total) > 0) || !selectedGroup());
    setDisabled("add-members-pause", busy || !running || snapshot.status === "stopping");
    setDisabled("add-members-stop", busy || !running);
    setDisabled("add-members-clear", busy || running || !(Number(snapshot.total) > 0));
    const pause = document.getElementById("add-members-pause");
    if (pause) {
      pause.innerHTML = ui.icon(snapshot.paused ? "play" : "pause") + esc(t(snapshot.paused ? "addMembers.resume" : "addMembers.pause"));
    }
  }

  function patch() {
    const snapshot = st.snapshot || {};
    const logWrap = document.querySelector(".add-members-log-wrap");
    const logScrollTop = logWrap ? logWrap.scrollTop : 0;
    setHtml("add-members-stats", statsHtml(snapshot));
    setText("add-members-status", statusLabel(snapshot));
    const status = document.getElementById("add-members-status");
    if (status) status.className = "badge " + statusBadgeClass(snapshot);
    setText("add-members-progress-count", processedLabel(snapshot));
    setText("add-members-remaining", remainingLabel(snapshot));
    setText("add-members-progress-label", percent(snapshot) + "%");
    setText("add-members-breakdown", breakdownLabel(snapshot));
    const bar = document.getElementById("add-members-progress-bar");
    if (bar) bar.style.width = percent(snapshot) + "%";
    const progress = bar && bar.parentNode;
    if (progress) {
      progress.setAttribute("aria-valuenow", String(percent(snapshot)));
      progress.className = "add-members-progress" + (snapshot.status === "disconnected" ? " is-waiting" : "");
    }
    const error = document.getElementById("add-members-error");
    if (error) {
      setText("add-members-error-text", snapshot.lastError || "");
      error.style.display = snapshot.lastError ? "" : "none";
    }
    const numbersKey = (Number(snapshot.total) || 0) + ":" + (Array.isArray(snapshot.numbers) ? snapshot.numbers.join(",") : "");
    if (numbersKey !== lastNumbersKey) {
      lastNumbersKey = numbersKey;
      setHtml("add-members-numbers", numbersHtml(snapshot));
    }
    setHtml("add-members-log-body", logHtml(snapshot));
    if (logWrap) logWrap.scrollTop = logScrollTop;
    const connection = document.getElementById("add-members-connection");
    if (connection) {
      const connected = !!(ui.state() && ui.state().connected);
      connection.textContent = connected ? t("addMembers.connected") : t("addMembers.notConnected");
      connection.className = "badge " + (connected ? "default" : "proxy");
    }
    renderGroupOptions(false);
    syncControls();
    saveCache();
  }

  function isActive(snapshot) {
    return !!(snapshot && (snapshot.running || ["running", "paused", "disconnected", "stopping"].indexOf(snapshot.status) >= 0));
  }

  function ensurePolling() {
    if (isActive(st.snapshot)) {
      if (!st.timer) st.timer = setInterval(pollOnce, 1200);
    } else if (st.timer) {
      clearInterval(st.timer);
      st.timer = null;
    }
  }

  function pollOnce() {
    if (!document.getElementById("add-members-page")) {
      clearInterval(st.timer);
      st.timer = null;
      return;
    }
    if (st.polling) return;
    st.polling = true;
    ui.bridge.send("add-members.state", {}, 30000).then(function (data) {
      st.snapshot = data;
      st.pollErrorShown = false;
      patch();
      if (!isActive(data)) {
        clearInterval(st.timer);
        st.timer = null;
      }
    }).catch(function (error) {
      // A single failed poll must not stop the live updates of a running job.
      if (isActive(st.snapshot)) {
        if (!st.pollErrorShown) {
          st.pollErrorShown = true;
          ui.toast(error.message || t("addMembers.genericError"), "error");
        }
      } else {
        clearInterval(st.timer);
        st.timer = null;
      }
    }).then(function () {
      st.polling = false;
    });
  }

  function loadState() {
    if (st.loadingState) return;
    st.loadingState = true;
    ui.bridge.send("add-members.state", {}, 30000).then(function (data) {
      st.snapshot = data;
      patch();
      ensurePolling();
    }).catch(function (error) {
      ui.toast(error.message || t("addMembers.genericError"), "error");
    }).then(function () {
      st.loadingState = false;
    });
  }

  function syncFormFromDom() {
    const page = document.getElementById("add-members-page");
    if (!page) return;
    page.querySelectorAll("[data-field]").forEach(function (element) {
      const field = element.getAttribute("data-field");
      st.form[field] = element.type === "checkbox" ? element.checked : element.value;
    });
  }

  function syncFormToDom() {
    const page = document.getElementById("add-members-page");
    if (!page) return;
    page.querySelectorAll("[data-field]").forEach(function (element) {
      const field = element.getAttribute("data-field");
      if (!(field in st.form) || element.tagName === "SELECT") return;
      if (element.type === "checkbox") element.checked = !!st.form[field];
      else element.value = st.form[field];
    });
  }

  function intValue(value, fallback) {
    const parsed = parseInt(value, 10);
    return isNaN(parsed) ? fallback : Math.max(0, parsed);
  }

  function openWhatsApp() {
    ui.bridge.send("open-whatsapp", {}).catch(function (error) {
      ui.toast(error.message || t("addMembers.genericError"), "error");
    });
  }

  function loadGroups() {
    if (st.loadingGroups) return;
    st.loadingGroups = true;
    syncControls();
    ui.bridge.send("add-members.groups", {}, 180000).then(function (data) {
      st.groups = Array.isArray(data.groups) ? data.groups : [];
      if (st.groups.length) {
        // With a single owned group there is nothing to choose: preselect it.
        const known = st.groups.some(function (group) { return group && group.id === st.form.groupId; });
        if (!known) st.form.groupId = st.groups[0].id || "";
        ui.toast(t("addMembers.groupsLoaded", { count: ui.num(st.groups.length) }), "success");
      } else {
        ui.toast(t("addMembers.noGroups"), "warning");
      }
      renderGroupOptions(true);
      syncControls();
      saveCache();
    }).catch(function (error) {
      ui.toast(error.message || t("addMembers.genericError"), "error");
    }).then(function () {
      st.loadingGroups = false;
      syncControls();
    });
  }

  function importNumbers() {
    if (st.busy) return;
    st.busy = true;
    syncControls();
    ui.bridge.send("add-members.import", {}, 120000).then(function (data) {
      if (data.cancelled) return;
      st.snapshot = data.snapshot || st.snapshot;
      lastNumbersKey = "";
      patch();
      let message = t("addMembers.imported", {
        added: ui.num(data.added || 0),
        duplicates: ui.num(data.duplicates || 0)
      });
      if (Number(data.invalid) > 0) {
        message += " " + t("addMembers.importInvalid", { invalid: ui.num(data.invalid) });
      }
      ui.toast(message, Number(data.added) > 0 ? "success" : "warning");
    }).catch(function (error) {
      ui.toast(error.message || t("addMembers.genericError"), "error");
    }).then(function () {
      st.busy = false;
      syncControls();
    });
  }

  function openPaste() {
    const body = ui.showModal(t("addMembers.pasteTitle"), t("addMembers.pasteBody"), [
      { label: t("common.cancel") },
      {
        label: t("addMembers.pasteAction"),
        kind: "primary",
        onClick: function () {
          const area = document.getElementById("add-members-paste-text");
          const text = area ? area.value : "";
          if (!text.trim()) {
            ui.toast(t("addMembers.pasteEmpty"), "warning");
            return false;
          }
          ui.bridge.send("add-members.paste", { text: text }, 60000).then(function (data) {
            st.snapshot = data.snapshot || st.snapshot;
            lastNumbersKey = "";
            patch();
            ui.toast(t("addMembers.pasted", {
              added: ui.num(data.added || 0),
              duplicates: ui.num(data.duplicates || 0),
              invalid: ui.num(data.invalid || 0)
            }), Number(data.added) > 0 ? "success" : "warning");
          }).catch(function (error) {
            ui.toast(error.message || t("addMembers.genericError"), "error");
          });
        }
      }
    ]);
    body.innerHTML = `<label class="field"><span>${esc(t("addMembers.pasteLabel"))}</span><textarea id="add-members-paste-text" class="paste-area" rows="8" placeholder="${esc(t("addMembers.pastePlaceholder"))}" spellcheck="false"></textarea></label>`;
    const area = document.getElementById("add-members-paste-text");
    if (area) area.focus();
  }

  function startRun() {
    syncFormFromDom();
    const groupId = selectedGroup();
    if (!groupId) {
      ui.toast(t("addMembers.groupRequired"), "warning");
      return;
    }
    if (!(st.snapshot && Number(st.snapshot.total) > 0)) {
      ui.toast(t("addMembers.numbersRequired"), "warning");
      return;
    }
    if (st.busy) return;
    st.busy = true;
    syncControls();
    const payload = {
      groupId: groupId,
      delay: { from: intValue(st.form.delayFrom, 4), to: intValue(st.form.delayTo, 8) },
      checkEvery: { every: Math.max(1, intValue(st.form.checkEvery, 10)), from: intValue(st.form.pauseFrom, 10), to: intValue(st.form.pauseTo, 20) },
      invite: !!st.form.invite,
      autoResume: !!st.form.autoResume
    };
    ui.bridge.send("add-members.start", payload, 60000).then(function (data) {
      st.snapshot = data.snapshot || st.snapshot;
      patch();
      ensurePolling();
      ui.toast(t("addMembers.started"), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("addMembers.genericError"), "error");
    }).then(function () {
      st.busy = false;
      syncControls();
    });
  }

  function updateRun(command) {
    if (st.busy) return;
    st.busy = true;
    syncControls();
    ui.bridge.send(command, {}, 30000).then(function (data) {
      st.snapshot = data;
      patch();
      ensurePolling();
    }).catch(function (error) {
      ui.toast(error.message || t("addMembers.genericError"), "error");
    }).then(function () {
      st.busy = false;
      syncControls();
    });
  }

  function confirmClear() {
    ui.showModal(t("addMembers.clearTitle"), t("addMembers.clearBody"), [
      { label: t("common.cancel") },
      {
        label: t("common.clear"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("add-members.clear", {}, 30000).then(function (data) {
            st.snapshot = data;
            lastNumbersKey = "";
            patch();
          }).catch(function (error) {
            ui.toast(error.message || t("addMembers.genericError"), "error");
          });
        }
      }
    ]);
  }

  function onFieldChange(event) {
    const target = event.target;
    const field = target && target.getAttribute ? target.getAttribute("data-field") : null;
    if (!field) return;
    st.form[field] = target.type === "checkbox" ? target.checked : target.value;
    if (field === "autoResume" && event.type === "change") {
      // Applies to the run that is already going, not only to the next one.
      ui.bridge.send("add-members.auto-resume", { enabled: !!st.form.autoResume }, 15000).then(function (data) {
        st.snapshot = data;
        patch();
      }).catch(function (error) {
        ui.toast(error.message || t("addMembers.genericError"), "error");
      });
    }
    syncControls();
    saveCache();
  }

  window.YAJES.registerToolPage("add-members", {
    titleKey: "addMembers.title",
    render: render,
    bind: function () {
      loadCache();
      syncFormToDom();
      const page = document.getElementById("add-members-page");
      if (page) {
        page.addEventListener("input", onFieldChange);
        page.addEventListener("change", onFieldChange);
      }
      lastNumbersKey = "";
      patch();
      renderGroupOptions(true);
      syncControls();
      loadState();
    },
    actions: {
      "add-members-open": openWhatsApp,
      "add-members-groups": loadGroups,
      "add-members-import": importNumbers,
      "add-members-paste": openPaste,
      "add-members-start": startRun,
      "add-members-pause": function () { updateRun("add-members.pause"); },
      "add-members-stop": function () { updateRun("add-members.stop"); },
      "add-members-clear": confirmClear
    }
  });
})();
