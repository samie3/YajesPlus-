(function () {
  "use strict";

  var YAJES = window.YAJES;
  var ui = YAJES.ui;
  var ROUTE = "save-contacts";
  var PAGE_SIZE = 50;
  var STAGES = ["connecting", "injecting", "waiting", "paused", "fetching", "done", "stopped", "connected"];

  YAJES.i18n.add("en", {
    "saveContacts.title": "Save My Contacts",
    "saveContacts.subtitle": "Save your WhatsApp contacts and groups to a table, then export it to Excel.",
    "saveContacts.back": "All tools",
    "saveContacts.open": "Open WhatsApp",
    "saveContacts.connect": "Connect",
    "saveContacts.connected": "WhatsApp connected",
    "saveContacts.notConnected": "WhatsApp is not connected",
    "saveContacts.connectTitle": "Connect WhatsApp",
    "saveContacts.connectBody": "Open the shared WhatsApp browser, scan the QR code if asked, then press Connect.",
    "saveContacts.openHint": "WhatsApp opens in the shared browser. Come back here when it is connected.",
    "saveContacts.connectedToast": "WhatsApp is connected.",
    "saveContacts.chooseTitle": "Save from WhatsApp",
    "saveContacts.chooseBody": "Saved contacts include numbers, names, labels and country codes. Groups include the group link and whether you can send to them.",
    "saveContacts.saveContacts": "Save saved contacts",
    "saveContacts.saveGroups": "Save groups",
    "saveContacts.progressTitle": "Reading from WhatsApp…",
    "saveContacts.progressBody": "{seconds}s elapsed. Keep WhatsApp open until it finishes.",
    "saveContacts.stop": "Stop",
    "saveContacts.stopping": "Stopping after the current step…",
    "saveContacts.stage.connecting": "Preparing the WhatsApp session…",
    "saveContacts.stage.injecting": "Preparing WhatsApp…",
    "saveContacts.stage.waiting": "Waiting for WhatsApp to be ready…",
    "saveContacts.stage.paused": "WhatsApp disconnected - waiting for it to reconnect…",
    "saveContacts.stage.fetching": "Reading data from WhatsApp…",
    "saveContacts.stage.done": "Finished",
    "saveContacts.stage.stopped": "Stopped",
    "saveContacts.stage.connected": "Connected",
    "saveContacts.extracted": "Saved {count} rows.",
    "saveContacts.export": "Export Excel",
    "saveContacts.exportEmpty": "Save rows before exporting.",
    "saveContacts.exported": "Exported {count} rows to {path}",
    "saveContacts.clear": "Clear",
    "saveContacts.clearTitle": "Clear the saved rows?",
    "saveContacts.clearBody": "This only clears the table in this tool. Nothing is deleted from WhatsApp.",
    "saveContacts.cleared": "The table is cleared.",
    "saveContacts.search": "Search name, number or label",
    "saveContacts.statRows": "Rows",
    "saveContacts.statRowsFoot": "Saved from WhatsApp",
    "saveContacts.statNamed": "With a name",
    "saveContacts.statNamedFoot": "Rows that have a name",
    "saveContacts.statCanSend": "Can send",
    "saveContacts.statCanSendFoot": "Groups you can post in",
    "saveContacts.statShowing": "Showing",
    "saveContacts.statShowingFoot": "After search",
    "saveContacts.empty": "Nothing saved yet",
    "saveContacts.emptyBody": "Connect to WhatsApp, then save your contacts or groups.",
    "saveContacts.noMatch": "No rows match your search",
    "saveContacts.noMatchBody": "Try a different name, number or label.",
    "saveContacts.headerNumber": "Number",
    "saveContacts.headerName": "Name",
    "saveContacts.headerLabels": "Labels",
    "saveContacts.headerCountry": "Country",
    "saveContacts.headerGroup": "Group",
    "saveContacts.headerCanSend": "Can send",
    "saveContacts.headerLink": "Group link",
    "saveContacts.yes": "Yes",
    "saveContacts.no": "No",
    "saveContacts.prev": "Previous",
    "saveContacts.next": "Next",
    "saveContacts.page": "Page {page} of {pages}",
    "saveContacts.showingRows": "{from}-{to} of {total}",
    "saveContacts.notConnectedAction": "Open WhatsApp and connect first.",
    "saveContacts.busyAction": "Wait for the current extraction to finish.",
    "saveContacts.connectionLost": "Lost the connection to WhatsApp. Reconnect and try again.",
    "saveContacts.selectAll": "Select all",
    "saveContacts.selectNone": "Select none",
    "saveContacts.selected": "{count} selected",
    "saveContacts.exportHint": "Only checked rows are exported. Leave everything unchecked to export all rows.",
    "saveContacts.toggleRow": "Include this row in the export"
  });

  YAJES.i18n.add("ar", {
    "saveContacts.title": "حفظ جهات الاتصال",
    "saveContacts.subtitle": "احفظ جهات اتصال واتساب والمجموعات في جدول، ثم صدّره إلى Excel.",
    "saveContacts.back": "كل الأدوات",
    "saveContacts.open": "فتح واتساب",
    "saveContacts.connect": "اتصال",
    "saveContacts.connected": "واتساب متصل",
    "saveContacts.notConnected": "واتساب غير متصل",
    "saveContacts.connectTitle": "اربط واتساب",
    "saveContacts.connectBody": "افتح متصفح واتساب المشترك، وامسح رمز QR إن طُلب، ثم اضغط اتصال.",
    "saveContacts.openHint": "يفتح واتساب في المتصفح المشترك. عُد إلى هنا عندما يصبح متصلًا.",
    "saveContacts.connectedToast": "تم الاتصال بواتساب.",
    "saveContacts.chooseTitle": "الحفظ من واتساب",
    "saveContacts.chooseBody": "تشمل جهات الاتصال المحفوظة الأرقام والأسماء والتصنيفات ورموز الدول. وتشمل المجموعات رابط المجموعة وإمكانية الإرسال إليها.",
    "saveContacts.saveContacts": "حفظ جهات الاتصال",
    "saveContacts.saveGroups": "حفظ المجموعات",
    "saveContacts.progressTitle": "جارٍ القراءة من واتساب…",
    "saveContacts.progressBody": "انقضت {seconds} ثانية. أبقِ واتساب مفتوحًا حتى الانتهاء.",
    "saveContacts.stop": "إيقاف",
    "saveContacts.stopping": "سيتم الإيقاف بعد الخطوة الحالية…",
    "saveContacts.stage.connecting": "جارٍ تهيئة جلسة واتساب…",
    "saveContacts.stage.injecting": "جارٍ تجهيز واتساب…",
    "saveContacts.stage.waiting": "في انتظار جاهزية واتساب…",
    "saveContacts.stage.paused": "انقطع اتصال واتساب، في انتظار إعادة الاتصال…",
    "saveContacts.stage.fetching": "جارٍ قراءة البيانات من واتساب…",
    "saveContacts.stage.done": "انتهى",
    "saveContacts.stage.stopped": "تم الإيقاف",
    "saveContacts.stage.connected": "متصل",
    "saveContacts.extracted": "تم حفظ {count} من الصفوف.",
    "saveContacts.export": "تصدير Excel",
    "saveContacts.exportEmpty": "احفظ الصفوف قبل التصدير.",
    "saveContacts.exported": "تم تصدير {count} من الصفوف إلى {path}",
    "saveContacts.clear": "مسح",
    "saveContacts.clearTitle": "مسح الصفوف المحفوظة؟",
    "saveContacts.clearBody": "يمسح هذا الجدول في الأداة فقط. لا يُحذف أي شيء من واتساب.",
    "saveContacts.cleared": "تم مسح الجدول.",
    "saveContacts.search": "ابحث بالاسم أو الرقم أو التصنيف",
    "saveContacts.statRows": "الصفوف",
    "saveContacts.statRowsFoot": "محفوظة من واتساب",
    "saveContacts.statNamed": "بها اسم",
    "saveContacts.statNamedFoot": "صفوف لها اسم",
    "saveContacts.statCanSend": "يمكن الإرسال",
    "saveContacts.statCanSendFoot": "مجموعات يمكنك النشر فيها",
    "saveContacts.statShowing": "المعروض",
    "saveContacts.statShowingFoot": "بعد البحث",
    "saveContacts.empty": "لا يوجد شيء محفوظ بعد",
    "saveContacts.emptyBody": "اتصل بواتساب ثم احفظ جهات الاتصال أو المجموعات.",
    "saveContacts.noMatch": "لا توجد صفوف تطابق بحثك",
    "saveContacts.noMatchBody": "جرّب اسمًا أو رقمًا أو تصنيفًا آخر.",
    "saveContacts.headerNumber": "الرقم",
    "saveContacts.headerName": "الاسم",
    "saveContacts.headerLabels": "التصنيفات",
    "saveContacts.headerCountry": "الدولة",
    "saveContacts.headerGroup": "المجموعة",
    "saveContacts.headerCanSend": "يمكن الإرسال",
    "saveContacts.headerLink": "رابط المجموعة",
    "saveContacts.yes": "نعم",
    "saveContacts.no": "لا",
    "saveContacts.prev": "السابق",
    "saveContacts.next": "التالي",
    "saveContacts.page": "صفحة {page} من {pages}",
    "saveContacts.showingRows": "{from}-{to} من {total}",
    "saveContacts.notConnectedAction": "افتح واتساب واتصل أولًا.",
    "saveContacts.busyAction": "انتظر انتهاء الاستخراج الحالي.",
    "saveContacts.connectionLost": "انقطع الاتصال بواتساب. أعد الاتصال ثم حاول مرة أخرى.",
    "saveContacts.selectAll": "تحديد الكل",
    "saveContacts.selectNone": "إلغاء التحديد",
    "saveContacts.selected": "المحدد: {count}",
    "saveContacts.exportHint": "تُصدَّر الصفوف المحددة فقط. اترك الكل غير محدد لتصدير كل الصفوف.",
    "saveContacts.toggleRow": "تضمين هذا الصف في التصدير"
  });

  injectStyle();

  var state = {
    loaded: false,
    loading: false,
    busy: false,
    stage: "",
    kind: "contacts",
    connected: false,
    browserOpen: false,
    rows: [],
    selected: {},
    query: "",
    page: 0,
    elapsed: 0
  };

  var pollTimer = null;
  var pollFails = 0;

  function injectStyle() {
    if (document.getElementById("save-contacts-style")) return;
    var style = document.createElement("style");
    style.id = "save-contacts-style";
    style.textContent = [
      ".sv-progress { display:flex; align-items:center; justify-content:space-between; gap:12px; margin-bottom:16px; flex-wrap:wrap; }",
      ".sv-progress .gm-loading { flex:1; min-width:220px; }",
      ".sv-progress-meta { margin:2px 0 0; color:var(--muted); font-size:11.5px; }",
      ".sv-label-row { display:flex; align-items:flex-end; gap:8px; flex-wrap:wrap; margin-top:12px; }",
      ".sv-label-row .field { min-width:220px; }",
      ".sv-num { direction:ltr; unicode-bidi:isolate; text-align:start; }",
      ".sv-select { display:flex; align-items:center; gap:8px; flex-wrap:wrap; margin:0 0 12px; }",
      ".sv-check { width:40px; }",
      ".sv-check input { width:16px; height:16px; cursor:pointer; }",
      ".sv-export-hint { margin:0; color:var(--muted); font-size:11.5px; margin-inline-start:auto; }"
    ].join("\n");
    document.head.appendChild(style);
  }

  function hashRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function refresh() {
    if (hashRoute() === ROUTE) ui.render();
  }

  function refreshResults() {
    var host = document.getElementById("sv-results");
    if (host) host.innerHTML = results();
    else refresh();
  }

  function stageText(stage) {
    var key = STAGES.indexOf(stage) >= 0 ? stage : "connecting";
    return ui.t("saveContacts.stage." + key);
  }

  function connectedNow() {
    if (ui.whatsappConnected) return ui.whatsappConnected(state.connected);
    return state.connected || ui.state().connection === "connected";
  }

  function startPoll() {
    if (pollTimer) return;
    pollFails = 0;
    pollTimer = setInterval(function () {
      if (hashRoute() !== ROUTE) { stopPoll(); return; }
      ui.bridge.send("save-contacts.state", {}, 15000).then(function (data) {
        pollFails = 0;
        if (!data) return;
        state.busy = !!data.busy;
        state.stage = data.stage || "";
        state.elapsed = Number(data.elapsed) || 0;
        state.connected = !!data.connected;
        if (state.busy) updateProgress();
        else { stopPoll(); applySnapshot(data); }
      }).catch(function () {
        pollFails += 1;
        if (pollFails < 2) return;
        stopPoll();
        state.busy = false;
        ui.toast(ui.t("saveContacts.connectionLost"), "warning");
        refresh();
      });
    }, 1200);
  }

  function stopPoll() {
    if (pollTimer) { clearInterval(pollTimer); pollTimer = null; }
  }

  function updateProgress() {
    var host = document.getElementById("sv-progress");
    if (!host) { refresh(); return; }
    host.innerHTML = progressInner();
  }

  function applySnapshot(data) {
    if (!data) return;
    state.loaded = true;
    state.busy = !!data.busy;
    state.stage = data.stage || "";
    state.kind = data.kind === "groups" ? "groups" : "contacts";
    state.connected = !!data.connected;
    state.browserOpen = !!data.browserOpen;
    state.rows = Array.isArray(data.rows) ? data.rows : [];
    state.elapsed = Number(data.elapsed) || 0;
    pruneSelection();
    if (!state.busy) stopPoll();
    refresh();
  }

  function pruneSelection() {
    Object.keys(state.selected).forEach(function (key) {
      var index = Number(key);
      if (!(index >= 0 && index < state.rows.length)) delete state.selected[key];
    });
  }

  function selectedIndexes() {
    return Object.keys(state.selected).map(Number).filter(function (index) {
      return state.selected[index] && index >= 0 && index < state.rows.length;
    }).sort(function (a, b) { return a - b; });
  }

  function selectedCount() {
    return selectedIndexes().length;
  }

  function loadState() {
    if (state.loading) return;
    state.loading = true;
    ui.bridge.send("save-contacts.state", {}, 15000).then(function (data) {
      state.loading = false;
      applySnapshot(data);
    }).catch(function (error) {
      state.loading = false;
      state.loaded = true;
      ui.toast(error.message || ui.t("toast.error"), "error");
      refresh();
    });
  }

  function connect() {
    if (state.busy) return;
    state.busy = true;
    state.stage = "connecting";
    state.elapsed = 0;
    refresh();
    startPoll();
    ui.bridge.send("save-contacts.connect", {}, 180000).then(function (data) {
      stopPoll();
      applySnapshot(data);
      ui.toast(ui.t("saveContacts.connectedToast"), "success");
    }).catch(function (error) {
      stopPoll();
      state.busy = false;
      ui.toast(error.message || ui.t("toast.error"), "error");
      refresh();
    });
  }

  function extract(kind) {
    if (state.busy) { ui.toast(ui.t("saveContacts.busyAction"), "info"); return; }
    if (!connectedNow()) { ui.toast(ui.t("saveContacts.notConnectedAction"), "warning"); return; }
    state.busy = true;
    state.stage = "connecting";
    state.kind = kind === "groups" ? "groups" : "contacts";
    state.rows = [];
    state.selected = {};
    state.page = 0;
    state.elapsed = 0;
    refresh();
    startPoll();
    ui.bridge.send("save-contacts.extract", { kind: kind }, 1800000).then(function (data) {
      stopPoll();
      applySnapshot(data);
      if (data && data.stage === "stopped") ui.toast(ui.t("saveContacts.stage.stopped"), "info");
      else ui.toast(ui.t("saveContacts.extracted", { count: ui.num(data && data.count) }), "success");
    }).catch(function (error) {
      stopPoll();
      state.busy = false;
      ui.toast(error.message || ui.t("toast.error"), "error");
      refresh();
    });
  }

  function stop() {
    ui.bridge.send("save-contacts.stop", {}, 15000).then(function () {
      ui.toast(ui.t("saveContacts.stopping"), "info");
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    });
  }

  function clearRows() {
    if (state.busy) { ui.toast(ui.t("saveContacts.busyAction"), "info"); return; }
    if (!state.rows.length) return;
    ui.showModal(ui.t("saveContacts.clearTitle"), ui.t("saveContacts.clearBody"), [
      { label: ui.t("modal.cancel") },
      { label: ui.t("saveContacts.clear"), kind: "primary", onClick: function () {
        ui.bridge.send("save-contacts.clear", {}, 30000).then(function (data) {
          applySnapshot(data);
          ui.toast(ui.t("saveContacts.cleared"), "success");
        }).catch(function (error) {
          ui.toast(error.message || ui.t("toast.error"), "error");
        });
      } }
    ]);
  }

  function exportRows() {
    if (!state.rows.length) { ui.toast(ui.t("saveContacts.exportEmpty"), "warning"); return; }
    ui.bridge.send("save-contacts.export", { indexes: selectedIndexes() }, 600000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      ui.logActivity("exportContacts", { value: data.path });
      ui.toast(ui.t("saveContacts.exported", { count: ui.num(data.exported), path: data.path }), "success");
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    });
  }

  function progressInner() {
    return '<div class="gm-loading">' + ui.icon("refresh") +
      '<div><strong>' + ui.esc(ui.t("saveContacts.progressTitle")) + '</strong>' +
      '<p>' + ui.esc(stageText(state.stage)) + '</p>' +
      '<p class="sv-progress-meta">' + ui.esc(ui.t("saveContacts.progressBody", { seconds: ui.num(state.elapsed) })) + '</p></div></div>' +
      '<button class="button danger small" data-action="save-contacts-stop">' + ui.icon("x") + ui.esc(ui.t("saveContacts.stop")) + '</button>';
  }

  function progressCard() {
    return '<div class="card pad sv-progress" id="sv-progress">' + progressInner() + '</div>';
  }

  function connectCard(connected, busy) {
    return '<div class="card pad">' +
      '<div class="gm-step-head"><span class="gm-step">1</span><div><h2>' + ui.esc(ui.t("saveContacts.connectTitle")) + '</h2><p>' + ui.esc(ui.t("saveContacts.connectBody")) + '</p></div></div>' +
      '<div class="gm-status ' + (connected ? "ok" : "warn") + '">' + ui.icon(connected ? "check" : "wifi") + '<span>' + ui.esc(connected ? ui.t("saveContacts.connected") : ui.t("saveContacts.notConnected")) + '</span></div>' +
      '<div class="gm-actions"><button class="button secondary" data-action="save-contacts-connect" ' + (busy ? "disabled" : "") + '>' + ui.icon("plug") + ui.esc(ui.t("saveContacts.connect")) + '</button></div>' +
      '<p class="paste-hint">' + ui.esc(ui.t("saveContacts.openHint")) + '</p>' +
      '</div>';
  }

  function saveCard(connected, busy) {
    var disabled = (!connected || busy) ? "disabled" : "";
    return '<div class="card pad">' +
      '<div class="gm-step-head"><span class="gm-step">2</span><div><h2>' + ui.esc(ui.t("saveContacts.chooseTitle")) + '</h2><p>' + ui.esc(ui.t("saveContacts.chooseBody")) + '</p></div></div>' +
      '<div class="gm-actions">' +
      '<button class="button primary" data-action="save-contacts-extract" data-kind="contacts" ' + disabled + '>' + ui.icon("contacts") + ui.esc(ui.t("saveContacts.saveContacts")) + '</button>' +
      '<button class="button secondary" data-action="save-contacts-extract" data-kind="groups" ' + disabled + '>' + ui.icon("campaigns") + ui.esc(ui.t("saveContacts.saveGroups")) + '</button>' +
      '</div></div>';
  }

  function page() {
    var connected = connectedNow();
    var busy = state.busy;
    return '<div class="page">' +
      ui.header("saveContacts.title", "saveContacts.subtitle",
        '<button class="button ghost" data-route="tools">' + ui.icon("arrow") + ui.esc(ui.t("saveContacts.back")) + '</button>' +
        '<button class="button secondary" data-action="save-contacts-open">' + ui.icon("qr") + ui.esc(ui.t("saveContacts.open")) + '</button>') +
      '<div class="gm-steps">' + connectCard(connected, busy) + saveCard(connected, busy) + '</div>' +
      (busy ? progressCard() : "") +
      '<div class="toolbar">' +
      '<div class="toolbar-left"><label class="search-field">' + ui.icon("search") + '<input id="sv-search" type="search" value="' + ui.esc(state.query) + '" placeholder="' + ui.esc(ui.t("saveContacts.search")) + '" autocomplete="off"></label></div>' +
      '<div class="toolbar-right">' +
      '<button class="button secondary" data-action="save-contacts-export" ' + (state.rows.length && !busy ? "" : "disabled") + '>' + ui.icon("download") + ui.esc(ui.t("saveContacts.export")) + '</button>' +
      '<button class="button danger" data-action="save-contacts-clear" ' + (state.rows.length && !busy ? "" : "disabled") + '>' + ui.icon("trash") + ui.esc(ui.t("saveContacts.clear")) + '</button>' +
      '</div></div>' +
      '<div id="sv-results">' + results() + '</div>' +
      '</div>';
  }

  function filteredRows() {
    var query = state.query.trim().toLowerCase();
    return state.rows.map(function (row, index) {
      return { row: row, index: index };
    }).filter(function (item) {
      if (!query) return true;
      var row = item.row;
      return [row.number, row.rawNumber, row.name, row.labels, row.country, row.id, row.link].some(function (value) {
        return String(value == null ? "" : value).toLowerCase().indexOf(query) >= 0;
      });
    });
  }

  function namedCount() {
    return state.rows.filter(function (row) {
      return state.kind === "groups" ? !!row.canSend : !!(row.name && String(row.name).trim());
    }).length;
  }

  function results() {
    if (!state.rows.length) {
      return '<div class="card">' + ui.emptyState("contacts", ui.t("saveContacts.empty"), ui.t("saveContacts.emptyBody"), "") + '</div>';
    }
    var filtered = filteredRows();
    if (!filtered.length) {
      return '<div class="card">' + ui.emptyState("search", ui.t("saveContacts.noMatch"), ui.t("saveContacts.noMatchBody"), (YAJES.pickers ? YAJES.pickers.clearSearchButton("sv-search") : "")) + '</div>';
    }
    var pages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    var pageIndex = Math.min(Math.max(0, state.page), pages - 1);
    state.page = pageIndex;
    var start = pageIndex * PAGE_SIZE;
    var slice = filtered.slice(start, start + PAGE_SIZE);
    var groups = state.kind === "groups";
    var body = slice.map(function (item) {
      return rowHtml(item.row, item.index, groups);
    }).join("");
    var headers = groups
      ? [ui.t("saveContacts.headerGroup"), ui.t("saveContacts.headerCanSend"), ui.t("saveContacts.headerLink")]
      : [ui.t("saveContacts.headerNumber"), ui.t("saveContacts.headerName"), ui.t("saveContacts.headerLabels"), ui.t("saveContacts.headerCountry")];
    var head = '<th class="sv-check"></th><th style="width:56px">#</th>' + headers.map(function (label) { return '<th>' + ui.esc(label) + '</th>'; }).join("");
    return '<div class="stat-grid" style="grid-template-columns:repeat(3,minmax(0,1fr))">' +
      stat("contacts", ui.t("saveContacts.statRows"), ui.num(state.rows.length), ui.t("saveContacts.statRowsFoot")) +
      stat(groups ? "campaigns" : "check", groups ? ui.t("saveContacts.statCanSend") : ui.t("saveContacts.statNamed"), ui.num(namedCount()), groups ? ui.t("saveContacts.statCanSendFoot") : ui.t("saveContacts.statNamedFoot")) +
      stat("search", ui.t("saveContacts.statShowing"), ui.num(filtered.length), ui.t("saveContacts.statShowingFoot")) +
      '</div>' +
      selectionBar(filtered) +
      '<div class="table-wrap"><table><thead><tr>' + head + '</tr></thead><tbody>' + body + '</tbody></table>' +
      '<div class="table-footer"><span>' + ui.esc(ui.t("saveContacts.showingRows", { from: ui.num(start + 1), to: ui.num(start + slice.length), total: ui.num(filtered.length) })) + '</span>' +
      '<div class="pager">' +
      '<button class="button ghost small" data-action="save-contacts-page" data-page="' + (pageIndex - 1) + '" ' + (pageIndex <= 0 ? "disabled" : "") + '>' + ui.esc(ui.t("saveContacts.prev")) + '</button>' +
      '<span class="text-xs subtle">' + ui.esc(ui.t("saveContacts.page", { page: ui.num(pageIndex + 1), pages: ui.num(pages) })) + '</span>' +
      '<button class="button ghost small" data-action="save-contacts-page" data-page="' + (pageIndex + 1) + '" ' + (pageIndex >= pages - 1 ? "disabled" : "") + '>' + ui.esc(ui.t("saveContacts.next")) + '</button>' +
      '</div></div></div>';
  }

  function selectionBar(filtered) {
    var allSelected = filtered.length > 0 && filtered.every(function (item) { return !!state.selected[item.index]; });
    return '<div class="sv-select">' +
      '<button class="button ghost small" data-action="save-contacts-select-all" ' + (allSelected ? "disabled" : "") + '>' + ui.icon("check") + ui.esc(ui.t("saveContacts.selectAll")) + '</button>' +
      '<button class="button ghost small" data-action="save-contacts-select-none" ' + (selectedCount() ? "" : "disabled") + '>' + ui.icon("x") + ui.esc(ui.t("saveContacts.selectNone")) + '</button>' +
      '<span class="text-xs subtle">' + ui.esc(ui.t("saveContacts.selected", { count: ui.num(selectedCount()) })) + '</span>' +
      '<p class="sv-export-hint">' + ui.esc(ui.t("saveContacts.exportHint")) + '</p>' +
      '</div>';
  }

  function stat(iconName, label, value, foot) {
    return '<div class="stat"><div class="stat-top"><span>' + ui.esc(label) + '</span><span class="stat-icon">' + ui.icon(iconName) + '</span></div><div class="stat-value">' + ui.esc(value) + '</div><div class="stat-foot">' + ui.esc(foot) + '</div></div>';
  }

  function rowHtml(row, index, groups) {
    var check = '<td class="sv-check"><input type="checkbox" data-action="save-contacts-toggle" data-index="' + index + '"' + (state.selected[index] ? " checked" : "") + ' aria-label="' + ui.esc(ui.t("saveContacts.toggleRow")) + '"></td>';
    if (groups) {
      var link = String(row.link || "");
      var linkCell = /^https:\/\//i.test(link)
        ? '<a class="mono" href="' + ui.esc(link) + '" target="_blank" rel="noreferrer">' + ui.esc(link) + '</a>'
        : '<span class="mono">' + ui.esc(link || "—") + '</span>';
      return '<tr>' + check + '<td class="muted">' + ui.num(index + 1) + '</td>' +
        '<td>' + ui.esc(row.name || "—") + '</td>' +
        '<td>' + (row.canSend ? '<span class="badge default">' + ui.esc(ui.t("saveContacts.yes")) + '</span>' : '<span class="badge proxy">' + ui.esc(ui.t("saveContacts.no")) + '</span>') + '</td>' +
        '<td>' + linkCell + '</td></tr>';
    }
    return '<tr>' + check + '<td class="muted">' + ui.num(index + 1) + '</td>' +
      '<td class="mono sv-num" dir="ltr">' + ui.esc(row.number || "") + '</td>' +
      '<td>' + ui.esc(row.name || "—") + '</td>' +
      '<td>' + ui.esc(row.labels || "—") + '</td>' +
      '<td>' + ui.esc(row.country || "—") + '</td></tr>';
  }

  function bind() {
    var search = document.getElementById("sv-search");
    if (search) {
      // 1.0.28: the list redraws once typing pauses.
      search.addEventListener("input", ui.debounce(function () {
        state.query = search.value;
        state.page = 0;
        refreshResults();
      }, 150));
    }
    if (!state.loaded && !state.loading) loadState();
    if (state.busy) startPoll();
  }

  YAJES.registerToolPage(ROUTE, {
    titleKey: "saveContacts.title",
    render: page,
    bind: bind,
    actions: {
      "save-contacts-open": function () {
        ui.bridge.send("open-whatsapp", {}).catch(function (error) {
          ui.toast(error.message || ui.t("toast.error"), "error");
        });
      },
      "save-contacts-connect": function () {
        connect();
      },
      "save-contacts-extract": function (element) {
        extract(element.getAttribute("data-kind") || "contacts");
      },
      "save-contacts-stop": function () {
        stop();
      },
      "save-contacts-clear": function () {
        clearRows();
      },
      "save-contacts-export": function () {
        exportRows();
      },
      "save-contacts-page": function (element) {
        state.page = Math.max(0, Number(element.getAttribute("data-page")) || 0);
        refreshResults();
      },
      "save-contacts-toggle": function (element) {
        var index = Number(element.getAttribute("data-index"));
        if (!(index >= 0 && index < state.rows.length)) return;
        if (state.selected[index]) delete state.selected[index];
        else state.selected[index] = true;
        refreshResults();
      },
      "save-contacts-select-all": function () {
        filteredRows().forEach(function (item) { state.selected[item.index] = true; });
        refreshResults();
      },
      "save-contacts-select-none": function () {
        state.selected = {};
        refreshResults();
      }
    }
  });
})();
