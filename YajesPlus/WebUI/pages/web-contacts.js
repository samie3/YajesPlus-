/* Website Contact Finder: crawl websites and collect phone numbers and emails. */
(function () {
  "use strict";

  const YAJES = window.YAJES;
  const ui = YAJES.ui;
  const t = ui.t;
  const esc = ui.esc;
  const icon = ui.icon;
  const num = ui.num;
  const bridge = ui.bridge;

  YAJES.i18n.add("en", {
    "webContacts.title": "Website Contact Finder",
    "webContacts.subtitle": "Crawl websites and collect phone numbers and email addresses from every page.",
    "webContacts.back": "All tools",
    "webContacts.urlsTitle": "Website URLs",
    "webContacts.urlsHint": "One address per line. http:// and https:// are added automatically.",
    "webContacts.urlsPlaceholder": "https://example.com\nhttps://another-site.com",
    "webContacts.urlsCount": "{count} queued",
    "webContacts.add": "Add URLs",
    "webContacts.paste": "Paste list",
    "webContacts.pasteTitle": "Paste website URLs",
    "webContacts.pasteBody": "Paste a list of website addresses, one per line.",
    "webContacts.pasteAction": "Add pasted URLs",
    "webContacts.pasteEmpty": "Paste at least one website address.",
    "webContacts.urlList": "Queued websites",
    "webContacts.urlsEmpty": "No websites queued yet.",
    "webContacts.addEmpty": "Type at least one website address.",
    "webContacts.added": "Added {count} website(s).",
    "webContacts.duplicates": "{count} already in the list.",
    "webContacts.invalid": "{count} address(es) ignored.",
    "webContacts.depth": "Crawling depth",
    "webContacts.depthHint": "Maximum pages per website. 0 means unlimited.",
    "webContacts.start": "Start scan",
    "webContacts.stop": "Stop",
    "webContacts.clear": "Clear all",
    "webContacts.clearTitle": "Clear the scan?",
    "webContacts.clearBody": "This removes the website list and both result tables.",
    "webContacts.status": "Status",
    "webContacts.statusIdle": "Ready",
    "webContacts.statusRunning": "Scanning…",
    "webContacts.statusStopping": "Stopping…",
    "webContacts.statusStopped": "Stopped",
    "webContacts.statusCompleted": "Completed",
    "webContacts.statusFailed": "Failed",
    "webContacts.site": "Website {index} of {total}",
    "webContacts.page": "Page {index} of {total}",
    "webContacts.current": "Current page",
    "webContacts.numbers": "Phone numbers",
    "webContacts.numbersFoot": "Unique numbers found",
    "webContacts.emails": "Email addresses",
    "webContacts.emailsFoot": "Unique emails found",
    "webContacts.foundCount": "Found {count}",
    "webContacts.export": "Export",
    "webContacts.numbersEmpty": "No phone numbers yet.",
    "webContacts.numbersEmptyBody": "Add a website and start the scan to collect numbers.",
    "webContacts.emailsEmpty": "No email addresses yet.",
    "webContacts.emailsEmptyBody": "Add a website and start the scan to collect emails.",
    "webContacts.link": "Page",
    "webContacts.number": "Number",
    "webContacts.email": "Email",
    "webContacts.exported": "Saved {count} row(s) to {path}",
    "webContacts.showing": "Showing the first {count} rows.",
    "webContacts.runningToast": "Scan started.",
    "webContacts.stoppedToast": "Scan stopped.",
    "webContacts.cleared": "Scan data cleared.",
    "webContacts.startEmpty": "Add at least one website first.",
    "webContacts.exportEmpty": "There is nothing to export yet."
  });

  YAJES.i18n.add("ar", {
    "webContacts.title": "مستخرج بيانات المواقع",
    "webContacts.subtitle": "افحص المواقع واجمع أرقام الهاتف وعناوين البريد الإلكتروني من كل صفحة.",
    "webContacts.back": "كل الأدوات",
    "webContacts.urlsTitle": "روابط المواقع",
    "webContacts.urlsHint": "عنوان واحد في كل سطر. تُضاف http:// و https:// تلقائيًا.",
    "webContacts.urlsPlaceholder": "https://example.com\nhttps://another-site.com",
    "webContacts.urlsCount": "{count} في القائمة",
    "webContacts.add": "إضافة الروابط",
    "webContacts.paste": "لصق قائمة",
    "webContacts.pasteTitle": "لصق روابط المواقع",
    "webContacts.pasteBody": "الصق قائمة عناوين المواقع، عنوان واحد في كل سطر.",
    "webContacts.pasteAction": "إضافة الروابط الملصقة",
    "webContacts.pasteEmpty": "الصق عنوان موقع واحدًا على الأقل.",
    "webContacts.urlList": "المواقع في القائمة",
    "webContacts.urlsEmpty": "لا توجد مواقع في القائمة بعد.",
    "webContacts.addEmpty": "اكتب عنوان موقع واحدًا على الأقل.",
    "webContacts.added": "تمت إضافة {count} موقع.",
    "webContacts.duplicates": "{count} موجودة مسبقًا في القائمة.",
    "webContacts.invalid": "تم تجاهل {count} عنوانًا.",
    "webContacts.depth": "عمق الفحص",
    "webContacts.depthHint": "أقصى عدد صفحات لكل موقع. 0 تعني بلا حد.",
    "webContacts.start": "بدء الفحص",
    "webContacts.stop": "إيقاف",
    "webContacts.clear": "مسح الكل",
    "webContacts.clearTitle": "مسح نتائج الفحص؟",
    "webContacts.clearBody": "سيُحذف قائمة المواقع وجدولا النتائج.",
    "webContacts.status": "الحالة",
    "webContacts.statusIdle": "جاهز",
    "webContacts.statusRunning": "جارٍ الفحص…",
    "webContacts.statusStopping": "جارٍ الإيقاف…",
    "webContacts.statusStopped": "متوقف",
    "webContacts.statusCompleted": "اكتمل",
    "webContacts.statusFailed": "فشل",
    "webContacts.site": "الموقع {index} من {total}",
    "webContacts.page": "الصفحة {index} من {total}",
    "webContacts.current": "الصفحة الحالية",
    "webContacts.numbers": "أرقام الهاتف",
    "webContacts.numbersFoot": "أرقام فريدة تم العثور عليها",
    "webContacts.emails": "عناوين البريد",
    "webContacts.emailsFoot": "عناوين بريد فريدة تم العثور عليها",
    "webContacts.foundCount": "تم العثور على {count}",
    "webContacts.export": "تصدير",
    "webContacts.numbersEmpty": "لا توجد أرقام هاتف بعد.",
    "webContacts.numbersEmptyBody": "أضف موقعًا وابدأ الفحص لجمع الأرقام.",
    "webContacts.emailsEmpty": "لا توجد عناوين بريد بعد.",
    "webContacts.emailsEmptyBody": "أضف موقعًا وابدأ الفحص لجمع العناوين.",
    "webContacts.link": "الصفحة",
    "webContacts.number": "الرقم",
    "webContacts.email": "البريد",
    "webContacts.exported": "تم حفظ {count} صفًا في {path}",
    "webContacts.showing": "تُعرض أول {count} صفًا.",
    "webContacts.runningToast": "بدأ الفحص.",
    "webContacts.stoppedToast": "تم إيقاف الفحص.",
    "webContacts.cleared": "تم مسح بيانات الفحص.",
    "webContacts.startEmpty": "أضف موقعًا واحدًا على الأقل أولًا.",
    "webContacts.exportEmpty": "لا يوجد ما يمكن تصديره بعد."
  });

  const STYLE_ID = "web-contacts-style";
  if (!document.getElementById(STYLE_ID)) {
    const style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = `
      .wc-two { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 16px; }
      @media (max-width: 980px) { .wc-two { grid-template-columns: minmax(0, 1fr); } }
      .wc-chips { display: flex; flex-wrap: wrap; gap: 6px; }
      .wc-chip { display: inline-flex; align-items: center; max-width: 100%; padding: 4px 10px; border: 1px solid var(--line); border-radius: 999px; background: var(--surface-soft); font-size: 11.5px; color: var(--ink-soft); }
      .wc-chip span { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
      .wc-progress { height: 8px; border-radius: 999px; background: var(--surface-strong); overflow: hidden; }
      .wc-progress > i { display: block; height: 100%; border-radius: 999px; background: var(--brand); transition: width 240ms var(--ease); }
      .wc-status-line { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; margin-bottom: 8px; }
      .wc-current { margin-top: 10px; font-size: 11.5px; color: var(--muted); word-break: break-all; }
      .wc-scroll { max-height: 380px; overflow: auto; }
      .wc-link { max-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
      .wc-area { min-height: 110px; resize: vertical; }
      .wc-depth { width: 110px; }
    `;
    document.head.appendChild(style);
  }

  const state = {
    urls: [],
    depth: 30,
    running: false,
    status: "idle",
    lastError: "",
    progress: { siteIndex: 0, siteTotal: 0, pageIndex: 0, pageTotal: 0, url: "" },
    counts: { numbers: 0, emails: 0 },
    numbers: [],
    emails: []
  };
  let loaded = false;
  let loading = false;
  let pollTimer = null;
  let draft = "";
  let draftDepth = "";
  const TABLE_LIMIT = 400;

  function splitLines(text) {
    return String(text || "").split(/\r?\n/).map(function (line) { return line.trim(); }).filter(Boolean);
  }

  function applyState(next) {
    if (!next || typeof next !== "object") return;
    const source = next.state && typeof next.state === "object" ? next.state : next;
    if (Array.isArray(source.urls)) state.urls = source.urls;
    if (typeof source.depth === "number") state.depth = source.depth;
    if (typeof source.running === "boolean") state.running = source.running;
    if (typeof source.status === "string") state.status = source.status;
    if (typeof source.lastError === "string") state.lastError = source.lastError;
    if (source.progress && typeof source.progress === "object") {
      state.progress = Object.assign({}, state.progress, source.progress);
    }
    if (source.counts && typeof source.counts === "object") {
      state.counts = {
        numbers: Number(source.counts.numbers) || 0,
        emails: Number(source.counts.emails) || 0
      };
    }
    if (Array.isArray(source.numbers)) state.numbers = source.numbers;
    if (Array.isArray(source.emails)) state.emails = source.emails;
  }

  function loadState() {
    if (loading) return;
    loading = true;
    bridge.send("web-contacts.state", {}).then(function (data) {
      applyState(data);
      loaded = true;
    }).catch(function (error) {
      loaded = true;
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    }).finally(function () {
      loading = false;
      syncPolling();
      ui.render();
    });
  }

  function syncPolling() {
    if (state.running && !pollTimer) {
      pollTimer = setInterval(pollProgress, 1200);
    } else if (!state.running && pollTimer) {
      clearInterval(pollTimer);
      pollTimer = null;
    }
  }

  function pollProgress() {
    bridge.send("web-contacts.state", { results: false }).then(function (data) {
      const wasRunning = state.running;
      applyState(data);
      if (wasRunning && !state.running) {
        bridge.send("web-contacts.state", {}).then(function (full) {
          applyState(full);
          ui.render();
        }).catch(function () { });
        syncPolling();
        return;
      }
      if (wasRunning !== state.running) {
        ui.render();
      } else {
        updateStatus();
      }
      syncPolling();
    }).catch(function () { });
  }

  function updateStatus() {
    const host = document.getElementById("wc-status");
    if (host) host.innerHTML = statusBody();
  }

  function statusBody() {
    const progress = state.progress || {};
    const siteTotal = Number(progress.siteTotal) || 0;
    const siteIndex = Number(progress.siteIndex) || 0;
    const pageTotal = Number(progress.pageTotal) || 0;
    const pageIndex = Number(progress.pageIndex) || 0;
    let percent = 0;
    if (siteTotal > 0) {
      const pagePart = pageTotal > 0 ? Math.min(1, pageIndex / pageTotal) : 0;
      percent = Math.min(100, Math.round(((Math.max(1, siteIndex) - 1 + pagePart) / siteTotal) * 100));
      if (!state.running && state.status !== "stopping") percent = 100;
    }
    const statusKey = "webContacts.status" + state.status.charAt(0).toUpperCase() + state.status.slice(1);
    const statusLabel = t(statusKey) === statusKey ? state.status : t(statusKey);
    return `<div class="wc-status-line">
        <span class="badge ${state.running ? "default" : "proxy"}">${esc(statusLabel)}</span>
        <span class="text-xs subtle">${esc(t("webContacts.site", { index: num(siteIndex), total: num(siteTotal) }))}${pageTotal ? " · " + esc(t("webContacts.page", { index: num(pageIndex), total: num(pageTotal) })) : ""}</span>
      </div>
      <div class="wc-progress"><i style="width:${percent}%"></i></div>
      ${progress.url ? `<div class="wc-current mono">${esc(progress.url)}</div>` : ""}
      ${state.lastError ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(state.lastError)}</span></div>` : ""}`;
  }

  function resultCard(kind, rows, total) {
    const isNumbers = kind === "numbers";
    const list = Array.isArray(rows) ? rows : [];
    const shown = list.slice(0, TABLE_LIMIT);
    const body = shown.map(function (row) {
      return `<tr><td class="mono wc-link" title="${esc(row.link)}">${esc(row.link)}</td><td class="mono">${esc(row.value)}</td></tr>`;
    }).join("");
    return `<div class="card">
      <div class="card-header">
        <div><h2>${esc(t(isNumbers ? "webContacts.numbers" : "webContacts.emails"))}</h2><p>${esc(t("webContacts.foundCount", { count: num(total) }))}</p></div>
        <button class="button secondary small" data-action="web-contacts-export-${kind}" ${total ? "" : "disabled"}>${icon("download")}${esc(t("webContacts.export"))}</button>
      </div>
      <div class="card-body">
        ${total ? `<div class="table-wrap wc-scroll"><table>
          <thead><tr><th>${esc(t("webContacts.link"))}</th><th style="width:34%">${esc(t(isNumbers ? "webContacts.number" : "webContacts.email"))}</th></tr></thead>
          <tbody>${body}</tbody>
        </table></div>
        ${total > shown.length ? `<p class="paste-hint">${esc(t("webContacts.showing", { count: num(shown.length) }))}</p>` : ""}`
        : ui.emptyState(isNumbers ? "message" : "compose", t(isNumbers ? "webContacts.numbersEmpty" : "webContacts.emailsEmpty"), t(isNumbers ? "webContacts.numbersEmptyBody" : "webContacts.emailsEmptyBody"), "")}
      </div>
    </div>`;
  }

  function page() {
    const running = state.running;
    const stopping = state.status === "stopping";
    const hasResults = state.counts.numbers > 0 || state.counts.emails > 0;
    return `<div class="page">
      ${ui.header("webContacts.title", "webContacts.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("webContacts.back"))}</button>
        ${running
          ? `<button class="button danger" data-action="web-contacts-stop" ${stopping ? "disabled" : ""}>${icon("pause")}${esc(t("webContacts.stop"))}</button>`
          : `<button class="button primary" data-action="web-contacts-start" ${state.urls.length ? "" : "disabled"}>${icon("play")}${esc(t("webContacts.start"))}</button>`}
        <button class="button secondary" data-action="web-contacts-clear" ${(state.urls.length || hasResults) && !stopping ? "" : "disabled"}>${icon("trash")}${esc(t("webContacts.clear"))}</button>`)}
      <div class="wc-two mb-16">
        <div class="card pad">
          <div class="section-heading" style="margin-top:0"><h2>${esc(t("webContacts.urlsTitle"))}</h2><span class="text-xs subtle">${esc(t("webContacts.urlsCount", { count: num(state.urls.length) }))}</span></div>
          <label class="field"><span>${esc(t("webContacts.urlsHint"))}</span><textarea id="wc-urls" class="paste-area wc-area" placeholder="${esc(t("webContacts.urlsPlaceholder"))}" spellcheck="false" ${running ? "disabled" : ""}></textarea></label>
          <div class="toolbar" style="margin:10px 0 0">
            <div class="toolbar-left">
              <button class="button primary" data-action="web-contacts-add" ${running ? "disabled" : ""}>${icon("plus")}${esc(t("webContacts.add"))}</button>
              <button class="button secondary" data-action="web-contacts-paste" ${running ? "disabled" : ""}>${icon("paste")}${esc(t("webContacts.paste"))}</button>
            </div>
            <div class="toolbar-right">
              <label class="field" style="flex-direction:row;align-items:center;gap:8px"><span>${esc(t("webContacts.depth"))}</span><input id="wc-depth" class="wc-depth" type="number" min="0" max="1000" step="1" value="${esc(draftDepth !== "" ? draftDepth : String(state.depth))}" ${running ? "disabled" : ""}></label>
            </div>
          </div>
          <p class="paste-hint">${esc(t("webContacts.depthHint"))}</p>
          <div class="section-heading"><h2>${esc(t("webContacts.urlList"))}</h2></div>
          ${state.urls.length
            ? `<div class="wc-chips">${state.urls.map(function (url) { return `<span class="wc-chip" title="${esc(url)}"><span>${esc(url)}</span></span>`; }).join("")}</div>`
            : `<div class="empty-inline">${esc(t("webContacts.urlsEmpty"))}</div>`}
        </div>
        <div class="card pad">
          <div class="section-heading" style="margin-top:0"><h2>${esc(t("webContacts.status"))}</h2></div>
          <div id="wc-status">${statusBody()}</div>
          <div class="stat-grid mt-12" style="grid-template-columns:repeat(2,minmax(0,1fr));margin-bottom:0">
            <div class="stat"><div class="stat-top"><span>${esc(t("webContacts.numbers"))}</span><span class="stat-icon">${icon("message")}</span></div><div class="stat-value">${num(state.counts.numbers)}</div><div class="stat-foot">${esc(t("webContacts.numbersFoot"))}</div></div>
            <div class="stat"><div class="stat-top"><span>${esc(t("webContacts.emails"))}</span><span class="stat-icon">${icon("compose")}</span></div><div class="stat-value">${num(state.counts.emails)}</div><div class="stat-foot">${esc(t("webContacts.emailsFoot"))}</div></div>
          </div>
        </div>
      </div>
      <div class="wc-two">
        ${resultCard("numbers", state.numbers, state.counts.numbers)}
        ${resultCard("emails", state.emails, state.counts.emails)}
      </div>
    </div>`;
  }

  function addUrls() {
    const area = document.getElementById("wc-urls");
    const urls = splitLines(area ? area.value : draft);
    if (!urls.length) {
      ui.toast(t("webContacts.addEmpty"), "warning");
      return;
    }
    bridge.send("web-contacts.add", { urls: urls }).then(function (data) {
      applyState(data);
      draft = "";
      const parts = [];
      if (data && data.added) parts.push(t("webContacts.added", { count: num(data.added) }));
      if (data && data.duplicates) parts.push(t("webContacts.duplicates", { count: num(data.duplicates) }));
      if (data && data.invalid) parts.push(t("webContacts.invalid", { count: num(data.invalid) }));
      ui.toast(parts.join(" ") || t("webContacts.addEmpty"), data && data.added ? "success" : "info");
      ui.render();
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  function openPaste() {
    const body = ui.showModal(t("webContacts.pasteTitle"), t("webContacts.pasteBody"), [
      { label: t("modal.cancel") },
      {
        label: t("webContacts.pasteAction"),
        kind: "primary",
        onClick: function (element) {
          const area = element.querySelector("#wc-paste");
          const text = area ? area.value : "";
          if (!text.trim()) {
            ui.toast(t("webContacts.pasteEmpty"), "warning");
            return false;
          }
          bridge.send("web-contacts.paste", { text: text }).then(function (data) {
            applyState(data);
            const added = data && data.added ? data.added : 0;
            ui.toast(t("webContacts.added", { count: num(added) }), added ? "success" : "info");
            ui.closeModal();
            ui.render();
          }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
          return false;
        }
      }
    ]);
    body.innerHTML = `<label class="field"><span>${esc(t("webContacts.pasteBody"))}</span><textarea id="wc-paste" class="paste-area" spellcheck="false" placeholder="${esc(t("webContacts.urlsPlaceholder"))}"></textarea></label>`;
    const area = document.getElementById("wc-paste");
    if (area) area.focus();
  }

  function clearAll() {
    ui.showModal(t("webContacts.clearTitle"), t("webContacts.clearBody"), [
      { label: t("modal.cancel") },
      {
        label: t("modal.remove"),
        kind: "primary",
        onClick: function () {
          bridge.send("web-contacts.clear", {}).then(function (data) {
            applyState(data);
            draft = "";
            ui.toast(t("webContacts.cleared"), "success");
            ui.render();
          }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
        }
      }
    ]);
  }

  function startScan() {
    const depthInput = document.getElementById("wc-depth");
    const raw = depthInput ? depthInput.value.trim() : "";
    const depth = raw === "" ? state.depth : Math.max(0, Math.min(1000, Number(raw) || 0));
    if (!state.urls.length) {
      ui.toast(t("webContacts.startEmpty"), "warning");
      return;
    }
    bridge.send("web-contacts.start", { depth: depth }).then(function (data) {
      applyState(data);
      draftDepth = "";
      ui.toast(t("webContacts.runningToast"), "info");
      ui.render();
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  function stopScan() {
    bridge.send("web-contacts.stop", {}).then(function (data) {
      applyState(data);
      ui.toast(t("webContacts.stoppedToast"), "info");
      ui.render();
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  function exportTable(kind) {
    bridge.send("web-contacts.export", { kind: kind }, 120000).then(function (data) {
      if (!data || data.cancelled || !data.path) return;
      ui.toast(t("webContacts.exported", { count: num(data.exported), path: data.path }), "success");
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  function bind() {
    const area = document.getElementById("wc-urls");
    if (area) {
      area.value = draft;
      area.addEventListener("input", function () { draft = area.value; });
    }
    const depth = document.getElementById("wc-depth");
    if (depth) depth.addEventListener("input", function () { draftDepth = depth.value; });
    if (!loaded && !loading) loadState();
    syncPolling();
  }

  YAJES.registerToolPage("web-contacts", {
    titleKey: "webContacts.title",
    render: page,
    bind: bind,
    actions: {
      "web-contacts-add": addUrls,
      "web-contacts-paste": openPaste,
      "web-contacts-clear": clearAll,
      "web-contacts-start": startScan,
      "web-contacts-stop": stopScan,
      "web-contacts-export-numbers": function () { exportTable("numbers"); },
      "web-contacts-export-emails": function () { exportTable("emails"); }
    }
  });
})();
