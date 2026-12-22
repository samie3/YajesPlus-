/* Shell (1.0.12): Ctrl+K search index with Arabic/English synonyms and fuzzy matching, and one-click fixes
   for "can't do this yet" states (WhatsApp or Google not connected) wherever they show. */
(function () {
  "use strict";
  var Y = window.YAJES = window.YAJES || {};
  var I18N = Y.i18n || {};

  // ---- Text normalising --------------------------------------------------------------------------------
  // Arabic: no diacritics or tatweel, ا/أ/إ/آ/ٱ alike, ة=ه, ى=ي, ؤ=و, ئ=ي; Arabic-Indic digits read as 0-9.
  function norm(value) {
    return String(value == null ? "" : value)
      .replace(/[\u0660-\u0669]/g, function (d) { return String(d.charCodeAt(0) - 0x0660); })
      .replace(/[\u06F0-\u06F9]/g, function (d) { return String(d.charCodeAt(0) - 0x06F0); })
      .toLowerCase()
      .replace(/[\u064B-\u065F\u0670\u0640]/g, "")
      .replace(/[أإآٱ]/g, "ا").replace(/ة/g, "ه").replace(/ى/g, "ي").replace(/ؤ/g, "و").replace(/ئ/g, "ي")
      .replace(/[^0-9a-z\u0621-\u064A+@.]+/g, " ")
      .trim();
  }
  // Word stems: Arabic "ال" / "وال" / "بال" / "لل" prefixes and English plural "s" are ignored.
  function stem(word) {
    var w = word;
    if (/^[\u0621-\u064A]/.test(w)) {
      if (w.length > 4 && /^(وال|بال|فال|كال)/.test(w)) w = w.slice(3);
      else if (w.length > 3 && /^ال/.test(w)) w = w.slice(2);
      else if (w.length > 3 && /^لل/.test(w)) w = w.slice(2);
    } else if (w.length > 3 && /s$/.test(w) && !/ss$/.test(w)) {
      w = w.slice(0, -1);
    }
    return w;
  }
  function words(value) {
    var list = norm(value).split(" ").filter(Boolean);
    var out = [];
    list.forEach(function (w) { out.push(w); var s = stem(w); if (s !== w) out.push(s); });
    return out;
  }
  // Edit distance, capped (stops early once above max).
  function distance(a, b, max) {
    if (Math.abs(a.length - b.length) > max) return max + 1;
    var prev = [], cur, i, j;
    for (j = 0; j <= b.length; j++) prev[j] = j;
    for (i = 1; i <= a.length; i++) {
      cur = [i];
      var low = i;
      for (j = 1; j <= b.length; j++) {
        cur[j] = Math.min(prev[j] + 1, cur[j - 1] + 1, prev[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1));
        if (cur[j] < low) low = cur[j];
      }
      if (low > max) return max + 1;
      prev = cur;
    }
    return prev[b.length];
  }
  function tokenScore(q, hayWords, hayText) {
    var best = 0, qs = stem(q);
    for (var k = 0; k < hayWords.length; k++) {
      var w = hayWords[k];
      if (w === q || w === qs) return 10;
      if (w.indexOf(q) === 0 || w.indexOf(qs) === 0) best = Math.max(best, 7);
      else if (q.length >= 2 && w.indexOf(qs) > 0) best = Math.max(best, 5);
      else if (qs.length >= 4 && best < 3) {
        var allowed = qs.length >= 7 ? 2 : 1;
        // Typos: compare with the whole word and with a word prefix of the same length (still typing).
        if (distance(qs, stem(w), allowed) <= allowed || (w.length > qs.length && distance(qs, w.slice(0, qs.length), allowed) <= allowed)) best = 3;
      }
    }
    if (!best && q.length >= 2 && hayText.indexOf(q) >= 0) best = 4;
    return best;
  }

  // ---- Synonyms ------------------------------------------------------------------------------------------
  // Keyed by page route or tool id. Both languages always, so either one finds the page whatever the app language.
  var SYN = {
    "page:home": "الرئيسية نظرة عامة لوحة التحكم البداية الصفحة الرئيسية ملخص home overview dashboard start main summary",
    "page:composer": "انشاء رسالة رسالة رسايل اكتب كتابة نص محرر صياغة compose message write editor text new message draft",
    "page:contacts": "جهات الاتصال الارقام ارقام العملاء الزبائن قائمة اسماء استيراد اكسل ملف contacts numbers phone phones list import excel csv customers people",
    "page:campaigns": "الحملات حمله حملة ارسال ارسال جماعي رسائل جماعية تسويق اطلاق campaigns campaign send sending bulk blast mass marketing launch",
    "page:leads": "العملاء المحتملون خرائط جوجل ماب قوقل ماب خرائط قوقل نشاط تجاري محلات شركات عملاء جدد leads google maps maps businesses places scrape prospects",
    "page:ai-reply": "الرد الذكي ذكاء اصطناعي شات جي بي تي بوت رد الي ai chatgpt gpt bot smart reply openai gemini llm",
    "page:tools": "الادوات ادوات صندوق الادوات مميزات خدمات tools toolbox utilities features",
    "page:accounts": "الحسابات حساب واتساب واتس وتساب ربط اتصال باركود رمز qr كود تسجيل الدخول جلسة رقم accounts account whatsapp connect qr scan login link session phone",
    "page:settings": "الاعدادات الاعداد اعدادات اعداد الضبط ضبط التفضيلات تفضيلات الخيارات خيارات تهيئة خصائص تخصيص settings setting preferences prefs options config configuration setup customize",
    "tool:GrabGroupMembers": "اعضاء المجموعة اعضاء القروب استخراج الاعضاء ارقام القروب قروب جروب مجموعة group members extract members export group grab",
    "tool:GrabActiveGroupMembers": "الاعضاء النشطون الاكثر تفاعلا نشاط القروب تفاعل active members top posters engagement",
    "tool:ContactListGrabber": "حفظ جهات الاتصال تصدير جهات الاتصال نسخ الارقام نسخة احتياطية save contacts export contacts backup contacts",
    "tool:GrabChatList": "تصدير المحادثات قائمة الدردشات المحادثات شات دردشة chat export chats conversations chat list",
    "tool:PollReport": "التصويت استفتاء تصويت نتائج الاستطلاع poll polls vote survey results",
    "tool:AutoGroupJoiner": "انضمام الانضمام للقروبات دخول المجموعات روابط الدعوة join groups joiner invite links",
    "tool:GetWhatsAppGroupLinksfromweb": "روابط المجموعات روابط القروبات بحث عن روابط روابط واتساب group links find links web links invite",
    "tool:GroupFinder": "البحث عن مجموعات مكتشف قروبات عامة جروبات group finder find groups public groups search groups",
    "tool:BulkGroupGenerator": "انشاء مجموعات انشاء قروبات مجموعات متعددة انشاء جروب create groups bulk groups make groups",
    "tool:BulkAddGroupMembers": "اضافة اعضاء اضافة للقروب اضافة ارقام للمجموعة add members bulk add add to group",
    "tool:GroupLinkVerify": "فحص الروابط التحقق من الروابط روابط صالحة روابط منتهية check links verify links valid links dead links",
    "tool:WhatsAppAutoreplyBot": "الرد التلقائي رد الي بوت كلمات مفتاحية ردود جاهزة auto reply autoreply autoresponder bot keywords chatbot",
    "tool:WhatsAppNumberFilter": "فحص الارقام تحقق ارقام واتساب فلترة تصفية الارقام الصحيحة number checker validate numbers verify filter has whatsapp",
    "tool:WhatsAppWarmer": "تهيئة الحساب تسخين تدفئة حساب جديد حماية من الحظر warm up warmup warmer new account avoid ban",
    "tool:WhatsAppWarmerGroup": "تهيئة عبر المجموعات تسخين القروبات group warm up warm groups",
    "tool:Scheduler": "الجدولة مجدول ارسال لاحق مواعيد موعد جدول schedule scheduled schedules later timer",
    "tool:GoogleMagDataExtractor": "خرائط جوجل جوجل ماب قوقل ماب محلات انشطة تجارية عملاء google maps maps leads places businesses scraper",
    "tool:WebsiteEmailMobileExtractor": "المواقع ايميلات بريد ارقام من المواقع استخراج من موقع website email emails extractor scrape site",
    "tool:SocialMediaExtractor": "مواقع التواصل سوشال انستقرام انستغرام فيسبوك تويتر لينكدان تيك توك social media instagram facebook twitter linkedin tiktok",
    "tool:GoogleContactCSVGenerator": "ملف جهات اتصال جوجل csv تحويل الارقام vcf google contacts csv generate csv",
    "tool:AIReply": "الرد الذكي ذكاء اصطناعي شات جي بي تي بوت ai chatgpt gpt bot smart reply openai",
    "tool:BroadcastStudio": "البث الحالة ستوري قائمة بث رسائل جماعية broadcast status story broadcast list",
    "tool:SavedNumbers": "الارقام المحفوظة سجل الارقام الارقام الواردة saved numbers number log inbox numbers",
    "tool:GoogleContactsSync": "مزامنة جوجل قوقل جهات اتصال جوجل جيميل sync google contacts gmail",
    "tool:MessageTemplates": "القوالب قالب رسائل جاهزة نماذج templates template ready messages samples",
    "tool:SafetyCenter": "الامان الحماية الحظر حد يومي ايقاف امان safety ban limits protection cooldown daily cap"
  };
  // Title words of a page/tool in both languages, so English finds Arabic pages and the other way round.
  var PAGE_KEYS = { home: "nav.home", composer: "nav.composer", contacts: "nav.contacts", campaigns: "nav.campaigns", leads: "nav.leads", "ai-reply": "nav.ai", tools: "nav.tools", accounts: "nav.accounts", settings: "nav.settings" };
  function both(key) {
    return [(I18N.en || {})[key], (I18N.ar || {})[key]].filter(Boolean).join(" ");
  }
  function keywords(kind, id, tool) {
    var parts = [SYN[kind + ":" + id] || ""];
    if (kind === "page" && PAGE_KEYS[id]) parts.push(both(PAGE_KEYS[id]));
    if (kind === "tool" && tool) {
      parts.push(tool.title || "", tool.summary || "", tool.category || "", both("tool." + tool.title), both("toolDesc." + tool.id), both("tools.category." + String(tool.category || "").toLowerCase()));
    }
    return parts.join(" ");
  }

  // Settings items: each opens Settings on its tab.
  var SETTINGS = [
    { tab: "general", key: "settings.profile", icon: "accounts", syn: "الملف الشخصي الاسم الصورة صورتي اسمي profile name avatar photo picture" },
    { tab: "general", key: "settings.language", icon: "globe", syn: "اللغة لغة عربي العربية انجليزي الانجليزية language english arabic translate" },
    { tab: "general", key: "settings.theme", icon: "moon", syn: "المظهر الوضع داكن ليلي فاتح نهاري الثيم شكل appearance theme dark mode light mode night" },
    { tab: "general", key: "settings.accent", icon: "sun", syn: "لون الالوان لون الواجهة accent color colour colors" },
    { tab: "sending", key: "settings.sendingPace", icon: "clock", syn: "سرعة الارسال التاخير الفاصل المهلة انتظار بطء delay pace speed interval wait throttle" },
    { tab: "integrations", key: "settings.integrations", icon: "plug", syn: "الاتصالات اتصال جوجل قوقل ربط جوجل تكامل جهات اتصال جوجل تقويم جداول google integrations connections connect google calendar sheets gmail" },
    { tab: "integrations", key: "settings.whatsappAccounts", icon: "device", syn: "حسابات واتساب الحسابات ربط واتساب whatsapp accounts connect whatsapp" },
    { tab: "advanced", key: "settings.activity", icon: "activity", syn: "سجل النشاط النشاط التقارير تقرير سجل history log reports report activity" },
    { tab: "sending", key: "settings.countryCode", icon: "settings", syn: "رمز الدولة مفتاح الدولة كود الدولة 966 country code prefix dial code" },
    { tab: "sending", key: "settings.hideLinkPreviews", icon: "settings", syn: "معاينة الروابط روابط link preview previews" },
    { tab: "sending", key: "settings.typing", icon: "message", syn: "يكتب الكتابة مؤشر الكتابة جاري الكتابة كتابة typing indicator is typing composing human" },
    { tab: "maps", key: "settings.mapsSection", icon: "map", syn: "خرائط جوجل اعدادات الخرائط maps layout scroll delay" },
    { tab: "advanced", key: "settings.advanced", icon: "settings", syn: "متقدم متقدمة اعدادات متقدمة advanced" },
    { tab: "about", key: "settings.updateCheck", icon: "refresh", syn: "تحديث التحديثات الاصدار النسخة نسخة جديدة update updates version upgrade" },
    { tab: "about", key: "settings.dataFolder", icon: "folder", syn: "مجلد البيانات الملفات data folder files backup" },
    { tab: "about", key: "settings.support", icon: "mail", syn: "الدعم مساعدة تواصل الشروط الخصوصية حول support help contact terms privacy about" }
  ];
  var TAB_KEYS = { general: "settings.general", sending: "settings.tabSending", integrations: "settings.tabConnections", maps: "settings.tabMaps", advanced: "settings.advanced", about: "settings.about" };
  function t(key, vars) { return Y.ui && Y.ui.t ? Y.ui.t(key, vars) : key; }
  function settings() {
    return SETTINGS.map(function (item) {
      var tab = t(TAB_KEYS[item.tab]);
      return {
        tab: item.tab, icon: item.icon, title: t(item.key),
        sub: t("search.inSettings", { tab: tab }),
        keywords: [item.syn, both(item.key), both(TAB_KEYS[item.tab]), SYN["page:settings"]].join(" ")
      };
    });
  }

  // Score of one palette item for the typed text; 0 = no match. Every typed word has to match something.
  function score(query, item) {
    var qWords = norm(query).split(" ").filter(Boolean);
    if (!qWords.length) return 1;
    var fields = [[item.title, 3], [item.sub, 1], [item.keywords, 2], [item.id, 1]];
    var prepared = fields.map(function (f) { return { words: words(f[0]), text: norm(f[0]), weight: f[1] }; });
    var total = 0;
    for (var i = 0; i < qWords.length; i++) {
      var best = 0;
      for (var j = 0; j < prepared.length; j++) {
        var s = tokenScore(qWords[i], prepared[j].words, prepared[j].text) * prepared[j].weight;
        if (s > best) best = s;
      }
      if (!best) return 0;
      total += best;
    }
    var title = norm(item.title), full = norm(query);
    if (title === full) total += 40;
    else if (title.indexOf(full) === 0) total += 20;
    return total;
  }

  Y.search = { normalize: norm, keywords: keywords, settings: settings, score: score };

  // ---- One-click fixes ----------------------------------------------------------------------------------
  var WA_RE = /(واتساب|whatsapp)/;
  var WA_DOWN_RE = /(غير متصل|اتصل|اربط|ربط|انقطع|امسح|offline|not connected|disconnected|connect|scan)/;
  var GOOGLE_RE = /(google|جوجل|قوقل)/;
  var GOOGLE_DOWN_RE = /(غير مربوط|اربط|ربط|انتهت|not connected|connect|reconnect|expired)/;
  function rawText(el) { return String(el.textContent || "").toLowerCase(); }
  function needsWhatsApp(text) { return WA_RE.test(text) && WA_DOWN_RE.test(text); }
  function needsGoogle(text) { return GOOGLE_RE.test(text) && !/(maps|خرائط|ماب)/.test(text) && GOOGLE_DOWN_RE.test(text); }
  function connected() {
    var s = Y.ui && Y.ui.state ? Y.ui.state() : null;
    return !!(s && (s.connected || s.connection === "connected"));
  }
  function fixWhatsApp() {
    if (!Y.ui) return;
    Y.ui.navigate("accounts");
    if (!connected() && Y.ui.bridge) Y.ui.bridge.send("open-whatsapp", {}).catch(function () { });
  }
  function fixGoogle() {
    if (Y.ui && Y.ui.openIntegrations) Y.ui.openIntegrations();
  }
  function fixFor(text) {
    if (needsGoogle(text)) return { run: fixGoogle, label: "fix.connectGoogle" };
    if (needsWhatsApp(text)) return { run: fixWhatsApp, label: "fix.connectWhatsApp" };
    return null;
  }
  // A status chip or notice that says something can't be done yet becomes a button to the fix.
  function upgradeNotices(root) {
    var list = (root || document).querySelectorAll(".notice:not(.success):not([data-shell-fix])");
    for (var i = 0; i < list.length; i++) {
      var el = list[i];
      // Notices inside controls, or that already carry their own fix button, stay as they are.
      if (el.closest("button, a, .modal, #ytour") || el.querySelector("button, a, [data-action]")) continue;
      var fix = fixFor(rawText(el));
      if (!fix) continue;
      if (fix.run === fixWhatsApp && connected()) continue;
      el.setAttribute("data-shell-fix", fix.label);
      el.classList.add("shell-fix");
      el.setAttribute("role", "button");
      el.setAttribute("tabindex", "0");
      el.setAttribute("title", t(fix.label));
      var go = document.createElement("span");
      go.className = "shell-fix-go";
      go.textContent = t(fix.label);
      el.appendChild(go);
    }
  }
  document.addEventListener("click", function (event) {
    var el = event.target.closest && event.target.closest("[data-shell-fix]");
    if (!el) return;
    event.preventDefault();
    event.stopPropagation();
    var fix = fixFor(rawText(el)) || (el.getAttribute("data-shell-fix") === "fix.connectGoogle" ? { run: fixGoogle } : { run: fixWhatsApp });
    if (el.classList.contains("toast")) el.remove();
    fix.run();
  }, true);
  document.addEventListener("keydown", function (event) {
    if ((event.key === "Enter" || event.key === " ") && event.target && event.target.getAttribute && event.target.getAttribute("role") === "button" && event.target.hasAttribute("data-shell-fix")) {
      event.preventDefault();
      event.target.click();
    }
  }, true);
  // Toasts about a missing connection get the same button.
  function upgradeToast(card) {
    if (!card || !card.classList || !card.classList.contains("toast") || card.querySelector(".shell-toast-fix")) return;
    var fix = fixFor(rawText(card));
    if (!fix) return;
    if (fix.run === fixWhatsApp && connected()) return;
    var button = document.createElement("button");
    button.type = "button";
    button.className = "shell-toast-fix";
    button.textContent = t(fix.label);
    button.addEventListener("click", function (event) { event.stopPropagation(); card.remove(); fix.run(); });
    var close = card.querySelector("button");
    card.insertBefore(button, close || null);
  }

  var pending = false;
  function scan() {
    pending = false;
    var content = document.getElementById("content");
    if (content) upgradeNotices(content);
  }
  function schedule() {
    if (pending) return;
    pending = true;
    (window.requestAnimationFrame || setTimeout)(scan);
  }
  // The sidebar's collapse control (bottom of the sidebar) says what it will do: collapse or expand.
  function syncCollapse() {
    var button = document.querySelector(".sidebar-collapse");
    var app = document.getElementById("app");
    if (!button || !app) return;
    var label = t(app.classList.contains("sidebar-collapsed") ? "nav.expand" : "nav.collapse");
    if (button.getAttribute("aria-label") !== label) button.setAttribute("aria-label", label);
    if (button.title !== label) button.title = label;
  }
  function start() {
    var app = document.getElementById("app");
    if (app && window.MutationObserver) {
      new MutationObserver(syncCollapse).observe(app, { attributes: true, attributeFilter: ["class"] });
      new MutationObserver(syncCollapse).observe(document.documentElement, { attributes: true, attributeFilter: ["lang"] });
    }
    syncCollapse();
    var content = document.getElementById("content");
    if (content && window.MutationObserver) new MutationObserver(schedule).observe(content, { childList: true, subtree: true });
    var stack = document.getElementById("toast-stack");
    if (stack && window.MutationObserver) {
      new MutationObserver(function (records) {
        records.forEach(function (record) { Array.prototype.forEach.call(record.addedNodes, upgradeToast); });
      }).observe(stack, { childList: true });
    }
    schedule();
  }
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", start);
  else start();
})();

/* ux20 (UX 2.0): HTML helpers for the shared components in ux20.css, so every page builds chips, dots, stats,
   progress bars and empty states the same way. All text is escaped; pass already-translated strings (t(...)).
     YAJES.ux20.chip(text, tone?, { dot: true, icon: "check", outline: true, title: "..." })
     YAJES.ux20.dot(tone?, { pulse: true, label: "Online" })      tone: brand|success|warning|danger|info|neutral
     YAJES.ux20.stat(label, value, { meta: "...", tone: "success" })
     YAJES.ux20.progress(value, max, { tone: "success", thin: true, label: "..." })
     YAJES.ux20.empty(iconName, title, body, actionsHtml?)
     YAJES.ux20.tone(connectionKey)  -> the chip/dot tone for a WhatsApp connection state */
(function () {
  "use strict";
  var Y = window.YAJES = window.YAJES || {};
  var TONES = ["brand", "success", "warning", "danger", "info", "neutral"];
  function esc(value) {
    if (Y.ui && Y.ui.esc) return Y.ui.esc(value);
    return String(value == null ? "" : value).replace(/[&<>"']/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", "\"": "&quot;", "'": "&#39;" }[c]; });
  }
  function icon(name) { return name && Y.ui && Y.ui.icon ? '<span class="icon">' + Y.ui.icon(name) + "</span>" : ""; }
  function tone(value) { return TONES.indexOf(value) >= 0 ? value : ""; }
  function cls(base, parts) { return [base].concat(parts.filter(Boolean)).join(" "); }
  function dot(t, opts) {
    opts = opts || {};
    var label = opts.label ? ' role="img" aria-label="' + esc(opts.label) + '" title="' + esc(opts.label) + '"' : ' aria-hidden="true"';
    return '<span class="' + cls("ux20-dot", [tone(t), opts.pulse ? "pulse" : ""]) + '"' + label + "></span>";
  }
  function chip(text, t, opts) {
    opts = opts || {};
    var inner = (opts.icon ? icon(opts.icon) : opts.dot ? dot(t) : "") + "<span>" + esc(text) + "</span>";
    return '<span class="' + cls("ux20-chip", [tone(t), opts.outline ? "outline" : ""]) + '"' + (opts.title ? ' title="' + esc(opts.title) + '"' : "") + ">" + inner + "</span>";
  }
  function stat(label, value, opts) {
    opts = opts || {};
    return '<div class="' + cls("ux20-stat", [tone(opts.tone)]) + '"><span class="ux20-stat-label">' + esc(label) + '</span><strong class="ux20-stat-value">' + esc(value) + "</strong>" +
      (opts.meta ? '<span class="ux20-stat-meta">' + esc(opts.meta) + "</span>" : "") + "</div>";
  }
  function progress(value, max, opts) {
    opts = opts || {};
    var v = Number(value) || 0, m = Number(max) || 0;
    var pct = m > 0 ? Math.max(0, Math.min(100, (v / m) * 100)) : 0;
    return '<div class="' + cls("ux20-progress", [tone(opts.tone), opts.thin ? "thin" : ""]) + '" role="progressbar" aria-valuemin="0" aria-valuemax="' + esc(m) + '" aria-valuenow="' + esc(v) + '"' +
      (opts.label ? ' aria-label="' + esc(opts.label) + '"' : "") + '><span style="width:' + pct.toFixed(1) + '%"></span></div>';
  }
  function empty(iconName, title, body, actionsHtml) {
    return '<div class="ux20-empty"><div class="ux20-empty-icon">' + icon(iconName || "info") + "</div>" +
      (title ? "<h3>" + esc(title) + "</h3>" : "") + (body ? "<p>" + esc(body) + "</p>" : "") +
      (actionsHtml ? '<div class="ux20-empty-actions">' + actionsHtml + "</div>" : "") + "</div>";
  }
  function connectionTone(key) {
    return key === "connected" ? "success" : key === "qr" ? "warning" : key === "connecting" ? "info" : "danger";
  }
  Y.ux20 = { chip: chip, dot: dot, stat: stat, progress: progress, empty: empty, tone: connectionTone, tones: TONES.slice() };
})();
