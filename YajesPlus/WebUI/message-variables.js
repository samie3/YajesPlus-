/* Message variables for the composer preview. This mirrors YajesPlus/MessageVariables.cs rule for rule, so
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
      if (/[|,،]/.test(content)) {
        const options = content.split(/[|,،]/).map((item) => item.trim()).filter(Boolean);
        if (options.length) return typeof context.pick === "function" ? context.pick(options) : options[0];
      }
      return match;
    });
    if (removed) {
      result = result.replace(/[ \t]{2,}/g, " ");
      result = result.replace(/[ \t]+([,،.!؟?:؛])/g, "$1");
      result = result.replace(/(^|\n)[ \t]+/g, "$1");
      result = result.replace(/[ \t]+(\n|$)/g, "$1");
    }
    return result;
  }

  function tokenInfo(token) {
    const content = String(token || "").replace(/^\[|\]$/g, "");
    return TOKENS[key(content)] || null;
  }

  const api = { expand, firstName, hijriDate, tokenInfo, chips: (lang) => CHIPS[lang === "ar" ? "ar" : "en"].slice() };
  root.YAJES = root.YAJES || {};
  root.YAJES.messageVariables = api;
  if (typeof module !== "undefined" && module.exports) module.exports = api;
})(typeof window !== "undefined" ? window : globalThis);
