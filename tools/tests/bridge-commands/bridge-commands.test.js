// 1.0.23 (P0.6): bridge command coverage. Every command the Web UI sends to the app (bridge.send("name", ...)) must have
// a handler in the app (a `case "name":` in YajesPlus/**/*.cs); a command without one always fails with "Unknown
// command" on a real PC (the Active members Clear / Export buttons did, until 1.0.23). The commands of the controls
// the owner listed (Start / Stop / Pause / Resume campaign, multi-number send, Connect WhatsApp, Warm-Up, Schedule
// campaign) are checked one by one on both sides, with the payload fields they depend on.
// Run: node tools/tests/bridge-commands/bridge-commands.test.js   (exit code 1 on any failure)
"use strict";
const fs = require("fs");
const path = require("path");

const root = path.resolve(__dirname, "../../..");
const webui = path.join(root, "YajesPlus", "WebUI");
const results = [];

function check(name, ok, detail) {
  results.push({ name, ok: !!ok, detail: detail || "" });
}

function walk(dir, ext, out) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      if (entry.name === "bin" || entry.name === "obj") continue;
      walk(full, ext, out);
    } else if (entry.name.endsWith(ext)) out.push(full);
  }
  return out;
}

const jsFiles = walk(webui, ".js", []).filter((f) => !/[\\/]i18n[^\\/]*\.js$/.test(f));
const csFiles = walk(path.join(root, "YajesPlus"), ".cs", []);
const js = {};
for (const file of jsFiles) js[path.relative(root, file).replace(/\\/g, "/")] = fs.readFileSync(file, "utf8");
const cs = {};
for (const file of csFiles) cs[path.relative(root, file).replace(/\\/g, "/")] = fs.readFileSync(file, "utf8");
const allCs = Object.values(cs).join("\n");

// ----- every literal command the Web UI sends ---------------------------------------------------------------------
const sent = new Map();
const sendRe = /bridge\.send\(\s*(["'`])([A-Za-z0-9_.\-:]+)\1/g;
for (const [file, text] of Object.entries(js)) {
  let m;
  while ((m = sendRe.exec(text))) {
    if (!sent.has(m[2])) sent.set(m[2], new Set());
    sent.get(m[2]).add(file);
  }
}
// Commands chosen at run time from literal names (a ? "x" : "y") are found by the scan above too.
const pickRe = /bridge\.send\(\s*[^,"'`]+\?\s*["']([A-Za-z0-9_.\-:]+)["']\s*:\s*["']([A-Za-z0-9_.\-:]+)["']/g;
for (const [file, text] of Object.entries(js)) {
  let m;
  while ((m = pickRe.exec(text))) {
    for (const name of [m[1], m[2]]) {
      if (!sent.has(name)) sent.set(name, new Set());
      sent.get(name).add(file);
    }
  }
}
// Local wrappers (function send(type, payload) { return ui.bridge.send(type, ...) }): their literal calls count too.
for (const [file, text] of Object.entries(js)) {
  const wrapperRe = /function\s+([A-Za-z_$][\w$]*)\s*\(\s*(type|command|name)\b[^)]*\)\s*\{([^}]*)bridge\.send\(\s*\2\b/g;
  let w;
  while ((w = wrapperRe.exec(text))) {
    const callRe = new RegExp("\\b" + w[1].replace(/\$/g, "\\$") + "\\(\\s*[\"']([A-Za-z0-9_.\\-:]+)[\"']", "g");
    let c;
    while ((c = callRe.exec(text))) {
      if (!sent.has(c[1])) sent.set(c[1], new Set());
      sent.get(c[1]).add(file + " (" + w[1] + ")");
    }
  }
}
// p0.js chooses the accounts command from its button (connect / show / connect-all).
for (const [file, text] of Object.entries(js)) {
  const choose = /var command = action === "connect-all" \? "(accounts\.connect-all)" : action === "show" \? "(accounts\.show)" : "(accounts\.connect)";/.exec(text);
  if (choose) for (const name of choose.slice(1)) { if (!sent.has(name)) sent.set(name, new Set()); sent.get(name).add(file); }
}

const handled = new Set();
const caseRe = /case\s+"([A-Za-z0-9_.\-:]+)"\s*:/g;
let cm;
while ((cm = caseRe.exec(allCs))) handled.add(cm[1]);
// Handled outside a switch (OnWebCommandReceived: `type == "ready"`).
if (/type\s*==\s*"ready"/.test(allCs)) handled.add("ready");

check("the Web UI sends commands (scanner works)", sent.size > 100, sent.size + " commands");
check("the app handles commands (scanner works)", handled.size > 100, handled.size + " handlers");
const missing = [...sent.keys()].filter((name) => !handled.has(name)).sort();
for (const name of missing) check("handler for " + name, false, "sent by " + [...sent.get(name)].join(", ") + " but no `case \"" + name + "\":` in the app");
check("every command the Web UI sends has a handler in the app", missing.length === 0, missing.join(", "));

// Tool command prefixes: a command starting with a registered prefix goes to that prefix's handler, which must list it.
const prefixes = [];
const prefixRe = /RegisterToolCommands\(\s*"([^"]+)"/g;
let pm;
while ((pm = prefixRe.exec(allCs))) prefixes.push(pm[1]);
check("tool command prefixes registered", prefixes.includes("schedules.") && prefixes.includes("background.") && prefixes.includes("active-members."), prefixes.join(" "));

// ----- the controls the owner listed --------------------------------------------------------------------------------
function sentFrom(name, fileHint) {
  const files = sent.get(name);
  return !!files && (!fileHint || [...files].some((f) => f.indexOf(fileHint) >= 0));
}
function handledIn(name, fileHint) {
  const re = new RegExp('case\\s+"' + name.replace(/[.\-]/g, "\\$&") + '"\\s*:');
  return Object.entries(cs).some(([file, text]) => (!fileHint || file.indexOf(fileHint) >= 0) && re.test(text));
}
const required = [
  // [what the owner calls it, command, Web UI file, app file]
  ["Start campaign (Send page)", "campaign.start", "pages/quick-send.js", "YajesForm.Campaign.cs"],
  ["Start campaign (launch panel)", "campaign.start", "app.js", "YajesForm.Campaign.cs"],
  ["Start sending (run page)", "campaign-run.start", "campaign-run.js", "YajesForm.CampaignRun.cs"],
  ["Pause campaign", "campaign-run.pause", "campaign-run.js", "YajesForm.CampaignRun.cs"],
  ["Resume campaign", "campaign-run.resume", "campaign-run.js", "YajesForm.CampaignRun.cs"],
  ["Stop campaign", "campaign-run.stop", "campaign-run.js", "YajesForm.CampaignRun.cs"],
  ["Campaign progress", "campaign-run.state", "campaign-run.js", "YajesForm.CampaignRun.cs"],
  ["Connect WhatsApp (one account)", "accounts.connect", "p0.js", "YajesForm.WebBridge.cs"],
  ["Connect WhatsApp (all accounts)", "accounts.connect-all", "p0.js", "YajesForm.WebBridge.cs"],
  ["Connect WhatsApp (show the QR code)", "accounts.show", "p0.js", "YajesForm.WebBridge.cs"],
  ["WhatsApp accounts and live status", "accounts.state", "p0.js", "YajesForm.WebBridge.cs"],
  ["Warm-Up start", "warm-up.start", "", "YajesForm.WarmUp.cs"],
  ["Warm-Up pause", "warm-up.pause", "", "YajesForm.WarmUp.cs"],
  ["Warm-Up stop", "warm-up.stop", "", "YajesForm.WarmUp.cs"],
  ["Warm-Up accounts (every account)", "warm-up.accounts", "", "YajesForm.WarmUp.cs"],
  ["Scheduled sends list", "schedules.list", "schedules.js", "YajesForm.Schedules.cs"],
  ["Schedule edit (time zone, repeat)", "schedules.save", "schedules.js", "YajesForm.Schedules.cs"],
  ["Schedule send now", "schedules.startnow", "schedules.js", "YajesForm.Schedules.cs"],
  ["Schedule delete", "schedules.delete", "schedules.js", "YajesForm.Schedules.cs"],
  ["Schedule catch-up list", "schedules.missed", "p0-schedule.js", "YajesForm.Schedules.cs"],
  ["Schedule catch-up answer", "schedules.catchup", "p0-schedule.js", "YajesForm.Schedules.cs"],
  ["Schedule time zones", "schedules.timezones", "p0-schedule.js", "YajesForm.Schedules.cs"],
  ["Background (tray, start with Windows)", "background.save", "p0-schedule.js", "YajesForm.Tray.cs"],
  ["Active members clear", "active-members.clear", "active-members.js", "YajesForm.ActiveMembers.cs"],
  ["Active members export", "active-members.export", "active-members.js", "YajesForm.ActiveMembers.cs"],
  // 1.0.28 compliance: opt-out list, stop line, backup and restore.
  ["Opt-out settings", "compliance.state", "compliance.js", "YajesForm.Compliance.cs"],
  ["Opt-out settings save", "compliance.save", "compliance.js", "YajesForm.Compliance.cs"],
  ["Opt-out list", "optout.list", "compliance.js", "YajesForm.Compliance.cs"],
  ["Opt out / allow again (Settings)", "optout.set", "compliance.js", "YajesForm.Compliance.cs"],
  ["Opt out / allow again (Contacts)", "optout.set", "contacts-plus.js", "YajesForm.Compliance.cs"],
  ["Backup", "backup.create", "compliance.js", "YajesForm.Compliance.cs"],
  ["Restore: choose and check", "backup.pick", "compliance.js", "YajesForm.Compliance.cs"],
  ["Restore", "backup.restore", "compliance.js", "YajesForm.Compliance.cs"]
];
for (const [label, name, jsHint, csHint] of required) {
  check(label + ": the Web UI sends " + name, sentFrom(name, jsHint), jsHint);
  check(label + ": the app handles " + name, handledIn(name, csHint), csHint);
}

// Run page buttons call those commands (data-action -> handler -> command).
const run = js["YajesPlus/WebUI/pages/campaign-run.js"] || "";
for (const action of ["run-start", "run-pause", "run-resume", "run-stop"]) {
  check("run page button " + action + " is drawn", run.indexOf('data-action="' + action + '"') >= 0);
  check("run page button " + action + " has an action", new RegExp('["\']' + action + '["\']\\s*:').test(run) || new RegExp('case\\s+["\']' + action + '["\']').test(run));
}

// Multi-number send: both start paths send the chosen accounts and the schedule fields; the app reads them.
const qs = js["YajesPlus/WebUI/pages/quick-send.js"] || "";
const app = js["YajesPlus/WebUI/app.js"] || "";
for (const [file, text] of [["quick-send.js", qs], ["app.js", app]]) {
  for (const field of ["accounts", "switchEvery", "when", "at", "repeat", "timeZone"]) {
    check("campaign.start payload from " + file + " has " + field, new RegExp("\\b" + field + "\\s*:").test(text));
  }
}
const logic = cs["YajesPlus/CampaignLogic.cs"] || "";
for (const field of ["accounts", "switchEvery", "when", "at", "repeat", "timeZone"]) {
  check("CampaignLaunchRequest reads " + field, logic.indexOf('"' + field + '"') >= 0);
}
const rotationUsed = (cs["YajesPlus/RunSingle.cs"] || "").indexOf("AccountRotation.Pick") >= 0;
check("multi-number: the contacts run picks the sender per recipient (AccountRotation)", rotationUsed);

// Pause / Resume answer an error instead of a fake success when the state did not change.
const runCs = cs["YajesPlus/YajesForm.CampaignRun.cs"] || "";
check("pause verifies it paused", /run\.Pause\(\);\s*if \(!run\.PauseHeld\)/.test(runCs));
check("resume verifies it resumed", /run\.Resume\(\);\s*if \(run\.PauseHeld\)/.test(runCs));
// Scheduling never reports a schedule that was not written.
const campCs = cs["YajesPlus/YajesForm.Campaign.cs"] || "";
check("schedule campaign fails when the row was not created", /if \(created == null\)\s*\{\s*\/\/[^\n]*\n\s*throw new InvalidOperationException/.test(campCs));
// A schedule never depends on a notification: Notify never throws and is not awaited.
const tray = cs["YajesPlus/YajesForm.Tray.cs"] || "";
check("notifications are optional (setting, off by default)", /Notify\(string title, string text, bool force = false/.test(tray) && /!force && !LoadBackgroundOptions\(\)\.Notify/.test(tray));

// ----- 1.0.24 audit: every button's data-action has a handler ------------------------------------------------------
// A data-action="x" with no handler is a dead button (it renders, nothing happens). Handlers are object keys
// ("x": function / x: () =>), case "x":, or comparisons (action === "x"). A name built at run time
// (data-action="web-contacts-export-${kind}") counts when a handler starts with its literal prefix.
// tour.js only points at buttons (selectors); the warm-up pages build their names from PREFIX + "-" + name.
const actionFiles = Object.assign({}, js);
delete actionFiles["YajesPlus/WebUI/tour.js"];
const prefixPages = [];
for (const text of Object.values(js)) { const p = /const PREFIX = "([a-z]+)";/.exec(text); if (p) prefixPages.push(p[1] + "-"); }
for (const file of walk(webui, ".html", [])) actionFiles[path.relative(root, file).replace(/\\/g, "/")] = fs.readFileSync(file, "utf8");
const actions = new Map();
const actionRe = /data-action=\\?["']([A-Za-z0-9_.:\-]+)(\$\{)?/g;
for (const [file, text] of Object.entries(actionFiles)) {
  let a;
  while ((a = actionRe.exec(text))) {
    const key = a[1] + (a[2] ? "*" : "");
    if (!actions.has(key)) actions.set(key, new Set());
    actions.get(key).add(file);
  }
}
const allJs = Object.values(js).join("\n");
const handlerNames = new Set();
const handlerRe = /(?:["']([A-Za-z0-9_.:\-]+)["']\s*:\s*(?:function|\(|async|[A-Za-z_$][\w$]*\s*(?:=>|[,}\n]))|\b([A-Za-z_$][\w$]*)\s*:\s*(?:function|async\s|\([^)]*\)\s*=>)|case\s+["']([A-Za-z0-9_.:\-]+)["']|===?\s*["']([A-Za-z0-9_.:\-]+)["']|["']([A-Za-z0-9_.:\-]+)["']\s*===?)/g;
let hm;
while ((hm = handlerRe.exec(allJs))) handlerNames.add(hm[1] || hm[2] || hm[3] || hm[4] || hm[5]);
const deadActions = [];
for (const [key, files] of actions) {
  const ok = prefixPages.some((p) => key.startsWith(p)) || (key.endsWith("*") ? [...handlerNames].some((n) => n.startsWith(key.slice(0, -1))) : handlerNames.has(key));
  if (!ok) deadActions.push(key + " (" + [...files].join(", ") + ")");
}
check("the Web UI has buttons with data-action (scanner works)", actions.size > 200, actions.size + " actions");
check("every data-action button has a handler (no dead buttons)", deadActions.length === 0, deadActions.join("; "));
// The guided tour points at buttons by data-action; each one must exist on a page.
const tourJs = js["YajesPlus/WebUI/tour.js"] || "";
const tourMissing = [];
const tourRe = /data-action="([A-Za-z0-9_.:\-]+)"/g;
let tm;
while ((tm = tourRe.exec(tourJs))) if (!actions.has(tm[1]) && !prefixPages.some((p) => tm[1].startsWith(p))) tourMissing.push(tm[1]);
check("every button the guided tour points at exists", tourMissing.length === 0, tourMissing.join(", "));

const failed = results.filter((r) => !r.ok);
const lines = ["### Bridge command coverage " + (failed.length ? "FAILED (" + failed.length + " of " + results.length + ")" : "PASSED (" + results.length + ")"),
  "", sent.size + " commands sent by the Web UI, " + handled.size + " handled by the app.", ""]
  .concat(results.map((r) => "- " + (r.ok ? "ok" : "FAILED") + ": " + r.name + (r.ok || !r.detail ? "" : " -> " + r.detail)));
const text = lines.join("\n");
console.log(text);
if (process.env.BRIDGE_TEST_REPORT) fs.writeFileSync(process.env.BRIDGE_TEST_REPORT, text + "\n", "utf8");
process.exit(failed.length ? 1 : 0);
