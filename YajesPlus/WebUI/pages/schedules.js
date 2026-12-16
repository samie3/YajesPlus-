(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "schedules.title": "Scheduled sends",
    "schedules.subtitle": "Manage the WhatsApp campaigns waiting in the scheduler: edit pending sends, open reports, clone or delete them.",
    "schedules.statTotal": "Schedules",
    "schedules.statPending": "Pending",
    "schedules.statCompleted": "Completed",
    "schedules.statMissed": "Missed",
    "schedules.name": "Schedule name",
    "schedules.date": "Date and time",
    "schedules.type": "Type",
    "schedules.status": "Status",
    "schedules.actions": "Actions",
    "schedules.edit": "Edit",
    "schedules.report": "Report",
    "schedules.clone": "Clone",
    "schedules.sendNow": "Send now",
    "schedules.status.PENDING": "Pending",
    "schedules.status.COMPLETED": "Completed",
    "schedules.status.MISSED": "Missed",
    "schedules.type.SINGLE": "Individual",
    "schedules.type.GROUP": "Group",
    "schedules.editTitle": "Edit schedule",
    "schedules.editHint": "Only the name and time can be edited here. The campaign content stays as it was prepared.",
    "schedules.cloneTitle": "Clone schedule",
    "schedules.cloneHint": "Creates a new pending schedule with the same campaign content.",
    "schedules.cloneName": "New schedule name",
    "schedules.saved": "Schedule updated",
    "schedules.cloned": "Schedule cloned",
    "schedules.deleted": "Schedule deleted",
    "schedules.deleteTitle": "Delete schedule?",
    "schedules.deleteBody": "Delete \"{name}\"? This cannot be undone.",
    "schedules.reportTitle": "Schedule report",
    "schedules.noReport": "No report was saved for this schedule.",
    "schedules.startTitle": "Send this schedule now?",
    "schedules.startBody": "\"{name}\" will be queued to run now through the scheduler.",
    "schedules.started": "Queued to run now",
    "schedules.startedNoChecker": "Queued, but the scheduler is not running. It will run when the scheduler starts.",
    "schedules.checkerOff": "The scheduler is not running. Pending and queued schedules will not run until it starts.",
    "schedules.empty": "No scheduled sends",
    "schedules.emptyBody": "Schedules appear here after you schedule a campaign from the campaign launcher.",
    "schedules.loading": "Loading schedules…",
    "schedules.loadFailed": "The schedules could not be loaded.",
    "schedules.note": "Schedules are stored in the app database and run through the WhatsApp scheduler.",
    "schedules.keepReports": "Keep report in history",
    "schedules.keepReportsHint": "Saved reports stay attached to completed schedules so you can reopen them later.",
    "schedules.keepReportsSaved": "Report setting saved",
    "schedules.keepReportsOffTitle": "Turn off report history?",
    "schedules.keepReportsOffBody": "New reports will not be kept. What should happen to the reports already saved?",
    "schedules.keepReportsKeepOld": "Keep existing",
    "schedules.keepReportsDeleteOld": "Delete existing",
    "schedules.reportsCleared": "Saved reports deleted",
    "schedules.reportHint": "Read-only preview of the saved report.",
    "schedules.reportDownload": "Download report",
    "schedules.reportDelete": "Delete report",
    "schedules.reportSaved": "Report saved",
    "schedules.reportDeleted": "Report deleted",
    "schedules.reportDeleteTitle": "Delete saved report?",
    "schedules.reportDeleteBody": "Delete the saved report for \"{name}\"? The schedule itself stays.",
    "schedules.nameRequired": "Enter a schedule name.",
    "schedules.dateRequired": "Choose a date and time."
  });

  YAJES.i18n.add("ar", {
    "schedules.title": "الإرسال المجدول",
    "schedules.subtitle": "إدارة حملات واتساب المنتظرة في المجدول: عدّل الإرسال المعلّق، وافتح التقارير، وانسخ الجداول أو احذفها.",
    "schedules.statTotal": "الجداول",
    "schedules.statPending": "معلّقة",
    "schedules.statCompleted": "مكتملة",
    "schedules.statMissed": "فائتة",
    "schedules.name": "اسم الجدول",
    "schedules.date": "التاريخ والوقت",
    "schedules.type": "النوع",
    "schedules.status": "الحالة",
    "schedules.actions": "الإجراءات",
    "schedules.edit": "تعديل",
    "schedules.report": "التقرير",
    "schedules.clone": "نسخ",
    "schedules.sendNow": "إرسال الآن",
    "schedules.status.PENDING": "معلّق",
    "schedules.status.COMPLETED": "مكتمل",
    "schedules.status.MISSED": "فائت",
    "schedules.type.SINGLE": "فردي",
    "schedules.type.GROUP": "مجموعة",
    "schedules.editTitle": "تعديل الجدول",
    "schedules.editHint": "يمكن تعديل الاسم والوقت فقط من هنا. يبقى محتوى الحملة كما تم تجهيزه.",
    "schedules.cloneTitle": "نسخ الجدول",
    "schedules.cloneHint": "ينشئ جدولًا معلّقًا جديدًا بنفس محتوى الحملة.",
    "schedules.cloneName": "اسم الجدول الجديد",
    "schedules.saved": "تم تحديث الجدول",
    "schedules.cloned": "تم نسخ الجدول",
    "schedules.deleted": "تم حذف الجدول",
    "schedules.deleteTitle": "حذف الجدول؟",
    "schedules.deleteBody": "هل تريد حذف \"{name}\"؟ لا يمكن التراجع عن ذلك.",
    "schedules.reportTitle": "تقرير الجدول",
    "schedules.noReport": "لم يتم حفظ تقرير لهذا الجدول.",
    "schedules.startTitle": "إرسال هذا الجدول الآن؟",
    "schedules.startBody": "سيتم وضع \"{name}\" في قائمة التشغيل الفوري عبر المجدول.",
    "schedules.started": "تم وضعه في قائمة التشغيل الآن",
    "schedules.startedNoChecker": "تم وضعه في القائمة، لكن المجدول لا يعمل. سيتم تشغيله عند بدء المجدول.",
    "schedules.checkerOff": "المجدول لا يعمل. لن تُشغّل الجداول المعلّقة أو الموضوعة في القائمة حتى يبدأ.",
    "schedules.empty": "لا يوجد إرسال مجدول",
    "schedules.emptyBody": "تظهر الجداول هنا بعد جدولة حملة من نافذة إطلاق الحملة.",
    "schedules.loading": "جارٍ تحميل الجداول…",
    "schedules.loadFailed": "تعذر تحميل الجداول.",
    "schedules.note": "تُحفظ الجداول في قاعدة بيانات التطبيق وتُشغّل عبر مجدول واتساب.",
    "schedules.keepReports": "الاحتفاظ بالتقرير في السجل",
    "schedules.keepReportsHint": "تبقى التقارير المحفوظة مرتبطة بالجداول المكتملة لتتمكن من إعادة فتحها لاحقًا.",
    "schedules.keepReportsSaved": "تم حفظ إعداد التقارير",
    "schedules.keepReportsOffTitle": "إيقاف سجل التقارير؟",
    "schedules.keepReportsOffBody": "لن يتم الاحتفاظ بالتقارير الجديدة. ماذا تريد أن يحدث للتقارير المحفوظة حاليًا؟",
    "schedules.keepReportsKeepOld": "الإبقاء على الحالية",
    "schedules.keepReportsDeleteOld": "حذف الحالية",
    "schedules.reportsCleared": "تم حذف التقارير المحفوظة",
    "schedules.reportHint": "معاينة للقراءة فقط للتقرير المحفوظ.",
    "schedules.reportDownload": "تنزيل التقرير",
    "schedules.reportDelete": "حذف التقرير",
    "schedules.reportSaved": "تم حفظ التقرير",
    "schedules.reportDeleted": "تم حذف التقرير",
    "schedules.reportDeleteTitle": "حذف التقرير المحفوظ؟",
    "schedules.reportDeleteBody": "هل تريد حذف التقرير المحفوظ لـ \"{name}\"؟ سيبقى الجدول نفسه.",
    "schedules.nameRequired": "أدخل اسم الجدول.",
    "schedules.dateRequired": "اختر تاريخًا ووقتًا."
  });

  var STYLE_ID = "schedules-page-style";
  var state = { loaded: false, loading: false, items: [], checkerRunning: false, keepReports: true, error: "" };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name) {
    return ui.icon(name);
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".sch-page .sch-actions{display:flex;gap:4px;justify-content:flex-end;flex-wrap:wrap}",
      ".sch-page .sch-actions .button.icon-only{width:30px;min-height:30px}",
      ".sch-page .sch-actions .icon{width:14px;height:14px}",
      ".sch-page .sch-status.pending{background:#fef0c7;color:#93370d}",
      ".sch-page .sch-status.completed{background:#d1fadf;color:#05603a}",
      ".sch-page .sch-status.missed{background:#fee4e2;color:#b42318}",
      ".sch-page .sch-name{font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".sch-page .sch-date{white-space:nowrap}",
      ".sch-page .sch-report iframe{width:100%;height:min(65vh,560px);border:1px solid var(--line);border-radius:10px;background:#fff}",
      ".sch-page .sch-report-setting{padding:14px 16px;margin-bottom:12px}",
      ".sch-page .sch-toggle{display:flex;align-items:flex-start;gap:10px;cursor:pointer}",
      ".sch-page .sch-toggle input{flex:none;width:16px;height:16px;margin:2px 0 0;accent-color:#1a73e8}",
      ".sch-page .sch-toggle span{display:flex;flex-direction:column;gap:2px}",
      ".sch-page .sch-toggle small{font-weight:400}",
      ".sch-form .field input{width:100%}"
    ].join("\n");
    document.head.appendChild(style);
  }

  function statusLabel(status) {
    var key = "schedules.status." + String(status || "").toUpperCase();
    var label = t(key);
    return label === key ? (status || "—") : label;
  }

  function statusClass(status) {
    var value = String(status || "").toLowerCase();
    if (value === "pending" || value === "completed" || value === "missed") return value;
    return "proxy";
  }

  function typeLabel(type) {
    var key = "schedules.type." + String(type || "").toUpperCase();
    var label = t(key);
    return label === key ? (type || "—") : label;
  }

  function pad(value) {
    return String(value).length < 2 ? "0" + value : String(value);
  }

  function dateInputValue(date) {
    return date.getFullYear() + "-" + pad(date.getMonth() + 1) + "-" + pad(date.getDate()) + "T" + pad(date.getHours()) + ":" + pad(date.getMinutes());
  }

  function minDate() {
    return dateInputValue(new Date());
  }

  function defaultDate(minutes) {
    return dateInputValue(new Date(Date.now() + minutes * 60000));
  }

  function statHtml(key, value, iconName) {
    return '<div class="stat"><div class="stat-top"><span>' + esc(t(key)) + '</span><span class="stat-icon">' + icon(iconName) + '</span></div><div class="stat-value">' + ui.num(value) + "</div></div>";
  }

  function statsHtml() {
    var pending = state.items.filter(function (item) { return String(item.status).toUpperCase() === "PENDING"; }).length;
    var completed = state.items.filter(function (item) { return String(item.status).toUpperCase() === "COMPLETED"; }).length;
    var missed = state.items.filter(function (item) { return String(item.status).toUpperCase() === "MISSED"; }).length;
    return '<div class="stat-grid">' +
      statHtml("schedules.statTotal", state.items.length, "clock") +
      statHtml("schedules.statPending", pending, "refresh") +
      statHtml("schedules.statCompleted", completed, "check") +
      statHtml("schedules.statMissed", missed, "alert") +
      "</div>";
  }

  function actionButton(action, item, iconName, label, kind) {
    return '<button class="button ' + (kind || "ghost") + ' small icon-only" data-action="' + action + '" data-id="' + esc(item.id) + '" title="' + esc(label) + '" aria-label="' + esc(label) + '">' + icon(iconName) + "</button>";
  }

  function rowHtml(item) {
    var status = String(item.status || "").toUpperCase();
    var actions = "";
    if (status === "PENDING") actions += actionButton("schedules-edit", item, "compose", t("schedules.edit"));
    if (status === "COMPLETED" && item.hasResult) actions += actionButton("schedules-report", item, "info", t("schedules.report"));
    actions += actionButton("schedules-clone", item, "layers", t("schedules.clone"));
    if (status === "MISSED") actions += actionButton("schedules-start", item, "play", t("schedules.sendNow"));
    actions += actionButton("schedules-delete", item, "trash", t("common.delete"), "danger");
    return "<tr>" +
      '<td><div class="sch-name" title="' + esc(item.name) + '">' + esc(item.name || "—") + "</div></td>" +
      '<td><span class="badge proxy">' + esc(typeLabel(item.type)) + "</span></td>" +
      '<td class="mono sch-date">' + esc(item.date || "") + "</td>" +
      '<td><span class="badge sch-status ' + statusClass(item.status) + '">' + esc(statusLabel(item.status)) + "</span></td>" +
      '<td><div class="sch-actions">' + actions + "</div></td>" +
    "</tr>";
  }

  function tableHtml() {
    return '<div class="table-wrap"><table>' +
      '<colgroup><col style="width:27%"><col style="width:12%"><col style="width:18%"><col style="width:13%"><col style="width:200px"></colgroup>' +
      "<thead><tr>" +
        "<th>" + esc(t("schedules.name")) + "</th>" +
        "<th>" + esc(t("schedules.type")) + "</th>" +
        "<th>" + esc(t("schedules.date")) + "</th>" +
        "<th>" + esc(t("schedules.status")) + "</th>" +
        '<th class="align-end">' + esc(t("schedules.actions")) + "</th>" +
      "</tr></thead><tbody>" + state.items.map(rowHtml).join("") + "</tbody></table></div>";
  }

  function contentHtml() {
    if (state.error) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
    }
    if (!state.loaded) {
      return '<div class="card"><div class="empty-state"><div class="empty-icon">' + icon("refresh") + "</div><p>" + esc(t("schedules.loading")) + "</p></div></div>";
    }
    var checker = state.checkerRunning ? "" : '<div class="notice warning mb-12">' + icon("alert") + "<span>" + esc(t("schedules.checkerOff")) + "</span></div>";
    if (!state.items.length) {
      return checker + '<div class="card">' + ui.emptyState("clock", t("schedules.empty"), t("schedules.emptyBody"), "") + "</div>";
    }
    return checker + tableHtml();
  }

  function keepReportsHtml() {
    return '<div class="card sch-report-setting"><label class="sch-toggle">' +
      '<input type="checkbox" id="sch-keep-reports"' + (state.keepReports ? " checked" : "") + ">" +
      "<span><strong>" + esc(t("schedules.keepReports")) + '</strong><small class="muted">' + esc(t("schedules.keepReportsHint")) + "</small></span>" +
    "</label></div>";
  }

  function pageHtml() {
    return '<div class="page sch-page">' +
      ui.header("schedules.title", "schedules.subtitle",
        '<button class="button secondary" data-action="schedules-refresh">' + icon("refresh") + esc(t("common.refresh")) + "</button>") +
      '<div id="sch-stats">' + statsHtml() + "</div>" +
      keepReportsHtml() +
      '<div id="sch-content">' + contentHtml() + "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("schedules.note")) + "</p>" +
    "</div>";
  }

  function syncKeepReports() {
    var input = document.getElementById("sch-keep-reports");
    if (input) input.checked = !!state.keepReports;
  }

  function paint() {
    var stats = document.getElementById("sch-stats");
    if (stats) stats.innerHTML = statsHtml();
    var content = document.getElementById("sch-content");
    if (content) content.innerHTML = contentHtml();
    syncKeepReports();
  }

  function reload(force) {
    if (state.loading) return;
    if (state.loaded && !force) return;
    state.loading = true;
    ui.bridge.send("schedules.list", {}).then(function (data) {
      state.items = data && Array.isArray(data.schedules) ? data.schedules : [];
      state.checkerRunning = !!(data && data.checkerRunning);
      state.keepReports = !(data && data.keepReports === false);
      state.loaded = true;
      state.error = "";
    }).catch(function (error) {
      state.loaded = true;
      state.error = error.message || t("schedules.loadFailed");
    }).finally(function () {
      state.loading = false;
      if (currentRoute() === "schedules") paint();
    });
  }

  function itemById(id) {
    for (var index = 0; index < state.items.length; index++) {
      if (state.items[index].id === id) return state.items[index];
    }
    return null;
  }

  function openEdit(item) {
    var body = ui.showModal(t("schedules.editTitle"), "", [
      { label: t("common.cancel") },
      { label: t("common.save"), kind: "primary", onClick: function (element) { return saveEdit(item, element); } }
    ]);
    body.innerHTML = '<div class="sch-form">' +
      '<label class="field"><span>' + esc(t("schedules.name")) + '</span><input id="sch-name" type="text" maxlength="120" value="' + esc(item.name) + '"></label>' +
      '<label class="field mt-12"><span>' + esc(t("schedules.date")) + '</span><input id="sch-date" type="datetime-local" min="' + esc(minDate()) + '" value="' + esc(item.dateValue || "") + '"></label>' +
      '<p class="muted text-xs">' + esc(t("schedules.editHint")) + "</p>" +
    "</div>";
  }

  function saveEdit(item, body) {
    var nameInput = body.querySelector("#sch-name");
    var dateInput = body.querySelector("#sch-date");
    var name = nameInput ? nameInput.value.trim() : "";
    var date = dateInput ? dateInput.value : "";
    if (!name) {
      ui.toast(t("schedules.nameRequired"), "warning");
      if (nameInput) nameInput.focus();
      return false;
    }
    if (!date) {
      ui.toast(t("schedules.dateRequired"), "warning");
      if (dateInput) dateInput.focus();
      return false;
    }
    ui.bridge.send("schedules.save", { id: item.id, name: name, date: date }).then(function () {
      ui.closeModal();
      ui.toast(t("schedules.saved"), "success");
      reload(true);
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
    return false;
  }

  function openClone(item) {
    var body = ui.showModal(t("schedules.cloneTitle"), "", [
      { label: t("common.cancel") },
      { label: t("common.save"), kind: "primary", onClick: function (element) { return saveClone(item, element); } }
    ]);
    body.innerHTML = '<div class="sch-form">' +
      '<label class="field"><span>' + esc(t("schedules.cloneName")) + '</span><input id="sch-name" type="text" maxlength="120" value="' + esc((item.name || "") + " " + t("schedules.clone")) + '"></label>' +
      '<label class="field mt-12"><span>' + esc(t("schedules.date")) + '</span><input id="sch-date" type="datetime-local" min="' + esc(minDate()) + '" value="' + esc(defaultDate(10)) + '"></label>' +
      '<p class="muted text-xs">' + esc(t("schedules.cloneHint")) + "</p>" +
    "</div>";
  }

  function saveClone(item, body) {
    var nameInput = body.querySelector("#sch-name");
    var dateInput = body.querySelector("#sch-date");
    var name = nameInput ? nameInput.value.trim() : "";
    var date = dateInput ? dateInput.value : "";
    if (!name) {
      ui.toast(t("schedules.nameRequired"), "warning");
      if (nameInput) nameInput.focus();
      return false;
    }
    if (!date) {
      ui.toast(t("schedules.dateRequired"), "warning");
      if (dateInput) dateInput.focus();
      return false;
    }
    ui.bridge.send("schedules.clone", { id: item.id, name: name, date: date }).then(function () {
      ui.closeModal();
      ui.toast(t("schedules.cloned"), "success");
      reload(true);
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
    return false;
  }

  function openReport(item) {
    ui.bridge.send("schedules.report", { id: item.id }).then(function (data) {
      var result = data && data.result ? String(data.result) : "";
      if (!result.trim()) {
        ui.toast(t("schedules.noReport"), "warning");
        return;
      }
      var body = ui.showModal(t("schedules.reportTitle"), t("schedules.reportHint"), [
        { label: t("common.close") },
        {
          label: t("schedules.reportDelete"),
          kind: "danger",
          onClick: function () {
            confirmDeleteReport(item);
            return false;
          }
        },
        {
          label: t("schedules.reportDownload"),
          kind: "primary",
          onClick: function () {
            downloadReport(item);
            return false;
          }
        }
      ]);
      body.innerHTML = '<div class="sch-report"><iframe sandbox referrerpolicy="no-referrer" srcdoc="' + esc(result) + '" title="' + esc(t("schedules.reportTitle")) + '"></iframe></div>';
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function downloadReport(item) {
    ui.bridge.send("schedules.savereport", { id: item.id }, 600000).then(function (data) {
      if (data && data.saved) ui.toast(t("schedules.reportSaved"), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function confirmDeleteReport(item) {
    ui.showModal(t("schedules.reportDeleteTitle"), t("schedules.reportDeleteBody", { name: item.name }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("schedules.deletereport", { id: item.id }).then(function () {
            ui.closeModal();
            ui.toast(t("schedules.reportDeleted"), "success");
            reload(true);
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
          });
          return false;
        }
      }
    ]);
  }

  function saveKeepReports(keep, deleteExisting) {
    ui.bridge.send("schedules.savesettings", { keepReports: keep, deleteExisting: !!deleteExisting }).then(function (data) {
      state.keepReports = !(data && data.keepReports === false);
      syncKeepReports();
      ui.toast(t("schedules.keepReportsSaved"), "success");
      if (deleteExisting) ui.toast(t("schedules.reportsCleared"), "success");
      reload(true);
    }).catch(function (error) {
      syncKeepReports();
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function confirmKeepReportsOff() {
    ui.showModal(t("schedules.keepReportsOffTitle"), t("schedules.keepReportsOffBody"), [
      { label: t("common.cancel"), onClick: syncKeepReports },
      {
        label: t("schedules.keepReportsKeepOld"),
        onClick: function () {
          saveKeepReports(false, false);
        }
      },
      {
        label: t("schedules.keepReportsDeleteOld"),
        kind: "danger",
        onClick: function () {
          saveKeepReports(false, true);
        }
      }
    ]);
  }

  function onKeepReportsChanged() {
    var input = document.getElementById("sch-keep-reports");
    if (!input) return;
    if (input.checked) {
      saveKeepReports(true, false);
      return;
    }
    input.checked = true;
    confirmKeepReportsOff();
  }

  function confirmStart(item) {
    ui.showModal(t("schedules.startTitle"), t("schedules.startBody", { name: item.name }), [
      { label: t("common.cancel") },
      {
        label: t("schedules.sendNow"),
        kind: "primary",
        onClick: function () {
          ui.bridge.send("schedules.startnow", { id: item.id }).then(function (data) {
            ui.closeModal();
            if (data && data.checkerRunning) ui.toast(t("schedules.started"), "success");
            else ui.toast(t("schedules.startedNoChecker"), "warning");
            reload(true);
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
          });
          return false;
        }
      }
    ]);
  }

  function confirmDelete(item) {
    ui.showModal(t("schedules.deleteTitle"), t("schedules.deleteBody", { name: item.name }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("schedules.delete", { id: item.id }).then(function () {
            ui.closeModal();
            ui.toast(t("schedules.deleted"), "success");
            reload(true);
          }).catch(function (error) {
            ui.toast(error.message || t("toast.error"), "error");
          });
          return false;
        }
      }
    ]);
  }

  injectStyle();

  YAJES.registerToolPage("schedules", {
    titleKey: "schedules.title",
    render: pageHtml,
    bind: function () {
      var keep = document.getElementById("sch-keep-reports");
      if (keep) keep.onchange = onKeepReportsChanged;
      reload(false);
    },
    actions: {
      "schedules-refresh": function () { reload(true); },
      "schedules-edit": function (element) { var item = itemById(element.getAttribute("data-id")); if (item) openEdit(item); },
      "schedules-report": function (element) { var item = itemById(element.getAttribute("data-id")); if (item) openReport(item); },
      "schedules-clone": function (element) { var item = itemById(element.getAttribute("data-id")); if (item) openClone(item); },
      "schedules-start": function (element) { var item = itemById(element.getAttribute("data-id")); if (item) confirmStart(item); },
      "schedules-delete": function (element) { var item = itemById(element.getAttribute("data-id")); if (item) confirmDelete(item); }
    }
  });
})();
