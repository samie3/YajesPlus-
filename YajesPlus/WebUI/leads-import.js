// 1.0.24 (P1): Google Maps leads -> contacts, with a preview. YAJES.leadsImport.open({ filter } | { jobId }) asks the
// app to plan the import (leads-import.preview: E.164 dedup, new / already there / name conflict / not a phone / twice
// in the results), lets the user choose per conflict and name an Audience list, then commits (leads-import.commit) with
// live progress (host event "leads-import") and a results summary. YAJES.leadsImport.history() lists past imports.
(function () {
  "use strict";
  var YAJES = window.YAJES || {};
  var ui = YAJES.ui;
  if (!ui) return;
  var t = ui.t, esc = ui.esc, num = ui.num;
  var st = { preview: null, choices: {}, busy: false };

  function body() { return document.getElementById("modal-body"); }

  // Plain language, one screen: one line of what will happen, the name differences folded away (saved names kept
  // unless the user picks otherwise), one switch for "also make a list". Owner, 1.0.24: no jargon, fewest clicks.
  function previewHtml(p) {
    var conflicts = p.conflictRows || [];
    var skipped = (p.invalid || 0) + (p.duplicates || 0);
    var lines = [];
    lines.push('<li class="li-good">' + ui.icon("check") + "<span>" + esc(p.added ? t("li.new", { count: num(p.added) }) : t("li.noneNew")) + "</span></li>");
    if (p.same) lines.push("<li>" + ui.icon("info") + "<span>" + esc(t("li.same", { count: num(p.same) })) + "</span></li>");
    if (skipped) lines.push("<li>" + ui.icon("info") + "<span>" + esc(t("li.skipped", { count: num(skipped) })) + "</span></li>");
    if (p.landlines) lines.push("<li>" + ui.icon("info") + "<span>" + esc(t("li.landlines", { count: num(p.landlines) })) + "</span></li>");
    return '<ul class="li-lines">' + lines.join("") + "</ul>" +
      (conflicts.length ? '<details class="li-conf-box"><summary>' + esc(t("li.conflicts", { count: num(p.conflicts) })) + "</summary>" +
        '<div class="li-conf-all"><button type="button" class="button ghost small" data-li-all="saved">' + esc(t("li.keepAll")) + "</button>" +
        '<button type="button" class="button ghost small" data-li-all="imported">' + esc(t("li.useAll")) + "</button></div>" +
        '<div class="li-conf" role="list">' + conflicts.map(function (r) {
          var pick = st.choices[r.e164] || "saved";
          return '<div class="li-conf-row" role="listitem"><span class="li-conf-num" dir="ltr">+' + esc(r.e164) + "</span>" +
            '<label class="li-opt"><input type="radio" name="li-' + esc(r.e164) + '" data-li-choice="' + esc(r.e164) + '" value="saved"' + (pick === "saved" ? " checked" : "") + "><bdi>" + esc(r.existingName) + "</bdi></label>" +
            '<label class="li-opt"><input type="radio" name="li-' + esc(r.e164) + '" data-li-choice="' + esc(r.e164) + '" value="imported"' + (pick === "imported" ? " checked" : "") + "><bdi>" + esc(r.name) + "</bdi></label></div>";
        }).join("") + "</div></details>" : "") +
      '<label class="li-list"><input type="checkbox" id="li-list-on" checked><span>' + esc(t("li.saveList")) + '</span></label>' +
      '<input id="li-list-name" class="li-list-name" type="text" dir="auto" maxlength="60" value="' + esc(p.suggestedList || "") + '" aria-label="' + esc(t("li.listName")) + '">' +
      '<div class="li-progress" id="li-progress" hidden><div class="li-bar"><span id="li-bar" style="width:0%"></span></div><small id="li-progress-text"></small></div>';
  }

  function resultHtml(r) {
    var lines = ['<li class="li-good">' + ui.icon("check") + "<span>" + esc(r.addedToList ? t("li.rAdded", { count: num(r.addedToList) }) : t("li.rNone")) + "</span></li>"];
    if (r.updated) lines.push("<li>" + ui.icon("info") + "<span>" + esc(t("li.rUpdated", { count: num(r.updated) })) + "</span></li>");
    if (r.listName) lines.push("<li>" + ui.icon("check") + "<span>" + esc(t("li.rList", { name: r.listName })) + "</span></li>");
    return '<ul class="li-lines" role="status">' + lines.join("") + "</ul>";
  }

  function bind() {
    var root = body();
    if (!root) return;
    root.addEventListener("change", function (event) {
      var input = event.target;
      if (input && input.hasAttribute("data-li-choice")) st.choices[input.getAttribute("data-li-choice")] = input.value;
      if (input && input.id === "li-list-on") { var n = document.getElementById("li-list-name"); if (n) n.disabled = !input.checked; }
    });
    root.addEventListener("click", function (event) {
      var all = event.target.closest && event.target.closest("[data-li-all]");
      if (!all) return;
      var value = all.getAttribute("data-li-all");
      (st.preview.conflictRows || []).forEach(function (r) { st.choices[r.e164] = value; });
      root.querySelectorAll("[data-li-choice]").forEach(function (input) { input.checked = input.value === value; });
    });
  }

  function onProgress(event) {
    var m = event.detail || {};
    var bar = document.getElementById("li-bar");
    var text = document.getElementById("li-progress-text");
    if (!bar || !m.total) return;
    var pct = Math.min(100, Math.round((m.done / m.total) * 100));
    bar.style.width = pct + "%";
    if (text) text.textContent = t("li.progress", { done: num(m.done), total: num(m.total) });
  }
  window.addEventListener("yajes:leads-import", onProgress);

  function commit() {
    if (st.busy || !st.preview) return false;
    var on = document.getElementById("li-list-on");
    var nameInput = document.getElementById("li-list-name");
    var list = on && on.checked && nameInput ? String(nameInput.value || "").trim() : "";
    if (on && on.checked && !list) { ui.toast(t("li.listNameRequired"), "warning"); if (nameInput) nameInput.focus(); return false; }
    st.busy = true;
    var progress = document.getElementById("li-progress");
    if (progress) progress.hidden = false;
    document.querySelectorAll("#modal-layer .modal-actions .button").forEach(function (b) { b.disabled = true; });
    var choices = {};
    Object.keys(st.choices).forEach(function (k) { choices[k] = st.choices[k]; });
    ui.bridge.send("leads-import.commit", { id: st.preview.id, choices: choices, useImported: false, list: list }, 600000).then(function (r) {
      st.busy = false;
      ui.logActivity && ui.logActivity("leadsImported");
      var picker = YAJES.audiencePicker;
      if (picker && typeof picker.reload === "function") picker.reload();
      showResult(r || {});
    }).catch(function (error) {
      st.busy = false;
      document.querySelectorAll("#modal-layer .modal-actions .button").forEach(function (b) { b.disabled = false; });
      if (progress) progress.hidden = true;
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
    return false;
  }

  function showResult(r) {
    var actions = [{ label: t("li.history"), kind: "ghost", onClick: function () { history(); return false; } }];
    if (r.listId) {
      actions.push({ label: t("li.campaign"), kind: "primary", onClick: function () {
        var selection = { mode: "pick", lists: [r.listId], add: [], remove: [] };
        ui.bridge.send("audience.last-save", { kind: "contacts", selection: selection }).catch(function () { });
        var picker = YAJES.audiencePicker;
        if (picker && typeof picker.select === "function") picker.select(selection);
        if (typeof ui.openLaunch === "function") ui.openLaunch("contacts"); else ui.navigate("campaigns");
      } });
    }
    actions.push({ label: t("common.close"), kind: r.listId ? "secondary" : "primary" });
    ui.showModal(t("li.doneTitle"), "", actions);
    var root = body();
    if (root) root.innerHTML = resultHtml(r);
  }

  function open(source) {
    if (st.busy) return;
    var payload = source && source.jobId ? { jobId: source.jobId } : { filter: (source && source.filter) || {}, label: (source && source.label) || "" };
    ui.bridge.send("leads-import.preview", payload, 180000).then(function (p) {
      st.preview = p; st.choices = {};
      ui.showModal(t("li.title"), "", [
        { label: t("modal.cancel") },
        { label: t("li.import"), kind: "primary", onClick: commit }
      ]);
      var root = body();
      if (root) { root.innerHTML = previewHtml(p); bind(); }
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  function history() {
    ui.bridge.send("leads-import.history", {}, 30000).then(function (data) {
      var rows = (data && data.imports) || [];
      ui.showModal(t("li.historyTitle"), "", [{ label: t("common.close"), kind: "primary" }]);
      var root = body();
      if (!root) return;
      root.innerHTML = rows.length ? '<div class="li-hist" role="table"><div class="li-hist-row li-hist-head" role="row"><span>' + esc(t("li.hWhen")) + "</span><span>" + esc(t("li.hSource")) + "</span><span>" + esc(t("li.hAdded")) + "</span><span>" + esc(t("li.hList")) + "</span></div>" +
        rows.map(function (r) {
          return '<div class="li-hist-row" role="row"><span>' + esc(ui.formatDate ? ui.formatDate(r.at, "dateTime") : r.at) + "</span><span><bdi>" + esc(r.label || t("li.srcMaps")) + "</bdi></span><span>" + esc(num(r.added)) + "</span><span>" + esc(num(r.updated)) + "</span><span>" + esc(num((r.unchanged || 0) + (r.conflictsKept || 0))) + "</span><span><bdi>" + esc(r.list || "—") + "</bdi></span></div>";
        }).join("") + "</div>" : ui.emptyState ? ui.emptyState("contacts", t("li.historyEmpty"), "") : "<p>" + esc(t("li.historyEmpty")) + "</p>";
    }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
  }

  YAJES.leadsImport = { open: open, history: history };
})();
