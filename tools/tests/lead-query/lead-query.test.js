// 1.0.24 (P1): the one-box Maps search parser (YajesPlus/WebUI/lead-query.js) and the import preview wiring.
// Run: node tools/tests/lead-query/lead-query.test.js   (exit code 1 on any failure)
"use strict";
const fs = require("fs");
const path = require("path");
const root = path.resolve(__dirname, "../../..");
const q = require(path.join(root, "YajesPlus/WebUI/lead-query.js"));
const results = [];
function check(name, ok, detail) { results.push({ name, ok: !!ok, detail: detail || "" }); }
const cases = [
  ["dentists in Riyadh", "dentists", "Riyadh"],
  ["Dental clinics IN jeddah", "Dental clinics", "jeddah"],
  ["cafes near Olaya, Riyadh", "cafes", "Olaya, Riyadh"],
  ["عيادات أسنان في جدة", "عيادات أسنان", "جدة"],
  ["مطاعم بالرياض", "مطاعم", "الرياض"],
  ["salons, Dammam", "salons", "Dammam"],
  ["مغاسل سيارات - الخبر", "مغاسل سيارات", "الخبر"],
  ["coffee Riyadh", "coffee", "Riyadh"],
  ["محلات ورد الرياض", "محلات ورد", "الرياض"],
  ["car repair Al Khobar", "car repair", "Al Khobar"],
  ["  real   estate offices   in   Mecca ", "real estate offices", "Mecca"],
  ["restaurants", "restaurants", ""],
  ["Riyadh", "Riyadh", ""],
  ["", "", ""]
];
for (const [text, what, where] of cases) {
  const r = q.parse(text);
  check("parse '" + text + "' -> what '" + what + "', where '" + where + "'", r.what === what && r.where === where, JSON.stringify(r));
}
const leads = fs.readFileSync(path.join(root, "YajesPlus/WebUI/pages/leads.js"), "utf8");
const imp = fs.readFileSync(path.join(root, "YajesPlus/WebUI/leads-import.js"), "utf8");
const html = fs.readFileSync(path.join(root, "YajesPlus/WebUI/index.html"), "utf8");
const cs = fs.readFileSync(path.join(root, "YajesPlus/YajesForm.LeadsImport.cs"), "utf8");
const app = fs.readFileSync(path.join(root, "YajesPlus/WebUI/app.js"), "utf8");
// 1.0.28: leads-import.js loads with the Leads page (app.js LAZY_DEPS), not at start.
check("index.html loads lead-query.js; leads-import.js loads with the Leads page", html.indexOf('src="lead-query.js"') >= 0 &&
  (html.indexOf('src="leads-import.js"') >= 0 || /LAZY_DEPS\s*=\s*\{[^}]*leads:\s*\["leads-import\.js"\]/.test(app)));
check("the quick search uses the parser", /YAJES\.leadQuery\.parse\(/.test(leads));
check("Add to contacts opens the import preview", /leadsImport\.open\(/.test(leads));
check("the preview sends leads-import.preview and commit", imp.indexOf('"leads-import.preview"') >= 0 && imp.indexOf('"leads-import.commit"') >= 0);
check("the preview offers a choice per conflict", /data-li-choice/.test(imp) && /choices\[/.test(imp));
check("the import shows progress", /yajes:leads-import/.test(imp) && /progress/.test(imp));
check("the import reloads the Audience picker (no manual refresh)", /audiencePicker[\s\S]{0,80}reload\(\)/.test(imp));
check("history list", imp.indexOf('"leads-import.history"') >= 0);
check("app handles every leads-import command", ["leads-import.preview", "leads-import.commit", "leads-import.history"].every((c) => cs.indexOf('case "' + c + '":') >= 0));
const failed = results.filter((r) => !r.ok);
const text = ["### Maps search box and import wiring " + (failed.length ? "FAILED (" + failed.length + " of " + results.length + ")" : "PASSED (" + results.length + ")"), ""]
  .concat(results.map((r) => "- " + (r.ok ? "ok" : "FAILED") + ": " + r.name + (r.ok ? "" : " -> " + r.detail))).join("\n");
console.log(text);
if (process.env.LEAD_QUERY_TEST_REPORT) fs.writeFileSync(process.env.LEAD_QUERY_TEST_REPORT, text + "\n", "utf8");
process.exit(failed.length ? 1 : 0);
