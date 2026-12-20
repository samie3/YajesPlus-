/* Yajes Plus: number check and text sending through WPPConnect wa-js (window.WPP, Apache-2.0, wa/LICENSE-wa-js.txt).
 * Injected into the WhatsApp Web page after wppconnect-wa.js. The app calls __yajesWa.run(key, fn) and reads the
 * answer with __yajesWa.take(key), so a reply is never mixed up with another message from the page.
 *
 * check(number) answers "yes" (on WhatsApp), "no" (WhatsApp said the number has no account) or "unknown" (could not
 * ask: wa-js not loaded yet, signed out, timeout, error). Only "no" may be reported to the user as "Not on WhatsApp".
 */
(function () {
  "use strict";
  var root = typeof window !== "undefined" ? window : globalThis;
  if (root.__yajesWa && root.__yajesWa.version === 1) {
    return;
  }
  var results = {};

  function wpp() {
    return root.WPP;
  }

  function message(error) {
    return String((error && error.message) || error || "error");
  }

  function withTimeout(value, ms, code) {
    return new Promise(function (resolve, reject) {
      var timer = setTimeout(function () {
        reject(new Error(code || "timeout"));
      }, ms);
      Promise.resolve(value).then(
        function (result) {
          clearTimeout(timer);
          resolve(result);
        },
        function (error) {
          clearTimeout(timer);
          reject(error);
        }
      );
    });
  }

  /** "missing" (wa-js not injected), "loading", "logged_out" or "ready". */
  function state() {
    var w = wpp();
    if (!w) {
      return "missing";
    }
    if (!w.isReady) {
      return "loading";
    }
    try {
      return w.conn.isAuthenticated() ? "ready" : "logged_out";
    } catch (e) {
      return "loading";
    }
  }

  function toId(number) {
    var text = String(number == null ? "" : number).trim();
    if (text.indexOf("@") >= 0) {
      return text;
    }
    var digits = text.replace(/[^0-9]/g, "");
    return digits ? digits + "@c.us" : "";
  }

  function serialized(id) {
    if (!id) {
      return "";
    }
    if (typeof id === "string") {
      return id;
    }
    return id._serialized || String(id);
  }

  async function check(number, ms) {
    var current = state();
    if (current !== "ready") {
      return { state: "unknown", why: current };
    }
    var id = toId(number);
    if (!id) {
      return { state: "unknown", why: "empty" };
    }
    if (!/@c\.us$/.test(id)) {
      // Groups, @lid contacts and the like are not phone numbers; the caller keeps them.
      return { state: "unknown", why: "not_a_phone" };
    }
    var found;
    try {
      found = await withTimeout(wpp().contact.queryExists(id), ms || 15000, "timeout");
    } catch (e) {
      return { state: "unknown", why: message(e) };
    }
    if (!found) {
      return { state: "no" };
    }
    return { state: "yes", wid: serialized(found.wid) || id, biz: !!found.biz };
  }

  async function sendText(number, text, options) {
    options = options || {};
    var checked = await check(number, options.checkMs);
    if (checked.state === "no") {
      return { state: "no", stage: "check" };
    }
    if (checked.state !== "yes") {
      return { state: "error", stage: "check", why: checked.why };
    }
    var sendOptions = { createChat: true };
    if (options.linkPreview === false) {
      sendOptions.linkPreview = false;
    }
    try {
      var sent = await withTimeout(wpp().chat.sendTextMessage(checked.wid, String(text == null ? "" : text), sendOptions), options.sendMs || 60000, "timeout");
      return { state: "sent", stage: "send", wid: checked.wid, id: serialized(sent && sent.id) };
    } catch (e) {
      // From here the message may already be on its way: the caller must not send it again.
      return { state: "error", stage: "send", why: message(e) };
    }
  }

  function run(key, task) {
    results[key] = null;
    Promise.resolve()
      .then(task)
      .then(
        function (value) {
          results[key] = JSON.stringify({ ok: true, value: value });
        },
        function (error) {
          results[key] = JSON.stringify({ ok: false, why: message(error) });
        }
      );
    return "started";
  }

  function take(key) {
    var value = results[key];
    if (value == null) {
      return null;
    }
    delete results[key];
    return value;
  }

  root.__yajesWa = { version: 1, state: state, check: check, sendText: sendText, run: run, take: take };
})();
