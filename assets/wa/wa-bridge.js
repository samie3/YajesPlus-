/* Yajes Plus: number check and text sending through WPPConnect wa-js (window.WPP, Apache-2.0, wa/LICENSE-wa-js.txt).
 * Injected into the WhatsApp Web page after wppconnect-wa.js. The app calls __yajesWa.run(key, fn) and reads the
 * answer with __yajesWa.take(key), so a reply is never mixed up with another message from the page.
 *
 * check(number) answers "yes" (on WhatsApp), "no" (WhatsApp said the number has no account) or "unknown" (could not
 * ask: wa-js not loaded yet, signed out, timeout, error). Only "no" may be reported to the user as "Not on WhatsApp".
 *
 * sendText(number, text) answers "sent" only when WhatsApp's server confirmed the message (ack >= 1: one grey tick).
 * A message still waiting for the server (ack 0: clock icon in the chat) is "pending"; ack < 0 or an error result from
 * WhatsApp is "error". Before 1.0.16 any send that did not throw was "sent", also when it never left the PC.
 *
 * confirm(number, text, since) looks in the chat itself for a message the app sent through the old (vendor) path and
 * answers "sent", "pending", "error", "missing" (not in the chat) or "unknown" (could not look).
 *
 * Version 2 (1.0.16). A page that still has version 1 gets version 2 on the next injection.
 */
(function () {
  "use strict";
  var VERSION = 2;
  var root = typeof window !== "undefined" ? window : globalThis;
  if (root.__yajesWa && root.__yajesWa.version >= VERSION) {
    return;
  }
  var results = {};

  function wpp() {
    return root.WPP;
  }

  function message(error) {
    return String((error && error.message) || error || "error");
  }

  function sleep(ms) {
    return new Promise(function (resolve) {
      setTimeout(resolve, ms);
    });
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

  /** "missing" (wa-js not injected), "loading", "logged_out" or "ready" (signed in and the chat list is loaded). */
  function state() {
    var w = wpp();
    if (!w) {
      return "missing";
    }
    if (!w.isReady) {
      return "loading";
    }
    try {
      if (!w.conn.isAuthenticated()) {
        return "logged_out";
      }
      // Signed in is not enough: until the main screen is loaded WhatsApp queues messages without sending them.
      if (typeof w.conn.isMainReady === "function" && !w.conn.isMainReady()) {
        return "loading";
      }
      return "ready";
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
    // The chat id WhatsApp itself gives for the number (its wid), not the one built from the digits.
    return { state: "yes", wid: serialized(found.wid) || id, lid: serialized(found.lid), biz: !!found.biz };
  }

  /** "OK", an error code such as "ERROR_NETWORK", or "" when WhatsApp gave none. */
  function sendResultCode(result) {
    if (result == null) {
      return "";
    }
    if (typeof result === "string") {
      return result;
    }
    if (typeof result === "object") {
      var code = result.messageSendResult != null ? result.messageSendResult : result.result;
      return code == null ? "" : String(code);
    }
    return String(result);
  }

  function ackNumber(value) {
    var n = Number(value);
    return isFinite(n) ? n : 0;
  }

  async function readAck(id) {
    var w = wpp();
    try {
      if (w.chat && typeof w.chat.getMessageById === "function") {
        var msg = await withTimeout(w.chat.getMessageById(id), 5000, "timeout");
        if (msg) {
          return { found: true, ack: ackNumber(msg.ack) };
        }
        return { found: false, ack: 0 };
      }
    } catch (e) {
      return { found: false, ack: 0, why: message(e) };
    }
    return { found: false, ack: 0, why: "no getMessageById" };
  }

  /** Waits until the server confirmed (ack >= 1), failed (ack < 0) or the time is up. */
  async function waitForServer(id, ack, ms, stepMs) {
    var until = Date.now() + (ms || 20000);
    var inChat = null;
    var last = ack;
    while (last === 0 && Date.now() < until) {
      await sleep(stepMs || 500);
      var read = await readAck(id);
      if (read.found) {
        inChat = true;
        last = read.ack;
      } else if (inChat === null) {
        inChat = false;
      }
    }
    if (inChat === null) {
      var final = await readAck(id);
      inChat = final.found;
      if (final.found) {
        last = final.ack;
      }
    }
    return { ack: last, inChat: inChat };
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
    var sendOptions = { createChat: true, waitForAck: true };
    if (options.linkPreview === false) {
      sendOptions.linkPreview = false;
    }
    var sent;
    try {
      sent = await withTimeout(wpp().chat.sendTextMessage(checked.wid, String(text == null ? "" : text), sendOptions), options.sendMs || 60000, "timeout");
    } catch (e) {
      // From here the message may already be on its way: the caller must not send it again.
      return { state: "error", stage: "send", wid: checked.wid, why: message(e) };
    }
    var id = serialized(sent && sent.id);
    var code = sendResultCode(sent && sent.sendMsgResult);
    var ack = ackNumber(sent && sent.ack);
    var raw = { id: id, ack: ack, sendMsgResult: code };
    if (code && code !== "OK") {
      return { state: "error", stage: "send", wid: checked.wid, id: id, ack: ack, why: code, raw: raw };
    }
    if (!id) {
      return { state: "error", stage: "send", wid: checked.wid, why: "no message id", raw: raw };
    }
    var waited = ack === 0 ? await waitForServer(id, ack, options.ackMs, options.ackStepMs) : { ack: ack, inChat: null };
    raw.finalAck = waited.ack;
    raw.inChat = waited.inChat;
    var result = { stage: "send", wid: checked.wid, id: id, ack: waited.ack, inChat: waited.inChat, raw: raw };
    if (waited.ack >= 1) {
      result.state = "sent";
    } else if (waited.ack < 0) {
      result.state = "error";
      result.why = "ack " + waited.ack;
    } else {
      // Still the clock icon: handed to WhatsApp Web, not confirmed by WhatsApp's server.
      result.state = "pending";
    }
    return result;
  }

  function messagesOf(chatId) {
    var w = wpp();
    var list = [];
    try {
      var chat = w.chat && typeof w.chat.get === "function" ? w.chat.get(chatId) : null;
      if (chat && chat.msgs) {
        list = typeof chat.msgs.getModelsArray === "function" ? chat.msgs.getModelsArray() : chat.msgs._models || [];
      }
    } catch (e) {
      list = [];
    }
    return Promise.resolve(list && list.length ? list : null).then(function (found) {
      if (found) {
        return found;
      }
      if (w.chat && typeof w.chat.getMessages === "function") {
        return withTimeout(w.chat.getMessages(chatId, { count: 20 }), 5000, "timeout").then(
          function (more) {
            return more || [];
          },
          function () {
            return [];
          }
        );
      }
      return [];
    });
  }

  function fromMe(msg) {
    return !!(msg && ((msg.id && msg.id.fromMe) || msg.fromMe));
  }

  function bodyOf(msg) {
    return String((msg && (msg.body != null ? msg.body : msg.caption)) || "");
  }

  function normalise(text) {
    return String(text == null ? "" : text).replace(/\r\n/g, "\n").replace(/\s+/g, " ").trim();
  }

  /** Finds the message the app sent through the old path: from me, sent since "since" (unix seconds), same text when
   * a text is given (any message otherwise, for media). */
  async function confirm(number, text, since, options) {
    options = options || {};
    var current = state();
    if (current !== "ready") {
      return { state: "unknown", why: current };
    }
    var chatId = toId(number);
    if (/@c\.us$/.test(chatId)) {
      var checked = await check(number, options.checkMs);
      if (checked.state === "no") {
        return { state: "missing", why: "no account" };
      }
      if (checked.state === "yes" && checked.wid) {
        chatId = checked.wid;
      }
    }
    var wanted = normalise(text);
    var until = Date.now() + (options.ms || 20000);
    var best = null;
    while (true) {
      var list = await messagesOf(chatId);
      best = null;
      for (var i = list.length - 1; i >= 0; i--) {
        var msg = list[i];
        if (!fromMe(msg) || Number(msg.t || 0) < Number(since || 0) - 5) {
          continue;
        }
        if (wanted && normalise(bodyOf(msg)) !== wanted) {
          continue;
        }
        best = msg;
        break;
      }
      var ack = best ? ackNumber(best.ack) : 0;
      if ((best && ack !== 0) || Date.now() >= until) {
        break;
      }
      await sleep(options.stepMs || 500);
    }
    if (!best) {
      return { state: "missing", chat: chatId };
    }
    var finalAck = ackNumber(best.ack);
    var id = serialized(best.id);
    if (finalAck >= 1) {
      return { state: "sent", id: id, ack: finalAck, chat: chatId };
    }
    if (finalAck < 0) {
      return { state: "error", id: id, ack: finalAck, chat: chatId, why: "ack " + finalAck };
    }
    return { state: "pending", id: id, ack: finalAck, chat: chatId };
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

  root.__yajesWa = { version: VERSION, state: state, check: check, sendText: sendText, confirm: confirm, run: run, take: take };
})();
