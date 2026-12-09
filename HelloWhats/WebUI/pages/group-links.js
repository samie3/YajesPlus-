(function () {
  "use strict";

  const ui = window.YAJES.ui;
  const esc = ui.esc;
  const icon = ui.icon;
  const num = ui.num;

  window.YAJES.i18n.add("en", {
    "groupLinks.title": "Find Group Links on the Web",
    "groupLinks.subtitle": "Search the web for WhatsApp group invite links, review the results and save them to Excel.",
    "groupLinks.back": "Back to tools",
    "groupLinks.open": "Open browser",
    "groupLinks.keyword": "Keyword or page URL",
    "groupLinks.keywordPlaceholder": "e.g. Digital Marketing or https://example.com/groups",
    "groupLinks.search": "Search",
    "groupLinks.stop": "Stop",
    "groupLinks.hint": "A keyword opens a search page; a full URL opens that page. Every WhatsApp group link found on it is listed below.",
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
    "groupLinks.searchFirst": "Enter a keyword or URL first.",
    "groupLinks.done": "Found {count} links.",
    "groupLinks.nothingFound": "No WhatsApp group links were found on that page.",
    "groupLinks.stopped": "Search stopped.",
    "groupLinks.exported": "Saved {count} links to {path}",
    "groupLinks.cleared": "Results cleared.",
    "groupLinks.stopFirst": "Stop the search before clearing the results.",
    "groupLinks.showing": "Showing the first {count} results.",
    "groupLinks.loading": "Opening the page and collecting links…"
  });

  window.YAJES.i18n.add("ar", {
    "groupLinks.title": "البحث عن روابط المجموعات في الويب",
    "groupLinks.subtitle": "ابحث في الويب عن روابط دعوة مجموعات واتساب، راجع النتائج واحفظها في Excel.",
    "groupLinks.back": "العودة إلى الأدوات",
    "groupLinks.open": "فتح المتصفح",
    "groupLinks.keyword": "كلمة مفتاحية أو رابط صفحة",
    "groupLinks.keywordPlaceholder": "مثال: التسويق الرقمي أو https://example.com/groups",
    "groupLinks.search": "بحث",
    "groupLinks.stop": "إيقاف",
    "groupLinks.hint": "الكلمة المفتاحية تفتح صفحة بحث؛ والرابط الكامل يفتح تلك الصفحة. تُعرض كل روابط مجموعات واتساب الموجودة فيها أدناه.",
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
    "groupLinks.searchFirst": "أدخل كلمة مفتاحية أو رابطًا أولًا.",
    "groupLinks.done": "تم العثور على {count} رابطًا.",
    "groupLinks.nothingFound": "لم يتم العثور على روابط مجموعات واتساب في تلك الصفحة.",
    "groupLinks.stopped": "تم إيقاف البحث.",
    "groupLinks.exported": "تم حفظ {count} رابطًا في {path}",
    "groupLinks.cleared": "تم مسح النتائج.",
    "groupLinks.stopFirst": "أوقف البحث قبل مسح النتائج.",
    "groupLinks.showing": "يتم عرض أول {count} نتيجة.",
    "groupLinks.loading": "جارٍ فتح الصفحة وجمع الروابط…"
  });

  const MAX_ROWS = 500;
  const POLL_INTERVAL_MS = 1500;

  const state = {
    snapshot: null,
    timer: null,
    query: ""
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
      ".gl-status { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }",
      ".gl-badge { display: inline-flex; align-items: center; gap: 5px; padding: 3px 9px; border-radius: 999px; font-size: 10.5px; font-weight: 650; background: var(--surface-strong); color: var(--muted); white-space: nowrap; }",
      ".gl-badge.running { background: var(--brand-soft); color: var(--brand-ink); }",
      ".gl-badge.done { background: var(--success-soft); color: var(--success); }",
      ".gl-badge.failed { background: var(--danger-soft); color: var(--danger); }",
      ".gl-badge.empty, .gl-badge.stopped { background: var(--warning-soft); color: var(--warning); }",
      ".gl-dot { width: 6px; height: 6px; border-radius: 50%; background: currentColor; }",
      ".gl-page-url { max-width: 60ch; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; direction: ltr; }"
    ].join("\n");
    document.head.appendChild(style);
  }

  function snapshot() {
    return state.snapshot || {
      status: "idle",
      running: false,
      query: "",
      pageUrl: "",
      pageTitle: "",
      error: "",
      count: 0,
      results: []
    };
  }

  function statusKey(status) {
    switch (status) {
      case "running": return "groupLinks.statusRunning";
      case "stopping": return "groupLinks.statusStopping";
      case "done": return "groupLinks.statusDone";
      case "empty": return "groupLinks.statusEmpty";
      case "stopped": return "groupLinks.statusStopped";
      case "failed": return "groupLinks.statusFailed";
      default: return "groupLinks.statusIdle";
    }
  }

  function statusHtml(s) {
    const key = ["running", "stopping"].indexOf(s.status) >= 0 ? "running" : (["done", "empty", "stopped", "failed"].indexOf(s.status) >= 0 ? s.status : "idle");
    const pageLine = s.pageUrl
      ? `<span class="text-xs subtle mono gl-page-url" title="${esc(s.pageUrl)}">${esc(s.pageUrl)}</span>`
      : "";
    const busy = s.status === "running" || s.status === "stopping"
      ? `<span class="text-xs muted">${esc(t("groupLinks.loading"))}</span>`
      : "";
    return `<div class="gl-status">
        <span class="gl-badge ${key}"><span class="gl-dot"></span>${esc(t(statusKey(s.status)))}</span>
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
            <input id="gl-query" type="text" value="${esc(state.query)}" placeholder="${esc(t("groupLinks.keywordPlaceholder"))}" autocomplete="off" spellcheck="false">
          </label>
          <button class="button primary" id="gl-search" data-action="group-links-search" ${s.running ? "disabled" : ""}>${icon("search")}${esc(t("groupLinks.search"))}</button>
          <button class="button danger" id="gl-stop" data-action="group-links-stop" ${s.running ? "" : "disabled"}>${icon("x")}${esc(t("groupLinks.stop"))}</button>
        </div>
        <p class="text-xs subtle mt-12">${esc(t("groupLinks.hint"))}</p>
        <div class="mt-12" id="gl-status">${statusHtml(s)}</div>
      </div>
      <div class="mt-12" id="gl-results">${resultsHtml(s)}</div>
    </div>`;
  }

  function applySnapshot(data) {
    if (!data) return;
    const snap = data.state && typeof data.state === "object" ? data.state : (data.snapshot && typeof data.snapshot === "object" ? data.snapshot : data);
    if (!snap || typeof snap !== "object" || (snap.status === undefined && snap.count === undefined && snap.running === undefined)) return;
    state.snapshot = snap;
    if (snap.query) state.query = snap.query;
    const status = document.getElementById("gl-status");
    if (status) status.innerHTML = statusHtml(snap);
    const results = document.getElementById("gl-results");
    if (results) results.innerHTML = resultsHtml(snap);
    const search = document.getElementById("gl-search");
    if (search) search.disabled = !!snap.running;
    const stop = document.getElementById("gl-stop");
    if (stop) stop.disabled = !snap.running;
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
      ui.bridge.send("group-links.state", {}, 20000)
        .then((data) => {
          applySnapshot(data);
          if (!snapshot().running) clearPoll();
        })
        .catch(() => clearPoll());
    }, POLL_INTERVAL_MS);
  }

  function bind() {
    ensureStyle();
    clearPoll();
    const input = document.getElementById("gl-query");
    if (input) {
      input.value = state.query;
      input.addEventListener("input", () => { state.query = input.value; });
      input.addEventListener("keydown", (event) => {
        if (event.key === "Enter") searchWeb();
      });
    }
    ui.bridge.send("group-links.state", {}, 30000)
      .then((data) => {
        applySnapshot(data);
        if (snapshot().running) startPoll();
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function searchWeb() {
    const input = document.getElementById("gl-query");
    const query = (input ? input.value : state.query || "").trim();
    if (!query) {
      ui.toast(t("groupLinks.searchFirst"), "warning");
      return;
    }
    state.query = query;
    ui.bridge.send("group-links.search", { query: query }, 180000)
      .then((data) => {
        applySnapshot(data);
        const s = snapshot();
        if (s.status === "done") ui.toast(t("groupLinks.done", { count: num(s.count) }), "success");
        else if (s.status === "empty") ui.toast(t("groupLinks.nothingFound"), "info");
        else if (s.status === "stopped") ui.toast(t("groupLinks.stopped"), "info");
      })
      .catch((error) => ui.toast(error.message || t("toast.error"), "error"))
      .then(() => {
        clearPoll();
        ui.bridge.send("group-links.state", {}, 30000).then(applySnapshot).catch(() => {});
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
      "group-links-clear": clearResults
    }
  });
})();
