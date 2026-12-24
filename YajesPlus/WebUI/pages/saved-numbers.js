(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "savedNumbers.title": "Saved numbers",
    "savedNumbers.subtitle": "Numbers collected automatically from incoming and outgoing WhatsApp messages.",
    "savedNumbers.statTotal": "Saved numbers",
    "savedNumbers.statIn": "Incoming",
    "savedNumbers.statOut": "Outgoing",
    "savedNumbers.statShown": "Matching",
    "savedNumbers.search": "Search number or name",
    "savedNumbers.filter": "Direction",
    "savedNumbers.all": "All directions",
    "savedNumbers.in": "Incoming",
    "savedNumbers.out": "Outgoing",
    "savedNumbers.number": "Number",
    "savedNumbers.name": "Name",
    "savedNumbers.label": "Label",
    "savedNumbers.direction": "Direction",
    "savedNumbers.count": "Count",
    "savedNumbers.inCount": "In",
    "savedNumbers.outCount": "Out",
    "savedNumbers.both": "In + Out",
    "savedNumbers.firstSeen": "First seen",
    "savedNumbers.lastSeen": "Last seen",
    "savedNumbers.actions": "Actions",
    "savedNumbers.unnamed": "No name",
    "savedNumbers.unknown": "Unknown number",
    "savedNumbers.unknownTip": "WhatsApp shows this chat only by a hidden id ({id}), not by its phone number. The number appears here as soon as WhatsApp gives it; until then it cannot be added to contacts or used in a campaign.",
    "savedNumbers.unknownAdd": "This chat has no phone number yet, so it cannot be added to contacts.",
    "savedNumbers.empty": "No saved numbers yet",
    "savedNumbers.emptyBody": "Numbers appear here automatically when messages arrive or when replies are sent.",
    "savedNumbers.noMatch": "No matching numbers",
    "savedNumbers.noMatchBody": "Try another search or change the direction filter.",
    "savedNumbers.loading": "Loading saved numbers…",
    "savedNumbers.loadFailed": "The saved numbers could not be loaded.",
    "savedNumbers.note": "Collected while the app is open. Add a number to your contacts to use it in campaigns.",
    "savedNumbers.export": "Export CSV",
    "savedNumbers.exportVcard": "Save to phone",
    "savedNumbers.exportGoogle": "Google CSV",
    "savedNumbers.exported": "Exported {count} numbers to {path}",
    "savedNumbers.editLabel": "Edit label",
    "savedNumbers.labelTitle": "Label this number",
    "savedNumbers.labelBody": "Give it a short title such as [in-client1] or [out-client1]. It is saved with the number.",
    "savedNumbers.labelSave": "Save label",
    "savedNumbers.labelSaved": "Label saved.",
    "savedNumbers.add": "Add to contacts",
    "savedNumbers.addTitle": "Add to contacts?",
    "savedNumbers.addBody": "Add {number} to your contact list?",
    "savedNumbers.added": "{count} numbers added to contacts",
    "savedNumbers.addedNone": "That number is already in your contacts",
    "savedNumbers.deleteTitle": "Delete saved number?",
    "savedNumbers.deleteBody": "Remove {number} from the saved numbers list? This does not delete it from contacts.",
    "savedNumbers.deleted": "Saved number deleted",
    "savedNumbers.clearTitle": "Clear saved numbers?",
    "savedNumbers.clearBody": "This removes saved numbers from the list. Contacts are not affected.",
    "savedNumbers.cleared": "{count} saved numbers removed",
    "savedNumbers.showing": "Showing {from}–{to} of {total}",
    "savedNumbers.page": "Page {page} of {pages}",
    "savedNumbers.prev": "Previous",
    "savedNumbers.next": "Next",
    "savedNumbers.refresh": "Refresh"
  });

  YAJES.i18n.add("ar", {
    "savedNumbers.title": "الأرقام المحفوظة",
    "savedNumbers.subtitle": "أرقام تُجمع تلقائيًا من رسائل واتساب الواردة والصادرة.",
    "savedNumbers.statTotal": "الأرقام المحفوظة",
    "savedNumbers.statIn": "وارد",
    "savedNumbers.statOut": "صادر",
    "savedNumbers.statShown": "مطابق",
    "savedNumbers.search": "بحث برقم أو اسم",
    "savedNumbers.filter": "الاتجاه",
    "savedNumbers.all": "كل الاتجاهات",
    "savedNumbers.in": "وارد",
    "savedNumbers.out": "صادر",
    "savedNumbers.number": "الرقم",
    "savedNumbers.name": "الاسم",
    "savedNumbers.label": "التسمية",
    "savedNumbers.direction": "الاتجاه",
    "savedNumbers.count": "العدد",
    "savedNumbers.inCount": "وارد",
    "savedNumbers.outCount": "صادر",
    "savedNumbers.both": "وارد + صادر",
    "savedNumbers.firstSeen": "أول ظهور",
    "savedNumbers.lastSeen": "آخر ظهور",
    "savedNumbers.actions": "الإجراءات",
    "savedNumbers.unnamed": "بدون اسم",
    "savedNumbers.unknown": "رقم غير معروف",
    "savedNumbers.unknownTip": "يعرض واتساب هذه المحادثة بمعرّف مخفي ({id}) وليس برقم الهاتف. سيظهر الرقم هنا عندما يوفّره واتساب، وحتى ذلك الحين لا يمكن إضافتها إلى جهات الاتصال أو استخدامها في حملة.",
    "savedNumbers.unknownAdd": "لا يوجد رقم هاتف لهذه المحادثة بعد، لذلك لا يمكن إضافتها إلى جهات الاتصال.",
    "savedNumbers.empty": "لا توجد أرقام محفوظة بعد",
    "savedNumbers.emptyBody": "تظهر الأرقام هنا تلقائيًا عند وصول الرسائل أو إرسال الردود.",
    "savedNumbers.noMatch": "لا توجد أرقام مطابقة",
    "savedNumbers.noMatchBody": "جرّب بحثًا آخر أو غيّر فلتر الاتجاه.",
    "savedNumbers.loading": "جارٍ تحميل الأرقام المحفوظة…",
    "savedNumbers.loadFailed": "تعذر تحميل الأرقام المحفوظة.",
    "savedNumbers.note": "تُجمع أثناء فتح التطبيق. أضف الرقم إلى جهات الاتصال لاستخدامه في الحملات.",
    "savedNumbers.export": "تصدير CSV",
    "savedNumbers.exportVcard": "حفظ في الهاتف",
    "savedNumbers.exportGoogle": "Google CSV",
    "savedNumbers.exported": "تم تصدير {count} رقمًا إلى {path}",
    "savedNumbers.editLabel": "تعديل التسمية",
    "savedNumbers.labelTitle": "تسمية هذا الرقم",
    "savedNumbers.labelBody": "أعطِه عنوانًا قصيرًا مثل [in-client1] أو [out-client1]. يُحفظ مع الرقم.",
    "savedNumbers.labelSave": "حفظ التسمية",
    "savedNumbers.labelSaved": "تم حفظ التسمية.",
    "savedNumbers.add": "إضافة إلى جهات الاتصال",
    "savedNumbers.addTitle": "إضافة إلى جهات الاتصال؟",
    "savedNumbers.addBody": "هل تريد إضافة {number} إلى قائمة جهات الاتصال؟",
    "savedNumbers.added": "تمت إضافة {count} رقمًا إلى جهات الاتصال",
    "savedNumbers.addedNone": "هذا الرقم موجود بالفعل في جهات الاتصال",
    "savedNumbers.deleteTitle": "حذف الرقم المحفوظ؟",
    "savedNumbers.deleteBody": "هل تريد إزالة {number} من قائمة الأرقام المحفوظة؟ لن يُحذف من جهات الاتصال.",
    "savedNumbers.deleted": "تم حذف الرقم المحفوظ",
    "savedNumbers.clearTitle": "مسح الأرقام المحفوظة؟",
    "savedNumbers.clearBody": "سيؤدي هذا إلى إزالة الأرقام المحفوظة من القائمة. لن تتأثر جهات الاتصال.",
    "savedNumbers.cleared": "تمت إزالة {count} رقمًا محفوظًا",
    "savedNumbers.showing": "عرض {from}–{to} من {total}",
    "savedNumbers.page": "صفحة {page} من {pages}",
    "savedNumbers.prev": "السابق",
    "savedNumbers.next": "التالي",
    "savedNumbers.refresh": "تحديث"
  });

  var STYLE_ID = "saved-numbers-page-style";
  var POLL_MS = 3000;
  var PAGE_SIZE = 100;
  var state = {
    loaded: false,
    loading: false,
    busy: false,
    timer: null,
    searchTimer: null,
    seq: 0,
    query: "",
    direction: "all",
    page: 1,
    data: null,
    error: ""
  };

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
      ".saved-numbers-page .sn-toolbar .search-field input{width:220px}",
      ".saved-numbers-page .sn-dir{height:34px;padding:0 9px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font-size:12.5px}",
      ".saved-numbers-page .sn-actions{display:flex;gap:4px;justify-content:flex-end}",
      ".saved-numbers-page .sn-actions .button.icon-only{width:30px;min-height:30px}",
      ".saved-numbers-page .sn-actions .icon{width:14px;height:14px}",
      ".saved-numbers-page .sn-num{font-variant-numeric:tabular-nums;white-space:nowrap}",
      ".saved-numbers-page .sn-name{max-width:280px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".saved-numbers-page .sn-when{white-space:nowrap}",
      ".saved-numbers-page .sn-unknown{display:inline-flex;align-items:center;gap:4px;color:var(--muted, #667085);font-size:12.5px;white-space:nowrap}",
      ".saved-numbers-page .sn-unknown .icon{width:13px;height:13px}"
    ].join("\n");
    document.head.appendChild(style);
  }

  // 1.0.27: one line ("24 ديسمبر · 5:04 م"; today: the time only; another year: the full date), full date as tooltip.
  function stampText(value) {
    if (!value) return "—";
    var date = new Date(value);
    if (isNaN(date.getTime())) return String(value);
    var now = new Date();
    var time = ui.formatDate(value, "time", { plain: true });
    if (date.toDateString() === now.toDateString()) return time;
    if (date.getFullYear() !== now.getFullYear()) return ui.formatDate(value, "date", { plain: true });
    return ui.formatDate(value, "day", { plain: true }) + " · " + time;
  }

  function counts() {
    var data = state.data;
    return data && data.counts ? data.counts : { all: 0, in: 0, out: 0 };
  }

  function statCard(labelKey, value, iconName, foot) {
    return '<div class="stat"><div class="stat-top"><span>' + esc(t(labelKey)) + '</span><span class="stat-icon">' + icon(iconName) + '</span></div>' +
      '<div class="stat-value">' + ui.num(value) + "</div>" +
      (foot ? '<div class="stat-foot">' + esc(foot) + "</div>" : "") + "</div>";
  }

  function statsHtml() {
    var data = state.data;
    var current = counts();
    return '<div class="stat-grid">' +
      statCard("savedNumbers.statTotal", current.all || 0, "contacts", "") +
      statCard("savedNumbers.statIn", current["in"] || 0, "download", "") +
      statCard("savedNumbers.statOut", current.out || 0, "upload", "") +
      statCard("savedNumbers.statShown", data ? data.filtered || 0 : 0, "search", "") +
      "</div>";
  }

  function directionLabel(direction) {
    if (direction === "both") return t("savedNumbers.both");
    return direction === "out" ? t("savedNumbers.out") : t("savedNumbers.in");
  }

  function rowHtml(entry) {
    // 1.0.27: the label the user gave, else the WhatsApp name; the name shown under it when both exist.
    var label = entry.label || "";
    var whoName = entry.name && entry.name !== label ? entry.name : "";
    var title = label || whoName;
    var name = title
      ? '<div class="sn-name" title="' + esc(title + (label && whoName ? " · " + whoName : "")) + '">' + esc(title) + (label && whoName ? ' <span class="subtle">· ' + esc(whoName) + "</span>" : "") + "</div>"
      : '<span class="subtle">' + esc(t("savedNumbers.unnamed")) + "</span>";
    // A chat WhatsApp shows only by a linked id has no phone number: never print the id as "+number".
    var numberCell = entry.unknown
      ? '<td class="sn-num"><span class="sn-unknown" title="' + esc(t("savedNumbers.unknownTip", { id: entry.lid || "" })) + '">' + icon("alert") + esc(t("savedNumbers.unknown")) + "</span></td>"
      : '<td class="mono sn-num" dir="ltr">' + esc(entry.number) + "</td>";
    return "<tr" + (entry.unknown ? ' class="sn-row-unknown"' : "") + ">" +
      numberCell +
      "<td>" + name + "</td>" +
      '<td><span class="badge ' + (entry.direction === "in" ? "default" : "proxy") + '">' + esc(directionLabel(entry.direction)) + "</span></td>" +
      '<td class="num">' + ui.num(entry.inCount || 0) + "</td>" +
      '<td class="num">' + ui.num(entry.outCount || 0) + "</td>" +
      '<td class="text-xs sn-when" title="' + esc(entry.lastSeen ? ui.formatDate(entry.lastSeen, "dateTime", { plain: true }) : "") + '"><bdi>' + esc(stampText(entry.lastSeen)) + "</bdi></td>" +
      '<td><div class="sn-actions">' +
        '<button class="button ghost small icon-only" data-action="saved-numbers-label" data-number="' + esc(entry.number) + '" data-label="' + esc(entry.label || "") + '" title="' + esc(t("savedNumbers.editLabel")) + '" aria-label="' + esc(t("savedNumbers.editLabel")) + '">' + icon("compose") + "</button>" +
        '<button class="button ghost small icon-only" data-action="saved-numbers-add" data-number="' + esc(entry.number) + '" data-direction="all" title="' + esc(entry.unknown ? t("savedNumbers.unknownAdd") : t("savedNumbers.add")) + '" aria-label="' + esc(t("savedNumbers.add")) + '"' + (entry.unknown ? " disabled" : "") + ">" + icon("contacts") + "</button>" +
        '<button class="button danger small icon-only" data-action="saved-numbers-delete" data-number="' + esc(entry.number) + '" data-direction="all" title="' + esc(t("common.delete")) + '" aria-label="' + esc(t("common.delete")) + '">' + icon("trash") + "</button>" +
      "</div></td>" +
    "</tr>";
  }

  function tableHtml(data) {
    var rows = data.numbers || [];
    var page = Number(data.page) || 1;
    var pages = Number(data.pages) || 1;
    var total = Number(data.filtered) || 0;
    var from = total === 0 ? 0 : (page - 1) * (Number(data.pageSize) || PAGE_SIZE) + 1;
    var to = Math.min(total, page * (Number(data.pageSize) || PAGE_SIZE));
    return '<div class="table-wrap"><table>' +
      '<colgroup><col style="width:20%"><col><col style="width:100px"><col style="width:64px"><col style="width:64px"><col style="width:140px"><col style="width:120px"></colgroup>' +
      "<thead><tr>" +
        "<th>" + esc(t("savedNumbers.number")) + "</th>" +
        "<th>" + esc(t("savedNumbers.label")) + "</th>" +
        "<th>" + esc(t("savedNumbers.direction")) + "</th>" +
        "<th>" + esc(t("savedNumbers.inCount")) + "</th>" +
        "<th>" + esc(t("savedNumbers.outCount")) + "</th>" +
        "<th>" + esc(t("savedNumbers.lastSeen")) + "</th>" +
        '<th class="align-end">' + esc(t("savedNumbers.actions")) + "</th>" +
      "</tr></thead><tbody>" + rows.map(rowHtml).join("") + "</tbody></table>" +
      '<div class="table-footer"><span>' + esc(t("savedNumbers.showing", { from: ui.num(from), to: ui.num(to), total: ui.num(total) })) + "</span>" +
      '<div class="pager">' +
        '<button class="button ghost small" data-action="saved-numbers-page" data-page="' + (page - 1) + '"' + (page <= 1 ? " disabled" : "") + ">" + esc(t("savedNumbers.prev")) + "</button>" +
        '<span class="text-xs subtle">' + esc(t("savedNumbers.page", { page: ui.num(page), pages: ui.num(pages) })) + "</span>" +
        '<button class="button ghost small" data-action="saved-numbers-page" data-page="' + (page + 1) + '"' + (page >= pages ? " disabled" : "") + ">" + esc(t("savedNumbers.next")) + "</button>" +
      "</div></div></div>";
  }

  function contentHtml() {
    if (state.error && !state.data) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
    }
    if (!state.loaded) {
      return '<div class="card"><div class="empty-state"><div class="empty-icon">' + icon("refresh") + "</div><p>" + esc(t("savedNumbers.loading")) + "</p></div></div>";
    }
    var data = state.data;
    if (!data || !data.counts || !data.counts.all) {
      return '<div class="card">' + ui.emptyState("contacts", t("savedNumbers.empty"), t("savedNumbers.emptyBody"), "") + "</div>";
    }
    if (!data.numbers || !data.numbers.length) {
      return '<div class="card">' + ui.emptyState("search", t("savedNumbers.noMatch"), t("savedNumbers.noMatchBody"), "") + "</div>";
    }
    return tableHtml(data);
  }

  function toolbarHtml() {
    return '<div class="toolbar sn-toolbar">' +
      '<div class="toolbar-left"><label class="search-field">' + icon("search") +
        '<input id="sn-search" type="search" value="' + esc(state.query) + '" placeholder="' + esc(t("savedNumbers.search")) + '" autocomplete="off">' +
      "</label>" +
      '<select class="sn-dir" id="sn-direction" aria-label="' + esc(t("savedNumbers.filter")) + '">' +
        '<option value="all"' + (state.direction === "all" ? " selected" : "") + ">" + esc(t("savedNumbers.all")) + "</option>" +
        '<option value="in"' + (state.direction === "in" ? " selected" : "") + ">" + esc(t("savedNumbers.in")) + "</option>" +
        '<option value="out"' + (state.direction === "out" ? " selected" : "") + ">" + esc(t("savedNumbers.out")) + "</option>" +
      "</select></div>" +
      "</div>";
  }

  function pageHtml() {
    return '<div class="page saved-numbers-page" id="sn-page">' +
      ui.header("savedNumbers.title", "savedNumbers.subtitle",
        '<button class="button secondary" data-action="saved-numbers-refresh">' + icon("refresh") + esc(t("savedNumbers.refresh")) + "</button>" +
        '<button class="button secondary" data-action="saved-numbers-export" disabled>' + icon("file") + esc(t("savedNumbers.export")) + "</button>" +
        '<button class="button secondary" data-action="saved-numbers-export-vcard" disabled>' + icon("contacts") + esc(t("savedNumbers.exportVcard")) + "</button>" +
        '<button class="button secondary" data-action="saved-numbers-export-google" disabled>' + (ui.googleLogo || icon("download")) + esc(t("savedNumbers.exportGoogle")) + "</button>" +
        // Icon only, like the Contacts file page: five labelled buttons do not fit one row at 1280 px in English.
        '<button class="icon-button danger" data-action="saved-numbers-clear" title="' + esc(t("common.clear")) + '" aria-label="' + esc(t("common.clear")) + '" disabled>' + icon("trash") + "</button>") +
      '<div id="sn-stats">' + statsHtml() + "</div>" +
      toolbarHtml() +
      '<div id="sn-body">' + contentHtml() + "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("savedNumbers.note")) + "</p>" +
    "</div>";
  }

  function applyData(data) {
    state.data = data || null;
    state.loaded = true;
    state.error = "";
    if (state.data && state.data.page) {
      state.page = Number(state.data.page) || 1;
    }
  }

  function paint() {
    var stats = document.getElementById("sn-stats");
    if (stats) stats.innerHTML = statsHtml();
    var body = document.getElementById("sn-body");
    if (body) body.innerHTML = contentHtml();
    var exportButton = document.querySelector("[data-action='saved-numbers-export']");
    if (exportButton) exportButton.disabled = !(state.data && state.data.counts && state.data.counts.all > 0);
    var vcardButton = document.querySelector("[data-action='saved-numbers-export-vcard']");
    if (vcardButton) vcardButton.disabled = !(state.data && state.data.counts && state.data.counts.all > 0);
    var googleButton = document.querySelector("[data-action='saved-numbers-export-google']");
    if (googleButton) googleButton.disabled = !(state.data && state.data.counts && state.data.counts.all > 0);
    var clearButton = document.querySelector("[data-action='saved-numbers-clear']");
    if (clearButton) clearButton.disabled = !(state.data && state.data.counts && state.data.counts.all > 0);
  }

  function load(force) {
    if (state.loading && !force) return;
    var seq = ++state.seq;
    state.loading = true;
    ui.bridge.send("inbox.saved", {
      action: "list",
      search: state.query,
      direction: state.direction,
      page: state.page,
      pageSize: PAGE_SIZE
    }, 30000).then(function (data) {
      if (seq !== state.seq) return;
      applyData(data);
    }).catch(function (error) {
      if (seq !== state.seq) return;
      state.loaded = true;
      state.error = error.message || t("savedNumbers.loadFailed");
    }).finally(function () {
      if (seq !== state.seq) return;
      state.loading = false;
      if (document.getElementById("sn-page")) paint();
    });
  }

  function stopPoll() {
    if (state.timer) {
      clearInterval(state.timer);
      state.timer = null;
    }
  }

  function startPoll() {
    stopPoll();
    state.timer = setInterval(function () {
      if (!document.getElementById("sn-page")) {
        stopPoll();
        return;
      }
      if (document.hidden || state.loading || state.busy) return;
      var query = state.query;
      var direction = state.direction;
      var page = state.page;
      state.busy = true;
      ui.bridge.send("inbox.saved", {
        action: "list",
        search: query,
        direction: direction,
        page: page,
        pageSize: PAGE_SIZE
      }, 20000).then(function (data) {
        if (query !== state.query || direction !== state.direction || page !== state.page) return;
        applyData(data);
        paint();
      }).catch(function () {
      }).finally(function () {
        state.busy = false;
      });
    }, POLL_MS);
  }

  function exportCsv() {
    ui.bridge.send("inbox.saved", {
      action: "export",
      search: state.query,
      direction: state.direction
    }, 600000).then(function (data) {
      if (!data || data.cancelled) return;
      ui.toast(t("savedNumbers.exported", { count: ui.num(data.exported || 0), path: data.path || "" }), "success");
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function exportVCard() {
    ui.bridge.send("inbox.saved", {
      action: "export-vcard",
      search: state.query,
      direction: state.direction
    }, 600000).then(function (data) {
      if (!data || data.cancelled) return;
      ui.toast(t("savedNumbers.exported", { count: ui.num(data.exported || 0), path: data.path || "" }), "success");
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function exportGoogle() {
    ui.bridge.send("inbox.saved", {
      action: "export-google",
      search: state.query,
      direction: state.direction
    }, 600000).then(function (data) {
      if (!data || data.cancelled) return;
      ui.toast(t("savedNumbers.exported", { count: ui.num(data.exported || 0), path: data.path || "" }), "success");
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function editLabel(number, current) {
    var body = ui.showModal(t("savedNumbers.labelTitle"), t("savedNumbers.labelBody"), [
      { label: t("common.cancel") },
      { label: t("savedNumbers.labelSave"), kind: "primary", onClick: function (element) {
        var input = element.querySelector("#sn-label-input");
        var label = input ? input.value.trim() : "";
        ui.bridge.send("inbox.saved", { action: "label", number: number, label: label }, 30000).then(function () {
          ui.toast(t("savedNumbers.labelSaved"), "success");
          load(true);
        }).catch(function (error) {
          ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
        });
      } }
    ]);
    body.innerHTML = '<label class="field"><span>' + esc(t("savedNumbers.label")) + '</span><input id="sn-label-input" type="text" maxlength="40" value="' + esc(current || "") + '" placeholder="[in-client1]"></label>';
    var input = body.querySelector("#sn-label-input");
    if (input) { input.focus(); input.select(); }
  }

  function addToContacts(number, direction) {
    ui.bridge.send("inbox.saved", {
      action: "add-to-contacts",
      number: number,
      direction: direction || "all"
    }, 30000).then(function (data) {
      if (data && Number(data.added) > 0) {
        ui.toast(t("savedNumbers.added", { count: ui.num(data.added) }), "success");
      } else {
        ui.toast(t("savedNumbers.addedNone"), "warning");
      }
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function confirmAdd(number, direction) {
    ui.showModal(t("savedNumbers.addTitle"), t("savedNumbers.addBody", { number: number }), [
      { label: t("common.cancel") },
      {
        label: t("savedNumbers.add"),
        kind: "primary",
        onClick: function () {
          addToContacts(number, direction);
        }
      }
    ]);
  }

  function confirmDelete(number, direction) {
    ui.showModal(t("savedNumbers.deleteTitle"), t("savedNumbers.deleteBody", { number: String(number).indexOf("lid:") === 0 ? t("savedNumbers.unknown") : number }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("inbox.saved", { action: "delete", number: number, direction: direction }, 30000).then(function () {
            ui.toast(t("savedNumbers.deleted"), "success");
            load(true);
          }).catch(function (error) {
            ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
        }
      }
    ]);
  }

  function clearNumbers() {
    ui.showModal(t("savedNumbers.clearTitle"), t("savedNumbers.clearBody"), [
      { label: t("common.cancel") },
      {
        label: t("common.clear"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("inbox.saved", { action: "clear", direction: "all" }, 30000).then(function (data) {
            ui.toast(t("savedNumbers.cleared", { count: ui.num(data && data.removed ? data.removed : 0) }), "success");
            load(true);
          }).catch(function (error) {
            ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
        }
      }
    ]);
  }

  injectStyle();

  YAJES.registerToolPage("saved-numbers", {
    titleKey: "savedNumbers.title",
    render: pageHtml,
    bind: function () {
      var search = document.getElementById("sn-search");
      if (state.searchTimer) {
        clearTimeout(state.searchTimer);
        state.searchTimer = null;
      }
      if (search) {
        search.addEventListener("input", function () {
          state.query = search.value;
          state.page = 1;
          if (state.searchTimer) clearTimeout(state.searchTimer);
          state.searchTimer = setTimeout(function () { load(true); }, 250);
        });
        search.addEventListener("keydown", function (event) {
          if (event.key === "Escape" && search.value) {
            event.stopPropagation();
            if (state.searchTimer) {
              clearTimeout(state.searchTimer);
              state.searchTimer = null;
            }
            search.value = "";
            state.query = "";
            state.page = 1;
            load(true);
          }
        });
      }
      var direction = document.getElementById("sn-direction");
      if (direction) {
        direction.addEventListener("change", function () {
          state.direction = direction.value;
          state.page = 1;
          load(true);
        });
      }
      stopPoll();
      load(true);
      startPoll();
    },
    actions: {
      "saved-numbers-refresh": function () { load(true); },
      "saved-numbers-export": function () { exportCsv(); },
      "saved-numbers-export-vcard": function () { exportVCard(); },
      "saved-numbers-export-google": function () { exportGoogle(); },
      "saved-numbers-label": function (element) {
        editLabel(element.getAttribute("data-number") || "", element.getAttribute("data-label") || "");
      },
      "saved-numbers-clear": function () { clearNumbers(); },
      "saved-numbers-page": function (element) {
        var page = Number(element.getAttribute("data-page"));
        if (isFinite(page) && page >= 1) {
          state.page = Math.round(page);
          load(true);
        }
      },
      "saved-numbers-add": function (element) {
        confirmAdd(element.getAttribute("data-number") || "", element.getAttribute("data-direction") || "all");
      },
      "saved-numbers-delete": function (element) {
        confirmDelete(element.getAttribute("data-number") || "", element.getAttribute("data-direction") || "all");
      }
    }
  });
})();
