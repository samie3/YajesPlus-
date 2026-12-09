(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "groupFinder.title": "Group Finder",
    "groupFinder.subtitle": "Search public WhatsApp group directories by keyword, then save the links or send them to Group Joiner.",
    "groupFinder.back": "Tools",
    "groupFinder.keyword": "Keyword",
    "groupFinder.keywordPlaceholder": "e.g. Digital Marketing",
    "groupFinder.hint": "Generic English keywords work best. The search keeps checking sources until you stop it.",
    "groupFinder.search": "Search",
    "groupFinder.stop": "Stop",
    "groupFinder.starting": "Starting…",
    "groupFinder.searching": "Searching…",
    "groupFinder.stopping": "Stopping…",
    "groupFinder.idle": "Ready to search",
    "groupFinder.finished": "The search finished. All sources were checked.",
    "groupFinder.stopped": "The search was stopped.",
    "groupFinder.results": "Results",
    "groupFinder.sourceNote": "This tool has no group database of its own; it collects public links from group search websites.",
    "groupFinder.found": "{count} groups found",
    "groupFinder.emptyTitle": "No groups yet",
    "groupFinder.emptyBody": "Enter a keyword and press Search. Groups appear here as they are found.",
    "groupFinder.groupName": "Group name",
    "groupFinder.link": "Link",
    "groupFinder.showing": "Showing the first {count} results.",
    "groupFinder.saveExcel": "Save to Excel",
    "groupFinder.sendToJoiner": "Send to Group Joiner",
    "groupFinder.clear": "Clear",
    "groupFinder.joinTitle": "Save or join",
    "groupFinder.joinBody": "Save the list to an Excel file, or send the links to Group Joiner to join the groups.",
    "groupFinder.needKeyword": "Type a keyword first.",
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
    "groupFinder.subtitle": "ابحث في أدلة مجموعات واتساب العامة بكلمة مفتاحية، ثم احفظ الروابط أو أرسلها إلى منضم المجموعات.",
    "groupFinder.back": "الأدوات",
    "groupFinder.keyword": "الكلمة المفتاحية",
    "groupFinder.keywordPlaceholder": "مثال: التسويق الرقمي",
    "groupFinder.hint": "الكلمات الإنجليزية العامة تعطي أفضل النتائج. يستمر البحث في المصادر حتى توقفه.",
    "groupFinder.search": "بحث",
    "groupFinder.stop": "إيقاف",
    "groupFinder.starting": "جارٍ البدء…",
    "groupFinder.searching": "جارٍ البحث…",
    "groupFinder.stopping": "جارٍ الإيقاف…",
    "groupFinder.idle": "جاهز للبحث",
    "groupFinder.finished": "انتهى البحث. تم فحص جميع المصادر.",
    "groupFinder.stopped": "تم إيقاف البحث.",
    "groupFinder.results": "النتائج",
    "groupFinder.sourceNote": "لا تملك هذه الأداة قاعدة بيانات مجموعات خاصة بها؛ بل تجمع روابط عامة من مواقع البحث عن المجموعات.",
    "groupFinder.found": "تم العثور على {count} مجموعة",
    "groupFinder.emptyTitle": "لا توجد مجموعات بعد",
    "groupFinder.emptyBody": "أدخل كلمة مفتاحية واضغط بحث. تظهر المجموعات هنا فور العثور عليها.",
    "groupFinder.groupName": "اسم المجموعة",
    "groupFinder.link": "رابط",
    "groupFinder.showing": "عرض أول {count} نتيجة.",
    "groupFinder.saveExcel": "حفظ في Excel",
    "groupFinder.sendToJoiner": "إرسال إلى منضم المجموعات",
    "groupFinder.clear": "مسح",
    "groupFinder.joinTitle": "الحفظ أو الانضمام",
    "groupFinder.joinBody": "احفظ القائمة في ملف Excel، أو أرسل الروابط إلى منضم المجموعات للانضمام إليها.",
    "groupFinder.needKeyword": "اكتب كلمة مفتاحية أولًا.",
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

  var gf = {
    keyword: "",
    rows: [],
    running: false,
    stopping: false,
    busy: false,
    exporting: false,
    loaded: false,
    wasRunning: false,
    notice: ""
  };
  var pollTimer = null;
  var pollBusy = false;

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name) {
    return ui.icon(name);
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".gf-search-card{display:grid;grid-template-columns:32px minmax(0,1fr);gap:10px 12px;align-items:start;margin-bottom:16px}",
      ".gf-step{width:28px;height:28px;border-radius:9px;background:var(--brand-soft);color:var(--brand-ink);display:inline-flex;align-items:center;justify-content:center;font-size:12px;font-weight:700;flex:0 0 28px}",
      ".gf-search-body{display:flex;align-items:flex-end;gap:10px;flex-wrap:wrap}",
      ".gf-keyword{flex:1 1 260px}",
      ".gf-actions{display:flex;gap:8px;flex-wrap:wrap}",
      ".gf-hint{grid-column:2;margin:0}",
      ".gf-results-card{padding:14px 16px 16px;margin-bottom:16px}",
      ".gf-results-title{display:flex;gap:10px;align-items:flex-start}",
      ".gf-results-head{display:flex;align-items:flex-start;justify-content:space-between;gap:12px;flex-wrap:wrap}",
      ".gf-results-head h2,.gf-join-body h2{margin:0;font-size:14px}",
      ".gf-results-head p,.gf-join-body p{margin:2px 0 0}",
      ".gf-status{display:inline-flex;align-items:center;gap:7px;min-height:24px}",
      ".gf-count{margin:10px 0;color:var(--ink-soft);font-size:12px;font-weight:600}",
      ".gf-table{max-height:360px;overflow:auto}",
      ".gf-link{word-break:break-all;direction:ltr;text-align:left}",
      "html[dir=\"rtl\"] .gf-link{text-align:right}",
      ".gf-running-dot{width:8px;height:8px;border-radius:50%;background:var(--brand);animation:gf-pulse 1.1s ease-in-out infinite}",
      "@keyframes gf-pulse{0%,100%{opacity:.3}50%{opacity:1}}",
      ".gf-join-card{display:grid;grid-template-columns:32px minmax(0,1fr);gap:10px 12px;align-items:start}",
      ".gf-join-body{display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;grid-column:2}",
      ".gf-results-body{min-height:110px}"
    ].join("\n");
    document.head.appendChild(style);
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function statusHtml() {
    if (gf.busy) {
      return '<span class="badge default">' + esc(t("groupFinder.starting")) + "</span>";
    }
    if (gf.running) {
      return '<span class="badge default"><span class="gf-running-dot"></span>' + esc(t("groupFinder.searching")) + "</span>";
    }
    if (gf.stopping) {
      return '<span class="badge">' + esc(t("groupFinder.stopping")) + "</span>";
    }
    if (gf.notice) {
      return '<span class="muted text-xs">' + esc(gf.notice) + "</span>";
    }
    return '<span class="muted text-xs">' + esc(t("groupFinder.idle")) + "</span>";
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
        '<button class="button danger" data-action="group-finder-clear"' + (gf.rows.length || gf.running || gf.stopping ? "" : " disabled") + ">" + icon("trash") + esc(t("groupFinder.clear")) + "</button>") +
      '<div class="card pad gf-search-card">' +
        '<span class="gf-step">1</span>' +
        '<div class="gf-search-body">' +
          '<div class="field gf-keyword"><label for="gf-keyword">' + esc(t("groupFinder.keyword")) + "</label>" +
            '<input id="gf-keyword" type="text" maxlength="120" autocomplete="off" placeholder="' + esc(t("groupFinder.keywordPlaceholder")) + '" value="' + esc(gf.keyword) + '"' + (busy ? " disabled" : "") + "></div>" +
          '<div class="gf-actions">' +
            '<button class="button primary" data-action="group-finder-search"' + (busy ? " disabled" : "") + ">" + icon("search") + esc(t("groupFinder.search")) + "</button>" +
            '<button class="button danger" data-action="group-finder-stop"' + (gf.running ? "" : " disabled") + ">" + icon("pause") + esc(t("groupFinder.stop")) + "</button>" +
          "</div>" +
        "</div>" +
        '<p class="muted text-xs gf-hint">' + esc(t("groupFinder.hint")) + "</p>" +
      "</div>" +
      '<div class="card gf-results-card">' +
        '<div class="gf-results-head">' +
          '<div class="gf-results-title"><span class="gf-step">2</span><div><h2>' + esc(t("groupFinder.results")) + '</h2><p class="subtle text-xs">' + esc(t("groupFinder.sourceNote")) + "</p></div></div>" +
          '<div class="gf-status" id="gf-status">' + statusHtml() + "</div>" +
        "</div>" +
        '<div class="gf-count" id="gf-count">' + esc(t("groupFinder.found", { count: ui.num(gf.rows.length) })) + "</div>" +
        '<div class="gf-results-body" id="gf-results">' + resultsHtml() + "</div>" +
      "</div>" +
      '<div class="card pad gf-join-card">' +
        '<span class="gf-step">3</span>' +
        '<div class="gf-join-body">' +
          '<div><h2>' + esc(t("groupFinder.joinTitle")) + '</h2><p class="subtle text-xs">' + esc(t("groupFinder.joinBody")) + "</p></div>" +
          '<div class="gf-actions">' +
            '<button class="button secondary" data-action="group-finder-export"' + (canExport ? "" : " disabled") + ">" + icon("download") + esc(t("groupFinder.saveExcel")) + "</button>" +
            '<button class="button secondary" data-action="group-finder-join"' + (gf.rows.length ? "" : " disabled") + ">" + icon("arrow") + esc(t("groupFinder.sendToJoiner")) + "</button>" +
          "</div>" +
        "</div>" +
      "</div>" +
    "</div>";
  }

  function paint() {
    var status = document.getElementById("gf-status");
    if (status) status.innerHTML = statusHtml();
    var count = document.getElementById("gf-count");
    if (count) count.textContent = t("groupFinder.found", { count: ui.num(gf.rows.length) });
    var results = document.getElementById("gf-results");
    if (results) results.innerHTML = resultsHtml();

    document.querySelectorAll("[data-action='group-finder-search']").forEach(function (button) {
      button.disabled = gf.busy || gf.running || gf.stopping;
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
      button.disabled = gf.rows.length === 0 && !gf.running && !gf.stopping;
    });
    var keyword = document.getElementById("gf-keyword");
    if (keyword) keyword.disabled = gf.busy || gf.running || gf.stopping;
  }

  function applySnapshot(data) {
    if (!data) return;
    var wasRunning = gf.wasRunning;
    gf.loaded = true;
    gf.busy = false;
    gf.running = !!data.running;
    gf.stopping = !!data.stopping;
    if (typeof data.keyword === "string" && data.keyword) gf.keyword = data.keyword;
    gf.rows = Array.isArray(data.rows) ? data.rows : [];
    gf.wasRunning = gf.running || gf.stopping;
    if (wasRunning && !gf.running && !gf.stopping && !gf.notice) {
      gf.notice = t("groupFinder.finished");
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
        ui.toast(error.message || t("toast.error"), "error");
      }).finally(function () {
        pollBusy = false;
      });
    }, 1200);
  }

  function startSearch() {
    if (gf.busy || gf.running) return;
    var input = document.getElementById("gf-keyword");
    var keyword = (input ? input.value : gf.keyword).trim();
    if (!keyword) {
      ui.toast(t("groupFinder.needKeyword"), "warning");
      if (input) input.focus();
      return;
    }
    gf.busy = true;
    gf.keyword = keyword;
    gf.notice = "";
    paint();
    ui.bridge.send("group-finder.search", { keyword: keyword }, 60000).then(function (data) {
      applySnapshot(data);
      if (gf.running || gf.stopping) startPolling();
    }).catch(function (error) {
      ui.toast(error.message || t("groupFinder.startFailed"), "error");
    }).finally(function () {
      gf.busy = false;
      paint();
    });
  }

  function stopSearch() {
    if (!gf.running) return;
    gf.notice = t("groupFinder.stopped");
    ui.bridge.send("group-finder.stop", {}, 15000).then(function (data) {
      applySnapshot(data);
      gf.notice = t("groupFinder.stopped");
      paint();
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function clearResults() {
    if (!gf.rows.length && !gf.running && !gf.stopping) return;
    ui.showModal(t("groupFinder.clearTitle"), t("groupFinder.clearBody"), [
      { label: t("common.cancel") },
      {
        label: t("groupFinder.clear"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("group-finder.clear", {}, 60000).then(function (data) {
            stopPolling();
            gf.notice = "";
            gf.wasRunning = false;
            applySnapshot(data);
            gf.keyword = "";
            var input = document.getElementById("gf-keyword");
            if (input) input.value = "";
            paint();
            ui.toast(t("groupFinder.cleared"), "success");
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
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
    paint();
    ui.bridge.send("group-finder.export", {}, 600000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      ui.toast(t("groupFinder.exported", { count: ui.num(data.exported), path: data.path }), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    }).finally(function () {
      gf.exporting = false;
      paint();
    });
  }

  function sendToJoiner() {
    if (!gf.rows.length) {
      ui.toast(t("groupFinder.noResults"), "warning");
      return;
    }
    var links = [];
    var seen = {};
    gf.rows.forEach(function (row) {
      var link = String(row.link || "").trim();
      if (!link || seen[link]) return;
      seen[link] = true;
      links.push(link);
    });
    if (!links.length) {
      ui.toast(t("groupFinder.noResults"), "warning");
      return;
    }
    var handoff = { links: links, keyword: gf.keyword, source: "group-finder", ts: Date.now() };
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
      var input = document.getElementById("gf-keyword");
      if (input) {
        input.addEventListener("input", function () {
          gf.keyword = input.value;
        });
        input.addEventListener("keydown", function (event) {
          if (event.key === "Enter") {
            event.preventDefault();
            startSearch();
          }
        });
      }
      if (!gf.loaded) {
        refreshState().then(function () {
          paint();
          if (gf.running || gf.stopping) startPolling();
        }).catch(function (error) {
          ui.toast(error.message || t("toast.error"), "error");
        });
      } else if ((gf.running || gf.stopping) && !pollTimer) {
        startPolling();
      }
    },
    actions: {
      "group-finder-search": function () { startSearch(); },
      "group-finder-stop": function () { stopSearch(); },
      "group-finder-clear": function () { clearResults(); },
      "group-finder-export": function () { exportResults(); },
      "group-finder-join": function () { sendToJoiner(); }
    }
  });
})();
