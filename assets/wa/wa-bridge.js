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
 *
 * Version 3 (1.0.19): delivered / read ticks. WhatsApp's ack changes for messages from this account (2 = delivered,
 * 3 = read, 4 = played) are kept in a small buffer that the app empties with takeAcks() every few seconds; listening
 * only, it never changes a send or its "sent" answer. Optional "typing…" before a send (options.typingMs, off unless
 * the user turns it on); it can never make a send fail.
 *
 * Version 4 (1.0.21): group campaigns. A send to a group id ("...@g.us") first checks the group with checkGroup(id):
 * "yes" (you can post), "no" with why "not_found" (no such group in this account), "not_member" (you left or were
 * removed), "admins_only" (only admins can send and you are not one) or "community" (a community's parent group:
 * post in its announcement group), or "unknown" (could not tell; the caller may use another way).
 */
(function () {
  "use strict";
  var root = typeof window !== "undefined" ? window : globalThis;
  var VERSION = 4;
  if (root.__yajesWa && root.__yajesWa.version >= VERSION) {
    return;
  }
  var results = (root.__yajesWa && root.__yajesWa._results) || {};
  var MAX_ACKS = 3000;
  var acks = { pending: {}, count: 0, hooked: false };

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

  /** The message's own id ("3EB0..."), the same for "true_966...@c.us_3EB0..." and "true_123@lid_3EB0...". */
  function messageKey(id) {
    if (!id) {
      return "";
    }
    if (typeof id === "object") {
      if (typeof id.id === "string" && id.id) {
        return id.id;
      }
      id = id._serialized || String(id);
    }
    var parts = String(id).split("_");
    return parts.length >= 3 ? parts[2] : String(id);
  }

  function noteAck(key, ack) {
    if (!key || typeof ack !== "number" || ack < 2) {
      return;
    }
    var known = acks.pending[key];
    if (known === undefined) {
      if (acks.count >= MAX_ACKS) {
        return;
      }
      acks.count++;
    } else if (known >= ack) {
      return;
    }
    acks.pending[key] = ack;
  }

  /** Listens once per page for WhatsApp's ack changes. False while wa-js is not ready yet. */
  function hookAcks() {
    if (acks.hooked) {
      return true;
    }
    var w = wpp();
    if (!w || !w.isReady) {
      return false;
    }
    var on = typeof w.on === "function" ? w.on.bind(w) : w.ev && typeof w.ev.on === "function" ? w.ev.on.bind(w.ev) : null;
    if (!on) {
      return false;
    }
    try {
      on("chat.msg_ack_change", function (event) {
        try {
          if (!event || typeof event.ack !== "number" || event.ack < 2) {
            return;
          }
          var ids = event.ids || [];
          for (var i = 0; i < ids.length; i++) {
            if (ids[i] && ids[i].fromMe === false) {
              continue;
            }
            noteAck(messageKey(ids[i]), event.ack);
          }
        } catch (e) {
          // A changed event shape must never break the page.
        }
      });
      acks.hooked = true;
    } catch (e) {
      return false;
    }
    return true;
  }

  /** JSON [[messageKey, ack], ...] of the acks seen since the last call (the buffer is emptied). */
  function takeAcks() {
    hookAcks();
    var out = [];
    for (var key in acks.pending) {
      if (Object.prototype.hasOwnProperty.call(acks.pending, key)) {
        out.push([key, acks.pending[key]]);
      }
    }
    acks.pending = {};
    acks.count = 0;
    return JSON.stringify(out);
  }

  /** "typing…" in the chat for about ms, then paused. True when it was shown; never throws. */
  async function typing(wid, ms) {
    var w = wpp();
    ms = Math.max(500, Math.min(15000, Number(ms) || 0));
    if (!w || !w.chat || typeof w.chat.markIsComposing !== "function") {
      return false;
    }
    try {
      var known = typeof w.chat.get === "function" ? w.chat.get(wid) : null;
      if (!known && typeof w.chat.find === "function") {
        await withTimeout(w.chat.find(wid), 5000, "find");
      }
      await withTimeout(w.chat.markIsComposing(wid, ms), ms + 4000, "typing");
      return true;
    } catch (e) {
      try {
        if (typeof w.chat.markIsPaused === "function") {
          w.chat.markIsPaused(wid).catch(function () {});
        }
      } catch (ignored) {
        // nothing to undo
      }
      return false;
    }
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

  function isGroupId(text) {
    return /@g\.us$/.test(String(text == null ? "" : text).trim());
  }

  /** Whether this account can post in the group (see the header). Never throws. */
  async function checkGroup(groupId, ms) {
    var current = state();
    if (current !== "ready") {
      return { state: "unknown", why: current };
    }
    var id = String(groupId == null ? "" : groupId).trim();
    if (!isGroupId(id)) {
      return { state: "unknown", why: "not_a_group" };
    }
    var w = wpp();
    var chat = null;
    try {
      if (w.chat && typeof w.chat.get === "function") {
        chat = w.chat.get(id) || null;
      }
      if (!chat && w.chat && typeof w.chat.find === "function") {
        chat = await withTimeout(w.chat.find(id), ms || 15000, "timeout");
      }
    } catch (e) {
      var why = message(e);
      return why === "timeout" ? { state: "unknown", why: why } : { state: "no", why: "not_found" };
    }
    if (!chat) {
      return { state: "no", why: "not_found" };
    }
    var meta = chat.groupMetadata;
    if (!meta) {
      return { state: "unknown", why: "no_metadata" };
    }
    try {
      if (meta.groupType === "COMMUNITY" || meta.isParentGroup === true) {
        return { state: "no", why: "community" };
      }
      var group = w.group || {};
      var participants = meta.participants || {};
      var member = typeof group.iAmMember === "function" ? await withTimeout(group.iAmMember(id), ms || 15000, "timeout")
        : typeof participants.iAmMember === "function" ? participants.iAmMember() : null;
      if (member === false) {
        return { state: "no", why: "not_member" };
      }
      if (meta.announce) {
        var admin = typeof group.iAmAdmin === "function" ? await withTimeout(group.iAmAdmin(id), ms || 15000, "timeout")
          : typeof participants.iAmAdmin === "function" ? participants.iAmAdmin() : null;
        if (admin === false) {
          return { state: "no", why: "admins_only" };
        }
        if (admin !== true) {
          return { state: "unknown", why: "admin_unknown" };
        }
      }
    } catch (e) {
      return { state: "unknown", why: message(e) };
    }
    return { state: "yes", wid: id };
  }

  /** Checks the number, then runs send(wid). Before the send starts every failure is stage "check" (the caller may
   * use another way); once it started a failure is stage "send" (the message may be on its way: never send again). */
  async function guarded(number, options, send) {
    options = options || {};
    var checked = isGroupId(number) ? await checkGroup(number, options.checkMs) : await check(number, options.checkMs);
    if (checked.state === "no") {
      return checked.why ? { state: "no", stage: "check", why: checked.why } : { state: "no", stage: "check" };
    }
    if (checked.state !== "yes") {
      return { state: "error", stage: "check", why: checked.why };
    }
    var typed = false;
    if (options.typingMs > 0) {
      typed = await typing(checked.wid, options.typingMs);
    }
    hookAcks();
    try {
      var sent = await withTimeout(send(checked.wid), options.sendMs || 60000, "timeout");
      var ack = sent && typeof sent.ack === "number" ? sent.ack : null;
      var id = serialized(sent && sent.id);
      if (ack !== null) {
        noteAck(messageKey(sent && sent.id), ack);
      }
      return { state: "sent", stage: "send", wid: checked.wid, id: id, key: messageKey(sent && sent.id), ack: ack, typed: typed };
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
    return guarded(number, { checkMs: options.checkMs, sendMs: options.sendMs || 180000, typingMs: options.typingMs }, function (wid) {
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

  root.__yajesWa = { version: VERSION, state: state, check: check, checkGroup: checkGroup, sendText: sendText, sendFile: sendFile, sendPoll: sendPoll, run: run, take: take, takeAcks: takeAcks, messageKey: messageKey, _results: results };
  hookAcks();
})();
