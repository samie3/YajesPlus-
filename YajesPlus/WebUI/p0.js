(function () {
  "use strict";

  // 1.0.23 (P0): the live list of WhatsApp accounts, shared by every page.
  // The app pushes {type:"accounts", accounts:[...]} whenever an account connects, signs out, is added or removed
  // (YajesForm.WebBridge.cs PushAccountsEvent); app.js forwards it as the "yajes:accounts" window event. Pages read
  // YAJES.accounts.list() and re-render on that event instead of loading the list once.
  var YAJES = window.YAJES = window.YAJES || {};
  var ui = function () { return YAJES.ui || {}; };
  var store = { list: null, dailyCap: null, use: {}, loading: false };

  function emit() {
    try { window.dispatchEvent(new CustomEvent("yajes:accounts-changed", { detail: { accounts: store.list || [] } })); } catch (error) { }
  }

  function load() {
    var bridge = ui().bridge;
    if (store.loading || !bridge || !bridge.available) return;
    store.loading = true;
    bridge.send("accounts.state", {}).then(function (data) {
      store.loading = false;
      var list = Array.isArray(data && data.accounts) ? data.accounts : [];
      var before = signature(store.list);
      store.list = list;
      if (data && data.dailyCap) store.dailyCap = data.dailyCap;
      if (data && data.use) store.use = data.use;
      // Pages re-render only when something they show changed (not for every new check time).
      if (before !== signature(list)) emit();
    }).catch(function () { store.loading = false; });
  }

  function signature(list) {
    if (!list) return "";
    return JSON.stringify(list.map(function (a) {
      var age = a.checkedAt ? (Date.now() - Date.parse(a.checkedAt)) / 1000 : -1;
      return [a.id, a.sessionId, a.name, a.isDefault, a.status, a.detail, a.number, a.profileName, a.started, a.remainingToday, a.health, a.recoveries, a.started && age > 60];
    }));
  }

  window.addEventListener("yajes:accounts", function (event) {
    var accounts = event && event.detail && event.detail.accounts;
    if (Array.isArray(accounts)) {
      store.list = accounts;
      if (event.detail.use) store.use = event.detail.use;
      emit();
    }
  });

  function find(key) {
    var list = store.list || [];
    for (var i = 0; i < list.length; i++) {
      if (list[i].id === key || list[i].sessionId === key) return list[i];
    }
    return null;
  }

  function statusHtml(account) {
    var u = ui();
    var esc = u.esc || function (v) { return String(v == null ? "" : v); };
    var t = u.t || function (k) { return k; };
    if (!account) return "";
    // UI 2.0: a row without its own live status (e.g. the launch list before the account list arrives) takes the live
    // list's status, else, for the main account, the app's one connection answer; never a made-up "Connecting".
    var live = find(account.id || account.sessionId);
    var status = account.status || (live && live.status) || "";
    if (!status && (account.isDefault || account.primary) && u.whatsapp) {
      var key = u.whatsapp().key;
      status = key === "connected" ? "connected" : key === "connecting" || key === "qr" ? "connecting" : "logged-out";
    }
    if (!status) return account.number ? '<span class="p0-acc-number" dir="ltr">+' + esc(account.number) + "</span>" : "";
    var detailKey = "acc.detail." + (account.detail || "");
    var detail = t(detailKey) === detailKey ? "" : t(detailKey);
    var bits = '<span class="p0-acc-status p0-' + esc(status) + '" title="' + esc(detail) + '"><span class="p0-dot" aria-hidden="true"></span>' + esc(t("acc.status." + status)) + "</span>";
    if (account.number) bits += '<span class="p0-acc-number" dir="ltr">+' + esc(account.number) + "</span>";
    if (account.profileName) bits += '<span class="p0-acc-profile" dir="auto">' + esc(account.profileName) + "</span>";
    // 1.0.23: connection health. The age of the last check is worked out here, so a check that stopped shows as out of
    // date even when no new event came.
    var age = account.checkedAt ? Math.max(0, Math.round((Date.now() - Date.parse(account.checkedAt)) / 1000)) : -1;
    var health = account.health || "";
    if (account.started && age > 60 && health !== "idle") health = "stale";
    if (health === "stale") bits += '<span class="p0-acc-health" title="' + esc(t("acc.health.checked", { time: ago(age) })) + '">' + esc(t("acc.health.stale", { time: ago(age) })) + "</span>";
    else if (health === "failing") bits += '<span class="p0-acc-health">' + esc(t("acc.health.failing")) + "</span>";
    else if (health === "recovering" && account.recoveries) bits += '<span class="p0-acc-health">' + esc(t("acc.health.recovering", { count: (u.num || String)(account.recoveries) })) + "</span>";
    if (typeof account.remainingToday === "number" && account.remainingToday >= 0) {
      bits += '<span class="p0-acc-cap">' + esc(account.remainingToday > 0 ? t("acc.remaining", { count: (u.num || String)(account.remainingToday) }) : t("acc.remainingNone")) + "</span>";
    }
    return '<span class="p0-acc">' + bits + "</span>";
  }

  function ago(seconds) {
    if (seconds < 0) return "—";
    if (seconds < 90) return seconds + "s";
    if (seconds < 5400) return Math.round(seconds / 60) + "m";
    return Math.round(seconds / 3600) + "h";
  }

  // Which account a single-account module uses (kind: "autoReply", "sync", "broadcast"). Shown only with 2+ accounts.
  function pickerHtml(kind) {
    var u = ui();
    var esc = u.esc || function (v) { return String(v == null ? "" : v); };
    var t = u.t || function (k) { return k; };
    var list = store.list || [];
    if (!store.list) load();
    if (list.length < 2) return '<span class="p0-use" data-p0-use-slot="' + esc(kind) + '"></span>';
    var current = store.use[kind] || "";
    // 1.0.35: the box shows the account name and its state; the number is in the tip (with the number in the label the
    // box cut the name: "le1 (+966500000001)" for "Profile1"). Two accounts with the same name get the number's last 4 digits.
    var names = {};
    list.forEach(function (a) { var n = a.name || a.id; names[n] = (names[n] || 0) + 1; });
    var full = "";
    var options = list.map(function (a) {
      var n = a.name || a.id;
      var short = n + (names[n] > 1 && a.number ? " \u200E\u2026" + String(a.number).slice(-4) + "\u200E" : "") + " · " + t("acc.status." + (a.status || "connecting"));
      var tip = n + (a.number ? " (+" + a.number + ")" : "") + " · " + t("acc.status." + (a.status || "connecting"));
      if (a.id === current || (!current && !full)) full = tip;
      return '<option value="' + esc(a.id) + '"' + (a.id === current ? " selected" : "") + ' title="' + esc(tip) + '">' + esc(short) + "</option>";
    }).join("");
    return '<label class="p0-use" data-p0-use-slot="' + esc(kind) + '" title="' + esc(t("acc.pickHint")) + '"><span>' + esc(t("acc.pick")) + '</span><select class="select" data-p0-use="' + esc(kind) + '" title="' + esc(full) + '">' + options + "</select></label>";
  }

  function repaintPickers() {
    var slots = document.querySelectorAll("[data-p0-use-slot]");
    for (var i = 0; i < slots.length; i++) {
      var kind = slots[i].getAttribute("data-p0-use-slot");
      var holder = document.createElement("span");
      holder.innerHTML = pickerHtml(kind);
      if (holder.firstChild && document.activeElement !== slots[i].querySelector("select")) slots[i].replaceWith(holder.firstChild);
    }
  }
  window.addEventListener("yajes:accounts-changed", repaintPickers);

  document.addEventListener("change", function (event) {
    var target = event.target;
    if (!target || !target.getAttribute || !target.hasAttribute("data-p0-use")) return;
    var kind = target.getAttribute("data-p0-use");
    var bridge = ui().bridge;
    if (!bridge) return;
    bridge.send("accounts.use-for", { kind: kind, id: target.value }).then(function (data) {
      if (data && data.use) store.use = data.use;
    }).catch(function (error) {
      if (ui().toast) ui().toast((error && error.message) || "", "error");
    });
  });

  // 1.0.23 (P0.6 audit): Connect WhatsApp for one account (accounts.connect) or every saved account (accounts.connect-all)
  // from the Accounts page. The answer only means "started": the row then follows the real status (connecting ->
  // connected / scan the QR code), so nothing claims a connection that was not confirmed.
  function connectButtonHtml(account) {
    var u = ui();
    var esc = u.esc || function (v) { return String(v == null ? "" : v); };
    var t = u.t || function (k) { return k; };
    var live = find(account && (account.id || account.sessionId)) || find(account && account.sessionId);
    if (!live || live.status === "connected" || (live.started && live.status === "connecting")) return "";
    var label = live.status === "logged-out" ? t("acc.showQr") : t("acc.connect");
    return '<button type="button" class="button secondary small" data-p0-acc-action="' + (live.status === "logged-out" && live.started ? "show" : "connect") + '" data-p0-acc-id="' + esc(live.id) + '">' + esc(label) + "</button>";
  }

  function connectAllHtml() {
    var u = ui();
    var esc = u.esc || function (v) { return String(v == null ? "" : v); };
    var t = u.t || function (k) { return k; };
    var list = store.list || [];
    if (list.length < 2 || !list.some(function (a) { return !a.started; })) return "";
    return '<button type="button" class="button secondary small" data-p0-acc-action="connect-all">' + esc(t("acc.connectAll")) + "</button>";
  }

  document.addEventListener("click", function (event) {
    var button = event.target && event.target.closest && event.target.closest("[data-p0-acc-action]");
    if (!button) return;
    event.preventDefault();
    var u = ui();
    var action = button.getAttribute("data-p0-acc-action");
    var id = button.getAttribute("data-p0-acc-id") || "";
    var command = action === "connect-all" ? "accounts.connect-all" : action === "show" ? "accounts.show" : "accounts.connect";
    if (!u.bridge) return;
    button.disabled = true;
    u.bridge.send(command, id ? { id: id } : {}).then(function () {
      if (u.toast && action !== "show") u.toast(u.t(action === "connect-all" ? "acc.connectingAll" : "acc.connecting"), "info");
      load();
    }).catch(function (error) {
      button.disabled = false;
      if (u.toast) u.toast((error && error.message) || u.t("toast.error"), "error");
    });
  }, true);

  YAJES.accounts = {
    connectButtonHtml: connectButtonHtml,
    connectAllHtml: connectAllHtml,
    pickerHtml: pickerHtml,
    use: function (kind) { return store.use[kind] || ""; },
    list: function () { if (!store.list) load(); return store.list || []; },
    loaded: function () { return !!store.list; },
    reload: load,
    find: find,
    dailyCap: function () { return store.dailyCap; },
    statusHtml: statusHtml,
    connected: function (key) { var a = find(key); return !!a && a.status === "connected"; },
    // Fires fn on every change; returns a function that stops listening.
    watch: function (fn) {
      var handler = function () { try { fn(store.list || []); } catch (error) { } };
      window.addEventListener("yajes:accounts-changed", handler);
      return function () { window.removeEventListener("yajes:accounts-changed", handler); };
    }
  };

  setTimeout(load, 800);
  // 1.0.23: background sync of the account list every 20 s while the window is visible (one request at a time; the
  // live "accounts" event still brings every change at once).
  setInterval(function () { if (!document.hidden && store.list) load(); }, 20000);
})();
