// Delivery reports (1.1.0): the Reports page, plus the two Home tiles. Data comes from the rpt.* commands
// (YajesPlus/Reports/YajesForm.Reports.cs); ticks and replies are read from WhatsApp Web by the app.
(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;
  var STYLE_ID = "rpt-style";
  var ROUTE = "reports";
  var PAGE_SIZE = 100;
  var STATUSES = ["all", "sent", "delivered", "read", "replied", "failed", "skipped", "unknown"];

  YAJES.i18n.add("en", {
    "rpt.nav": "Reports",
    "rpt.title": "Delivery reports",
    "rpt.subtitle": "See what happened to every message of a campaign: sent, delivered, read, replied, failed or skipped.",
    "rpt.pick": "Campaign run",
    "rpt.refresh": "Check now",
    "rpt.refreshing": "Checking WhatsApp Web…",
    "rpt.refreshed": "Report updated",
    "rpt.exportCsv": "Export CSV",
    "rpt.exportSheets": "Google Sheets",
    "rpt.retry": "Retry failed",
    "rpt.delete": "Delete report",
    "rpt.deleteTitle": "Delete this report?",
    "rpt.deleteBody": "The delivery report for this run is removed. Your campaigns and contacts are not touched.",
    "rpt.deleted": "Report deleted",
    "rpt.emptyTitle": "No reports yet",
    "rpt.emptyBody": "Run a campaign from Campaigns or Broadcast Studio. Each run gets a delivery report here.",
    "rpt.openBroadcast": "Open Broadcast Studio",
    "rpt.loading": "Loading reports…",
    "rpt.loadFailed": "The reports could not be loaded.",
    "rpt.source.broadcast": "Broadcast Studio",
    "rpt.source.campaign": "Campaigns",
    "rpt.source.schedule": "Schedule",
    "rpt.kind.numbers": "Numbers",
    "rpt.kind.groups": "Groups",
    "rpt.retryOf": "Retry",
    "rpt.recipients": "{count} recipients",
    "rpt.started": "Started {time}",
    "rpt.status.all": "All",
    "rpt.status.sent": "Sent",
    "rpt.status.delivered": "Delivered",
    "rpt.status.read": "Read",
    "rpt.status.replied": "Replied",
    "rpt.status.failed": "Failed",
    "rpt.status.skipped": "Skipped",
    "rpt.status.unknown": "Unknown",
    "rpt.rateOfSent": "{rate}% of sent",
    "rpt.rateOfAll": "{rate}% of all",
    "rpt.waiting": "{count} still waiting for ticks",
    "rpt.unknownFoot": "{count} not visible in WhatsApp Web",
    "rpt.chartTitle": "Over time",
    "rpt.chartHour": "Per hour, by when each step was first seen",
    "rpt.chartDay": "Per day, by when each step was first seen",
    "rpt.chartEmpty": "Nothing to chart yet.",
    "rpt.tableTitle": "Recipients",
    "rpt.search": "Search number, name, reason or reply",
    "rpt.col.recipient": "Recipient",
    "rpt.col.status": "Status",
    "rpt.col.sent": "Sent",
    "rpt.col.delivered": "Delivered",
    "rpt.col.read": "Read",
    "rpt.col.replied": "Reply",
    "rpt.col.reason": "Reason",
    "rpt.noMatch": "No recipients match this filter.",
    "rpt.page": "Page {page} of {pages}",
    "rpt.prev": "Previous",
    "rpt.next": "Next",
    "rpt.group": "Group",
    "rpt.csvSaved": "Report saved to {path}",
    "rpt.retryTitle": "Retry failed messages?",
    "rpt.retryBody": "A new Broadcast Studio campaign is created for the {count} failed recipients and starts now. Your daily cap, delays and the Safety Center still apply.",
    "rpt.retryTextOnly": "This run came from the Campaigns page, so only its text is resent. Attachments, buttons and polls are not included.",
    "rpt.retryStarted": "Retry started for {count} recipients",
    "rpt.retryQueued": "Retry campaign created for {count} recipients. It starts when sending is free.",
    "rpt.retryGo": "Retry now",
    "rpt.cancel": "Cancel",
    "rpt.offline": "WhatsApp is offline, so ticks and replies are not being checked right now.",
    "rpt.note": "Ticks come from WhatsApp Web on this PC: delivered and read are the times the app first saw two grey or two blue ticks, checked every minute at first and less often later, for up to 7 days. A reply is the first message the person sends within 72 hours (in groups, only a reply to your message). If WhatsApp Web never shows the message, for example it was sent from another account that is not open, or the person has read receipts off, its state stays Sent or becomes Unknown.",
    "rpt.lastChecked": "Last checked {time}",
    "rpt.home.lastTitle": "Last campaign",
    "rpt.home.weekTitle": "Last 7 days",
    "rpt.home.view": "View report",
    "rpt.home.viewAll": "All reports",
    "rpt.home.none": "No campaign has been sent yet. Results show here after your first run.",
    "rpt.home.weekNone": "No messages sent in the last 7 days.",
    "rpt.home.sentOf": "{sent} sent of {total}"
  });

  YAJES.i18n.add("ar", {
    "rpt.nav": "التقارير",
    "rpt.title": "تقارير التسليم",
    "rpt.subtitle": "شوف وش صار لكل رسالة في الحملة: أُرسلت، وصلت، انقرأت، انرد عليها، فشلت أو تم تجاوزها.",
    "rpt.pick": "تشغيل الحملة",
    "rpt.refresh": "تحقق الآن",
    "rpt.refreshing": "جارٍ التحقق من واتساب ويب…",
    "rpt.refreshed": "تم تحديث التقرير",
    "rpt.exportCsv": "تصدير CSV",
    "rpt.exportSheets": "جداول قوقل",
    "rpt.retry": "إعادة الفاشلة",
    "rpt.delete": "حذف التقرير",
    "rpt.deleteTitle": "حذف هذا التقرير؟",
    "rpt.deleteBody": "يُحذف تقرير التسليم لهذا التشغيل فقط. حملاتك وجهات اتصالك ما تتأثر.",
    "rpt.deleted": "تم حذف التقرير",
    "rpt.emptyTitle": "ما فيه تقارير حتى الآن",
    "rpt.emptyBody": "شغّل حملة من الحملات أو استوديو البث. كل تشغيل يكون له تقرير تسليم هنا.",
    "rpt.openBroadcast": "افتح استوديو البث",
    "rpt.loading": "جارٍ تحميل التقارير…",
    "rpt.loadFailed": "تعذر تحميل التقارير.",
    "rpt.source.broadcast": "استوديو البث",
    "rpt.source.campaign": "الحملات",
    "rpt.source.schedule": "جدولة",
    "rpt.kind.numbers": "أرقام",
    "rpt.kind.groups": "مجموعات",
    "rpt.retryOf": "إعادة",
    "rpt.recipients": "{count} مستلم",
    "rpt.started": "بدأت {time}",
    "rpt.status.all": "الكل",
    "rpt.status.sent": "أُرسلت",
    "rpt.status.delivered": "وصلت",
    "rpt.status.read": "مقروءة",
    "rpt.status.replied": "تم الرد",
    "rpt.status.failed": "فشلت",
    "rpt.status.skipped": "تم تجاوزها",
    "rpt.status.unknown": "غير معروف",
    "rpt.rateOfSent": "{rate}% من المرسلة",
    "rpt.rateOfAll": "{rate}% من الكل",
    "rpt.waiting": "{count} بانتظار علامات الصح",
    "rpt.unknownFoot": "{count} غير ظاهرة في واتساب ويب",
    "rpt.chartTitle": "مع الوقت",
    "rpt.chartHour": "لكل ساعة، حسب أول وقت ظهرت فيه كل خطوة",
    "rpt.chartDay": "لكل يوم، حسب أول وقت ظهرت فيه كل خطوة",
    "rpt.chartEmpty": "ما فيه بيانات للرسم حاليًا.",
    "rpt.tableTitle": "المستلمون",
    "rpt.search": "ابحث بالرقم أو الاسم أو السبب أو الرد",
    "rpt.col.recipient": "المستلم",
    "rpt.col.status": "الحالة",
    "rpt.col.sent": "الإرسال",
    "rpt.col.delivered": "التسليم",
    "rpt.col.read": "القراءة",
    "rpt.col.replied": "الرد",
    "rpt.col.reason": "السبب",
    "rpt.noMatch": "ما فيه مستلمين يطابقون هذا الفلتر.",
    "rpt.page": "صفحة {page} من {pages}",
    "rpt.prev": "السابق",
    "rpt.next": "التالي",
    "rpt.group": "مجموعة",
    "rpt.csvSaved": "تم حفظ التقرير في {path}",
    "rpt.retryTitle": "إعادة إرسال الرسائل الفاشلة؟",
    "rpt.retryBody": "تنشأ حملة جديدة في استوديو البث لـ {count} مستلم فشلت رسائلهم وتبدأ الآن. الحد اليومي والفواصل ومركز الأمان كلها تنطبق.",
    "rpt.retryTextOnly": "هذا التشغيل من صفحة الحملات، لذا يُعاد إرسال النص فقط بدون المرفقات والأزرار والاستطلاعات.",
    "rpt.retryStarted": "بدأت الإعادة لـ {count} مستلم",
    "rpt.retryQueued": "أُنشئت حملة إعادة لـ {count} مستلم. تبدأ لما يتفرغ الإرسال.",
    "rpt.retryGo": "أعد الآن",
    "rpt.cancel": "إلغاء",
    "rpt.offline": "واتساب غير متصل، لذا ما يتم التحقق من علامات الصح والردود حاليًا.",
    "rpt.note": "علامات الصح تُقرأ من واتساب ويب على هذا الجهاز: وقت التسليم والقراءة هو أول وقت شاف فيه التطبيق علامتين رماديتين أو زرقاوين، ويتم التحقق كل دقيقة في البداية ثم بشكل أقل، لمدة تصل إلى 7 أيام. الرد هو أول رسالة يرسلها الشخص خلال 72 ساعة (في المجموعات، الرد على رسالتك فقط). إذا ما ظهرت الرسالة في واتساب ويب، مثلًا أُرسلت من حساب آخر غير مفتوح أو الشخص مقفل إشعارات القراءة، تبقى حالتها أُرسلت أو تصير غير معروف.",
    "rpt.lastChecked": "آخر تحقق {time}",
    "rpt.home.lastTitle": "آخر حملة",
    "rpt.home.weekTitle": "آخر 7 أيام",
    "rpt.home.view": "عرض التقرير",
    "rpt.home.viewAll": "كل التقارير",
    "rpt.home.none": "ما أُرسلت أي حملة بعد. تظهر النتائج هنا بعد أول تشغيل.",
    "rpt.home.weekNone": "ما أُرسلت رسائل في آخر 7 أيام.",
    "rpt.home.sentOf": "{sent} أُرسلت من {total}"
  });

  var state = {
    runs: [],
    runsLoaded: false,
    runsLoading: false,
    runsError: false,
    runId: "",
    report: null,
    rows: null,
    status: "all",
    q: "",
    page: 0,
    busy: false,
    pollTimer: 0,
    searchTimer: 0,
    visibilityBound: false
  };

  var home = { data: null, loading: false, loadedAt: 0 };

  function t(key, vars) { return ui.t(key, vars); }
  function esc(value) { return ui.esc(value); }
  function icon(name) { return ui.icon(name); }
  function num(value) { return ui.num(Number(value) || 0); }

  function activeRoute() {
    return (location.hash || "").replace(/^#/, "") === ROUTE;
  }

  function language() {
    var current = ui.state ? ui.state() : null;
    return current && current.language === "ar" ? "ar" : "en";
  }

  function locale() {
    return language() === "ar" ? "ar-SA-u-ca-gregory-nu-latn" : "en-US";
  }

  function when(ts) {
    if (!ts) return "";
    try {
      return new Date(ts * 1000).toLocaleString(locale(), { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
    } catch (_) {
      return new Date(ts * 1000).toLocaleString();
    }
  }

  function axisLabel(ts, unit) {
    var date = new Date(ts * 1000);
    try {
      return unit === "day"
        ? date.toLocaleDateString(locale(), { month: "short", day: "numeric" })
        : date.toLocaleTimeString(locale(), { hour: "2-digit", minute: "2-digit" });
    } catch (_) {
      return unit === "day" ? date.toDateString() : date.toTimeString().slice(0, 5);
    }
  }

  function phone(value) {
    var text = String(value || "");
    if (/@g\.us$/i.test(text)) return text.replace(/@g\.us$/i, "");
    return text.replace(/@c\.us$/i, "");
  }

  function statusLabel(status) { return t("rpt.status." + (status || "sent")); }

  function statusBadge(status) {
    return '<span class="rpt-badge rpt-' + esc(status) + '">' + esc(statusLabel(status)) + "</span>";
  }

  function runLabel(run) {
    var parts = [run.name || t("rpt.title"), t("rpt.source." + run.source) || run.source, when(run.started)];
    if (run.retryOf) parts.unshift(t("rpt.retryOf"));
    return parts.filter(Boolean).join(" · ");
  }

  function currentRun() {
    for (var index = 0; index < state.runs.length; index++) {
      if (state.runs[index].id === state.runId) return state.runs[index];
    }
    return null;
  }

  function googleConnected() {
    try {
      var google = ui.google ? ui.google() : null;
      return !!(google && google.available !== false && google.connected);
    } catch (_) {
      return false;
    }
  }

  // ----- data ----------------------------------------------------------------------------------

  function loadRuns(keepSelection) {
    if (state.runsLoading) return;
    state.runsLoading = true;
    ui.bridge.send("rpt.runs", { limit: 100 }, 20000).then(function (data) {
      state.runs = (data && data.runs) || [];
      state.runsError = false;
      var wanted = keepSelection ? state.runId : (sessionStorage.getItem("yajes.rpt.run") || state.runId);
      if (!wanted || !state.runs.some(function (run) { return run.id === wanted; })) {
        wanted = state.runs.length ? state.runs[0].id : "";
      }
      var changed = wanted !== state.runId;
      state.runId = wanted;
      if (changed) {
        state.report = null;
        state.rows = null;
        state.page = 0;
      }
    }).catch(function () {
      state.runsError = true;
    }).then(function () {
      state.runsLoading = false;
      state.runsLoaded = true;
      paint();
      if (state.runId) loadReport();
    });
  }

  function loadReport() {
    var runId = state.runId;
    if (!runId) return;
    ui.bridge.send("rpt.report", { runId: runId }, 20000).then(function (data) {
      if (runId !== state.runId) return;
      state.report = data || null;
      paintReport();
    }).catch(function (error) {
      if (runId !== state.runId) return;
      ui.toast(error.message || t("rpt.loadFailed"), "error");
    });
    loadRows();
  }

  function loadRows() {
    var runId = state.runId;
    if (!runId) return;
    ui.bridge.send("rpt.messages", { runId: runId, status: state.status, q: state.q, page: state.page, size: PAGE_SIZE }, 20000).then(function (data) {
      if (runId !== state.runId) return;
      state.rows = data || null;
      if (state.rows) state.page = state.rows.page || 0;
      paintTable();
    }).catch(function (error) {
      if (runId !== state.runId) return;
      ui.toast(error.message || t("rpt.loadFailed"), "error");
    });
  }

  function checkNow() {
    if (state.busy) return;
    state.busy = true;
    paintActions();
    ui.toast(t("rpt.refreshing"), "info");
    ui.bridge.send("rpt.refresh", { runId: state.runId }, 120000).then(function (data) {
      if (data && data.report) {
        state.report = data.report;
        paintReport();
      }
      loadRows();
      ui.toast(t("rpt.refreshed"), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("rpt.loadFailed"), "error");
    }).then(function () {
      state.busy = false;
      paintActions();
    });
  }

  function exportCsv() {
    if (!state.runId) return;
    ui.bridge.send("rpt.export-csv", { runId: state.runId }, 600000).then(function (data) {
      if (data && data.saved && data.path) ui.toast(t("rpt.csvSaved", { path: data.path }), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("rpt.loadFailed"), "error");
    });
  }

  function exportSheets() {
    if (!state.runId || typeof ui.googleExportSheet !== "function") return;
    // The existing Google Sheets export, with the "delivery" source: one row per recipient.
    ui.googleExportSheet("delivery", state.runId);
  }

  function retryFailed() {
    var report = state.report;
    var run = currentRun();
    if (!report || !run || !report.totals || !report.totals.failed) return;
    var body = t("rpt.retryBody", { count: num(report.totals.failed) });
    if (run.source !== "broadcast") body += " " + t("rpt.retryTextOnly");
    ui.showModal(t("rpt.retryTitle"), body, [
      { label: t("rpt.cancel") },
      {
        label: t("rpt.retryGo"),
        kind: "primary",
        onClick: function () {
          ui.bridge.send("rpt.retry-failed", { runId: run.id }, 30000).then(function (data) {
            var count = num((data && data.count) || 0);
            ui.toast(t(data && data.started ? "rpt.retryStarted" : "rpt.retryQueued", { count: count }), "success");
            setTimeout(function () { if (activeRoute()) loadRuns(true); }, 4000);
          }).catch(function (error) {
            ui.toast(error.message || t("rpt.loadFailed"), "error");
          });
        }
      }
    ]);
  }

  function deleteRun() {
    var run = currentRun();
    if (!run) return;
    ui.showModal(t("rpt.deleteTitle"), t("rpt.deleteBody"), [
      { label: t("rpt.cancel") },
      {
        label: t("rpt.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("rpt.delete-run", { runId: run.id }, 20000).then(function () {
            ui.toast(t("rpt.deleted"), "success");
            sessionStorage.removeItem("yajes.rpt.run");
            state.runId = "";
            state.report = null;
            state.rows = null;
            loadRuns(false);
          }).catch(function (error) {
            ui.toast(error.message || t("rpt.loadFailed"), "error");
          });
        }
      }
    ]);
  }

  // ----- page ----------------------------------------------------------------------------------

  function pageHtml() {
    return '<div class="page rpt-page">' +
      ui.header("rpt.title", "rpt.subtitle", '<div id="rpt-actions" class="rpt-actions">' + actionsHtml() + "</div>") +
      '<div id="rpt-body">' + bodyHtml() + "</div>" +
      "</div>";
  }

  function actionsHtml() {
    if (!state.runId) {
      return '<button class="button secondary" data-action="rpt-reload">' + icon("refresh") + esc(t("rpt.refresh")) + "</button>";
    }
    var report = state.report;
    var failed = report && report.totals ? report.totals.failed : 0;
    var html = '<button class="button secondary" data-action="rpt-check"' + (state.busy ? " disabled" : "") + ">" + icon("refresh") + esc(t("rpt.refresh")) + "</button>" +
      '<button class="button secondary" data-action="rpt-csv">' + icon("download") + esc(t("rpt.exportCsv")) + "</button>";
    if (googleConnected()) {
      html += '<button class="button secondary" data-action="rpt-sheets" title="' + esc(t("google.sheetsTip")) + '">' + icon("layers") + esc(t("rpt.exportSheets")) + "</button>";
    }
    html += '<button class="button primary" data-action="rpt-retry"' + (failed > 0 ? "" : " disabled") + ">" + icon("play") + esc(t("rpt.retry")) + (failed > 0 ? " (" + num(failed) + ")" : "") + "</button>";
    return html;
  }

  function bodyHtml() {
    if (!state.runsLoaded) {
      return '<div class="card"><div class="card-body"><div class="empty-inline">' + esc(t("rpt.loading")) + "</div></div></div>";
    }
    if (state.runsError) {
      return '<div class="card"><div class="card-body"><div class="empty-inline">' + esc(t("rpt.loadFailed")) + "</div></div></div>";
    }
    if (!state.runs.length) {
      return '<div class="table-wrap">' + ui.emptyState("activity", t("rpt.emptyTitle"), t("rpt.emptyBody"),
        '<button class="button primary" data-route="broadcast">' + icon("campaigns") + esc(t("rpt.openBroadcast")) + "</button>") + "</div>";
    }
    var options = state.runs.map(function (run) {
      return '<option value="' + esc(run.id) + '"' + (run.id === state.runId ? " selected" : "") + ">" + esc(runLabel(run)) + " (" + esc(t("rpt.recipients", { count: num(run.recipients) })) + ")</option>";
    }).join("");
    return '<div class="toolbar rpt-toolbar"><div class="toolbar-left">' +
        '<label class="rpt-pick"><span>' + esc(t("rpt.pick")) + '</span><select class="select" id="rpt-run">' + options + "</select></label>" +
      '</div><div class="toolbar-right"><button class="button ghost small danger-text" data-action="rpt-delete">' + icon("trash") + esc(t("rpt.delete")) + "</button></div></div>" +
      '<div id="rpt-banner"></div>' +
      '<div class="rpt-tiles" id="rpt-tiles">' + tilesHtml() + "</div>" +
      '<div class="card mb-16"><div class="card-header"><div><h2>' + esc(t("rpt.chartTitle")) + '</h2><p id="rpt-chart-sub"></p></div></div><div class="card-body" id="rpt-chart">' + chartHtml() + "</div></div>" +
      '<div class="card"><div class="card-header"><div><h2>' + esc(t("rpt.tableTitle")) + "</h2></div></div>" +
        '<div class="card-body">' +
          '<div class="rpt-filter">' +
            '<div class="panel-tabs" id="rpt-status">' + statusTabsHtml() + "</div>" +
            '<label class="search-field">' + icon("search") + '<input id="rpt-search" type="search" autocomplete="off" value="' + esc(state.q) + '" placeholder="' + esc(t("rpt.search")) + '"></label>' +
          "</div>" +
          '<div id="rpt-table">' + tableHtml() + "</div>" +
        "</div></div>" +
      '<p class="muted text-xs mt-12" id="rpt-note">' + esc(t("rpt.note")) + "</p>";
  }

  function tile(status, value, foot) {
    return '<button class="stat rpt-tile rpt-tile-' + status + (state.status === status ? " active" : "") + '" data-action="rpt-filter" data-status="' + status + '">' +
      '<div class="stat-top"><span>' + esc(statusLabel(status)) + "</span></div>" +
      '<div class="stat-value">' + esc(num(value)) + "</div>" +
      '<div class="stat-foot">' + esc(foot) + "</div></button>";
  }

  function tilesHtml() {
    var totals = state.report && state.report.totals;
    if (!totals) return "";
    return tile("sent", totals.sent, t("rpt.home.sentOf", { sent: num(totals.sent), total: num(totals.total) })) +
      tile("delivered", totals.delivered, t("rpt.rateOfSent", { rate: totals.deliveredRate })) +
      tile("read", totals.read, t("rpt.rateOfSent", { rate: totals.readRate })) +
      tile("replied", totals.replied, t("rpt.rateOfSent", { rate: totals.repliedRate })) +
      tile("failed", totals.failed, t("rpt.rateOfAll", { rate: totals.failedRate })) +
      tile("skipped", totals.skipped, t("rpt.rateOfAll", { rate: totals.skippedRate }));
  }

  function bannerHtml() {
    var report = state.report;
    if (!report) return "";
    var bits = [];
    var totals = report.totals || {};
    if (totals.pending) bits.push(t("rpt.waiting", { count: num(totals.pending) }));
    if (totals.unknown) bits.push(t("rpt.unknownFoot", { count: num(totals.unknown) }));
    if (report.lastChecked) bits.push(t("rpt.lastChecked", { time: when(report.lastChecked) }));
    var html = "";
    if (!report.connected && report.tracking > 0) {
      html += '<div class="rpt-banner warn">' + icon("alert") + "<span>" + esc(t("rpt.offline")) + "</span></div>";
    }
    if (bits.length) html += '<p class="muted text-xs rpt-meta">' + esc(bits.join(" · ")) + "</p>";
    return html;
  }

  function statusTabsHtml() {
    return STATUSES.map(function (status) {
      return '<button class="panel-tab' + (state.status === status ? " active" : "") + '" data-action="rpt-filter" data-status="' + status + '">' + esc(statusLabel(status)) + "</button>";
    }).join("");
  }

  // Simple SVG chart: sent bars with delivered, read and replied lines on top.
  function chartHtml() {
    var series = state.report && state.report.series;
    var points = (series && series.points) || [];
    if (!points.length) return '<div class="empty-inline">' + esc(t("rpt.chartEmpty")) + "</div>";
    var width = 720;
    var height = 180;
    var padX = 34;
    var padTop = 10;
    var padBottom = 26;
    var max = 1;
    points.forEach(function (p) { max = Math.max(max, p.sent + p.failed, p.delivered, p.read, p.replied); });
    var plotW = width - padX * 2;
    var plotH = height - padTop - padBottom;
    var step = plotW / points.length;
    var barW = Math.max(2, Math.min(28, step * 0.6));
    var y = function (value) { return padTop + plotH - (value / max) * plotH; };
    var x = function (index) { return padX + step * index + step / 2; };
    var rtl = language() === "ar";
    var px = function (value) { return rtl ? width - value : value; };
    var bars = points.map(function (p, index) {
      var cx = px(x(index));
      var failedH = (p.failed / max) * plotH;
      var sentH = (p.sent / max) * plotH;
      var tip = axisLabel(p.t, series.unit) + " · " + statusLabel("sent") + " " + p.sent + " · " + statusLabel("delivered") + " " + p.delivered + " · " + statusLabel("read") + " " + p.read + " · " + statusLabel("replied") + " " + p.replied + " · " + statusLabel("failed") + " " + p.failed;
      return '<g><title>' + esc(tip) + "</title>" +
        '<rect class="rpt-bar-sent" x="' + (cx - barW / 2).toFixed(1) + '" y="' + (padTop + plotH - sentH).toFixed(1) + '" width="' + barW.toFixed(1) + '" height="' + sentH.toFixed(1) + '" rx="2"></rect>' +
        (p.failed ? '<rect class="rpt-bar-failed" x="' + (cx - barW / 2).toFixed(1) + '" y="' + (padTop + plotH - sentH - failedH).toFixed(1) + '" width="' + barW.toFixed(1) + '" height="' + failedH.toFixed(1) + '" rx="2"></rect>' : "") +
        "</g>";
    }).join("");
    var line = function (key, cls) {
      var path = points.map(function (p, index) { return (index ? "L" : "M") + px(x(index)).toFixed(1) + " " + y(p[key]).toFixed(1); }).join(" ");
      return '<path class="' + cls + '" d="' + path + '"></path>';
    };
    var labelEvery = Math.max(1, Math.ceil(points.length / 8));
    var labels = points.map(function (p, index) {
      if (index % labelEvery !== 0) return "";
      return '<text class="rpt-axis" x="' + px(x(index)).toFixed(1) + '" y="' + (height - 8) + '" text-anchor="middle">' + esc(axisLabel(p.t, series.unit)) + "</text>";
    }).join("");
    var grid = '<line class="rpt-grid" x1="' + padX + '" x2="' + (width - padX) + '" y1="' + y(max).toFixed(1) + '" y2="' + y(max).toFixed(1) + '"></line>' +
      '<line class="rpt-grid" x1="' + padX + '" x2="' + (width - padX) + '" y1="' + y(0).toFixed(1) + '" y2="' + y(0).toFixed(1) + '"></line>' +
      '<text class="rpt-axis" x="' + px(padX - 6) + '" y="' + (y(max) + 4).toFixed(1) + '" text-anchor="' + (rtl ? "start" : "end") + '">' + esc(num(max)) + "</text>";
    var legend = ["sent", "delivered", "read", "replied", "failed"].map(function (key) {
      return '<span class="rpt-legend-item"><span class="rpt-swatch rpt-sw-' + key + '"></span>' + esc(statusLabel(key)) + "</span>";
    }).join("");
    return '<svg class="rpt-chart" viewBox="0 0 ' + width + " " + height + '" role="img" aria-label="' + esc(t("rpt.chartTitle")) + '">' +
      grid + bars + line("delivered", "rpt-line-delivered") + line("read", "rpt-line-read") + line("replied", "rpt-line-replied") + labels + "</svg>" +
      '<div class="rpt-legend">' + legend + "</div>";
  }

  function tableHtml() {
    var data = state.rows;
    if (!data) return '<div class="empty-inline">' + esc(t("rpt.loading")) + "</div>";
    if (!data.rows || !data.rows.length) return '<div class="empty-inline">' + esc(t("rpt.noMatch")) + "</div>";
    var rows = data.rows.map(function (row) {
      var who = '<strong><bdi dir="ltr">' + esc(phone(row.target)) + "</bdi></strong>" + (row.name ? "<small>" + esc(row.name) + "</small>" : "") + (row.group ? '<small class="muted">' + esc(t("rpt.group")) + "</small>" : "");
      var reply = row.replied ? '<span title="' + esc(row.reply) + '">' + esc(when(row.replied)) + (row.reply ? "<small>" + esc(row.reply) + "</small>" : "") + "</span>" : "";
      return "<tr>" +
        '<td><div class="rpt-who">' + who + "</div></td>" +
        "<td>" + statusBadge(row.status) + "</td>" +
        "<td>" + esc(when(row.sent)) + "</td>" +
        "<td>" + esc(when(row.delivered)) + "</td>" +
        "<td>" + esc(when(row.read)) + "</td>" +
        '<td class="rpt-reply">' + reply + "</td>" +
        '<td class="rpt-reason">' + esc(row.reason || "") + "</td>" +
        "</tr>";
    }).join("");
    var pager = data.pages > 1
      ? '<div class="rpt-pager"><span class="muted text-xs">' + esc(t("rpt.page", { page: num(data.page + 1), pages: num(data.pages) })) + "</span>" +
        '<div class="pager"><button class="button ghost small" data-action="rpt-page" data-page="' + (data.page - 1) + '"' + (data.page <= 0 ? " disabled" : "") + ">" + esc(t("rpt.prev")) + "</button>" +
        '<button class="button ghost small" data-action="rpt-page" data-page="' + (data.page + 1) + '"' + (data.page >= data.pages - 1 ? " disabled" : "") + ">" + esc(t("rpt.next")) + "</button></div></div>"
      : "";
    return '<div class="table-wrap rpt-table"><table><thead><tr>' +
      '<th style="width:22%">' + esc(t("rpt.col.recipient")) + "</th>" +
      '<th style="width:11%">' + esc(t("rpt.col.status")) + "</th>" +
      '<th style="width:11%">' + esc(t("rpt.col.sent")) + "</th>" +
      '<th style="width:11%">' + esc(t("rpt.col.delivered")) + "</th>" +
      '<th style="width:11%">' + esc(t("rpt.col.read")) + "</th>" +
      '<th style="width:17%">' + esc(t("rpt.col.replied")) + "</th>" +
      '<th style="width:17%">' + esc(t("rpt.col.reason")) + "</th>" +
      "</tr></thead><tbody>" + rows + "</tbody></table></div>" + pager;
  }

  function setHtml(id, html) {
    var element = document.getElementById(id);
    if (element) element.innerHTML = html;
  }

  function paint() {
    if (!activeRoute()) return;
    setHtml("rpt-actions", actionsHtml());
    setHtml("rpt-body", bodyHtml());
    bindBody();
    paintReport();
  }

  function paintActions() {
    if (!activeRoute()) return;
    setHtml("rpt-actions", actionsHtml());
  }

  function paintReport() {
    if (!activeRoute()) return;
    paintActions();
    setHtml("rpt-tiles", tilesHtml());
    setHtml("rpt-banner", bannerHtml());
    setHtml("rpt-chart", chartHtml());
    var series = state.report && state.report.series;
    var sub = document.getElementById("rpt-chart-sub");
    if (sub) sub.textContent = series && series.points && series.points.length ? t(series.unit === "day" ? "rpt.chartDay" : "rpt.chartHour") : "";
  }

  function paintTable() {
    if (!activeRoute()) return;
    setHtml("rpt-status", statusTabsHtml());
    setHtml("rpt-table", tableHtml());
    var tiles = document.querySelectorAll(".rpt-tile");
    Array.prototype.forEach.call(tiles, function (element) {
      element.classList.toggle("active", element.getAttribute("data-status") === state.status);
    });
  }

  function bindBody() {
    var select = document.getElementById("rpt-run");
    if (select) {
      select.addEventListener("change", function () {
        state.runId = select.value;
        sessionStorage.setItem("yajes.rpt.run", state.runId);
        state.report = null;
        state.rows = null;
        state.page = 0;
        paint();
        loadReport();
      });
    }
    var search = document.getElementById("rpt-search");
    if (search) {
      search.addEventListener("input", function () {
        clearTimeout(state.searchTimer);
        state.searchTimer = setTimeout(function () {
          state.q = search.value || "";
          state.page = 0;
          loadRows();
        }, 250);
      });
    }
  }

  function stopPolling() {
    if (state.pollTimer) {
      clearInterval(state.pollTimer);
      state.pollTimer = 0;
    }
  }

  function startPolling() {
    stopPolling();
    state.pollTimer = setInterval(function () {
      if (!activeRoute()) {
        stopPolling();
        return;
      }
      if (document.visibilityState !== "visible" || !state.runId) return;
      loadReport();
    }, 30000);
  }

  function onVisibilityChange() {
    if (document.visibilityState === "visible" && activeRoute()) {
      startPolling();
      if (state.runId) loadReport();
    } else {
      stopPolling();
    }
  }

  // ----- Home tiles ----------------------------------------------------------------------------

  function homeHtml() {
    return '<div class="home-grid rpt-home" id="rpt-home">' + homeCardsHtml() + "</div>";
  }

  function miniStats(totals) {
    var items = [
      ["sent", totals.sent, ""],
      ["delivered", totals.delivered, totals.deliveredRate + "%"],
      ["read", totals.read, totals.readRate + "%"],
      ["replied", totals.replied, totals.repliedRate + "%"],
      ["failed", totals.failed, ""]
    ];
    return '<div class="rpt-mini">' + items.map(function (item) {
      return '<div class="rpt-mini-item rpt-tile-' + item[0] + '"><span>' + esc(statusLabel(item[0])) + "</span><strong>" + esc(num(item[1])) + "</strong>" + (item[2] ? "<small>" + esc(item[2]) + "</small>" : "") + "</div>";
    }).join("") + "</div>";
  }

  function weekBars(days) {
    if (!days || !days.length) return "";
    var max = 1;
    days.forEach(function (day) { max = Math.max(max, day.sent + day.failed); });
    return '<div class="rpt-week">' + days.map(function (day) {
      var sent = Math.round((day.sent / max) * 100);
      var read = Math.round((day.read / max) * 100);
      var title = axisLabel(day.t, "day") + " · " + statusLabel("sent") + " " + day.sent + " · " + statusLabel("read") + " " + day.read + " · " + statusLabel("replied") + " " + day.replied;
      return '<div class="rpt-week-day" title="' + esc(title) + '"><div class="rpt-week-bar"><span class="rpt-week-sent" style="height:' + sent + '%"></span><span class="rpt-week-read" style="height:' + read + '%"></span></div><small>' + esc(axisLabel(day.t, "day")) + "</small></div>";
    }).join("") + "</div>";
  }

  function homeCardsHtml() {
    var data = home.data;
    if (!data || data.available === false) {
      return '<div class="card"><div class="card-header"><div><h2>' + esc(t("rpt.home.lastTitle")) + '</h2></div></div><div class="card-body"><div class="empty-inline">' + esc(t(data ? "rpt.home.none" : "rpt.loading")) + "</div></div></div>" +
        '<div class="card"><div class="card-header"><div><h2>' + esc(t("rpt.home.weekTitle")) + '</h2></div></div><div class="card-body"><div class="empty-inline">' + esc(t(data ? "rpt.home.weekNone" : "rpt.loading")) + "</div></div></div>";
    }
    var last = data.last;
    var lastBody = last
      ? '<p class="muted text-xs rpt-home-sub">' + esc([last.run.name, t("rpt.source." + last.run.source), when(last.run.started)].filter(Boolean).join(" · ")) + "</p>" + miniStats(last.totals)
      : '<div class="empty-inline">' + esc(t("rpt.home.none")) + "</div>";
    var lastCard = '<div class="card"><div class="card-header"><div><h2>' + esc(t("rpt.home.lastTitle")) + "</h2></div>" +
      (last ? '<button class="text-link" data-action="rpt-open-run" data-id="' + esc(last.run.id) + '">' + esc(t("rpt.home.view")) + "</button>" : "") +
      '</div><div class="card-body">' + lastBody + "</div></div>";
    var week = data.week || {};
    var weekBody = week.total ? miniStats(week) + weekBars(data.days) : '<div class="empty-inline">' + esc(t("rpt.home.weekNone")) + "</div>";
    var weekCard = '<div class="card"><div class="card-header"><div><h2>' + esc(t("rpt.home.weekTitle")) + '</h2></div><button class="text-link" data-route="' + ROUTE + '">' + esc(t("rpt.home.viewAll")) + '</button></div><div class="card-body">' + weekBody + "</div></div>";
    return lastCard + weekCard;
  }

  function loadHome() {
    if (home.loading) return;
    home.loading = true;
    ui.bridge.send("rpt.home", {}, 20000).then(function (data) {
      home.data = data || { available: false };
      home.loadedAt = Date.now();
    }).catch(function () {
      home.data = home.data || { available: false };
    }).then(function () {
      home.loading = false;
      var host = document.getElementById("rpt-home");
      if (host) host.innerHTML = homeCardsHtml();
    });
  }

  // ----- styles --------------------------------------------------------------------------------

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".rpt-actions{display:flex;flex-wrap:wrap;gap:8px}",
      ".rpt-toolbar{margin-bottom:12px}",
      ".rpt-pick{display:flex;align-items:center;gap:8px;font-size:12px;color:var(--muted)}",
      ".rpt-pick .select{min-width:280px;max-width:520px;color:var(--ink)}",
      ".rpt-tiles{display:grid;grid-template-columns:repeat(6,minmax(0,1fr));gap:12px;margin-bottom:16px}",
      ".rpt-tile.active{border-color:var(--brand);box-shadow:0 0 0 2px rgba(var(--brand-rgb),.15)}",
      ".rpt-tile-delivered .stat-value,.rpt-mini-item.rpt-tile-delivered strong{color:#2b7de9}",
      ".rpt-tile-read .stat-value,.rpt-mini-item.rpt-tile-read strong{color:#0a9bd8}",
      ".rpt-tile-replied .stat-value,.rpt-mini-item.rpt-tile-replied strong{color:var(--success)}",
      ".rpt-tile-failed .stat-value,.rpt-mini-item.rpt-tile-failed strong{color:var(--danger)}",
      ".rpt-tile-skipped .stat-value{color:var(--warning)}",
      ".rpt-banner{display:flex;align-items:center;gap:8px;padding:10px 12px;border-radius:10px;margin-bottom:10px;font-size:12.5px}",
      ".rpt-banner.warn{background:var(--warning-soft);color:var(--warning)}",
      ".rpt-banner .icon{width:16px;height:16px;flex:none}",
      ".rpt-meta{margin:0 0 10px}",
      ".rpt-chart{width:100%;height:auto;max-height:240px;display:block}",
      ".rpt-chart .rpt-bar-sent{fill:rgba(var(--brand-rgb),.28)}",
      ".rpt-chart .rpt-bar-failed{fill:var(--danger);opacity:.75}",
      ".rpt-chart path{fill:none;stroke-width:2;stroke-linejoin:round;stroke-linecap:round}",
      ".rpt-line-delivered{stroke:#2b7de9}.rpt-line-read{stroke:#0a9bd8;stroke-dasharray:4 3}.rpt-line-replied{stroke:var(--success)}",
      ".rpt-grid{stroke:var(--line);stroke-width:1}",
      ".rpt-axis{fill:var(--muted);font-size:10px}",
      ".rpt-legend{display:flex;flex-wrap:wrap;gap:14px;margin-top:8px;font-size:11.5px;color:var(--muted)}",
      ".rpt-legend-item{display:inline-flex;align-items:center;gap:6px}",
      ".rpt-swatch{width:12px;height:4px;border-radius:2px;display:inline-block}",
      ".rpt-sw-sent{background:rgba(var(--brand-rgb),.45);height:10px}.rpt-sw-delivered{background:#2b7de9}.rpt-sw-read{background:#0a9bd8}.rpt-sw-replied{background:var(--success)}.rpt-sw-failed{background:var(--danger);height:10px}",
      ".rpt-filter{display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:10px;margin-bottom:12px}",
      ".rpt-filter .panel-tabs{flex-wrap:wrap}",
      ".rpt-filter .search-field{min-width:240px}",
      ".rpt-table td{vertical-align:top;font-size:12px}",
      ".rpt-who strong{display:block;font-weight:600}",
      ".rpt-who small,.rpt-reply small{display:block;color:var(--muted);font-size:11px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}",
      ".rpt-reason{color:var(--muted);white-space:normal;overflow-wrap:anywhere}",
      ".rpt-badge{display:inline-flex;align-items:center;height:22px;padding:0 8px;border-radius:999px;font-size:11px;font-weight:600;white-space:nowrap;background:var(--surface-strong);color:var(--muted)}",
      ".rpt-badge.rpt-delivered{background:rgba(43,125,233,.12);color:#2b7de9}",
      ".rpt-badge.rpt-read{background:rgba(10,155,216,.14);color:#0a9bd8}",
      ".rpt-badge.rpt-replied{background:var(--success-soft);color:var(--success)}",
      ".rpt-badge.rpt-failed{background:var(--danger-soft);color:var(--danger)}",
      ".rpt-badge.rpt-skipped{background:var(--warning-soft);color:var(--warning)}",
      ".rpt-pager{display:flex;align-items:center;justify-content:space-between;gap:10px;margin-top:10px}",
      ".rpt-home{margin-bottom:16px;grid-template-columns:repeat(2,minmax(0,1fr))}",
      ".rpt-home-sub{margin:0 0 10px}",
      ".rpt-mini{display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:8px}",
      ".rpt-mini-item{display:flex;flex-direction:column;gap:2px;padding:8px 10px;border:1px solid var(--line);border-radius:10px;background:var(--surface-soft);min-width:0}",
      ".rpt-mini-item span{font-size:11px;color:var(--muted);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".rpt-mini-item strong{font-size:17px;font-weight:700}",
      ".rpt-mini-item small{font-size:10.5px;color:var(--muted)}",
      ".rpt-week{display:grid;grid-template-columns:repeat(7,minmax(0,1fr));gap:6px;margin-top:12px;align-items:end}",
      ".rpt-week-day{display:flex;flex-direction:column;align-items:center;gap:4px;min-width:0}",
      ".rpt-week-day small{font-size:10px;color:var(--muted);white-space:nowrap}",
      ".rpt-week-bar{position:relative;width:100%;max-width:26px;height:56px;border-radius:6px;background:var(--surface-strong);overflow:hidden}",
      ".rpt-week-sent,.rpt-week-read{position:absolute;bottom:0;inset-inline-start:0;width:100%;border-radius:6px}",
      ".rpt-week-sent{background:rgba(var(--brand-rgb),.35)}",
      ".rpt-week-read{background:#0a9bd8;opacity:.8}",
      "@media (max-width:1100px){.rpt-tiles{grid-template-columns:repeat(3,minmax(0,1fr))}}",
      "@media (max-width:900px){.rpt-home{grid-template-columns:1fr}}",
      "@media (max-width:700px){.rpt-tiles{grid-template-columns:repeat(2,minmax(0,1fr))}.rpt-mini{grid-template-columns:repeat(3,minmax(0,1fr))}.rpt-pick .select{min-width:0}}"
    ].join("\n");
    document.head.appendChild(style);
  }

  injectStyle();

  YAJES.registerToolPage(ROUTE, {
    titleKey: "rpt.title",
    render: pageHtml,
    bind: function () {
      if (!state.visibilityBound) {
        document.addEventListener("visibilitychange", onVisibilityChange);
        state.visibilityBound = true;
      }
      bindBody();
      loadRuns(false);
      startPolling();
    },
    actions: {
      "rpt-reload": function () { loadRuns(false); },
      "rpt-check": function () { checkNow(); },
      "rpt-csv": function () { exportCsv(); },
      "rpt-sheets": function () { exportSheets(); },
      "rpt-retry": function () { retryFailed(); },
      "rpt-delete": function () { deleteRun(); },
      "rpt-filter": function (element) {
        var status = element.getAttribute("data-status") || "all";
        state.status = state.status === status && status !== "all" ? "all" : status;
        state.page = 0;
        paintTable();
        loadRows();
      },
      "rpt-page": function (element) {
        var page = Number(element.getAttribute("data-page"));
        if (!isFinite(page) || page < 0) return;
        state.page = page;
        loadRows();
      },
      "rpt-open-run": function (element) {
        var id = element.getAttribute("data-id") || "";
        if (id) sessionStorage.setItem("yajes.rpt.run", id);
        state.runId = id;
        state.report = null;
        state.rows = null;
        state.page = 0;
        state.status = "all";
        state.q = "";
        ui.navigate(ROUTE);
      }
    }
  });

  if (typeof YAJES.registerHomeTile === "function") {
    YAJES.registerHomeTile({
      render: homeHtml,
      bind: function () {
        // Fresh numbers each time Home opens, at most every 15 seconds.
        if (!home.data || Date.now() - home.loadedAt > 15000) loadHome();
      }
    });
  }
})();
