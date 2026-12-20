// Run page (YajesPlus/WebUI/pages/campaign-run.js) regression tests for the 1.0.15 report: filter chips "All 0" while
// the table showed a row of an earlier campaign, the second number missing, and a red progress bar with nothing failed.
// Loads the real page script with a small stand-in for the app shell and replays the messages the app sends.
// Run: node tools/tests/campaign-run/run-page.test.js   (exit code 1 on any failure)
"use strict";
const fs = require("fs");
const path = require("path");
const vm = require("vm");

const root = path.resolve(__dirname, "../../..");
const source = fs.readFileSync(path.join(root, "YajesPlus/WebUI/pages/campaign-run.js"), "utf8");
const results = [];

function check(name, ok, detail) {
  results.push({ name, ok: !!ok, detail });
}

function newPage(state) {
  const pages = {};
  const sent = [];
  const page = {
    state, // what "campaign-run.state" answers (the app's ledger)
    sent,
    pages,
    renders: 0,
  };
  const ui = {
    // Every key "translates" to itself in brackets (the page falls back when a key has no text).
    t: (key, vars) => "[" + key + "]" + (vars ? JSON.stringify(vars) : ""),
    esc: (s) => String(s == null ? "" : s).replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c])),
    icon: (name) => "<i data-icon='" + name + "'></i>",
    num: (n) => String(n),
    formatDate: (s) => String(s),
    emptyState: () => "<div class='empty'></div>",
    render: () => { page.renders++; },
    toast: () => {},
    navigate: () => {},
    confirmAction: () => {},
    showModal: () => {},
    bridge: {
      send: (type, payload) => {
        sent.push(type);
        if (type === "campaign-run.state") return Promise.resolve(JSON.parse(JSON.stringify(page.state)));
        return Promise.resolve({ ok: true });
      },
    },
  };
  const context = {
    window: {},
    location: { hash: "#somewhere-else" },
    document: { getElementById: () => null, querySelector: () => null },
    setTimeout,
    clearTimeout,
    Promise,
    JSON,
    Math,
    Number,
    String,
    Array,
    Date,
    console,
  };
  context.window.YAJES = {
    ui,
    registerToolPage: (name, def) => { pages[name] = def; },
  };
  vm.createContext(context);
  vm.runInContext(source, context);
  page.event = (message) => context.window.YAJES.events.campaignRun(message);
  page.html = () => pages["campaign-run"].render();
  return page;
}

function chipCount(html, filter) {
  const m = new RegExp('data-filter="' + filter + '">[^<]*<span class="count">(\\d+)</span>').exec(html);
  return m ? Number(m[1]) : null;
}

function tableTargets(html) {
  const out = [];
  const re = /<td class="cr-c-target"><bdi class="mono" dir="ltr">([^<]*)<\/bdi>/g;
  let m;
  while ((m = re.exec(html))) out.push(m[1]);
  return out;
}

function barWidth(html, kind) {
  const m = new RegExp('cr-bar-' + kind + '" style="width:([0-9.]+)%').exec(html);
  return m ? Number(m[1]) : null;
}

const row = (target, outcome, reason) => ({ target, name: "", sender: "", outcome, reason, at: "2026-12-20T22:36:00", text: outcome === "sent" ? "Ramadan Kareem. Our Ramadan offer is here" : "" });
const info = (id, extra) => Object.assign({ active: true, id, name: "Ramadan", kind: "contacts", state: "running", connection: "connected", total: 2, done: 0, sent: 0, pending: 0, failed: 0, skipped: 0, notSent: 0, remaining: 2, percent: 0, elapsed: 0, eta: -1 }, extra || {});

(async () => {
  // 1) The screenshot: campaign A showed row #1 "Sent"; then campaign B (both numbers skipped, ended within one tick)
  //    pushed counters only. The page must not keep A's row and must fetch B's rows.
  let page = newPage({ run: info("B", { state: "finished", done: 2, skipped: 2, remaining: 0, percent: 100 }), rows: [row("966559577588", "skipped", "Cooldown"), row("966561707319", "skipped", "Cooldown")] });
  page.event({ type: "campaign-run", run: info("A", { done: 1, sent: 1, remaining: 1, percent: 50 }), rowBase: 0, rows: [row("966559577588", "sent", "Success")] });
  let html = page.html();
  check("campaign A: one row, chip All 1, Sent 1", tableTargets(html).length === 1 && chipCount(html, "all") === 1 && chipCount(html, "sent") === 1, html.slice(0, 200));
  page.event({ type: "campaign-run", run: info("B", { state: "finished", done: 2, skipped: 2, remaining: 0, percent: 100 }), rowBase: 0, rows: [] });
  check("campaign B counters without rows: the page asks the app for all rows again", page.sent.includes("campaign-run.state"), page.sent);
  await new Promise((r) => setTimeout(r, 10));
  html = page.html();
  check("after the reload: table shows B's two numbers (second number present)", JSON.stringify(tableTargets(html).sort()) === JSON.stringify(["966559577588", "966561707319"]), tableTargets(html));
  check("after the reload: chips match the counters (All 2, Skipped 2, Sent 0)", chipCount(html, "all") === 2 && chipCount(html, "skipped") === 2 && chipCount(html, "sent") === 0, [chipCount(html, "all"), chipCount(html, "skipped"), chipCount(html, "sent")]);
  check("after the reload: no row of campaign A left", !html.includes("Ramadan Kareem. Our Ramadan offer is here"));
  check("skipped rows show the cooldown reason", html.includes("run.reason.Cooldown"));

  // 2) Progress bar: nothing failed -> no red segment; skipped is its own (grey) segment.
  check("nothing failed: red (failed) segment has width 0", barWidth(html, "failed") === 0, barWidth(html, "failed"));
  check("skipped segment carries the skipped share", barWidth(html, "skipped") === 100, barWidth(html, "skipped"));
  check("no old combined red segment", !html.includes("cr-bar-other"));

  // 3) Rows arriving one by one with their index; counters and chips stay equal.
  page = newPage({ run: info("C"), rows: [] });
  page.event({ type: "campaign-run", run: info("C", { done: 1, sent: 1, remaining: 1, percent: 50 }), rowBase: 0, rows: [row("966559577588", "sent", "Success")] });
  page.event({ type: "campaign-run", run: info("C", { state: "finished", done: 2, sent: 1, pending: 1, remaining: 0, percent: 100 }), rowBase: 1, rows: [row("966561707319", "pending", "Pending")] });
  html = page.html();
  check("rows in order: both numbers in the table", tableTargets(html).length === 2, tableTargets(html));
  check("pending chip and count shown", chipCount(html, "pending") === 1 && html.includes("cr-chip cr-pending"), chipCount(html, "pending"));
  check("pending counter shown in the progress head", html.includes("cr-stat-pending"));
  check("pending segment amber, sent segment 50%", barWidth(html, "pending") === 50 && barWidth(html, "sent") === 50, [barWidth(html, "pending"), barWidth(html, "sent")]);
  check("no reload needed when nothing was missed", !page.sent.includes("campaign-run.state"), page.sent);

  // 4) A row index gap (a message the page missed) -> reload.
  page = newPage({ run: info("D", { done: 2, sent: 2, remaining: 0 }), rows: [row("966559577588", "sent", "Success"), row("966561707319", "sent", "Success")] });
  page.event({ type: "campaign-run", run: info("D", { done: 2, sent: 2, remaining: 0 }), rowBase: 1, rows: [row("966561707319", "sent", "Success")] });
  check("row gap: the page reloads", page.sent.includes("campaign-run.state"));
  await new Promise((r) => setTimeout(r, 10));
  html = page.html();
  check("row gap: after the reload both rows are shown", tableTargets(html).length === 2 && chipCount(html, "all") === 2);

  // 5) The composer preview fills variables with the same rules as the app (MessageVariables.TidyAfterEmptyVariable).
  const mv = require(path.join(root, "YajesPlus/WebUI/message-variables.js"));
  const fill = (text, name) => mv.expand(text, { name: name || "", number: "966559577588" });
  check("preview: 'Ramadan Kareem, [NAME]. Offer' with no name -> 'Ramadan Kareem. Offer'", fill("Ramadan Kareem, [NAME]. Our Ramadan offer is here") === "Ramadan Kareem. Our Ramadan offer is here", fill("Ramadan Kareem, [NAME]. Our Ramadan offer is here"));
  check("preview: with a name unchanged", fill("Ramadan Kareem, [NAME]. Offer", "Sara") === "Ramadan Kareem, Sara. Offer");
  check("preview: Arabic comma dropped", fill("رمضان كريم، [الاسم]. عرضنا") === "رمضان كريم. عرضنا", fill("رمضان كريم، [الاسم]. عرضنا"));
  check("preview: '[NAME], your order' -> 'your order'", fill("[NAME], your order is ready") === "your order is ready", fill("[NAME], your order is ready"));
  check("preview: ellipsis kept", fill("Wait... [NAME]") === "Wait...", fill("Wait... [NAME]"));
  check("preview: 'Hello [NAME],\n\nOffer.' keeps lines", fill("Hello [NAME],\n\nOffer.") === "Hello,\n\nOffer.", fill("Hello [NAME],\n\nOffer."));

  const failed = results.filter((r) => !r.ok);
  const lines = ["## Run page tests (campaign-run.js)", "", `${results.length - failed.length} of ${results.length} passed`, ""];
  for (const r of results) lines.push(`- ${r.ok ? "pass" : "FAIL"}: ${r.name}${r.ok ? "" : " -> " + JSON.stringify(r.detail)}`);
  const text = lines.join("\n") + "\n";
  process.stdout.write(text);
  if (process.env.RUN_PAGE_TEST_REPORT) fs.writeFileSync(process.env.RUN_PAGE_TEST_REPORT, text, "utf8");
  process.exit(failed.length ? 1 : 0);
})().catch((e) => {
  console.error(e);
  process.exit(2);
});
