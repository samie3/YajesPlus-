/* Yajes Plus: number check and text sending through WPPConnect wa-js (window.WPP, Apache-2.0, wa/LICENSE-wa-js.txt).
 * Injected into the WhatsApp Web page after wppconnect-wa.js. The app calls __yajesWa.run(key, fn) and reads the
 * answer with __yajesWa.take(key), so a reply is never mixed up with another message from the page.
 *
 * check(number) answers "yes" (on WhatsApp), "no" (WhatsApp said the number has no account) or "unknown" (could not
 * ask: wa-js not loaded yet, signed out, timeout, error). Only "no" may be reported to the user as "Not on WhatsApp".
 *
 * Version 2 (1.0.17): sendFile (image, video, audio/voice note, document) and sendPoll, all waiting for WhatsApp's
 * server acknowledgement (waitForAck), so "sent" means WhatsApp accepted the message. A page that still has the
 * version 1 bridge (loaded by 1.0.15/1.0.16) gets this one on top.
 */
(function () {
  "use strict";
  var root = typeof window !== "undefined" ? window : globalThis;
  var VERSION = 2;
  if (root.__yajesWa && root.__yajesWa.version >= VERSION) {
    return;
  }
  var results = (root.__yajesWa && root.__yajesWa._results) || {};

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

  /** Checks the number, then runs send(wid). Before the send starts every failure is stage "check" (the caller may
   * use another way); once it started a failure is stage "send" (the message may be on its way: never send again). */
  async function guarded(number, options, send) {
    options = options || {};
    var checked = await check(number, options.checkMs);
    if (checked.state === "no") {
      return { state: "no", stage: "check" };
    }
    if (checked.state !== "yes") {
      return { state: "error", stage: "check", why: checked.why };
    }
    try {
      var sent = await withTimeout(send(checked.wid), options.sendMs || 60000, "timeout");
      return { state: "sent", stage: "send", wid: checked.wid, id: serialized(sent && sent.id), ack: sent && typeof sent.ack === "number" ? sent.ack : null };
    } catch (e) {
      return { state: "error", stage: "send", why: message(e) };
    }
  }

  async function sendText(number, text, options) {
    options = options || {};
    var sendOptions = { createChat: true, waitForAck: true };
    if (options.linkPreview === false) {
      sendOptions.linkPreview = false;
    }
    return guarded(number, options, function (wid) {
      return wpp().chat.sendTextMessage(wid, String(text == null ? "" : text), sendOptions);
    });
  }

  /** file: { data: "data:<mime>;base64,...", type: "image"|"video"|"audio"|"document"|"auto-detect", caption, filename,
   * mimetype, ptt } */
  async function sendFile(number, file, options) {
    file = file || {};
    options = options || {};
    if (!file.data || String(file.data).indexOf("data:") !== 0) {
      return { state: "error", stage: "check", why: "no_file" };
    }
    var sendOptions = { createChat: true, waitForAck: true, type: file.type || "auto-detect" };
    if (file.caption) {
      sendOptions.caption = String(file.caption);
    }
    if (file.filename) {
      sendOptions.filename = String(file.filename);
    }
    if (file.mimetype) {
      sendOptions.mimetype = String(file.mimetype);
    }
    if (file.ptt) {
      sendOptions.isPtt = true;
    }
    return guarded(number, { checkMs: options.checkMs, sendMs: options.sendMs || 180000 }, function (wid) {
      return wpp().chat.sendFileMessage(wid, String(file.data), sendOptions);
    });
  }

  /** poll: { name, choices: [..], selectableCount } */
  async function sendPoll(number, poll, options) {
    poll = poll || {};
    var choices = (poll.choices || []).map(String).filter(function (c) {
      return c.length > 0;
    });
    if (!poll.name || choices.length < 2) {
      return { state: "error", stage: "check", why: "bad_poll" };
    }
    var sendOptions = { createChat: true, waitForAck: true };
    if (poll.selectableCount) {
      sendOptions.selectableCount = Number(poll.selectableCount) || 0;
    }
    return guarded(number, options, function (wid) {
      return wpp().chat.sendCreatePollMessage(wid, String(poll.name), choices, sendOptions);
    });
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

  root.__yajesWa = { version: VERSION, state: state, check: check, sendText: sendText, sendFile: sendFile, sendPoll: sendPoll, run: run, take: take, _results: results };
})();
