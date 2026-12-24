(function () {
  "use strict";

  // Send page ("quick-send"), 1.0.20: the whole bulk send on one screen.
  //   1. Numbers: paste or type them in the box (any layout, names next to them, Arabic digits, local numbers get the
  //      country code), or Import file. The box fills itself from the clipboard when it holds numbers. With the box
  //      empty, the contacts / saved lists picker is used instead (folded under it).
  //   2. Message: text, template, variables, attachments (the composer's first message).
  //   3. Send: one review (who gets it, who is skipped and why, how long) with Start; progress, pause / stop and
  //      "send again to the ones not sent" then stay on this page.
  // Account, pace, schedule, name, safe mode and rotating versions have safe defaults under "More options".
  // It uses the same sending list, first message, attachments, pace and campaign.start as Campaigns, so everything it
  // starts shows on the sending page and in the results. Numbers from the box are sent as recipients.text and are not
  // added to the contacts (YajesForm.Audience.cs ApplyContactAudience).
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  var ROUTE = "quick-send";
  var PREFS_KEY = "yajes.quicksend.v1";
  var BOX_KEY = "yajes.send20.box";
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
    timeZone: "",
    name: "",
    switchEvery: 10,
    safeMode: false,
    rotateOthers: false,
    advancedOpen: false,
    contactsOpen: false,
    busy: false,
    saveTimer: null,
    savePending: null,
    draft: null,
    saveState: "",
    // Numbers box
    box: loadBox(),
    parsed: null,
    parseSeq: 0,
    parseTimer: null,
    parsing: false,
    fromClipboard: false,
    clipboardTried: false,
    importing: false,
    goAfterParse: false,
    // Run shown in place
    run: { info: null, loaded: false, loading: false, mine: false, closing: false, retrying: false }
  };

  function loadBox() {
    try { return sessionStorage.getItem(BOX_KEY) || ""; } catch (error) { return ""; }
  }

  function storeBox() {
    try {
      if (qs.box) sessionStorage.setItem(BOX_KEY, qs.box.length > 400000 ? "" : qs.box);
      else sessionStorage.removeItem(BOX_KEY);
    } catch (error) { /* private mode */ }
  }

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

  function boxUsed() { return !!qs.box.trim(); }

  // Who gets it: the numbers in the box when there are any, otherwise the chosen contacts / lists.
  function recipients() {
    if (boxUsed()) return qs.parsed ? qs.parsed.count : 0;
    var p = picker();
    if (p && p.ready()) return p.count();
    return Number(app().counts && app().counts.contacts) || 0;
  }

  function recipientsPayload() {
    if (boxUsed()) return { mode: "pick", lists: [], add: [], remove: [], text: qs.box };
    if (picker() && picker().ready()) return picker().payload();
    return null;
  }

  function currentPace() {
    if (qs.pace) return qs.pace;
    var saved = prefs().pace;
    if (saved && PACE_ORDER.indexOf(saved) >= 0) return saved;
    var global = app().campaign && app().campaign.pace && app().campaign.pace.preset;
    // Careful is the default here; a custom pace from Settings is kept.
    return global === "custom" ? "custom" : "safe";
  }

  function countryCode() {
    var adv = app().advanced || {};
    if (adv.autoPrefixLocalNumbers === false) return "";
    return String(adv.countryCode || "966").replace(/\D/g, "") || "966";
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

  function duration(seconds) {
    var s = Math.max(0, Math.round(Number(seconds) || 0));
    if (s < 60) return t("run.dur.sec", { s: num(s) });
    var m = Math.round(s / 60);
    if (m < 60) return t("run.dur.min", { m: num(m) });
    return t("run.dur.hour", { h: num(Math.floor(m / 60)), m: num(m % 60) });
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
      if (isActive()) { paintAdvanced(); paintFooter(); }
    }).catch(function () {
      qs.infoLoading = false;
      qs.info = { accounts: [], failed: true };
      if (isActive()) { paintAdvanced(); paintFooter(); }
    });
  }

  // 1.0.23: the account list follows the app live (an account added, signed in or out, or a new primary).
  if (window.YAJES.accounts) {
    window.YAJES.accounts.watch(function (list) {
      var known = qs.info && Array.isArray(qs.info.accounts) ? qs.info.accounts : null;
      if (!known) return;
      var ids = known.map(function (a) { return a.sessionId; }).sort().join(",");
      var now = list.map(function (a) { return a.sessionId; }).sort().join(",");
      var primaryWas = (known.filter(function (a) { return a.primary; })[0] || {}).sessionId;
      var primaryNow = (list.filter(function (a) { return a.isDefault; })[0] || {}).sessionId;
      if (ids !== now || primaryWas !== primaryNow) {
        if (qs.selected) qs.selected = qs.selected.filter(function (id) { return now.split(",").indexOf(id) >= 0; });
        if (qs.selected && !qs.selected.length) qs.selected = null;
        qs.info = null;
        loadInfo();
      } else if (isActive()) {
        paintAdvanced();
      }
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

  // ----- Numbers box -----

  function parseBox(delay) {
    clearTimeout(qs.parseTimer);
    var text = qs.box;
    if (!text.trim()) {
      qs.parsed = null;
      qs.parsing = false;
      paintNumbers();
      return;
    }
    var seq = ++qs.parseSeq;
    qs.parsing = true;
    paintNumbers();
    qs.parseTimer = setTimeout(function () {
      ui.bridge.send("numbers.parse", { text: text, target: "send" }, 60000).then(function (data) {
        if (seq !== qs.parseSeq) return;
        qs.parsing = false;
        qs.parsed = {
          count: Number(data && data.count) || 0,
          duplicates: Number(data && data.duplicates) || 0,
          invalid: Number(data && data.invalid) || 0,
          named: Number(data && data.named) || 0,
          numbers: Array.isArray(data && data.numbers) ? data.numbers : []
        };
        paintNumbers();
        if (qs.goAfterParse) {
          qs.goAfterParse = false;
          go();
        }
      }).catch(function () {
        if (seq !== qs.parseSeq) return;
        qs.goAfterParse = false;
        qs.parsing = false;
        paintNumbers();
      });
    }, delay);
  }

  function setBox(text, fromClipboard) {
    qs.box = String(text || "");
    qs.fromClipboard = !!fromClipboard;
    storeBox();
    var area = document.getElementById("qs-numbers");
    if (area && area.value !== qs.box) area.value = qs.box;
    parseBox(0);
  }

  // The box opens already filled when the clipboard holds phone numbers (same rule as the paste dialog).
  function tryClipboard() {
    if (qs.clipboardTried || boxUsed()) return;
    qs.clipboardTried = true;
    ui.bridge.send("numbers.clipboard", {}, 15000).then(function (data) {
      var text = data && typeof data.text === "string" ? data.text : "";
      if (!text.trim() || boxUsed()) return null;
      return ui.bridge.send("numbers.parse", { text: text, target: "send" }, 60000).then(function (parsed) {
        if (boxUsed() || !(Number(parsed && parsed.count) > 0)) return;
        // A single number in the clipboard is more likely something else (an order id, a code); two or more is a list.
        if (Number(parsed.count) < 2) return;
        setBox(text, true);
      });
    }).catch(function () { });
  }

  function importFile() {
    if (qs.importing) return;
    qs.importing = true;
    paintNumbers();
    ui.bridge.send("numbers.file", {}, 30 * 60 * 1000).then(function (data) {
      qs.importing = false;
      if (!data || data.cancelled) { paintNumbers(); return; }
      var text = String(data.text || "");
      if (!text.trim()) {
        paintNumbers();
        ui.toast(t("send20.fileEmpty", { name: data.fileName || "" }), "warning");
        return;
      }
      // Numbers already typed stay; the file's numbers are added under them.
      var joined = boxUsed() ? qs.box.replace(/\s+$/, "") + "\n" + text : text;
      setBox(joined, false);
      ui.toast(t("send20.fileLoaded", { count: num(Number(data.count) || 0), name: data.fileName || "" }), "success");
    }).catch(function (error) {
      qs.importing = false;
      paintNumbers();
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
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
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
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

  // ----- Rendering: To -----

  function countBadge() {
    var total = recipients();
    if (!boxUsed() && !total) return "";
    return '<strong class="qs-count-badge">' + esc(total === 1 ? t("send20.countOne") : t("send20.count", { count: num(total) })) + "</strong>";
  }

  function numbersStatus() {
    if (qs.importing) return '<span class="s20-status muted">' + esc(t("send20.importing")) + "</span>";
    if (!boxUsed()) {
      var code = countryCode();
      return '<span class="s20-status muted">' + esc(code ? t("send20.hintCode", { code: code }) : t("send20.hint")) + "</span>";
    }
    var p = qs.parsed;
    if (!p) return '<span class="s20-status muted">' + esc(t("paste.reading")) + "</span>";
    var parts = [];
    if (p.named) parts.push(t("paste.named", { count: num(p.named) }));
    if (p.duplicates) parts.push(t("paste.repeated", { count: num(p.duplicates) }));
    var bad = p.invalid ? '<span class="s20-chip warn">' + esc(t("paste.invalid", { count: num(p.invalid) })) + "</span>" : "";
    var head = p.count > 0
      ? '<span class="s20-ok">' + icon("check") + esc(p.count === 1 ? t("send20.readyOne") : t("send20.ready", { count: num(p.count) })) + "</span>"
      : '<span class="s20-none">' + icon("alert") + esc(t("paste.none")) + "</span>";
    return '<span class="s20-status">' + head + parts.map(function (part) { return '<span class="s20-chip">' + esc(part) + "</span>"; }).join("") + bad + "</span>";
  }

  function previewHtml() {
    var p = qs.parsed;
    if (!boxUsed() || !p || !p.numbers.length) return "";
    var shown = p.numbers.slice(0, 6).map(function (item) {
      var label = String(item.name || "").trim();
      var formatted = YAJES.pasteNumbers && YAJES.pasteNumbers.format ? YAJES.pasteNumbers.format(item.number || "") : (item.number || "");
      return '<span class="qs-person">' + (label ? '<span dir="auto">' + esc(label) + "</span>" : "") + '<bdi dir="ltr" class="mono">' + esc(formatted) + "</bdi></span>";
    }).join("");
    var more = p.count > 6 ? '<span class="qs-person more">' + esc(t("qs.more", { count: num(p.count - 6) })) + "</span>" : "";
    return '<div class="qs-people s20-people">' + shown + more + "</div>";
  }

  // With the box empty, the contacts / lists picker is who gets it, so it is shown open; with numbers in the box it
  // folds away (the box wins) and opens only when asked.
  function contactsBlock() {
    var p = picker();
    if (!p) return "";
    var contacts = Number(app().counts && app().counts.contacts) || 0;
    var used = boxUsed();
    var open = used ? qs.contactsOpen : contacts > 0;
    return '<details class="s20-contacts" id="qs-contacts"' + (open ? " open" : "") + ">" +
      "<summary>" + icon("chevron") + "<span>" + esc(t(used ? "send20.fromContacts" : "send20.fromContactsEmpty")) + "</span>" +
        (contacts ? '<span class="count">' + esc(num(contacts)) + "</span>" : "") + "</summary>" +
      '<div class="s20-contacts-body">' +
        (used ? '<p class="s20-note">' + icon("info") + "<span>" + esc(t("send20.boxWins")) + "</span></p>" : "") +
        '<div id="qs-picker-slot"' + (used ? ' class="s20-dim"' : "") + ">" + p.html() + "</div>" +
        '<div class="qs-actions">' +
          '<button type="button" class="button ghost small" data-action="import-contacts" data-keep-label>' + icon("upload") + esc(t("send20.importToContacts")) + "</button>" +
          '<button type="button" class="button ghost small" data-route="contacts" data-keep-label>' + icon("contacts") + esc(t("qs.review")) + "</button>" +
        "</div>" +
      "</div></details>";
  }

  function toCard() {
    return '<section class="card qs-card s20-to" id="qs-to">' +
      '<div class="qs-card-head"><div class="s20-title">' + '<span class="s20-step">1</span>' + icon("contacts") + "<span>" + esc(t("send20.to")) + "</span></div>" +
        '<span id="qs-to-badge">' + countBadge() + "</span></div>" +
      '<p class="pn-clip s20-clip" id="qs-clip"' + (qs.fromClipboard && boxUsed() ? "" : " hidden") + "><span>" + esc(t("paste.fromClipboard")) + '</span><button type="button" data-action="qs-box-clear">' + esc(t("paste.clear")) + "</button></p>" +
      '<textarea id="qs-numbers" class="s20-numbers" dir="auto" rows="4" spellcheck="false" autocomplete="off" aria-label="' + esc(t("send20.to")) + '" placeholder="' + esc(t("send20.placeholder")) + '">' + esc(qs.box) + "</textarea>" +
      '<div class="s20-numbers-foot"><span id="qs-num-status">' + numbersStatus() + "</span>" +
        '<span class="s20-to-actions">' +
          '<button type="button" class="button secondary small" data-action="qs-import" data-keep-label' + (qs.importing ? " disabled" : "") + ">" + icon("upload") + esc(t("qs.import")) + "</button>" +
          (boxUsed() ? '<button type="button" class="button ghost small" data-action="qs-clean" data-keep-label>' + icon("check") + esc(t("x21.clean")) + "</button>" : "") +
          '<button type="button" class="button ghost small" data-action="qs-paste" data-keep-label>' + icon("paste") + esc(t("x21.paste")) + "</button>" +
          (boxUsed() ? '<button type="button" class="button ghost small" data-action="qs-box-clear" data-keep-label>' + icon("x") + esc(t("paste.clear")) + "</button>" : "") +
        "</span></div>" +
      '<div id="qs-preview">' + previewHtml() + "</div>" +
      '<div id="qs-contacts-slot">' + contactsBlock() + "</div>" +
    "</section>";
  }

  // ----- Rendering: Message -----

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
      '<div class="qs-card-head"><div class="s20-title"><span class="s20-step">2</span>' + icon("message") + "<span>" + esc(t("qs.message")) + "</span></div>" +
        '<label class="qs-template"><span class="sr-only">' + esc(t("qs.template")) + '</span><select class="select" id="qs-template" data-pk-combo aria-label="' + esc(t("qs.template")) + '">' + templateOptions() + "</select></label></div>" +
      '<textarea id="qs-text" class="qs-text" dir="auto" rows="5" placeholder="' + esc(t("qs.placeholder")) + '">' + esc(text) + "</textarea>" +
      '<div class="qs-tokens"><span class="token-label">' + esc(t("qs.variables")) + "</span>" + variableChips() + "</div>" +
      '<div id="qs-files-slot">' + filesHtml() + "</div>" +
      '<div class="qs-message-foot">' +
        '<div class="qs-attach" role="group" aria-label="' + esc(t("qs.attach")) + '">' +
          ["image", "video", "document", "audio"].map(function (kind) {
            return '<button type="button" class="button ghost small" data-action="qs-attach" data-kind="' + kind + '" data-keep-label>' + icon(kind === "document" ? "file" : kind) + esc(t("qs.attach." + kind)) + "</button>";
          }).join("") +
        "</div>" +
        '<span class="qs-meta"><span id="qs-count">' + esc(t("qs.chars", { count: num(text.length) })) + '</span><span id="qs-save-state"></span></span>' +
      "</div></section>";
  }

  // ----- Rendering: More options -----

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
      '<span class="qs-hint">' + esc(t("qs.pace.hint." + pace)) + "</span></div>";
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
        }).join("") + "</select></label>" +
        (YAJES.schedule ? YAJES.schedule.zoneSelectHtml("qs-zone", qs.timeZone) : "") + "</div>" : "") +
      "</div>";
  }

  function accountsBlock() {
    var info = qs.info;
    if (!info) return '<span class="qs-hint">' + esc(t("launch.loading")) + "</span>";
    var accounts = Array.isArray(info.accounts) ? info.accounts : [];
    if (!accounts.length) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(t("qs.noAccounts")) + '</span><button type="button" class="button secondary small" data-route="accounts">' + icon("plus") + esc(t("qs.addAccount")) + "</button></div>";
    }
    var selected = qs.selected || [];
    if (!info.multiAccount || accounts.length === 1) {
      var primary = accounts.filter(function (item) { return item.primary; })[0] || accounts[0];
      return '<div class="qs-field"><span class="qs-label">' + esc(t("qs.from")) + '</span><span class="qs-hint">' + esc(t("qs.sendsFrom", { name: primary.name || t("launch.unnamedAccount") })) + "</span></div>";
    }
    // 1.0.23: each sender with its live status, number and what it may still send today; refreshed live.
    var live = window.YAJES.accounts;
    // 1.0.28: search (6+ numbers) and Select all / Clear (shared pickers in audience-picker.js).
    var pk = window.YAJES.pickers;
    if (pk) pk.register("qs-accounts", function (values, on) {
      var list = (qs.selected || []).filter(function (id) { return values.indexOf(id) < 0; });
      if (on) list = list.concat(values);
      qs.selected = list;
      paintAdvanced();
      paintFooter();
    });
    var picked = accounts.filter(function (item) { return selected.indexOf(item.sessionId) >= 0; }).length;
    return '<div class="qs-field p0-senders-field"><span class="qs-label">' + esc(t("qs.from")) + "</span>" + (pk ? pk.toolbar("qs-accounts", { total: accounts.length, selected: picked }) : "") + '<div class="qs-accounts p0-senders">' + accounts.map(function (item) {
      var state = (live && live.find(item.id || item.sessionId)) || item;
      return '<label class="check-row"' + (pk ? pk.item("qs-accounts", [item.name, item.phone, item.number].filter(Boolean).join(" "), item.sessionId) : "") + '><input type="checkbox" data-qs-account="' + esc(item.sessionId) + '"' + (selected.indexOf(item.sessionId) >= 0 ? " checked" : "") + '><span dir="auto">' + esc(item.name || t("launch.unnamedAccount")) + "</span>" + (item.primary ? '<span class="badge default">' + esc(t("launch.primary")) + "</span>" : "") + (live ? live.statusHtml(state) : "") + "</label>";
    }).join("") + '</div><div class="p0-note">' + esc(t("acc.skipNote")) + "</div>" +
      (selected.length >= 2 ? '<label class="qs-inline"><span>' + esc(t("qs.switchEvery")) + '</span><input class="select qs-number" id="qs-switch" type="number" min="1" max="1000" step="1" dir="ltr" value="' + qs.switchEvery + '"><span class="muted">' + esc(t("qs.messagesUnit")) + "</span></label>" : "") +
      "</div>";
  }

  function defaultsLine() {
    // One quiet line that says what the defaults are, so nobody has to open More options to know.
    var bits = [];
    var info = qs.info || {};
    var accounts = Array.isArray(info.accounts) ? info.accounts : [];
    var chosen = accounts.filter(function (item) { return (qs.selected || []).indexOf(item.sessionId) >= 0; });
    if (chosen.length === 1) bits.push(t("qs.sendsFrom", { name: chosen[0].name || t("launch.unnamedAccount") }));
    else if (chosen.length > 1) bits.push(t("send20.accounts", { count: num(chosen.length) }));
    var pace = currentPace();
    bits.push(pace === "custom" ? t("qs.pace.custom") : t("pace." + (pace === "safe" ? "careful" : pace)));
    bits.push(qs.when === "later" ? t("qs.later") : t("qs.now"));
    var adv = app().advanced || {};
    if (adv.skipSent !== false) bits.push(t("send20.skipSentOn"));
    if (qs.safeMode) bits.push(t("qs.safeMode"));
    return bits.join(" · ");
  }

  // "Skip numbers already sent" (on by default): the same setting as Settings > Sending and the Safety Center.
  function skipSentRow() {
    var adv = app().advanced || {};
    var days = adv.skipSentDays === undefined ? 14 : adv.skipSentDays;
    return '<label class="check-row qs-check"><input type="checkbox" id="qs-skip-sent"' + (adv.skipSent !== false ? " checked" : "") + "><span><strong>" + esc(t("settings.skipSent")) + "</strong><small>" + esc(t("settings.skipSentDesc", { days: num(days) })) + "</small></span></label>";
  }

  function advancedBlock() {
    var others = otherVersions();
    var info = qs.info || {};
    // 1.0.23: with two or more accounts the sender checkboxes are shown above "More options", not folded inside.
    var manyAccounts = Array.isArray(info.accounts) && info.accounts.length > 1 && info.multiAccount;
    return (manyAccounts ? accountsBlock() : "") + '<details class="launch-advanced qs-advanced s20-more"' + (qs.advancedOpen ? " open" : "") + ' id="qs-advanced">' +
      "<summary>" + icon("chevron") + "<span>" + esc(t("qs.advanced")) + '</span><small class="s20-defaults" id="qs-defaults">' + esc(defaultsLine()) + "</small></summary>" +
      '<div class="launch-advanced-body s20-more-body">' +
        (manyAccounts ? "" : accountsBlock()) +
        paceBlock() +
        whenBlock() +
        '<label class="field"><span>' + esc(t("qs.name")) + '</span><input type="text" id="qs-name" dir="auto" maxlength="80" value="' + esc(qs.name) + '" placeholder="' + esc(info.defaultName || "") + '"></label>' +
        skipSentRow() +
        '<label class="check-row qs-check"><input type="checkbox" id="qs-safe"' + (qs.safeMode ? " checked" : "") + "><span><strong>" + esc(t("qs.safeMode")) + "</strong><small>" + esc(t("qs.safeModeHint")) + "</small></span></label>" +
        (others ? '<label class="check-row qs-check"><input type="checkbox" id="qs-rotate"' + (qs.rotateOthers ? " checked" : "") + "><span><strong>" + esc(t("qs.otherVersions", { count: num(others) })) + "</strong><small>" + esc(t("qs.otherVersionsHint")) + "</small></span></label>" : "") +
        '<div class="qs-actions"><button type="button" class="button ghost small" data-route="safety">' + icon("shield") + esc(t("send20.safetyCenter")) + "</button>" +
          '<button type="button" class="button ghost small" data-route="composer">' + icon("compose") + esc(t("qs.fullEditor")) + "</button></div>" +
      "</div></details>";
  }

  // ----- Rendering: Send -----

  function blockedReason() {
    if (boxUsed()) {
      if (qs.parsing || !qs.parsed) return t("paste.reading");
      if (!qs.parsed.count) return t("send20.needNumbers");
    } else if (!recipients()) {
      return t("send20.needNumbers");
    }
    if (!messageText().trim() && !attachments().length) return t("qs.needMessage");
    var info = qs.info;
    if (info && !(info.accounts || []).length) return t("qs.noAccounts");
    if (info && info.multiAccount && (info.accounts || []).length > 1 && !(qs.selected || []).length) return t("qs.needAccount");
    return "";
  }

  function waLine() {
    var wa = ui.whatsapp ? ui.whatsapp() : { connected: !!app().connected };
    if (wa.connected) return '<span class="s20-wa ok"><span class="status-dot connected"></span>' + esc(t("qs.waReady")) + "</span>";
    return '<span class="s20-wa"><span class="status-dot"></span>' + esc(t("send20.waLater")) + "</span>";
  }

  function runActive() {
    var info = qs.run.info;
    if (info && info.active) {
      var s = info.state || "";
      return s !== "finished" && s !== "stopped" && s !== "cancelled";
    }
    return !!app().running;
  }

  function footerHtml() {
    if (runActive()) {
      if (qs.run.info && qs.run.info.active && qs.run.info.kind !== "groups") {
        return '<div class="s20-go-row"><span class="s20-wa">' + icon("info") + esc(t("send20.sendingAbove")) + "</span></div>";
      }
      return '<div class="notice">' + icon("info") + "<span>" + esc(t("qs.running")) + '</span><button type="button" class="button secondary small" data-route="campaign-run">' + icon("play") + esc(t("qs.openRun")) + "</button></div>";
    }
    var total = recipients();
    var later = qs.when === "later";
    var blocked = qs.info ? blockedReason() : t("launch.loading");
    var label = later ? t("qs.schedule", { count: num(total) }) : (total === 1 ? t("send20.sendOne") : t("send20.send", { count: num(total) }));
    var canTest = !!(messageText().trim() || attachments().length);
    return '<div class="s20-go-row">' +
        '<button type="button" class="button primary qs-go s20-go-btn" data-action="qs-go"' + (blocked || qs.busy ? " disabled" : "") + ">" + icon(later ? "clock" : "send") + esc(qs.busy ? t("send20.starting") : label) + "</button>" +
        (YAJES.ux19 ? '<button type="button" class="button secondary qs-test" data-action="qs-test" data-keep-label title="' + esc(t("ux19.test")) + '"' + (!canTest ? " disabled" : "") + ">" + icon("message") + esc(t("ux19.testShort")) + "</button>" : "") +
        waLine() +
      "</div>" +
      (blocked && qs.info ? '<div class="qs-blocked">' + icon("alert") + "<span>" + esc(blocked) + "</span></div>" : '<div class="s20-shortcut muted">' + esc(t("send20.shortcut")) + "</div>");
  }

  // ----- Rendering: run in place -----

  function stateLabel(info) {
    var key = "run.state." + (info.state || "waiting");
    var text = t(key);
    return text === key ? t("run.state.running") : text;
  }

  function runCard() {
    var info = qs.run.info;
    if (!info || !info.active || info.kind === "groups") return "";
    var s = info.state || "waiting";
    var finished = s === "finished" || s === "stopped" || s === "cancelled";
    var total = Number(info.total) || 0;
    var sent = Number(info.sent) || 0, failed = Number(info.failed) || 0, skipped = Number(info.skipped) || 0;
    var remaining = Number(info.remaining) || Math.max(0, total - sent - failed - skipped);
    var pct = Math.max(0, Math.min(100, Number(info.percent) || 0));
    var sentPct = total ? (sent / total) * 100 : 0;
    var otherPct = total ? ((failed + skipped) / total) * 100 : 0;
    var waiting = s === "waiting" && info.connection && info.connection !== "connected" && info.connection !== "preparing";
    var line = "";
    if (s === "checking" && info.check) line = t("send20.checking", { done: num(info.check.done || 0), total: num(info.check.total || 0) });
    else if (waiting) line = t(info.connection === "signin" ? "run.wa.signinHint" : "run.wa.connectingHint");
    else if (info.current && !finished) line = t("send20.now", { who: info.current.name || info.current.target || "" });
    else if (!finished && info.eta >= 0) line = t("run.eta", { time: duration(info.eta) });
    var stats = '<div class="s20-run-stats">' +
      '<span class="s20-stat ok"><strong>' + esc(num(sent)) + "</strong><small>" + esc(t("run.sent")) + "</small></span>" +
      '<span class="s20-stat' + (failed ? " bad" : "") + '"><strong>' + esc(num(failed)) + "</strong><small>" + esc(t("run.failed")) + "</small></span>" +
      '<span class="s20-stat"><strong>' + esc(num(skipped)) + "</strong><small>" + esc(t("run.skipped")) + "</small></span>" +
      (finished ? "" : '<span class="s20-stat"><strong>' + esc(num(remaining)) + "</strong><small>" + esc(t("run.remaining")) + "</small></span>") +
      (info.delivered != null ? '<span class="s20-stat"><strong>' + esc(num(info.delivered || 0)) + "</strong><small>" + esc(t("send20.delivered")) + "</small></span>" : "") +
    "</div>";
    var buttons = "";
    if (!finished) {
      if (s === "running") buttons += '<button type="button" class="button secondary small" data-action="qs-run-pause" data-keep-label>' + icon("pause") + esc(t("run.pause")) + "</button>";
      if (s === "paused") buttons += '<button type="button" class="button secondary small" data-action="qs-run-resume" data-keep-label>' + icon("play") + esc(t("run.resume")) + "</button>";
      if (s === "checking") buttons += '<button type="button" class="button secondary small" data-action="qs-run-skip-check" data-keep-label>' + icon("play") + esc(t("rel14.skipCheck")) + "</button>";
      if (waiting) buttons += '<button type="button" class="button secondary small" data-action="qs-run-show" data-keep-label>' + icon("qr") + esc(t("run.showWhatsapp")) + "</button>";
      if (s !== "stopping") buttons += '<button type="button" class="button ghost small danger-text" data-action="qs-run-stop" data-keep-label>' + icon("x") + esc(t("run.stop")) + "</button>";
    } else {
      if (failed || s === "stopped") buttons += '<button type="button" class="button secondary small" data-action="qs-run-retry" data-keep-label' + (qs.run.retrying ? " disabled" : "") + ">" + icon("refresh") + esc(t("send20.retry")) + "</button>";
      buttons += '<button type="button" class="button ghost small" data-action="qs-run-details" data-keep-label>' + icon("doc") + esc(t("send20.details")) + "</button>";
      buttons += '<button type="button" class="button ghost small" data-action="qs-run-done" data-keep-label>' + icon("check") + esc(t("send20.done")) + "</button>";
    }
    var title = finished
      ? t(s === "finished" ? "send20.finished" : s === "cancelled" ? "run.cancelled" : "send20.stopped", { sent: num(sent), total: num(total) })
      : stateLabel(info) + " · " + t("send20.progress", { done: num(Number(info.done) || 0), total: num(total) });
    return '<section class="card s20-run ' + (finished ? "done" : "live") + '" id="qs-run" aria-live="polite">' +
      '<div class="s20-run-head"><div class="s20-title">' + icon(finished ? (failed ? "alert" : "check") : "campaigns") + '<span dir="auto">' + esc(title) + "</span></div>" +
        '<div class="s20-run-actions">' + buttons + "</div></div>" +
      (finished ? "" : '<div class="cr-bar s20-bar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="' + pct + '"><span class="cr-bar-sent" style="width:' + sentPct.toFixed(2) + '%"></span><span class="cr-bar-other" style="width:' + otherPct.toFixed(2) + '%"></span></div>') +
      stats +
      (line ? '<div class="s20-run-line muted" dir="auto">' + esc(line) + "</div>" : "") +
      (info.problem ? '<div class="notice warning">' + icon("alert") + '<span dir="auto">' + esc(info.problem) + "</span></div>" : "") +
    "</section>";
  }

  function loadRun() {
    if (qs.run.loading) return;
    qs.run.loading = true;
    ui.bridge.send("campaign-run.state", {}, 15000).then(function (data) {
      qs.run.loading = false;
      qs.run.loaded = true;
      var info = data && data.run;
      qs.run.info = info && info.active ? info : null;
      if (isActive()) { paintRun(); paintFooter(); }
    }).catch(function () {
      qs.run.loading = false;
      qs.run.loaded = true;
    });
  }

  function onRunMessage(event) {
    var message = event && event.detail;
    if (!message) return;
    var info = message.run || { active: false };
    qs.run.info = info.active ? info : null;
    qs.run.loaded = true;
    if (isActive()) { paintRun(); paintFooter(); }
  }

  function closeRun(after) {
    if (qs.run.closing) return Promise.resolve();
    qs.run.closing = true;
    return ui.bridge.send("campaign-run.close", {}).then(function () {
      qs.run.closing = false;
      qs.run.info = null;
      qs.run.mine = false;
      if (isActive()) { paintRun(); paintFooter(); }
      if (typeof after === "function") after();
    }).catch(function (error) {
      qs.run.closing = false;
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  // Failed and never reached recipients go back into the box; the review then shows them and Start sends again.
  // Sent ones, "not on WhatsApp", the block list and interrupted sends are never sent again.
  function retryNotSent() {
    if (qs.run.retrying) return;
    qs.run.retrying = true;
    paintRun();
    ui.bridge.send("campaign-run.not-sent", {}, 30000).then(function (data) {
      qs.run.retrying = false;
      var list = Array.isArray(data && data.targets) ? data.targets : [];
      if (!list.length) {
        paintRun();
        ui.toast(t("send20.retryNone"), "info");
        return;
      }
      var text = list.map(function (item) {
        var target = String(item.target || "");
        var name = String(item.name || "").replace(/[\r\n]+/g, " ").trim();
        if (/^[\d\s+\-().]+$/.test(name)) name = "";
        return (target.indexOf("@") < 0 && target.charAt(0) !== "+" ? "+" : "") + target + (name ? " " + name : "");
      }).join("\n");
      closeRun(function () {
        // The review opens by itself once the numbers are read: one more click (Start) sends again.
        qs.goAfterParse = true;
        setBox(text, false);
        qs.contactsOpen = false;
        if (isActive()) ui.render();
        ui.toast(list.length === 1 ? t("send20.retryReadyOne") : t("send20.retryReady", { count: num(list.length) }), "success");
      });
    }).catch(function (error) {
      qs.run.retrying = false;
      paintRun();
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  // ----- 1.0.21: preview, now / later, clean -----

  function firstRecipient() {
    var p = qs.parsed;
    if (boxUsed() && p && p.numbers.length) return { name: String(p.numbers[0].name || ""), number: String(p.numbers[0].number || "") };
    return { name: "", number: "" };
  }

  function previewWho() {
    var who = firstRecipient();
    if (!who.number) return "";
    var formatted = YAJES.pasteNumbers && YAJES.pasteNumbers.format ? YAJES.pasteNumbers.format(who.number) : who.number;
    return (who.name ? '<span dir="auto">' + esc(who.name) + "</span> · " : "") + '<bdi dir="ltr">' + esc(formatted) + "</bdi>";
  }

  function previewBubble() {
    var text = messageText();
    var files = attachments();
    if (!text.trim() && !files.length) return '<span class="x21-wa-empty">' + esc(t("x21.previewEmpty")) + "</span>";
    var variables = YAJES.messageVariables;
    var who = firstRecipient();
    var arabic = app().language === "ar";
    var filled = text;
    try {
      if (variables && typeof variables.fill === "function") {
        filled = variables.fill(text, { name: who.name, number: who.number, params: [], now: new Date(), random: function () { return 1234; },
          sample: function (kind, isArabic) {
            if ((kind === "FullName" || kind === "FirstName") && !who.name) return isArabic || arabic ? "أحمد" : "Ahmed";
            if (kind === "Phone" && !who.number) return "+966551234567";
            if (kind === "City") return isArabic || arabic ? "الرياض" : "Riyadh";
            return undefined;
          } });
      }
    } catch (error) { filled = text; }
    var body = typeof ui.formatWhatsApp === "function" ? ui.formatWhatsApp(filled) : esc(filled).replace(/\n/g, "<br>");
    var clip = files.length ? '<div class="x21-wa-files">' + files.map(function (item) { return '<span class="x21-wa-file">' + icon(item.kind === "image" ? "image" : item.kind === "video" ? "video" : item.kind === "audio" ? "audio" : "file") + '<bdi dir="auto">' + esc(item.name || "") + "</bdi></span>"; }).join("") + "</div>" : "";
    var now = new Date();
    var time = (now.getHours() < 10 ? "0" : "") + now.getHours() + ":" + (now.getMinutes() < 10 ? "0" : "") + now.getMinutes();
    return clip + (text.trim() ? '<div class="x21-wa-text" dir="auto">' + body + "</div>" : "") + '<span class="x21-wa-time" dir="ltr">' + esc(time) + " ✓✓</span>";
  }

  function paintPreview() {
    var bubble = document.getElementById("qs-wa-bubble");
    if (bubble) bubble.innerHTML = previewBubble();
    var who = document.getElementById("qs-wa-who");
    if (who) who.innerHTML = previewWho();
  }

  function whenDock() {
    var later = qs.when === "later";
    return '<div class="x21-when"><span class="x21-when-label">' + icon("clock") + esc(t("x21.when")) + "</span>" +
      '<div class="segmented" role="radiogroup" aria-label="' + esc(t("x21.when")) + '">' +
        '<button type="button" role="radio" aria-checked="' + !later + '" class="' + (later ? "" : "active") + '" data-action="qs-when" data-value="now">' + esc(t("x21.now")) + "</button>" +
        '<button type="button" role="radio" aria-checked="' + later + '" class="' + (later ? "active" : "") + '" data-action="qs-when" data-value="later">' + esc(t("x21.later")) + "</button>" +
      "</div></div>";
  }

  function paintWhen() {
    var slot = document.getElementById("qs-when-slot");
    if (slot) slot.innerHTML = whenDock();
  }

  // One click: drop repeated and unreadable lines. With the whole list read back (up to 60 numbers) the box is
  // rewritten as one clean number per line (with its name); longer lists only lose repeated and empty lines.
  function cleanBox() {
    if (!boxUsed()) return;
    var p = qs.parsed;
    var text;
    if (p && p.numbers.length && p.numbers.length >= p.count) {
      text = p.numbers.map(function (item) {
        var formatted = YAJES.pasteNumbers && YAJES.pasteNumbers.format ? YAJES.pasteNumbers.format(item.number || "") : (item.number || "");
        return (formatted + " " + String(item.name || "")).trim();
      }).join("\n");
    } else {
      var seen = {};
      text = qs.box.split(/\r?\n/).map(function (line) { return line.trim(); }).filter(function (line) {
        if (!line || seen[line]) return false;
        seen[line] = true;
        return true;
      }).join("\n");
    }
    var removed = (p ? (p.duplicates || 0) + (p.invalid || 0) : 0);
    setBox(text, false);
    ui.toast(removed ? t("x21.cleaned", { count: num(removed) }) : t("x21.cleanNone"), removed ? "success" : "info");
  }

  // Drop a file or text on the page: text goes into the box; .txt / .csv / .vcf / .json are read here, any other
  // file (Excel) opens Import file, which reads it in the app.
  function onDrop(event) {
    if (!isActive()) return;
    var data = event.dataTransfer;
    if (!data) return;
    event.preventDefault();
    var page = document.querySelector("[data-page='" + ROUTE + "']");
    if (page) page.classList.remove("x21-dragging");
    var file = data.files && data.files[0];
    var add = function (text) { if (String(text || "").trim()) setBox(boxUsed() ? qs.box.replace(/\s+$/, "") + "\n" + text : String(text), false); };
    if (file) {
      if (/\.(txt|csv|vcf|json|tsv)$/i.test(file.name || "") && file.size < 20 * 1024 * 1024 && typeof FileReader !== "undefined") {
        var reader = new FileReader();
        reader.onload = function () { add(String(reader.result || "")); ui.toast(t("send20.fileLoaded", { count: "…", name: file.name }).replace("… ", ""), "success"); };
        reader.readAsText(file);
      } else {
        ui.toast(t("x21.dropExcel"), "info");
        importFile();
      }
      return;
    }
    add(data.getData("text/plain") || "");
  }

  // The clipboard's text joins the numbers already in the box (unless the box already has it, e.g. filled on open).
  function addClipboard(text) {
    if (boxUsed() && qs.box.indexOf(String(text).trim()) >= 0) return;
    setBox(boxUsed() ? qs.box.replace(/\s+$/, "") + "\n" + text : text, true);
  }

  // Ctrl+V anywhere on the page (not inside a field) puts the clipboard's numbers in the box.
  function onGlobalPaste(event) {
    if (!isActive() || !(event.ctrlKey || event.metaKey) || String(event.key).toLowerCase() !== "v") return;
    var target = event.target;
    if (target && (target.closest && target.closest("input, textarea, select, [contenteditable=true], .modal"))) return;
    event.preventDefault();
    ui.bridge.send("numbers.clipboard", {}, 15000).then(function (data) {
      var text = data && typeof data.text === "string" ? data.text : "";
      if (!text.trim()) { ui.toast(t("x21.clipEmpty"), "info"); return; }
      addClipboard(text);
      var area = document.getElementById("qs-numbers");
      if (area) area.focus();
    }).catch(function () { });
  }
  document.addEventListener("keydown", onGlobalPaste);
  document.addEventListener("dragover", function (event) {
    if (!isActive()) return;
    event.preventDefault();
    var page = document.querySelector("[data-page='" + ROUTE + "']");
    if (page) page.classList.add("x21-dragging");
  });
  document.addEventListener("dragleave", function (event) {
    if (event.relatedTarget) return;
    var page = document.querySelector("[data-page='" + ROUTE + "']");
    if (page) page.classList.remove("x21-dragging");
  });
  document.addEventListener("drop", onDrop);

  // ----- Page -----

  function render() {
    if (!qs.info) loadInfo();
    loadTemplates();
    if (!qs.run.loaded) loadRun();
    if (boxUsed() && !qs.parsed && !qs.parsing) parseBox(0);
    setTimeout(tryClipboard, 0);
    // 1.0.21: two columns. Numbers and message on the main side; the live WhatsApp preview and the send dock
    // (now / later, Send, Test to me, More options) beside them. Same cards, ids and actions as 1.0.20.
    return '<div class="page qs-page s20-page x21-send" data-page="' + ROUTE + '">' +
      '<h1 class="sr-only">' + esc(t("qs.title")) + "</h1>" +
      '<div id="qs-run-slot">' + runCard() + "</div>" +
      '<div class="x21-send-grid">' +
        '<div class="x21-send-main">' + toCard() + messageCard() + "</div>" +
        '<aside class="x21-send-side">' +
          '<section class="card x21-wa" aria-label="' + esc(t("x21.preview")) + '"><div class="x21-wa-head">' + icon("message") + "<span>" + esc(t("x21.preview")) + '</span><span class="x21-wa-who" id="qs-wa-who">' + previewWho() + "</span></div>" +
            '<div class="x21-wa-body"><div class="x21-wa-bubble" id="qs-wa-bubble">' + previewBubble() + "</div></div></section>" +
          '<section class="card qs-card s20-send x21-dock">' +
            '<div id="qs-when-slot">' + whenDock() + "</div>" +
            '<div class="qs-footer s20-footer" id="qs-footer">' + footerHtml() + "</div>" +
            '<div id="qs-advanced-slot">' + advancedBlock() + "</div>" +
          "</section>" +
        "</aside>" +
      "</div></div>";
  }

  function paintRun() {
    var slot = document.getElementById("qs-run-slot");
    if (slot) slot.innerHTML = runCard();
  }

  function paintAdvanced() {
    var slot = document.getElementById("qs-advanced-slot");
    if (!slot) return;
    var advanced = document.getElementById("qs-advanced");
    if (advanced) qs.advancedOpen = advanced.open;
    slot.innerHTML = advancedBlock();
  }

  function paintDefaults() {
    var line = document.getElementById("qs-defaults");
    if (line) line.textContent = defaultsLine();
  }

  function paintFooter() {
    var footer = document.getElementById("qs-footer");
    if (footer) footer.innerHTML = footerHtml();
  }

  function paintNumbers() {
    var badge = document.getElementById("qs-to-badge");
    if (badge) badge.innerHTML = countBadge();
    var status = document.getElementById("qs-num-status");
    if (status) status.innerHTML = numbersStatus();
    var preview = document.getElementById("qs-preview");
    if (preview) preview.innerHTML = previewHtml();
    var clip = document.getElementById("qs-clip");
    if (clip) clip.hidden = !(qs.fromClipboard && boxUsed());
    var actions = document.querySelector("#qs-to .s20-to-actions");
    if (actions) {
      actions.innerHTML = '<button type="button" class="button secondary small" data-action="qs-import" data-keep-label' + (qs.importing ? " disabled" : "") + ">" + icon("upload") + esc(t("qs.import")) + "</button>" +
        (boxUsed() ? '<button type="button" class="button ghost small" data-action="qs-clean" data-keep-label>' + icon("check") + esc(t("x21.clean")) + "</button>" : "") +
          '<button type="button" class="button ghost small" data-action="qs-paste" data-keep-label>' + icon("paste") + esc(t("x21.paste")) + "</button>" +
          (boxUsed() ? '<button type="button" class="button ghost small" data-action="qs-box-clear" data-keep-label>' + icon("x") + esc(t("paste.clear")) + "</button>" : "");
    }
    paintContacts();
    paintFooter();
    paintPreview();
  }

  function paintContacts() {
    var slot = document.getElementById("qs-contacts-slot");
    if (!slot) return;
    slot.innerHTML = contactsBlock();
  }

  function paintFiles() {
    var slot = document.getElementById("qs-files-slot");
    if (slot) slot.innerHTML = filesHtml();
    paintPreview();
  }

  // Called by app.js instead of a full redraw when the app's state changes, so typing is never interrupted.
  function onState() {
    if (qs.draft !== null) {
      var messages = app().messages && app().messages[AUDIENCE];
      if (messages) messages[0] = qs.draft;
    }
    if (!isActive()) return;
    var badge = document.getElementById("qs-to-badge");
    if (badge) badge.innerHTML = countBadge();
    if (!boxUsed()) paintContacts();
    paintFiles();
    var box = document.getElementById("qs-text");
    if (box && document.activeElement !== box && !qs.saveTimer && box.value !== messageText()) {
      box.value = messageText();
      updateCount();
    }
    if (!app().running && qs.run.info && !qs.run.loading && runActive()) loadRun();
    paintDefaults();
    paintFooter();
  }

  // ----- Binding -----

  function bind() {
    var box = document.getElementById("qs-text");
    if (box) {
      box.addEventListener("input", function () { queueSave(box.value); updateCount(); paintPreview(); });
      box.addEventListener("blur", function () { if (qs.saveTimer) flushSave().catch(function () {}); });
      box.addEventListener("keydown", function (event) {
        if ((event.ctrlKey || event.metaKey) && event.key === "Enter") { event.preventDefault(); go(); }
      });
    }
    var numbers = document.getElementById("qs-numbers");
    if (numbers) {
      numbers.addEventListener("input", function () {
        qs.box = numbers.value;
        qs.fromClipboard = false;
        storeBox();
        parseBox(250);
      });
      numbers.addEventListener("paste", function () {
        setTimeout(function () { qs.box = numbers.value; qs.fromClipboard = false; storeBox(); parseBox(0); }, 0);
      });
      numbers.addEventListener("keydown", function (event) {
        if ((event.ctrlKey || event.metaKey) && event.key === "Enter") { event.preventDefault(); go(); }
      });
    }
    var page = document.querySelector("[data-page='" + ROUTE + "']");
    if (!page) return;
    if (picker()) picker().bind(page, ROUTE, function () { if (isActive()) { paintContacts(); paintNumbers(); } });
    page.addEventListener("toggle", function (event) {
      if (event.target && event.target.id === "qs-contacts" && boxUsed()) qs.contactsOpen = event.target.open;
      if (event.target && event.target.id === "qs-advanced") qs.advancedOpen = event.target.open;
    }, true);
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
        paintAdvanced();
        paintFooter();
        return;
      }
      switch (target.id) {
        case "qs-at": qs.at = target.value; break;
        case "qs-repeat": qs.repeat = target.value; break;
        case "qs-zone": qs.timeZone = target.value; break;
        case "qs-safe": qs.safeMode = target.checked; break;
        case "qs-rotate": qs.rotateOthers = target.checked; break;
        case "qs-skip-sent": {
          var enabled = target.checked;
          ui.bridge.send("save-skip-sent", { enabled: enabled }).then(function (data) {
            var adv = app().advanced;
            if (adv && data) { adv.skipSent = data.skipSent !== false; if (data.skipSentDays !== undefined) adv.skipSentDays = data.skipSentDays; }
            paintDefaults();
          }).catch(function (error) {
            target.checked = !enabled;
            ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
          break;
        }
        case "qs-switch": {
          var value = Math.trunc(Number(ui.latinDigits ? ui.latinDigits(target.value) : target.value));
          qs.switchEvery = isFinite(value) ? Math.max(1, Math.min(1000, value)) : 10;
          target.value = qs.switchEvery;
          break;
        }
        default: return;
      }
      paintDefaults();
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
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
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
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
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
    if (qs.busy || !qs.info || blockedReason() || runActive()) return;
    var later = qs.when === "later";
    if (later) {
      var at = new Date(qs.at);
      if (!qs.at || isNaN(at.getTime()) || at.getTime() <= Date.now()) {
        qs.advancedOpen = true;
        paintAdvanced();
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
      repeat: later ? qs.repeat : "once",
      timeZone: later ? qs.timeZone || "" : "",
      // 1.0.20: progress stays on this page.
      stay: ROUTE
    };
    var recipientsValue = recipientsPayload();
    if (recipientsValue) payload.recipients = recipientsValue;
    // The text and pace are saved first, then the one review (who gets it, who is skipped, how long); Start is there.
    var pending = qs.saveTimer ? flushSave() : (qs.savePending || Promise.resolve());
    Promise.resolve(pending).catch(function () {}).then(savePaceIfChanged).catch(function () {}).then(function () {
      if (YAJES.ux19) YAJES.ux19.review(payload, { later: later, at: payload.at, onStart: function () { launch(payload); } });
      else launch(payload);
    });
  }

  function launch(payload) {
    if (qs.busy || runActive()) return;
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
        paintAdvanced();
        paintFooter();
      } else {
        if (ui.logActivity) ui.logActivity("campaignLaunched");
        qs.run.mine = true;
        // The numbers went to this run; the box is emptied so the same list is not sent twice by a second click.
        // "Send again to the ones not sent" puts back only the ones that did not get it.
        var startedWith = recipients();
        setBox("", false);
        qs.run.info = { active: true, state: "waiting", kind: "contacts", total: startedWith, done: 0, sent: 0, failed: 0, skipped: 0, remaining: startedWith, percent: 0, connection: "connecting", eta: -1 };
        paintRun();
        paintFooter();
        var slot = document.getElementById("qs-run-slot");
        if (slot && slot.scrollIntoView) slot.scrollIntoView({ block: "nearest" });
      }
    }).catch(function (error) {
      qs.busy = false;
      paintFooter();
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function runCommand(type) {
    return ui.bridge.send(type, {}).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
      throw error;
    });
  }

  window.addEventListener("yajes:campaign-run", onRunMessage);
  window.addEventListener("yajes:connection", function () {
    if (isActive()) paintFooter();
  });

  YAJES.registerToolPage(ROUTE, {
    titleKey: "qs.title",
    render: render,
    bind: bind,
    onState: onState,
    actions: {
      "qs-insert": function (element) { insertAtCaret(element.getAttribute("data-token") || ""); },
      "qs-attach": function (element) { attach(element.getAttribute("data-kind") || "document"); },
      "qs-remove-file": function (element) { removeFile(element.getAttribute("data-id") || ""); },
      "qs-import": function () { importFile(); },
      "qs-box-clear": function () {
        setBox("", false);
        var area = document.getElementById("qs-numbers");
        if (area) area.focus();
      },
      "qs-pace": function (element) {
        var value = element.getAttribute("data-value");
        if (PACE_ORDER.indexOf(value) < 0 && value !== "custom") return;
        qs.pace = value;
        if (value !== "custom") savePrefs({ pace: value });
        paintAdvanced();
      },
      "qs-clean": function () { cleanBox(); },
      "qs-paste": function () {
        ui.bridge.send("numbers.clipboard", {}, 15000).then(function (data) {
          var text = data && typeof data.text === "string" ? data.text : "";
          if (!text.trim()) { ui.toast(t("x21.clipEmpty"), "info"); return; }
          addClipboard(text);
        }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
      },
      "qs-when": function (element) {
        qs.when = element.getAttribute("data-value") === "later" ? "later" : "now";
        // The day and time are under More options; open it so they show.
        paintWhen();
        paintAdvanced();
        paintFooter();
        if (qs.when === "later") {
          var details = document.getElementById("qs-advanced");
          if (details) { details.open = true; qs.advancedOpen = true; }
          var input = document.getElementById("qs-at");
          if (input) input.focus();
        }
      },
      "qs-go": function () { go(); },
      "qs-test": function (element) {
        if (!YAJES.ux19) return;
        var request = { audience: AUDIENCE, variant: 0 };
        var recipientsValue = recipientsPayload();
        if (recipientsValue) request.recipients = recipientsValue;
        YAJES.ux19.test(request, element, function () { return qs.saveTimer ? flushSave() : (qs.savePending || null); });
      },
      "qs-run-pause": function () { runCommand("campaign-run.pause").catch(function () { }); },
      "qs-run-resume": function () { runCommand("campaign-run.resume").catch(function () { }); },
      "qs-run-skip-check": function () { runCommand("campaign-run.skip-check").catch(function () { }); },
      "qs-run-show": function () { runCommand("campaign-run.show-whatsapp").catch(function () { }); },
      "qs-run-stop": function () {
        var s = (qs.run.info && qs.run.info.state) || "";
        var waiting = s === "waiting" || s === "checking";
        ui.confirmAction(t(waiting ? "run.cancelTitle" : "run.stopTitle"), t(waiting ? "run.cancelBody" : "run.stopBody"), t("run.stopConfirm"), function () {
          ui.bridge.send("campaign-run.stop", {}).then(function (data) {
            if (data && data.cancelled) {
              qs.run.info = null;
              paintRun();
              paintFooter();
              ui.toast(t("run.cancelled"), "info");
            }
          }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
        });
      },
      "qs-run-retry": function () { retryNotSent(); },
      "qs-run-details": function () { ui.navigate("campaign-run"); },
      "qs-run-done": function () {
        closeRun(function () {
          setBox("", false);
          var area = document.getElementById("qs-numbers");
          if (area) area.focus();
        });
      }
    }
  });
})();
