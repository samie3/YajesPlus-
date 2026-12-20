/* Message variables for the composer preview. This mirrors YajesPlus/MessageVariables.cs and MessageSpin.cs
   rule for rule (fill = spin + expand = MessageVariables.Fill), so
   the preview shows exactly what is sent: English tokens give English text, Arabic tokens give Arabic text,
   digits are always Latin. harness/campaign_tests checks both against the same cases. */
(function (root) {
  "use strict";

  const NAME_PREFIXES = ["عبد", "أبو", "ابو", "أبي", "ابي", "بن", "ابن", "أم", "ام", "آل", "ال"];
  const CITY_COLUMNS = ["city", "town", "المدينة", "مدينة", "المدينه"];
  const COMPANY_COLUMNS = ["company", "business", "business name", "company name", "الشركة", "اسم الشركة", "الشركه", "المنشأة", "اسم المنشأة", "النشاط", "النشاط التجاري"];
  const HIJRI_MONTHS_AR = ["محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة", "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة"];
  const HIJRI_MONTHS_EN = ["Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Ula", "Jumada al-Akhirah", "Rajab", "Shaban", "Ramadan", "Shawwal", "Dhu al-Qadah", "Dhu al-Hijjah"];
  const MONTHS_AR = ["يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"];
  const MONTHS_EN = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
  const DAYS_AR = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];
  const DAYS_EN = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

  const TOKENS = {};
  function add(kind, arabic, names) { names.forEach((name) => { TOKENS[key(name)] = { kind, arabic }; }); }
  function key(token) {
    return String(token == null ? "" : token).trim().replace(/[_-]/g, " ").replace(/\s+/g, " ").toUpperCase();
  }
  add("FullName", false, ["NAME", "FULL_NAME", "FULLNAME"]);
  add("FirstName", false, ["FIRST_NAME", "FIRSTNAME"]);
  add("Phone", false, ["PHONE", "NUMBER", "MOBILE"]);
  add("City", false, ["CITY"]);
  add("Company", false, ["COMPANY", "BUSINESS"]);
  add("Date", false, ["DATE"]);
  add("HijriDate", false, ["HIJRI_DATE", "HIJRI"]);
  add("Day", false, ["DAY"]);
  add("Time", false, ["TIME"]);
  add("DateTime", false, ["DATETIME"]);
  add("Greeting", false, ["GREETING"]);
  add("Random", false, ["RANDOM"]);
  add("FullName", true, ["الاسم", "الاسم الكامل"]);
  add("FirstName", true, ["الاسم الأول", "الاسم الاول"]);
  add("Phone", true, ["الهاتف", "رقم الجوال", "الجوال", "رقم الهاتف"]);
  add("City", true, ["المدينة"]);
  add("Company", true, ["اسم الشركة", "الشركة"]);
  add("Date", true, ["التاريخ", "التاريخ الميلادي"]);
  add("HijriDate", true, ["التاريخ الهجري"]);
  add("Day", true, ["اليوم"]);
  add("Time", true, ["الوقت"]);
  add("Greeting", true, ["التحية"]);
  add("Random", true, ["رقم عشوائي"]);

  /* The chips the composer offers, one set per interface language. */
  const CHIPS = {
    en: ["NAME", "FIRST_NAME", "PHONE", "CITY", "COMPANY", "DATE", "HIJRI_DATE", "DAY", "TIME", "DATETIME", "GREETING", "RANDOM"],
    ar: ["الاسم", "الاسم الأول", "الهاتف", "المدينة", "اسم الشركة", "التاريخ", "التاريخ الهجري", "اليوم", "الوقت", "التحية", "رقم عشوائي"]
  };

  function cleanName(name) {
    const text = String(name == null ? "" : name).trim();
    if (!text || !/\p{L}/u.test(text)) return "";
    return text.replace(/\s+/g, " ");
  }

  function firstName(name) {
    const text = cleanName(name);
    if (!text) return "";
    const parts = text.split(" ");
    if (parts.length > 1 && NAME_PREFIXES.indexOf(parts[0]) >= 0) return parts[0] + " " + parts[1];
    return parts[0];
  }

  function displayPhone(number) {
    let text = String(number == null ? "" : number).trim();
    const at = text.indexOf("@");
    if (at > 0) text = text.slice(0, at);
    const digits = text.replace(/[^0-9]/g, "");
    return digits ? "+" + digits : "";
  }

  function column(params, names) {
    if (!Array.isArray(params)) return "";
    for (const item of params) {
      if (!item || !String(item.name || "").trim()) continue;
      if (names.indexOf(String(item.name).trim().toLowerCase()) >= 0) return String(item.value == null ? "" : item.value).trim();
    }
    return "";
  }

  function time(at, arabic) {
    const hour = at.getHours() % 12 === 0 ? 12 : at.getHours() % 12;
    const suffix = arabic ? (at.getHours() < 12 ? "ص" : "م") : (at.getHours() < 12 ? "AM" : "PM");
    return hour + ":" + String(at.getMinutes()).padStart(2, "0") + " " + suffix;
  }

  function gregorian(at, arabic) {
    return at.getDate() + " " + (arabic ? MONTHS_AR : MONTHS_EN)[at.getMonth()] + " " + at.getFullYear();
  }

  function hijriDate(at, arabic) {
    try {
      const parts = new Intl.DateTimeFormat("en-u-ca-islamic-umalqura-nu-latn", { day: "numeric", month: "numeric", year: "numeric" }).formatToParts(at);
      const pick = (type) => Number((parts.find((part) => part.type === type) || {}).value);
      const day = pick("day"), month = pick("month"), year = pick("year");
      if (!day || !month || !year) return "";
      return arabic ? day + " " + HIJRI_MONTHS_AR[month - 1] + " " + year + " هـ" : day + " " + HIJRI_MONTHS_EN[month - 1] + " " + year + " AH";
    } catch (_) {
      return "";
    }
  }

  function value(kind, arabic, ctx) {
    if (typeof ctx.sample === "function") {
      const sampled = ctx.sample(kind, arabic);
      if (sampled !== undefined) return sampled;
    }
    const at = ctx.now;
    switch (kind) {
      case "FullName": return cleanName(ctx.name);
      case "FirstName": return firstName(ctx.name);
      case "Phone": return displayPhone(ctx.number);
      case "City": return column(ctx.params, CITY_COLUMNS);
      case "Company": return column(ctx.params, COMPANY_COLUMNS);
      case "Date": return gregorian(at, arabic);
      case "HijriDate": return hijriDate(at, arabic);
      case "Day": return (arabic ? DAYS_AR : DAYS_EN)[at.getDay()];
      case "Time": return time(at, arabic);
      case "DateTime": return gregorian(at, arabic) + " " + time(at, arabic);
      case "Greeting":
        if (arabic) return at.getHours() < 12 ? "صباح الخير" : "مساء الخير";
        return at.getHours() < 12 ? "Good morning" : at.getHours() < 17 ? "Good afternoon" : "Good evening";
      case "Random": return String(typeof ctx.random === "function" ? ctx.random() : 1000 + Math.floor(Math.random() * 9000));
      default: return "";
    }
  }

  /* ctx: { name, number, params: [{name, value}], now: Date, random(), pick(options), sample(kind, arabic) } */
  function expand(text, ctx) {
    const source = String(text == null ? "" : text);
    if (!source || source.indexOf("[") < 0) return source;
    const context = Object.assign({ now: new Date() }, ctx || {});
    let removed = false;
    let result = source.replace(/\[([^\[\]\r\n]{1,40})\]/g, (match, inner) => {
      const content = inner.trim();
      if (!content) return match;
      const token = TOKENS[key(content)];
      if (token) {
        const result = value(token.kind, token.arabic, context);
        if (!result) removed = true;
        return result || "";
      }
      const bar = content.indexOf("|");
      const fallbackToken = bar > 0 ? TOKENS[key(content.slice(0, bar))] : null;
      if (fallbackToken) {
        /* [NAME|friend]: the variable, or the fallback when it is empty. */
        const filled = value(fallbackToken.kind, fallbackToken.arabic, context);
        if (filled) return filled;
        const fallbacks = content.slice(bar + 1).split("|").map((item) => item.trim()).filter(Boolean);
        if (!fallbacks.length) { removed = true; return ""; }
        return typeof context.pick === "function" ? context.pick(fallbacks) : fallbacks[0];
      }
      if (/[|,،]/.test(content)) {
        const options = content.split(/[|,،]/).map((item) => item.trim()).filter(Boolean);
        if (options.length) return typeof context.pick === "function" ? context.pick(options) : options[0];
      }
      return match;
    });
    if (removed) result = tidyAfterEmptyVariable(result);
    return result;
  }

  /* Mirrors MessageVariables.TidyAfterEmptyVariable: "Ramadan Kareem, [NAME]. Offer" with no name becomes
     "Ramadan Kareem. Offer", "Hello [NAME], ..." becomes "Hello, ...". */
  function tidyAfterEmptyVariable(text) {
    let result = String(text == null ? "" : text);
    result = result.replace(/[ \t]{2,}/g, " ");
    result = result.replace(/\([ \t]*\)|\[[ \t]*\]/g, "");
    result = result.replace(/[ \t]+([,،.!؟?:؛;])/g, "$1");
    result = result.replace(/[,،:؛;]+(?=[.!؟?,،:؛;])/g, "");
    result = result.replace(/(^|[^.])\.\.(?!\.)/g, "$1.");
    result = result.replace(/(^|\n)[ \t]*[,،:؛;]+[ \t]*/g, "$1");
    result = result.replace(/[ \t]{2,}/g, " ");
    result = result.replace(/(^|\n)[ \t]+/g, "$1");
    result = result.replace(/[ \t]+(\n|$)/g, "$1");
    return result;
  }

  /* ---- Spintax: {a|b|{c|d}}. Mirrors MessageSpin.cs. Braces with no | stay as written; a [token] inside a
     group is kept whole. ---- */
  const MAX_DEPTH = 12;

  function tokenEnd(text, open) {
    const limit = Math.min(text.length, open + 42);
    for (let i = open + 1; i < limit; i++) {
      const c = text[i];
      if (c === "]") return i - open - 1 >= 1 ? i : -1;
      if (c === "[" || c === "\r" || c === "\n") return -1;
    }
    return -1;
  }

  function parseSequence(text, pos, depth, inGroup) {
    const nodes = [];
    let literal = "";
    const flush = () => { if (literal) { nodes.push(literal); literal = ""; } };
    while (pos.i < text.length) {
      const c = text[pos.i];
      if (inGroup && (c === "|" || c === "}")) break;
      if (c === "[") {
        const close = tokenEnd(text, pos.i);
        if (close > pos.i) { literal += text.slice(pos.i, close + 1); pos.i = close + 1; continue; }
      }
      if (c === "{" && depth < MAX_DEPTH) {
        const start = pos.i;
        const probe = { i: pos.i + 1 };
        const options = [];
        let closed = false;
        for (;;) {
          options.push(parseSequence(text, probe, depth + 1, true));
          if (probe.i >= text.length) break;
          if (text[probe.i] === "|") { probe.i++; continue; }
          probe.i++;
          closed = true;
          break;
        }
        if (!closed) { literal += "{"; pos.i = start + 1; continue; }
        flush();
        if (options.length === 1) { nodes.push("{"); options[0].forEach((node) => nodes.push(node)); nodes.push("}"); }
        else nodes.push({ options });
        pos.i = probe.i;
        continue;
      }
      literal += c;
      pos.i++;
    }
    flush();
    return nodes;
  }

  function parse(text) { return parseSequence(String(text == null ? "" : text), { i: 0 }, 0, false); }

  function render(nodes, choose) {
    let out = "";
    for (const node of nodes) {
      if (typeof node === "string") out += node;
      else out += render(node.options[choose(node.options.length)], choose);
    }
    return out;
  }

  function count(nodes) {
    let total = 1;
    for (const node of nodes) {
      if (typeof node === "string") continue;
      let sum = 0;
      node.options.forEach((option) => { sum += count(option); });
      if (sum) total *= sum;
      if (total > 1e12) return 1e12;
    }
    return total;
  }

  function hasChoice(nodes) { return nodes.some((node) => typeof node !== "string"); }

  /* choose(n) returns 0..n-1; without one the first option is used (a stable preview while typing). */
  function spin(text, choose) {
    const source = String(text == null ? "" : text);
    if (source.indexOf("{") < 0 || source.indexOf("|") < 0) return source;
    return render(parse(source), typeof choose === "function" ? choose : () => 0);
  }

  function hasSpintax(text) {
    const source = String(text == null ? "" : text);
    return source.indexOf("{") >= 0 && source.indexOf("|") >= 0 && hasChoice(parse(source));
  }

  /* How many different texts {a|b} groups and old [a|b] choices can make (capped at 1e12). */
  function countVariations(text) {
    const source = String(text == null ? "" : text);
    let total = source.indexOf("{") >= 0 ? count(parse(source)) : 1;
    source.replace(/\[([^\[\]\r\n]{1,40})\]/g, (match, inner) => {
      const content = inner.trim();
      if (TOKENS[key(content)]) return match;
      const bar = content.indexOf("|");
      if (bar > 0 && TOKENS[key(content.slice(0, bar))]) return match;
      if (/[|,،]/.test(content)) {
        const options = content.split(/[|,،]/).map((item) => item.trim()).filter(Boolean);
        if (options.length > 1) total = Math.min(1e12, total * options.length);
      }
      return match;
    });
    return total;
  }

  /* A seeded generator, so sample previews can be shown again the same way. */
  function seeded(seed) {
    let state = (seed >>> 0) || 1;
    return function () {
      state ^= state << 13; state >>>= 0;
      state ^= state >>> 17;
      state ^= state << 5; state >>>= 0;
      return state / 4294967296;
    };
  }

  /* The full fill for one recipient: spintax, then variables. Same order as MessageVariables.Fill. */
  function fill(text, ctx) {
    const context = Object.assign({}, ctx || {});
    const rnd = typeof context.rng === "function" ? context.rng : null;
    const choose = rnd ? (n) => Math.floor(rnd() * n) : null;
    if (choose && typeof context.pick !== "function") context.pick = (options) => options[choose(options.length)];
    return expand(spin(text, choose), context);
  }

  /* Up to `n` different filled texts (fewer when the message cannot make that many). */
  function samples(text, ctx, n) {
    const wanted = Math.max(1, n || 3);
    const seen = [];
    const base = (ctx && ctx.seed) || 7;
    for (let attempt = 0; attempt < wanted * 8 && seen.length < wanted; attempt++) {
      const out = fill(text, Object.assign({}, ctx || {}, { rng: seeded(base + attempt * 7919) }));
      if (seen.indexOf(out) < 0) seen.push(out);
    }
    return seen;
  }

  /* Uniqueness hint: level none (every message identical), low, good, great. */
  function uniqueness(text) {
    const source = String(text == null ? "" : text);
    const variations = countVariations(source);
    let personal = false;
    const re = /\[([^\[\]\r\n]{1,40})\]/g;
    let m;
    while (!personal && (m = re.exec(source))) {
      const inner = m[1].trim();
      const bar = inner.indexOf("|");
      const token = TOKENS[key(bar > 0 ? inner.slice(0, bar) : inner)];
      if (token && ["FullName", "FirstName", "Phone", "City", "Company", "Random"].indexOf(token.kind) >= 0) personal = true;
    }
    let level = "none";
    if (variations >= 50 || (variations >= 10 && personal)) level = "great";
    else if (variations >= 6 || (variations >= 2 && personal)) level = "good";
    else if (variations >= 2 || personal) level = "low";
    return { variations, personal, level };
  }

  /* ---- WhatsApp button values. Mirrors MessageSpin.CleanButtonPhone / CleanButtonUrl. ---- */
  function latinDigits(text) {
    return String(text == null ? "" : text)
      .replace(/[\u0660-\u0669]/g, (d) => String(d.charCodeAt(0) - 0x0660))
      .replace(/[\u06f0-\u06f9]/g, (d) => String(d.charCodeAt(0) - 0x06f0))
      .replace(/\uff0b/g, "+");
  }

  /* { ok, value, error: "" | empty | chars | short | long } */
  function validatePhone(input) {
    let text = latinDigits(String(input == null ? "" : input).trim());
    if (/^tel:/i.test(text)) text = text.slice(4);
    const cleaned = text.replace(/[ \-.()\u00a0\u200e\u200f\t]/g, "");
    if (!cleaned) return { ok: false, value: "", error: "empty" };
    let plus = cleaned[0] === "+";
    let digits = plus ? cleaned.slice(1) : cleaned;
    if (!plus && digits.indexOf("00") === 0) { plus = true; digits = digits.slice(2); }
    if (!/^[0-9]*$/.test(digits)) return { ok: false, value: "", error: "chars" };
    if (digits.length < 7) return { ok: false, value: "", error: "short" };
    if (digits.length > 15) return { ok: false, value: "", error: "long" };
    return { ok: true, value: (plus ? "+" : "") + digits, error: "" };
  }

  /* { ok, value, error: "" | empty | url } */
  function validateUrl(input) {
    let text = String(input == null ? "" : input).trim();
    if (!text) return { ok: false, value: "", error: "empty" };
    if (/\s/.test(text)) return { ok: false, value: "", error: "url" };
    if (text.indexOf("://") < 0) text = "https://" + text;
    let url;
    try { url = new URL(text); } catch (_) { return { ok: false, value: "", error: "url" }; }
    if (url.protocol !== "http:" && url.protocol !== "https:") return { ok: false, value: "", error: "url" };
    const host = url.hostname || "";
    const dot = host.lastIndexOf(".");
    if (dot <= 0 || dot >= host.length - 2 || host[0] === "-") return { ok: false, value: "", error: "url" };
    return { ok: true, value: text, error: "" };
  }

  function tokenInfo(token) {
    const content = String(token || "").replace(/^\[|\]$/g, "");
    return TOKENS[key(content)] || null;
  }

  const api = {
    expand, fill, spin, hasSpintax, countVariations, samples, uniqueness, seeded,
    validatePhone, validateUrl, latinDigits,
    firstName, hijriDate, tokenInfo, chips: (lang) => CHIPS[lang === "ar" ? "ar" : "en"].slice()
  };
  root.YAJES = root.YAJES || {};
  root.YAJES.messageVariables = api;
  if (typeof module !== "undefined" && module.exports) module.exports = api;
})(typeof window !== "undefined" ? window : globalThis);
