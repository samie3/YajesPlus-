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
  return {
    sent,
    isReady: options.ready !== false,
    conn: { isAuthenticated: () => options.signedIn !== false },
    contact: {
      queryExists: async (id) => {
        if (options.queryDelayMs) await new Promise((r) => setTimeout(r, options.queryDelayMs));
        if (options.queryThrows) throw new Error(options.queryThrows);
        return (options.onWhatsApp || []).includes(id.split("@")[0]) ? { wid: { _serialized: id }, biz: options.biz === true } : null;
      },
    },
    chat: {
      sendTextMessage: async (to, text, opts) => {
        if (options.sendThrows) throw new Error(options.sendThrows);
        sent.push({ to, text, opts });
        return { id: { _serialized: "true_" + to + "_ABC" }, ack: 0 };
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
