/* Google Contacts Sync: pull from WhatsApp, import Google CSV, export, and push to the contact grid. */
(function () {
  "use strict";

  const YAJES = window.YAJES;
  const ui = YAJES.ui;
  const t = ui.t;
  const esc = ui.esc;
  const icon = ui.icon;
  const num = ui.num;
  const bridge = ui.bridge;

  YAJES.i18n.add("en", {
    "googleSync.title": "Google Contacts Sync",
    "googleSync.subtitle": "Pull WhatsApp contacts, import a Google Contacts CSV, then export or send them to your contact list.",
    "googleSync.back": "Tools",
    "googleSync.refresh": "Refresh",
    "googleSync.busy": "Working…",
    "googleSync.loading": "Loading the saved state…",
    "googleSync.loadRetry": "The saved state could not be loaded. Click Refresh to try again.",
    "googleSync.source.whatsapp": "WhatsApp",
    "googleSync.source.csv": "CSV file",
    "googleSync.source.paste": "Pasted CSV",
    "googleSync.source.cache": "Cache",
    "googleSync.source.unknown": "—",
    "googleSync.pull.title": "Pull from WhatsApp",
    "googleSync.pull.desc": "Read the contacts saved in the connected WhatsApp session. This replaces the staged list.",
    "googleSync.pull.action": "Pull contacts",
    "googleSync.pull.done": "Pulled {count} contact(s).",
    "googleSync.pull.empty": "WhatsApp returned no contacts. Open WhatsApp, make sure it is connected, then try again.",
    "googleSync.pull.count": "{count} from WhatsApp",
    "googleSync.pull.duplicates": "{count} duplicate(s)",
    "googleSync.pull.skipped": "{count} skipped",
    "googleSync.pull.preview": "Last pull",
    "googleSync.pull.previewEmpty": "Pull from WhatsApp to see a preview here.",
    "googleSync.import.title": "Import Google CSV",
    "googleSync.import.desc": "Choose a Google Contacts CSV or the app's own 31-column export. Rows are added to the staged list.",
    "googleSync.import.pick": "Choose CSV file",
    "googleSync.import.pasteLabel": "Paste Google CSV",
    "googleSync.import.pastePlaceholder": "Paste the CSV text here, including the header row.",
    "googleSync.import.pasteAction": "Import pasted CSV",
    "googleSync.import.hint": "Headers are case-insensitive. Quoted commas and line breaks are supported.",
    "googleSync.import.emptyPaste": "Paste CSV text first.",
    "googleSync.import.added": "{count} added",
    "googleSync.import.skipped": "{count} skipped",
    "googleSync.import.duplicates": "{count} duplicates",
    "googleSync.import.preview": "Last import",
    "googleSync.import.previewEmpty": "Import a CSV to see a preview here.",
    "googleSync.import.none": "No new rows were added.",
    "googleSync.import.truncated": "Only the first 100,000 staged rows were kept.",
    "googleSync.export.title": "Export",
    "googleSync.export.desc": "Save the staged rows as a Google Contacts CSV or a vCard file.",
    "googleSync.export.google": "Google CSV",
    "googleSync.export.vcard": "vCard (.vcf)",
    "googleSync.export.selected": "{count} selected",
    "googleSync.export.selectAll": "Select all shown",
    "googleSync.export.selectNone": "Clear selection",
    "googleSync.export.toggleRow": "Include this row in the vCard export",
    "googleSync.export.hint": "vCard exports the selected rows. If none are selected, all staged rows are exported.",
    "googleSync.export.done": "Saved {count} contact(s) to {path}",
    "googleSync.export.empty": "Pull or import contacts before exporting.",
    "googleSync.push.title": "Send to Contacts",
    "googleSync.push.desc": "Add the staged rows to the main contact grid. Numbers already in the grid are skipped.",
    "googleSync.push.action": "Send to Contacts",
    "googleSync.push.done": "Added {count} contact(s) to the grid.",
    "googleSync.push.none": "No new numbers were added.",
    "googleSync.push.result": "{added} added · {duplicates} duplicates · {skipped} skipped · {count} in contacts",
    "googleSync.push.empty": "There is nothing to send. Pull or import contacts first.",
    "googleSync.push.staged": "Staged",
    "googleSync.push.inContacts": "In contacts",
    "googleSync.push.rows": "row(s) ready",
    "googleSync.push.gridRows": "row(s) in the grid",
    "googleSync.cache.title": "Cache",
    "googleSync.cache.desc": "Pulled and imported rows are saved here so they survive restarts.",
    "googleSync.cache.file": "File",
    "googleSync.cache.rowsLabel": "Rows",
    "googleSync.cache.source": "Last source",
    "googleSync.cache.updated": "Last update",
    "googleSync.cache.error": "The cache could not be saved: {message}",
    "googleSync.cache.clear": "Clear cache",
    "googleSync.clear.title": "Clear staged contacts?",
    "googleSync.clear.body": "This removes the staged rows and the local cache file. Contacts already sent to the grid are not affected.",
    "googleSync.clear.action": "Clear",
    "googleSync.clear.done": "Staged contacts cleared.",
    "googleSync.clear.partial": "Staged contacts cleared, but the cache file could not be removed.",
    "googleSync.table.index": "#",
    "googleSync.table.number": "Number",
    "googleSync.table.name": "Name",
    "googleSync.table.organization": "Organization",
    "googleSync.table.email": "Email",
    "googleSync.table.showing": "Showing the first {count} rows.",
    "googleSync.table.empty": "No staged contacts yet.",
    "googleSync.table.emptyBody": "Pull from WhatsApp or import a CSV to fill this list."
  });

  YAJES.i18n.add("ar", {
    "googleSync.title": "مزامنة جهات Google",
    "googleSync.subtitle": "اسحب جهات واتساب، واستورد ملف Google Contacts، ثم صدّرها أو أرسلها إلى قائمة جهات الاتصال.",
    "googleSync.back": "الأدوات",
    "googleSync.refresh": "تحديث",
    "googleSync.busy": "جارٍ العمل…",
    "googleSync.loading": "جارٍ تحميل الحالة المحفوظة…",
    "googleSync.loadRetry": "تعذر تحميل الحالة المحفوظة. اضغط تحديث للمحاولة مرة أخرى.",
    "googleSync.source.whatsapp": "واتساب",
    "googleSync.source.csv": "ملف CSV",
    "googleSync.source.paste": "CSV ملصق",
    "googleSync.source.cache": "ذاكرة مؤقتة",
    "googleSync.source.unknown": "—",
    "googleSync.pull.title": "السحب من واتساب",
    "googleSync.pull.desc": "اقرأ جهات الاتصال المحفوظة في جلسة واتساب المتصلة. سيستبدل هذا قائمة الصفوف المجهزة.",
    "googleSync.pull.action": "سحب الجهات",
    "googleSync.pull.done": "تم سحب {count} جهة.",
    "googleSync.pull.empty": "لم يُرجع واتساب أي جهات. افتح واتساب وتأكد من الاتصال ثم أعد المحاولة.",
    "googleSync.pull.count": "{count} من واتساب",
    "googleSync.pull.duplicates": "{count} مكرر",
    "googleSync.pull.skipped": "{count} متجاهل",
    "googleSync.pull.preview": "آخر سحب",
    "googleSync.pull.previewEmpty": "اسحب من واتساب لعرض المعاينة هنا.",
    "googleSync.import.title": "استيراد Google CSV",
    "googleSync.import.desc": "اختر ملف Google Contacts أو ملف التصدير ذي 31 عمودًا الخاص بالتطبيق. تُضاف الصفوف إلى القائمة المجهزة.",
    "googleSync.import.pick": "اختيار ملف CSV",
    "googleSync.import.pasteLabel": "لصق Google CSV",
    "googleSync.import.pastePlaceholder": "الصق نص CSV هنا مع صف العناوين.",
    "googleSync.import.pasteAction": "استيراد النص الملصق",
    "googleSync.import.hint": "العناوين غير حساسة لحالة الأحرف. تُدعم الفواصل والأسطر داخل الحقول المقتبسة.",
    "googleSync.import.emptyPaste": "الصق نص CSV أولًا.",
    "googleSync.import.added": "أُضيف {count}",
    "googleSync.import.skipped": "{count} متجاهل",
    "googleSync.import.duplicates": "{count} مكرر",
    "googleSync.import.preview": "آخر استيراد",
    "googleSync.import.previewEmpty": "استورد ملف CSV لعرض المعاينة هنا.",
    "googleSync.import.none": "لم تتم إضافة أي صف جديد.",
    "googleSync.import.truncated": "تم الاحتفاظ بأول 100,000 صف مجهز فقط.",
    "googleSync.export.title": "التصدير",
    "googleSync.export.desc": "احفظ الصفوف المجهزة كملف Google Contacts أو vCard.",
    "googleSync.export.google": "Google CSV",
    "googleSync.export.vcard": "vCard (.vcf)",
    "googleSync.export.selected": "المحدد: {count}",
    "googleSync.export.selectAll": "تحديد كل المعروض",
    "googleSync.export.selectNone": "إلغاء التحديد",
    "googleSync.export.toggleRow": "تضمين هذا الصف في تصدير vCard",
    "googleSync.export.hint": "يصدّر vCard الصفوف المحددة. إذا لم تحدد شيئًا، تُصدَّر كل الصفوف المجهزة.",
    "googleSync.export.done": "تم حفظ {count} جهة في {path}",
    "googleSync.export.empty": "اسحب أو استورد جهات قبل التصدير.",
    "googleSync.push.title": "إرسال إلى جهات الاتصال",
    "googleSync.push.desc": "أضف الصفوف المجهزة إلى جدول جهات الاتصال الرئيسي. تُتجاهل الأرقام الموجودة مسبقًا.",
    "googleSync.push.action": "إرسال إلى جهات الاتصال",
    "googleSync.push.done": "تمت إضافة {count} جهة إلى الجدول.",
    "googleSync.push.none": "لم تُضف أرقام جديدة.",
    "googleSync.push.result": "{added} مضاف · {duplicates} مكرر · {skipped} متجاهل · {count} في جهات الاتصال",
    "googleSync.push.empty": "لا يوجد ما يُرسل. اسحب أو استورد جهات أولًا.",
    "googleSync.push.staged": "في القائمة",
    "googleSync.push.inContacts": "في جهات الاتصال",
    "googleSync.push.rows": "صف جاهز",
    "googleSync.push.gridRows": "صف في الجدول",
    "googleSync.cache.title": "الذاكرة المؤقتة",
    "googleSync.cache.desc": "تُحفظ الصفوف المسحوبة والمستوردة هنا لتبقى بعد إعادة التشغيل.",
    "googleSync.cache.file": "الملف",
    "googleSync.cache.rowsLabel": "الصفوف",
    "googleSync.cache.source": "آخر مصدر",
    "googleSync.cache.updated": "آخر تحديث",
    "googleSync.cache.error": "تعذر حفظ الذاكرة المؤقتة: {message}",
    "googleSync.cache.clear": "مسح الذاكرة المؤقتة",
    "googleSync.clear.title": "مسح الصفوف المجهزة؟",
    "googleSync.clear.body": "سيُحذف الصفوف المجهزة وملف الذاكرة المؤقتة. لن تتأثر جهات الاتصال التي أُرسلت إلى الجدول.",
    "googleSync.clear.action": "مسح",
    "googleSync.clear.done": "تم مسح الصفوف المجهزة.",
    "googleSync.clear.partial": "تم مسح الصفوف المجهزة، لكن تعذر حذف ملف الذاكرة المؤقتة.",
    "googleSync.table.index": "#",
    "googleSync.table.number": "الرقم",
    "googleSync.table.name": "الاسم",
    "googleSync.table.organization": "المؤسسة",
    "googleSync.table.email": "البريد",
    "googleSync.table.showing": "تُعرض أول {count} صفًا.",
    "googleSync.table.empty": "لا توجد جهات مجهزة بعد.",
    "googleSync.table.emptyBody": "اسحب من واتساب أو استورد CSV لملء هذه القائمة."
  });

  const ROUTE = "google-sync";
  const STYLE_ID = "google-sync-style";
  const PREVIEW_LIMIT = 30;
  const STAGE_LIMIT = 200;

  const state = {
    loaded: false,
    loading: false,
    busy: false,
    count: 0,
    source: "",
    updatedAt: "",
    cachePath: "",
    cacheFile: "google-sync.json",
    cacheError: "",
    preview: [],
    pull: null,
    importResult: null,
    push: null,
    selected: new Set(),
    autoPullAttempted: false
  };

  let draft = "";
  let loadAttempted = false;

  if (!document.getElementById(STYLE_ID)) {
    const style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = `
      .gs-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 16px; }
      .gs-main { display: grid; grid-template-columns: minmax(0, 1.5fr) minmax(0, 1fr); gap: 16px; margin-top: 16px; }
      .gs-side { display: flex; flex-direction: column; gap: 16px; }
      .gs-scroll { max-height: 320px; overflow: auto; }
      .gs-index { width: 44px; text-align: center; color: var(--muted); font-size: 11px; }
      .gs-check { width: 40px; text-align: center; }
      .gs-check input { width: 16px; height: 16px; cursor: pointer; accent-color: var(--brand); }
      .gs-num { direction: ltr; unicode-bidi: isolate; white-space: nowrap; }
      .gs-email { max-width: 180px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
      .gs-chip-row { display: flex; flex-wrap: wrap; gap: 6px; margin: 0 0 10px; }
      .gs-chip { display: inline-flex; align-items: center; gap: 5px; max-width: 100%; padding: 4px 9px; border: 1px solid var(--line); border-radius: 999px; background: var(--surface-soft); color: var(--ink-soft); font-size: 11.5px; }
      .gs-chip .icon { width: 14px; height: 14px; }
      .gs-chip.good { background: var(--success-soft); border-color: #abefc6; color: var(--success); }
      .gs-chip.warn { background: var(--warning-soft); border-color: #fedf89; color: var(--warning); }
      .gs-chip.bad { background: var(--danger-soft); border-color: #f4c7c3; color: var(--danger); }
      .gs-busy { display: flex; align-items: center; gap: 9px; margin: 0 0 16px; padding: 9px 12px; border: 1px solid var(--line); border-radius: 10px; background: var(--surface-soft); color: var(--ink-soft); font-size: 12px; }
      .gs-busy i { display: inline-block; flex: 0 0 14px; width: 14px; height: 14px; border: 2px solid var(--line); border-top-color: var(--brand); border-radius: 50%; animation: gs-spin 800ms linear infinite; }
      .gs-paste { min-height: 120px; resize: vertical; }
      .gs-toolbar { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; margin-bottom: 8px; }
      .gs-selection { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; margin: 4px 0 10px; }
      .gs-selection label { display: flex; align-items: center; gap: 6px; font-size: 12px; color: var(--ink-soft); cursor: pointer; }
      .gs-selection input { width: 15px; height: 15px; accent-color: var(--brand); cursor: pointer; }
      .gs-count { margin-inline-start: auto; font-size: 11.5px; color: var(--muted); }
      .gs-cache { display: flex; flex-direction: column; gap: 6px; margin: 10px 0 0; font-size: 11.5px; color: var(--ink-soft); }
      .gs-cache-row { display: flex; align-items: center; justify-content: space-between; gap: 10px; }
      .gs-cache-row > span:first-child { color: var(--muted); }
      .gs-path { direction: ltr; unicode-bidi: isolate; word-break: break-all; }
      .gs-result { margin-top: 10px; font-size: 11.5px; color: var(--muted); line-height: 1.5; }
      @keyframes gs-spin { to { transform: rotate(360deg); } }
      @media (max-width: 1050px) { .gs-grid, .gs-main { grid-template-columns: minmax(0, 1fr); } }
    `;
    document.head.appendChild(style);
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function isCurrentRoute() {
    return currentRoute() === ROUTE;
  }

  function contactGridCount() {
    const app = ui.state();
    return app && app.counts ? Number(app.counts.contacts) || 0 : 0;
  }

  function sourceLabel() {
    if (!state.source) return t("googleSync.source.unknown");
    const key = "googleSync.source." + state.source;
    const label = t(key);
    return label === key ? state.source : label;
  }

  function applyState(next) {
    if (!next || typeof next !== "object") return;
    const source = next.snapshot && typeof next.snapshot === "object"
      ? next.snapshot
      : (next.state && typeof next.state === "object" ? next.state : next);
    if (typeof source.count === "number") {
      const count = Number(source.count) || 0;
      if (count !== state.count) state.selected.clear();
      state.count = count;
    }
    if (typeof source.source === "string") state.source = source.source;
    if (typeof source.updatedAt === "string") state.updatedAt = source.updatedAt;
    if (typeof source.cachePath === "string") state.cachePath = source.cachePath;
    if (typeof source.cacheFile === "string" && source.cacheFile) state.cacheFile = source.cacheFile;
    if (typeof source.cacheError === "string") state.cacheError = source.cacheError;
    if (Array.isArray(source.preview)) state.preview = source.preview.slice(0, STAGE_LIMIT);
    if (state.selected.size) {
      state.selected.forEach(function (index) {
        if (index < 0 || index >= state.preview.length) state.selected.delete(index);
      });
    }
    state.loaded = true;
  }

  function loadState() {
    if (state.loading || state.busy) return;
    state.loading = true;
    loadAttempted = true;
    bridge.send("google-sync.state", {}, 60000).then(function (data) {
      if (!state.busy) applyState(data);
      if (state.count > 0 && !state.pull && state.preview.length) {
        state.pull = {
          count: state.count,
          duplicates: 0,
          skipped: 0,
          truncated: false,
          preview: state.preview.slice(0, 20)
        };
      }
      if (!state.busy && state.count === 0 && !state.autoPullAttempted && isCurrentRoute()) {
        state.autoPullAttempted = true;
        setTimeout(function () { if (isCurrentRoute() && !state.busy) pull(); }, 350);
      }
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    }).finally(function () {
      state.loading = false;
      if (isCurrentRoute()) ui.render();
    });
  }

  function run(type, payload, timeout, onData) {
    if (state.busy) return;
    state.busy = true;
    ui.render();
    bridge.send(type, payload || {}, timeout || 120000).then(function (data) {
      if (onData) onData(data || {});
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    }).finally(function () {
      state.busy = false;
      if (isCurrentRoute()) ui.render();
    });
  }

  function chip(iconName, label, kind) {
    return `<span class="gs-chip ${kind || ""}">${icon(iconName)}<span>${esc(label)}</span></span>`;
  }

  function previewTable(rows, emptyText) {
    const list = (Array.isArray(rows) ? rows : []).slice(0, PREVIEW_LIMIT);
    if (!list.length) return `<div class="empty-inline">${esc(emptyText)}</div>`;
    const body = list.map(function (row, index) {
      return `<tr>
        <td class="gs-index">${num(index + 1)}</td>
        <td class="mono"><span class="gs-num">${esc(row.number || "")}</span></td>
        <td>${esc(row.name || "")}</td>
        <td>${esc(row.organization || "")}</td>
      </tr>`;
    }).join("");
    return `<div class="table-wrap gs-scroll"><table>
      <thead><tr><th class="gs-index">${esc(t("googleSync.table.index"))}</th><th>${esc(t("googleSync.table.number"))}</th><th>${esc(t("googleSync.table.name"))}</th><th>${esc(t("googleSync.table.organization"))}</th></tr></thead>
      <tbody>${body}</tbody>
    </table></div>`;
  }

  function stageTable() {
    if (!state.loaded) return `<div class="empty-inline">${esc(t(state.loading || !loadAttempted ? "googleSync.loading" : "googleSync.loadRetry"))}</div>`;
    const rows = Array.isArray(state.preview) ? state.preview : [];
    if (!rows.length) {
      return ui.emptyState("contacts", t("googleSync.table.empty"), t("googleSync.table.emptyBody"), "");
    }
    const allSelected = rows.every(function (row, index) { return state.selected.has(index); });
    const body = rows.map(function (row, index) {
      return `<tr>
        <td class="gs-check"><input type="checkbox" data-gs-index="${index}" ${state.selected.has(index) ? "checked" : ""} ${state.busy ? "disabled" : ""} aria-label="${esc(t("googleSync.export.toggleRow"))}"></td>
        <td class="gs-index">${num(index + 1)}</td>
        <td class="mono"><span class="gs-num">${esc(row.number || "")}</span></td>
        <td>${esc(row.name || "")}</td>
        <td>${esc(row.organization || "")}</td>
        <td class="gs-email" title="${esc(row.email || "")}">${esc(row.email || "")}</td>
      </tr>`;
    }).join("");
    return `<div class="table-wrap gs-scroll"><table>
      <thead><tr>
        <th class="gs-check"><input type="checkbox" id="gs-select-all" ${allSelected ? "checked" : ""} ${state.busy ? "disabled" : ""} aria-label="${esc(t("googleSync.export.selectAll"))}"></th>
        <th class="gs-index">${esc(t("googleSync.table.index"))}</th>
        <th>${esc(t("googleSync.table.number"))}</th>
        <th>${esc(t("googleSync.table.name"))}</th>
        <th>${esc(t("googleSync.table.organization"))}</th>
        <th>${esc(t("googleSync.table.email"))}</th>
      </tr></thead>
      <tbody>${body}</tbody>
    </table></div>
    ${state.count > rows.length ? `<p class="paste-hint">${esc(t("googleSync.table.showing", { count: num(rows.length) }))}</p>` : ""}`;
  }

  function pullCard() {
    const busy = state.busy;
    const pull = state.pull;
    let result = `<div class="empty-inline">${esc(t("googleSync.pull.previewEmpty"))}</div>`;
    if (pull) {
      const chips = [];
      chips.push(chip("contacts", t("googleSync.pull.count", { count: num(pull.count) }), "good"));
      if (pull.duplicates) chips.push(chip("alert", t("googleSync.pull.duplicates", { count: num(pull.duplicates) }), "warn"));
      if (pull.skipped) chips.push(chip("info", t("googleSync.pull.skipped", { count: num(pull.skipped) }), "warn"));
      result = `<div class="gs-chip-row">${chips.join("")}</div>
        ${pull.truncated ? `<div class="notice warning mb-16">${icon("alert")}<span>${esc(t("googleSync.import.truncated"))}</span></div>` : ""}
        <div class="section-heading"><h2>${esc(t("googleSync.pull.preview"))}</h2></div>
        ${previewTable(pull.preview, t("googleSync.pull.previewEmpty"))}`;
    }
    return `<div class="card">
      <div class="card-header">
        <div><h2>${esc(t("googleSync.pull.title"))}</h2><p>${esc(t("googleSync.pull.desc"))}</p></div>
        <button class="button primary" data-action="google-sync-pull" ${busy ? "disabled" : ""}>${icon("refresh")}${esc(t("googleSync.pull.action"))}</button>
      </div>
      <div class="card-body">${result}</div>
    </div>`;
  }

  function importCard() {
    const busy = state.busy;
    const result = state.importResult;
    let resultHtml = `<div class="empty-inline">${esc(t("googleSync.import.previewEmpty"))}</div>`;
    if (result) {
      const chips = [];
      chips.push(chip("check", t("googleSync.import.added", { count: num(result.added) }), result.added ? "good" : "warn"));
      if (result.skipped) chips.push(chip("info", t("googleSync.import.skipped", { count: num(result.skipped) }), "warn"));
      if (result.duplicates) chips.push(chip("alert", t("googleSync.import.duplicates", { count: num(result.duplicates) }), "warn"));
      resultHtml = `<div class="gs-chip-row">${chips.join("")}</div>
        ${result.truncated ? `<div class="notice warning mb-16">${icon("alert")}<span>${esc(t("googleSync.import.truncated"))}</span></div>` : ""}
        <div class="section-heading"><h2>${esc(t("googleSync.import.preview"))}</h2></div>
        ${previewTable(result.preview, result.added ? t("googleSync.import.previewEmpty") : t("googleSync.import.none"))}`;
    }
    return `<div class="card">
      <div class="card-header">
        <div><h2>${esc(t("googleSync.import.title"))}</h2><p>${esc(t("googleSync.import.desc"))}</p></div>
        <button class="button secondary" data-action="google-sync-import" ${busy ? "disabled" : ""}>${icon("upload")}${esc(t("googleSync.import.pick"))}</button>
      </div>
      <div class="card-body">
        <label class="field">
          <span>${esc(t("googleSync.import.pasteLabel"))}</span>
          <textarea id="gs-paste" class="paste-area gs-paste" placeholder="${esc(t("googleSync.import.pastePlaceholder"))}" spellcheck="false" ${busy ? "disabled" : ""}></textarea>
        </label>
        <div class="toolbar" style="margin-top:10px">
          <div class="toolbar-left">
            <button class="button primary" data-action="google-sync-paste" ${busy ? "disabled" : ""}>${icon("paste")}${esc(t("googleSync.import.pasteAction"))}</button>
          </div>
        </div>
        <p class="paste-hint">${esc(t("googleSync.import.hint"))}</p>
        ${resultHtml}
      </div>
    </div>`;
  }

  function exportCard() {
    const busy = state.busy;
    const canExport = state.count > 0 && !busy;
    return `<div class="card">
      <div class="card-header">
        <div><h2>${esc(t("googleSync.export.title"))}</h2><p>${esc(t("googleSync.export.desc"))}</p></div>
      </div>
      <div class="card-body">
        <div class="gs-toolbar">
          <button class="button primary" data-action="google-sync-export-google" ${canExport ? "" : "disabled"}>${icon("download")}${esc(t("googleSync.export.google"))}</button>
          <button class="button secondary" data-action="google-sync-export-vcard" ${canExport ? "" : "disabled"}>${icon("download")}${esc(t("googleSync.export.vcard"))}</button>
        </div>
        <p class="paste-hint">${esc(t("googleSync.export.hint"))}</p>
        <div class="gs-selection">
          <label><input type="checkbox" id="gs-select-all-top" aria-controls="gs-staged" ${state.preview.length && !busy ? "" : "disabled"}>${esc(t("googleSync.export.selectAll"))}</label>
          <button class="text-link" data-action="google-sync-select-none" ${state.selected.size && !busy ? "" : "disabled"}>${esc(t("googleSync.export.selectNone"))}</button>
          <span class="gs-count" id="gs-selected-count">${esc(t("googleSync.export.selected", { count: num(state.selected.size) }))}</span>
        </div>
        <div id="gs-staged">${stageTable()}</div>
      </div>
    </div>`;
  }

  function pushCard() {
    const busy = state.busy;
    const grid = contactGridCount();
    return `<div class="card pad">
      <div class="section-heading" style="margin-top:0"><h2>${esc(t("googleSync.push.title"))}</h2></div>
      <p class="text-xs subtle">${esc(t("googleSync.push.desc"))}</p>
      <div class="stat-grid mt-12" style="grid-template-columns:repeat(2,minmax(0,1fr));margin-bottom:0">
        <div class="stat"><div class="stat-top"><span>${esc(t("googleSync.push.staged"))}</span><span class="stat-icon">${icon("contacts")}</span></div><div class="stat-value">${num(state.count)}</div><div class="stat-foot">${esc(t("googleSync.push.rows"))}</div></div>
        <div class="stat"><div class="stat-top"><span>${esc(t("googleSync.push.inContacts"))}</span><span class="stat-icon">${icon("check")}</span></div><div class="stat-value">${num(grid)}</div><div class="stat-foot">${esc(t("googleSync.push.gridRows"))}</div></div>
      </div>
      <button class="button primary mt-12" style="width:100%" data-action="google-sync-push" ${state.count && !busy ? "" : "disabled"}>${icon("contacts")}${esc(t("googleSync.push.action"))}</button>
      ${state.push ? `<div class="gs-result">${esc(t("googleSync.push.result", { added: num(state.push.added), duplicates: num(state.push.duplicates), skipped: num(state.push.skipped), count: num(state.push.count) }))}</div>` : ""}
    </div>`;
  }

  function cacheCard() {
    const busy = state.busy;
    return `<div class="card pad">
      <div class="section-heading" style="margin-top:0"><h2>${esc(t("googleSync.cache.title"))}</h2></div>
      <p class="text-xs subtle">${esc(t("googleSync.cache.desc"))}</p>
      <div class="gs-cache">
        <div class="gs-cache-row"><span>${esc(t("googleSync.cache.file"))}</span><span class="mono gs-num">${esc(state.cacheFile || "google-sync.json")}</span></div>
        <div class="gs-cache-row"><span>${esc(t("googleSync.cache.rowsLabel"))}</span><span>${num(state.count)}</span></div>
        <div class="gs-cache-row"><span>${esc(t("googleSync.cache.source"))}</span><span>${esc(sourceLabel())}</span></div>
        <div class="gs-cache-row"><span>${esc(t("googleSync.cache.updated"))}</span><span class="gs-num">${esc(state.updatedAt || "—")}</span></div>
      </div>
      <p class="paste-hint gs-path mono">${esc(state.cachePath || "—")}</p>
      ${state.cacheError ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(t("googleSync.cache.error", { message: state.cacheError }))}</span></div>` : ""}
      <button class="button danger small mt-12" data-action="google-sync-clear" ${busy ? "disabled" : ""}>${icon("trash")}${esc(t("googleSync.cache.clear"))}</button>
    </div>`;
  }

  function page() {
    return `<div class="page">
      ${ui.header("googleSync.title", "googleSync.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("googleSync.back"))}</button>
        <button class="button secondary" data-action="google-sync-refresh" ${state.busy || state.loading ? "disabled" : ""}>${icon("refresh")}${esc(t("googleSync.refresh"))}</button>`)}
      ${state.busy ? `<div class="gs-busy"><i></i><span>${esc(t("googleSync.busy"))}</span></div>` : ""}
      <div class="gs-grid">
        ${pullCard()}
        ${importCard()}
      </div>
      <div class="gs-main">
        ${exportCard()}
        <div class="gs-side">
          ${pushCard()}
          ${cacheCard()}
        </div>
      </div>
    </div>`;
  }

  function handleImportResult(data, clearDraft) {
    if (!data || data.cancelled) return;
    applyState(data.snapshot || data);
    const added = Number(data.added) || 0;
    const skipped = Number(data.skipped) || 0;
    const duplicates = Number(data.duplicates) || 0;
    state.importResult = {
      added: added,
      skipped: skipped,
      duplicates: duplicates,
      total: Number(data.total) || state.count,
      truncated: !!data.truncated,
      preview: Array.isArray(data.preview) ? data.preview : []
    };
    state.selected.clear();
    state.push = null;
    if (clearDraft) draft = "";
    const parts = [];
    if (added) parts.push(t("googleSync.import.added", { count: num(added) }));
    if (skipped) parts.push(t("googleSync.import.skipped", { count: num(skipped) }));
    if (duplicates) parts.push(t("googleSync.import.duplicates", { count: num(duplicates) }));
    ui.toast(parts.length ? parts.join(" · ") : t("googleSync.import.none"), added ? "success" : "info");
  }

  function pull() {
    if (state.busy) return;
    run("google-sync.pull", {}, 180000, function (data) {
      if (!data || data.cancelled) return;
      applyState(data.snapshot || data);
      const count = Number(data.count) || 0;
      state.pull = {
        count: count,
        duplicates: Number(data.duplicates) || 0,
        skipped: Number(data.skipped) || 0,
        truncated: !!data.truncated,
        preview: Array.isArray(data.preview) ? data.preview : []
      };
      state.importResult = null;
      state.push = null;
      state.selected.clear();
      ui.toast(count ? t("googleSync.pull.done", { count: num(count) }) : t("googleSync.pull.empty"), count ? "success" : "warning");
    });
  }

  function importCsv() {
    if (state.busy) return;
    run("google-sync.import", {}, 600000, function (data) {
      handleImportResult(data, false);
    });
  }

  function pasteCsv() {
    if (state.busy) return;
    const area = document.getElementById("gs-paste");
    const text = area ? area.value : draft;
    if (!text.trim()) {
      ui.toast(t("googleSync.import.emptyPaste"), "warning");
      return;
    }
    run("google-sync.paste", { text: text }, 180000, function (data) {
      handleImportResult(data, true);
    });
  }

  function exportGoogle() {
    if (!state.count) {
      ui.toast(t("googleSync.export.empty"), "warning");
      return;
    }
    if (state.busy) return;
    run("google-sync.export-google", {}, 600000, function (data) {
      if (!data || data.cancelled) return;
      ui.toast(t("googleSync.export.done", { count: num(data.exported), path: data.path }), "success");
    });
  }

  function exportVCard() {
    if (!state.count) {
      ui.toast(t("googleSync.export.empty"), "warning");
      return;
    }
    if (state.busy) return;
    const indexes = Array.from(state.selected);
    const payload = indexes.length ? { indexes: indexes } : {};
    run("google-sync.vcard", payload, 600000, function (data) {
      if (!data || data.cancelled) return;
      ui.toast(t("googleSync.export.done", { count: num(data.exported), path: data.path }), "success");
    });
  }

  function push() {
    if (!state.count) {
      ui.toast(t("googleSync.push.empty"), "warning");
      return;
    }
    if (state.busy) return;
    run("google-sync.push", {}, 300000, function (data) {
      const added = Number(data.added) || 0;
      state.push = {
        added: added,
        duplicates: Number(data.duplicates) || 0,
        skipped: Number(data.skipped) || 0,
        count: Number(data.count) || contactGridCount()
      };
      ui.toast(added ? t("googleSync.push.done", { count: num(added) }) : t("googleSync.push.none"), added ? "success" : "info");
    });
  }

  function clearAll() {
    if (state.busy) return;
    ui.showModal(t("googleSync.clear.title"), t("googleSync.clear.body"), [
      { label: t("modal.cancel") },
      {
        label: t("googleSync.clear.action"),
        kind: "primary",
        onClick: function () {
          run("google-sync.clear", {}, 30000, function (data) {
            const snapshot = data.snapshot || data;
            applyState(snapshot);
            state.pull = null;
            state.importResult = null;
            state.push = null;
            state.selected.clear();
            draft = "";
            ui.toast(snapshot && snapshot.cacheError ? t("googleSync.clear.partial") : t("googleSync.clear.done"), snapshot && snapshot.cacheError ? "warning" : "success");
          });
        }
      }
    ]);
  }

  function selectNone() {
    state.selected.clear();
    updateSelectionUi();
  }

  function updateSelectionUi() {
    const total = state.preview.length;
    const selected = state.selected.size;
    const label = document.getElementById("gs-selected-count");
    if (label) label.textContent = t("googleSync.export.selected", { count: num(selected) });
    const headerBox = document.getElementById("gs-select-all");
    if (headerBox) {
      headerBox.checked = total > 0 && selected >= total;
      headerBox.indeterminate = selected > 0 && selected < total;
    }
    const topBox = document.getElementById("gs-select-all-top");
    if (topBox) {
      topBox.checked = total > 0 && selected >= total;
      topBox.indeterminate = selected > 0 && selected < total;
    }
    const noneButton = document.querySelector('[data-action="google-sync-select-none"]');
    if (noneButton) {
      noneButton.disabled = selected === 0 || state.busy;
    }
    document.querySelectorAll("[data-gs-index]").forEach(function (box) {
      box.checked = state.selected.has(Number(box.getAttribute("data-gs-index")));
    });
  }

  function bind() {
    const area = document.getElementById("gs-paste");
    if (area) {
      area.value = draft;
      area.addEventListener("input", function () { draft = area.value; });
    }
    const staged = document.getElementById("gs-staged");
    if (staged) {
      staged.addEventListener("change", function (event) {
        const target = event.target;
        if (!target) return;
        if (target.id === "gs-select-all") {
          if (target.checked) state.preview.forEach(function (row, index) { state.selected.add(index); });
          else state.selected.clear();
          updateSelectionUi();
          return;
        }
        const raw = target.getAttribute ? target.getAttribute("data-gs-index") : null;
        if (raw === null) return;
        const index = Number(raw);
        if (target.checked) state.selected.add(index);
        else state.selected.delete(index);
        updateSelectionUi();
      });
    }
    const topBox = document.getElementById("gs-select-all-top");
    if (topBox) {
      topBox.addEventListener("change", function () {
        if (topBox.checked) state.preview.forEach(function (row, index) { state.selected.add(index); });
        else state.selected.clear();
        updateSelectionUi();
      });
    }
    updateSelectionUi();
    if (!state.loaded && !state.loading && !loadAttempted && !state.busy && isCurrentRoute()) loadState();
  }

  YAJES.registerToolPage(ROUTE, {
    titleKey: "googleSync.title",
    render: page,
    bind: bind,
    actions: {
      "google-sync-refresh": function () { loadState(); },
      "google-sync-pull": pull,
      "google-sync-import": importCsv,
      "google-sync-paste": pasteCsv,
      "google-sync-export-google": exportGoogle,
      "google-sync-export-vcard": exportVCard,
      "google-sync-push": push,
      "google-sync-clear": clearAll,
      "google-sync-select-none": selectNone
    }
  });
})();
