(function () {
  "use strict";

  // 1.0.23 (P0.4): schedules that survive closing the app.
  // - YAJES.schedule.zoneSelectHtml(id, value): the time zone picker of the launch panel, Send page and schedule dialogs
  //   (Windows zones from "schedules.timezones"; "" = this PC's zone).
  // - YAJES.background: the Settings > General "Background" card (tray, start with Windows, notifications), saved with
  //   "background.save"; every switch shows what Windows really did (an error toast and the switch goes back).
  // - Catch-up: once per start of the app, "schedules.missed" lists the schedules that were due while Yajes Plus was
  //   closed; the dialog sends the chosen ones now ("schedules.catchup") or skips them.
  var YAJES = window.YAJES = window.YAJES || {};
  var ui = function () { return YAJES.ui || {}; };
  var t = function (key, vars) { var u = ui(); return u.t ? u.t(key, vars) : key; };
  var esc = function (value) { var u = ui(); return u.esc ? u.esc(value) : String(value == null ? "" : value); };

  var zones = { list: null, local: "", localName: "", loading: false };

  function loadZones() {
    var bridge = ui().bridge;
    if (zones.list || zones.loading || !bridge || !bridge.available) return;
    zones.loading = true;
    bridge.send("schedules.timezones", {}).then(function (data) {
      zones.loading = false;
      zones.list = Array.isArray(data && data.zones) ? data.zones : [];
      zones.local = (data && data.local) || "";
      zones.localName = (data && data.localName) || "";
      repaintZoneSelects();
    }).catch(function () { zones.loading = false; });
  }

  function optionsHtml(value) {
    var current = value || "";
    var html = '<option value=""' + (current === "" || current === zones.local ? " selected" : "") + ">" + esc(t("sched.zone.local", { name: zones.localName || "" })) + "</option>";
    (zones.list || []).forEach(function (zone) {
      if (zone.id === zones.local) return;
      html += '<option value="' + esc(zone.id) + '"' + (zone.id === current ? " selected" : "") + ">" + esc(zone.name || zone.id) + "</option>";
    });
    if (current && current !== zones.local && !(zones.list || []).some(function (zone) { return zone.id === current; })) {
      html += '<option value="' + esc(current) + '" selected>' + esc(current) + "</option>";
    }
    return html;
  }

  function zoneSelectHtml(id, value) {
    loadZones();
    return '<label class="field p0-zone-field"><span>' + esc(t("sched.zone")) + '</span><select class="select" id="' + esc(id) + '" data-p0-zone="' + esc(value || "") + '" title="' + esc(t("sched.zoneHint")) + '">' + optionsHtml(value) + "</select></label>";
  }

  function repaintZoneSelects() {
    var selects = document.querySelectorAll("select[data-p0-zone]");
    for (var i = 0; i < selects.length; i++) {
      var select = selects[i];
      var value = select.value || select.getAttribute("data-p0-zone") || "";
      select.innerHTML = optionsHtml(value);
    }
  }

  function repeatLabel(repeat) {
    return t("launch.repeat." + (repeat === "daily" || repeat === "weekly" ? repeat : "once"));
  }

  YAJES.schedule = {
    zoneSelectHtml: zoneSelectHtml,
    repeatLabel: repeatLabel,
    loadZones: loadZones,
    localZone: function () { return zones.local; }
  };

  // ----- Settings > General: Background ---------------------------------------------------------------------------

  var bg = { data: null, loading: false, saving: false };

  function loadBackground() {
    var bridge = ui().bridge;
    if (bg.loading || !bridge || !bridge.available) return;
    bg.loading = true;
    bridge.send("background.state", {}).then(function (data) {
      bg.loading = false;
      bg.data = data || {};
      paintBackground();
    }).catch(function () { bg.loading = false; });
  }

  function rowHtml(id, titleKey, descKey, checked, disabled) {
    return '<div class="setting-row keep-desc"><div class="setting-copy"><strong>' + esc(t(titleKey)) + "</strong><small>" + esc(t(descKey)) + "</small></div>" +
      '<div class="setting-control"><label class="switch"><input id="' + id + '" type="checkbox"' + (checked ? " checked" : "") + (disabled ? " disabled" : "") + ' aria-label="' + esc(t(titleKey)) + '"><span></span></label></div></div>';
  }

  function backgroundRows() {
    var d = bg.data || {};
    var warn = d.startWithWindows && d.startRegistered === false
      ? '<div class="notice warning p0-bg-warn">' + esc(t("settings.startupMissing")) + "</div>"
      : "";
    return rowHtml("p0-bg-tray", "settings.tray", "settings.trayDesc", !!d.tray, !bg.data || bg.saving) +
      rowHtml("p0-bg-startup", "settings.startup", d.tray ? "settings.startupDesc" : "settings.startupNeedsTray", !!d.startWithWindows, !bg.data || bg.saving || !d.tray) +
      rowHtml("p0-bg-notify", "settings.notify", "settings.notifyDesc", !!d.notify, !bg.data || bg.saving) + warn;
  }

  function cardHtml() {
    if (!bg.data) loadBackground();
    return '<section class="card settings-card" id="p0-background-card"><div class="card-header"><div><h2>' + esc(t("settings.background")) + "</h2></div></div>" +
      '<div class="card-body" id="p0-background-body">' + backgroundRows() + "</div></section>";
  }

  function paintBackground() {
    var body = document.getElementById("p0-background-body");
    if (body) {
      body.innerHTML = backgroundRows();
      bindBackground();
    }
  }

  function saveBackground(change) {
    var bridge = ui().bridge;
    if (!bridge || bg.saving) return;
    bg.saving = true;
    paintBackground();
    bridge.send("background.save", change).then(function (data) {
      bg.saving = false;
      bg.data = data || bg.data;
      paintBackground();
      if (ui().toast) ui().toast(t("settings.backgroundSaved"), "success");
    }).catch(function (error) {
      bg.saving = false;
      // Read back what was really saved: the switch shows the truth, not the click.
      bg.data = null;
      loadBackground();
      if (ui().toast) ui().toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function bindBackground() {
    var tray = document.getElementById("p0-bg-tray");
    if (tray) tray.onchange = function () { saveBackground(tray.checked ? { tray: true } : { tray: false, startWithWindows: false }); };
    var startup = document.getElementById("p0-bg-startup");
    if (startup) startup.onchange = function () { saveBackground({ startWithWindows: startup.checked }); };
    var notify = document.getElementById("p0-bg-notify");
    if (notify) notify.onchange = function () { saveBackground({ notify: notify.checked }); };
  }

  YAJES.background = {
    cardHtml: cardHtml,
    bind: function () { bindBackground(); if (!bg.data) loadBackground(); },
    reload: function () { bg.data = null; loadBackground(); }
  };

  // ----- Catch-up for schedules missed while the app was closed ---------------------------------------------------

  var asked = false;

  function askMissed() {
    var u = ui();
    if (asked || !u.bridge || !u.bridge.available || typeof u.showModal !== "function") return;
    if (document.querySelector(".boot-screen")) { setTimeout(askMissed, 1500); return; }
    asked = true;
    u.bridge.send("schedules.missed", {}).then(function (data) {
      var list = Array.isArray(data && data.missed) ? data.missed : [];
      if (list.length) showMissed(list);
    }).catch(function () { /* the Scheduled sends page still lists them as missed with Send now */ });
  }

  function showMissed(list) {
    var u = ui();
    var body = u.showModal(t("sched.missed.title"), t("sched.missed.body"), [
      { label: t("sched.missed.skip"), onClick: function (element) { answer(element, false); return false; } },
      { label: t("sched.missed.runNow"), kind: "primary", onClick: function (element) { answer(element, true); return false; } }
    ]);
    if (!body) return;
    body.innerHTML = '<div class="p0-missed">' + list.map(function (item) {
      return '<label class="check-row p0-missed-row"><input type="checkbox" data-p0-missed="' + esc(item.id) + '" checked>' +
        '<span class="p0-missed-name" dir="auto">' + esc(item.name || "—") + "</span>" +
        '<span class="p0-missed-when" dir="ltr">' + esc((u.formatDate ? u.formatDate(item.dateValue, "dateTime") : "") || item.date || "") + "</span>" +
        '<span class="p0-note">' + esc(item.timeZoneName || "") + (item.repeat && item.repeat !== "once" ? " · " + esc(repeatLabel(item.repeat)) : "") + "</span></label>";
    }).join("") + '<p class="p0-note">' + esc(t("sched.missed.note")) + "</p></div>";
  }

  function answer(element, runChecked) {
    var u = ui();
    var root = (element && element.querySelector) ? element : document;
    var boxes = root.querySelectorAll("[data-p0-missed]");
    var run = [];
    var skip = [];
    for (var i = 0; i < boxes.length; i++) {
      var id = boxes[i].getAttribute("data-p0-missed");
      if (runChecked && boxes[i].checked) run.push(id); else skip.push(id);
    }
    u.bridge.send("schedules.catchup", { run: run, skip: skip }).then(function (data) {
      if (u.closeModal) u.closeModal();
      var queued = (data && data.queued) || 0;
      var gone = (data && data.gone) || 0;
      if (queued) u.toast(t("sched.missed.queued", { count: u.num ? u.num(queued) : queued }), "success");
      else if (!gone) u.toast(t("sched.missed.skipped"), "info");
      if (gone) u.toast(t("sched.missed.gone", { count: u.num ? u.num(gone) : gone }), "warning");
      try { window.dispatchEvent(new CustomEvent("yajes:schedules-changed")); } catch (error) { }
    }).catch(function (error) {
      u.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  setTimeout(askMissed, 2500);
})();
