/* Yajes Plus for Mac: the bridge between the shared web interface (YajesPlus/WebUI, unchanged) and the Mac app.
 *
 * The Windows app hosts the interface in WebView2, which gives the page window.chrome.webview.postMessage / "message"
 * events. On the Mac the window is Photino (WKWebView): it gives window.external.sendMessage / receiveMessage instead.
 * This file, loaded before app.js, offers the WebView2 shape on top of Photino (or, in the developer "--serve" mode, on
 * top of HTTP + server-sent events), so app.js and every page keep talking exactly as on Windows.
 *
 * It also adds what only the Mac needs: the WhatsApp panel with the QR code (Windows shows WhatsApp Web in the app
 * itself; on the Mac WhatsApp Web runs in Chrome and only its QR code is shown here), the pages the Mac version has,
 * and the Mac window look (native title bar instead of the Windows buttons).
 */
(function () {
  "use strict";
  var cfg = window.__YAJES_MAC || {};
  var listeners = [];
  var queue = [];
  var send = null;

  // Pages of the Mac version (1.0.25: the five sections of the Windows 1.0.25 navigation and their Mac tabs). A page that
  // is Windows only says so plainly and goes back to the page the user was on.
  var ROUTES = ["home", "campaigns", "quick-send", "campaign-run", "campaign-results", "schedules", "contacts", "leads", "accounts", "settings", "activity",
    // Older names of the same pages (app.js ROUTE_ALIASES).
    "overview", "send", "studio", "audience", "control", "accounts-settings", "composer", "compose"];
  var HOME = "home";

  function page() {
    return location.pathname.split("/").pop() || "index.html";
  }

  function deliver(message) {
    if (!message || typeof message !== "object") return;
    if (message.type === "mac-whatsapp") { whatsapp(message); return; }
    if (message.type === "mac-navigate") { location.replace(String(message.url || "index.html")); return; }
    if (message.type === "mac-ping") { if (send) send(JSON.stringify({ type: "mac-pong", page: page() })); return; }
    var event = { data: message };
    listeners.slice().forEach(function (fn) { try { fn(event); } catch (error) { console.error(error); } });
  }

  function receiveText(text) {
    try { deliver(typeof text === "string" ? JSON.parse(text) : text); } catch (error) { console.error(error); }
  }

  // ----- Transport ---------------------------------------------------------------------------------------

  var ext = window.external;
  var handlers = window.webkit && window.webkit.messageHandlers;
  if (ext && typeof ext.sendMessage === "function" && typeof ext.receiveMessage === "function") {
    ext.receiveMessage(receiveText);
    send = function (text) { window.external.sendMessage(text); };
  } else if (handlers && (handlers.photinointerop || handlers.Photinointerop)) {
    var handler = handlers.photinointerop || handlers.Photinointerop;
    window.__receiveMessageCallbacks = window.__receiveMessageCallbacks || [];
    window.__receiveMessageCallbacks.push(receiveText);
    if (typeof window.__dispatchMessageCallback !== "function") {
      window.__dispatchMessageCallback = function (text) { window.__receiveMessageCallbacks.forEach(function (fn) { fn(text); }); };
    }
    send = function (text) { handler.postMessage(text); };
  } else if (cfg.token) {
    var source = new EventSource("/__events?token=" + encodeURIComponent(cfg.token));
    source.onmessage = function (event) { receiveText(event.data); };
    send = function (text) {
      fetch("/__bridge?token=" + encodeURIComponent(cfg.token), { method: "POST", headers: { "Content-Type": "application/json" }, body: text })
        .catch(function (error) { console.error(error); });
    };
  }

  // Photino may (re)create its callback list after this file ran: keep this page's receiver in it.
  function ensureHooked() {
    var list = window.__receiveMessageCallbacks;
    if (Array.isArray(list) && list.indexOf(receiveText) < 0 && !cfg.token) list.push(receiveText);
  }
  if (send && !cfg.token) {
    document.addEventListener("DOMContentLoaded", ensureHooked);
    window.addEventListener("load", ensureHooked);
    var checks = 0;
    var timer = setInterval(function () { ensureHooked(); if (++checks >= 20) clearInterval(timer); }, 250);
  }

  if (send) {
    window.chrome = window.chrome || {};
    window.chrome.webview = {
      postMessage: function (message) {
        var copy = Object.assign({}, message || {}, { page: page() });
        send(JSON.stringify(copy));
      },
      addEventListener: function (type, fn) { if (type === "message" && typeof fn === "function") listeners.push(fn); },
      removeEventListener: function (type, fn) { listeners = listeners.filter(function (item) { return item !== fn; }); }
    };
  }

  var root = document.documentElement;
  root.classList.add("mac-app");
  if (/Mac/.test(navigator.platform || "")) root.classList.add("mac-os");

  if (page() !== "index.html") return;

  // ----- Pages of the Mac version --------------------------------------------------------------------------

  function routeOf(hash) { return String(hash || "").replace(/^#/, ""); }

  var lastRoute = HOME;
  if (location.hash && ROUTES.indexOf(routeOf(location.hash)) < 0) {
    try { history.replaceState(null, "", "#" + HOME); } catch (error) { location.hash = "#" + HOME; }
  } else if (location.hash) {
    lastRoute = routeOf(location.hash);
  }

  function lang() { return root.lang === "ar" ? "ar" : "en"; }
  function tr(en, ar) { return lang() === "ar" ? ar : en; }

  function notOnMac() {
    var ui = window.YAJES && window.YAJES.ui;
    var text = tr("This page is in the Windows app only for now. It is not in the Mac version yet.", "هذه الصفحة متاحة في نسخة ويندوز فقط حاليًا، وغير موجودة في نسخة الماك بعد.");
    if (ui && ui.toast) ui.toast(text, "info");
  }

  window.addEventListener("hashchange", function () {
    var now = routeOf(location.hash);
    if (!now) return;
    if (ROUTES.indexOf(now) < 0) {
      notOnMac();
      location.replace("#" + (ROUTES.indexOf(lastRoute) >= 0 ? lastRoute : HOME));
      return;
    }
    lastRoute = now;
  });

  // Texts of the shared interface that say something Windows-specific; the Mac says what is true on the Mac.
  function macTexts() {
    var i18n = window.YAJES && window.YAJES.i18n;
    if (!i18n || typeof i18n.add !== "function") return;
    i18n.add("en", {
      "leads.engineUnavailableTitle": "Google Maps search is in the Windows app only",
      "leads.engineUnavailableBody": "Its search engine is a Windows program, so it does not run on the Mac yet. Search in the Windows app, export the leads to Excel or CSV, then import the file here in Contacts (numbers are merged, no duplicates)."
    });
    i18n.add("ar", {
      "leads.engineUnavailableTitle": "البحث في خرائط Google متاح في نسخة ويندوز فقط",
      "leads.engineUnavailableBody": "محرك البحث برنامج خاص بويندوز، فلا يعمل على الماك بعد. ابحث في نسخة ويندوز، وصدّر العملاء إلى Excel أو CSV، ثم استورد الملف هنا من «جهات الاتصال» (تُدمج الأرقام بلا تكرار)."
    });
  }
  macTexts();
  document.addEventListener("DOMContentLoaded", macTexts);

  // The connection card, "Connect" buttons and the QR icons open the WhatsApp panel.
  document.addEventListener("click", function (event) {
    var target = event.target && event.target.closest ? event.target.closest("[data-action], [data-route]") : null;
    if (!target) return;
    var action = target.getAttribute("data-action");
    var route = target.getAttribute("data-route");
    // Connect / show the QR code: the Mac's WhatsApp panel (WhatsApp Web runs in Chrome). Accounts, adding an account
    // and the rest go to the shared pages, which talk to the Mac bridge like on Windows.
    if (action === "connect" || action === "open-browser") {
      event.preventDefault();
      event.stopPropagation();
      openWhatsApp(target.getAttribute("data-account-id") || target.getAttribute("data-account-session") || "");
      return;
    }
    if (route && ROUTES.indexOf(route) < 0) {
      event.preventDefault();
      event.stopPropagation();
      notOnMac();
    }
  }, true);

  // ----- WhatsApp panel (QR code) --------------------------------------------------------------------------

  var wa = { stage: "off", qr: null, error: "", open: false, dismissed: false, running: false, accountName: "", accounts: 1 };
  var panel = null;

  function openWhatsApp(account) {
    wa.open = true;
    wa.dismissed = false;
    paint();
    if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage({ id: "mac-wa-" + Date.now(), type: "open-whatsapp", payload: account ? { id: account } : {} });
  }

  function whatsapp(message) {
    var before = wa.stage;
    wa.stage = message.stage || "off";
    wa.qr = message.qr || null;
    wa.error = message.error || "";
    wa.detail = message.detail || "";
    wa.running = !!message.running;
    wa.accountId = message.accountId || "";
    wa.accountName = message.accountName || "";
    wa.accounts = message.accounts || 1;
    if (message.open) { wa.open = true; wa.dismissed = false; }
    // A send waiting for the QR scan opens the panel by itself, once.
    if (wa.stage === "qr" && wa.running && !wa.dismissed) wa.open = true;
    if (wa.stage === "failed" && (wa.running || wa.open)) wa.open = true;
    // Linked: the panel says so for a moment, then closes.
    if (wa.stage === "ready" && before !== "ready" && wa.open) {
      paint();
      setTimeout(function () { if (wa.stage === "ready") { wa.open = false; paint(); } }, 1600);
      return;
    }
    paint();
  }

  function stageText() {
    switch (wa.stage) {
      case "starting": return tr("Opening WhatsApp Web in Google Chrome…", "جارٍ فتح واتساب ويب في Google Chrome…");
      case "loading": return tr("WhatsApp Web is loading…", "جارٍ تحميل واتساب ويب…");
      case "qr": return tr("Scan this code with your phone", "امسح هذا الرمز بهاتفك");
      case "elsewhere": return tr("WhatsApp is open in another window. Press Show in Chrome, then \"Use here\".", "واتساب مفتوح في نافذة أخرى. اضغط «إظهار في Chrome» ثم «استخدم هنا».");
      case "signedin": return tr("Linked. Getting ready to send…", "تم الربط. جارٍ التجهيز للإرسال…");
      case "ready": return tr("WhatsApp is linked and ready.", "واتساب مربوط وجاهز.");
      case "failed":
        return wa.error === "chrome"
          ? tr("Google Chrome could not be opened. Yajes Plus sends through WhatsApp Web in Chrome: install Google Chrome (google.com/chrome), then press Try again.", "تعذّر فتح Google Chrome. يرسل ياجس بلس عبر واتساب ويب في Chrome: ثبّت Google Chrome من google.com/chrome ثم اضغط «حاول مرة أخرى».")
          : tr("WhatsApp Web could not be opened. Press Try again.", "تعذّر فتح واتساب ويب. اضغط «حاول مرة أخرى».");
      default: return tr("WhatsApp is not connected.", "واتساب غير متصل.");
    }
  }

  function esc(value) {
    return String(value == null ? "" : value).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
  }

  function paint() {
    if (!wa.open) {
      if (panel) { panel.remove(); panel = null; }
      return;
    }
    if (!panel) {
      panel = document.createElement("div");
      panel.className = "mac-wa-layer";
      panel.setAttribute("role", "dialog");
      panel.setAttribute("aria-modal", "true");
      panel.addEventListener("click", function (event) {
        var button = event.target.closest ? event.target.closest("[data-mac]") : null;
        if (event.target === panel || (button && button.getAttribute("data-mac") === "close")) {
          wa.open = false;
          wa.dismissed = true;
          paint();
          return;
        }
        if (!button) return;
        var what = button.getAttribute("data-mac");
        var type = what === "show" ? "campaign-run.show-whatsapp" : "open-whatsapp";
        if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage({ id: "mac-wa-" + Date.now(), type: type, payload: wa.accountId ? { id: wa.accountId } : {} });
      });
      document.body.appendChild(panel);
    }
    var busy = wa.stage === "starting" || wa.stage === "loading" || wa.stage === "signedin" || wa.stage === "off";
    var steps = '<ol class="mac-wa-steps">' +
      "<li>" + esc(tr("Open WhatsApp on your phone", "افتح واتساب على هاتفك")) + "</li>" +
      "<li>" + esc(tr("Tap Settings (iPhone) or ⋮ (Android), then Linked devices", "اضغط «الإعدادات» (آيفون) أو ⋮ (أندرويد) ثم «الأجهزة المرتبطة»")) + "</li>" +
      "<li>" + esc(tr("Tap Link a device and point your phone at this code", "اضغط «ربط جهاز» ووجّه الهاتف إلى هذا الرمز")) + "</li></ol>";
    var body = "";
    if (wa.stage === "qr" && wa.qr) {
      body = '<div class="mac-wa-qr"><img alt="' + esc(tr("WhatsApp QR code", "رمز QR لواتساب")) + '" src="' + esc(wa.qr) + '"></div>' + steps;
    } else if (wa.stage === "ready") {
      body = '<div class="mac-wa-ok" aria-hidden="true">✓</div>';
    } else if (busy || wa.stage === "qr") {
      body = '<div class="mac-wa-wait"><span class="spinner"></span></div>';
    }
    var buttons = "";
    if (wa.stage === "failed") buttons += '<button type="button" class="button primary" data-mac="retry">' + esc(tr("Try again", "حاول مرة أخرى")) + "</button>";
    if (wa.stage !== "failed" && wa.stage !== "off") buttons += '<button type="button" class="button secondary" data-mac="show">' + esc(tr("Show in Chrome", "إظهار في Chrome")) + "</button>";
    buttons += '<button type="button" class="button ghost" data-mac="close">' + esc(tr("Close", "إغلاق")) + "</button>";
    panel.setAttribute("dir", lang() === "ar" ? "rtl" : "ltr");
    panel.innerHTML = '<div class="mac-wa-card">' +
      '<h2 class="mac-wa-title">' + esc(tr("Link WhatsApp", "ربط واتساب")) + (wa.accounts > 1 && wa.accountName ? ' <span class="mac-wa-account" dir="auto">' + esc(wa.accountName) + "</span>" : "") + "</h2>" +
      '<p class="mac-wa-status" data-stage="' + esc(wa.stage) + '">' + esc(stageText()) + "</p>" +
      body +
      '<p class="mac-wa-note">' + esc(tr("Messages are sent by WhatsApp Web in Google Chrome on this Mac. Keep Chrome open while sending.", "تُرسل الرسائل عبر واتساب ويب في Google Chrome على هذا الماك. اترك Chrome مفتوحًا أثناء الإرسال.")) + "</p>" +
      '<div class="mac-wa-actions">' + buttons + "</div></div>";
  }

  document.addEventListener("keydown", function (event) {
    if (event.key === "Escape" && wa.open) { wa.open = false; wa.dismissed = true; paint(); }
  });
})();
