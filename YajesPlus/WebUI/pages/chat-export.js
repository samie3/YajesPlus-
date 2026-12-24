(function () {
  "use strict";

  var YAJES = window.YAJES;
  var ui = YAJES.ui;
  var ROUTE = "chat-export";
  var PAGE_SIZE = 50;
  var STAGES = ["connecting", "injecting", "waiting", "paused", "fetching", "done", "stopped", "connected"];

  YAJES.i18n.add("en", {
    "chatExport.title": "Chat List Export",
    "chatExport.subtitle": "Collect your chats, filter them by label, then export the list to Excel.",
    "chatExport.back": "All tools",
    "chatExport.open": "Open WhatsApp",
    "chatExport.connect": "Connect",
    "chatExport.connected": "WhatsApp connected",
    "chatExport.notConnected": "WhatsApp is not connected",
    "chatExport.connectTitle": "Connect WhatsApp",
    "chatExport.connectBody": "Open the shared WhatsApp browser, scan the QR code if asked, then press Connect.",
    "chatExport.openHint": "WhatsApp opens in the shared browser. Come back here when it is connected.",
    "chatExport.connectedToast": "WhatsApp is connected.",
    "chatExport.grabTitle": "Collect chats",
    "chatExport.grabBody": "Grab every chat on the account, or pick a label to grab only the chats that carry it.",
    "chatExport.grabAll": "Grab all chats",
    "chatExport.grabByLabel": "Grab by label",
    "chatExport.label": "Label",
    "chatExport.chooseLabel": "Choose a label",
    "chatExport.refreshLabels": "Refresh labels",
    "chatExport.labelsEmpty": "No labels found on this account.",
    "chatExport.labelsLoading": "Loading labels…",
    "chatExport.labelsLoaded": "Labels updated.",
    "chatExport.chooseLabelFirst": "Choose a label first.",
    "chatExport.progressTitle": "Reading chats from WhatsApp…",
    "chatExport.progressBody": "{seconds}s elapsed. Keep WhatsApp open until it finishes.",
    "chatExport.stop": "Stop",
    "chatExport.stopping": "Stopping after the current step…",
    "chatExport.stage.connecting": "Preparing the WhatsApp session…",
    "chatExport.stage.injecting": "Preparing WhatsApp…",
    "chatExport.stage.waiting": "Waiting for WhatsApp to be ready…",
    "chatExport.stage.paused": "WhatsApp disconnected - waiting for it to reconnect…",
    "chatExport.stage.fetching": "Reading chats from WhatsApp…",
    "chatExport.stage.done": "Finished",
    "chatExport.stage.stopped": "Stopped",
    "chatExport.stage.connected": "Connected",
    "chatExport.extracted": "Collected {count} chats.",
    "chatExport.export": "Export Excel",
    "chatExport.exportEmpty": "Collect chats before exporting.",
    "chatExport.exported": "Exported {count} chats to {path}",
    "chatExport.clear": "Clear",
    "chatExport.clearTitle": "Clear the chat list?",
    "chatExport.clearBody": "This only clears the table in this tool. Nothing is deleted from WhatsApp.",
    "chatExport.cleared": "The table is cleared.",
    "chatExport.search": "Search chat or number",
    "chatExport.statChats": "Chats",
    "chatExport.statChatsFoot": "Collected from WhatsApp",
    "chatExport.statLabeled": "With labels",
    "chatExport.statLabeledFoot": "Chats that carry a label",
    "chatExport.statShowing": "Showing",
    "chatExport.statShowingFoot": "After search",
    "chatExport.empty": "No chats collected yet",
    "chatExport.emptyBody": "Connect to WhatsApp, then grab all chats or filter by label.",
    "chatExport.noMatch": "No chats match your search",
    "chatExport.noMatchBody": "Try a different name, number or label.",
    "chatExport.headerNumber": "Number",
    "chatExport.headerName": "Name",
    "chatExport.headerLabels": "Labels",
    "chatExport.prev": "Previous",
    "chatExport.next": "Next",
    "chatExport.page": "Page {page} of {pages}",
    "chatExport.showingRows": "{from}-{to} of {total}",
    "chatExport.allChats": "All chats",
    "chatExport.filteredBy": "Filtered by {label}",
    "chatExport.notConnectedAction": "Open WhatsApp and connect first.",
    "chatExport.busyAction": "Wait for the current extraction to finish.",
    "chatExport.connectionLost": "Lost the connection to WhatsApp. Reconnect and try again.",
    "chatExport.selectAll": "Select all",
    "chatExport.selectNone": "Select none",
    "chatExport.selected": "{count} selected",
    "chatExport.exportHint": "Only checked rows are exported. Leave everything unchecked to export all rows.",
    "chatExport.toggleRow": "Include this row in the export"
  });

  YAJES.i18n.add("ar", {
    "chatExport.title": "تصدير قائمة المحادثات",
    "chatExport.subtitle": "اجمع محادثاتك، وصفِّها بالتصنيف، ثم صدّر القائمة إلى Excel.",
    "chatExport.back": "كل الأدوات",
    "chatExport.open": "فتح واتساب",
    "chatExport.connect": "اتصال",
    "chatExport.connected": "واتساب متصل",
    "chatExport.notConnected": "واتساب غير متصل",
    "chatExport.connectTitle": "اربط واتساب",
    "chatExport.connectBody": "افتح متصفح واتساب المشترك، وامسح رمز QR إن طُلب، ثم اضغط اتصال.",
    "chatExport.openHint": "يفتح واتساب في المتصفح المشترك. عُد إلى هنا عندما يصبح متصلًا.",
    "chatExport.connectedToast": "تم الاتصال بواتساب.",
    "chatExport.grabTitle": "جمع المحادثات",
    "chatExport.grabBody": "اجمع كل محادثات الحساب، أو اختر تصنيفًا لجمع المحادثات التي تحمله فقط.",
    "chatExport.grabAll": "جمع كل المحادثات",
    "chatExport.grabByLabel": "جمع حسب التصنيف",
    "chatExport.label": "التصنيف",
    "chatExport.chooseLabel": "اختر تصنيفًا",
    "chatExport.refreshLabels": "تحديث التصنيفات",
    "chatExport.labelsEmpty": "لا توجد تصنيفات في هذا الحساب.",
    "chatExport.labelsLoading": "جارٍ تحميل التصنيفات…",
    "chatExport.labelsLoaded": "تم تحديث التصنيفات.",
    "chatExport.chooseLabelFirst": "اختر تصنيفًا أولًا.",
    "chatExport.progressTitle": "جارٍ قراءة المحادثات من واتساب…",
    "chatExport.progressBody": "انقضت {seconds} ثانية. أبقِ واتساب مفتوحًا حتى الانتهاء.",
    "chatExport.stop": "إيقاف",
    "chatExport.stopping": "سيتم الإيقاف بعد الخطوة الحالية…",
    "chatExport.stage.connecting": "جارٍ تهيئة جلسة واتساب…",
    "chatExport.stage.injecting": "جارٍ تجهيز واتساب…",
    "chatExport.stage.waiting": "في انتظار جاهزية واتساب…",
    "chatExport.stage.paused": "انقطع اتصال واتساب، في انتظار إعادة الاتصال…",
    "chatExport.stage.fetching": "جارٍ قراءة المحادثات من واتساب…",
    "chatExport.stage.done": "انتهى",
    "chatExport.stage.stopped": "تم الإيقاف",
    "chatExport.stage.connected": "متصل",
    "chatExport.extracted": "تم جمع {count} من المحادثات.",
    "chatExport.export": "تصدير Excel",
    "chatExport.exportEmpty": "اجمع المحادثات قبل التصدير.",
    "chatExport.exported": "تم تصدير {count} من المحادثات إلى {path}",
    "chatExport.clear": "مسح",
    "chatExport.clearTitle": "مسح قائمة المحادثات؟",
    "chatExport.clearBody": "يمسح هذا الجدول في الأداة فقط. لا يُحذف أي شيء من واتساب.",
    "chatExport.cleared": "تم مسح الجدول.",
    "chatExport.search": "ابحث عن محادثة أو رقم",
    "chatExport.statChats": "المحادثات",
    "chatExport.statChatsFoot": "مجموعة من واتساب",
    "chatExport.statLabeled": "لها تصنيفات",
    "chatExport.statLabeledFoot": "محادثات تحمل تصنيفًا",
    "chatExport.statShowing": "المعروض",
    "chatExport.statShowingFoot": "بعد البحث",
    "chatExport.empty": "لم تُجمع أي محادثة بعد",
    "chatExport.emptyBody": "اتصل بواتساب ثم اجمع كل المحادثات أو صفِّها بالتصنيف.",
    "chatExport.noMatch": "لا توجد محادثات تطابق بحثك",
    "chatExport.noMatchBody": "جرّب اسمًا أو رقمًا أو تصنيفًا آخر.",
    "chatExport.headerNumber": "الرقم",
    "chatExport.headerName": "الاسم",
    "chatExport.headerLabels": "التصنيفات",
    "chatExport.prev": "السابق",
    "chatExport.next": "التالي",
    "chatExport.page": "صفحة {page} من {pages}",
    "chatExport.showingRows": "{from}-{to} من {total}",
    "chatExport.allChats": "كل المحادثات",
    "chatExport.filteredBy": "مصفّاة حسب {label}",
    "chatExport.notConnectedAction": "افتح واتساب واتصل أولًا.",
    "chatExport.busyAction": "انتظر انتهاء الاستخراج الحالي.",
    "chatExport.connectionLost": "انقطع الاتصال بواتساب. أعد الاتصال ثم حاول مرة أخرى.",
    "chatExport.selectAll": "تحديد الكل",
    "chatExport.selectNone": "إلغاء التحديد",
    "chatExport.selected": "المحدد: {count}",
    "chatExport.exportHint": "تُصدَّر الصفوف المحددة فقط. اترك الكل غير محدد لتصدير كل الصفوف.",
    "chatExport.toggleRow": "تضمين هذا الصف في التصدير"
  });

  injectStyle();

  var state = {
    loaded: false,
    loading: false,
    busy: false,
    stage: "",
    connected: false,
    browserOpen: false,
    rows: [],
    labels: [],
    labelsLoaded: false,
    labelsTried: false,
    selectedLabel: "",
    resultLabel: "",
    selected: {},
    query: "",
    page: 0,
    elapsed: 0
  };

  var pollTimer = null;
  var pollFails = 0;

  function injectStyle() {
    if (document.getElementById("chat-export-style")) return;
    var style = document.createElement("style");
    style.id = "chat-export-style";
    style.textContent = [
      ".ce-progress { display:flex; align-items:center; justify-content:space-between; gap:12px; margin-bottom:16px; flex-wrap:wrap; }",
      ".ce-progress .gm-loading { flex:1; min-width:220px; }",
      ".ce-progress-meta { margin:2px 0 0; color:var(--muted); font-size:11.5px; }",
      ".ce-label-row { display:flex; align-items:flex-end; gap:8px; flex-wrap:wrap; margin-top:12px; }",
      ".ce-label-row .field { min-width:220px; }",
      ".ce-label-note { margin:0; color:var(--muted); font-size:11.5px; }",
      ".ce-num { direction:ltr; unicode-bidi:isolate; text-align:start; }",
      ".ce-select { display:flex; align-items:center; gap:8px; flex-wrap:wrap; margin:0 0 12px; }",
      ".ce-check { width:40px; }",
      ".ce-check input { width:16px; height:16px; cursor:pointer; }",
      ".ce-export-hint { margin:0; color:var(--muted); font-size:11.5px; margin-inline-start:auto; }"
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
    var host = document.getElementById("ce-results");
    if (host) host.innerHTML = results();
    else refresh();
  }

  function stageText(stage) {
    var key = STAGES.indexOf(stage) >= 0 ? stage : "connecting";
    return ui.t("chatExport.stage." + key);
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
      ui.bridge.send("chat-export.state", {}, 15000).then(function (data) {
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
        ui.toast(ui.t("chatExport.connectionLost"), "warning");
        refresh();
      });
    }, 1200);
  }

  function stopPoll() {
    if (pollTimer) { clearInterval(pollTimer); pollTimer = null; }
  }

  function updateProgress() {
    var host = document.getElementById("ce-progress");
    if (!host) { refresh(); return; }
    host.innerHTML = progressInner();
  }

  function applySnapshot(data) {
    if (!data) return;
    state.loaded = true;
    state.busy = !!data.busy;
    state.stage = data.stage || "";
    state.connected = !!data.connected;
    state.browserOpen = !!data.browserOpen;
    state.rows = Array.isArray(data.rows) ? data.rows : [];
    state.labels = Array.isArray(data.labels) ? data.labels : state.labels;
    state.resultLabel = data.label || "";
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
    ui.bridge.send("chat-export.state", {}, 15000).then(function (data) {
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
    ui.bridge.send("chat-export.connect", {}, 180000).then(function (data) {
      stopPoll();
      applySnapshot(data);
      ui.toast(ui.t("chatExport.connectedToast"), "success");
    }).catch(function (error) {
      stopPoll();
      state.busy = false;
      ui.toast(error.message || ui.t("toast.error"), "error");
      refresh();
    });
  }

  function loadLabels(manual) {
    if (state.busy) { if (manual) ui.toast(ui.t("chatExport.busyAction"), "info"); return; }
    if (!connectedNow()) { if (manual) ui.toast(ui.t("chatExport.notConnectedAction"), "warning"); return; }
    state.labelsTried = true;
    state.busy = true;
    state.stage = "connecting";
    state.elapsed = 0;
    refresh();
    startPoll();
    ui.bridge.send("chat-export.labels", {}, 600000).then(function (data) {
      stopPoll();
      state.labelsLoaded = true;
      applySnapshot(data);
      if (manual) ui.toast(ui.t("chatExport.labelsLoaded"), "success");
    }).catch(function (error) {
      stopPoll();
      state.busy = false;
      ui.toast(error.message || ui.t("toast.error"), "error");
      refresh();
    });
  }

  function grabChats(label) {
    if (state.busy) { ui.toast(ui.t("chatExport.busyAction"), "info"); return; }
    if (!connectedNow()) { ui.toast(ui.t("chatExport.notConnectedAction"), "warning"); return; }
    if (label && !state.selectedLabel) { ui.toast(ui.t("chatExport.chooseLabelFirst"), "warning"); return; }
    state.busy = true;
    state.stage = "connecting";
    state.rows = [];
    state.selected = {};
    state.page = 0;
    state.elapsed = 0;
    refresh();
    startPoll();
    ui.bridge.send("chat-export.chats", { label: label ? state.selectedLabel : "" }, 1800000).then(function (data) {
      stopPoll();
      applySnapshot(data);
      if (data && data.stage === "stopped") ui.toast(ui.t("chatExport.stage.stopped"), "info");
      else ui.toast(ui.t("chatExport.extracted", { count: ui.num(data && data.count) }), "success");
    }).catch(function (error) {
      stopPoll();
      state.busy = false;
      ui.toast(error.message || ui.t("toast.error"), "error");
      refresh();
    });
  }

  function stop() {
    ui.bridge.send("chat-export.stop", {}, 15000).then(function () {
      ui.toast(ui.t("chatExport.stopping"), "info");
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    });
  }

  function clearRows() {
    if (state.busy) { ui.toast(ui.t("chatExport.busyAction"), "info"); return; }
    if (!state.rows.length) return;
    ui.showModal(ui.t("chatExport.clearTitle"), ui.t("chatExport.clearBody"), [
      { label: ui.t("modal.cancel") },
      { label: ui.t("chatExport.clear"), kind: "primary", onClick: function () {
        ui.bridge.send("chat-export.clear", {}, 30000).then(function (data) {
          applySnapshot(data);
          ui.toast(ui.t("chatExport.cleared"), "success");
        }).catch(function (error) {
          ui.toast(error.message || ui.t("toast.error"), "error");
        });
      } }
    ]);
  }

  function exportRows() {
    if (!state.rows.length) { ui.toast(ui.t("chatExport.exportEmpty"), "warning"); return; }
    ui.bridge.send("chat-export.export", { indexes: selectedIndexes() }, 600000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      ui.toast(ui.t("chatExport.exported", { count: ui.num(data.exported), path: data.path }), "success");
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    });
  }

  function progressInner() {
    return '<div class="gm-loading">' + ui.icon("refresh") +
      '<div><strong>' + ui.esc(ui.t("chatExport.progressTitle")) + '</strong>' +
      '<p>' + ui.esc(stageText(state.stage)) + '</p>' +
      '<p class="ce-progress-meta">' + ui.esc(ui.t("chatExport.progressBody", { seconds: ui.num(state.elapsed) })) + '</p></div></div>' +
      '<button class="button danger small" data-action="chat-export-stop">' + ui.icon("x") + ui.esc(ui.t("chatExport.stop")) + '</button>';
  }

  function progressCard() {
    return '<div class="card pad ce-progress" id="ce-progress">' + progressInner() + '</div>';
  }

  function connectCard(connected, busy) {
    return '<div class="card pad">' +
      '<div class="gm-step-head"><span class="gm-step">1</span><div><h2>' + ui.esc(ui.t("chatExport.connectTitle")) + '</h2><p>' + ui.esc(ui.t("chatExport.connectBody")) + '</p></div></div>' +
      '<div class="gm-status ' + (connected ? "ok" : "warn") + '">' + ui.icon(connected ? "check" : "wifi") + '<span>' + ui.esc(connected ? ui.t("chatExport.connected") : ui.t("chatExport.notConnected")) + '</span></div>' +
      '<div class="gm-actions"><button class="button secondary" data-action="chat-export-connect" ' + (busy ? "disabled" : "") + '>' + ui.icon("plug") + ui.esc(ui.t("chatExport.connect")) + '</button></div>' +
      '<p class="paste-hint">' + ui.esc(ui.t("chatExport.openHint")) + '</p>' +
      '</div>';
  }

  function grabCard(connected, busy) {
    var disabled = (!connected || busy) ? "disabled" : "";
    var options = '<option value="">' + ui.esc(ui.t("chatExport.chooseLabel")) + '</option>' +
      state.labels.map(function (label) {
        return '<option value="' + ui.esc(label.name) + '"' + (label.name === state.selectedLabel ? " selected" : "") + '>' + ui.esc(label.name) + (label.count ? " (" + ui.num(label.count) + ")" : "") + '</option>';
      }).join("");
    var note = "";
    if (state.labelsTried && state.labelsLoaded && !state.labels.length) {
      note = '<p class="ce-label-note">' + ui.esc(ui.t("chatExport.labelsEmpty")) + '</p>';
    }
    return '<div class="card pad">' +
      '<div class="gm-step-head"><span class="gm-step">2</span><div><h2>' + ui.esc(ui.t("chatExport.grabTitle")) + '</h2><p>' + ui.esc(ui.t("chatExport.grabBody")) + '</p></div></div>' +
      '<div class="gm-actions">' +
      '<button class="button primary" data-action="chat-export-chats" data-label="0" ' + disabled + '>' + ui.icon("message") + ui.esc(ui.t("chatExport.grabAll")) + '</button>' +
      '<button class="button secondary" data-action="chat-export-chats" data-label="1" ' + ((!connected || busy || !state.selectedLabel) ? "disabled" : "") + '>' + ui.icon("target") + ui.esc(ui.t("chatExport.grabByLabel")) + '</button>' +
      '</div>' +
      '<div class="ce-label-row">' +
      '<label class="field"><span>' + ui.esc(ui.t("chatExport.label")) + '</span><select id="ce-label" data-pk-combo ' + (busy ? "disabled" : "") + '>' + options + '</select></label>' +
      '<button class="button ghost" data-action="chat-export-labels" ' + ((!connected || busy) ? "disabled" : "") + '>' + ui.icon("refresh") + ui.esc(ui.t("chatExport.refreshLabels")) + '</button>' +
      '</div>' + note +
      '</div>';
  }

  function page() {
    var connected = connectedNow();
    var busy = state.busy;
    return '<div class="page">' +
      ui.header("chatExport.title", "chatExport.subtitle",
        '<button class="button ghost" data-route="tools">' + ui.icon("arrow") + ui.esc(ui.t("chatExport.back")) + '</button>' +
        '<button class="button secondary" data-action="chat-export-open">' + ui.icon("qr") + ui.esc(ui.t("chatExport.open")) + '</button>') +
      '<div class="gm-steps">' + connectCard(connected, busy) + grabCard(connected, busy) + '</div>' +
      (busy ? progressCard() : "") +
      '<div class="toolbar">' +
      '<div class="toolbar-left"><label class="search-field">' + ui.icon("search") + '<input id="ce-search" type="search" value="' + ui.esc(state.query) + '" placeholder="' + ui.esc(ui.t("chatExport.search")) + '" autocomplete="off"></label></div>' +
      '<div class="toolbar-right">' +
      '<button class="button secondary" data-action="chat-export-export" ' + (state.rows.length && !busy ? "" : "disabled") + '>' + ui.icon("download") + ui.esc(ui.t("chatExport.export")) + '</button>' +
      '<button class="button danger" data-action="chat-export-clear" ' + (state.rows.length && !busy ? "" : "disabled") + '>' + ui.icon("trash") + ui.esc(ui.t("chatExport.clear")) + '</button>' +
      '</div></div>' +
      '<div id="ce-results">' + results() + '</div>' +
      '</div>';
  }

  function filteredRows() {
    var query = state.query.trim().toLowerCase();
    return state.rows.map(function (row, index) {
      return { row: row, index: index };
    }).filter(function (item) {
      if (!query) return true;
      var row = item.row;
      return [row.number, row.rawNumber, row.name, row.labels].some(function (value) {
        return String(value == null ? "" : value).toLowerCase().indexOf(query) >= 0;
      });
    });
  }

  function results() {
    if (!state.rows.length) {
      return '<div class="card">' + ui.emptyState("message", ui.t("chatExport.empty"), ui.t("chatExport.emptyBody"), "") + '</div>';
    }
    var filtered = filteredRows();
    if (!filtered.length) {
      return '<div class="card">' + ui.emptyState("search", ui.t("chatExport.noMatch"), ui.t("chatExport.noMatchBody"), (YAJES.pickers ? YAJES.pickers.clearSearchButton("ce-search") : "")) + '</div>';
    }
    var pages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    var pageIndex = Math.min(Math.max(0, state.page), pages - 1);
    state.page = pageIndex;
    var start = pageIndex * PAGE_SIZE;
    var slice = filtered.slice(start, start + PAGE_SIZE);
    var labeled = state.rows.filter(function (row) { return !!(row.labels && String(row.labels).trim()); }).length;
    var body = slice.map(function (item) {
      var row = item.row;
      return '<tr>' + rowCheckbox(item.index) + '<td class="muted">' + ui.num(item.index + 1) + '</td>' +
        '<td class="mono ce-num" dir="ltr">' + ui.esc(row.number || "") + '</td>' +
        '<td>' + ui.esc(row.name || "—") + '</td>' +
        '<td>' + ui.esc(row.labels || "—") + '</td></tr>';
    }).join("");
    var labelLine = state.resultLabel
      ? '<p class="paste-hint">' + ui.esc(ui.t("chatExport.filteredBy", { label: state.resultLabel })) + '</p>'
      : "";
    return '<div class="stat-grid" style="grid-template-columns:repeat(3,minmax(0,1fr))">' +
      stat("message", ui.t("chatExport.statChats"), ui.num(state.rows.length), ui.t("chatExport.statChatsFoot")) +
      stat("star", ui.t("chatExport.statLabeled"), ui.num(labeled), ui.t("chatExport.statLabeledFoot")) +
      stat("search", ui.t("chatExport.statShowing"), ui.num(filtered.length), ui.t("chatExport.statShowingFoot")) +
      '</div>' + labelLine + selectionBar(filtered) +
      '<div class="table-wrap"><table><thead><tr><th class="ce-check"></th><th style="width:56px">#</th><th>' + ui.esc(ui.t("chatExport.headerNumber")) + '</th><th>' + ui.esc(ui.t("chatExport.headerName")) + '</th><th>' + ui.esc(ui.t("chatExport.headerLabels")) + '</th></tr></thead><tbody>' + body + '</tbody></table>' +
      '<div class="table-footer"><span>' + ui.esc(ui.t("chatExport.showingRows", { from: ui.num(start + 1), to: ui.num(start + slice.length), total: ui.num(filtered.length) })) + '</span>' +
      '<div class="pager">' +
      '<button class="button ghost small" data-action="chat-export-page" data-page="' + (pageIndex - 1) + '" ' + (pageIndex <= 0 ? "disabled" : "") + '>' + ui.esc(ui.t("chatExport.prev")) + '</button>' +
      '<span class="text-xs subtle">' + ui.esc(ui.t("chatExport.page", { page: ui.num(pageIndex + 1), pages: ui.num(pages) })) + '</span>' +
      '<button class="button ghost small" data-action="chat-export-page" data-page="' + (pageIndex + 1) + '" ' + (pageIndex >= pages - 1 ? "disabled" : "") + '>' + ui.esc(ui.t("chatExport.next")) + '</button>' +
      '</div></div></div>';
  }

  function rowCheckbox(index) {
    return '<td class="ce-check"><input type="checkbox" data-action="chat-export-toggle" data-index="' + index + '"' + (state.selected[index] ? " checked" : "") + ' aria-label="' + ui.esc(ui.t("chatExport.toggleRow")) + '"></td>';
  }

  function selectionBar(filtered) {
    var allSelected = filtered.length > 0 && filtered.every(function (item) { return !!state.selected[item.index]; });
    return '<div class="ce-select">' +
      '<button class="button ghost small" data-action="chat-export-select-all" ' + (allSelected ? "disabled" : "") + '>' + ui.icon("check") + ui.esc(ui.t("chatExport.selectAll")) + '</button>' +
      '<button class="button ghost small" data-action="chat-export-select-none" ' + (selectedCount() ? "" : "disabled") + '>' + ui.icon("x") + ui.esc(ui.t("chatExport.selectNone")) + '</button>' +
      '<span class="text-xs subtle">' + ui.esc(ui.t("chatExport.selected", { count: ui.num(selectedCount()) })) + '</span>' +
      '<p class="ce-export-hint">' + ui.esc(ui.t("chatExport.exportHint")) + '</p>' +
      '</div>';
  }

  function stat(iconName, label, value, foot) {
    return '<div class="stat"><div class="stat-top"><span>' + ui.esc(label) + '</span><span class="stat-icon">' + ui.icon(iconName) + '</span></div><div class="stat-value">' + ui.esc(value) + '</div><div class="stat-foot">' + ui.esc(foot) + '</div></div>';
  }

  function bind() {
    var search = document.getElementById("ce-search");
    if (search) {
      // 1.0.28: the list redraws once typing pauses.
      search.addEventListener("input", ui.debounce(function () {
        state.query = search.value;
        state.page = 0;
        refreshResults();
      }, 150));
    }
    var select = document.getElementById("ce-label");
    if (select) {
      select.addEventListener("change", function () {
        state.selectedLabel = select.value;
        var byLabel = document.querySelector("[data-action='chat-export-chats'][data-label='1']");
        if (byLabel) byLabel.disabled = !select.value || state.busy || !connectedNow();
      });
    }
    if (!state.loaded && !state.loading) loadState();
    if (state.busy) startPoll();
    if (connectedNow() && !state.labelsTried && !state.busy) loadLabels(false);
  }

  YAJES.registerToolPage(ROUTE, {
    titleKey: "chatExport.title",
    render: page,
    bind: bind,
    actions: {
      "chat-export-open": function () {
        ui.bridge.send("open-whatsapp", {}).catch(function (error) {
          ui.toast(error.message || ui.t("toast.error"), "error");
        });
      },
      "chat-export-connect": function () {
        connect();
      },
      "chat-export-labels": function () {
        loadLabels(true);
      },
      "chat-export-chats": function (element) {
        grabChats(element.getAttribute("data-label") === "1");
      },
      "chat-export-stop": function () {
        stop();
      },
      "chat-export-clear": function () {
        clearRows();
      },
      "chat-export-export": function () {
        exportRows();
      },
      "chat-export-page": function (element) {
        state.page = Math.max(0, Number(element.getAttribute("data-page")) || 0);
        refreshResults();
      },
      "chat-export-toggle": function (element) {
        var index = Number(element.getAttribute("data-index"));
        if (!(index >= 0 && index < state.rows.length)) return;
        if (state.selected[index]) delete state.selected[index];
        else state.selected[index] = true;
        refreshResults();
      },
      "chat-export-select-all": function () {
        filteredRows().forEach(function (item) { state.selected[item.index] = true; });
        refreshResults();
      },
      "chat-export-select-none": function () {
        state.selected = {};
        refreshResults();
      }
    }
  });
})();
