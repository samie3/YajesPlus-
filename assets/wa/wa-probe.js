/* Yajes Plus: one look at the WhatsApp Web page, run by the app every time it needs to know where the page is
 * (YajesPlus/WaJs.cs, YajesPlus/WaReadiness.cs). Read only: it never changes the page. Returns a JSON string:
 *   dom    "loading" | "qr" | "chats" | "elsewhere" (WhatsApp open in another window) | "other"
 *   loader true when WhatsApp's module loader is there (wa-js can be loaded)
 *   wpp    "missing" | "loading" | "ready" (WPPConnect wa-js)
 *   auth   true / false / null (wa-js: signed in), main: true / false / null (wa-js: chats loaded)
 *   bridge version of wa-bridge.js in the page (0 = not loaded)
 */
(function () {
  var r = { v: 1, url: "", dom: "other", loader: false, wa: null, wpp: "missing", auth: null, main: null, bridge: 0, err: null };
  try {
    var w = typeof window !== "undefined" ? window : globalThis;
    var d = w.document;
    try {
      r.url = String(w.location && w.location.href || "").slice(0, 80);
    } catch (e) {}
    try {
      r.wa = (w.Debug && w.Debug.VERSION) || null;
    } catch (e) {}
    r.loader = !!(r.wa && (typeof w.require === "function" || typeof w.__d === "function" || w.webpackChunkwhatsapp_web_client));
    if (!d || !d.body) {
      r.dom = "loading";
    } else if (d.getElementById("side") || d.getElementById("pane-side") || d.querySelector('[data-testid="chat-list"]')) {
      r.dom = "chats";
    } else if (d.querySelector('[data-ref] canvas, canvas[aria-label*="Scan"], canvas[aria-label*="scan"], div[data-testid="qrcode"], [data-ref]')) {
      r.dom = "qr";
    } else {
      var text = "";
      try {
        text = String(d.body.innerText || "").slice(0, 4000);
      } catch (e) {}
      if (/use here|open in another window|\u0641\u064a \u0646\u0627\u0641\u0630\u0629 \u0623\u062e\u0631\u0649|\u0627\u0633\u062a\u062e\u062f\u0627\u0645 \u0647\u0646\u0627|\u0627\u0633\u062a\u062e\u062f\u0645 \u0647\u0646\u0627/i.test(text)) {
        r.dom = "elsewhere";
      } else if (d.getElementById("app") || d.getElementById("initial_startup") || d.querySelector("progress")) {
        r.dom = "loading";
      }
    }
    var wpp = w.WPP;
    if (wpp) {
      r.wpp = wpp.isReady ? "ready" : "loading";
      if (wpp.isReady) {
        try {
          r.auth = !!wpp.conn.isAuthenticated();
        } catch (e) {
          r.auth = null;
        }
        try {
          r.main = typeof wpp.conn.isMainReady === "function" ? !!wpp.conn.isMainReady() : null;
        } catch (e) {
          r.main = null;
        }
      }
    }
    try {
      r.bridge = (w.__yajesWa && w.__yajesWa.version) || 0;
    } catch (e) {}
  } catch (e) {
    r.err = String((e && e.message) || e).slice(0, 120);
  }
  return JSON.stringify(r);
})()
