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
      store.list = Array.isArray(data && data.accounts) ? data.accounts : [];
      if (data && data.dailyCap) store.dailyCap = data.dailyCap;
      if (data && data.use) store.use = data.use;
      emit();
    }).catch(function () { store.loading = false; });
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
    var status = account.status || "connecting";
    var detailKey = "acc.detail." + (account.detail || "");
    var detail = t(detailKey) === detailKey ? "" : t(detailKey);
    var bits = '<span class="p0-acc-status p0-' + esc(status) + '" title="' + esc(detail) + '"><span class="p0-dot" aria-hidden="true"></span>' + esc(t("acc.status." + status)) + "</span>";
    if (account.number) bits += '<span class="p0-acc-number" dir="ltr">+' + esc(account.number) + "</span>";
    if (account.profileName) bits += '<span class="p0-acc-profile" dir="auto">' + esc(account.profileName) + "</span>";
    if (typeof account.remainingToday === "number" && account.remainingToday >= 0) {
      bits += '<span class="p0-acc-cap">' + esc(account.remainingToday > 0 ? t("acc.remaining", { count: (u.num || String)(account.remainingToday) }) : t("acc.remainingNone")) + "</span>";
    }
    return '<span class="p0-acc">' + bits + "</span>";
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
    var options = list.map(function (a) {
      var label = (a.name || a.id) + (a.number ? " (+" + a.number + ")" : "") + " · " + t("acc.status." + (a.status || "connecting"));
      return '<option value="' + esc(a.id) + '"' + (a.id === current ? " selected" : "") + ">" + esc(label) + "</option>";
    }).join("");
    return '<label class="p0-use" data-p0-use-slot="' + esc(kind) + '" title="' + esc(t("acc.pickHint")) + '"><span>' + esc(t("acc.pick")) + '</span><select class="select" data-p0-use="' + esc(kind) + '">' + options + "</select></label>";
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

  YAJES.accounts = {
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
})();
