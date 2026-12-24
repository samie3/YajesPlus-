(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "groupFinder.title": "Group Finder",
    "groupFinder.subtitle": "Search public WhatsApp invite links for Saudi cities and topics. Queries are generated automatically and only real invite links are kept.",
    "groupFinder.back": "All tools",
    "groupFinder.citiesTitle": "Cities",
    "groupFinder.citiesHint": "Pick one or more Saudi cities. All are selected by default.",
    "groupFinder.citiesAll": "Select all",
    "groupFinder.citiesNone": "Clear",
    "groupFinder.keywordsTitle": "Keywords",
    "groupFinder.keywordsHint": "One keyword per line. Arabic and English variants are both useful.",
    "groupFinder.keywordsPlaceholder": "قروبات واتساب\nمجموعات واتساب\nwhatsapp groups",
    "groupFinder.dorksTitle": "Search queries",
    "groupFinder.dorksHint": "These queries run in order with site:chat.whatsapp.com. Review them before searching.",
    "groupFinder.dorkCount": "{count} queries",
    "groupFinder.dorksEmpty": "Add a keyword or choose a city to see the queries.",
    "groupFinder.search": "Search",
    "groupFinder.stop": "Stop",
    "groupFinder.starting": "Starting…",
    "groupFinder.searching": "Searching…",
    "groupFinder.stopping": "Stopping…",
    "groupFinder.idle": "Ready to search",
    "groupFinder.finished": "The search finished. Every query was checked.",
    "groupFinder.stopped": "The search was stopped.",
    "groupFinder.blocked": "Every search engine blocked the search. Wait a few minutes and try again.",
    "groupFinder.engine": "Engine: {engine}",
    "groupFinder.error": "The search stopped with an error: {message}",
    "groupFinder.progress": "Query {index} of {total}",
    "groupFinder.logTitle": "Search log",
    "groupFinder.logHint": "Results for each query: found, and new after removing duplicates.",
    "groupFinder.logEmpty": "The per-query log appears here once the search starts.",
    "groupFinder.logFound": "{count} found",
    "groupFinder.logNew": "{count} new",
    "groupFinder.logOk": "Done",
    "groupFinder.logBlocked": "Blocked",
    "groupFinder.logError": "Failed",
    "groupFinder.logRetrying": "Retrying",
    "groupFinder.logSwitched": "Switched",
    "groupFinder.logRetryNote": "Retrying in {seconds}s with {engine}…",
    "groupFinder.logSwitchedNote": "Switched to {engine}.",
    "groupFinder.results": "Results",
    "groupFinder.sourceNote": "Only links that point to chat.whatsapp.com are kept, and every link appears once.",
    "groupFinder.found": "{count} groups found",
    "groupFinder.emptyTitle": "No groups yet",
    "groupFinder.emptyBody": "Choose cities, enter keywords and press Search. Groups appear here as they are found.",
    "groupFinder.groupName": "Group name",
    "groupFinder.link": "Link",
    "groupFinder.showing": "Showing the first {count} results.",
    "groupFinder.saveExcel": "Save to Excel",
    "groupFinder.sendToJoiner": "Send to Group Joiner",
    "groupFinder.clear": "Clear",
    "groupFinder.joinTitle": "Save or join",
    "groupFinder.joinBody": "Save the list to an Excel file, or send the links to Group Joiner to join the groups.",
    "groupFinder.needKeyword": "Add at least one keyword or city.",
    "groupFinder.noResults": "Search for groups first.",
    "groupFinder.exported": "Saved {count} groups to {path}",
    "groupFinder.joinerSent": "{count} links sent to Group Joiner.",
    "groupFinder.cleared": "Results cleared.",
    "groupFinder.clearTitle": "Clear results?",
    "groupFinder.clearBody": "This stops the search and removes every group found so far.",
    "groupFinder.startFailed": "The search could not start."
  });

  YAJES.i18n.add("ar", {
    "groupFinder.title": "البحث عن المجموعات",
    "groupFinder.subtitle": "ابحث عن روابط دعوة واتساب العامة لمدن ومجالات سعودية. تُولَّد الاستعلامات تلقائيًا ولا تُحفظ إلا روابط الدعوة الحقيقية.",
    "groupFinder.back": "كل الأدوات",
    "groupFinder.citiesTitle": "المدن",
    "groupFinder.citiesHint": "اختر مدينة سعودية أو أكثر. جميع المدن محددة افتراضيًا.",
    "groupFinder.citiesAll": "تحديد الكل",
    "groupFinder.citiesNone": "إلغاء التحديد",
    "groupFinder.keywordsTitle": "الكلمات المفتاحية",
    "groupFinder.keywordsHint": "كلمة واحدة في كل سطر. الصيغ العربية والإنجليزية مفيدة معًا.",
    "groupFinder.keywordsPlaceholder": "قروبات واتساب\nمجموعات واتساب\nwhatsapp groups",
    "groupFinder.dorksTitle": "استعلامات البحث",
    "groupFinder.dorksHint": "تُنفَّذ هذه الاستعلامات بالترتيب مع site:chat.whatsapp.com. راجعها قبل البحث.",
    "groupFinder.dorkCount": "{count} استعلامًا",
    "groupFinder.dorksEmpty": "أضف كلمة مفتاحية أو اختر مدينة لعرض الاستعلامات.",
    "groupFinder.search": "بحث",
    "groupFinder.stop": "إيقاف",
    "groupFinder.starting": "جارٍ البدء…",
    "groupFinder.searching": "جارٍ البحث…",
    "groupFinder.stopping": "جارٍ الإيقاف…",
    "groupFinder.idle": "جاهز للبحث",
    "groupFinder.finished": "انتهى البحث. تم فحص جميع الاستعلامات.",
    "groupFinder.stopped": "تم إيقاف البحث.",
    "groupFinder.blocked": "حجبت جميع محركات البحث البحث. انتظر بضع دقائق ثم أعد المحاولة.",
    "groupFinder.engine": "المحرك: {engine}",
    "groupFinder.error": "توقف البحث بخطأ: {message}",
    "groupFinder.progress": "الاستعلام {index} من {total}",
    "groupFinder.logTitle": "سجل البحث",
    "groupFinder.logHint": "نتائج كل استعلام: ما وُجد، والجديد بعد إزالة المكرر.",
    "groupFinder.logEmpty": "يظهر سجل كل استعلام هنا بعد بدء البحث.",
    "groupFinder.logFound": "الموجود {count}",
    "groupFinder.logNew": "الجديد {count}",
    "groupFinder.logOk": "تم",
    "groupFinder.logBlocked": "محجوب",
    "groupFinder.logError": "فشل",
    "groupFinder.logRetrying": "إعادة المحاولة",
    "groupFinder.logSwitched": "تم التبديل",
    "groupFinder.logRetryNote": "إعادة المحاولة خلال {seconds} ثانية باستخدام {engine}…",
    "groupFinder.logSwitchedNote": "تم التبديل إلى {engine}.",
    "groupFinder.results": "النتائج",
    "groupFinder.sourceNote": "تُحفظ فقط الروابط التي تشير إلى chat.whatsapp.com، ويظهر كل رابط مرة واحدة.",
    "groupFinder.found": "تم العثور على {count} مجموعة",
    "groupFinder.emptyTitle": "لا توجد مجموعات بعد",
    "groupFinder.emptyBody": "اختر المدن وأدخل الكلمات المفتاحية ثم اضغط بحث. تظهر المجموعات هنا فور العثور عليها.",
    "groupFinder.groupName": "اسم المجموعة",
    "groupFinder.link": "رابط",
    "groupFinder.showing": "عرض أول {count} نتيجة.",
    "groupFinder.saveExcel": "حفظ في Excel",
    "groupFinder.sendToJoiner": "إرسال إلى منضم المجموعات",
    "groupFinder.clear": "مسح",
    "groupFinder.joinTitle": "الحفظ أو الانضمام",
    "groupFinder.joinBody": "احفظ القائمة في ملف Excel، أو أرسل الروابط إلى منضم المجموعات للانضمام إليها.",
    "groupFinder.needKeyword": "أضف كلمة مفتاحية واحدة على الأقل أو اختر مدينة.",
    "groupFinder.noResults": "ابحث عن المجموعات أولًا.",
    "groupFinder.exported": "تم حفظ {count} مجموعة في {path}",
    "groupFinder.joinerSent": "تم إرسال {count} رابط إلى منضم المجموعات.",
    "groupFinder.cleared": "تم مسح النتائج.",
    "groupFinder.clearTitle": "مسح النتائج؟",
    "groupFinder.clearBody": "سيؤدي هذا إلى إيقاف البحث وحذف كل المجموعات التي تم العثور عليها.",
    "groupFinder.startFailed": "تعذر بدء البحث."
  });

  var HANDOFF_KEY = "yajes.groupJoinerHandoff";
  var STYLE_ID = "group-finder-page-style";
  var MAX_RENDERED = 400;
  var MAX_DORKS = 60;

  var ENGINE_NAMES = {
    "google.com.sa": "Google SA",
    "google.com": "Google",
    "bing.com": "Bing",
    "duckduckgo.com": "DuckDuckGo"
  };

  function engineName(id) {
    var key = String(id || "").toLowerCase();
    return ENGINE_NAMES[key] || (key || "Google SA");
  }

  var CITIES = [
    { id: "jeddah", term: "جدة", en: "Jeddah", ar: "جدة" },
    { id: "riyadh", term: "الرياض", en: "Riyadh", ar: "الرياض" },
    { id: "makkah", term: "مكة", en: "Makkah", ar: "مكة" },
    { id: "madinah", term: "المدينة", en: "Madinah", ar: "المدينة" },
    { id: "dammam", term: "الدمام", en: "Dammam", ar: "الدمام" },
    { id: "khobar", term: "الخبر", en: "Khobar", ar: "الخبر" },
    { id: "taif", term: "الطائف", en: "Taif", ar: "الطائف" },
    { id: "abha", term: "أبها", en: "Abha", ar: "أبها" },
    { id: "buraydah", term: "بريدة", en: "Buraydah", ar: "بريدة" },
    { id: "tabuk", term: "تبوك", en: "Tabuk", ar: "تبوك" },
    { id: "hail", term: "حائل", en: "Hail", ar: "حائل" }
  ];

  var DEFAULT_KEYWORDS = [
    "قروبات واتساب",
    "مجموعات واتساب",
    "جروبات واتساب",
    "whatsapp groups",
    "whatsapp group links"
  ];

  var gf = {
    keywords: DEFAULT_KEYWORDS.join("\n"),
    cities: CITIES.map(function (city) { return city.id; }),
    dorks: [],
    dorksKey: null,
    rows: [],
    log: [],
    running: false,
    stopping: false,
    busy: false,
    exporting: false,
    loaded: false,
    wasRunning: false,
    status: "idle",
    error: "",
    engine: "",
    progress: { index: 0, total: 0 }
  };
  gf.dorks = buildDorks();

  var pollTimer = null;
  var pollBusy = false;
  var previewTimer = null;

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name) {
    return ui.icon(name);
  }

  function lang() {
    var state = ui.state();
    return state && state.language === "ar" ? "ar" : "en";
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function cityLabel(city) {
    return lang() === "ar" ? city.ar : city.en;
  }

  function selectedCities() {
    return CITIES.filter(function (city) {
      return gf.cities.indexOf(city.id) >= 0;
    });
  }

  function parseKeywords() {
    var seen = {};
    var out = [];
    String(gf.keywords || "").split(/\r?\n/).forEach(function (line) {
      var word = line.replace(/["\u0000-\u001f]/g, " ").replace(/\s+/g, " ").trim();
      if (!word) return;
      if (word.length > 80) word = word.substring(0, 80).trim();
      var key = word.toLowerCase();
      if (seen[key]) return;
      seen[key] = true;
      out.push(word);
    });
    return out.slice(0, 12);
  }

  function buildDorks() {
    var keywords = parseKeywords();
    var cities = selectedCities();
    var out = [];
    var seen = {};
    function add(parts) {
      var query = ("site:chat.whatsapp.com " + parts.join(" ")).replace(/\s+/g, " ").trim();
      var key = query.toLowerCase();
      if (seen[key]) return;
      seen[key] = true;
      out.push(query);
    }
    // Broad city sweeps first so every selected city is covered early.
    cities.forEach(function (city) {
      add(['"' + city.term + '"']);
    });
    cities.forEach(function (city) {
      add(['"' + city.term + '"', "واتساب"]);
    });
    keywords.forEach(function (keyword) {
      add(['"' + keyword + '"']);
    });
    // Keyword + city combinations, interleaved so all cities share the budget.
    keywords.forEach(function (keyword) {
      cities.forEach(function (city) {
        add(['"' + keyword + '"', '"' + city.term + '"']);
      });
    });
    return out.slice(0, MAX_DORKS);
  }

  function rebuildDorks() {
    gf.dorks = buildDorks();
    paintDorks(true);
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".gf-page .gf-setup{display:flex;flex-direction:column;gap:12px}",
      ".gf-block-head{display:flex;align-items:flex-start;gap:10px;flex-wrap:wrap}",
      ".gf-block-head .gf-block-copy{flex:1 1 220px;min-width:0}",
      ".gf-block-head h2{margin:0;font-size:14px}",
      ".gf-block-head p{margin:2px 0 0}",
      ".gf-step{width:28px;height:28px;border-radius:9px;background:var(--brand-soft);color:var(--brand-ink);display:inline-flex;align-items:center;justify-content:center;font-size:12px;font-weight:700;flex:0 0 28px}",
      ".gf-mini-actions{display:flex;gap:6px;flex-wrap:wrap}",
      ".gf-cities{display:flex;flex-wrap:wrap;gap:8px}",
      ".gf-city{display:inline-flex;align-items:center;gap:7px;padding:6px 10px;border:1px solid var(--line);border-radius:999px;cursor:pointer;font-size:12px;user-select:none;background:var(--surface)}",
      ".gf-city.active{border-color:var(--brand-line);background:var(--brand-soft);color:var(--brand-ink)}",
      ".gf-city input{accent-color:var(--brand);margin:0}",
      ".gf-keywords{width:100%;min-height:96px;resize:vertical;padding:9px 11px;border:1px solid var(--line);border-radius:9px;background:var(--surface);color:var(--ink);outline:none;font:12.5px/1.6 ui-monospace,SFMono-Regular,Consolas, Cairo, \"Courier New\",monospace}",
      ".gf-keywords:focus{border-color:var(--brand-line);box-shadow:0 0 0 3px var(--brand-soft)}",
      ".gf-dorks{max-height:230px;overflow:auto;border:1px solid var(--line);border-radius:9px;background:var(--surface-soft);padding:8px 10px}",
      ".gf-dork-list{margin:0;padding-inline-start:22px;display:flex;flex-direction:column;gap:4px}",
      ".gf-dork-list code{font-size:11.5px;word-break:break-word}",
      ".gf-runbar{display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;padding-top:4px}",
      ".gf-status{display:inline-flex;align-items:center;gap:7px;min-height:24px;flex-wrap:wrap}",
      ".gf-actions{display:flex;gap:8px;flex-wrap:wrap}",
      ".gf-log-card,.gf-results-card{padding:14px 16px 16px;margin-top:16px}",
      ".gf-card-head{display:flex;align-items:flex-start;justify-content:space-between;gap:12px;flex-wrap:wrap}",
      ".gf-card-head h2{margin:0;font-size:14px}",
      ".gf-card-head p{margin:2px 0 0}",
      ".gf-progress{height:6px;border-radius:999px;background:var(--surface-strong);overflow:hidden;margin:12px 0}",
      ".gf-progress span{display:block;height:100%;background:var(--brand);transition:width .3s ease}",
      ".gf-log{max-height:300px;overflow:auto;display:flex;flex-direction:column;gap:6px}",
      ".gf-log-row{display:grid;grid-template-columns:30px minmax(0,1fr) auto auto;gap:8px;align-items:center;padding:6px 8px;border:1px solid var(--line);border-radius:8px;font-size:11.5px}",
      ".gf-log-row.blocked,.gf-log-row.error{border-color:#f3b7b1;background:var(--danger-soft)}",
      ".gf-log-row.retrying{border-color:#f2d18b;background:var(--warning-soft)}",
      ".gf-log-row.switched{border-color:var(--brand-line);background:var(--brand-soft)}",
      ".gf-log-index{color:var(--muted);text-align:center}",
      ".gf-log-dork-wrap{display:flex;flex-direction:column;gap:2px;min-width:0}",
      ".gf-log-dork{font-size:11px;word-break:break-word}",
      ".gf-log-engine{font-size:10px;color:var(--muted)}",
      ".gf-log-note{font-size:10.5px;color:var(--warning)}",
      ".gf-log-counts{color:var(--ink-soft);white-space:nowrap}",
      ".gf-results-body{min-height:110px;margin-top:12px}",
      ".gf-table{max-height:360px;overflow:auto}",
      ".gf-link{word-break:break-all;direction:ltr;text-align:left}",
      "html[dir=\"rtl\"] .gf-link{text-align:right}",
      ".gf-join-card{margin-top:16px}",
      ".gf-running-dot{width:8px;height:8px;border-radius:50%;background:var(--brand);animation:gf-pulse 1.1s ease-in-out infinite}",
      "@keyframes gf-pulse{0%,100%{opacity:.3}50%{opacity:1}}",
      "@media (max-width:720px){.gf-log-row{grid-template-columns:24px minmax(0,1fr)}.gf-log-counts{grid-column:2}.gf-log-row .badge{justify-self:start}}"
    ].join("\n");
    document.head.appendChild(style);
  }

  function blockHead(number, titleKey, hintKey, extra) {
    return '<div class="gf-block-head"><span class="gf-step">' + number + "</span>" +
      '<div class="gf-block-copy"><h2>' + esc(t(titleKey)) + "</h2><p>" + esc(t(hintKey)) + "</p></div>" +
      (extra || "") + "</div>";
  }

  function cityChip(city) {
    var checked = gf.cities.indexOf(city.id) >= 0;
    return '<label class="gf-city' + (checked ? " active" : "") + '" title="' + esc(city.term) + '">' +
      '<input type="checkbox" data-gf-city="' + esc(city.id) + '"' + (checked ? " checked" : "") + ">" +
      "<span>" + esc(cityLabel(city)) + "</span></label>";
  }

  function dorksHtml() {
    if (!gf.dorks.length) {
      return '<div class="empty-inline">' + esc(t("groupFinder.dorksEmpty")) + "</div>";
    }
    return '<ol class="gf-dork-list">' + gf.dorks.map(function (dork) {
      return '<li><code dir="ltr">' + esc(dork) + "</code></li>";
    }).join("") + "</ol>";
  }

  function engineHtml() {
    if (!gf.engine) return "";
    return '<span class="badge proxy gf-engine-badge">' + esc(t("groupFinder.engine", { engine: engineName(gf.engine) })) + "</span>";
  }

  function statusHtml() {
    var status;
    if (gf.busy) {
      status = '<span class="badge default">' + esc(t("groupFinder.starting")) + "</span>";
    } else if (gf.running) {
      status = '<span class="badge default"><span class="gf-running-dot"></span>' + esc(t("groupFinder.searching")) + "</span>";
    } else if (gf.stopping) {
      status = '<span class="badge default">' + esc(t("groupFinder.stopping")) + "</span>";
    } else if (gf.status === "blocked") {
      status = '<span class="badge proxy">' + esc(t("groupFinder.blocked")) + "</span>";
    } else if (gf.status === "error") {
      status = '<span class="badge proxy">' + esc(t("groupFinder.error", { message: gf.error || "" })) + "</span>";
    } else if (gf.status === "finished") {
      status = '<span class="muted text-xs">' + esc(t("groupFinder.finished")) + "</span>";
    } else if (gf.status === "stopped") {
      status = '<span class="muted text-xs">' + esc(t("groupFinder.stopped")) + "</span>";
    } else {
      status = '<span class="muted text-xs">' + esc(t("groupFinder.idle")) + "</span>";
    }
    return status + engineHtml();
  }

  function progressText() {
    if (!gf.progress.total) return "";
    return t("groupFinder.progress", { index: ui.num(gf.progress.index), total: ui.num(gf.progress.total) });
  }

  function progressPercent() {
    if (!gf.progress.total) return 0;
    return Math.max(0, Math.min(100, Math.round((gf.progress.index / gf.progress.total) * 100)));
  }

  function logStatus(entry) {
    var status = entry && entry.status ? String(entry.status) : "ok";
    if (status === "blocked" || status === "retrying" || status === "switched" || status === "error") return status;
    return "ok";
  }

  function logBadge(status) {
    if (status === "blocked") return { key: "groupFinder.logBlocked", kind: "proxy" };
    if (status === "retrying") return { key: "groupFinder.logRetrying", kind: "proxy" };
    if (status === "switched") return { key: "groupFinder.logSwitched", kind: "default" };
    if (status === "error") return { key: "groupFinder.logError", kind: "proxy" };
    return { key: "groupFinder.logOk", kind: "default" };
  }

  function logNote(entry, status) {
    if (status === "retrying") {
      return t("groupFinder.logRetryNote", {
        seconds: ui.num(entry.retryIn || 5),
        engine: engineName(entry.retryEngine || entry.engine)
      });
    }
    if (status === "switched") {
      return t("groupFinder.logSwitchedNote", { engine: engineName(entry.engine) });
    }
    return "";
  }

  function logHtml() {
    if (!gf.log.length) {
      return '<div class="empty-inline">' + esc(t("groupFinder.logEmpty")) + "</div>";
    }
    return gf.log.map(function (entry) {
      var status = logStatus(entry);
      var badge = logBadge(status);
      var note = logNote(entry, status);
      return '<div class="gf-log-row ' + status + '">' +
        '<span class="gf-log-index">' + ui.num(entry.index) + "</span>" +
        '<div class="gf-log-dork-wrap">' +
          '<code class="gf-log-dork" dir="ltr">' + esc(entry.dork) + "</code>" +
          '<span class="gf-log-engine">' + esc(engineName(entry.engine)) + "</span>" +
          (note ? '<span class="gf-log-note">' + esc(note) + "</span>" : "") +
        "</div>" +
        '<span class="gf-log-counts">' + esc(t("groupFinder.logFound", { count: ui.num(entry.found) })) + " · " + esc(t("groupFinder.logNew", { count: ui.num(entry.added) })) + "</span>" +
        '<span class="badge ' + badge.kind + '">' + esc(t(badge.key)) + "</span>" +
        "</div>";
    }).join("");
  }

  function resultsHtml() {
    if (!gf.rows.length) {
      return ui.emptyState("search", t("groupFinder.emptyTitle"), t("groupFinder.emptyBody"), "");
    }
    var shown = gf.rows.slice(0, MAX_RENDERED);
    var body = shown.map(function (row) {
      return "<tr><td>" + esc(row.name || "—") + '</td><td class="mono gf-link">' + esc(row.link || "") + "</td></tr>";
    }).join("");
    return '<div class="table-wrap gf-table"><table><thead><tr><th>' + esc(t("groupFinder.groupName")) + '</th><th style="width:58%">' + esc(t("groupFinder.link")) + "</th></tr></thead><tbody>" + body + "</tbody></table></div>" +
      (gf.rows.length > shown.length
        ? '<p class="text-xs subtle mt-12">' + esc(t("groupFinder.showing", { count: ui.num(shown.length) })) + "</p>"
        : "");
  }

  function pageHtml() {
    var busy = gf.busy || gf.running || gf.stopping;
    var canExport = gf.rows.length > 0 && !gf.exporting;
    return '<div class="page gf-page">' +
      ui.header("groupFinder.title", "groupFinder.subtitle",
        '<button class="button ghost" data-route="tools">' + icon("arrow") + esc(t("groupFinder.back")) + "</button>" +
        '<button class="button secondary" data-action="group-finder-export"' + (canExport ? "" : " disabled") + ">" + icon("download") + esc(t("groupFinder.saveExcel")) + "</button>" +
        '<button class="button danger" data-action="group-finder-clear"' + (gf.rows.length || gf.log.length || gf.running || gf.stopping ? "" : " disabled") + ">" + icon("trash") + esc(t("groupFinder.clear")) + "</button>") +
      '<div class="card pad gf-setup">' +
        blockHead(1, "groupFinder.citiesTitle", "groupFinder.citiesHint",
          '<div class="gf-mini-actions">' +
            '<button class="button ghost small" data-action="group-finder-cities-all"' + (busy ? " disabled" : "") + ">" + esc(t("groupFinder.citiesAll")) + "</button>" +
            '<button class="button ghost small" data-action="group-finder-cities-none"' + (busy ? " disabled" : "") + ">" + esc(t("groupFinder.citiesNone")) + "</button>" +
          "</div>") +
        '<div class="gf-cities">' + CITIES.map(cityChip).join("") + "</div>" +
        blockHead(2, "groupFinder.keywordsTitle", "groupFinder.keywordsHint", "") +
        '<textarea id="gf-keywords" class="gf-keywords" rows="5" spellcheck="false" placeholder="' + esc(t("groupFinder.keywordsPlaceholder")) + '"' + (busy ? " disabled" : "") + ">" + esc(gf.keywords) + "</textarea>" +
        blockHead(3, "groupFinder.dorksTitle", "groupFinder.dorksHint",
          '<span class="badge default" id="gf-dork-count">' + esc(t("groupFinder.dorkCount", { count: ui.num(gf.dorks.length) })) + "</span>") +
        '<div class="gf-dorks" id="gf-dorks">' + dorksHtml() + "</div>" +
        '<div class="gf-runbar">' +
          '<div class="gf-status" id="gf-status">' + statusHtml() + "</div>" +
          '<div class="gf-actions">' +
            '<button class="button primary" data-action="group-finder-search"' + (busy || !gf.dorks.length ? " disabled" : "") + ">" + icon("search") + esc(t("groupFinder.search")) + "</button>" +
            '<button class="button danger" data-action="group-finder-stop"' + (gf.running ? "" : " disabled") + ">" + icon("pause") + esc(t("groupFinder.stop")) + "</button>" +
          "</div>" +
        "</div>" +
      "</div>" +
      '<div class="card gf-log-card">' +
        '<div class="gf-card-head"><div><h2>' + esc(t("groupFinder.logTitle")) + "</h2><p>" + esc(t("groupFinder.logHint")) + "</p></div>" +
          '<span class="text-xs subtle" id="gf-progress">' + esc(progressText()) + "</span></div>" +
        '<div class="gf-progress"><span id="gf-progress-fill" style="width:' + progressPercent() + '%"></span></div>' +
        '<div class="gf-log" id="gf-log">' + logHtml() + "</div>" +
      "</div>" +
      '<div class="card gf-results-card">' +
        '<div class="gf-card-head"><div><h2>' + esc(t("groupFinder.results")) + "</h2><p>" + esc(t("groupFinder.sourceNote")) + "</p></div>" +
          '<span class="badge default" id="gf-count">' + esc(t("groupFinder.found", { count: ui.num(gf.rows.length) })) + "</span></div>" +
        '<div class="gf-results-body" id="gf-results">' + resultsHtml() + "</div>" +
      "</div>" +
      '<div class="card pad gf-join-card">' +
        '<div class="gf-block-head" style="margin:0"><span class="gf-step">4</span>' +
          '<div class="gf-block-copy"><h2>' + esc(t("groupFinder.joinTitle")) + "</h2><p>" + esc(t("groupFinder.joinBody")) + "</p></div>" +
          '<div class="gf-actions">' +
            '<button class="button secondary" data-action="group-finder-export"' + (canExport ? "" : " disabled") + ">" + icon("download") + esc(t("groupFinder.saveExcel")) + "</button>" +
            '<button class="button secondary" data-action="group-finder-join"' + (gf.rows.length ? "" : " disabled") + ">" + icon("arrow") + esc(t("groupFinder.sendToJoiner")) + "</button>" +
          "</div>" +
        "</div>" +
      "</div>" +
    "</div>";
  }

  function setHtml(id, html) {
    var element = document.getElementById(id);
    if (element) element.innerHTML = html;
  }

  function setText(id, text) {
    var element = document.getElementById(id);
    if (element) element.textContent = text;
  }

  function updateButtons() {
    var busy = gf.busy || gf.running || gf.stopping;
    document.querySelectorAll("[data-action='group-finder-search']").forEach(function (button) {
      button.disabled = busy || !gf.dorks.length;
    });
    document.querySelectorAll("[data-action='group-finder-stop']").forEach(function (button) {
      button.disabled = !gf.running;
    });
    var canExport = gf.rows.length > 0 && !gf.exporting;
    document.querySelectorAll("[data-action='group-finder-export']").forEach(function (button) {
      button.disabled = !canExport;
    });
    document.querySelectorAll("[data-action='group-finder-join']").forEach(function (button) {
      button.disabled = gf.rows.length === 0;
    });
    document.querySelectorAll("[data-action='group-finder-clear']").forEach(function (button) {
      button.disabled = gf.rows.length === 0 && gf.log.length === 0 && !gf.running && !gf.stopping;
    });
    document.querySelectorAll("[data-action='group-finder-cities-all'],[data-action='group-finder-cities-none']").forEach(function (button) {
      button.disabled = busy;
    });
    var keywords = document.getElementById("gf-keywords");
    if (keywords) keywords.disabled = busy;
    document.querySelectorAll("[data-gf-city]").forEach(function (input) {
      input.disabled = busy;
    });
  }

  function paintDorks(force) {
    var key = gf.dorks.join("\n");
    if (force || key !== gf.dorksKey) {
      gf.dorksKey = key;
      setHtml("gf-dorks", dorksHtml());
      setText("gf-dork-count", t("groupFinder.dorkCount", { count: ui.num(gf.dorks.length) }));
    }
    updateButtons();
  }

  function paint() {
    setHtml("gf-status", statusHtml());
    setHtml("gf-log", logHtml());
    setHtml("gf-results", resultsHtml());
    setText("gf-progress", progressText());
    setText("gf-count", t("groupFinder.found", { count: ui.num(gf.rows.length) }));
    var fill = document.getElementById("gf-progress-fill");
    if (fill) fill.style.width = progressPercent() + "%";
    paintDorks(false);
  }

  function applySnapshot(data) {
    if (!data) return;
    var wasRunning = gf.wasRunning;
    gf.loaded = true;
    gf.busy = false;
    gf.running = !!data.running;
    gf.status = data.status || (gf.running ? "running" : "idle");
    gf.stopping = gf.status === "stopping";
    gf.error = data.error || "";
    gf.engine = data.engine || gf.engine || "";
    gf.progress = {
      index: Number(data.progress && data.progress.index) || 0,
      total: Number(data.progress && data.progress.total) || 0
    };
    gf.rows = Array.isArray(data.rows) ? data.rows : [];
    gf.log = Array.isArray(data.log) ? data.log : [];
    if (Array.isArray(data.dorks) && data.dorks.length) {
      gf.dorks = data.dorks.map(String);
    }
    gf.wasRunning = gf.running || gf.stopping;
    if (wasRunning && !gf.running && !gf.stopping) {
      if (gf.status === "blocked") ui.toast(t("groupFinder.blocked"), "warning");
      else if (gf.status === "finished") ui.toast(t("groupFinder.finished"), "success");
    }
  }

  function refreshState() {
    return ui.bridge.send("group-finder.state", {}, 15000).then(function (data) {
      applySnapshot(data);
      return data;
    });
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
      if (currentRoute() !== "group-finder") {
        stopPolling();
        return;
      }
      if (pollBusy) return;
      pollBusy = true;
      ui.bridge.send("group-finder.state", {}, 15000).then(function (data) {
        applySnapshot(data);
        paint();
        if (!gf.running && !gf.stopping) stopPolling();
      }).catch(function (error) {
        stopPolling();
        ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
      }).finally(function () {
        pollBusy = false;
      });
    }, 1200);
  }

  function startSearch() {
    if (gf.busy || gf.running) return;
    gf.dorks = buildDorks();
    if (!gf.dorks.length) {
      ui.toast(t("groupFinder.needKeyword"), "warning");
      return;
    }
    var keywords = parseKeywords();
    gf.busy = true;
    gf.status = "running";
    gf.error = "";
    gf.progress = { index: 0, total: gf.dorks.length };
    paintDorks(true);
    paint();
    ui.bridge.send("group-finder.search", {
      dorks: gf.dorks,
      label: keywords.length ? keywords[0] : gf.dorks[0]
    }, 60000).then(function (data) {
      applySnapshot(data);
      paint();
      if (gf.running || gf.stopping) startPolling();
    }).catch(function (error) {
      gf.status = "error";
      gf.error = error.message || "";
      ui.toast(error.message || t("groupFinder.startFailed"), "error");
    }).finally(function () {
      gf.busy = false;
      paint();
    });
  }

  function stopSearch() {
    if (!gf.running) return;
    ui.bridge.send("group-finder.stop", {}, 15000).then(function (data) {
      applySnapshot(data);
      paint();
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function clearResults() {
    if (!gf.rows.length && !gf.log.length && !gf.running && !gf.stopping) return;
    ui.showModal(t("groupFinder.clearTitle"), t("groupFinder.clearBody"), [
      { label: t("common.cancel") },
      {
        label: t("groupFinder.clear"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("group-finder.clear", {}, 60000).then(function (data) {
            stopPolling();
            gf.rows = [];
            gf.log = [];
            gf.progress = { index: 0, total: 0 };
            gf.wasRunning = false;
            gf.status = "idle";
            gf.error = "";
            applySnapshot(data);
            rebuildDorks();
            paint();
            ui.toast(t("groupFinder.cleared"), "success");
          }).catch(function (error) {
            ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
        }
      }
    ]);
  }

  function exportResults() {
    if (!gf.rows.length) {
      ui.toast(t("groupFinder.noResults"), "warning");
      return;
    }
    if (gf.exporting) return;
    gf.exporting = true;
    updateButtons();
    ui.bridge.send("group-finder.export", {}, 600000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      ui.toast(t("groupFinder.exported", { count: ui.num(data.exported), path: data.path }), "success");
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      gf.exporting = false;
      updateButtons();
    });
  }

  function inviteLinks() {
    var links = [];
    var seen = {};
    gf.rows.forEach(function (row) {
      var link = String(row.link || "").trim();
      if (!/^https:\/\/chat\.whatsapp\.com\/[A-Za-z0-9]{8,40}$/.test(link)) return;
      if (seen[link]) return;
      seen[link] = true;
      links.push(link);
    });
    return links;
  }

  function sendToJoiner() {
    var links = inviteLinks();
    if (!links.length) {
      ui.toast(t("groupFinder.noResults"), "warning");
      return;
    }
    var handoff = { links: links, keyword: parseKeywords()[0] || "", source: "group-finder", ts: Date.now() };
    // Same idea as the legacy constructor hand-off: keep the list in a shared field,
    // then open the Group Joiner page which reads it.
    YAJES.groupJoinerHandoff = handoff;
    YAJES.groupJoinerLinks = links;
    try {
      localStorage.setItem(HANDOFF_KEY, JSON.stringify(handoff));
    } catch (_) {
    }
    ui.toast(t("groupFinder.joinerSent", { count: ui.num(links.length) }), "success");
    ui.navigate("group-joiner");
  }

  injectStyle();

  YAJES.registerToolPage("group-finder", {
    titleKey: "groupFinder.title",
    render: pageHtml,
    bind: function () {
      var keywords = document.getElementById("gf-keywords");
      if (keywords) {
        keywords.addEventListener("input", function () {
          gf.keywords = keywords.value;
          if (previewTimer) clearTimeout(previewTimer);
          previewTimer = setTimeout(function () {
            rebuildDorks();
          }, 350);
        });
      }
      document.querySelectorAll("[data-gf-city]").forEach(function (input) {
        input.addEventListener("change", function () {
          gf.cities = Array.prototype.slice.call(document.querySelectorAll("[data-gf-city]")).filter(function (box) {
            return box.checked;
          }).map(function (box) {
            return box.getAttribute("data-gf-city");
          });
          var chip = input.closest(".gf-city");
          if (chip) chip.classList.toggle("active", input.checked);
          rebuildDorks();
        });
      });
      if (!gf.loaded) {
        refreshState().then(function () {
          paint();
          if (!gf.dorks.length) rebuildDorks();
          if (gf.running || gf.stopping) startPolling();
        }).catch(function (error) {
          ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
        });
      } else {
        paint();
        if ((gf.running || gf.stopping) && !pollTimer) startPolling();
      }
    },
    actions: {
      "group-finder-search": function () { startSearch(); },
      "group-finder-stop": function () { stopSearch(); },
      "group-finder-clear": function () { clearResults(); },
      "group-finder-export": function () { exportResults(); },
      "group-finder-join": function () { sendToJoiner(); },
      "group-finder-cities-all": function () {
        if (gf.busy || gf.running) return;
        gf.cities = CITIES.map(function (city) { return city.id; });
        document.querySelectorAll("[data-gf-city]").forEach(function (input) {
          input.checked = true;
          var chip = input.closest(".gf-city");
          if (chip) chip.classList.add("active");
        });
        rebuildDorks();
      },
      "group-finder-cities-none": function () {
        if (gf.busy || gf.running) return;
        gf.cities = [];
        document.querySelectorAll("[data-gf-city]").forEach(function (input) {
          input.checked = false;
          var chip = input.closest(".gf-city");
          if (chip) chip.classList.remove("active");
        });
        rebuildDorks();
      }
    }
  });
})();
