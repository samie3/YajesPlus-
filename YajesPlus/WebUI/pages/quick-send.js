(function () {
  "use strict";

  // Quick send ("quick-send"): who, what, send, on one page. It uses the same sending list, first message, attachments,
  // pace and campaign.start as Campaigns, so everything it starts shows on the sending page and in the results.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  var ROUTE = "quick-send";
  var PREFS_KEY = "yajes.quicksend.v1";
  var AUDIENCE = "contacts";
  var PACE_ORDER = ["safe", "normal", "fast"];

  var qs = {
    info: null,
    infoLoading: false,
    selected: null,
    templates: null,
    templatesLoading: false,
    pace: "",
    when: "now",
    at: "",
    repeat: "once",
    name: "",
    switchEvery: 10,
    safeMode: false,
    rotateOthers: false,
    advancedOpen: false,
    busy: false,
    saveTimer: null,
    savePending: null,
    draft: null,
    saveState: ""
  };

  function prefs() {
    try { return JSON.parse(localStorage.getItem(PREFS_KEY)) || {}; } catch (error) { return {}; }
  }

  function savePrefs(patch) {
    try { localStorage.setItem(PREFS_KEY, JSON.stringify(Object.assign(prefs(), patch))); } catch (error) { /* private mode */ }
  }

  function app() { return ui.state(); }

  function isActive() {
    return (location.hash || "").replace(/^#/, "") === ROUTE && !!document.querySelector("[data-page='" + ROUTE + "']");
  }

  function messageText() {
    // What the user typed and is not saved yet wins over the app's copy (a state push may carry the older text).
    if (qs.draft !== null) return qs.draft;
    var messages = app().messages && app().messages[AUDIENCE];
    return messages && messages[0] ? String(messages[0]) : "";
  }

  function attachments() {
    var all = app().campaign && app().campaign.attachments;
    return (all && all[AUDIENCE + ":0"]) || [];
  }

  function otherVersions() {
    var messages = (app().messages && app().messages[AUDIENCE]) || [];
    var all = (app().campaign && app().campaign.attachments) || {};
    var count = 0;
    for (var i = 1; i < messages.length; i++) {
      if (String(messages[i] || "").trim() || (all[AUDIENCE + ":" + i] || []).length) count++;
    }
    return count;
  }

  function picker() { return YAJES.audiencePicker || null; }

  // The chosen audience (all contacts, saved lists or picked contacts); before the lists load, all contacts.
  function recipients() {
    var p = picker();
    if (p && p.ready()) return p.count();
    return Number(app().counts && app().counts.contacts) || 0;
  }

  function currentPace() {
    if (qs.pace) return qs.pace;
    var saved = prefs().pace;
    if (saved && PACE_ORDER.indexOf(saved) >= 0) return saved;
    var global = app().campaign && app().campaign.pace && app().campaign.pace.preset;
    // Careful is the default here; a custom pace from Settings is kept.
    return global === "custom" ? "custom" : "safe";
  }

  function pad2(value) { return (value < 10 ? "0" : "") + value; }

  function localValue(date) {
    return date.getFullYear() + "-" + pad2(date.getMonth() + 1) + "-" + pad2(date.getDate()) + "T" + pad2(date.getHours()) + ":" + pad2(date.getMinutes());
  }

  function defaultAt() {
    var at = new Date(Date.now() + 30 * 60000);
    at.setSeconds(0, 0);
    at.setMinutes(Math.ceil(at.getMinutes() / 15) * 15);
    return localValue(at);
  }

  // ----- Data -----

  function loadInfo() {
    if (qs.infoLoading) return;
    qs.infoLoading = true;
    ui.bridge.send("campaign.launch-info", { audience: AUDIENCE }).then(function (data) {
      qs.infoLoading = false;
      qs.info = data || {};
      var accounts = Array.isArray(qs.info.accounts) ? qs.info.accounts : [];
      if (!qs.selected) {
        var primary = accounts.filter(function (item) { return item.primary; })[0] || accounts[0];
        qs.selected = primary ? [primary.sessionId] : [];
      }
      if (isActive()) paintSide();
    }).catch(function () {
      qs.infoLoading = false;
      qs.info = { accounts: [], failed: true };
      if (isActive()) paintSide();
    });
  }

  function loadTemplates() {
    if (qs.templatesLoading || qs.templates) return;
    qs.templatesLoading = true;
    ui.bridge.send("templates.state", {}).then(function (data) {
      qs.templatesLoading = false;
      var mine = Array.isArray(data && data.customs) ? data.customs : [];
      var ready = Array.isArray(data && data.builtins) ? data.builtins : [];
      qs.templates = { mine: mine, ready: ready };
      var select = document.getElementById("qs-template");
      if (select) select.innerHTML = templateOptions();
    }).catch(function () {
      qs.templatesLoading = false;
      qs.templates = { mine: [], ready: [] };
    });
  }

  function templateOptions() {
    var list = qs.templates || { mine: [], ready: [] };
    var lang = app().language === "ar" ? "ar" : "en";
    var ready = list.ready.filter(function (item) { return !item.lang || item.lang === lang; });
    var option = function (item) { return '<option value="' + esc(item.id) + '">' + esc(item.name || "") + "</option>"; };
    return '<option value="">' + esc(t("qs.templateNone")) + "</option>" +
      (list.mine.length ? '<optgroup label="' + esc(t("qs.templateMine")) + '">' + list.mine.map(option).join("") + "</optgroup>" : "") +
      (ready.length ? '<optgroup label="' + esc(t("qs.templateReady")) + '">' + ready.map(option).join("") + "</optgroup>" : "");
  }

  function findTemplate(id) {
    var list = qs.templates || { mine: [], ready: [] };
    return list.mine.concat(list.ready).filter(function (item) { return item.id === id; })[0] || null;
  }

  // ----- Message saving -----

  function setSaveState(value) {
    qs.saveState = value;
    var label = document.getElementById("qs-save-state");
    if (label) label.textContent = value === "saving" ? t("qs.saving") : value === "saved" ? t("qs.saved.ok") : "";
  }

  function queueSave(text) {
    qs.draft = text;
    var messages = app().messages && app().messages[AUDIENCE];
    if (messages) messages[0] = text;
    setSaveState("saving");
    clearTimeout(qs.saveTimer);
    qs.saveTimer = setTimeout(function () { flushSave(); }, 450);
    paintFooter();
  }

  function flushSave() {
    clearTimeout(qs.saveTimer);
    qs.saveTimer = null;
    var text = messageText();
    qs.savePending = ui.bridge.send("save-message", { audience: AUDIENCE, variant: 0, text: text }).then(function () {
      if (qs.draft === text && !qs.saveTimer) {
        qs.draft = null;
        var messages = app().messages && app().messages[AUDIENCE];
        if (messages) messages[0] = text;
      }
      setSaveState("saved");
    }).catch(function (error) {
      setSaveState("");
      ui.toast(error.message || t("toast.error"), "error");
      throw error;
    });
    return qs.savePending;
  }

  function insertAtCaret(text) {
    var box = document.getElementById("qs-text");
    if (!box) return;
    var start = box.selectionStart == null ? box.value.length : box.selectionStart;
    var end = box.selectionEnd == null ? box.value.length : box.selectionEnd;
    box.value = box.value.slice(0, start) + text + box.value.slice(end);
    var caret = start + text.length;
    box.focus();
    try { box.setSelectionRange(caret, caret); } catch (error) { /* hidden */ }
    queueSave(box.value);
    updateCount();
  }

  function updateCount() {
    var box = document.getElementById("qs-text");
    var count = document.getElementById("qs-count");
    if (box && count) count.textContent = t("qs.chars", { count: num(box.value.length) });
  }

  // ----- Rendering -----

  function contactsPreview() {
    var list = (app().contacts || []).filter(function (item) { return item && (item.name || item.phone); });
    var total = recipients();
    if (!total) return '<p class="qs-empty">' + esc(t("qs.toEmpty")) + "</p>";
    var chips = list.slice(0, 4).map(function (item) {
      var label = String(item.name || "").trim();
      return '<span class="qs-person">' + (label ? '<span dir="auto">' + esc(label) + "</span>" : "") + '<bdi dir="ltr" class="mono">' + esc(YAJES.pasteNumbers && YAJES.pasteNumbers.format ? YAJES.pasteNumbers.format(item.phone || "") : (item.phone || "")) + "</bdi></span>";
    }).join("");
    var more = total > Math.min(4, list.length) ? '<span class="qs-person more">' + esc(t("qs.more", { count: num(total - Math.min(4, list.length)) })) + "</span>" : "";
    return '<div class="qs-people">' + chips + more + "</div>";
  }

  function toCard() {
    var total = recipients();
    return '<section class="card qs-card" id="qs-to">' +
      '<div class="qs-card-head"><h2>' + icon("contacts") + esc(t("qs.to")) + "</h2>" +
        '<strong class="qs-count-badge">' + esc(total === 1 ? t("qs.toOne") : t("qs.toCount", { count: num(total) })) + "</strong></div>" +
      contactsPreview() +
      (picker() ? picker().html() : "") +
      '<div class="qs-actions">' +
        '<button type="button" class="button secondary small" data-action="paste-contacts">' + icon("paste") + esc(t("qs.paste")) + "</button>" +
        '<button type="button" class="button secondary small" data-action="import-contacts">' + icon("upload") + esc(t("qs.import")) + "</button>" +
        '<button type="button" class="button ghost small" data-route="saved-numbers">' + icon("star") + esc(t("qs.saved")) + "</button>" +
        (total ? '<button type="button" class="button ghost small" data-route="contacts">' + icon("contacts") + esc(t("qs.review")) + "</button>" +
          '<button type="button" class="button ghost small danger-text" data-action="qs-clear">' + icon("trash") + esc(t("qs.clear")) + "</button>" : "") +
      "</div></section>";
  }

  function filesHtml() {
    var files = attachments();
    if (!files.length) return "";
    if (typeof ui.attachmentCard === "function") {
      // Same card as the composer: image thumbnail, video tile, file card with name, size and type.
      return '<div class="qs-files att-grid">' + files.map(function (item) {
        return ui.attachmentCard(item, { removeAction: "qs-remove-file", removeLabel: t("qs.removeFile"), caption: false });
      }).join("") + "</div>";
    }
    return '<div class="qs-files">' + files.map(function (item) {
      return '<span class="qs-file">' + icon(item.kind === "image" ? "image" : item.kind === "video" ? "video" : item.kind === "audio" ? "audio" : "file") +
        '<bdi dir="auto">' + esc(item.name || "") + "</bdi>" +
        '<button type="button" class="icon-button qs-file-x" data-action="qs-remove-file" data-id="' + esc(item.id) + '" aria-label="' + esc(t("qs.removeFile")) + '" title="' + esc(t("qs.removeFile")) + '">' + icon("x") + "</button></span>";
    }).join("") + "</div>";
  }

  function variableChips() {
    var variables = YAJES.messageVariables;
    if (!variables || typeof variables.chips !== "function") return "";
    return variables.chips(app().language).slice(0, 6).map(function (name) {
      var token = "[" + name + "]";
      return '<button type="button" class="token" data-action="qs-insert" data-token="' + esc(token) + '">' + esc(token) + "</button>";
    }).join("");
  }

  function messageCard() {
    var text = messageText();
    return '<section class="card qs-card qs-message">' +
      '<div class="qs-card-head"><h2>' + icon("message") + esc(t("qs.message")) + "</h2>" +
        '<label class="qs-template"><span class="sr-only">' + esc(t("qs.template")) + '</span><select class="select" id="qs-template" aria-label="' + esc(t("qs.template")) + '">' + templateOptions() + "</select></label></div>" +
      '<textarea id="qs-text" class="qs-text" dir="auto" rows="6" placeholder="' + esc(t("qs.placeholder")) + '">' + esc(text) + "</textarea>" +
      '<div class="qs-tokens"><span class="token-label">' + esc(t("qs.variables")) + "</span>" + variableChips() + "</div>" +
      '<div id="qs-files-slot">' + filesHtml() + "</div>" +
      '<div class="qs-message-foot">' +
        '<div class="qs-attach" role="group" aria-label="' + esc(t("qs.attach")) + '">' +
          ["image", "video", "document", "audio"].map(function (kind) {
            return '<button type="button" class="button ghost small" data-action="qs-attach" data-kind="' + kind + '">' + icon(kind === "document" ? "file" : kind) + esc(t("qs.attach." + kind)) + "</button>";
          }).join("") +
        "</div>" +
        '<span class="qs-meta"><span id="qs-count">' + esc(t("qs.chars", { count: num(text.length) })) + '</span><span id="qs-save-state"></span></span>' +
      "</div></section>";
  }

  function whatsappBlock() {
    var wa = ui.whatsapp ? ui.whatsapp() : { connected: !!app().connected };
    if (wa.connected) {
      return '<div class="qs-wa ok"><span class="status-dot connected"></span><span>' + esc(t("qs.waReady")) + "</span></div>";
    }
    return ui.whatsappNotice ? ui.whatsappNotice("qs.waOffline") : '<div class="notice warning">' + icon("wifi") + "<span>" + esc(t("qs.waOffline")) + '</span><button type="button" class="button secondary small" data-action="connect">' + esc(t("home.quick.connect")) + "</button></div>";
  }

  function paceBlock() {
    var pace = currentPace();
    var names = PACE_ORDER.slice();
    if (pace === "custom") names.push("custom");
    return '<div class="qs-field"><span class="qs-label">' + esc(t("qs.pace")) + "</span>" +
      '<div class="segmented qs-seg" role="radiogroup" aria-label="' + esc(t("qs.pace")) + '">' +
      names.map(function (name) {
        var label = name === "custom" ? t("qs.pace.custom") : t("pace." + (name === "safe" ? "careful" : name));
        return '<button type="button" role="radio" aria-checked="' + (pace === name) + '" class="' + (pace === name ? "active" : "") + '" data-action="qs-pace" data-value="' + name + '">' + esc(label) + "</button>";
      }).join("") + "</div>" +
      '<p class="qs-hint">' + esc(t("qs.pace.hint." + pace)) + "</p></div>";
  }

  function whenBlock() {
    var later = qs.when === "later";
    if (!qs.at) qs.at = defaultAt();
    return '<div class="qs-field"><span class="qs-label">' + esc(t("qs.when")) + "</span>" +
      '<div class="segmented qs-seg" role="radiogroup" aria-label="' + esc(t("qs.when")) + '">' +
        '<button type="button" role="radio" aria-checked="' + !later + '" class="' + (!later ? "active" : "") + '" data-action="qs-when" data-value="now">' + icon("play") + esc(t("qs.now")) + "</button>" +
        '<button type="button" role="radio" aria-checked="' + later + '" class="' + (later ? "active" : "") + '" data-action="qs-when" data-value="later">' + icon("clock") + esc(t("qs.later")) + "</button>" +
      "</div>" +
      (later ? '<div class="qs-schedule">' +
        '<label class="field"><span>' + esc(t("qs.at")) + '</span><input type="datetime-local" id="qs-at" dir="ltr" value="' + esc(qs.at) + '" min="' + esc(localValue(new Date())) + '"></label>' +
        '<label class="field"><span>' + esc(t("qs.repeat")) + '</span><select class="select" id="qs-repeat">' + ["once", "daily", "weekly"].map(function (value) {
          return '<option value="' + value + '"' + (value === qs.repeat ? " selected" : "") + ">" + esc(t("launch.repeat." + value)) + "</option>";
        }).join("") + "</select></label></div>" : "") +
      "</div>";
  }

  function accountsBlock() {
    var info = qs.info;
    if (!info) return '<p class="qs-hint">' + esc(t("launch.loading")) + "</p>";
    var accounts = Array.isArray(info.accounts) ? info.accounts : [];
    if (!accounts.length) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(t("qs.noAccounts")) + '</span><button type="button" class="button secondary small" data-route="accounts">' + icon("plus") + esc(t("qs.addAccount")) + "</button></div>";
    }
    var selected = qs.selected || [];
    if (!info.multiAccount) {
      var primary = accounts.filter(function (item) { return item.primary; })[0] || accounts[0];
      return '<p class="qs-hint">' + esc(t("qs.sendsFrom", { name: primary.name || t("launch.unnamedAccount") })) + "</p>";
    }
    if (accounts.length === 1) {
      return '<p class="qs-hint">' + esc(t("qs.sendsFrom", { name: accounts[0].name || t("launch.unnamedAccount") })) + "</p>";
    }
    return '<div class="qs-field"><span class="qs-label">' + esc(t("qs.from")) + '</span><div class="qs-accounts">' + accounts.map(function (item) {
      return '<label class="check-row"><input type="checkbox" data-qs-account="' + esc(item.sessionId) + '"' + (selected.indexOf(item.sessionId) >= 0 ? " checked" : "") + '><span dir="auto">' + esc(item.name || t("launch.unnamedAccount")) + "</span>" + (item.primary ? '<span class="badge default">' + esc(t("launch.primary")) + "</span>" : "") + "</label>";
    }).join("") + "</div>" +
      (selected.length >= 2 ? '<label class="qs-inline"><span>' + esc(t("qs.switchEvery")) + '</span><input class="select qs-number" id="qs-switch" type="number" min="1" max="1000" step="1" dir="ltr" value="' + qs.switchEvery + '"><span class="muted">' + esc(t("qs.messagesUnit")) + "</span></label>" : "") +
      "</div>";
  }

  function advancedBlock() {
    var others = otherVersions();
    var info = qs.info || {};
    var accountsHidden = info.multiAccount && (info.accounts || []).length > 1 ? "" : accountsBlock();
    return '<details class="launch-advanced qs-advanced"' + (qs.advancedOpen ? " open" : "") + ' id="qs-advanced">' +
      "<summary>" + icon("chevron") + esc(t("qs.advanced")) + "</summary>" +
      '<div class="launch-advanced-body">' +
        '<label class="field"><span>' + esc(t("qs.name")) + '</span><input type="text" id="qs-name" dir="auto" maxlength="80" value="' + esc(qs.name) + '" placeholder="' + esc(info.defaultName || "") + '"></label>' +
        accountsHidden +
        '<label class="check-row qs-check"><input type="checkbox" id="qs-safe"' + (qs.safeMode ? " checked" : "") + "><span><strong>" + esc(t("qs.safeMode")) + "</strong><small>" + esc(t("qs.safeModeHint")) + "</small></span></label>" +
        (others ? '<label class="check-row qs-check"><input type="checkbox" id="qs-rotate"' + (qs.rotateOthers ? " checked" : "") + "><span><strong>" + esc(t("qs.otherVersions", { count: num(others) })) + "</strong><small>" + esc(t("qs.otherVersionsHint")) + "</small></span></label>" : "") +
      "</div></details>";
  }

  function blockedReason() {
    if (!recipients()) return t("qs.needContacts");
    if (!messageText().trim() && !attachments().length) return t("qs.needMessage");
    var info = qs.info;
    if (info && !(info.accounts || []).length) return t("qs.noAccounts");
    if (info && info.multiAccount && (info.accounts || []).length > 1 && !(qs.selected || []).length) return t("qs.needAccount");
    return "";
  }

  function footerHtml() {
    var total = recipients();
    var later = qs.when === "later";
    if (app().running) {
      return '<div class="notice">' + icon("info") + "<span>" + esc(t("qs.running")) + '</span><button type="button" class="button secondary small" data-route="campaign-run">' + icon("play") + esc(t("qs.openRun")) + "</button></div>";
    }
    var blocked = qs.info ? blockedReason() : t("launch.loading");
    var label = later ? t("qs.schedule", { count: num(total) }) : (total === 1 ? t("qs.sendOne") : t("qs.send", { count: num(total) }));
    return (blocked && qs.info ? '<p class="qs-blocked">' + icon("alert") + "<span>" + esc(blocked) + "</span></p>" : "") +
      '<div class="qs-go-row"><button type="button" class="button primary qs-go" data-action="qs-go"' + (blocked || qs.busy ? " disabled" : "") + ">" + icon(later ? "clock" : "campaigns") + esc(label) + "</button>" +
      (YAJES.ux19 ? '<button type="button" class="button secondary qs-test" data-action="qs-test" title="' + esc(t("ux19.test")) + '"' + (!messageText().trim() && !attachments().length ? " disabled" : "") + ">" + icon("message") + esc(t("ux19.testShort")) + "</button>" : "") + "</div>";
  }

  function sideHtml() {
    var info = qs.info || {};
    var multiAccounts = info.multiAccount && (info.accounts || []).length > 1;
    return '<section class="card qs-card qs-side">' +
      '<div class="qs-field"><span class="qs-label">' + esc(t("qs.whatsapp")) + '</span><div id="qs-wa">' + whatsappBlock() + "</div></div>" +
      (multiAccounts ? accountsBlock() : "") +
      paceBlock() +
      whenBlock() +
      advancedBlock() +
      '<div class="qs-footer" id="qs-footer">' + footerHtml() + "</div>" +
    "</section>";
  }

  function render() {
    if (!qs.info) loadInfo();
    loadTemplates();
    return '<div class="page qs-page" data-page="' + ROUTE + '">' +
      ui.header("qs.title", "qs.subtitle", '<button type="button" class="button ghost" data-route="composer">' + icon("compose") + esc(t("qs.fullEditor")) + "</button>") +
      '<div class="qs-grid">' +
        '<div class="qs-main">' + toCard() + messageCard() + "</div>" +
        '<div class="qs-aside" id="qs-side">' + sideHtml() + "</div>" +
      "</div></div>";
  }

  function paintSide() {
    var side = document.getElementById("qs-side");
    if (!side) return;
    var advanced = document.getElementById("qs-advanced");
    if (advanced) qs.advancedOpen = advanced.open;
    side.innerHTML = sideHtml();
  }

  function paintFooter() {
    var footer = document.getElementById("qs-footer");
    if (footer) footer.innerHTML = footerHtml();
  }

  function paintTo() {
    var to = document.getElementById("qs-to");
    if (!to) return;
    var holder = document.createElement("div");
    holder.innerHTML = toCard();
    to.replaceWith(holder.firstChild);
  }

  function paintFiles() {
    var slot = document.getElementById("qs-files-slot");
    if (slot) slot.innerHTML = filesHtml();
  }

  // Called by app.js instead of a full redraw when the app's state changes, so typing is never interrupted.
  function onState() {
    if (qs.draft !== null) {
      var messages = app().messages && app().messages[AUDIENCE];
      if (messages) messages[0] = qs.draft;
    }
    if (!isActive()) return;
    paintTo();
    paintFiles();
    var box = document.getElementById("qs-text");
    if (box && document.activeElement !== box && !qs.saveTimer && box.value !== messageText()) {
      box.value = messageText();
      updateCount();
    }
    var wa = document.getElementById("qs-wa");
    if (wa) wa.innerHTML = whatsappBlock();
    paintFooter();
  }

  // ----- Binding -----

  function bind() {
    var box = document.getElementById("qs-text");
    if (box) {
      box.addEventListener("input", function () { queueSave(box.value); updateCount(); });
      box.addEventListener("blur", function () { if (qs.saveTimer) flushSave().catch(function () {}); });
      box.addEventListener("keydown", function (event) {
        if ((event.ctrlKey || event.metaKey) && event.key === "Enter") { event.preventDefault(); go(); }
      });
    }
    var page = document.querySelector("[data-page='" + ROUTE + "']");
    if (!page) return;
    if (picker()) picker().bind(page, ROUTE, function () { if (isActive()) { paintTo(); paintFooter(); } });
    page.addEventListener("change", function (event) {
      var target = event.target;
      if (!target) return;
      if (target.id === "qs-template") {
        var found = findTemplate(target.value);
        target.value = "";
        if (!found) return;
        var current = document.getElementById("qs-text");
        if (current) {
          current.value = found.text || "";
          queueSave(current.value);
          updateCount();
          current.focus();
        }
        ui.toast(t("qs.templateApplied"), "success");
        return;
      }
      var account = target.getAttribute("data-qs-account");
      if (account !== null) {
        var list = (qs.selected || []).filter(function (id) { return id !== account; });
        if (target.checked) list.push(account);
        qs.selected = list;
        paintSide();
        return;
      }
      switch (target.id) {
        case "qs-at": qs.at = target.value; break;
        case "qs-repeat": qs.repeat = target.value; break;
        case "qs-safe": qs.safeMode = target.checked; break;
        case "qs-rotate": qs.rotateOthers = target.checked; break;
        case "qs-switch": {
          var value = Math.trunc(Number(ui.latinDigits ? ui.latinDigits(target.value) : target.value));
          qs.switchEvery = isFinite(value) ? Math.max(1, Math.min(1000, value)) : 10;
          target.value = qs.switchEvery;
          break;
        }
        default: return;
      }
      paintFooter();
    });
    page.addEventListener("input", function (event) {
      if (event.target && event.target.id === "qs-name") qs.name = event.target.value;
      if (event.target && event.target.id === "qs-at") qs.at = event.target.value;
    });
  }

  // ----- Actions -----

  function attach(kind) {
    ui.bridge.send("campaign.attach", { audience: AUDIENCE, variant: 0, kind: kind }, 30 * 60 * 1000).then(function (data) {
      if (!data || data.cancelled) return;
      setFiles(data.attachments);
      if (data.warning) ui.toast(data.warning, "warning");
      else ui.toast(t("qs.attached"), "success");
    }).catch(function (error) { ui.toast(error.message || t("toast.error"), "error"); });
  }

  function setFiles(items) {
    var all = app().campaign && app().campaign.attachments;
    if (!all) return;
    if (Array.isArray(items) && items.length) all[AUDIENCE + ":0"] = items;
    else delete all[AUDIENCE + ":0"];
    paintFiles();
    paintFooter();
  }

  function removeFile(id) {
    ui.bridge.send("campaign.attachment-remove", { audience: AUDIENCE, variant: 0, id: id }).then(function (data) {
      setFiles(data && data.attachments);
    }).catch(function (error) { ui.toast(error.message || t("toast.error"), "error"); });
  }

  function clearList() {
    var total = recipients();
    if (!total) return;
    ui.confirmAction(t("qs.clearTitle"), t("qs.clearBody", { count: num(total) }), t("qs.clear"), function () {
      ui.bridge.send("clear-contacts", {}).then(function () {
        ui.toast(t("qs.cleared"), "success");
      }).catch(function (error) { ui.toast(error.message || t("toast.error"), "error"); });
    });
  }

  function savePaceIfChanged() {
    var pace = currentPace();
    var global = app().campaign && app().campaign.pace && app().campaign.pace.preset;
    if (pace === "custom" || pace === global) return Promise.resolve();
    return ui.bridge.send("campaign.pace-save", { preset: pace }).then(function (data) {
      if (data && data.pace && app().campaign) app().campaign.pace = Object.assign({}, app().campaign.pace, data.pace);
    });
  }

  function go() {
    if (qs.busy || !qs.info || blockedReason() || app().running) return;
    var later = qs.when === "later";
    if (later) {
      var at = new Date(qs.at);
      if (!qs.at || isNaN(at.getTime()) || at.getTime() <= Date.now()) {
        ui.toast(t("qs.pastTime"), "warning");
        return;
      }
    }
    var info = qs.info || {};
    var accounts = Array.isArray(info.accounts) ? info.accounts : [];
    var chosen = info.multiAccount && accounts.length > 1 ? (qs.selected || []) : (qs.selected && qs.selected.length ? qs.selected.slice(0, 1) : []);
    var payload = {
      audience: AUDIENCE,
      name: (qs.name || "").trim(),
      accounts: chosen,
      rotate: qs.rotateOthers,
      firstMessageOnly: !qs.rotateOthers,
      switchEvery: qs.switchEvery,
      safeMode: qs.safeMode,
      when: later ? "later" : "now",
      at: later ? qs.at : "",
      repeat: later ? qs.repeat : "once"
    };
    if (picker() && picker().ready()) payload.recipients = picker().payload();
    // 1.0.19: the text and pace are saved first, then the review (who gets it, who is skipped, how long); Start is there.
    var pending = qs.saveTimer ? flushSave() : (qs.savePending || Promise.resolve());
    Promise.resolve(pending).catch(function () {}).then(savePaceIfChanged).catch(function () {}).then(function () {
      if (YAJES.ux19) YAJES.ux19.review(payload, { later: later, at: payload.at, onStart: function () { launch(payload); } });
      else launch(payload);
    });
  }

  function launch(payload) {
    if (qs.busy || app().running) return;
    qs.busy = true;
    paintFooter();
    ui.bridge.send("campaign.start", payload, 30000).then(function (data) {
      qs.busy = false;
      if (data && data.scheduled) {
        var when = new Date(String(data.at || payload.at));
        var label = ui.formatDate ? ui.formatDate(when, "dateTime") : when.toLocaleString();
        ui.toast(t("qs.scheduledToast", { when: label }), "success");
        if (ui.logActivity) ui.logActivity("campaignScheduled");
        qs.when = "now";
        qs.at = "";
        paintSide();
      } else {
        if (ui.logActivity) ui.logActivity("campaignLaunched");
        ui.toast(t("qs.started"), "success");
        paintFooter();
      }
    }).catch(function (error) {
      qs.busy = false;
      paintFooter();
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  window.addEventListener("yajes:connection", function () {
    if (!isActive()) return;
    var wa = document.getElementById("qs-wa");
    if (wa) wa.innerHTML = whatsappBlock();
  });

  YAJES.registerToolPage(ROUTE, {
    titleKey: "qs.title",
    render: render,
    bind: bind,
    onState: onState,
    actions: {
      "qs-clear": function () { clearList(); },
      "qs-insert": function (element) { insertAtCaret(element.getAttribute("data-token") || ""); },
      "qs-attach": function (element) { attach(element.getAttribute("data-kind") || "document"); },
      "qs-remove-file": function (element) { removeFile(element.getAttribute("data-id") || ""); },
      "qs-pace": function (element) {
        var value = element.getAttribute("data-value");
        if (PACE_ORDER.indexOf(value) < 0 && value !== "custom") return;
        qs.pace = value;
        if (value !== "custom") savePrefs({ pace: value });
        paintSide();
      },
      "qs-when": function (element) {
        qs.when = element.getAttribute("data-value") === "later" ? "later" : "now";
        paintSide();
        if (qs.when === "later") {
          var input = document.getElementById("qs-at");
          if (input) input.focus();
        }
      },
      "qs-go": function () { go(); },
      "qs-test": function (element) {
        if (!YAJES.ux19) return;
        var request = { audience: AUDIENCE, variant: 0 };
        if (picker() && picker().ready()) request.recipients = picker().payload();
        YAJES.ux19.test(request, element, function () { return qs.saveTimer ? flushSave() : (qs.savePending || null); });
      }
    }
  });
})();
