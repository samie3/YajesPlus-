// Mocked WebView2 bridge for checking the Web UI in a normal browser (tools/webui-check/check.py).
// Answers every bridge command with plausible data; nothing here ships with the app.
(function () {
  "use strict";
  var AR = ["أحمد العتيبي", "سارة القحطاني", "خالد الدوسري", "نورة الحربي", "شركة المدار التجارية", "عبدالرحمن الشمري", "فهد المالكي", "مها الزهراني"];
  var lang = (window.__MOCK_LANG || "ar");
  function contacts(n) {
    var out = [];
    for (var i = 0; i < n; i++) out.push({ name: AR[i % AR.length] + (i >= AR.length ? " " + i : ""), phone: "9665" + String(10000000 + i * 7919).slice(0, 8), rowIndex: i });
    return out;
  }
  var tools = [
    ["GrabGroupMembers", "Get Group Members", "Collect"], ["GrabActiveGroupMembers", "Active Group Members", "Collect"], ["ContactListGrabber", "Save My Contacts", "Collect"],
    ["GrabChatList", "Chat List Export", "Collect"], ["PollReport", "Poll Results", "Collect"], ["AutoGroupJoiner", "Group Joiner", "Groups"],
    ["GetWhatsAppGroupLinksfromweb", "Find Group Links on the Web", "Groups"], ["GroupFinder", "Group Finder", "Groups"], ["BulkGroupGenerator", "Create Groups in Bulk", "Groups"],
    ["BulkAddGroupMembers", "Add Members in Bulk", "Groups"], ["GroupLinkVerify", "Check Group Links", "Groups"], ["WhatsAppAutoreplyBot", "Auto Reply Bot", "Automate"],
    ["WhatsAppNumberFilter", "Number Checker", "Automate"], ["WhatsAppWarmer", "Account Warm-up", "Automate"], ["WhatsAppWarmerGroup", "Group Warm-up", "Automate"],
    ["Scheduler", "Scheduled Sends", "Automate"], ["GoogleMagDataExtractor", "Google Maps Leads", "Leads"], ["WebsiteEmailMobileExtractor", "Website Contact Finder", "Leads"],
    ["SocialMediaExtractor", "Social Media Finder", "Leads"], ["GoogleContactCSVGenerator", "Google Contacts File", "Leads"], ["AIReply", "AI Reply", "Automate"],
    ["BroadcastStudio", "Broadcast Studio", "Automate"], ["SavedNumbers", "Saved Numbers", "Collect"], ["GoogleContactsSync", "Google Contacts Sync", "Leads"],
    ["MessageTemplates", "Message Templates", "Automate"], ["SafetyCenter", "Safety Center", "Automate"]
  ].map(function (x) { return { id: x[0], title: x[1], summary: x[1], category: x[2] }; });
  var bigN = Number(window.__MOCK_CONTACTS || 2000);
  var all = contacts(bigN);
  var state = {
    language: lang, version: "1.0.33", webview: "131.0", dataFolder: "C:\\Users\\user\\AppData\\Local\\YajesPlus\\Data", trial: { active: true, ended: false, days: 3, daysLeft: 2, hoursLeft: 47, activated: false }, connection: "connected", connected: true,
    counts: { contacts: all.length, groups: 34 }, contacts: all.slice(0, 2000),
    groups: Array.from({ length: 34 }, function (_, i) { return { name: "مجموعة العملاء " + (i + 1), id: "1203" + i + "@g.us", canSend: i % 3 ? true : (i % 2 ? false : null) }; }),
    recentChats: Array.from({ length: 12 }, function (_, i) { return { name: AR[i % 8], phone: "96655" + (1000000 + i), isGroup: i % 5 === 0 }; }),
    messages: { contacts: ["عروض نهاية الأسبوع\n[الاسم الأول]، استفد من خصم {15%|20%|25%} على منتجاتك المفضلة هذا الأسبوع فقط.", "", "", "", ""], groups: ["", "", "", "", ""] },
    campaign: { attachments: {}, pace: { preset: "safe" } }, running: false, interrupted: [],
    advanced: { countryCode: "966", skipSent: true, skipSentDays: 14, filterNumbers: true }, tools: tools,
    links: { site: "https://plus.yaajes.com", termsAr: "https://plus.yaajes.com/terms/", termsEn: "https://plus.yaajes.com/en/terms/" }
  };
  // 1.0.33: window.__MOCK_FRESH = "link" | "contacts" | "send" starts a new workspace at that first-run step
  // (WhatsApp not linked / no contacts / nothing sent yet) for the Home step strip.
  var fresh = window.__MOCK_FRESH || "";
  if (fresh) {
    if (fresh === "link") { state.connection = "disconnected"; state.connected = false; }
    if (fresh === "link" || fresh === "contacts") { state.counts = { contacts: 0, groups: 0 }; state.contacts = []; state.groups = []; state.recentChats = []; }
  }
  var accounts = [{ id: "1", name: "Profile1", sessionName: "Profile1", sessionId: "s1", isDefault: true }, { id: "2", name: "المبيعات", sessionName: "sales", sessionId: "s2", isDefault: false }];
  var rules = [
    { index: 0, sender: "السعر", type: "Contains", fallback: false, active: true, messageCount: 1, message: "الأسعار تبدأ من 99 ريال مع خصم 15% هذا الأسبوع.", attachments: 0 },
    { index: 1, sender: "الموقع", type: "Contains", fallback: false, active: true, messageCount: 1, message: "موقعنا: الرياض - حي العليا، طريق الملك فهد.", attachments: 0 },
    { index: 2, sender: "التوصيل", type: "Contains", fallback: false, active: true, messageCount: 1, message: "التوصيل متاح لجميع مدن المملكة خلال 24-48 ساعة.", attachments: 0 }
  ];
  function leadsRows(n) { var r = []; for (var i = 0; i < n; i++) r.push({ key: "p" + i, title: ["مطعم السنبلة", "مطعم البيك", "مطعم الرومانسية", "مطعم النخيل"][i % 4] + " " + (i + 1), phone: "+9665" + (10000000 + i * 7919), phoneKind: i % 4 ? "mobile" : "landline", category: "مطاعم", address: "حي العليا، الرياض", city: "الرياض", rating: 4.2, reviews: 30 + i, latitude: 24.69 + (i % 20) / 200, longitude: 46.67 + (i % 13) / 200, contacted: i % 7 === 0 }); return r; }
  function mockRun() {
    return { active: true, id: "run1", name: "حملة 22 ديسمبر", kind: "contacts", scheduled: false, connection: "connected", state: "running", total: 40, done: 13, sent: 12, failed: 1, skipped: 0, remaining: 27,
      tracked: 12, delivered: 9, read: 4, percent: 32, current: { target: "966510007919", name: "سارة القحطاني" }, startedAt: new Date().toISOString().slice(0, 19), elapsed: 260, eta: 540, pace: null, reportId: "", check: null, problem: "", hold: "",
      accounts: [{ id: "1", name: "Profile1", number: "966500000001", status: "connected", sent: 7, remainingToday: 73, failed: 1, delivered: 5, read: 2, pending: 12 },
        { id: "2", name: "المبيعات", number: "966500000002", status: "connected", sent: 5, remainingToday: 75, failed: 0, delivered: 4, read: 2, pending: 15 }] };
  }
  function mockSession(mode) {
    return { id: "ss1", mode: mode, title: "", status: mode === "cloud" ? "running" : "running", problem: "", created: new Date().toISOString(), finished: "", cloudKind: "text", templateName: "",
      index: 4, total: 120, sent: 4, skipped: 1, failed: 0, optedOut: 0, pending: 115,
      current: { phone: "966510007919", name: AR[1], status: "pending", message: "مرحبا " + AR[1] + "، استفد من خصم 20% هذا الأسبوع.\nللإيقاف أرسل: إلغاء" }, items: [] };
  }
  function mockStore() {
    var cloud = window.__MOCK_SM_CLOUD !== false;
    return { edition: "full", version: "1.0.36", language: lang, unlocked: false, noDailyCap: true, locked: false, trial: state.trial, freeLimit: 0, usedToday: 0, remaining: -1,
      settings: { mode: "assisted", openIn: "app", addOptOutLine: true, optOutLine: "" },
      cloud: { configured: cloud, phoneNumberId: cloud ? "106540352242922" : "", businessAccountId: cloud ? "102290129340398" : "", apiVersion: "v27.0", hasToken: cloud, verifiedName: cloud ? "متجر ياجس" : "", displayNumber: cloud ? "+966 50 000 0001" : "", checkedAt: "" },
      counts: { contacts: all.length, optedIn: 1200, optedOut: 3, noConsent: all.length - 1203 }, lists: [], history: [], reminders: [],
      session: window.__MOCK_SM_SESSION ? mockSession(window.__MOCK_SM_SESSION) : null };
  }
  function answer(type, payload) {
    switch (type) {
      case "ready": return { state: state };
      case "set-language": state.language = payload.language; setTimeout(function () { push({ type: "state", state: state }); }, 10); return {};
      case "list-accounts": return { accounts: accounts };
      // UI 2.0: the live account list (p0.js) with a status per account, as YajesForm.WebBridge.cs "accounts.state" sends it.
      case "accounts.state": return { accounts: accounts.map(function (a, i) { return Object.assign({}, a, { status: window.__MOCK_ACC_STATUS || (fresh === "link" ? "logged-out" : "connected"), number: "96650000000" + (i + 1), remainingToday: 78 - i * 3 }); }), dailyCap: 80 };
      case "campaign.launch-info": return { accounts: accounts.map(function (a) { return { sessionId: a.sessionId, name: a.name, primary: a.isDefault }; }), multiAccount: true, pace: {}, defaultName: "حملة 22 ديسمبر" };
      case "safety.state": return { paused: false, sentToday: fresh ? 0 : 2, dailyCap: 80, history: [], settings: {} };
      case "warm-up.state": return { running: false, sent: 0 };
      case "warm-up.accounts": return { accounts: accounts.map(function (a) { return { sessionId: a.sessionId, name: a.name, open: a.isDefault }; }) };
      case "getstarted.state": return { templates: 1, testSent: false, hidden: false };
      case "campaign-report.list": return { campaigns: [{ id: "c1", name: "عروض الجمعة", status: "done", sent: 120, total: 124, failed: 4, lastRun: new Date().toISOString() }] };
      // UI 2.0: a few built-in templates like the ones the app ships (Ramadan, offers, reminders), for the Templates screenshots.
      case "templates.state": return { customs: [{ id: "t1", name: "عروض نهاية الأسبوع", text: "مرحبا [الاسم]", category: "offers", lang: "ar" }], builtins: [
        { id: "b1", builtin: true, category: "seasonal", lang: "ar", name: "رمضان كريم", text: "[الاسم]، رمضان كريم وكل عام وأنتم بخير. خصم 15% على طلباتكم طوال الشهر." },
        { id: "b2", builtin: true, category: "seasonal", lang: "en", name: "Ramadan Kareem", text: "[NAME], Ramadan Kareem from all of us. Enjoy 15% off your orders all month." },
        { id: "b3", builtin: true, category: "offers", lang: "ar", name: "عرض جديد", text: "مرحبا [الاسم]، لدينا عرض جديد لهذا الأسبوع فقط. رد بكلمة نعم لنرسل لك التفاصيل." },
        { id: "b4", builtin: true, category: "reminders", lang: "ar", name: "تذكير بالموعد", text: "تذكير: موعدك غدًا الساعة [TIME]. للتأكيد رد بـ 1، وللتأجيل رد بـ 2." },
        { id: "b5", builtin: true, category: "greetings", lang: "en", name: "Welcome new customer", text: "Welcome [FIRST_NAME]! Thanks for choosing us. Reply here any time you need help." },
        { id: "b6", builtin: true, category: "seasonal", lang: "ar", name: "اليوم الوطني السعودي", text: "[الاسم]، كل عام والوطن بخير. احتفل معنا بخصم 23% بمناسبة اليوم الوطني." },
        { id: "b7", builtin: true, category: "orders", lang: "ar", name: "الطلب جاهز", text: "[الاسم]، طلبك رقم [RANDOM] جاهز للاستلام. نسعد بخدمتك." },
        { id: "b8", builtin: true, category: "support", lang: "en", name: "Price inquiry reply", text: "Hi [FIRST_NAME], prices start at 99 SAR. Tell us what you need and we'll send the details." }] };
      case "numbers.parse": {
        var lines = String(payload.text || "").split(/\n/).filter(function (l) { return /\d{7,}/.test(l.replace(/\D/g, "")); });
        return { count: lines.length, duplicates: 0, invalid: 0, named: 0, numbers: lines.slice(0, 60).map(function (l) { return { number: "966" + l.replace(/\D/g, "").replace(/^(966|0)/, ""), name: l.replace(/[\d+\s-]/g, "").trim(), kind: "mobile" }; }) };
      }
      case "numbers.clipboard": return { text: window.__clip || "" };
      // 1.0.28: window.__MOCK_RUN = true shows a running two-number campaign (per-account sent, delivered, failed, pending).
      case "campaign-run.state": return window.__MOCK_RUN ? { run: mockRun(), rows: [] } : { active: false };
      case "auto-reply.list": return { path: "C:\\Users\\user\\AppData\\Local\\YajesPlus\\Data\\WaAutoreplyRules.json", rules: rules };
      case "auto-reply.test": { var m = rules.filter(function (r) { return String(payload.text || "").indexOf(r.sender) >= 0; })[0]; return m ? { matched: true, keyword: m.sender, reply: m.message, fallback: false } : { matched: false }; }
      case "inbox.state": return { running: false, engine: true, settings: { enabled: false, aiEnabled: false, autoSave: true, replyToGroups: false, voiceReply: false, cooldownDays: 1, maxPerHour: 30 }, recent: [], replies: 41, repliesToday: 7 };
      case "ai-reply.state": return { provider: "openai", apiKeyMasked: "sk-••••", hasApiKey: true, model: "auto", systemPrompt: "رد مختصر ومباشر بلهجة المتجر.", enabled: true, prompts: [] };
      case "audience.state": return { lists: [{ id: "l1", name: "عملاء الرياض", count: 1240, phones: [] }, { id: "l2", name: "VIP", count: 86, phones: [] }, { id: "l3", name: "أطباء أسنان الرياض", count: 168, phones: [], rule: { city: "الرياض", category: "طبيب أسنان", source: "maps", tag: "", addedDays: 0, text: "" } }], last: null, total: all.length, contacts: all.slice(0, 1200).map(function (c) { return { name: c.name, phone: c.phone }; }) };
      case "contacts-view.rows": return { total: all.length, rows: all.map(function (c, i) { return [i, c.phone, c.name, i % 3 ? "الرياض" : "جدة", i % 4 ? "" : "VIP", i % 6 === 0, "", "", i % 7 === 3 ? 1 : (i % 29 === 5 ? 2 : 0)]; }), lists: [] };
      // 1.0.28 compliance (compliance.js, contacts-plus.js).
      case "compliance.state": return { detectKeywords: true, appendOptOutLine: true, optOutLine: "", defaultLineAr: "للإيقاف أرسل: إلغاء", defaultLineEn: "To stop these messages, reply STOP", keywords: ["STOP", "UNSUBSCRIBE", "إلغاء", "إيقاف", "توقف", "لا ترسل"] };
      case "compliance.save": return Object.assign(answer("compliance.state", {}), payload);
      case "optout.list": return { count: 2, items: [{ key: "966501234567", phone: "+966501234567", name: AR[0], at: new Date().toISOString(), source: "reply", detail: "إلغاء" }, { key: "lid:136322379415602", phone: "lid:136322379415602", name: "", at: new Date(Date.now() - 86400000).toISOString(), source: "contacts", detail: "" }], log: [{ phone: "+966501234567", action: "out", at: new Date().toISOString(), source: "reply", detail: "إلغاء" }, { phone: "+966552223333", action: "in", at: new Date(Date.now() - 3600000).toISOString(), source: "settings", detail: "" }] };
      case "optout.set": return { changed: (payload.phones || []).length, invalid: 0, total: (payload.phones || []).length, optOut: payload.optOut !== false, count: 3 };
      case "backup.create": return { cancelled: false, path: "C:\\Users\\user\\Documents\\Yajes Plus\\Backups\\YajesPlus-backup.yajesbackup", files: 9, size: 123456 };
      case "backup.pick": return { cancelled: false, path: "C:\\backup.yajesbackup", createdUtc: new Date().toISOString(), appVersion: "1.0.28", files: 9 };
      case "backup.restore": return { restored: 9, restarting: true };
      case "views.list": return { views: [] };
      case "contacts-store.state": return { saving: true, contacts: all.length + 40, inList: all.length, removed: window.__removed == null ? 40 : window.__removed, savedAt: new Date().toISOString(), error: "" };
      case "contacts-store.restore": { var n = window.__removed == null ? 40 : window.__removed; window.__removed = 0; return { restored: n, added: n, count: all.length + n }; }
      case "audience.rule-facets": return { total: all.length, cities: [{ value: "الرياض", count: 1400 }, { value: "جدة", count: 600 }], categories: [{ value: "طبيب أسنان", count: 168 }, { value: "مطاعم", count: 120 }], sources: [{ value: "maps", count: 380 }, { value: "contacts-list", count: 1620 }], tags: [{ value: "عيادات أسنان في الرياض", count: 168 }] };
      case "audience.rule-preview": { var r = payload.rule || {}; if (!r.city && !r.category && !r.source && !r.tag && !r.addedDays && !r.text) throw new Error("Choose at least one condition (city, category, source, tag, date added or words)."); window.__rulePreview = r; return { count: r.city === "جدة" ? 600 : 168, sample: [{ phone: "966501234567", name: "عيادة الابتسامة" }, { phone: "966551112222", name: "مركز النخبة" }] }; }
      case "audience.rule-save": window.__ruleSaved = payload; return { id: payload.id || "l9", count: 168, state: answer("audience.state", {}) };
      case "maps-save-job": window.__mapsSaved = payload; return { id: payload.id || "j2", note: "", state: answer("maps-state", {}).state };
      case "maps-state": return { state: { engine: { available: true, ready: true }, autosync: { j1: { on: true, list: "عيادات مكة", lastAt: new Date().toISOString(), lastAdded: 12, lastTotal: 190, lastError: "" } }, jobs: [{ id: "j1", name: "عيادات أسنان - مكة", queries: "عيادات أسنان في مكة", daily: true, places: 215, lastRunAt: new Date().toISOString(), lastRun: new Date().toISOString() }], stats: { places: 215, jobs: 1, runs: 1 } } };
      case "leads-view.rows": { var rows = leadsRows(215); var o = payload.offset || 0, l2 = payload.limit || 200; return { total: rows.length, rows: rows.slice(o, o + l2) }; }
      case "leads-view.facets": return { categories: [{ name: "مطاعم", count: 120 }], cities: [{ name: "الرياض", count: 215 }] };
      case "google.status": return { available: true, connected: false };
      case "blocklist.get": return { numbers: [] };
      // 1.0.36: the official send ways of the full edition (send-methods.js). window.__MOCK_SM_SESSION = "assisted" | "cloud"
      // opens a send in progress; window.__MOCK_SM_CLOUD = false shows Cloud API as not set up.
      case "store.state": return mockStore();
      case "store.preview": return { send: 118, optedOut: 3, noConsent: payload.confirm ? 0 : 4, invalid: 1, duplicates: 2, recent: 2, withConfirmation: 122, preview: "", firstName: AR[0], firstPhone: "966510000000", remaining: -1 };
      case "store.session.start": window.__smStarted = payload; return { ok: true, session: mockSession(payload.mode === "cloud" ? "cloud" : "assisted"), skipped: { optedOut: 3, noConsent: 0, invalid: 1, duplicates: 2, recent: 2 } };
      case "store.session.open": return { ok: true, session: Object.assign(mockSession("assisted"), { current: { phone: "966510007919", name: AR[1], status: "opened", message: "مرحبا " + AR[1] } }) };
      case "store.session.mark": case "store.session.resume": return { ok: true, session: mockSession(window.__MOCK_SM_SESSION || "assisted") };
      case "store.session.stop": case "store.session.close": case "store.settings.save": case "store.cloud.clear": return { ok: true };
      case "store.cloud.save": return { ok: true, verifiedName: "متجر ياجس", displayNumber: "+966 50 000 0001" };
      case "store.cloud.templates": return { templates: [{ name: "weekend_offer", language: "ar", status: "APPROVED", category: "MARKETING", body: "مرحبا {{1}}", variables: 1 }] };
      case "updates.check": return { configured: true, available: false, latest: "1.0.21" };
      case "schedules.list": return { checkerRunning: true, keepReports: true, tray: false, localZone: "Arab Standard Time", localZoneName: "UTC+03:00 Kuwait, Riyadh", schedules: [
        { id: "s1", name: "عروض الجمعة", type: "SINGLE", status: "PENDING", date: "2026-12-25 09:00", dateValue: "2026-12-25T09:00", localDate: "2026-12-25 09:00", timeZone: "Arab Standard Time", timeZoneName: "UTC+03:00 Kuwait, Riyadh", otherZone: false, repeat: "weekly", bookState: "pending", hasResult: false },
        { id: "s2", name: "London clients", type: "SINGLE", status: "PENDING", date: "2026-12-26 09:00", dateValue: "2026-12-26T09:00", localDate: "2026-12-26 12:00", timeZone: "GMT Standard Time", timeZoneName: "UTC+00:00 Dublin, Edinburgh, Lisbon, London", otherZone: true, repeat: "once", bookState: "pending", hasResult: false },
        { id: "s3", name: "تذكير المجموعات", type: "GROUP", status: "MISSED", date: "2026-12-22 18:00", dateValue: "2026-12-22T18:00", localDate: "2026-12-22 18:00", timeZone: "Arab Standard Time", timeZoneName: "UTC+03:00 Kuwait, Riyadh", otherZone: false, repeat: "once", bookState: "missed", hasResult: false }] };
      case "schedules.timezones": return { local: "Arab Standard Time", localName: "UTC+03:00 Kuwait, Riyadh", zones: [{ id: "GMT Standard Time", name: "(UTC+00:00) Dublin, Edinburgh, Lisbon, London" }, { id: "Arab Standard Time", name: "(UTC+03:00) Kuwait, Riyadh" }, { id: "Arabian Standard Time", name: "(UTC+04:00) Abu Dhabi, Muscat" }] };
      case "schedules.missed": return { missed: window.__noMissed ? [] : [{ id: "s3", name: "تذكير المجموعات", type: "GROUP", date: "2026-12-22 18:00", dateValue: "2026-12-22T18:00", timeZoneName: "UTC+03:00 Kuwait, Riyadh", repeat: "daily" }] };
      case "schedules.catchup": window.__catchup = payload; return { queued: (payload.run || []).length, skipped: (payload.skip || []).length, gone: 0, checkerRunning: true };
      case "background.state": return window.__bg || { tray: false, startWithWindows: false, startRegistered: false, notify: false, trayVisible: false };
      case "background.save": { var b = Object.assign({ tray: false, startWithWindows: false, notify: false }, window.__bg || {}, payload); if (!b.tray) b.startWithWindows = false; b.startRegistered = b.startWithWindows; window.__bg = b; return b; }
      case "auto-reply.save": window.__saved = payload; rules.push({ index: rules.length, sender: payload.sender, type: payload.type, fallback: payload.fallback, active: true, messageCount: 1, message: payload.message, attachments: 0 }); return {};
      case "leads-import.preview": return { id: "pv1", label: "عيادات أسنان في الرياض", suggestedList: "عيادات أسنان في الرياض", total: 215, added: 168, same: 31, conflicts: 3, invalid: 9, duplicates: 4, landlines: 22,
        conflictRows: [{ e164: "966501234567", name: "عيادة الابتسامة", existingName: "د. أحمد" }, { e164: "966551112222", name: "Bright Dental", existingName: "سارة" }, { e164: "966561113333", name: "مركز النخبة", existingName: "النخبه" }], sample: [], contacts: 2000, lists: [] };
      case "leads-import.commit": setTimeout(function () { push({ type: "leads-import", phase: "progress", done: 100, total: 215 }); }, 1); return { importId: 1, added: 168, addedToList: 168, updated: 1, unchanged: 31, conflictsKept: 2, invalid: 9, duplicates: 4, landlines: 22, listId: payload.list ? "l9" : "", listName: payload.list || "", listAdded: 202, count: 2168 };
      case "leads-import.history": return { contacts: 2168, imports: [{ id: 1, source: "maps", label: "عيادات أسنان في الرياض", at: new Date().toISOString(), added: 168, updated: 1, unchanged: 31, conflictsKept: 2, list: "عيادات أسنان في الرياض" }] };
      case "google-sync.pull": throw Object.assign(new Error("Your Google connection has expired."), { code: "google.reconnect" });
      case "open-tool": {
        // Mirrors YajesForm.OpenToolSwitch: the app answers by sending { type: "navigate", route } to the page.
        var routes = { GrabGroupMembers: "group-members", GrabActiveGroupMembers: "active-members", ContactListGrabber: "save-contacts", GrabChatList: "chat-export", PollReport: "poll-results",
          AutoGroupJoiner: "group-joiner", GetWhatsAppGroupLinksfromweb: "group-links", GroupFinder: "group-finder", BulkGroupGenerator: "create-groups", BulkAddGroupMembers: "add-members",
          GroupLinkVerify: "check-links", WhatsAppAutoreplyBot: "auto-reply", WhatsAppNumberFilter: "number-checker", WhatsAppWarmer: "warm-up", Scheduler: "schedules",
          GoogleMagDataExtractor: "leads", WebsiteEmailMobileExtractor: "web-contacts", SocialMediaExtractor: "social-finder", GoogleContactCSVGenerator: "contact-csv",
          WhatsAppWarmerGroup: "group-warm-up", AIReply: "ai-reply", BroadcastStudio: "broadcast", SavedNumbers: "saved-numbers", GoogleContactsSync: "google-sync",
          MessageTemplates: "templates", SafetyCenter: "safety" };
        if (routes[payload.id]) setTimeout(function () { push({ type: "navigate", route: routes[payload.id] }); }, 10);
        return {};
      }
      case "inbox.saved": {
        // 1.0.27: the owner's saved numbers as 1.0.27 serves them after cleaning the 1.0.26 file (linked ids without a
        // number are "unknown", the rest got their number back from the label), plus a few ordinary rows.
        var now = Date.now();
        var rows = window.__MOCK_SAVED || [
          { number: "+966553265524", unknown: false, lid: "", name: "", label: "", direction: "in", count: 2, inCount: 2, outCount: 0, lastSeen: new Date(now - 6 * 60000).toISOString() },
          { number: "+12052495785", unknown: false, lid: "", name: "", label: "", direction: "in", count: 2, inCount: 2, outCount: 0, lastSeen: new Date(now - 26 * 3600000).toISOString() },
          { number: "lid:62547659120775", unknown: true, lid: "62547659120775", name: "", label: "", direction: "in", count: 1, inCount: 1, outCount: 0, lastSeen: new Date(now - 3 * 86400000).toISOString() },
          { number: "lid:252793252249852", unknown: true, lid: "252793252249852", name: "", label: "مجتمع رف الثقا", direction: "in", count: 3, inCount: 3, outCount: 0, lastSeen: new Date(now - 4 * 86400000).toISOString() },
          { number: "lid:22853638463708", unknown: true, lid: "22853638463708", name: "أنس النجار TM (أنتيك)", label: "", direction: "in", count: 5, inCount: 5, outCount: 0, lastSeen: new Date(now - 5 * 86400000).toISOString() },
          { number: "+966571251400", unknown: false, lid: "", name: "عميل", label: "عميل", direction: "both", count: 4, inCount: 3, outCount: 1, lastSeen: new Date(now - 40 * 86400000).toISOString() },
          { number: "+966501112233", unknown: false, lid: "", name: "Sara", label: "[in-client1]", direction: "out", count: 1, inCount: 0, outCount: 1, lastSeen: new Date(now - 400 * 86400000).toISOString() }
        ];
        return { total: rows.length, filtered: rows.length, page: 1, pageSize: 100, pages: 1, counts: { all: rows.length, "in": 6, out: 2 }, numbers: rows };
      }
      default: return {};
    }
  }
  // audit.py: with window.__MOCK_XSS every name / title / label the app answers carries an HTML payload; a page that
  // renders it without escaping runs it and records the route in window.__xss.
  var XSS_KEYS = /^(name|title|category|address|city|sender|label|profileName|summary|text|note|subject|defaultName|queries|keyword|reply|tag|tags|list|group|notes)$/;
  var XSS = '<img src=x onerror="(window.__xss=window.__xss||[]).push(location.hash)">';
  function taint(v, key) {
    if (typeof v === "string") return key && XSS_KEYS.test(key) ? v + XSS : v;
    if (Array.isArray(v)) return v.map(function (x) { return taint(x, key); });
    if (v && typeof v === "object") { var o = {}; for (var k in v) o[k] = taint(v[k], k); return o; }
    return v;
  }
  var listeners = [];
  function push(data) { listeners.forEach(function (fn) { try { fn({ data: data }); } catch (e) { console.error(e); } }); }
  window.__mockLog = [];
  // perf.py: replay a full "state" push the way the app sends one after every change.
  window.__mockPushState = function () { var json = JSON.stringify({ type: "state", state: state }); push(JSON.parse(json)); return json.length; };
  window.chrome = window.chrome || {};
  window.chrome.webview = {
    addEventListener: function (name, fn) { if (name === "message") listeners.push(fn); },
    removeEventListener: function () {},
    postMessage: function (msg) {
      window.__mockLog.push(msg.type);
      var data;
      var failure = null;
      try { data = answer(msg.type, msg.payload || {}); } catch (e) { data = {}; failure = e; }
      if (failure && failure.code) { setTimeout(function () { push({ type: "bridgeResponse", id: msg.id, ok: false, error: failure.message, code: failure.code }); }, 5); return; }
      if (window.__MOCK_XSS) data = taint(data);
      setTimeout(function () { push({ type: "bridgeResponse", id: msg.id, ok: true, data: data }); }, 5);
    }
  };
})();
