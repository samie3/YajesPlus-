// Regression tests for the "every number is Not on WhatsApp" bug (Yajes Plus 1.0.14, fixed in 1.0.15).
// Simulates WhatsApp Web page states for assets/wa/wa-bridge.js (wa-js not loaded, still loading, signed out, number
// with and without an account, slow answer, error, send failing) and runs the vendor number query
// (assets/chatTemplate.csv FMARK.checkListNumbers / checkNumberStatus3) against the old and the current WhatsApp Web
// query objects. Run: node tools/tests/wa-bridge/wa-bridge.test.js   (exit code 1 on any failure)
"use strict";
const fs = require("fs");
const path = require("path");
const vm = require("vm");

const root = path.resolve(__dirname, "../../..");
const bridgeSource = fs.readFileSync(path.join(root, "assets/wa/wa-bridge.js"), "utf8");
const fmarkSource = fs.readFileSync(path.join(root, "assets/chatTemplate.csv"), "utf8");
const probeSource = fs.readFileSync(path.join(root, "assets/wa/wa-probe.js"), "utf8");
const results = [];

function check(name, condition, detail) {
  results.push({ name, ok: !!condition, detail });
}

function newPage(wpp) {
  const context = { setTimeout, clearTimeout, Promise, JSON, String, Error, console };
  context.window = context;
  context.globalThis = context;
  if (wpp) context.WPP = wpp;
  vm.createContext(context);
  vm.runInContext(bridgeSource, context);
  return context;
}

function fakeWpp(options) {
  options = options || {};
  const sent = [];
  const listeners = {};
  const typing = [];
  return {
    sent,
    listeners,
    typing,
    on: (name, fn) => { (listeners[name] = listeners[name] || []).push(fn); },
    fire: (name, event) => (listeners[name] || []).forEach((fn) => fn(event)),
    isReady: options.ready !== false,
    conn: { isAuthenticated: () => options.signedIn !== false },
    contact: {
      queryExists: async (id) => {
        if (options.queryDelayMs) await new Promise((r) => setTimeout(r, options.queryDelayMs));
        if (options.queryThrows) throw new Error(options.queryThrows);
        return (options.onWhatsApp || []).includes(id.split("@")[0]) ? { wid: { _serialized: id }, biz: options.biz === true } : null;
      },
    },
    group: options.groupApi === false ? undefined : {
      iAmMember: async (id) => !((options.groups || {})[id] || {}).removed,
      iAmAdmin: async (id) => !!((options.groups || {})[id] || {}).admin,
    },
    chat: {
      get: (id) => {
        const g = (options.groups || {})[id];
        if (!g) return undefined;
        return { id, groupMetadata: g.noMeta ? undefined : { announce: !!g.announce, groupType: g.community ? "COMMUNITY" : "DEFAULT", participants: { iAmMember: () => !g.removed, iAmAdmin: () => !!g.admin } } };
      },
      find: async (id) => {
        if (/@g\.us$/.test(id)) {
          if (options.groupFindDelayMs) await new Promise((r) => setTimeout(r, options.groupFindDelayMs));
          throw new Error("Chat not found");
        }
        return { id };
      },
      markIsComposing: async (id, ms) => {
        typing.push({ id, ms });
        if (options.typingThrows) throw new Error(options.typingThrows);
        await new Promise((r) => setTimeout(r, Math.min(ms, 20)));
      },
      markIsPaused: async () => {},
      sendTextMessage: async (to, text, opts) => {
        if (options.sendThrows) throw new Error(options.sendThrows);
        sent.push({ to, text, opts });
        return { id: { _serialized: "true_" + to + "_ABC" }, ack: 1 };
      },
      sendFileMessage: async (to, content, opts) => {
        if (options.sendThrows) throw new Error(options.sendThrows);
        sent.push({ to, file: content, opts });
        return { id: { _serialized: "true_" + to + "_FILE" }, ack: 1 };
      },
      sendCreatePollMessage: async (to, name, choices, opts) => {
        if (options.sendThrows) throw new Error(options.sendThrows);
        sent.push({ to, poll: name, choices, opts });
        return { id: { _serialized: "true_" + to + "_POLL" }, ack: 1 };
      },
    },
  };
}

async function viaRunTake(page, call) {
  // The way the app calls the bridge (WaJs.Call): run(key, fn), then poll take(key).
  const key = "k" + Math.random().toString(16).slice(2);
  if (page.__yajesWa.run(key, call) !== "started") return null;
  for (let i = 0; i < 200; i++) {
    const answer = page.__yajesWa.take(key);
    if (answer != null) return JSON.parse(answer);
    await new Promise((r) => setTimeout(r, 10));
  }
  return null;
}

async function bridgeTests() {
  const owner = ["966559577588", "966561707319"];

  // Chat loaded, signed in: the owner's two real numbers are on WhatsApp.
  let page = newPage(fakeWpp({ onWhatsApp: owner }));
  for (const n of owner) {
    const r = await viaRunTake(page, () => page.__yajesWa.check(n, 2000));
    check("signed in, " + n + " -> yes", r && r.ok && r.value.state === "yes" && r.value.wid === n + "@c.us", r);
  }
  let r = await page.__yajesWa.check("+966 55 957 7588");
  check("number with + and spaces is normalised", r.state === "yes", r);

  // WhatsApp answers "no account" (the invalid-number dialog in the old UI path): the only "no".
  r = await page.__yajesWa.check("966500000000");
  check("no account -> no", r.state === "no", r);

  // wa-js not injected yet / still loading / signed out: unknown, never "no".
  page = newPage(null);
  r = await page.__yajesWa.check("966559577588");
  check("wa-js missing -> unknown", r.state === "unknown" && r.why === "missing", r);
  page = newPage(fakeWpp({ ready: false, onWhatsApp: owner }));
  r = await page.__yajesWa.check("966559577588");
  check("page still loading -> unknown", r.state === "unknown" && r.why === "loading", r);
  page = newPage(fakeWpp({ signedIn: false, onWhatsApp: owner }));
  r = await page.__yajesWa.check("966559577588");
  check("signed out -> unknown", r.state === "unknown" && r.why === "logged_out", r);

  // Slow load: becomes ready later, then answers.
  const slow = fakeWpp({ ready: false, onWhatsApp: owner });
  page = newPage(slow);
  setTimeout(() => (slow.isReady = true), 50);
  r = await page.__yajesWa.check("966559577588");
  check("slow load: first call unknown", r.state === "unknown", r);
  await new Promise((res) => setTimeout(res, 80));
  r = await page.__yajesWa.check("966559577588");
  check("slow load: after ready -> yes", r.state === "yes", r);

  // Slow answer past the time limit and errors: unknown.
  page = newPage(fakeWpp({ onWhatsApp: owner, queryDelayMs: 300 }));
  r = await page.__yajesWa.check("966559577588", 100);
  check("query timeout -> unknown", r.state === "unknown" && r.why === "timeout", r);
  page = newPage(fakeWpp({ queryThrows: "asyncQuery.withStatusProtocol is not a function" }));
  r = await page.__yajesWa.check("966559577588");
  check("query error (the 1.0.14 failure) -> unknown, not 'no'", r.state === "unknown", r);

  // Groups and @lid are not phone numbers.
  page = newPage(fakeWpp({ onWhatsApp: owner }));
  r = await page.__yajesWa.check("120363000000000000@g.us");
  check("group id -> unknown (caller keeps it)", r.state === "unknown" && r.why === "not_a_phone", r);

  // Sending.
  let wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  r = await viaRunTake(page, () => page.__yajesWa.sendText("966559577588", "السلام عليكم `test` ${x}\nline 2", { linkPreview: false }));
  check("send to an account -> sent with id", r && r.ok && r.value.state === "sent" && r.value.id === "true_966559577588@c.us_ABC", r);
  check("text reaches WhatsApp unchanged", wpp.sent.length === 1 && wpp.sent[0].text === "السلام عليكم `test` ${x}\nline 2", wpp.sent);
  check("send options: createChat, link preview off when asked", wpp.sent[0].opts.createChat === true && wpp.sent[0].opts.linkPreview === false, wpp.sent[0].opts);
  r = await page.__yajesWa.sendText("966500000000", "hi");
  check("send to no account -> no, nothing sent", r.state === "no" && wpp.sent.length === 1, r);
  page = newPage(fakeWpp({ signedIn: false }));
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("send while signed out -> error at check (old path may try)", r.state === "error" && r.stage === "check", r);
  wpp = fakeWpp({ onWhatsApp: owner, sendThrows: "socket closed" });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("send error -> error at send (never retried)", r.state === "error" && r.stage === "send", r);

  // run/take: an answer is read once, and unknown keys give nothing.
  page = newPage(fakeWpp({ onWhatsApp: owner }));
  const key = "kfixed";
  page.__yajesWa.run(key, () => 42);
  await new Promise((res) => setTimeout(res, 5));
  check("take returns the answer once", page.__yajesWa.take(key) === '{"ok":true,"value":42}' && page.__yajesWa.take(key) === null);
  page.__yajesWa.run("kerr", () => { throw new Error("boom"); });
  await new Promise((res) => setTimeout(res, 5));
  check("a thrown error comes back as ok:false", page.__yajesWa.take("kerr") === '{"ok":false,"why":"boom"}');

  // Injected twice: the second copy keeps the first (results in flight survive).
  page.__yajesWa.run("kkeep", () => new Promise((res) => setTimeout(() => res(1), 20)));
  vm.runInContext(bridgeSource, page);
  await new Promise((res) => setTimeout(res, 40));
  check("second injection keeps the first bridge", page.__yajesWa.take("kkeep") === '{"ok":true,"value":1}');

  // 1.0.17 (bridge version 2): every send waits for WhatsApp's acknowledgement.
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  check("bridge version 4", page.__yajesWa.version === 4, page.__yajesWa.version);
  await page.__yajesWa.sendText("966559577588", "hi");
  check("text send waits for the server acknowledgement", wpp.sent[0].opts.waitForAck === true, wpp.sent[0].opts);
  const png = "data:image/png;base64,iVBORw0KGgo=";
  r = await viaRunTake(page, () => page.__yajesWa.sendFile("966561707319", { data: png, type: "image", caption: "صورة", filename: "a.png" }));
  check("file send -> sent with id", r && r.ok && r.value.state === "sent" && r.value.id === "true_966561707319@c.us_FILE", r);
  const f = wpp.sent[1] || {};
  check("file send: data, type, caption, filename, createChat, waitForAck", f.file === png && f.opts.type === "image" && f.opts.caption === "صورة" && f.opts.filename === "a.png" && f.opts.createChat === true && f.opts.waitForAck === true, f);
  await page.__yajesWa.sendFile("966561707319", { data: "data:audio/ogg;base64,AA==", type: "audio", ptt: true });
  check("voice note is sent as push-to-talk", wpp.sent[2] && wpp.sent[2].opts.isPtt === true && wpp.sent[2].opts.type === "audio", wpp.sent[2]);
  r = await page.__yajesWa.sendFile("966561707319", { data: "C:\\file.png" });
  check("file without data -> error at check, nothing sent", r.state === "error" && r.stage === "check" && wpp.sent.length === 3, r);
  r = await page.__yajesWa.sendFile("966500000000", { data: png, type: "image" });
  check("file to no account -> no, nothing sent", r.state === "no" && wpp.sent.length === 3, r);
  r = await page.__yajesWa.sendPoll("966559577588", { name: "Lunch?", choices: ["Yes", "No", ""], selectableCount: 1 });
  const pl = wpp.sent[3] || {};
  check("poll send -> sent, empty choices dropped", r.state === "sent" && pl.poll === "Lunch?" && pl.choices.length === 2 && pl.opts.selectableCount === 1, { r, pl });
  r = await page.__yajesWa.sendPoll("966559577588", { name: "x", choices: ["only one"] });
  check("poll with one choice -> error at check", r.state === "error" && r.stage === "check", r);
  wpp = fakeWpp({ onWhatsApp: owner, sendThrows: "upload failed" });
  page = newPage(wpp);
  r = await page.__yajesWa.sendFile("966559577588", { data: png, type: "image" });
  check("file send error -> error at send (never retried)", r.state === "error" && r.stage === "send", r);

  // A page that still has the 1.0.15/1.0.16 bridge (version 1) gets version 2 on top, keeping answers in flight.
  page = newPage(fakeWpp({ onWhatsApp: owner }));
  page.__yajesWa = { version: 1, run: () => "started", take: () => null };
  vm.runInContext(bridgeSource, page);
  check("version 1 bridge is replaced by version 4", page.__yajesWa.version === 4 && typeof page.__yajesWa.sendFile === "function", page.__yajesWa.version);
  page = newPage(fakeWpp({ onWhatsApp: owner }));
  page.__yajesWa = { version: 2, run: () => "started", take: () => null, _results: {} };
  vm.runInContext(bridgeSource, page);
  check("version 2 bridge is replaced by version 4 (takeAcks)", page.__yajesWa.version === 4 && typeof page.__yajesWa.takeAcks === "function", page.__yajesWa.version);

  // 1.0.19 (bridge version 3): delivered / read ticks, listening only.
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  check("ack listener hooked once at load", (wpp.listeners["chat.msg_ack_change"] || []).length === 1, Object.keys(wpp.listeners));
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("sent answer unchanged, with the message key", r.state === "sent" && r.id === "true_966559577588@c.us_ABC" && r.key === "ABC" && r.ack === 1, r);
  check("no ticks before WhatsApp reports any", page.__yajesWa.takeAcks() === "[]");
  wpp.fire("chat.msg_ack_change", { ack: 2, ids: [{ id: "ABC", fromMe: true, _serialized: "true_123@lid_ABC" }] });
  wpp.fire("chat.msg_ack_change", { ack: 3, ids: [{ id: "ABC", fromMe: true }, { id: "XYZ", fromMe: true }] });
  wpp.fire("chat.msg_ack_change", { ack: 2, ids: [{ id: "ABC", fromMe: true }] });
  wpp.fire("chat.msg_ack_change", { ack: 3, ids: [{ id: "THEIRS", fromMe: false }] });
  wpp.fire("chat.msg_ack_change", { ack: 1, ids: [{ id: "LOW", fromMe: true }] });
  wpp.fire("chat.msg_ack_change", null);
  wpp.fire("chat.msg_ack_change", { ack: 3, ids: [null, "true_9665@c.us_STR"] });
  let acks = JSON.parse(page.__yajesWa.takeAcks());
  const ackMap = Object.fromEntries(acks);
  check("acks: highest kept, others' and ack 1 ignored, bad events ignored", ackMap.ABC === 3 && ackMap.XYZ === 3 && ackMap.STR === 3 && !ackMap.THEIRS && !ackMap.LOW && acks.length === 3, acks);
  check("acks buffer is emptied by takeAcks", page.__yajesWa.takeAcks() === "[]");
  for (let i = 0; i < 3100; i++) wpp.fire("chat.msg_ack_change", { ack: 2, ids: [{ id: "M" + i, fromMe: true }] });
  check("acks buffer is capped", JSON.parse(page.__yajesWa.takeAcks()).length === 3000);
  check("messageKey of serialized ids", page.__yajesWa.messageKey("true_966500000000@c.us_3EB0AA") === "3EB0AA" && page.__yajesWa.messageKey({ id: "K1" }) === "K1" && page.__yajesWa.messageKey("") === "");
  const noEvents = fakeWpp({ onWhatsApp: owner });
  delete noEvents.on;
  page = newPage(noEvents);
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("wa-js without events: send still sent, takeAcks empty", r.state === "sent" && page.__yajesWa.takeAcks() === "[]", r);

  // Typing before a send: only when asked, never fails a send.
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  await page.__yajesWa.sendText("966559577588", "hi");
  check("no typing unless asked (off by default)", wpp.typing.length === 0, wpp.typing);
  r = await page.__yajesWa.sendText("966559577588", "hi", { typingMs: 2500 });
  check("typing shown before the send for the asked time", r.state === "sent" && r.typed === true && wpp.typing.length === 1 && wpp.typing[0].ms === 2500 && wpp.typing[0].id === "966559577588@c.us" && wpp.sent.length === 2, { r, typing: wpp.typing });
  r = await page.__yajesWa.sendText("966559577588", "hi", { typingMs: 999999 });
  check("typing is capped at 15 s", wpp.typing[1].ms === 15000, wpp.typing[1]);
  r = await page.__yajesWa.sendText("966500000000", "hi", { typingMs: 2000 });
  check("no typing for a number without WhatsApp", r.state === "no" && wpp.typing.length === 2, r);
  await page.__yajesWa.sendFile("966561707319", { data: "data:image/png;base64,AA==", type: "image" }, { typingMs: 1000 });
  check("typing before a file too", wpp.typing.length === 3, wpp.typing);
  wpp = fakeWpp({ onWhatsApp: owner, typingThrows: "chat not found" });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "hi", { typingMs: 1000 });
  check("typing that fails -> message still sent", r.state === "sent" && r.typed === false && wpp.sent.length === 1, r);
  const noTyping = fakeWpp({ onWhatsApp: owner });
  delete noTyping.chat.markIsComposing;
  page = newPage(noTyping);
  r = await page.__yajesWa.sendText("966559577588", "hi", { typingMs: 1000 });
  check("wa-js without typing -> message still sent", r.state === "sent" && r.typed === false, r);
}

// 1.0.21 (bridge version 4): group campaigns. A send to "...@g.us" checks the group first.
async function groupTests() {
  const open = "120363000000000001@g.us";
  const adminsOnly = "120363000000000002@g.us";
  const adminsOnlyMine = "120363000000000003@g.us";
  const left = "120363000000000004@g.us";
  const community = "120363000000000005@g.us";
  const noMeta = "120363000000000006@g.us";
  const groups = {
    [open]: {},
    [adminsOnly]: { announce: true },
    [adminsOnlyMine]: { announce: true, admin: true },
    [left]: { removed: true },
    [community]: { community: true },
    [noMeta]: { noMeta: true },
  };
  let wpp = fakeWpp({ groups });
  let page = newPage(wpp);
  let r = await page.__yajesWa.checkGroup(open);
  check("group: member of an open group -> yes", r.state === "yes" && r.wid === open, r);
  r = await page.__yajesWa.checkGroup(adminsOnly);
  check("group: only admins send, not admin -> no (admins_only)", r.state === "no" && r.why === "admins_only", r);
  r = await page.__yajesWa.checkGroup(adminsOnlyMine);
  check("group: only admins send, you are admin -> yes", r.state === "yes", r);
  r = await page.__yajesWa.checkGroup(left);
  check("group: left or removed -> no (not_member)", r.state === "no" && r.why === "not_member", r);
  r = await page.__yajesWa.checkGroup(community);
  check("group: community parent -> no (community)", r.state === "no" && r.why === "community", r);
  r = await page.__yajesWa.checkGroup("120363999999999999@g.us");
  check("group: not in this account -> no (not_found)", r.state === "no" && r.why === "not_found", r);
  r = await page.__yajesWa.checkGroup(noMeta);
  check("group: no group details yet -> unknown", r.state === "unknown", r);
  r = await page.__yajesWa.checkGroup("966559577588");
  check("group check of a phone number -> unknown", r.state === "unknown" && r.why === "not_a_group", r);
  page = newPage(fakeWpp({ groups, signedIn: false }));
  r = await page.__yajesWa.checkGroup(open);
  check("group check while signed out -> unknown (never no)", r.state === "unknown" && r.why === "logged_out", r);
  page = newPage(fakeWpp({ groups, groupFindDelayMs: 300 }));
  r = await page.__yajesWa.checkGroup("120363999999999998@g.us", 50);
  check("group lookup timeout -> unknown", r.state === "unknown" && r.why === "timeout", r);
  page = newPage(fakeWpp({ groups, groupApi: false }));
  r = await page.__yajesWa.checkGroup(adminsOnly);
  check("group: without WPP.group the page's own participants answer", r.state === "no" && r.why === "admins_only", r);

  // Sending to groups: checked, sent with WhatsApp's acknowledgement, ticks keyed by the message id.
  wpp = fakeWpp({ groups });
  page = newPage(wpp);
  r = await viaRunTake(page, () => page.__yajesWa.sendText(open, "مرحبا يا مجموعة", { linkPreview: true }));
  check("group text -> sent with id and key", r && r.ok && r.value.state === "sent" && r.value.id === "true_" + open + "_ABC" && r.value.key === "ABC", r);
  check("group text reaches the group id unchanged", wpp.sent.length === 1 && wpp.sent[0].to === open && wpp.sent[0].text === "مرحبا يا مجموعة" && wpp.sent[0].opts.waitForAck === true, wpp.sent);
  r = await page.__yajesWa.sendText(adminsOnly, "hi");
  check("group text to admins-only -> no with why, nothing sent", r.state === "no" && r.stage === "check" && r.why === "admins_only" && wpp.sent.length === 1, r);
  r = await page.__yajesWa.sendText("120363999999999999@g.us", "hi");
  check("group text to a missing group -> no (not_found), nothing sent", r.state === "no" && r.why === "not_found" && wpp.sent.length === 1, r);
  r = await page.__yajesWa.sendFile(open, { data: "data:image/png;base64,AA==", type: "image", caption: "c" });
  check("group file -> sent", r.state === "sent" && wpp.sent.length === 2 && wpp.sent[1].to === open, r);
  r = await page.__yajesWa.sendPoll(open, { name: "Q", choices: ["a", "b"] });
  check("group poll -> sent", r.state === "sent" && wpp.sent.length === 3, r);
  r = await page.__yajesWa.sendFile(left, { data: "data:image/png;base64,AA==", type: "image" });
  check("group file after being removed -> no (not_member)", r.state === "no" && r.why === "not_member" && wpp.sent.length === 3, r);
  r = await page.__yajesWa.sendText(noMeta, "hi");
  check("group not checkable -> error at check (old path may try)", r.state === "error" && r.stage === "check" && wpp.sent.length === 3, r);
  r = await page.__yajesWa.sendText(open, "hi", { typingMs: 1200 });
  check("typing in a group only when asked", r.state === "sent" && wpp.typing.length === 1 && wpp.typing[0].id === open, wpp.typing);
  page.__yajesWa.takeAcks();
  wpp.fire("chat.msg_ack_change", { ack: 2, ids: [{ id: "ABC", fromMe: true, _serialized: "true_" + open + "_ABC_966500000000@c.us" }] });
  const acks = JSON.parse(page.__yajesWa.takeAcks());
  check("group delivered tick is kept by message id", acks.length === 1 && acks[0][0] === "ABC" && acks[0][1] === 2, acks);
  r = await page.__yajesWa.check(open);
  check("number check of a group id still unknown (unchanged)", r.state === "unknown" && r.why === "not_a_phone", r);
}

// wa-probe.js: the one look at the page that WaReadiness classifies. Mock documents for each WhatsApp Web state.
function probePage(state) {
  const ids = state.ids || [];
  const selectors = state.selectors || [];
  const document = state.noBody ? { body: null, getElementById: () => null, querySelector: () => null } : {
    body: { innerText: state.text || "" },
    getElementById: (id) => (ids.includes(id) ? {} : null),
    querySelector: (sel) => (selectors.some((s) => sel.indexOf(s) >= 0) ? {} : null),
  };
  const context = { JSON, String, location: { href: "https://web.whatsapp.com/" }, document };
  context.window = context;
  context.globalThis = context;
  if (state.loader) {
    context.Debug = { VERSION: "2.3000.1060104176" };
    context.require = function () {};
  }
  if (state.wpp) context.WPP = state.wpp;
  if (state.bridge) context.__yajesWa = { version: state.bridge };
  vm.createContext(context);
  return JSON.parse(vm.runInContext(probeSource, context));
}

function probeTests() {
  let p = probePage({ noBody: true });
  check("probe: page without body -> loading", p.dom === "loading" && p.wpp === "missing" && !p.err, p);
  p = probePage({ ids: ["app"], loader: true });
  check("probe: WhatsApp starting -> loading, loader there", p.dom === "loading" && p.loader === true && p.wa === "2.3000.1060104176", p);
  p = probePage({ selectors: ["[data-ref]"], loader: true });
  check("probe: QR page -> qr", p.dom === "qr", p);
  p = probePage({ ids: ["side"], loader: true, wpp: { isReady: true, conn: { isAuthenticated: () => true, isMainReady: () => true } }, bridge: 2 });
  check("probe: chats + wa-js ready + bridge -> chats, auth, bridge 2", p.dom === "chats" && p.wpp === "ready" && p.auth === true && p.main === true && p.bridge === 2, p);
  p = probePage({ ids: ["pane-side"], loader: true, wpp: { isReady: false } });
  check("probe: chats while wa-js loads -> wpp loading, auth unknown", p.dom === "chats" && p.wpp === "loading" && p.auth === null, p);
  p = probePage({ ids: ["side"], loader: true, wpp: { isReady: true, conn: { isAuthenticated: () => { throw new Error("x"); } } } });
  check("probe: wa-js throwing -> auth unknown, no error", p.auth === null && !p.err, p);
  p = probePage({ text: "WhatsApp is open in another window. Click Use here to use WhatsApp in this window.", loader: true });
  check("probe: open in another window -> elsewhere", p.dom === "elsewhere", p);
  p = probePage({ text: "واتساب مفتوح في نافذة أخرى. انقر على استخدام هنا", loader: true });
  check("probe: open in another window (Arabic) -> elsewhere", p.dom === "elsewhere", p);
  p = probePage({ text: "something else" });
  check("probe: unrelated page -> other, no loader", p.dom === "other" && p.loader === false, p);
}

function fmarkFunction(name) {
  const start = fmarkSource.indexOf("window.FMARK." + name + " = async function");
  if (start < 0) throw new Error("FMARK." + name + " not found");
  let depth = 0;
  let i = fmarkSource.indexOf("{", start);
  for (; i < fmarkSource.length; i++) {
    if (fmarkSource[i] === "{") depth++;
    else if (fmarkSource[i] === "}" && --depth === 0) break;
  }
  return fmarkSource.slice(start, i + 1) + ";";
}

function fakeStore(protocol) {
  const calls = [];
  class USyncQuery {
    constructor() { this.users = []; }
    withUser(u) { this.users.push(u); return this; }
    withLidProtocol() { calls.push("lid"); return this; }
    withBusinessProtocol() { calls.push("business"); return this; }
    withDisappearingModeProtocol() { calls.push("disappearing"); return this; }
    withContactProtocol() { calls.push("contact"); return this; }
    async execute() { return { list: this.users.map((u) => ({ id: u.id, lid: "123@lid", contact: { type: "in" } })), calls: calls.slice() }; }
  }
  USyncQuery.prototype[protocol] = function () { calls.push(protocol); return this; };
  class USyncUser {
    withId(id) { this.id = id; return this; }
    withPhone(p) { this.phone = p; return this; }
    withLid(l) { this.lid = l; return this; }
  }
  const wid = (s) => ({ toString: () => s, isLid: () => s.endsWith("@lid"), isUser: () => s.endsWith("@c.us") });
  return {
    calls,
    optionsCheckNumberQuery: { USyncQuery },
    optionsCheckNumberUser: { USyncUser },
    WidFactory: { createWid: wid, createUserWid: wid },
    ApiContact: { getCurrentLid: () => null },
  };
}

async function fmarkTests() {
  for (const protocol of ["withTextStatusProtocol", "withStatusProtocol"]) {
    const label = protocol === "withTextStatusProtocol" ? "current WhatsApp Web (2.3000.106x)" : "older WhatsApp Web";
    const store = fakeStore(protocol);
    const context = { Store: store, Promise, JSON, String, Array, console };
    context.window = context;
    context.window.FMARK = {};
    vm.createContext(context);
    vm.runInContext(fmarkFunction("checkListNumbers") + fmarkFunction("checkNumberStatus") + fmarkFunction("checkNumberStatus3"), context);
    let error = null;
    let result = null;
    try {
      result = await context.window.FMARK.checkListNumbers(["966559577588@c.us"]);
    } catch (e) {
      error = e.message;
    }
    check("FMARK.checkListNumbers on " + label + " does not throw", !error, error);
    check("FMARK.checkListNumbers on " + label + " asks the status protocol it has", result && result.calls.includes(protocol), result && result.calls);
    const status = await context.window.FMARK.checkNumberStatus("966559577588@c.us");
    check("FMARK.checkNumberStatus on " + label + " -> true for a number on WhatsApp", status === true, status);
    let status3Error = null;
    try {
      await context.window.FMARK.checkNumberStatus3("966559577588@c.us", []);
    } catch (e) {
      status3Error = e.message;
    }
    check("FMARK.checkNumberStatus3 on " + label + " does not throw", !status3Error, status3Error);
  }
}

(async () => {
  await bridgeTests();
  await groupTests();
  probeTests();
  await fmarkTests();
  const failed = results.filter((r) => !r.ok);
  const lines = ["## WhatsApp number check and sending (wa-bridge) tests", "", `${results.length - failed.length} of ${results.length} passed`, ""];
  for (const r of results) lines.push(`- ${r.ok ? "pass" : "FAIL"}: ${r.name}${r.ok ? "" : " -> " + JSON.stringify(r.detail)}`);
  const text = lines.join("\n") + "\n";
  process.stdout.write(text);
  if (process.env.WA_BRIDGE_TEST_REPORT) fs.writeFileSync(process.env.WA_BRIDGE_TEST_REPORT, text, "utf8");
  process.exit(failed.length ? 1 : 0);
})().catch((e) => {
  console.error(e);
  process.exit(2);
});
