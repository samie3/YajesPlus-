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
  const messages = {}; // id -> message model (what WhatsApp Web keeps in the chat)
  const chats = {}; // chat id -> [message]
  let counter = 0;
  const w = {
    sent,
    messages,
    chats,
    isReady: options.ready !== false,
    conn: {
      isAuthenticated: () => options.signedIn !== false,
      isMainReady: () => options.mainReady !== false,
    },
    contact: {
      queryExists: async (id) => {
        if (options.queryDelayMs) await new Promise((r) => setTimeout(r, options.queryDelayMs));
        if (options.queryThrows) throw new Error(options.queryThrows);
        const digits = id.split("@")[0];
        if (!(options.onWhatsApp || []).includes(digits)) return null;
        // WhatsApp may answer with its own chat id for the number (options.widFor), not the one built from the digits.
        const wid = (options.widFor && options.widFor[digits]) || id;
        return { wid: { _serialized: wid }, lid: options.lidFor ? { _serialized: options.lidFor[digits] } : undefined, biz: options.biz === true };
      },
    },
    chat: {
      sendTextMessage: async (to, text, opts) => {
        if (options.sendThrows) throw new Error(options.sendThrows);
        sent.push({ to, text, opts });
        const id = "true_" + to + "_" + (counter++ === 0 ? "ABC" : "M" + counter);
        if (options.dropFromChat) {
          // wa-js answered, but the message never made it into the chat.
          return { id, ack: 0, sendMsgResult: { messageSendResult: options.sendResult || "OK" } };
        }
        const msg = { id: { _serialized: id, fromMe: true }, body: text, t: Math.floor(Date.now() / 1000), ack: options.sendAck === undefined ? 1 : options.sendAck };
        messages[id] = msg;
        (chats[to] = chats[to] || []).push(msg);
        if (options.ackLater !== undefined) setTimeout(() => (msg.ack = options.ackLater), options.ackLaterMs || 30);
        return { id, ack: msg.ack, sendMsgResult: options.sendResult === undefined ? { messageSendResult: "OK" } : options.sendResult };
      },
      getMessageById: async (id) => messages[id] || null,
      get: (chatId) => (chats[chatId] ? { msgs: { getModelsArray: () => chats[chatId].slice() } } : null),
      getMessages: async (chatId) => (chats[chatId] || []).slice(),
    },
    // A message the vendor path put in the chat (FMARK), for confirm().
    vendorMessage(chatId, text, ack, ageSeconds) {
      const msg = { id: { _serialized: "vendor_" + counter++, fromMe: true }, body: text, t: Math.floor(Date.now() / 1000) - (ageSeconds || 0), ack };
      (chats[chatId] = chats[chatId] || []).push(msg);
      return msg;
    },
  };
  return w;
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

  // Sending: "sent" only with the server's confirmation (ack >= 1).
  let wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  r = await viaRunTake(page, () => page.__yajesWa.sendText("966559577588", "السلام عليكم `test` ${x}\nline 2", { linkPreview: false }));
  check("send, server ack 1 -> sent with id and ack", r && r.ok && r.value.state === "sent" && r.value.id === "true_966559577588@c.us_ABC" && r.value.ack === 1, r);
  check("raw send result is returned for the log", r && r.value.raw && r.value.raw.sendMsgResult === "OK" && r.value.raw.ack === 1, r && r.value);
  check("text reaches WhatsApp unchanged", wpp.sent.length === 1 && wpp.sent[0].text === "السلام عليكم `test` ${x}\nline 2", wpp.sent);
  check("send options: createChat, waitForAck, link preview off when asked", wpp.sent[0].opts.createChat === true && wpp.sent[0].opts.waitForAck === true && wpp.sent[0].opts.linkPreview === false, wpp.sent[0].opts);
  r = await page.__yajesWa.sendText("966500000000", "hi");
  check("send to no account -> no, nothing sent", r.state === "no" && wpp.sent.length === 1, r);

  // The owner's 1.0.15 report: "Sent" in the app, nothing on the phone. A message that stays at ack 0 (clock icon in
  // the chat) is pending, never "sent".
  wpp = fakeWpp({ onWhatsApp: owner, sendAck: 0 });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "Ramadan Kareem. Our Ramadan offer is here", { ackMs: 120, ackStepMs: 20 });
  check("ack stays 0 (clock) -> pending, not sent", r.state === "pending" && r.ack === 0, r);
  check("pending message is in the chat (clock icon), inChat true", r.inChat === true, r);
  wpp = fakeWpp({ onWhatsApp: owner, sendAck: 0, ackLater: 1, ackLaterMs: 40 });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966561707319", "hi", { ackMs: 500, ackStepMs: 20 });
  check("ack 0 then server ack 1 -> sent", r.state === "sent" && r.ack === 1 && r.inChat === true, r);
  wpp = fakeWpp({ onWhatsApp: owner, sendAck: 0, ackLater: -1, ackLaterMs: 30 });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "hi", { ackMs: 500, ackStepMs: 20 });
  check("ack -1 (error) -> error at send", r.state === "error" && r.stage === "send" && r.ack === -1, r);
  wpp = fakeWpp({ onWhatsApp: owner, sendResult: { messageSendResult: "ERROR_NETWORK" } });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("WhatsApp send result ERROR_NETWORK -> error at send, not sent", r.state === "error" && r.stage === "send" && r.why === "ERROR_NETWORK", r);
  wpp = fakeWpp({ onWhatsApp: owner, dropFromChat: true });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "hi", { ackMs: 100, ackStepMs: 20 });
  check("message never appears in the chat -> pending with inChat false", r.state === "pending" && r.inChat === false, r);

  // Readiness: signed in but the main screen not loaded yet -> not ready (messages would sit in a queue).
  wpp = fakeWpp({ onWhatsApp: owner, mainReady: false });
  page = newPage(wpp);
  check("signed in, main screen loading -> state loading", page.__yajesWa.state() === "loading");
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("send before the main screen is ready -> error at check, nothing sent", r.state === "error" && r.stage === "check" && wpp.sent.length === 0, r);

  // The chat id comes from WhatsApp's answer (queryExists wid), e.g. a number WhatsApp knows under another id.
  wpp = fakeWpp({ onWhatsApp: owner, widFor: { "966559577588": "966559577588@c.us" }, lidFor: { "966559577588": "12345678901234@lid" } });
  page = newPage(wpp);
  r = await page.__yajesWa.check("966559577588");
  check("check returns wid and lid from WhatsApp", r.wid === "966559577588@c.us" && r.lid === "12345678901234@lid", r);
  wpp = fakeWpp({ onWhatsApp: owner, widFor: { "966561707319": "966561707319@c.us-moved" } });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966561707319", "hi");
  check("send goes to the wid WhatsApp answered, not the digits", wpp.sent.length === 1 && wpp.sent[0].to === "966561707319@c.us-moved" && r.wid === "966561707319@c.us-moved", wpp.sent);

  page = newPage(fakeWpp({ signedIn: false }));
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("send while signed out -> error at check (old path may try)", r.state === "error" && r.stage === "check", r);
  wpp = fakeWpp({ onWhatsApp: owner, sendThrows: "socket closed" });
  page = newPage(wpp);
  r = await page.__yajesWa.sendText("966559577588", "hi");
  check("send error -> error at send (never retried)", r.state === "error" && r.stage === "send", r);

  // confirm(): a message sent through the old (vendor) path, looked up in the chat itself.
  const since = Math.floor(Date.now() / 1000);
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  wpp.vendorMessage("966559577588@c.us", "Ramadan Kareem. Offer", 2);
  r = await page.__yajesWa.confirm("966559577588", "Ramadan  Kareem.\r\nOffer", since, { ms: 100, stepMs: 20 });
  check("confirm: vendor message in the chat with ack 2 -> sent", r.state === "sent" && r.ack === 2, r);
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  wpp.vendorMessage("966559577588@c.us", "Offer", 0);
  r = await page.__yajesWa.confirm("966559577588", "Offer", since, { ms: 80, stepMs: 20 });
  check("confirm: stuck with the clock icon -> pending", r.state === "pending" && r.ack === 0, r);
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  wpp.vendorMessage("966559577588@c.us", "Offer", 3, 3600);
  r = await page.__yajesWa.confirm("966559577588", "Offer", since, { ms: 60, stepMs: 20 });
  check("confirm: only an older copy of the text in the chat -> missing", r.state === "missing", r);
  r = await page.__yajesWa.confirm("966561707319", "Offer", since, { ms: 60, stepMs: 20 });
  check("confirm: nothing in the chat -> missing", r.state === "missing", r);
  wpp = fakeWpp({ onWhatsApp: owner });
  page = newPage(wpp);
  wpp.vendorMessage("966559577588@c.us", "", 1);
  r = await page.__yajesWa.confirm("966559577588", "", since, { ms: 60, stepMs: 20 });
  check("confirm: media (no text) found by time -> sent", r.state === "sent", r);
  page = newPage(fakeWpp({ ready: false }));
  r = await page.__yajesWa.confirm("966559577588", "Offer", since);
  check("confirm: helper not ready -> unknown (shown as not confirmed)", r.state === "unknown", r);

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

  // A page still holding the 1.0.15 bridge (version 1) gets the new one.
  page = newPage(fakeWpp({ onWhatsApp: owner }));
  page.__yajesWa = { version: 1, state: () => "ready" };
  vm.runInContext(bridgeSource, page);
  check("version 1 bridge is replaced by version 2", page.__yajesWa.version === 2 && typeof page.__yajesWa.confirm === "function");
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
