/* JavaScript mirror of tools/tests/composer/Program.cs: spintax, fill and button values in
   YajesPlus/WebUI/message-variables.js. Run: node spintax.test.js */
"use strict";
const path = require("path");
const v = require(path.join(__dirname, "../../../YajesPlus/WebUI/message-variables.js"));

let passed = 0;
const failures = [];
function check(name, ok, detail) { if (ok) passed++; else failures.push(name + (detail ? " -> " + detail : "")); }
function equal(name, expected, actual) { check(name, expected === actual, "expected [" + expected + "] got [" + actual + "]"); }
function all(text, runs) {
  const seen = new Set();
  const rng = v.seeded(5);
  for (let i = 0; i < (runs || 400); i++) seen.add(v.spin(text, (n) => Math.floor(rng() * n)));
  return seen;
}
function same(set, list) { return set.size === list.length && list.every((item) => set.has(item)); }

check("arabic options all used", same(all("{مساء الخير|مساء النور|أهلاً|أهلاً وسهلاً} يا صديقي"), ["مساء الخير يا صديقي", "مساء النور يا صديقي", "أهلاً يا صديقي", "أهلاً وسهلاً يا صديقي"]));
const nested = all("{Hi|Hello} {there|{dear|my} friend}");
check("nested gives 6", nested.size === 6, [...nested].join(" / "));
check("nested has 'Hello my friend'", nested.has("Hello my friend"));
equal("count nested", 6, v.countVariations("{Hi|Hello} {there|{dear|my} friend}"));
check("empty option", same(all("Hi{!|}"), ["Hi!", "Hi"]));
equal("braces without | stay", "{{column}} and {x}", v.spin("{{column}} and {x}", () => 0));
equal("unclosed brace stays", "price {a|b", v.spin("price {a|b", () => 0));
check("token kept whole inside a group", same(all("{Hi [NAME|friend]|Hello}"), ["Hi [NAME|friend]", "Hello"]));
check("has spintax", v.hasSpintax("{a|b}") && !v.hasSpintax("{a}") && !v.hasSpintax("[a|b]"));
equal("no choose = first option (stable preview)", "Hi there", v.spin("{Hi|Hello} {there|friend}"));
equal("old [a|b] counted", 6, v.countVariations("{a|b|c} [x|y]"));

const morning = new Date(2026, 11, 19, 9, 5, 0);
const evening = new Date(2026, 11, 19, 20, 0, 0);
equal("fill arabic name", "صباح الخير محمد", v.fill("[التحية] [الاسم الأول]", { name: "محمد علي", now: morning }));
equal("fill evening greeting", "مساء الخير", v.fill("[التحية]", { now: evening }));
equal("name fallback when empty", "Hello friend!", v.fill("Hello [NAME|friend]!", { name: "", now: morning }));
equal("name fallback when present", "Hello Sara!", v.fill("Hello [NAME|friend]!", { name: "Sara", now: morning }));
equal("arabic fallback", "أهلاً عميلنا العزيز", v.fill("أهلاً [الاسم|عميلنا العزيز]", { now: morning }));
equal("no raw placeholder left", "Hi, see you", v.fill("Hi [NAME], see you", { name: "", now: morning }));
const a = v.fill("{Hi|Hello|Hey} [NAME|there] {:)|!}", { name: "Ali", rng: v.seeded(77), now: morning });
equal("same seed same text", a, v.fill("{Hi|Hello|Hey} [NAME|there] {:)|!}", { name: "Ali", rng: v.seeded(77), now: morning }));
check("spun and filled", a.indexOf("{") < 0 && a.indexOf("[") < 0 && a.indexOf("Ali") >= 0, a);
const samples = v.samples("{Hi|Hello|Hey} [NAME|friend]", { name: "" }, 3);
check("3 different samples", samples.length === 3 && new Set(samples).size === 3, samples.join(" / "));
equal("uniqueness none", "none", v.uniqueness("Hello everyone").level);
equal("uniqueness good with name", "good", v.uniqueness("{Hi|Hello} [NAME]").level);
equal("uniqueness great", "great", v.uniqueness("{Hi|Hello|Hey} [NAME], {a|b|c} {x|y}").level);

const phone = (x) => v.validatePhone(x);
equal("phone spaces and dashes", "+966551234567", phone("+966 55-123 4567").value);
equal("phone arabic digits", "0551234567", phone("٠٥٥١٢٣٤٥٦٧").value);
equal("phone 00 prefix", "+966551234567", phone("00966551234567").value);
equal("phone tel:", "+15551234567", phone("tel:+1 (555) 123-4567").value);
equal("phone letters error", "chars", phone("تن6666").error);
equal("phone short", "short", phone("12345").error);
equal("phone long", "long", phone("+1234567890123456").error);
equal("plus only at start", "chars", phone("+96655+1234567").error);
equal("phone empty", "empty", phone("  ").error);

const url = (x) => v.validateUrl(x);
equal("url bare domain", "https://example.com/offer", url("example.com/offer").value);
equal("url full", "http://shop.example.sa/a?b=1", url("http://shop.example.sa/a?b=1").value);
check("url with space", !url("my site.com").ok);
check("url javascript", !url("javascript:alert(1)").ok);
check("url ftp", !url("ftp://example.com").ok);
check("url no host dot", !url("localhost").ok);
check("url arabic text", !url("اتصل").ok);

console.log(passed + " passed, " + failures.length + " failed");
failures.forEach((f) => console.log("FAIL " + f));
process.exit(failures.length ? 1 : 0);
