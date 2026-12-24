(function () {
  "use strict";

  const I18N = window.YAJES.i18n;
  const { t, esc, icon, header, emptyState, toast, num, bridge, render } = window.YAJES.ui;

  I18N.add("en", {
    "pollResults.title": "Poll Results",
    "pollResults.subtitle": "Read the answers from polls in your WhatsApp chats and save the full report.",
    "pollResults.back": "All tools",
    "pollResults.open": "Open WhatsApp",
    "pollResults.connected": "WhatsApp connected",
    "pollResults.notConnected": "WhatsApp not connected",
    "pollResults.connectBody": "Open the shared WhatsApp browser and keep it signed in.",
    "pollResults.scan": "Scan polls",
    "pollResults.rescan": "Scan again",
    "pollResults.scanning": "Reading polls…",
    "pollResults.scanningBody": "Keep WhatsApp open until the scan finishes.",
    "pollResults.stop": "Stop",
    "pollResults.stopped": "Scan stopped.",
    "pollResults.done": "Scan finished.",
    "pollResults.groups": "Poll groups",
    "pollResults.groupsHint": "Every poll found in your chats, including groups, appears as one entry.",
    "pollResults.groupsCount": "{count} polls",
    "pollResults.groupOptions": "{count} options",
    "pollResults.groupVoters": "{count} votes",
    "pollResults.groupUnreacted": "{count} no vote",
    "pollResults.noPolls": "No polls found",
    "pollResults.noPollsBody": "No WhatsApp poll was found in your chats yet.",
    "pollResults.noPollsScannedBody": "The scan finished but no poll was found. Open a chat that has a poll, then scan again.",
    "pollResults.statPolls": "Polls",
    "pollResults.statVotes": "Votes",
    "pollResults.statUnreacted": "No vote",
    "pollResults.detailTitle": "Results for {name}",
    "pollResults.detailEmpty": "Choose a poll to see its options and voters.",
    "pollResults.detailEmptyTitle": "Poll details",
    "pollResults.detailBody": "Options with the numbers that voted for each one, and the numbers that did not vote.",
    "pollResults.option": "Option",
    "pollResults.voters": "Voted numbers",
    "pollResults.unreacted": "Non-reacted numbers",
    "pollResults.noVoters": "No votes",
    "pollResults.noOptions": "No options",
    "pollResults.noneUnreacted": "Everyone voted.",
    "pollResults.save": "Save report",
    "pollResults.saved": "Report saved: {path}",
    "pollResults.saveCancelled": "Save cancelled.",
    "pollResults.nothingToSave": "Scan polls before saving.",
    "pollResults.connectedToast": "WhatsApp is ready.",
    "pollResults.openedToast": "WhatsApp browser opened."
  });

  I18N.add("ar", {
    "pollResults.title": "نتائج التصويت",
    "pollResults.subtitle": "اقرأ إجابات التصويتات من محادثات واتساب واحفظ التقرير كاملًا.",
    "pollResults.back": "كل الأدوات",
    "pollResults.open": "فتح واتساب",
    "pollResults.connected": "واتساب متصل",
    "pollResults.notConnected": "واتساب غير متصل",
    "pollResults.connectBody": "افتح متصفح واتساب المشترك وابقَ مسجلًا للدخول.",
    "pollResults.scan": "فحص التصويتات",
    "pollResults.rescan": "إعادة الفحص",
    "pollResults.scanning": "جارٍ قراءة التصويتات…",
    "pollResults.scanningBody": "أبقِ واتساب مفتوحًا حتى ينتهي الفحص.",
    "pollResults.stop": "إيقاف",
    "pollResults.stopped": "تم إيقاف الفحص.",
    "pollResults.done": "انتهى الفحص.",
    "pollResults.groups": "مجموعات التصويتات",
    "pollResults.groupsHint": "كل تصويت يجده التطبيق في محادثاتك، بما فيها المجموعات، يظهر كعنصر مستقل.",
    "pollResults.groupsCount": "{count} تصويت",
    "pollResults.groupOptions": "{count} خيار",
    "pollResults.groupVoters": "{count} صوت",
    "pollResults.groupUnreacted": "{count} لم يصوّت",
    "pollResults.noPolls": "لا توجد تصويتات",
    "pollResults.noPollsBody": "لم يتم العثور على تصويت واتساب في محادثاتك بعد.",
    "pollResults.noPollsScannedBody": "انتهى الفحص دون العثور على أي تصويت. افتح محادثة تحتوي على تصويت ثم أعد الفحص.",
    "pollResults.statPolls": "التصويتات",
    "pollResults.statVotes": "الأصوات",
    "pollResults.statUnreacted": "بدون تصويت",
    "pollResults.detailTitle": "نتائج {name}",
    "pollResults.detailEmpty": "اختر تصويتًا لعرض خياراته والمصوّتين.",
    "pollResults.detailEmptyTitle": "تفاصيل التصويت",
    "pollResults.detailBody": "الخيارات مع أرقام من صوّت لكل خيار، وأرقام من لم يصوّت.",
    "pollResults.option": "الخيار",
    "pollResults.voters": "أرقام المصوّتين",
    "pollResults.unreacted": "أرقام من لم يصوّت",
    "pollResults.noVoters": "لا أصوات",
    "pollResults.noOptions": "لا توجد خيارات",
    "pollResults.noneUnreacted": "صوّت الجميع.",
    "pollResults.save": "حفظ التقرير",
    "pollResults.saved": "تم حفظ التقرير: {path}",
    "pollResults.saveCancelled": "تم إلغاء الحفظ.",
    "pollResults.nothingToSave": "افحص التصويتات قبل الحفظ.",
    "pollResults.connectedToast": "واتساب جاهز.",
    "pollResults.openedToast": "تم فتح متصفح واتساب."
  });

  (function injectStyle() {
    if (document.getElementById("poll-results-style")) return;
    const style = document.createElement("style");
    style.id = "poll-results-style";
    style.textContent = `
      .poll-connect { display: flex; align-items: center; gap: 12px; }
      .poll-connect-icon { width: 38px; height: 38px; border-radius: 10px; display: grid; place-items: center; background: var(--brand-soft); color: var(--brand-ink); flex: 0 0 38px; }
      .poll-connect-copy { flex: 1; min-width: 0; }
      .poll-connect-copy strong { display: block; font-size: 13px; }
      .poll-connect-copy p { margin: 2px 0 0; color: var(--muted); font-size: 12px; }
      .poll-progress-head { display: flex; align-items: flex-start; justify-content: space-between; gap: 10px; }
      .poll-progress { height: 8px; border-radius: 99px; background: var(--surface-soft); overflow: hidden; margin-top: 10px; }
      .poll-progress > span { display: block; height: 100%; background: var(--brand); border-radius: 99px; transition: width .35s ease; }
      .poll-list { display: flex; flex-direction: column; gap: 6px; }
      .poll-item { display: flex; align-items: center; gap: 10px; width: 100%; padding: 10px 12px; border: 1px solid var(--line); border-radius: 10px; background: var(--surface); color: inherit; text-align: start; cursor: pointer; font: inherit; }
      .poll-item:hover { background: var(--surface-soft); }
      .poll-item.active { border-color: var(--brand); box-shadow: inset 0 0 0 1px var(--brand); }
      .poll-item-name { flex: 1; min-width: 0; font-weight: 600; font-size: 12.5px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
      .poll-item-meta { display: flex; gap: 5px; flex-wrap: wrap; justify-content: flex-end; }
      .poll-item-arrow { color: var(--subtle); display: flex; }
      .poll-item-arrow .icon { width: 14px; height: 14px; }
      .poll-chips { display: flex; flex-wrap: wrap; gap: 5px; }
      .poll-unreacted .poll-chips { max-height: 190px; overflow: auto; }
      .poll-unreacted h3 { margin: 0; font-size: 12px; font-weight: 650; }
      .poll-option-name { font-weight: 600; width: 40%; }
      [dir="rtl"] .poll-item-arrow .icon { transform: scaleX(-1); }
      .poll-detail-table th, .poll-detail-table td { text-align: start; }
      [dir="rtl"] .poll-detail-table th, [dir="rtl"] .poll-detail-table td { text-align: right; }
      [dir="ltr"] .poll-detail-table th, [dir="ltr"] .poll-detail-table td { text-align: left; }
      .poll-detail-table .mono, .poll-chips .mono { direction: ltr; unicode-bidi: isolate; }
    `;
    document.head.appendChild(style);
  })();

  const pollState = {
    connected: false,
    browserOpen: false,
    running: false,
    phase: "idle",
    progress: 0,
    message: "",
    scanned: false,
    polls: [],
    votes: 0,
    selectedId: "",
    reportReady: false,
    detail: null,
    busy: false
  };
  let pollTimer = null;
  let stateLoaded = false;

  function isRtl() {
    return (document.documentElement.getAttribute("dir") || "ltr") === "rtl";
  }

  function applySnapshot(data) {
    if (!data || typeof data !== "object") return;
    if (typeof data.connected === "boolean") pollState.connected = data.connected;
    if (typeof data.browserOpen === "boolean") pollState.browserOpen = data.browserOpen;
    if (typeof data.running === "boolean") pollState.running = data.running;
    if (data.phase) pollState.phase = data.phase;
    if (typeof data.progress === "number") pollState.progress = data.progress;
    if (typeof data.message === "string") pollState.message = data.message;
    if (typeof data.scanned === "boolean") pollState.scanned = data.scanned;
    if (Array.isArray(data.polls)) pollState.polls = data.polls;
    if (typeof data.votes === "number") pollState.votes = data.votes;
    if (typeof data.selectedId === "string") pollState.selectedId = data.selectedId;
    if (typeof data.reportReady === "boolean") pollState.reportReady = data.reportReady;
  }

  function sendWithRetry(type, payload, timeout) {
    return bridge.send(type, payload, timeout).catch(function () {
      return new Promise(function (resolve) { setTimeout(resolve, 700); }).then(function () {
        return bridge.send(type, payload, timeout);
      });
    });
  }

  function loadState() {
    return sendWithRetry("poll-results.state", {}).then(function (data) {
      applySnapshot(data);
      stateLoaded = true;
      return data;
    });
  }

  function startTimer() {
    stopTimer();
    const timer = setInterval(function () {
      if (pollTimer !== timer) return;
      if (!document.getElementById("poll-results-page")) {
        stopTimer();
        return;
      }
      bridge.send("poll-results.state", {}).then(function (data) {
        if (pollTimer !== timer) return;
        applySnapshot(data);
        updateProgress();
      }).catch(function () { });
    }, 900);
    pollTimer = timer;
  }

  function stopTimer() {
    if (pollTimer) {
      clearInterval(pollTimer);
      pollTimer = null;
    }
  }

  function updateProgress() {
    const pct = Math.max(0, Math.min(100, Number(pollState.progress) || 0));
    const fill = document.getElementById("poll-progress-fill");
    const label = document.getElementById("poll-progress-percent");
    const message = document.getElementById("poll-progress-message");
    if (fill) fill.style.width = pct + "%";
    if (label) label.textContent = pct + "%";
    if (message) message.textContent = pollState.message || t("pollResults.scanningBody");
  }

  function stat(key, value, iconName) {
    return `<div class="stat">
      <div class="stat-top"><span>${esc(t(key))}</span><span class="stat-icon">${icon(iconName)}</span></div>
      <div class="stat-value">${num(value)}</div>
    </div>`;
  }

  function statsGrid() {
    const polls = pollState.polls || [];
    const unreacted = polls.reduce(function (sum, poll) { return sum + (Number(poll.unreacted) || 0); }, 0);
    return `<div class="stat-grid" style="grid-template-columns:repeat(3,minmax(0,1fr))">
      ${stat("pollResults.statPolls", polls.length, "target")}
      ${stat("pollResults.statVotes", pollState.votes, "check")}
      ${stat("pollResults.statUnreacted", unreacted, "clock")}
    </div>`;
  }

  function connectCard() {
    const connected = pollState.connected;
    return `<div class="card pad mb-16">
      <div class="poll-connect">
        <div class="poll-connect-icon">${icon(connected ? "check" : "wifi")}</div>
        <div class="poll-connect-copy">
          <strong>${esc(t(connected ? "pollResults.connected" : "pollResults.notConnected"))}</strong>
          <p>${esc(t("pollResults.connectBody"))}</p>
        </div>
        <button class="button ${connected ? "secondary" : "primary"}" data-action="poll-results-connect" ${pollState.busy ? "disabled" : ""}>${icon("plug")}${esc(t("pollResults.open"))}</button>
      </div>
    </div>`;
  }

  function progressCard() {
    const pct = Math.max(0, Math.min(100, Number(pollState.progress) || 0));
    return `<div class="card pad mb-16" id="poll-progress-card">
      <div class="poll-progress-head">
        <div>
          <strong id="poll-progress-title">${esc(t("pollResults.scanning"))}</strong>
          <p class="muted text-xs" style="margin:2px 0 0" id="poll-progress-message">${esc(pollState.message || t("pollResults.scanningBody"))}</p>
        </div>
        <span class="text-xs subtle" id="poll-progress-percent">${pct}%</span>
      </div>
      <div class="poll-progress"><span id="poll-progress-fill" style="width:${pct}%"></span></div>
      <button class="button danger small mt-12" data-action="poll-results-stop">${icon("x")}${esc(t("pollResults.stop"))}</button>
    </div>`;
  }

  function statusNotice() {
    if (!pollState.message || pollState.running) return "";
    const done = pollState.phase === "done";
    const failed = pollState.phase === "error";
    const kind = failed ? "warning" : (done ? "success" : "");
    return `<div class="notice ${kind} mb-16">${icon(failed ? "alert" : (done ? "check" : "info"))}<span>${esc(pollState.message)}</span></div>`;
  }

  function pollItem(poll) {
    const active = pollState.selectedId === poll.id;
    return `<button type="button" class="poll-item${active ? " active" : ""}" data-action="poll-results-select" data-poll-id="${esc(poll.id)}">
      <span class="poll-item-name">${esc(poll.name)}</span>
      <span class="poll-item-meta">
        <span class="badge proxy">${esc(t("pollResults.groupOptions", { count: num(poll.options) }))}</span>
        <span class="badge proxy">${esc(t("pollResults.groupVoters", { count: num(poll.voters) }))}</span>
        <span class="badge proxy">${esc(t("pollResults.groupUnreacted", { count: num(poll.unreacted) }))}</span>
      </span>
      <span class="poll-item-arrow">${icon("chevron")}</span>
    </button>`;
  }

  function pollsCard() {
    const polls = pollState.polls || [];
    const scanned = !!pollState.scanned;
    const emptyBody = scanned ? t("pollResults.noPollsScannedBody") : t("pollResults.noPollsBody");
    return `<div class="card mb-16">
      <div class="card-header">
        <div><h2>${esc(t("pollResults.groups"))}</h2><p>${esc(t("pollResults.groupsHint"))}</p></div>
        <span class="text-xs subtle">${esc(t("pollResults.groupsCount", { count: num(polls.length) }))}</span>
      </div>
      <div class="card-body">
        ${polls.length
          ? `<div class="poll-list">${polls.map(pollItem).join("")}</div>`
          : emptyState("target", t("pollResults.noPolls"), emptyBody, `<button class="button primary" data-action="poll-results-scan" ${(pollState.running || pollState.busy) ? "disabled" : ""}>${icon("refresh")}${esc(t(scanned ? "pollResults.rescan" : "pollResults.scan"))}</button>`)}
      </div>
    </div>`;
  }

  function detailTable() {
    const detail = pollState.detail;
    if (!detail) {
      return `<div class="empty-inline">${esc(t("pollResults.detailEmpty"))}</div>`;
    }
    const options = Array.isArray(detail.options) ? detail.options : [];
    const unreacted = Array.isArray(detail.unreacted) ? detail.unreacted : [];
    const rows = options.map(function (option) {
      const voters = Array.isArray(option.voters) ? option.voters : [];
      const voted = voters.length
        ? `<div class="poll-chips">${voters.map(function (voter) { return `<span class="badge proxy mono" dir="ltr">${esc(voter)}</span>`; }).join("")}</div>`
        : `<span class="muted text-xs">${esc(t("pollResults.noVoters"))}</span>`;
      return `<tr><td class="poll-option-name">${esc(option.name)}</td><td>${voted}</td></tr>`;
    }).join("");
    return `<div class="table-wrap" dir="${isRtl() ? "rtl" : "ltr"}">
        <table class="poll-detail-table">
          <thead><tr><th>${esc(t("pollResults.option"))}</th><th>${esc(t("pollResults.voters"))}</th></tr></thead>
          <tbody>${rows || `<tr><td colspan="2" class="empty-inline">${esc(t("pollResults.noOptions"))}</td></tr>`}</tbody>
        </table>
      </div>
      <div class="poll-unreacted mt-16">
        <div class="section-heading" style="margin-bottom:8px">
          <h3>${esc(t("pollResults.unreacted"))}</h3>
          <span class="text-xs subtle">${num(unreacted.length)}</span>
        </div>
        ${unreacted.length
          ? `<div class="poll-chips">${unreacted.map(function (item) { return `<span class="badge proxy mono" dir="ltr">${esc(item)}</span>`; }).join("")}</div>`
          : `<span class="muted text-xs">${esc(t("pollResults.noneUnreacted"))}</span>`}
      </div>`;
  }

  function detailCard() {
    if (!(pollState.polls || []).length) return "";
    const detail = pollState.detail;
    return `<div class="card">
      <div class="card-header">
        <div>
          <h2>${esc(detail ? t("pollResults.detailTitle", { name: detail.name }) : t("pollResults.detailEmptyTitle"))}</h2>
          <p>${esc(t("pollResults.detailBody"))}</p>
        </div>
        <button class="button primary" data-action="poll-results-save" ${pollState.reportReady && !pollState.busy ? "" : "disabled"}>${icon("download")}${esc(t("pollResults.save"))}</button>
      </div>
      <div class="card-body">${detailTable()}</div>
    </div>`;
  }

  function renderPage() {
    return `<div class="page" id="poll-results-page">
      ${header("pollResults.title", "pollResults.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("pollResults.back"))}</button>
        <button class="button primary" data-action="poll-results-scan" ${pollState.running ? "disabled" : ""}>${icon("refresh")}${esc(t(pollState.polls.length ? "pollResults.rescan" : "pollResults.scan"))}</button>`)}
      ${connectCard()}
      ${pollState.running ? progressCard() : statusNotice()}
      ${(pollState.polls || []).length ? statsGrid() : ""}
      ${pollsCard()}
      ${detailCard()}
    </div>`;
  }

  function connect() {
    if (pollState.busy) return;
    pollState.busy = true;
    render();
    bridge.send("poll-results.connect", {}, 120000).then(function (data) {
      if (data && data.opened) toast(data.message || t("pollResults.openedToast"), "info");
      else toast(t("pollResults.connectedToast"), "success");
      return loadState();
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      pollState.busy = false;
      render();
    });
  }

  function scan() {
    if (pollState.busy || pollState.running) return;
    pollState.busy = true;
    pollState.running = true;
    pollState.phase = "scanning";
    pollState.progress = 5;
    pollState.message = t("pollResults.scanning");
    pollState.detail = null;
    pollState.selectedId = "";
    render();
    startTimer();
    bridge.send("poll-results.groups", {}, 240000).then(function (data) {
      applySnapshot(data);
      if (pollState.phase === "stopped") toast(t("pollResults.stopped"), "info");
      else if (pollState.phase === "error") toast(pollState.message || t("toast.error"), "error");
      else toast(pollState.message || t("pollResults.done"), "success");
    }).catch(function (error) {
      pollState.phase = "error";
      pollState.message = window.YAJES.ui.plainError(error && error.message);
      toast(pollState.message, "error");
    }).finally(function () {
      pollState.busy = false;
      pollState.running = false;
      stopTimer();
      render();
    });
  }

  function stop() {
    if (!pollState.running) return;
    bridge.send("poll-results.stop", {}, 60000).then(function (data) {
      applySnapshot(data || {});
      render();
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function selectPoll(id) {
    if (!id || pollState.busy) return;
    sendWithRetry("poll-results.fetch", { id }, 60000).then(function (data) {
      pollState.detail = data;
      pollState.selectedId = id;
      render();
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function saveReport() {
    if (!pollState.reportReady) {
      toast(t("pollResults.nothingToSave"), "warning");
      return;
    }
    if (pollState.busy) return;
    pollState.busy = true;
    render();
    bridge.send("poll-results.save", {}, 600000).then(function (data) {
      if (data && data.cancelled) {
        toast(t("pollResults.saveCancelled"), "info");
        return;
      }
      toast(t("pollResults.saved", { path: (data && data.path) || "" }), "success");
    }).catch(function (error) {
      toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      pollState.busy = false;
      render();
    });
  }

  window.YAJES.registerToolPage("poll-results", {
    titleKey: "pollResults.title",
    render: renderPage,
    bind: function () {
      if (pollState.running) {
        startTimer();
      } else if (!stateLoaded) {
        loadState().catch(function () { });
      }
    },
    actions: {
      "poll-results-connect": connect,
      "poll-results-scan": scan,
      "poll-results-stop": stop,
      "poll-results-select": function (element) {
        selectPoll(element.getAttribute("data-poll-id"));
      },
      "poll-results-save": saveReport
    }
  });
})();
