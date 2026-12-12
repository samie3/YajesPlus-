(function () {
  "use strict";

  const ui = window.YAJES.ui;
  const esc = ui.esc;
  const icon = ui.icon;
  const num = ui.num;

  window.YAJES.i18n.add("en", {
    "groupLinks.title": "Find Group Links on the Web",
    "groupLinks.subtitle": "Run Saudi-focused Google dorks for WhatsApp group invite links, review the results and save them to Excel.",
    "groupLinks.back": "Back to tools",
    "groupLinks.open": "Open browser",
    "groupLinks.keyword": "Keyword (optional)",
    "groupLinks.keywordPlaceholder": "e.g. قهوة, restaurants, real estate, fitness",
    "groupLinks.search": "Search",
    "groupLinks.stop": "Stop",
    "groupLinks.hint": "Saudi-focused dorks: site:chat.whatsapp.com combined with WhatsApp group phrases, Saudi city names and your keyword. Arabic keywords find Arabic groups best.",
    "groupLinks.cities": "Cities and regions",
    "groupLinks.allCities": "All",
    "groupLinks.noCities": "None",
    "groupLinks.citiesLoading": "Loading cities…",
    "groupLinks.language": "Dork language",
    "groupLinks.langAr": "Arabic",
    "groupLinks.langEn": "English",
    "groupLinks.langBoth": "Arabic + English",
    "groupLinks.maxPages": "Pages per dork",
    "groupLinks.pageOne": "1 page",
    "groupLinks.pageOption": "{count} pages",
    "groupLinks.polite": "A short pause runs between queries, and Google verification pages are retried once on the other Google domain.",
    "groupLinks.dorkPreview": "Search queries (dorks)",
    "groupLinks.dorkPlan": "{count} queries × {pages} pages = {total} page loads",
    "groupLinks.dorkLog": "Query log",
    "groupLinks.dorkLogCount": "{count} queries",
    "groupLinks.dorkEmpty": "No queries yet. Pick cities or type a keyword.",
    "groupLinks.dorkFound": "{count} links",
    "groupLinks.dorkPending": "Waiting",
    "groupLinks.dorkRunning": "Searching",
    "groupLinks.dorkDone": "Done",
    "groupLinks.dorkBlocked": "Blocked",
    "groupLinks.dorkStopped": "Stopped",
    "groupLinks.progress": "Query {done} of {total} · page {page}",
    "groupLinks.resultsTitle": "Found links",
    "groupLinks.resultsCount": "{count} links",
    "groupLinks.resultsEmpty": "No links yet. Search the web to collect group invite links.",
    "groupLinks.export": "Save to Excel",
    "groupLinks.clear": "Clear",
    "groupLinks.colNo": "#",
    "groupLinks.colLink": "Group link",
    "groupLinks.colText": "Link text",
    "groupLinks.colPage": "Found on",
    "groupLinks.statusIdle": "Ready",
    "groupLinks.statusRunning": "Searching",
    "groupLinks.statusStopping": "Stopping",
    "groupLinks.statusDone": "Done",
    "groupLinks.statusEmpty": "No links found",
    "groupLinks.statusStopped": "Stopped",
    "groupLinks.statusFailed": "Failed",
    "groupLinks.statusBlocked": "Blocked by Google",
    "groupLinks.engine": "Engine: {engine}",
    "groupLinks.done": "Found {count} links.",
    "groupLinks.nothingFound": "No WhatsApp group links were found for these queries.",
    "groupLinks.stopped": "Search stopped.",
    "groupLinks.exported": "Saved {count} links to {path}",
    "groupLinks.cleared": "Results cleared.",
    "groupLinks.stopFirst": "Stop the search before clearing the results.",
    "groupLinks.showing": "Showing the first {count} results.",
    "groupLinks.loading": "Opening pages and collecting links…"
  });

  window.YAJES.i18n.add("ar", {
    "groupLinks.title": "البحث عن روابط المجموعات في الويب",
    "groupLinks.subtitle": "شغّل استعلامات Google موجّهة للسعودية للعثور على روابط دعوة مجموعات واتساب، راجع النتائج واحفظها في Excel.",
    "groupLinks.back": "العودة إلى الأدوات",
    "groupLinks.open": "فتح المتصفح",
    "groupLinks.keyword": "كلمة مفتاحية (اختياري)",
    "groupLinks.keywordPlaceholder": "مثال: قهوة، مطاعم، عقارات، لياقة",
    "groupLinks.search": "بحث",
    "groupLinks.stop": "إيقاف",
    "groupLinks.hint": "استعلامات موجّهة للسعودية: site:chat.whatsapp.com مع عبارات مجموعات واتساب وأسماء المدن السعودية وكلمتك المفتاحية. الكلمات العربية تجد المجموعات العربية أفضل.",
    "groupLinks.cities": "المدن والمناطق",
    "groupLinks.allCities": "الكل",
    "groupLinks.noCities": "لا شيء",
    "groupLinks.citiesLoading": "جارٍ تحميل المدن…",
    "groupLinks.language": "لغة الاستعلامات",
    "groupLinks.langAr": "العربية",
    "groupLinks.langEn": "الإنجليزية",
    "groupLinks.langBoth": "العربية + الإنجليزية",
    "groupLinks.maxPages": "الصفحات لكل استعلام",
    "groupLinks.pageOne": "صفحة واحدة",
    "groupLinks.pageOption": "{count} صفحات",
    "groupLinks.polite": "توجد مهلة قصيرة بين الاستعلامات، وتُعاد صفحات التحقق من Google مرة واحدة على النطاق الآخر.",
    "groupLinks.dorkPreview": "استعلامات البحث (Dorks)",
    "groupLinks.dorkPlan": "{count} استعلامًا × {pages} صفحات = {total} تحميل صفحة",
    "groupLinks.dorkLog": "سجل الاستعلامات",
    "groupLinks.dorkLogCount": "{count} استعلامًا",
    "groupLinks.dorkEmpty": "لا توجد استعلامات بعد. اختر مدنًا أو اكتب كلمة مفتاحية.",
    "groupLinks.dorkFound": "{count} رابطًا",
    "groupLinks.dorkPending": "بالانتظار",
    "groupLinks.dorkRunning": "جارٍ البحث",
    "groupLinks.dorkDone": "تم",
    "groupLinks.dorkBlocked": "محظور",
    "groupLinks.dorkStopped": "أُوقف",
    "groupLinks.progress": "الاستعلام {done} من {total} · الصفحة {page}",
    "groupLinks.resultsTitle": "الروابط التي تم العثور عليها",
    "groupLinks.resultsCount": "{count} رابطًا",
    "groupLinks.resultsEmpty": "لا توجد روابط بعد. ابحث في الويب لجمع روابط دعوة المجموعات.",
    "groupLinks.export": "حفظ في Excel",
    "groupLinks.clear": "مسح",
    "groupLinks.colNo": "#",
    "groupLinks.colLink": "رابط المجموعة",
    "groupLinks.colText": "نص الرابط",
    "groupLinks.colPage": "وُجد في",
    "groupLinks.statusIdle": "جاهز",
    "groupLinks.statusRunning": "جارٍ البحث",
    "groupLinks.statusStopping": "جارٍ الإيقاف",
    "groupLinks.statusDone": "تم",
    "groupLinks.statusEmpty": "لم توجد روابط",
    "groupLinks.statusStopped": "أُوقف",
    "groupLinks.statusFailed": "فشل",
    "groupLinks.statusBlocked": "محظور من Google",
    "groupLinks.engine": "محرك البحث: {engine}",
    "groupLinks.done": "تم العثور على {count} رابطًا.",
    "groupLinks.nothingFound": "لم يتم العثور على روابط مجموعات واتساب لهذه الاستعلامات.",
    "groupLinks.stopped": "تم إيقاف البحث.",
    "groupLinks.exported": "تم حفظ {count} رابطًا في {path}",
    "groupLinks.cleared": "تم مسح النتائج.",
    "groupLinks.stopFirst": "أوقف البحث قبل مسح النتائج.",
    "groupLinks.showing": "يتم عرض أول {count} نتيجة.",
    "groupLinks.loading": "جارٍ فتح الصفحات وجمع الروابط…"
  });

  const MAX_ROWS = 500;
  const MAX_DORKS = 80;
  const POLL_INTERVAL_MS = 1500;

  const state = {
    snapshot: null,
    timer: null,
    pollBusy: false,
    keyword: "",
    cities: new Set(),
    language: "both",
    maxPages: 1,
    cityCatalog: [],
    preview: null,
    previewTimer: null,
    previewSeq: 0,
    hydrated: false
  };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function ensureStyle() {
    if (document.getElementById("group-links-style")) return;
    const style = document.createElement("style");
    style.id = "group-links-style";
    style.textContent = [
      ".gl-search { display: flex; gap: 12px; align-items: flex-end; }",
      ".gl-search .field { flex: 1; margin: 0; }",
      "@media (max-width: 900px) { .gl-search { flex-direction: column; align-items: stretch; } }",
      ".gl-grid { display: grid; grid-template-columns: minmax(0, 2fr) minmax(150px, 1fr) minmax(130px, 1fr); gap: 12px; margin-top: 12px; align-items: start; }",
      "@media (max-width: 900px) { .gl-grid { grid-template-columns: 1fr; } }",
      ".gl-field-head { display: flex; align-items: center; justify-content: space-between; gap: 8px; margin-bottom: 6px; font-size: 12px; font-weight: 600; color: var(--ink-soft); }",
      ".gl-mini-actions { display: inline-flex; gap: 4px; }",
      ".gl-chips { display: flex; flex-wrap: wrap; gap: 6px; }",
      ".gl-chip { display: inline-flex; align-items: center; gap: 6px; padding: 4px 10px; border: 1px solid var(--line); border-radius: 999px; cursor: pointer; font-size: 11.5px; color: var(--muted); background: var(--surface); user-select: none; }",
      ".gl-chip input { width: auto; height: auto; margin: 0; padding: 0; border: 0; background: transparent; box-shadow: none; accent-color: var(--brand); }",
      ".gl-chip.active { border-color: var(--brand); background: var(--brand-soft); color: var(--brand-ink); }",
      ".gl-status { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }",
      ".gl-progress { font-size: 11.5px; color: var(--muted); }",
      ".gl-badge { display: inline-flex; align-items: center; gap: 5px; padding: 3px 9px; border-radius: 999px; font-size: 10.5px; font-weight: 650; background: var(--surface-strong); color: var(--muted); white-space: nowrap; }",
      ".gl-badge.running { background: var(--brand-soft); color: var(--brand-ink); }",
      ".gl-badge.done { background: var(--success-soft); color: var(--success); }",
      ".gl-badge.failed { background: var(--danger-soft); color: var(--danger); }",
      ".gl-badge.blocked { background: var(--danger-soft); color: var(--danger); }",
      ".gl-badge.engine { background: var(--surface-strong); color: var(--ink-soft); font-weight: 550; }",
      ".gl-badge.empty, .gl-badge.stopped { background: var(--warning-soft); color: var(--warning); }",
      ".gl-dot { width: 6px; height: 6px; border-radius: 50%; background: currentColor; }",
      ".gl-page-url { max-width: 60ch; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; direction: ltr; }",
      ".gl-dork-head { display: flex; align-items: center; justify-content: space-between; gap: 10px; margin-bottom: 8px; flex-wrap: wrap; }",
      ".gl-dork-head h2 { margin: 0; font-size: 13px; }",
      ".gl-dork-list { max-height: 240px; overflow: auto; border: 1px solid var(--line); border-radius: 10px; background: var(--surface); }",
      ".gl-dork-row { display: flex; align-items: center; justify-content: space-between; gap: 10px; padding: 7px 10px; border-bottom: 1px solid var(--line); font-size: 11.5px; }",
      ".gl-dork-row:last-child { border-bottom: 0; }",
      ".gl-dork-query { word-break: break-word; direction: ltr; text-align: left; unicode-bidi: plaintext; }",
      ".gl-dork-meta { color: var(--muted); white-space: nowrap; }",
      ".gl-dork-meta.found { color: var(--success); font-weight: 650; }",
      ".gl-dork-empty { padding: 12px; }"
    ].join("\n");
    document.head.appendChild(style);
  }

  function snapshot() {
    return state.snapshot || {
      status: "idle",
      running: false,
      query: "",
      keyword: "",
      pageUrl: "",
      pageTitle: "",
      error: "",
      count: 0,
      queriesDone: 0,
      queriesTotal: 0,
      currentPage: 0,
      engine: "",
      dorks: [],
      results: []
    };
  }

  function cityCatalog() {
    if (state.cityCatalog.length) return state.cityCatalog;
    const snap = state.snapshot;
    if (snap && Array.isArray(snap.cityCatalog)) return snap.cityCatalog;
    return [];
  }

  function cityLabel(city) {
    const language = (typeof ui.state === "function" && ui.state().language) || "en";
    return language === "ar" ? (city.ar || city.en || "") : (city.en || city.ar || "");
  }

  function statusKey(status) {
    switch (status) {
      case "running": return "groupLinks.statusRunning";
      case "stopping": return "groupLinks.statusStopping";
      case "done": return "groupLinks.statusDone";
      case "empty": return "groupLinks.statusEmpty";
      case "stopped": return "groupLinks.statusStopped";
      case "failed": return "groupLinks.statusFailed";
      case "blocked": return "groupLinks.statusBlocked";
      default: return "groupLinks.statusIdle";
    }
  }

  function statusHtml(s) {
    const key = ["running", "stopping"].indexOf(s.status) >= 0 ? "running" : (["done", "empty", "stopped", "failed", "blocked"].indexOf(s.status) >= 0 ? s.status : "idle");
    const pageLine = s.pageUrl
      ? `<span class="text-xs subtle mono gl-page-url" title="${esc(s.pageUrl)}">${esc(s.pageUrl)}</span>`
      : "";
    const engine = s.engine
      ? `<span class="gl-badge engine"><span class="gl-dot"></span>${esc(t("groupLinks.engine", { engine: s.engine }))}</span>`
      : "";
    const busy = s.status === "running" || s.status === "stopping"
      ? `<span class="text-xs muted">${esc(t("groupLinks.loading"))}</span>`
      : "";
    const progress = s.running && s.queriesTotal
      ? `<span class="gl-progress">${esc(t("groupLinks.progress", { done: num(s.queriesDone), total: num(s.queriesTotal), page: num(s.currentPage) }))}</span>`
      : "";
    return `<div class="gl-status">
        <span class="gl-badge ${key}"><span class="gl-dot"></span>${esc(t(statusKey(s.status)))}</span>
        ${engine}
        ${progress}
        ${pageLine}
        ${busy}
      </div>
      ${s.error ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(s.error)}</span></div>` : ""}`;
  }

  function resultsHtml(s) {
    const rows = Array.isArray(s.results) ? s.results : [];
    if (!rows.length) {
      return `<div class="card">${ui.emptyState("search", t("groupLinks.resultsTitle"), t("groupLinks.resultsEmpty"), "")}</div>`;
    }
    const visible = rows.slice(0, MAX_ROWS);
    const footer = s.count > visible.length
      ? `<div class="table-footer"><span>${esc(t("groupLinks.showing", { count: num(visible.length) }))}</span></div>`
      : "";
    return `<div class="card">
      <div class="card-header">
        <div><h2>${esc(t("groupLinks.resultsTitle"))}</h2><p>${esc(t("groupLinks.resultsCount", { count: num(s.count) }))}</p></div>
        <div class="header-actions">
          <button class="button secondary" data-action="group-links-export">${icon("download")}${esc(t("groupLinks.export"))}</button>
          <button class="button ghost" data-action="group-links-clear" ${s.running ? "disabled" : ""}>${icon("trash")}${esc(t("groupLinks.clear"))}</button>
        </div>
      </div>
      <div class="card-body">
        <div class="table-wrap">
          <table>
            <colgroup><col style="width:56px"><col style="width:34%"><col><col style="width:26%"></colgroup>
            <thead><tr><th>${esc(t("groupLinks.colNo"))}</th><th>${esc(t("groupLinks.colLink"))}</th><th>${esc(t("groupLinks.colText"))}</th><th>${esc(t("groupLinks.colPage"))}</th></tr></thead>
            <tbody>${visible.map((row, index) => `<tr>
              <td class="muted">${num(index + 1)}</td>
              <td class="mono">${esc(row.link)}</td>
              <td class="muted">${esc(row.text || "—")}</td>
              <td class="muted gl-page-url" title="${esc(row.page || "")}">${esc(row.page || "—")}</td>
            </tr>`).join("")}</tbody>
          </table>
          ${footer}
        </div>
      </div>
    </div>`;
  }

  function citiesHtml() {
    const catalog = cityCatalog();
    if (!catalog.length) {
      return `<span class="text-xs subtle">${esc(t("groupLinks.citiesLoading"))}</span>`;
    }
    return catalog.map((city) => {
      const active = state.cities.has(city.id);
      return `<label class="gl-chip ${active ? "active" : ""}">
        <input type="checkbox" data-city="${esc(city.id)}" ${active ? "checked" : ""}>
        <span>${esc(cityLabel(city))}</span>
      </label>`;
    }).join("");
  }

  function languageOptions() {
    return [["ar", "groupLinks.langAr"], ["en", "groupLinks.langEn"], ["both", "groupLinks.langBoth"]]
      .map(([value, key]) => `<option value="${value}" ${state.language === value ? "selected" : ""}>${esc(t(key))}</option>`)
      .join("");
  }

  function pageOptions() {
    return [1, 2, 3, 5].map((value) => {
      const label = value === 1 ? t("groupLinks.pageOne") : t("groupLinks.pageOption", { count: num(value) });
      return `<option value="${value}" ${state.maxPages === value ? "selected" : ""}>${esc(label)}</option>`;
    }).join("");
  }

  function previewRows() {
    return state.preview && Array.isArray(state.preview.dorks) ? state.preview.dorks : [];
  }

  function dorkLogRows() {
    const s = snapshot();
    return Array.isArray(s.dorks) ? s.dorks : [];
  }

  function dorkStatusLabel(status) {
    switch (status) {
      case "running": return t("groupLinks.dorkRunning");
      case "done": return t("groupLinks.dorkDone");
      case "blocked": return t("groupLinks.dorkBlocked");
      case "stopped": return t("groupLinks.dorkStopped");
      default: return t("groupLinks.dorkPending");
    }
  }

  function previewHtml() {
    const rows = previewRows();
    if (!rows.length) {
      return `<div class="gl-dork-empty text-xs subtle">${esc(t("groupLinks.dorkEmpty"))}</div>`;
    }
    const visible = rows.slice(0, MAX_DORKS);
    const footer = rows.length > visible.length
      ? `<div class="gl-dork-row"><span class="gl-dork-query">${esc(t("groupLinks.showing", { count: num(visible.length) }))}</span></div>`
      : "";
    return visible.map((query) => `<div class="gl-dork-row"><span class="gl-dork-query">${esc(query)}</span></div>`).join("") + footer;
  }

  function dorkPlanText() {
    const preview = state.preview;
    if (!preview) return "";
    return t("groupLinks.dorkPlan", {
      count: num(preview.total || 0),
      pages: num(preview.maxPages || state.maxPages),
      total: num(preview.totalQueries || 0)
    });
  }

  function dorkLogHtml() {
    const rows = dorkLogRows();
    if (!rows.length) return "";
    return `<div class="gl-dork-head mt-12">
        <h2>${esc(t("groupLinks.dorkLog"))}</h2>
        <span class="text-xs subtle">${esc(t("groupLinks.dorkLogCount", { count: num(rows.length) }))}</span>
      </div>
      <div class="gl-dork-list">${rows.map((row) => {
        const found = Number(row.found) || 0;
        const meta = found > 0 ? t("groupLinks.dorkFound", { count: num(found) }) : dorkStatusLabel(row.status);
        return `<div class="gl-dork-row">
          <span class="gl-dork-query">${esc(row.query || "")}</span>
          <span class="gl-dork-meta ${found > 0 ? "found" : ""}">${esc(meta)}</span>
        </div>`;
      }).join("")}</div>`;
  }

  function paintPreview() {
    const list = document.getElementById("gl-dorks");
    if (list) {
      const scroll = list.scrollTop;
      list.innerHTML = previewHtml();
      list.scrollTop = scroll;
    }
    const plan = document.getElementById("gl-dork-plan");
    if (plan) plan.textContent = dorkPlanText();
  }

  function paintDorkLog() {
    const log = document.getElementById("gl-dork-log");
    if (!log) return;
    const list = log.querySelector(".gl-dork-list");
    const scroll = list ? list.scrollTop : 0;
    log.innerHTML = dorkLogHtml();
    const next = log.querySelector(".gl-dork-list");
    if (next) next.scrollTop = scroll;
  }

  function renderPage() {
    ensureStyle();
    const s = snapshot();
    return `<div class="page" id="gl-root">
      ${ui.header("groupLinks.title", "groupLinks.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("groupLinks.back"))}</button>
        <button class="button secondary" data-action="group-links-open">${icon("qr")}${esc(t("groupLinks.open"))}</button>`)}
      <div class="card pad">
        <div class="gl-search">
          <label class="field"><span>${esc(t("groupLinks.keyword"))}</span>
            <input id="gl-query" type="text" value="${esc(state.keyword)}" placeholder="${esc(t("groupLinks.keywordPlaceholder"))}" autocomplete="off" spellcheck="false">
          </label>
          <button class="button primary" id="gl-search" data-action="group-links-search" ${s.running ? "disabled" : ""}>${icon("search")}${esc(t("groupLinks.search"))}</button>
          <button class="button danger" id="gl-stop" data-action="group-links-stop" ${s.running ? "" : "disabled"}>${icon("x")}${esc(t("groupLinks.stop"))}</button>
        </div>
        <p class="text-xs subtle mt-12">${esc(t("groupLinks.hint"))}</p>
        <div class="gl-grid">
          <div class="field">
            <div class="gl-field-head"><span>${esc(t("groupLinks.cities"))}</span>
              <span class="gl-mini-actions">
                <button type="button" class="button ghost small" data-action="group-links-all-cities">${esc(t("groupLinks.allCities"))}</button>
                <button type="button" class="button ghost small" data-action="group-links-no-cities">${esc(t("groupLinks.noCities"))}</button>
              </span>
            </div>
            <div class="gl-chips" id="gl-cities">${citiesHtml()}</div>
          </div>
          <label class="field"><span>${esc(t("groupLinks.language"))}</span>
            <select id="gl-language">${languageOptions()}</select>
          </label>
          <label class="field"><span>${esc(t("groupLinks.maxPages"))}</span>
            <select id="gl-max-pages">${pageOptions()}</select>
          </label>
        </div>
        <p class="text-xs subtle mt-12">${esc(t("groupLinks.polite"))}</p>
        <div class="mt-12" id="gl-status">${statusHtml(s)}</div>
      </div>
      <div class="card pad mt-12">
        <div class="gl-dork-head"><h2>${esc(t("groupLinks.dorkPreview"))}</h2><span class="text-xs subtle" id="gl-dork-plan">${esc(dorkPlanText())}</span></div>
        <div class="gl-dork-list" id="gl-dorks">${previewHtml()}</div>
        <div id="gl-dork-log">${dorkLogHtml()}</div>
      </div>
      <div class="mt-12" id="gl-results">${resultsHtml(s)}</div>
    </div>`;
  }

  function applySnapshot(data) {
    if (!data) return;
    const snap = data.state && typeof data.state === "object" ? data.state : (data.snapshot && typeof data.snapshot === "object" ? data.snapshot : data);
    if (!snap || typeof snap !== "object" || (snap.status === undefined && snap.count === undefined && snap.running === undefined)) return;
    state.snapshot = snap;
    if (Array.isArray(snap.cityCatalog) && snap.cityCatalog.length) state.cityCatalog = snap.cityCatalog;
    const status = document.getElementById("gl-status");
    if (status) status.innerHTML = statusHtml(snap);
    const results = document.getElementById("gl-results");
    if (results) results.innerHTML = resultsHtml(snap);
    paintDorkLog();
    setRunningControls(!!snap.running);
  }

  function setRunningControls(running) {
    ["gl-query", "gl-language", "gl-max-pages"].forEach((id) => {
      const element = document.getElementById(id);
      if (element) element.disabled = running;
    });
    document.querySelectorAll("#gl-cities input[data-city]").forEach((input) => { input.disabled = running; });
    document.querySelectorAll("[data-action='group-links-all-cities'], [data-action='group-links-no-cities']").forEach((button) => { button.disabled = running; });
    const search = document.getElementById("gl-search");
    if (search) search.disabled = running;
    const stop = document.getElementById("gl-stop");
    if (stop) stop.disabled = !running;
  }

  function hydrateOptions() {
    const s = snapshot();
    if (state.hydrated) return;
    if (Array.isArray(s.cities)) state.cities = new Set(s.cities);
    if (s.language) state.language = s.language;
    if (s.maxPages) state.maxPages = Math.max(1, Number(s.maxPages) || 1);
    if (s.keyword && !state.keyword) state.keyword = s.keyword;
    state.hydrated = true;
  }

  function paintOptions() {
    const cities = document.getElementById("gl-cities");
    if (cities) cities.innerHTML = citiesHtml();
    const language = document.getElementById("gl-language");
    if (language) language.value = state.language;
    const pages = document.getElementById("gl-max-pages");
    if (pages) pages.value = String(state.maxPages);
    const input = document.getElementById("gl-query");
    if (input && !input.value && state.keyword) input.value = state.keyword;
  }

  function searchPayload() {
    return {
      keyword: (state.keyword || "").trim(),
      // Before the state loads we do not know the city list yet; null tells the backend to use all Saudi cities.
      cities: state.hydrated ? Array.from(state.cities) : null,
      language: state.language,
      maxPages: state.maxPages
    };
  }

  function schedulePreview() {
    if (state.previewTimer) clearTimeout(state.previewTimer);
    state.previewTimer = setTimeout(() => {
      state.previewTimer = null;
      refreshPreview();
    }, 350);
  }

  function refreshPreview() {
    const seq = ++state.previewSeq;
    ui.bridge.send("group-links.preview", searchPayload(), 30000)
      .then((data) => {
        if (seq !== state.previewSeq) return;
        state.preview = data && typeof data === "object" ? data : null;
        paintPreview();
      })
      .catch(() => {});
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
      if (!document.getElementById("gl-root")) {
        clearPoll();
        return;
      }
      if (state.pollBusy) return;
      state.pollBusy = true;
      ui.bridge.send("group-links.state", {}, 20000)
        .then((data) => {
          applySnapshot(data);
          if (!snapshot().running) clearPoll();
        })
        .catch(() => clearPoll())
        .then(() => { state.pollBusy = false; });
    }, POLL_INTERVAL_MS);
  }

  function bindControls() {
    const input = document.getElementById("gl-query");
    if (input) {
      input.value = state.keyword;
      input.addEventListener("input", () => {
        state.keyword = input.value;
        schedulePreview();
      });
      input.addEventListener("keydown", (event) => {
        if (event.key === "Enter") {
          event.preventDefault();
          searchWeb();
        }
      });
    }
    const cities = document.getElementById("gl-cities");
    if (cities) {
      cities.addEventListener("change", (event) => {
        const checkbox = event.target && event.target.closest ? event.target.closest("input[data-city]") : null;
        if (!checkbox) return;
        const id = checkbox.getAttribute("data-city");
        if (checkbox.checked) state.cities.add(id);
        else state.cities.delete(id);
        const chip = checkbox.closest(".gl-chip");
        if (chip) chip.classList.toggle("active", checkbox.checked);
        schedulePreview();
      });
    }
    const language = document.getElementById("gl-language");
    if (language) {
      language.value = state.language;
      language.addEventListener("change", () => {
        state.language = language.value || "both";
        schedulePreview();
      });
    }
    const pages = document.getElementById("gl-max-pages");
    if (pages) {
      pages.value = String(state.maxPages);
      pages.addEventListener("change", () => {
        state.maxPages = Math.max(1, Number(pages.value) || 1);
        schedulePreview();
      });
    }
  }

  function bind() {
    ensureStyle();
    clearPoll();
    bindControls();
    ui.bridge.send("group-links.state", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        hydrateOptions();
        paintOptions();
        refreshPreview();
        if (snapshot().running) startPoll();
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function searchWeb() {
    const input = document.getElementById("gl-query");
    const keyword = (input ? input.value : state.keyword || "").trim();
    state.keyword = keyword;
    setRunningControls(true);
    ui.bridge.send("group-links.search", searchPayload(), 3600000)
      .then((data) => {
        applySnapshot(data);
        const s = snapshot();
        if (s.status === "done") ui.toast(t("groupLinks.done", { count: num(s.count) }), "success");
        else if (s.status === "empty") ui.toast(t("groupLinks.nothingFound"), "info");
        else if (s.status === "blocked") ui.toast(s.error || t("groupLinks.statusBlocked"), "warning");
        else if (s.status === "stopped") ui.toast(t("groupLinks.stopped"), "info");
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"))
      .then(() => {
        ui.bridge.send("group-links.state", {}, 30000)
          .then((data) => {
            applySnapshot(data);
            if (snapshot().running) startPoll();
            else clearPoll();
          })
          .catch(() => clearPoll());
      });
    startPoll();
  }

  function stopSearch() {
    ui.bridge.send("group-links.stop", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        startPoll();
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function selectCities(all) {
    state.cities = new Set(all ? cityCatalog().map((city) => city.id) : []);
    const container = document.getElementById("gl-cities");
    if (container) container.innerHTML = citiesHtml();
    if (snapshot().running) setRunningControls(true);
    schedulePreview();
  }

  function exportResults() {
    const s = snapshot();
    if (!s.count) {
      ui.toast(t("groupLinks.resultsEmpty"), "warning");
      return;
    }
    ui.bridge.send("group-links.export", {}, 180000)
      .then((data) => {
        if (!data || data.cancelled || !data.path) return;
        ui.toast(t("groupLinks.exported", { count: num(data.exported), path: data.path }), "success");
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function clearResults() {
    const s = snapshot();
    if (s.running) {
      ui.toast(t("groupLinks.stopFirst"), "warning");
      return;
    }
    ui.bridge.send("group-links.clear", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        state.keyword = "";
        const input = document.getElementById("gl-query");
        if (input) input.value = "";
        refreshPreview();
        ui.toast(t("groupLinks.cleared"), "success");
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function openBrowser() {
    ui.bridge.send("open-whatsapp", {}).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  window.YAJES.registerToolPage("group-links", {
    titleKey: "groupLinks.title",
    render: renderPage,
    bind: bind,
    actions: {
      "group-links-open": openBrowser,
      "group-links-search": searchWeb,
      "group-links-stop": stopSearch,
      "group-links-export": exportResults,
      "group-links-clear": clearResults,
      "group-links-all-cities": function () { selectCities(true); },
      "group-links-no-cities": function () { selectCities(false); }
    }
  });
})();
