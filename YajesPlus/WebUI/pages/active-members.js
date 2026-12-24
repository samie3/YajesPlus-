(function () {
  "use strict";

  const ui = window.YAJES.ui;

  window.YAJES.i18n.add("en", {
    "activeMembers.title": "Active Group Members",
    "activeMembers.subtitle": "See who is actually posting in a WhatsApp group and save the member list to Excel.",
    "activeMembers.back": "All tools",
    "activeMembers.connect": "Connect WhatsApp",
    "activeMembers.reconnect": "Check connection",
    "activeMembers.connected": "WhatsApp connected",
    "activeMembers.notConnected": "WhatsApp not connected",
    "activeMembers.connectionTitle": "1. Connect WhatsApp",
    "activeMembers.connectionBody": "Uses the WhatsApp window inside the app. If it is not open yet, connecting opens it so you can scan the QR code.",
    "activeMembers.groupsTitle": "2. Choose a group",
    "activeMembers.groupsBody": "Load your groups, pick one, then start reading its messages.",
    "activeMembers.loadGroups": "Load groups",
    "activeMembers.searchGroups": "Search groups",
    "activeMembers.noGroups": "No groups loaded",
    "activeMembers.noGroupsBody": "Load your WhatsApp groups to choose one.",
    "activeMembers.noMatch": "No group matches your search.",
    "activeMembers.groupCount": "{count} groups",
    "activeMembers.extract": "Extract active members",
    "activeMembers.extracting": "Extracting active members…",
    "activeMembers.extractingBody": "Reading messages in the selected group. This can take a while for large groups.",
    "activeMembers.loadingGroups": "Loading groups…",
    "activeMembers.stop": "Stop",
    "activeMembers.stopping": "Stopping…",
    "activeMembers.stopped": "Stopped",
    "activeMembers.done": "Finished",
    "activeMembers.idle": "Ready",
    "activeMembers.error": "Something went wrong",
    "activeMembers.resultsTitle": "Results",
    "activeMembers.resultsBody": "{members} active members from {entries} entries.",
    "activeMembers.members": "Members",
    "activeMembers.entries": "Entries",
    "activeMembers.membersFoot": "Unique contacts that posted",
    "activeMembers.entriesFoot": "Raw entries read from the group",
    "activeMembers.contact": "Contact",
    "activeMembers.totalMessages": "Total messages",
    "activeMembers.noResults": "No results yet",
    "activeMembers.noResultsBody": "Choose a group and extract its active members.",
    "activeMembers.showing": "Showing the first {count} members.",
    "activeMembers.export": "Export to Excel",
    "activeMembers.clear": "Clear",
    "activeMembers.clearTitle": "Clear results?",
    "activeMembers.clearBody": "The extracted members will be removed. You can extract them again later.",
    "activeMembers.exportEmpty": "There is nothing to export yet.",
    "activeMembers.exported": "Saved {count} members to {path}",
    "activeMembers.extractedToast": "Extracted {count} active members",
    "activeMembers.groupsLoaded": "Loaded {count} groups",
    "activeMembers.selectFirst": "Choose a group first.",
    "activeMembers.connectedToast": "WhatsApp is ready",
    "activeMembers.connectingHint": "Waiting for WhatsApp to be ready…",
    "activeMembers.browserOpened": "WhatsApp browser opened. Scan the QR code, then come back.",
    "activeMembers.stopRequested": "Stop requested",
    "activeMembers.stoppedToast": "Extraction stopped",
    "activeMembers.elapsed": "Elapsed {time}",
    "activeMembers.selectedGroup": "Selected: {name}",
    "activeMembers.selectGroup": "Select",
    "activeMembers.selected": "Selected",
    "activeMembers.exportHint": "One row per contact with the number of messages.",
    "activeMembers.clearBlocked": "Stop the running extraction before clearing.",
    "activeMembers.cleared": "Results cleared",
    "activeMembers.pausedTitle": "WhatsApp disconnected",
    "activeMembers.pausedBody": "The extraction is paused. Reconnect WhatsApp and it continues automatically.",
    "activeMembers.progressGroup": "Group: {name}",
    "activeMembers.sortMessages": "Sort by messages",
    "activeMembers.groupRunning": "Reading…",
    "activeMembers.groupPaused": "Paused",
    "activeMembers.groupFailed": "Failed",
    "activeMembers.groupStopped": "Stopped",
    "activeMembers.groupDone": "{count} active"
  });

  window.YAJES.i18n.add("ar", {
    "activeMembers.title": "أعضاء المجموعة النشطون",
    "activeMembers.subtitle": "اعرف من يرسل الرسائل فعليًا في مجموعة واتساب واحفظ قائمة الأعضاء في ملف Excel.",
    "activeMembers.back": "كل الأدوات",
    "activeMembers.connect": "ربط واتساب",
    "activeMembers.reconnect": "تحقق من الاتصال",
    "activeMembers.connected": "واتساب متصل",
    "activeMembers.notConnected": "واتساب غير متصل",
    "activeMembers.connectionTitle": "1. اربط واتساب",
    "activeMembers.connectionBody": "يستخدم نافذة واتساب داخل التطبيق. إن لم تكن مفتوحة، ستُفتح عند الربط لتتمكن من مسح رمز QR.",
    "activeMembers.groupsTitle": "2. اختر مجموعة",
    "activeMembers.groupsBody": "حمّل مجموعاتك، اختر واحدة، ثم ابدأ قراءة رسائلها.",
    "activeMembers.loadGroups": "تحميل المجموعات",
    "activeMembers.searchGroups": "بحث في المجموعات",
    "activeMembers.noGroups": "لا توجد مجموعات محمّلة",
    "activeMembers.noGroupsBody": "حمّل مجموعات واتساب لاختيار واحدة.",
    "activeMembers.noMatch": "لا توجد مجموعة تطابق بحثك.",
    "activeMembers.groupCount": "{count} مجموعة",
    "activeMembers.extract": "استخراج الأعضاء النشطين",
    "activeMembers.extracting": "جارٍ استخراج الأعضاء النشطين…",
    "activeMembers.extractingBody": "جارٍ قراءة الرسائل في المجموعة المحددة. قد يستغرق ذلك وقتًا في المجموعات الكبيرة.",
    "activeMembers.loadingGroups": "جارٍ تحميل المجموعات…",
    "activeMembers.stop": "إيقاف",
    "activeMembers.stopping": "جارٍ الإيقاف…",
    "activeMembers.stopped": "متوقف",
    "activeMembers.done": "انتهى",
    "activeMembers.idle": "جاهز",
    "activeMembers.error": "حدث خطأ",
    "activeMembers.resultsTitle": "النتائج",
    "activeMembers.resultsBody": "عدد الأعضاء النشطين: {members} من أصل {entries} سجلًا.",
    "activeMembers.members": "الأعضاء",
    "activeMembers.entries": "السجلات",
    "activeMembers.membersFoot": "جهات اتصال فريدة أرسلت رسائل",
    "activeMembers.entriesFoot": "السجلات الخام المقروءة من المجموعة",
    "activeMembers.contact": "جهة الاتصال",
    "activeMembers.totalMessages": "إجمالي الرسائل",
    "activeMembers.noResults": "لا توجد نتائج بعد",
    "activeMembers.noResultsBody": "اختر مجموعة واستخرج أعضاءها النشطين.",
    "activeMembers.showing": "يُعرض أول {count} عضوًا.",
    "activeMembers.export": "تصدير إلى Excel",
    "activeMembers.clear": "مسح",
    "activeMembers.clearTitle": "مسح النتائج؟",
    "activeMembers.clearBody": "سيتم حذف الأعضاء المستخرجين. يمكنك استخراجهم مرة أخرى لاحقًا.",
    "activeMembers.exportEmpty": "لا يوجد شيء للتصدير بعد.",
    "activeMembers.exported": "تم حفظ {count} عضوًا في {path}",
    "activeMembers.extractedToast": "تم استخراج {count} عضوًا نشطًا",
    "activeMembers.groupsLoaded": "تم تحميل {count} مجموعة",
    "activeMembers.selectFirst": "اختر مجموعة أولًا.",
    "activeMembers.connectedToast": "واتساب جاهز",
    "activeMembers.connectingHint": "جارٍ انتظار جاهزية واتساب…",
    "activeMembers.browserOpened": "تم فتح متصفح واتساب. امسح رمز QR ثم عد.",
    "activeMembers.stopRequested": "تم طلب الإيقاف",
    "activeMembers.stoppedToast": "تم إيقاف الاستخراج",
    "activeMembers.elapsed": "الوقت المنقضي {time}",
    "activeMembers.selectedGroup": "المحددة: {name}",
    "activeMembers.selectGroup": "اختيار",
    "activeMembers.selected": "محددة",
    "activeMembers.exportHint": "صف واحد لكل جهة اتصال مع عدد الرسائل.",
    "activeMembers.clearBlocked": "أوقف الاستخراج الجاري قبل المسح.",
    "activeMembers.cleared": "تم مسح النتائج",
    "activeMembers.pausedTitle": "انقطع اتصال واتساب",
    "activeMembers.pausedBody": "تم إيقاف الاستخراج مؤقتًا. أعد ربط واتساب وسيكمل تلقائيًا.",
    "activeMembers.progressGroup": "المجموعة: {name}",
    "activeMembers.sortMessages": "ترتيب حسب عدد الرسائل",
    "activeMembers.groupRunning": "جارٍ القراءة…",
    "activeMembers.groupPaused": "متوقف مؤقتًا",
    "activeMembers.groupFailed": "فشل",
    "activeMembers.groupStopped": "متوقف",
    "activeMembers.groupDone": "{count} نشط"
  });

  const am = {
    loaded: false,
    busy: false,
    paused: false,
    stage: "",
    progress: 0,
    status: "idle",
    message: "",
    connected: false,
    groups: [],
    groupProgress: [],
    selected: "",
    query: "",
    members: [],
    totalMembers: 0,
    totalEntries: 0,
    truncated: false,
    exportedPath: "",
    elapsed: 0,
    sortDir: "desc"
  };

  let pollTimer = null;
  let connecting = false;

  function onPage() {
    return ((location.hash || "").replace(/^#/, "") || "home") === "active-members";
  }

  function applySnapshot(data) {
    if (!data || typeof data !== "object") return;
    if (typeof data.status === "string") am.status = data.status;
    if (typeof data.message === "string") am.message = data.message;
    if (typeof data.stage === "string") am.stage = data.stage;
    am.busy = !!data.busy;
    am.paused = !!data.paused;
    am.progress = Number(data.progress) || 0;
    am.connected = !!data.connected;
    am.elapsed = Number(data.elapsedSeconds) || 0;
    am.totalMembers = Number(data.totalMembers) || 0;
    am.totalEntries = Number(data.totalEntries) || 0;
    am.truncated = !!data.truncated;
    am.exportedPath = data.exportedPath || "";
    if (Array.isArray(data.groups)) am.groups = data.groups;
    if (Array.isArray(data.groupProgress)) am.groupProgress = data.groupProgress;
    if (Array.isArray(data.members)) am.members = data.members;
    if (data.selected && data.selected.id) am.selected = data.selected.id;
    else if (data.selected === null) am.selected = "";
    if (am.selected && !am.groups.some(function (group) { return group.id === am.selected; })) am.selected = "";
  }

  function selectedGroup() {
    return am.groups.filter(function (group) { return group.id === am.selected; })[0] || null;
  }

  function formatElapsed(seconds) {
    const total = Math.max(0, Number(seconds) || 0);
    const minutes = Math.floor(total / 60);
    const rest = total % 60;
    return minutes + ":" + (rest < 10 ? "0" : "") + rest;
  }

  function progressBlock() {
    if (am.paused || am.status === "paused") {
      return `<div class="am-notice warning">
        ${ui.icon("alert")}
        <div class="am-progress-copy"><strong>${ui.esc(ui.t("activeMembers.pausedTitle"))}</strong><span>${ui.esc(am.message || ui.t("activeMembers.pausedBody"))}</span></div>
        <button class="button secondary" data-action="active-members-connect">${ui.icon("wifi")}${ui.esc(ui.t("activeMembers.reconnect"))}</button>
        ${am.busy ? `<button class="button danger" data-action="active-members-stop">${ui.icon("x")}${ui.esc(ui.t("activeMembers.stop"))}</button>` : ""}
      </div>`;
    }
    if (am.busy) {
      const loading = am.status === "loading-groups";
      const stopping = am.status === "stopping";
      const title = loading ? ui.t("activeMembers.loadingGroups") : (stopping ? ui.t("activeMembers.stopping") : ui.t("activeMembers.extracting"));
      const body = am.message || ui.t("activeMembers.extractingBody");
      const group = selectedGroup();
      const pct = Math.max(0, Math.min(100, Number(am.progress) || 0));
      const indeterminate = !loading && (am.stage === "reading" || am.stage === "retrying" || am.stage === "connecting");
      const meta = loading ? "" : `<div class="am-meta">
        <span>${ui.icon("clock")}${ui.esc(ui.t("activeMembers.elapsed", { time: formatElapsed(am.elapsed) }))}</span>
        ${group ? `<span>${ui.esc(ui.t("activeMembers.progressGroup", { name: group.name || group.id }))}</span>` : ""}
      </div>`;
      const bar = loading ? "" : `<div class="am-bar${indeterminate ? " indeterminate" : ""}"><span style="width:${pct}%"></span></div>`;
      const stop = loading ? "" : `<button class="button danger" data-action="active-members-stop" ${stopping ? "disabled" : ""}>${ui.icon("x")}${ui.esc(ui.t("activeMembers.stop"))}</button>`;
      return `<div class="card pad am-progress" style="margin-bottom:16px">
        ${ui.icon("refresh")}
        <div class="am-progress-copy"><strong>${ui.esc(title)}</strong><p>${ui.esc(body)}</p>${bar}${meta}</div>
        ${stop}
      </div>`;
    }
    if (am.status === "error") {
      return `<div class="am-notice">${ui.icon("alert")}<span>${ui.esc(am.message || ui.t("activeMembers.error"))}</span></div>`;
    }
    if (am.status === "stopped") {
      return `<div class="am-notice">${ui.icon("info")}<span>${ui.esc(am.message || ui.t("activeMembers.stopped"))}</span></div>`;
    }
    return "";
  }

  function filteredGroups() {
    const query = am.query.trim().toLowerCase();
    return am.groups.filter(function (group) {
      if (!query) return true;
      return String(group.name || "").toLowerCase().indexOf(query) >= 0 || String(group.id || "").toLowerCase().indexOf(query) >= 0;
    });
  }

  function groupProgressFor(id) {
    return (am.groupProgress || []).filter(function (item) { return item && item.id === id; })[0] || null;
  }

  function groupProgressText(progress) {
    if (progress.state === "running") return ui.t("activeMembers.groupRunning");
    if (progress.state === "paused") return ui.t("activeMembers.groupPaused");
    if (progress.state === "failed") return ui.t("activeMembers.groupFailed");
    if (progress.state === "stopped") return ui.t("activeMembers.groupStopped");
    return ui.t("activeMembers.groupDone", { count: ui.num(progress.members) });
  }

  function groupProgressBadge(progress) {
    if (!progress) return "";
    const kind = progress.state === "done" ? "default" : (progress.state === "failed" ? "danger" : "proxy");
    return `<span class="badge ${kind}">${ui.esc(groupProgressText(progress))}</span>`;
  }

  function groupRows() {
    if (!am.groups.length) {
      return `<div class="empty-inline">${ui.esc(ui.t("activeMembers.noGroups"))}</div>`;
    }
    const rows = filteredGroups();
    if (!rows.length) {
      return `<div class="empty-inline">${ui.esc(ui.t("activeMembers.noMatch"))}</div>`;
    }
    return rows.slice(0, 300).map(function (group) {
      const selected = am.selected === group.id;
      return `<button type="button" class="am-group ${selected ? "selected" : ""}" data-action="active-members-select" data-id="${ui.esc(group.id)}">
        <span class="am-group-name">${ui.esc(group.name || group.id)}</span>
        ${groupProgressBadge(groupProgressFor(group.id))}
        <span class="badge ${selected ? "default" : "proxy"}">${ui.esc(ui.t(selected ? "activeMembers.selected" : "activeMembers.selectGroup"))}</span>
      </button>`;
    }).join("");
  }

  function sortedMembers() {
    const list = (am.members || []).slice();
    if (!list.length) return list;
    if (!list.some(function (member) { return member && typeof member.messages !== "undefined"; })) return list;
    list.sort(function (left, right) {
      const a = Number(left.messages) || 0;
      const b = Number(right.messages) || 0;
      return am.sortDir === "asc" ? a - b : b - a;
    });
    return list;
  }

  function resultsBlock() {
    if (!am.members.length) {
      return `<div class="card">${ui.emptyState("contacts", ui.t("activeMembers.noResults"), ui.t("activeMembers.noResultsBody"), "")}</div>`;
    }
    const rows = sortedMembers().map(function (member) {
      return `<tr><td><span class="mono am-num" dir="ltr">${ui.esc(member.number || "—")}</span></td><td>${ui.num(member.messages)}</td></tr>`;
    }).join("");
    const arrow = am.sortDir === "asc" ? "▲" : "▼";
    return `<div class="stat-grid" style="grid-template-columns:repeat(2,minmax(0,1fr))">
      <div class="stat"><div class="stat-top"><span>${ui.esc(ui.t("activeMembers.members"))}</span><span class="stat-icon">${ui.icon("contacts")}</span></div><div class="stat-value">${ui.num(am.totalMembers)}</div><div class="stat-foot">${ui.esc(ui.t("activeMembers.membersFoot"))}</div></div>
      <div class="stat"><div class="stat-top"><span>${ui.esc(ui.t("activeMembers.entries"))}</span><span class="stat-icon">${ui.icon("message")}</span></div><div class="stat-value">${ui.num(am.totalEntries)}</div><div class="stat-foot">${ui.esc(ui.t("activeMembers.entriesFoot"))}</div></div>
    </div>
    <div class="section-head" style="margin-top:0">
      <div><h2>${ui.esc(ui.t("activeMembers.resultsTitle"))}</h2><p>${ui.esc(ui.t("activeMembers.resultsBody", { members: ui.num(am.totalMembers), entries: ui.num(am.totalEntries) }))}</p></div>
      <div class="toolbar-right">
        <button class="button primary" data-action="active-members-export" ${am.busy ? "disabled" : ""}>${ui.icon("download")}${ui.esc(ui.t("activeMembers.export"))}</button>
        <button class="button danger" data-action="active-members-clear" ${am.busy ? "disabled" : ""}>${ui.icon("trash")}${ui.esc(ui.t("activeMembers.clear"))}</button>
      </div>
    </div>
    <div class="table-wrap"><table>
      <thead><tr>
        <th>${ui.esc(ui.t("activeMembers.contact"))}</th>
        <th style="width:28%" aria-sort="${am.sortDir === "asc" ? "ascending" : "descending"}">
          <button type="button" class="am-sort" data-action="active-members-sort" title="${ui.esc(ui.t("activeMembers.sortMessages"))}">
            <span>${ui.esc(ui.t("activeMembers.totalMessages"))}</span><span class="am-sort-arrow" aria-hidden="true">${arrow}</span>
          </button>
        </th>
      </tr></thead>
      <tbody>${rows}</tbody>
    </table></div>
    <p class="paste-hint">${ui.esc(ui.t("activeMembers.exportHint"))}</p>
    ${am.truncated ? `<p class="paste-hint">${ui.esc(ui.t("activeMembers.showing", { count: ui.num(am.members.length) }))}</p>` : ""}
    ${am.exportedPath ? `<p class="paste-hint">${ui.esc(ui.t("activeMembers.exported", { count: ui.num(am.totalMembers), path: am.exportedPath }))}</p>` : ""}`;
  }

  function render() {
    const connected = (ui.whatsappConnected ? ui.whatsappConnected(am.connected) : am.connected);
    const group = selectedGroup();
    return `<div class="page">
      ${ui.header("activeMembers.title", "activeMembers.subtitle", `
        <button class="button ghost" data-route="tools">${ui.icon("arrow")}${ui.esc(ui.t("activeMembers.back"))}</button>
        <button class="button secondary" data-action="active-members-connect" ${(am.busy && !am.paused) ? "disabled" : ""}>${ui.icon(connected ? "check" : "wifi")}${ui.esc(ui.t(connected ? "activeMembers.reconnect" : "activeMembers.connect"))}</button>`)}
      <div class="am-steps">
        <div class="card pad">
          <div class="am-step-head"><span class="am-step">1</span><div><h2>${ui.esc(ui.t("activeMembers.connectionTitle"))}</h2><p>${ui.esc(ui.t("activeMembers.connectionBody"))}</p></div></div>
          <div class="toolbar" style="margin:0">
            <div class="toolbar-left"><span class="badge ${connected ? "default" : "proxy"}">${ui.icon(connected ? "check" : "plug")}${ui.esc(ui.t(connected ? "activeMembers.connected" : "activeMembers.notConnected"))}</span></div>
            <div class="toolbar-right"><button class="button secondary" data-action="active-members-connect" ${(am.busy && !am.paused) ? "disabled" : ""}>${ui.icon("wifi")}${ui.esc(ui.t(connected ? "activeMembers.reconnect" : "activeMembers.connect"))}</button></div>
          </div>
        </div>
        <div class="card pad">
          <div class="am-step-head"><span class="am-step">2</span><div><h2>${ui.esc(ui.t("activeMembers.groupsTitle"))}</h2><p>${ui.esc(ui.t("activeMembers.groupsBody"))}</p></div></div>
          <div class="toolbar" style="margin:0 0 10px">
            <div class="toolbar-left">
              <button class="button secondary" data-action="active-members-groups" ${am.busy ? "disabled" : ""}>${ui.icon("refresh")}${ui.esc(ui.t("activeMembers.loadGroups"))}</button>
              ${am.groups.length ? `<label class="search-field">${ui.icon("search")}<input id="am-search" type="search" value="${ui.esc(am.query)}" placeholder="${ui.esc(ui.t("activeMembers.searchGroups"))}" autocomplete="off"></label>` : ""}
            </div>
            <div class="toolbar-right">
              <span class="text-xs subtle">${ui.esc(ui.t("activeMembers.groupCount", { count: ui.num(am.groups.length) }))}</span>
              <button class="button primary" data-action="active-members-extract" ${(!am.selected || am.busy) ? "disabled" : ""}>${ui.icon("download")}${ui.esc(ui.t("activeMembers.extract"))}</button>
            </div>
          </div>
          <div class="am-group-list" id="am-group-list">${groupRows()}</div>
          ${group ? `<p class="paste-hint">${ui.esc(ui.t("activeMembers.selectedGroup", { name: group.name || group.id }))}</p>` : ""}
        </div>
      </div>
      <div id="am-progress">${progressBlock()}</div>
      <div id="am-results">${resultsBlock()}</div>
    </div>`;
  }

  function bind() {
    const search = document.getElementById("am-search");
    if (search) {
      // 1.0.28: the list redraws once typing pauses.
      search.addEventListener("input", ui.debounce(function () {
        am.query = search.value;
        const host = document.getElementById("am-group-list");
        if (host) host.innerHTML = groupRows();
      }, 120));
    }
    if (am.busy && am.status !== "loading-groups") startPolling();
    if (!am.loaded) {
      am.loaded = true;
      ui.bridge.send("active-members.state", { light: false }, 20000).then(function (data) {
        applySnapshot(data);
        if (onPage()) ui.render();
      }).catch(function () {
        am.loaded = false;
      });
    }
  }

  function startPolling() {
    if (pollTimer) return;
    const timer = setInterval(function () {
      ui.bridge.send("active-members.state", { light: true }, 8000).then(function (data) {
        if (pollTimer !== timer) return;
        applySnapshot(data);
        refreshProgress();
        refreshResults();
        if (!am.busy) stopPolling();
      }).catch(function () { });
    }, 1200);
    pollTimer = timer;
  }

  function stopPolling() {
    if (!pollTimer) return;
    clearInterval(pollTimer);
    pollTimer = null;
  }

  function refreshProgress() {
    const host = document.getElementById("am-progress");
    if (host) host.innerHTML = progressBlock();
  }

  function refreshResults() {
    const host = document.getElementById("am-results");
    if (host) host.innerHTML = resultsBlock();
  }

  function connect() {
    if (connecting || (am.busy && !am.paused)) return;
    connecting = true;
    let switched = false;
    ui.toast(ui.t("activeMembers.connectingHint"), "info");
    ui.bridge.send("active-members.connect", {}, 150000).then(function (data) {
      if (data && data.opened) {
        switched = true;
        ui.toast(ui.t("activeMembers.browserOpened"), "info");
        return;
      }
      applySnapshot(data);
      ui.toast(ui.t("activeMembers.connectedToast"), "success");
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    }).finally(function () {
      connecting = false;
      if (!switched && onPage()) ui.render();
    });
  }

  function loadGroups() {
    if (am.busy) return;
    am.busy = true;
    am.status = "loading-groups";
    am.message = ui.t("activeMembers.loadingGroups");
    am.query = "";
    if (onPage()) ui.render();
    ui.bridge.send("active-members.groups", {}, 240000).then(function (data) {
      applySnapshot(data);
      ui.toast(ui.t("activeMembers.groupsLoaded", { count: ui.num(am.groups.length) }), am.groups.length ? "success" : "info");
    }).catch(function (error) {
      am.status = "error";
      am.message = error.message || "";
      ui.toast(error.message || ui.t("toast.error"), "error");
    }).finally(function () {
      am.busy = false;
      if (onPage()) ui.render();
    });
  }

  function selectGroup(id) {
    if (am.busy || !id) return;
    am.selected = id;
    if (onPage()) ui.render();
  }

  function extract() {
    if (!am.selected) {
      ui.toast(ui.t("activeMembers.selectFirst"), "warning");
      return;
    }
    if (am.busy) return;
    am.busy = true;
    am.paused = false;
    am.stage = "connecting";
    am.progress = 5;
    am.status = "extracting";
    am.message = ui.t("activeMembers.extractingBody");
    am.members = [];
    am.totalMembers = 0;
    am.totalEntries = 0;
    am.truncated = false;
    am.exportedPath = "";
    am.elapsed = 0;
    if (onPage()) ui.render();
    startPolling();
    ui.bridge.send("active-members.extract", { id: am.selected }, 3660000).then(function (data) {
      applySnapshot(data);
      if (am.status === "done") {
        ui.toast(ui.t("activeMembers.extractedToast", { count: ui.num(am.totalMembers) }), am.totalMembers ? "success" : "info");
      } else if (am.status === "stopped") {
        ui.toast(ui.t("activeMembers.stoppedToast"), "info");
      }
    }).catch(function (error) {
      am.status = "error";
      am.message = error.message || "";
      ui.toast(error.message || ui.t("toast.error"), "error");
    }).finally(function () {
      am.busy = false;
      stopPolling();
      if (onPage()) ui.render();
    });
  }

  function stop() {
    if (!am.busy) return;
    ui.bridge.send("active-members.stop", {}, 15000).then(function (data) {
      applySnapshot(data);
      ui.toast(ui.t("activeMembers.stopRequested"), "info");
      refreshProgress();
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    });
  }

  function clearResults() {
    if (am.busy) {
      ui.toast(ui.t("activeMembers.clearBlocked"), "warning");
      return;
    }
    ui.showModal(ui.t("activeMembers.clearTitle"), ui.t("activeMembers.clearBody"), [
      { label: ui.t("common.cancel") },
      {
        label: ui.t("common.clear"), kind: "danger", onClick: function () {
          ui.bridge.send("active-members.clear", {}, 15000).then(function (data) {
            applySnapshot(data);
            am.members = [];
            am.totalMembers = 0;
            am.totalEntries = 0;
            am.truncated = false;
            am.exportedPath = "";
            ui.toast(ui.t("activeMembers.cleared"), "success");
            if (onPage()) ui.render();
          }).catch(function (error) {
            ui.toast(error.message || ui.t("toast.error"), "error");
          });
        }
      }
    ]);
  }

  function exportExcel() {
    if (!am.members.length) {
      ui.toast(ui.t("activeMembers.exportEmpty"), "warning");
      return;
    }
    ui.bridge.send("active-members.export", {}, 120000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      am.exportedPath = data.path;
      ui.toast(ui.t("activeMembers.exported", { count: ui.num(data.exported), path: data.path }), "success");
      ui.logActivity("groupMembersSaved", { value: data.path });
      refreshResults();
    }).catch(function (error) {
      ui.toast(error.message || ui.t("toast.error"), "error");
    });
  }

  function injectStyle() {
    if (document.getElementById("am-style")) return;
    const style = document.createElement("style");
    style.id = "am-style";
    style.textContent = `
      .am-steps { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; margin-bottom: 16px; }
      @media (max-width: 900px) { .am-steps { grid-template-columns: 1fr; } }
      .am-step-head { display: flex; gap: 12px; align-items: flex-start; margin-bottom: 12px; }
      .am-step-head h2 { margin: 0 0 3px; font-size: 15px; }
      .am-step-head p { margin: 0; color: var(--muted); font-size: 12.5px; }
      .am-step { width: 26px; height: 26px; border-radius: 50%; display: inline-flex; align-items: center; justify-content: center; background: var(--brand-soft); color: var(--brand-ink); font-weight: 650; flex: none; }
      .am-group-list { display: flex; flex-direction: column; gap: 6px; max-height: 320px; overflow: auto; }
      .am-group { display: flex; align-items: center; gap: 10px; width: 100%; text-align: start; padding: 9px 11px; border: 1px solid var(--line); border-radius: 10px; background: var(--surface); color: inherit; cursor: pointer; font: inherit; }
      .am-group:hover { border-color: var(--brand); }
      .am-group.selected { border-color: var(--brand); background: var(--brand-soft); }
      .am-group-name { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-weight: 550; }
      .am-group-id { font-family: "Cascadia Mono", Consolas, Cairo, monospace; font-size: 11px; color: var(--muted); max-width: 45%; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; direction: ltr; unicode-bidi: isolate; }
      .am-progress { display: flex; gap: 12px; align-items: center; }
      .am-progress > .icon { animation: am-spin 1.2s linear infinite; flex: none; }
      @keyframes am-spin { to { transform: rotate(360deg); } }
      .am-progress-copy { flex: 1; min-width: 0; }
      .am-progress-copy p { margin: 2px 0 0; color: var(--muted); font-size: 12.5px; }
      .am-meta { display: flex; gap: 10px; flex-wrap: wrap; color: var(--muted); font-size: 12px; margin-top: 6px; }
      .am-meta .icon { width: 13px; height: 13px; vertical-align: -2px; margin-inline-end: 3px; }
      .am-notice { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; padding: 10px 12px; border-radius: 10px; background: var(--surface-soft); margin-bottom: 16px; font-size: 13px; }
      .am-notice.warning { background: var(--warning-soft); border: 1px solid #fedf89; color: #7a2e0e; }
      .am-notice .am-progress-copy span { display: block; font-size: 12.5px; }
      .am-bar { height: 8px; border-radius: 99px; background: var(--surface-soft); overflow: hidden; margin-top: 10px; }
      .am-bar > span { display: block; height: 100%; background: var(--brand); border-radius: 99px; transition: width .4s ease; position: relative; overflow: hidden; }
      .am-bar.indeterminate > span::after { content: ""; position: absolute; inset: 0; background: linear-gradient(90deg, transparent, rgba(255,255,255,.6), transparent); animation: am-shimmer 1.4s linear infinite; }
      @keyframes am-shimmer { from { transform: translateX(-100%); } to { transform: translateX(100%); } }
      .am-sort { display: inline-flex; align-items: center; gap: 6px; border: 0; background: none; color: inherit; font: inherit; font-weight: 600; cursor: pointer; padding: 0; }
      .am-sort:hover { color: var(--brand-ink); }
      .am-sort-arrow { font-size: 10px; color: var(--muted); }
      .am-num { direction: ltr; unicode-bidi: isolate; }
      @media (prefers-reduced-motion: reduce) { .am-progress > .icon { animation: none; } .am-bar > span { transition: none; } .am-bar.indeterminate > span::after { animation: none; } }
    `;
    document.head.appendChild(style);
  }

  window.YAJES.registerToolPage("active-members", {
    titleKey: "activeMembers.title",
    render: render,
    bind: bind,
    actions: {
      "active-members-connect": function () { connect(); },
      "active-members-groups": function () { loadGroups(); },
      "active-members-select": function (element) { selectGroup(element.getAttribute("data-id") || ""); },
      "active-members-extract": function () { extract(); },
      "active-members-stop": function () { stop(); },
      "active-members-sort": function () {
        am.sortDir = am.sortDir === "asc" ? "desc" : "asc";
        refreshResults();
      },
      "active-members-clear": function () { clearResults(); },
      "active-members-export": function () { exportExcel(); }
    }
  });

  injectStyle();
})();
