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
    "socialFinder.subtitle": "Search the web for social profiles and contact details, then export what you find.",
    "socialFinder.back": "Back to tools",
    "socialFinder.keywords": "Keywords",
    "socialFinder.keywordsHint": "One keyword per line. Lines are combined with AND.",
    "socialFinder.mobile": "Mobile country codes (optional)",
    "socialFinder.mobileHint": "One code per line, for example +1 or +44.",
    "socialFinder.location": "Location (optional)",
    "socialFinder.locationPlaceholder": "For example: Dubai",
    "socialFinder.source": "Source website",
    "socialFinder.sourceGoogle": "Google Search",
    "socialFinder.emails": "Email domains",
    "socialFinder.emailsHint": "One domain per line, for example @gmail.com.",
    "socialFinder.pause": "Pause between pages (seconds)",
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
    "socialFinder.statusBlocked": "Blocked by Google",
    "socialFinder.statusError": "Error",
    "socialFinder.statusFootIdle": "Fill in the keywords and start a search.",
    "socialFinder.statusFootRunning": "Keep this page open while pages are read.",
    "socialFinder.statusFootDone": "Review the results below or export them.",
    "socialFinder.pages": "Pages searched",
    "socialFinder.pagesFoot": "Google result pages read so far.",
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
    "socialFinder.hint": "Each line is quoted and joined with AND. The chosen website is added as a site: filter."
  });

  window.YAJES.i18n.add("ar", {
    "socialFinder.title": "باحث وسائل التواصل الاجتماعي",
    "socialFinder.subtitle": "ابحث في الويب عن الملفات الشخصية وبيانات الاتصال ثم صدّر ما تجده.",
    "socialFinder.back": "العودة إلى الأدوات",
    "socialFinder.keywords": "الكلمات المفتاحية",
    "socialFinder.keywordsHint": "كلمة واحدة في كل سطر. تُدمج الأسطر بشرط AND.",
    "socialFinder.mobile": "رموز دول الجوال (اختياري)",
    "socialFinder.mobileHint": "رمز واحد في كل سطر، مثل +1 أو +44.",
    "socialFinder.location": "الموقع (اختياري)",
    "socialFinder.locationPlaceholder": "مثل: دبي",
    "socialFinder.source": "الموقع المصدر",
    "socialFinder.sourceGoogle": "بحث Google",
    "socialFinder.emails": "نطاقات البريد الإلكتروني",
    "socialFinder.emailsHint": "نطاق واحد في كل سطر، مثل @gmail.com.",
    "socialFinder.pause": "التوقف بين الصفحات (بالثواني)",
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
    "socialFinder.statusBlocked": "محجوب من Google",
    "socialFinder.statusError": "خطأ",
    "socialFinder.statusFootIdle": "أدخل الكلمات المفتاحية وابدأ البحث.",
    "socialFinder.statusFootRunning": "أبقِ هذه الصفحة مفتوحة أثناء قراءة الصفحات.",
    "socialFinder.statusFootDone": "راجع النتائج أدناه أو صدّرها.",
    "socialFinder.pages": "الصفحات المقروءة",
    "socialFinder.pagesFoot": "عدد صفحات نتائج Google التي قُرئت حتى الآن.",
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
    "socialFinder.hint": "يُوضع كل سطر بين علامتي اقتباس ويُدمج بشرط AND. يُضاف الموقع المختار كمرشح site:."
  });

  var STYLE_ID = "social-finder-style";
  var PAGE_STYLE = [
    ".sf-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }",
    ".sf-grid .field { display: flex; flex-direction: column; gap: 5px; }",
    ".sf-grid .field > span { color: var(--muted); font-size: 11px; font-weight: 500; }",
    ".sf-grid .field input, .sf-grid .field select { height: 34px; padding: 0 9px; border: 1px solid var(--line); border-radius: 8px; background: var(--surface); outline: none; font-size: 12.5px; }",
    ".sf-grid .field input:focus, .sf-grid .field select:focus { border-color: #9ed5c9; box-shadow: 0 0 0 3px var(--brand-soft); }",
    ".sf-grid .field textarea { min-height: 76px; resize: vertical; padding: 8px 9px; border: 1px solid var(--line); border-radius: 8px; background: var(--surface); outline: none; font: 12.5px/1.55 ui-monospace, SFMono-Regular, Consolas, \"Courier New\", monospace; direction: ltr; text-align: left; }",
    ".sf-grid .field textarea:focus { border-color: #9ed5c9; box-shadow: 0 0 0 3px var(--brand-soft); }",
    ".sf-span-2 { grid-column: 1 / -1; }",
    ".sf-pause { display: flex; align-items: flex-end; gap: 8px; }",
    ".sf-pause .field { flex: 1; }",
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

  var DEFAULTS = {
    emails: "@gmail.com\n@yahoo.com",
    pauseFrom: 7,
    pauseTo: 14
  };

  var form = {
    keywords: "",
    mobile: "",
    location: "",
    source: "",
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
    results: []
  };

  var pollTimer = null;

  function applyState(data) {
    if (!data) return;
    var firstLoad = !state.loaded;
    state.loaded = true;
    state.running = !!data.running;
    state.status = data.status || (state.running ? "running" : "idle");
    state.error = data.error || "";
    state.pages = Number(data.pages) || 0;
    state.count = Number(data.count) || 0;
    state.truncated = !!data.truncated;
    state.results = Array.isArray(data.results) ? data.results : [];
    if (firstLoad && data.config && typeof data.config === "object" && Object.keys(data.config).length) {
      fillForm(data.config);
    }
  }

  function fillForm(config) {
    form.keywords = config.keywords || "";
    form.mobile = config.mobile || "";
    form.location = config.location || "";
    form.source = config.source || "";
    form.emails = config.emails || DEFAULTS.emails;
    form.pauseFrom = config.pauseFrom != null ? config.pauseFrom : DEFAULTS.pauseFrom;
    form.pauseTo = config.pauseTo != null ? config.pauseTo : DEFAULTS.pauseTo;
  }

  function resetForm() {
    form.keywords = "";
    form.mobile = "";
    form.location = "";
    form.source = "";
    form.emails = DEFAULTS.emails;
    form.pauseFrom = DEFAULTS.pauseFrom;
    form.pauseTo = DEFAULTS.pauseTo;
  }

  function readForm() {
    document.querySelectorAll("[data-sf-field]").forEach(function (element) {
      form[element.getAttribute("data-sf-field")] = element.value;
    });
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

  function statusFoot() {
    if (state.running || state.status === "stopping") return t("socialFinder.statusFootRunning");
    if (state.status === "finished" || state.status === "stopped" || state.status === "blocked") return t("socialFinder.statusFootDone");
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
    var errorBlock = state.error
      ? "<div class=\"notice warning mb-16\">" + icon("alert") + "<span>" + esc(state.error) + "</span></div>"
      : "";
    return "<div class=\"page\" id=\"sf-page\">" +
      header("socialFinder.title", "socialFinder.subtitle",
        "<button class=\"button ghost\" data-route=\"tools\">" + icon("arrow") + esc(t("socialFinder.back")) + "</button>" +
        "<button class=\"button primary\" data-action=\"social-finder-export\"" + (hasResults && !running ? "" : " disabled") + ">" + icon("download") + esc(t("socialFinder.export")) + "</button>") +
      "<div class=\"card pad mb-16\">" +
        "<div class=\"sf-grid\">" +
          "<label class=\"field sf-span-2\"><span>" + esc(t("socialFinder.keywords")) + "</span><textarea data-sf-field=\"keywords\" spellcheck=\"false\" placeholder=\"web developer\n+1\" dir=\"ltr\">" + esc(form.keywords) + "</textarea></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.mobile")) + "</span><textarea data-sf-field=\"mobile\" spellcheck=\"false\" placeholder=\"+1\n+44\" dir=\"ltr\">" + esc(form.mobile) + "</textarea></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.emails")) + "</span><textarea data-sf-field=\"emails\" spellcheck=\"false\" placeholder=\"@gmail.com\" dir=\"ltr\">" + esc(form.emails) + "</textarea></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.location")) + "</span><input type=\"text\" data-sf-field=\"location\" value=\"" + esc(form.location) + "\" placeholder=\"" + esc(t("socialFinder.locationPlaceholder")) + "\" maxlength=\"120\" autocomplete=\"off\"></label>" +
          "<label class=\"field\"><span>" + esc(t("socialFinder.source")) + "</span><select data-sf-field=\"source\">" + sourceOptions() + "</select></label>" +
          "<div class=\"field sf-span-2\"><span>" + esc(t("socialFinder.pause")) + "</span><div class=\"sf-pause\">" +
            "<label class=\"field\"><span>" + esc(t("socialFinder.pauseFrom")) + "</span><input type=\"number\" data-sf-field=\"pauseFrom\" value=\"" + esc(form.pauseFrom) + "\" min=\"0\" max=\"3600\" step=\"1\"></label>" +
            "<label class=\"field\"><span>" + esc(t("socialFinder.pauseTo")) + "</span><input type=\"number\" data-sf-field=\"pauseTo\" value=\"" + esc(form.pauseTo) + "\" min=\"0\" max=\"3600\" step=\"1\"></label>" +
          "</div></div>" +
        "</div>" +
        "<div class=\"sf-runbar\">" +
          "<div class=\"sf-run-status\">" + statusBadge() + "<span>" + esc(statusFoot()) + "</span>" + (running ? "<span class=\"spinner\"></span>" : "") + "</div>" +
          "<div class=\"sf-run-actions\">" +
            "<button class=\"button primary\" data-action=\"social-finder-start\"" + disabled + ">" + icon("play") + esc(t("socialFinder.start")) + "</button>" +
            "<button class=\"button danger\" data-action=\"social-finder-stop\"" + stopDisabled + ">" + icon("x") + esc(t("socialFinder.stop")) + "</button>" +
          "</div>" +
        "</div>" +
      "</div>" +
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
      if (!silent) toast(error.message || t("toast.error"), "error");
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
      emails: form.emails,
      pauseFrom: pauseFrom,
      pauseTo: pauseTo
    }, 60000).then(function (data) {
      applyState(data);
      toast(t("socialFinder.started"), "success");
      startPolling();
    }).catch(function (error) {
      toast(error.message || t("toast.error"), "error");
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
      toast(error.message || t("toast.error"), "error");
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
            toast(error.message || t("toast.error"), "error");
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
      toast(error.message || t("toast.error"), "error");
    });
  }

  window.YAJES.registerToolPage("social-finder", {
    titleKey: "socialFinder.title",
    render: renderPage,
    bind: function () {
      document.querySelectorAll("[data-sf-field]").forEach(function (element) {
        var handler = function () {
          form[element.getAttribute("data-sf-field")] = element.value;
        };
        element.addEventListener("input", handler);
        element.addEventListener("change", handler);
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
