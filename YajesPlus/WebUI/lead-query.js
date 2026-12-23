// 1.0.24 (P1): one search box for Google Maps leads. Splits what the user typed into the kind of business and the
// place: "dentists in Riyadh", "cafes near Olaya, Riyadh", "عيادات أسنان في جدة", "مطاعم بالرياض", "salons, Dammam",
// "مغاسل سيارات - الخبر", or a known city at the end ("coffee Riyadh"). Pure; tested in CI (tools/tests/lead-query).
(function (root) {
  "use strict";
  var CITIES = ["Riyadh", "Jeddah", "Mecca", "Makkah", "Medina", "Madinah", "Dammam", "Khobar", "Al Khobar", "Dhahran", "Taif", "Abha", "Buraidah", "Tabuk", "Hail", "Jazan", "Najran", "Khamis Mushait", "Yanbu", "Jubail", "Al Ahsa", "Hofuf", "Qatif", "Dubai", "Abu Dhabi", "Sharjah", "Kuwait", "Doha", "Manama", "Muscat", "Cairo", "Amman",
    "الرياض", "جدة", "مكة", "مكة المكرمة", "المدينة", "المدينة المنورة", "الدمام", "الخبر", "الظهران", "الطائف", "أبها", "بريدة", "تبوك", "حائل", "جازان", "نجران", "خميس مشيط", "ينبع", "الجبيل", "الأحساء", "الهفوف", "القطيف", "دبي", "أبوظبي", "الشارقة", "الكويت", "الدوحة", "المنامة", "مسقط", "القاهرة", "عمّان"];
  function clean(text) { return String(text || "").replace(/[\s\u00a0]+/g, " ").trim(); }
  function parse(text) {
    var input = clean(text);
    var out = { what: input, where: "", text: input };
    if (!input) return out;
    var m = /^(.+?)\s+(?:in|near|at|around)\s+(.+)$/i.exec(input) || /^(.+?)\s+(?:في|قرب|بجوار|حول)\s+(.+)$/.exec(input);
    if (!m) m = /^(.+?)\s+(?:ب|بـ)(ال\S.*)$/.exec(input);
    if (!m) m = /^(.+?)\s*[,،]\s*(.+)$/.exec(input) || /^(.+?)\s+[-–—]\s+(.+)$/.exec(input);
    if (!m) {
      var lower = input.toLowerCase();
      var best = "";
      CITIES.forEach(function (city) {
        var c = city.toLowerCase();
        if (lower.length > c.length + 1 && lower.slice(-c.length) === c && lower.charAt(lower.length - c.length - 1) === " " && c.length > best.length) best = city;
      });
      if (best) m = [input, input.slice(0, input.length - best.length), input.slice(input.length - best.length)];
    }
    if (m) {
      var what = clean(m[1]);
      var where = clean(m[2]);
      if (what && where) { out.what = what; out.where = where; }
    }
    return out;
  }
  var api = { parse: parse, cities: CITIES.slice() };
  if (typeof module === "object" && module.exports) module.exports = api;
  if (root) { root.YAJES = root.YAJES || {}; root.YAJES.leadQuery = api; }
})(typeof window !== "undefined" ? window : null);
