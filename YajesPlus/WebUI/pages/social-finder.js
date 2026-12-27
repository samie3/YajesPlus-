(function () {
  "use strict";

  var ui = window.YAJES.ui;
  var t = ui.t;
  var esc = ui.esc;
  var icon = ui.icon;
  var header = ui.header;
  var emptyState = ui.emptyState;
  var toast = ui.toast;
  var num = ui.num;
  var bridge = ui.bridge;
  var render = ui.render;

  window.YAJES.i18n.add("en", {
    "socialFinder.title": "Social Media Finder",
    "socialFinder.subtitle": "Search Google, Bing or DuckDuckGo for social profiles and contact details, with a Saudi focus, then export what you find.",
    "socialFinder.back": "All tools",
    "socialFinder.keywords": "Keywords",
    "socialFinder.keywordsHint": "One keyword per line. Each keyword is searched as-is, with السعودية, and with the location.",
    "socialFinder.mobile": "Mobile country codes (optional)",
    "socialFinder.mobileHint": "One code per line, for example +966 or +971. Codes are matched as alternatives.",
    "socialFinder.location": "Location (optional)",
    "socialFinder.locationPlaceholder": "جدة Jeddah",
    "socialFinder.source": "Source website",
    "socialFinder.sourceGoogle": "Google Search",
    "socialFinder.platforms": "Social platforms (optional)",
    "socialFinder.platformsHint": "Adds site: filters. Leave all unchecked to search the whole web.",
    "socialFinder.emails": "Email domains",
    "socialFinder.emailsHint": "One domain per line, for example @gmail.com. Domains are matched as alternatives.",
    "socialFinder.pause": "Pace",
    "socialFinder.paceGap": "between search pages",
    "socialFinder.pauseFrom": "From",
    "socialFinder.pauseTo": "To",
    "socialFinder.start": "Start",
    "socialFinder.stop": "Stop",
    "socialFinder.clear": "Clear",
    "socialFinder.export": "Export",
    "socialFinder.status": "Status",
    "socialFinder.statusIdle": "Not started",
    "socialFinder.statusRunning": "Searching...",
    "socialFinder.statusStopping": "Stopping...",
    "socialFinder.statusStopped": "Stopped",
    "socialFinder.statusFinished": "Finished",
    "socialFinder.statusBlocked": "Blocked by the search engine",
    "socialFinder.statusError": "Error",
    "socialFinder.statusFootIdle": "Fill in the keywords and start a search.",
    "socialFinder.statusFootRunning": "Keep this page open while pages are read.",
    "socialFinder.statusFootDone": "Review the results below or export them.",
    "socialFinder.statusFootBlocked": "The search engine blocked some queries. Results collected so far are kept.",
    "socialFinder.engine": "Engine",
    "socialFinder.engineUnknown": "Search engine",
    "socialFinder.engineGoogleSa": "Google Saudi",
    "socialFinder.engineGoogle": "Google",
    "socialFinder.engineBing": "Bing",
    "socialFinder.engineDuckDuckGo": "DuckDuckGo",
    "socialFinder.retrying": "Blocked. Retrying with {engine} in {seconds}s ({attempt} of {max})...",
    "socialFinder.engineSwitched": "Switched to {engine}",
    "socialFinder.pages": "Pages searched",
    "socialFinder.pagesFoot": "Search result pages read so far.",
    "socialFinder.found": "Results",
    "socialFinder.foundFoot": "Titles with an email or a mobile number.",
    "socialFinder.resultsTitle": "Results",
    "socialFinder.resultsSubtitle": "Titles and contact details found on the searched pages.",
    "socialFinder.colTitle": "Title",
    "socialFinder.colEmail": "Email",
    "socialFinder.colMobile": "Mobile",
    "socialFinder.noResults": "No results yet",
    "socialFinder.noResultsBody": "Start a search to collect titles, emails and mobile numbers.",
    "socialFinder.truncated": "Showing the first {count} results. Export includes everything.",
    "socialFinder.started": "Search started",
    "socialFinder.stopped": "Search stopped",
    "socialFinder.cleared": "Results cleared",
    "socialFinder.exported": "Exported {count} results",
    "socialFinder.exportEmpty": "There is nothing to export yet.",
    "socialFinder.keywordsRequired": "Add at least one keyword.",
    "socialFinder.pauseInvalid": "The pause range is invalid.",
    "socialFinder.clearTitle": "Clear results?",
    "socialFinder.clearBody": "This removes all collected results and the current search settings.",
    "socialFinder.stopFirst": "Stop the search before clearing.",
    "socialFinder.openFirst": "The search page could not be opened. Check your internet connection.",
    "socialFinder.hint": "Keywords are quoted. Variants and site: filters are combined with AND.",
    "socialFinder.preview": "Query preview",
    "socialFinder.previewEmpty": "Add a keyword to see the queries that will run.",
    "socialFinder.previewCount": "{count} queries will run, one after another.",
    "socialFinder.queryProgress": "Query {current} of {total}"
  });

  window.YAJES.i18n.add("ar", {
    "socialFinder.title": "باحث وسائل التواصل الاجتماعي",
    "socialFinder.subtitle": "ابحث في Google أو Bing أو DuckDuckGo عن الملفات الشخصية وبيانات الاتصال مع تركيز على السعودية، ثم صدّر ما تجده.",
    "socialFinder.back": "كل الأدوات",
    "socialFinder.keywords": "الكلمات المفتاحية",
    "socialFinder.keywordsHint": "كلمة واحدة في كل سطر. يُبحث عن كل كلمة كما هي، ومع السعودية، ومع الموقع.",
    "socialFinder.mobile": "رموز دول الجوال (اختياري)",
    "socialFinder.mobileHint": "رمز واحد في كل سطر، مثل +966 أو +971. تُطابق الرموز كبدائل.",
    "socialFinder.location": "الموقع (اختياري)",
    "socialFinder.locationPlaceholder": "جدة Jeddah",
    "socialFinder.source": "الموقع المصدر",
    "socialFinder.sourceGoogle": "بحث Google",
    "socialFinder.platforms": "منصات التواصل (اختياري)",
    "socialFinder.platformsHint": "يضيف مرشحات site:. عند عدم اختيار أي منصة يُبحث في الويب كله.",
    "socialFinder.emails": "نطاقات البريد الإلكتروني",
    "socialFinder.emailsHint": "نطاق واحد في كل سطر، مثل @gmail.com. تُطابق النطاقات كبدائل.",
    "socialFinder.pause": "الوتيرة",
    "socialFinder.paceGap": "بين صفحات البحث",
    "socialFinder.pauseFrom": "من",
    "socialFinder.pauseTo": "إلى",
    "socialFinder.start": "بدء",
    "socialFinder.stop": "إيقاف",
    "socialFinder.clear": "مسح",
    "socialFinder.export": "تصدير",
    "socialFinder.status": "الحالة",
    "socialFinder.statusIdle": "لم يبدأ",
    "socialFinder.statusRunning": "جارٍ البحث...",
    "socialFinder.statusStopping": "جارٍ الإيقاف...",
    "socialFinder.statusStopped": "متوقف",
    "socialFinder.statusFinished": "مكتمل",
    "socialFinder.statusBlocked": "محجوب من محرك البحث",
    "socialFinder.statusError": "خطأ",
    "socialFinder.statusFootIdle": "أدخل الكلمات المفتاحية وابدأ البحث.",
    "socialFinder.statusFootRunning": "أبقِ هذه الصفحة مفتوحة أثناء قراءة الصفحات.",
    "socialFinder.statusFootDone": "راجع النتائج أدناه أو صدّرها.",
    "socialFinder.statusFootBlocked": "حجب محرك البحث بعض الاستعلامات. تُحفظ النتائج المجمّعة حتى الآن.",
    "socialFinder.engine": "المحرك",
    "socialFinder.engineUnknown": "محرك البحث",
    "socialFinder.engineGoogleSa": "جوجل السعودية",
    "socialFinder.engineGoogle": "جوجل",
    "socialFinder.engineBing": "Bing",
    "socialFinder.engineDuckDuckGo": "DuckDuckGo",
    "socialFinder.retrying": "تم الحجب. إعادة المحاولة باستخدام {engine} بعد {seconds} ثانية ({attempt} من {max})...",
    "socialFinder.engineSwitched": "تم التبديل إلى {engine}",
    "socialFinder.pages": "الصفحات المقروءة",
    "socialFinder.pagesFoot": "صفحات نتائج البحث التي قُرئت حتى الآن.",
    "socialFinder.found": "النتائج",
    "socialFinder.foundFoot": "عناوين تحمل بريدًا إلكترونيًا أو رقم جوال.",
    "socialFinder.resultsTitle": "النتائج",
    "socialFinder.resultsSubtitle": "العناوين وبيانات الاتصال الموجودة في الصفحات المقروءة.",
    "socialFinder.colTitle": "العنوان",
    "socialFinder.colEmail": "البريد الإلكتروني",
    "socialFinder.colMobile": "الجوال",
    "socialFinder.noResults": "لا توجد نتائج بعد",
    "socialFinder.noResultsBody": "ابدأ بحثًا لجمع العناوين والبريد الإلكتروني وأرقام الجوال.",
    "socialFinder.truncated": "تُعرض أول {count} نتيجة. التصدير يشمل الكل.",
    "socialFinder.started": "بدأ البحث",
    "socialFinder.stopped": "تم إيقاف البحث",
    "socialFinder.cleared": "تم مسح النتائج",
    "socialFinder.exported": "تم تصدير {count} نتيجة",
    "socialFinder.exportEmpty": "لا يوجد ما يمكن تصديره بعد.",
    "socialFinder.keywordsRequired": "أضف كلمة مفتاحية واحدة على الأقل.",
    "socialFinder.pauseInvalid": "نطاق التوقف غير صالح.",
    "socialFinder.clearTitle": "مسح النتائج؟",
    "socialFinder.clearBody": "سيؤدي هذا إلى حذف كل النتائج المجمّعة وإعدادات البحث الحالية.",
    "socialFinder.stopFirst": "أوقف البحث قبل المسح.",
    "socialFinder.openFirst": "تعذر فتح صفحة البحث. تحقق من اتصال الإنترنت.",
    "socialFinder.hint": "تُوضع الكلمات بين علامتي اقتباس. تُدمج الصيغ ومرشحات site: بشرط AND.",
    "socialFinder.preview": "معاينة الاستعلامات",
    "socialFinder.previewEmpty": "أضف كلمة مفتاحية لعرض الاستعلامات التي ستُنفذ.",
    "socialFinder.previewCount": "سيتم تنفيذ {count} استعلامًا واحدًا بعد الآخر.",
    "socialFinder.queryProgress": "الاستعلام {current} من {total}"
  });

  var STYLE_ID = "social-finder-style";
  var PAGE_STYLE = [
    ".sf-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }",
    ".sf-grid .field { display: flex; flex-direction: column; gap: 5px; }",
    ".sf-grid .field > span { color: var(--muted); font-size: 11px; font-weight: 500; }",
    ".sf-grid .field input, .sf-grid .field select { height: 34px; padding: 0 9px; border: 1px solid var(--line); border-radius: 8px; background: var(--surface); outline: none; font-size: 12.5px; }",
    ".sf-grid .field input:focus, .sf-grid .field select:focus { border-color: var(--brand-line); box-shadow: 0 0 0 3px var(--brand-soft); }",
    ".sf-grid .field textarea { min-height: 76px; resize: vertical; padding: 8px 9px; border: 1px solid var(--line); border-radius: 8px; background: var(--surface); outline: none; font: 12.5px/1.55 ui-monospace, SFMono-Regular, Consolas, Cairo, \"Courier New\", monospace; direction: ltr; text-align: left; }",
    ".sf-grid .field textarea:focus { border-color: var(--brand-line); box-shadow: 0 0 0 3px var(--brand-soft); }",
    ".sf-span-2 { grid-column: 1 / -1; }",
    ".sf-pause { display: flex; align-items: flex-end; gap: 8px; }",
    ".sf-pause .field { flex: 1; }",
    ".sf-sites { display: flex; flex-wrap: wrap; gap: 8px; }",
    ".sf-site { display: inline-flex; align-items: center; gap: 7px; padding: 7px 11px; border: 1px solid var(--line); border-radius: 999px; background: var(--surface); color: var(--muted); font-size: 12px; cursor: pointer; user-select: none; }",
    ".sf-site input { margin: 0; accent-color: var(--brand); }",
    ".sf-grid .sf-site input[type=checkbox] { width: 15px; height: 15px; min-height: 0; flex: none; padding: 0; border-radius: 4px; }",
    ".sf-site span { white-space: nowrap; }",
    ".sf-grid .field textarea[data-sf-field=\"emails\"], .sf-grid .field textarea[data-sf-field=\"mobile\"] { min-height: 112px; }",
    ".sf-site input:checked + span { color: var(--brand-ink); font-weight: 600; }",
    ".sf-site:has(input:checked) { border-color: var(--brand-line); background: var(--brand-soft); }",
    ".sf-preview { border: 1px dashed var(--line); border-radius: 10px; padding: 10px 12px; background: var(--surface-soft); max-height: 230px; overflow: auto; }",
    ".sf-preview-head { display: flex; justify-content: space-between; gap: 8px; color: var(--muted); font-size: 11px; margin-bottom: 6px; }",
    ".sf-preview-empty { margin: 0; color: var(--muted); font-size: 12px; }",
    ".sf-query { display: flex; gap: 7px; padding: 5px 6px; border-radius: 6px; font: 11.5px/1.55 ui-monospace, SFMono-Regular, Consolas, Cairo, \"Courier New\", monospace; unicode-bidi: plaintext; text-align: start; word-break: break-word; }",
    ".sf-query + .sf-query { border-top: 1px solid var(--line); border-radius: 0; }",
    ".sf-query.active { background: var(--brand-soft); color: var(--brand-ink); }",
    ".sf-query-index { color: var(--muted); flex: 0 0 auto; }",
    ".sf-runbar { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; margin-top: 16px; padding-top: 14px; border-top: 1px solid var(--line); }",
    ".sf-run-status { display: flex; align-items: center; gap: 8px; font-size: 12px; color: var(--muted); flex-wrap: wrap; }",
    ".sf-run-actions { display: flex; gap: 8px; flex-wrap: wrap; }",
    ".sf-status-value { font-size: 16px; }",
    ".sf-results-head { display: flex; align-items: flex-end; justify-content: space-between; gap: 10px; flex-wrap: wrap; margin: 22px 0 10px; }",
    ".sf-results-head h2 { margin: 0; font-size: 15px; font-weight: 650; letter-spacing: -0.01em; }",
    ".sf-results-head p { margin: 2px 0 0; color: var(--muted); font-size: 12px; }",
    "@media (max-width: 720px) { .sf-grid { grid-template-columns: 1fr; } }"
  ].join("\n");
  if (!document.getElementById(STYLE_ID)) {
    var styleElement = document.createElement("style");
    styleElement.id = STYLE_ID;
    styleElement.textContent = PAGE_STYLE;
    document.head.appendChild(styleElement);
  }

  var SOURCES = [
    { value: "", key: "socialFinder.sourceGoogle" },
    { value: "linkedin.com", label: "LinkedIn" },
    { value: "facebook.com", label: "Facebook" },
    { value: "instagram.com", label: "Instagram" },
    { value: "t.me", label: "Telegram" },
    { value: "tiktok.com", label: "TikTok" },
    { value: "youtube.com", label: "YouTube" }
  ];

  var PLATFORMS = [
    { value: "instagram.com", label: "Instagram" },
    { value: "twitter.com", label: "X / Twitter" },
    { value: "facebook.com", label: "Facebook" },
    { value: "tiktok.com", label: "TikTok" },
    { value: "snapchat.com", label: "Snapchat" },
    { value: "linkedin.com", label: "LinkedIn" }
  ];

  var DEFAULTS = {
    mobile: "+966",
    location: "جدة",
    emails: "@gmail.com\n@yahoo.com\n@hotmail.com\n@outlook.sa\n@icloud.com",
    pauseFrom: 7,
    pauseTo: 14
  };

  var form = {
    keywords: "",
    mobile: DEFAULTS.mobile,
    location: DEFAULTS.location,
    source: "",
    sites: [],
    emails: DEFAULTS.emails,
    pauseFrom: DEFAULTS.pauseFrom,
    pauseTo: DEFAULTS.pauseTo
  };

  var state = {
    loaded: false,
    loading: false,
    busy: false,
    running: false,
    status: "idle",
    error: "",
    pages: 0,
    count: 0,
    truncated: false,
    results: [],
    queries: [],
    queryIndex: 0,
    queryCount: 0,
    currentQuery: "",
    engine: "",
    engineKey: "",
    retrying: false,
    retryIn: 0,
    retryAttempt: 0,
    retryMax: 3
  };

  var pollTimer = null;

  function applyState(data) {
    if (!data) return;
    var firstLoad = !state.loaded;
    var previousEngineKey = state.engineKey;
    state.loaded = true;
    state.running = !!data.running;
    state.status = data.status || (state.running ? "running" : "idle");
    state.error = data.error || "";
    state.pages = Number(data.pages) || 0;
    state.count = Number(data.count) || 0;
    state.truncated = !!data.truncated;
    state.results = Array.isArray(data.results) ? data.results : [];
    state.queries = Array.isArray(data.queries) ? data.queries : [];
    state.queryIndex = Math.max(0, Number(data.queryIndex) || 0);
    state.queryCount = Number(data.queryCount) || state.queries.length;
    state.currentQuery = data.currentQuery || "";
    state.engine = data.engine || "";
    state.engineKey = data.engineKey || "";
    state.retrying = !!data.retrying;
    state.retryIn = Number(data.retryIn) || 0;
    state.retryAttempt = Number(data.retryAttempt) || 0;
    state.retryMax = Number(data.retryMax) || 3;
    if (!firstLoad && state.engineKey && previousEngineKey && state.engineKey !== previousEngineKey) {
      toast(t("socialFinder.engineSwitched", { engine: engineLabel(state.engineKey) }), "info");
    }
    if (firstLoad && data.config && typeof data.config === "object" && Object.keys(data.config).length) {
      fillForm(data.config);
    }
  }

  function fillForm(config) {
    form.keywords = config.keywords || "";
    form.mobile = config.mobile != null ? config.mobile : DEFAULTS.mobile;
    form.location = config.location != null ? config.location : DEFAULTS.location;
    form.source = config.source || "";
    form.sites = Array.isArray(config.sites) ? config.sites.slice() : [];
    form.emails = config.emails || DEFAULTS.emails;
    form.pauseFrom = config.pauseFrom != null ? config.pauseFrom : DEFAULTS.pauseFrom;
    form.pauseTo = config.pauseTo != null ? config.pauseTo : DEFAULTS.pauseTo;
  }

  function resetForm() {
    form.keywords = "";
    form.mobile = DEFAULTS.mobile;
    form.location = DEFAULTS.location;
    form.source = "";
    form.sites = [];
    form.emails = DEFAULTS.emails;
    form.pauseFrom = DEFAULTS.pauseFrom;
    form.pauseTo = DEFAULTS.pauseTo;
  }

  function readForm() {
    document.querySelectorAll("[data-sf-field]").forEach(function (element) {
      form[element.getAttribute("data-sf-field")] = element.value;
    });
    var sites = [];
    document.querySelectorAll("[data-sf-site]").forEach(function (element) {
      if (element.checked) sites.push(element.getAttribute("data-sf-site"));
    });
    form.sites = sites;
  }

  function statusText() {
    var key = {
      idle: "socialFinder.statusIdle",
      running: "socialFinder.statusRunning",
      stopping: "socialFinder.statusStopping",
      stopped: "socialFinder.statusStopped",
      finished: "socialFinder.statusFinished",
      blocked: "socialFinder.statusBlocked",
      error: "socialFinder.statusError"
    }[state.status] || "socialFinder.statusIdle";
    return t(key);
  }

  function engineLabel(key) {
    var map = {
      "google-sa": "socialFinder.engineGoogleSa",
      "google": "socialFinder.engineGoogle",
      "bing": "socialFinder.engineBing",
      "duckduckgo": "socialFinder.engineDuckDuckGo"
    };
    if (!key) return t("socialFinder.engineUnknown");
    return t(map[key] || "socialFinder.engineUnknown");
  }

  function engineBadge() {
    if (!state.engineKey) return "";
    return "<span class=\"badge proxy\">" + esc(t("socialFinder.engine")) + ": " + esc(engineLabel(state.engineKey)) + "</span>";
  }

  function retryText() {
    return t("socialFinder.retrying", {
      engine: engineLabel(state.engineKey),
      seconds: num(state.retryIn),
      attempt: num(state.retryAttempt),
      max: num(state.retryMax)
    });
  }

  function statusFoot() {
    if (state.retrying) return retryText();
    if (state.running || state.status === "stopping") {
      var text = t("socialFinder.statusFootRunning");
      if (state.running && state.queryCount > 1) {
        text += " · " + t("socialFinder.queryProgress", {
          current: num(Math.min(state.queryIndex + 1, state.queryCount)),
          total: num(state.queryCount)
        });
      }
      return text;
    }
    if (state.status === "blocked") return t("socialFinder.statusFootBlocked");
    if (state.status === "finished" || state.status === "stopped") return t("socialFinder.statusFootDone");
    return t("socialFinder.statusFootIdle");
  }

  function statusBadge() {
    var kind = state.status === "error" || state.status === "blocked" ? "danger"
      : state.status === "running" || state.status === "finished" ? "default" : "proxy";
    return "<span class=\"badge " + kind + "\">" + esc(statusText()) + "</span>";
  }

  function sourceOptions() {
    return SOURCES.map(function (source) {
      var label = source.key ? t(source.key) : source.label;
      return "<option value=\"" + esc(source.value) + "\"" + (form.source === source.value ? " selected" : "") + ">" + esc(label) + "</option>";
    }).join("");
  }

  function platformOptions() {
    return PLATFORMS.map(function (platform) {
      var checked = form.sites.indexOf(platform.value) >= 0 ? " checked" : "";
      return "<label class=\"sf-site\"><input type=\"checkbox\" data-sf-site=\"" + esc(platform.value) + "\"" + checked + "><span>" + esc(platform.label) + "</span></label>";
    }).join("");
  }

  // Mirrors the query builder in YajesForm.SocialFinder.cs.
  function cleanTerm(value) {
    return String(value == null ? "" : value).replace(/[\r\n"]/g, " ").replace(/\s+/g, " ").trim();
  }

  function keywordLines(text) {
    return String(text || "").split(/\r?\n/).map(cleanTerm).filter(function (line) {
      return line.length > 0;
    });
  }

  function normalizeSite(value) {
    var site = String(value || "").trim().toLowerCase();
    if (!site) return "";
    var scheme = site.indexOf("://");
    if (scheme >= 0) site = site.slice(scheme + 3);
    var slash = site.indexOf("/");
    if (slash >= 0) site = site.slice(0, slash);
    var at = site.lastIndexOf("@");
    if (at >= 0) site = site.slice(at + 1);
    if (site.indexOf("www.") === 0) site = site.slice(4);
    return /^([a-z0-9-]+\.)+[a-z]{2,}$/.test(site) ? site : "";
  }

  function expandSite(site) {
    if (site === "twitter.com") return [site, "x.com"];
    if (site === "x.com") return [site, "twitter.com"];
    return [site];
  }

  function selectedSites() {
    var sites = [];
    function add(value) {
      var site = normalizeSite(value);
      if (site && sites.indexOf(site) < 0) sites.push(site);
    }
    (form.sites || []).forEach(add);
    add(form.source);
    return sites;
  }

  function siteFilter() {
    var parts = [];
    selectedSites().forEach(function (site) {
      expandSite(site).forEach(function (expanded) {
        var part = "site:" + expanded;
        if (parts.indexOf(part) < 0) parts.push(part);
      });
    });
    if (!parts.length) return "";
    return parts.length === 1 ? parts[0] : "(" + parts.join(" OR ") + ")";
  }

  function quotedTerms(text) {
    var terms = [];
    keywordLines(text).forEach(function (line) {
      var quoted = "\"" + line + "\"";
      if (terms.indexOf(quoted) < 0) terms.push(quoted);
    });
    return terms;
  }

  function orGroup(terms) {
    if (!terms.length) return "";
    return terms.length === 1 ? terms[0] : "(" + terms.join(" OR ") + ")";
  }

  function contactFilter() {
    var groups = [];
    var mobile = orGroup(quotedTerms(form.mobile));
    if (mobile) groups.push(mobile);
    var emails = orGroup(quotedTerms(form.emails));
    if (emails) groups.push(emails);
    return groups.join(" ");
  }

  function buildQueries() {
    var queries = [];
    var place = cleanTerm(form.location);
    var site = siteFilter();
    var contact = contactFilter();
    keywordLines(form.keywords).forEach(function (keyword) {
      var quoted = "\"" + keyword + "\"";
      var variants = [quoted];
      if (keyword.toLowerCase().indexOf("السعودية") < 0) variants.push(quoted + " السعودية");
      if (place && keyword.toLowerCase().indexOf(place.toLowerCase()) < 0) variants.push(quoted + " " + place);
      variants.forEach(function (variant) {
        var query = variant;
        if (site) query += " " + site;
        if (contact) query += " " + contact;
        query = query.replace(/\s+/g, " ").trim();
        if (query && queries.indexOf(query) < 0) queries.push(query);
      });
    });
    return queries;
  }

  function previewQueries() {
    if (state.running && state.queries.length) return state.queries;
    return buildQueries();
  }

  function previewBody() {
    var queries = previewQueries();
    if (!queries.length) {
      return "<p class=\"sf-preview-empty\">" + esc(t("socialFinder.previewEmpty")) + "</p>";
    }
    var rows = queries.map(function (query, index) {
      var active = state.running && index === state.queryIndex;
      return "<div class=\"sf-query" + (active ? " active" : "") + "\"><span class=\"sf-query-index\">" + num(index + 1) + ".</span><span>" + esc(query) + "</span></div>";
    }).join("");
    return "<div class=\"sf-preview-head\"><span>" + esc(t("socialFinder.previewCount", { count: num(queries.length) })) + "</span></div>" + rows;
  }

  function refreshPreview() {
    var box = document.getElementById("sf-preview");
    if (box) box.innerHTML = previewBody();
  }

  function resultsTable() {
    if (!state.results.length) {
      return "<div class=\"card\">" + emptyState("search", t("socialFinder.noResults"), t("socialFinder.noResultsBody"), "") + "</div>";
    }
    var rows = state.results.map(function (row) {
      return "<tr>" +
        "<td class=\"muted\">" + num(row.index) + "</td>" +
        "<td>" + (row.title ? esc(row.title) : "&mdash;") + "</td>" +
        "<td class=\"mono\">" + (row.email ? esc(row.email) : "&mdash;") + "</td>" +
        "<td class=\"mono\">" + (row.mobile ? esc(row.mobile) : "&mdash;") + "</td>" +
        "</tr>";
    }).join("");
    var footer = state.truncated
      ? "<div class=\"table-footer\"><span>" + esc(t("socialFinder.truncated", { count: num(state.results.length) })) + "</span></div>"
      : "";
    return "<div class=\"table-wrap\"><table>" +
      "<colgroup><col style=\"width:56px\"><col><col style=\"width:28%\"><col style=\"width:20%\"></colgroup>" +
      "<thead><tr><th>#</th><th>" + esc(t("socialFinder.colTitle")) + "</th><th>" + esc(t("socialFinder.colEmail")) + "</th><th>" + esc(t("socialFinder.colMobile")) + "</th></tr></thead>" +
      "<tbody>" + rows + "</tbody></table>" + footer + "</div>";
  }

  function renderPage() {
    var busy = state.busy;
    var running = state.running;
    var disabled = running || busy ? " disabled" : "";
    var stopDisabled = running ? "" : " disabled";
    var hasResults = state.count > 0;
    var retryBlock = state.retrying
      ? "<div class=\"notice mb-16\">" + icon("refresh") + "<span>" + esc(retryText()) + "</span></div>"
      : "";
    var errorBlock = state.error
      ? "<div class=\"notice warning mb-16\">" + icon("alert") + "<span>" + esc(state.error) + "</span></div>"
      : "";
    return "<div class=\"page\" id=\"sf-page\">" +
      header("socialFinder.title", "socialFinder.subtitle",
        "<button class=\"button ghost\" data-route=\"tools\">" + icon("arrow") + esc(t("socialFinder.back")) + "</button>" +
        "<button class=\"button primary\" data-action=\"social-finder-export\"" + (hasResults && !running ? "" : " disabled") + ">" + icon("download") + esc(t("socialFinder.export")) + "</button>") +
      "<div class=\"card pad mb-16\">" +
        "<div class=\"sf-grid\">" +
          "<label class=\"field sf-span-2\"><span>" + esc(t("socialFinder.keywords")) + "</span><textarea data-sf-field=\"keywords\" spellcheck=\"false\" placeholder=\"مطعم&#10;web developer\" dir=\"ltr\">" + esc(form.keywords) + "</textarea></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.mobile")) + "</span><textarea data-sf-field=\"mobile\" spellcheck=\"false\" placeholder=\"+966\n+971\" dir=\"ltr\">" + esc(form.mobile) + "</textarea></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.emails")) + "</span><textarea data-sf-field=\"emails\" spellcheck=\"false\" placeholder=\"@gmail.com\" dir=\"ltr\">" + esc(form.emails) + "</textarea></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.location")) + "</span><input type=\"text\" data-sf-field=\"location\" value=\"" + esc(form.location) + "\" placeholder=\"" + esc(t("socialFinder.locationPlaceholder")) + "\" maxlength=\"120\" autocomplete=\"off\"></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.source")) + "</span><select data-sf-field=\"source\">" + sourceOptions() + "</select></label>" +
          "<div class=\"field sf-span-2\"><span>" + esc(t("socialFinder.platforms")) + "</span><div class=\"sf-sites\">" + platformOptions() + "</div><span class=\"text-xs subtle\">" + esc(t("socialFinder.platformsHint")) + "</span></div>" +
          "<div class=\"field sf-span-2\"><span>" + esc(t("socialFinder.pause")) + "</span><div class=\"sf-pause\" data-pace-normal='{\"waitFrom\":7,\"waitTo\":14}' data-pace-gap=\"" + esc(t("socialFinder.paceGap")) + "\">" +
            "<label class=\"field\"><span>" + esc(t("socialFinder.pauseFrom")) + "</span><input type=\"number\" data-sf-field=\"pauseFrom\" data-pace=\"waitFrom\" value=\"" + esc(form.pauseFrom) + "\" min=\"0\" max=\"3600\" step=\"1\"></label>" +
            "<label class=\"field\"><span>" + esc(t("socialFinder.pauseTo")) + "</span><input type=\"number\" data-sf-field=\"pauseTo\" data-pace=\"waitTo\" value=\"" + esc(form.pauseTo) + "\" min=\"0\" max=\"3600\" step=\"1\"></label>" +
          "</div></div>" +
          "<div class=\"field sf-span-2\"><span>" + esc(t("socialFinder.preview")) + "</span><div class=\"sf-preview\" id=\"sf-preview\">" + previewBody() + "</div></div>" +
        "</div>" +
        "<div class=\"sf-runbar\">" +
          "<div class=\"sf-run-status\">" + statusBadge() + engineBadge() + "<span>" + esc(statusFoot()) + "</span>" + (running ? "<span class=\"spinner\"></span>" : "") + "</div>" +
          "<div class=\"sf-run-actions\">" +
            "<button class=\"button primary\" data-action=\"social-finder-start\"" + disabled + ">" + icon("play") + esc(t("socialFinder.start")) + "</button>" +
            "<button class=\"button danger\" data-action=\"social-finder-stop\"" + stopDisabled + ">" + icon("x") + esc(t("socialFinder.stop")) + "</button>" +
          "</div>" +
        "</div>" +
      "</div>" +
      retryBlock +
      errorBlock +
      "<div class=\"stat-grid\" style=\"grid-template-columns:repeat(3,minmax(0,1fr))\">" +
        "<div class=\"stat\"><div class=\"stat-top\"><span>" + esc(t("socialFinder.status")) + "</span><span class=\"stat-icon\">" + icon("activity") + "</span></div><div class=\"stat-value sf-status-value\">" + esc(statusText()) + "</div><div class=\"stat-foot\">" + esc(statusFoot()) + "</div></div>" +
        "<div class=\"stat\"><div class=\"stat-top\"><span>" + esc(t("socialFinder.pages")) + "</span><span class=\"stat-icon\">" + icon("search") + "</span></div><div class=\"stat-value\">" + num(state.pages) + "</div><div class=\"stat-foot\">" + esc(t("socialFinder.pagesFoot")) + "</div></div>" +
        "<div class=\"stat\"><div class=\"stat-top\"><span>" + esc(t("socialFinder.found")) + "</span><span class=\"stat-icon\">" + icon("contacts") + "</span></div><div class=\"stat-value\">" + num(state.count) + "</div><div class=\"stat-foot\">" + esc(t("socialFinder.foundFoot")) + "</div></div>" +
      "</div>" +
      "<div class=\"sf-results-head\"><div><h2>" + esc(t("socialFinder.resultsTitle")) + "</h2><p>" + esc(t("socialFinder.resultsSubtitle")) + "</p></div>" +
        "<div class=\"toolbar-right\"><span class=\"text-xs subtle\">" + esc(t("socialFinder.hint")) + "</span><button class=\"button danger\" data-action=\"social-finder-clear\"" + (hasResults && !running ? "" : " disabled") + ">" + icon("trash") + esc(t("socialFinder.clear")) + "</button></div>" +
      "</div>" +
      "<div id=\"sf-results\">" + resultsTable() + "</div>" +
    "</div>";
  }

  function stopPolling() {
    if (pollTimer) {
      clearInterval(pollTimer);
      pollTimer = null;
    }
  }

  function startPolling() {
    stopPolling();
    pollTimer = setInterval(function () {
      if (!document.getElementById("sf-page")) {
        stopPolling();
        return;
      }
      if (!state.running) {
        stopPolling();
        return;
      }
      refreshState(true);
    }, 1600);
  }

  function refreshState(silent) {
    if (state.loading) return;
    state.loading = true;
    bridge.send("social-finder.state", {}, 30000).then(function (data) {
      applyState(data);
      if (state.running) startPolling(); else stopPolling();
      render();
    }).catch(function (error) {
      if (!silent) toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      state.loading = false;
    });
  }

  function startSearch() {
    if (state.running || state.busy) return;
    readForm();
    if (!String(form.keywords || "").trim()) {
      toast(t("socialFinder.keywordsRequired"), "warning");
      return;
    }
    var pauseFrom = Math.max(0, parseInt(form.pauseFrom, 10) || 0);
    var pauseTo = Math.max(pauseFrom, parseInt(form.pauseTo, 10) || 0);
    state.busy = true;
    render();
    bridge.send("social-finder.start", {
      keywords: form.keywords,
      mobile: form.mobile,
      location: form.location,
      source: form.source,
      sites: form.sites,
      emails: form.emails,
      pauseFrom: pauseFrom,
      pauseTo: pauseTo
    }, 60000).then(function (data) {
      applyState(data);
      toast(t("socialFinder.started"), "success");
      startPolling();
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      state.busy = false;
      render();
    });
  }

  function stopSearch() {
    if (!state.running) return;
    bridge.send("social-finder.stop", {}, 30000).then(function (data) {
      applyState(data);
      toast(state.running ? t("socialFinder.statusStopping") : t("socialFinder.stopped"), "info");
      render();
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function clearResults() {
    if (state.running) {
      toast(t("socialFinder.stopFirst"), "warning");
      return;
    }
    ui.showModal(t("socialFinder.clearTitle"), t("socialFinder.clearBody"), [
      { label: t("modal.cancel") },
      {
        label: t("modal.remove"),
        kind: "primary",
        onClick: function () {
          bridge.send("social-finder.clear", {}, 60000).then(function (data) {
            applyState(data);
            resetForm();
            stopPolling();
            toast(t("socialFinder.cleared"), "success");
            render();
          }).catch(function (error) {
            toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
        }
      }
    ]);
  }

  function exportResults() {
    if (!state.count) {
      toast(t("socialFinder.exportEmpty"), "warning");
      return;
    }
    bridge.send("social-finder.export", {}, 120000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      toast(t("socialFinder.exported", { count: num(data.exported) }), "success");
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  window.YAJES.registerToolPage("social-finder", {
    titleKey: "socialFinder.title",
    render: renderPage,
    bind: function () {
      document.querySelectorAll("[data-sf-field]").forEach(function (element) {
        var handler = function () {
          form[element.getAttribute("data-sf-field")] = element.value;
          refreshPreview();
        };
        element.addEventListener("input", handler);
        element.addEventListener("change", handler);
      });
      document.querySelectorAll("[data-sf-site]").forEach(function (element) {
        element.addEventListener("change", function () {
          var value = element.getAttribute("data-sf-site");
          var index = form.sites.indexOf(value);
          if (element.checked && index < 0) form.sites.push(value);
          if (!element.checked && index >= 0) form.sites.splice(index, 1);
          refreshPreview();
        });
      });
      if (!state.loaded) {
        refreshState();
      } else if (state.running) {
        startPolling();
      }
    },
    actions: {
      "social-finder-start": function () {
        startSearch();
      },
      "social-finder-stop": function () {
        stopSearch();
      },
      "social-finder-clear": function () {
        clearResults();
      },
      "social-finder-export": function () {
        exportResults();
      }
    }
  });
})();
