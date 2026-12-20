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
  check("bridge version 2", page.__yajesWa.version === 2, page.__yajesWa.version);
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
  check("version 1 bridge is replaced by version 2", page.__yajesWa.version === 2 && typeof page.__yajesWa.sendFile === "function", page.__yajesWa.version);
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
