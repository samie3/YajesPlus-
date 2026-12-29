(function () {
  "use strict";

  const I18N = window.YAJES.i18n;
  const content = document.getElementById("content");
  const nav = document.getElementById("sidebar");
  const toastStack = document.getElementById("toast-stack");
  const modalLayer = document.getElementById("modal-layer");
  const palette = document.getElementById("command-palette");

  // The only external site the app links to. Terms and privacy live on one page; change it here only.
  // Web addresses come from the app (AppLinks.cs) in state.links; nothing here names a page.
  const appLinks = () => (state && state.links) || {};
  const siteUrl = () => appLinks().site || "";
  const termsUrl = () => (state && state.language === "ar" ? appLinks().termsAr : appLinks().termsEn) || "";
  const PREFS_KEY = "yajes.prefs.v1";
  const ACTIVITY_KEY = "yajes.activity.v1";
  const FAVORITES_KEY = "yajes.favorites.v1";
  const RECENT_KEY = "yajes.recent.v1";
  const TEMPLATES_KEY = "yajes.templates.v1";

  const blank = () => ["", "", "", "", ""];
  const state = {
    // 1.0.21: Arabic first; the app's saved language arrives with the first state.
    language: (function () { try { return (JSON.parse(localStorage.getItem("yajes.prefs.v1")) || {}).language === "en" ? "en" : "ar"; } catch (error) { return "ar"; } })(),
    connection: "disconnected",
    connected: false,
    version: "1.0.0",
    versions: { app: "1.0.0", webview: "" },
    dataFolder: "",
    license: "",
    counts: { contacts: 0, groups: 0 },
    contacts: [],
    groups: [],
    recentChats: [],
    messages: { contacts: blank(), groups: blank() },
    running: false,
    advanced: { disableLinkPreview: true, filterNumbers: true, mapsLayout: 1, scrollDelay: 2, browserType: 2, typingIndicator: false },
    tools: [],
    campaign: { attachments: {}, pace: { preset: "safe", waitFrom: 25, waitTo: 45, pauseEvery: 10, pauseFrom: 300, pauseTo: 600 } }
  };

  let route = "home";
  let audience = "contacts";
  let variant = 0;
  // Extra variation slots the user opened with "Add variation" this session, per audience.
  const extraVariants = { contacts: 0, groups: 0 };
  let contactsAudience = "contacts";
  let contactsQuery = "";
  let recentSyncInFlight = false;
  let contactsCacheLoaded = false;
  let contactsSort = { key: "name", direction: 1 };
  let toolQuery = "";
  let toolCategory = "all";
  let toolFavoritesOnly = false;
  let settingsTab = "general";
  let accountsCache = null;
  let loadingAccounts = false;
  const CONTACT_CSV_PAGE_SIZE = 50;
  const contactCsvState = { rows: [], fileName: "", filePath: "", source: "", skipped: 0, truncated: false, loaded: false, loading: false, query: "", page: 0 };
const groupMembersState = { mode: "", groups: [], selected: new Set(), query: "", loading: false, extracting: false, result: null };
  let selectedTemplateId = "";
  let paletteOpen = false;
  let modalFocusBefore = null;
  let paletteFocusBefore = null;
  let composerSaveTimer = null;
  let composerButtons = {};
  let composerButtonMeta = {};
  let composerButtonsRestored = false;
  let previewExpanded = false;
  const previewRandom = 1000 + Math.floor(Math.random() * 9000);
  const captionTimers = {};
  const launch = { source: "contacts", paste: "", pasteCount: null, pasteBusy: false, audience: "", info: null, loading: false, failed: false, advancedOpen: false, selected: null, rotate: true, switchEvery: 10, safeMode: false, when: "now", day: "", time: "", repeat: "once", timeZone: "", name: "", busy: false };
  let reportsCampaigns = [];
  let reportsCampaignsLoaded = false;
  let reportsCampaignsLoading = false;
  let reportsCampaignsAt = 0;
  let stateReceived = false;
  let updateInfo = null;
  let updateCheckInFlight = false;
  let updateAutoChecked = false;

  const prefs = loadJson(PREFS_KEY, { reduceMotion: false, compact: false, sidebarCollapsed: false, language: null, theme: "light", accent: "yajes" });
  // Theme colours. Swatch shows the light-theme colour on one half and the dark-theme colour on the other.
  const ACCENTS = [
    { id: "yajes", light: "#23238f", dark: "#5ee6a8" },
    { id: "green", light: "#0c7a63", dark: "#2bbd97" },
    { id: "blue", light: "#1f5fc9", dark: "#5b9cf5" },
    { id: "purple", light: "#6a3fc6", dark: "#a98bf5" },
    { id: "orange", light: "#c2410c", dark: "#fb923c" },
    { id: "rose", light: "#be123c", dark: "#fb7185" }
  ];
  function accentId(value) {
    return ACCENTS.some((accent) => accent.id === value) ? value : "yajes";
  }
  document.documentElement.setAttribute("data-accent", accentId(prefs.accent));
  document.body.classList.toggle("dark", prefs.theme === "dark");
  let recentTools = loadJson(RECENT_KEY, []);
  let favorites = loadJson(FAVORITES_KEY, []);
  let templates = loadJson(TEMPLATES_KEY, []);
  // Built-in and saved templates from the Templates page (C# templates.state), shown in the composer dropdown.
  let libraryTemplates = [];
  let libraryLoadedAt = 0;
  let activity = loadJson(ACTIVITY_KEY, []);

  const ICONS = {
    grip: '<circle cx="9" cy="6" r="1"/><circle cx="9" cy="12" r="1"/><circle cx="9" cy="18" r="1"/><circle cx="15" cy="6" r="1"/><circle cx="15" cy="12" r="1"/><circle cx="15" cy="18" r="1"/>',
    home: '<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.7V21h14V9.7"/><path d="M9.5 21v-6h5v6"/>',
    compose: '<path d="M12 20h9"/><path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L8 18l-4 1 1-4Z"/>',
    contacts: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>',
    campaigns: '<path d="m3 11 18-5v12L3 14v-3Z"/><path d="M11.6 16.8a3 3 0 1 1-5.8-1.6"/>',
    paperclip: '<path d="m21 11.5-8.6 8.6a5.4 5.4 0 0 1-7.6-7.6l8.6-8.6a3.6 3.6 0 0 1 5.1 5.1l-8.6 8.6a1.8 1.8 0 0 1-2.5-2.5l7.9-7.9"/>',
    image: '<rect x="3" y="4" width="18" height="16" rx="2"/><circle cx="9" cy="10" r="1.8"/><path d="m21 16-5-5-9 9"/>',
    video: '<rect x="2.5" y="6" width="13" height="12" rx="2"/><path d="m15.5 10.5 6-3.5v10l-6-3.5Z"/>',
    file: '<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8Z"/><path d="M14 3v5h5"/><path d="M9 13h6M9 17h4"/>',
    audio: '<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M18.5 11a6.5 6.5 0 0 1-13 0"/><path d="M12 17.5V21"/>',
    gauge: '<path d="M4.9 18a9 9 0 1 1 14.2 0"/><path d="m12 13 4-4"/><circle cx="12" cy="13" r="1.2"/>',
    tools: '<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/>',
    accounts: '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    activity: '<path d="M3 12h4l2.5-7 5 14L17 12h4"/>',
    settings: '<path d="M12 15.5a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7Z"/><path d="M19.4 15a1.7 1.7 0 0 0 .34 1.88l.06.06-2.83 2.83-.06-.06a1.7 1.7 0 0 0-1.88-.34 1.7 1.7 0 0 0-1.03 1.56V21h-4v-.08A1.7 1.7 0 0 0 9 19.36a1.7 1.7 0 0 0-1.88.34l-.06.06-2.83-2.83.06-.06A1.7 1.7 0 0 0 4.63 15a1.7 1.7 0 0 0-1.56-1.03H3v-4h.08A1.7 1.7 0 0 0 4.64 9a1.7 1.7 0 0 0-.34-1.88l-.06-.06 2.83-2.83.06.06A1.7 1.7 0 0 0 9 4.63h.01A1.7 1.7 0 0 0 10.03 3.1V3h4v.08A1.7 1.7 0 0 0 15.04 4.6a1.7 1.7 0 0 0 1.88-.34l.06-.06 2.83 2.83-.06.06A1.7 1.7 0 0 0 19.37 9v.01A1.7 1.7 0 0 0 20.9 10h.1v4h-.08a1.7 1.7 0 0 0-1.52 1Z"/>',
    search: '<circle cx="11" cy="11" r="7"/><path d="m20 20-3.8-3.8"/>',
    wifi: '<path d="M5 12.5a10 10 0 0 1 14 0"/><path d="M8.5 16a5 5 0 0 1 7 0"/><circle cx="12" cy="19" r="1" fill="currentColor" stroke="none"/>',
    menu: '<path d="M4 7h16M4 12h16M4 17h16"/>',
    panel: '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M9 4v16"/>',
    chevron: '<path d="m9 6 6 6-6 6"/>',
    more: '<circle cx="5" cy="12" r="1.2" fill="currentColor" stroke="none"/><circle cx="12" cy="12" r="1.2" fill="currentColor" stroke="none"/><circle cx="19" cy="12" r="1.2" fill="currentColor" stroke="none"/>',
    plus: '<path d="M12 5v14M5 12h14"/>',
    sun: '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/>',
    moon: '<path d="M20 14.5A8 8 0 0 1 9.5 4a8 8 0 1 0 10.5 10.5Z"/>',
    upload: '<path d="M12 16V4"/><path d="m7 9 5-5 5 5"/><path d="M4 20h16"/>',
    paste: '<rect x="7" y="4" width="10" height="17" rx="2"/><path d="M9 4h6v3H9z"/><path d="M9 11h6M9 15h6"/>',
    download: '<path d="M12 4v12"/><path d="m7 11 5 5 5-5"/><path d="M4 20h16"/>',
    trash: '<path d="M4 7h16"/><path d="M9 7V4h6v3"/><path d="m6 7 1 14h10l1-14"/><path d="M10 11v6M14 11v6"/>',
    arrow: '<path d="M4 12h16"/><path d="m14 6 6 6-6 6"/>',
    external: '<path d="M14 4h6v6"/><path d="m20 4-9 9"/><path d="M20 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1h5"/>',
    message: '<path d="M21 11.5a8.4 8.4 0 0 1-9 8.4 9 9 0 0 1-3.8-.9L3 21l1.9-5a8.4 8.4 0 0 1-.9-3.8 8.5 8.5 0 0 1 8.5-8.5 8.4 8.4 0 0 1 8.5 8.4Z"/>',
    star: '<path d="m12 3 2.8 5.7 6.2.9-4.5 4.4 1.1 6.2L12 17.3 6.4 20.2l1.1-6.2L3 9.6l6.2-.9Z"/>',
    smile: '<circle cx="12" cy="12" r="9"/><path d="M8.5 14.5a4.5 4.5 0 0 0 7 0"/><path d="M9 10h.01M15 10h.01"/>',
    plug: '<path d="M12 22v-5"/><path d="M9 7V2M15 7V2"/><path d="M6 7h12v3a6 6 0 0 1-12 0Z"/>',
    qr: '<rect x="3" y="3" width="6" height="6" rx="1"/><rect x="15" y="3" width="6" height="6" rx="1"/><rect x="3" y="15" width="6" height="6" rx="1"/><path d="M15 15h2v2h-2zM20 15h1M15 20h1M19 19h2v2"/>',
    check: '<path d="m4.5 12.5 5 5 10-11"/>',
    alert: '<path d="M12 9v4"/><path d="M12 17h.01"/><path d="M10.3 3.9 2.7 17.1A2 2 0 0 0 4.4 20h15.2a2 2 0 0 0 1.7-2.9L13.7 3.9a2 2 0 0 0-3.4 0Z"/>',
    info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5"/><path d="M12 8h.01"/>',
    spark: '<path d="m12 3 1.4 4.6L18 9l-4.6 1.4L12 15l-1.4-4.6L6 9l4.6-1.4Z"/><path d="m19 15 .7 2.3L22 18l-2.3.7L19 21l-.7-2.3L16 18l2.3-.7Z"/>',
    refresh: '<path d="M20 11a8 8 0 0 0-14.9-3M4 4v5h5"/><path d="M4 13a8 8 0 0 0 14.9 3M20 20v-5h-5"/>',
    folder: '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v9a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1Z"/>',
    clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    pause: '<path d="M9 5v14M15 5v14"/>',
    play: '<path d="m8 5 11 7-11 7Z"/>',
    x: '<path d="m6 6 12 12M18 6 6 18"/>',
    target: '<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3"/>',
    layers: '<path d="m12 2 9 5-9 5-9-5Z"/><path d="m3 12 9 5 9-5"/><path d="m3 17 9 5 9-5"/>',
    server: '<rect x="3" y="4" width="18" height="6" rx="2"/><rect x="3" y="14" width="18" height="6" rx="2"/><path d="M7 7h.01M7 17h.01"/>',
    map: '<path d="m3 6 6-3 6 3 6-3v15l-6 3-6-3-6 3Z"/><path d="M9 3v15M15 6v15"/>',
    device: '<rect x="6" y="2.5" width="12" height="19" rx="2.5"/><path d="M10.5 18.5h3"/>',
    bolt: '<path d="M13 2 4.5 13.5H12L11 22l8.5-11.5H12Z"/>',
    send: '<path d="M22 2 11 13"/><path d="M22 2 15 22l-4-9-9-4Z"/>',
    group: '<circle cx="12" cy="8" r="3.2"/><path d="M6.5 20a5.5 5.5 0 0 1 11 0"/><circle cx="4.8" cy="10" r="2.2"/><circle cx="19.2" cy="10" r="2.2"/><path d="M1.5 18.5a3.6 3.6 0 0 1 4-3.3M22.5 18.5a3.6 3.6 0 0 0-4-3.3"/>',
    mail: '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="m3.5 7 8.5 6 8.5-6"/>',
    globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18"/><path d="M12 3a14 14 0 0 1 0 18a14 14 0 0 1 0-18Z"/>',
    doc: '<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8Z"/><path d="M14 3v5h5"/><path d="M9 13h6M9 17h4"/>',
    // 1.0.12: one icon per tool instead of one per category.
    calendar: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M3 10h18M8 3v4M16 3v4"/>',
    link: '<path d="M10 13.5a4.5 4.5 0 0 0 6.4.4l3-3a4.5 4.5 0 0 0-6.4-6.4l-1.2 1.2"/><path d="M14 10.5a4.5 4.5 0 0 0-6.4-.4l-3 3a4.5 4.5 0 0 0 6.4 6.4l1.2-1.2"/>',
    "link-check": '<path d="M9.5 12.5a4 4 0 0 0 5.7.4l2.7-2.7a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M12.5 9.5a4 4 0 0 0-5.7-.4l-2.7 2.7a4 4 0 0 0 5.7 5.7l.7-.7"/><path d="m14 18.5 2.2 2.2 4.8-4.8"/>',
    shield: '<path d="M12 3 4.5 6v5.5c0 4.6 3.2 8.3 7.5 9.5 4.3-1.2 7.5-4.9 7.5-9.5V6Z"/><path d="m9 12 2 2 4-4"/>',
    bot: '<rect x="4" y="8" width="16" height="12" rx="3"/><path d="M12 4.5V8"/><circle cx="12" cy="3.5" r="1"/><path d="M9 13h.01M15 13h.01"/><path d="M9.5 16.5h5"/>',
    flame: '<path d="M12 21a6.5 6.5 0 0 0 6.5-6.5c0-4.5-4-6.5-4.5-11-2.5 2-5 4.5-5 8-1-.5-1.8-1.6-2-3-1.6 1.7-1.5 3.9-1.5 6A6.5 6.5 0 0 0 12 21Z"/>',
    "user-plus": '<circle cx="9" cy="8" r="4"/><path d="M2 21a7 7 0 0 1 14 0"/><path d="M19 8v6M16 11h6"/>',
    "group-plus": '<circle cx="9" cy="8" r="3.2"/><path d="M3.5 20a5.5 5.5 0 0 1 11 0"/><path d="M15.5 4.8a3.2 3.2 0 0 1 0 6.2"/><path d="M19 15v6M16 18h6"/>',
    poll: '<path d="M4 20h16"/><rect x="5" y="11" width="3" height="6" rx="1"/><rect x="10.5" y="5" width="3" height="12" rx="1"/><rect x="16" y="8" width="3" height="9" rx="1"/>',
    join: '<path d="M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4"/><path d="M3 12h11"/><path d="m10 8 4 4-4 4"/>',
    share: '<circle cx="18" cy="5" r="2.5"/><circle cx="6" cy="12" r="2.5"/><circle cx="18" cy="19" r="2.5"/><path d="m8.2 10.8 7.6-4.4M8.2 13.2l7.6 4.4"/>',
    bookmark: '<path d="M6 4a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v17l-6-4-6 4Z"/>',
    "phone-check": '<rect x="4.5" y="2.5" width="11" height="19" rx="2.5"/><path d="M8.5 18.5h3"/><path d="m15.5 12.5 2.2 2.2 4.3-4.3"/>',
    template: '<rect x="3" y="3" width="18" height="18" rx="2"/><path d="M3 9h18M9 21V9"/>',
    // 1.0.16: help (Guide) and reply buttons (composer).
    help: '<circle cx="12" cy="12" r="9"/><path d="M9.6 9.2a2.5 2.5 0 0 1 4.8.9c0 1.7-2.4 2.2-2.4 3.7"/><path d="M12 17h.01"/>',
    buttons: '<rect x="3" y="4" width="18" height="6" rx="2"/><rect x="3" y="14" width="11" height="6" rx="2"/><path d="M19 14v6M16 17h6"/>'
  };

  // 1.0.26: one icon set. The vendored Lucide subset (vendor/lucide, ISC) replaces the hand-drawn paths above by name;
  // a name Lucide doesn't cover keeps its own path.
  if (window.YAJES_LUCIDE) Object.keys(window.YAJES_LUCIDE).forEach((name) => { ICONS[name] = window.YAJES_LUCIDE[name]; });

  const ACTIVITY_TEXT = {
    importContacts: { en: "Contacts imported", ar: "تم استيراد جهات الاتصال" },
    importGroups: { en: "Groups imported", ar: "تم استيراد المجموعات" },
    groupMembersSaved: { en: "Group members saved", ar: "تم حفظ أعضاء المجموعة" },
    exportContacts: { en: "Contacts exported", ar: "تم تصدير جهات الاتصال" },
    clearContacts: { en: "Contact list cleared", ar: "تم مسح قائمة جهات الاتصال" },
    clearGroups: { en: "Group list cleared", ar: "تم مسح قائمة المجموعات" },
    messageCleared: { en: "Message cleared", ar: "تم مسح الرسالة" },
    templateSaved: { en: "Template saved", ar: "تم حفظ القالب" },
    templateApplied: { en: "Template applied", ar: "تم تطبيق القالب" },
    pacingSaved: { en: "Sending pace saved", ar: "تم حفظ سرعة الإرسال" },
    toolOpened: { en: "Tool opened", ar: "تم فتح أداة" },
    languageChanged: { en: "Language changed", ar: "تم تغيير اللغة" },
    campaignLaunched: { en: "Campaign started", ar: "تم بدء الحملة" },
    campaignScheduled: { en: "Campaign scheduled", ar: "تمت جدولة الحملة" },
    browserOpened: { en: "WhatsApp browser opened", ar: "تم فتح متصفح واتساب" },
    accountsOpened: { en: "Accounts opened", ar: "تم فتح الحسابات" },
    settingsOpened: { en: "Advanced settings opened", ar: "تم فتح الإعدادات المتقدمة" },
    folderOpened: { en: "Data folder opened", ar: "تم فتح مجلد البيانات" },
    googleConnected: { en: "Google connected", ar: "تم ربط Google" },
    googleContactsSaved: { en: "Contacts saved to Google", ar: "تم حفظ جهات الاتصال في Google" },
    googleContactsImported: { en: "Contacts imported from Google", ar: "تم استيراد جهات الاتصال من Google" },
    googleSheetExported: { en: "Exported to Google Sheets", ar: "تم التصدير إلى جداول Google" },
    googleFollowUp: { en: "Follow-up added to Google Calendar", ar: "تمت إضافة متابعة إلى تقويم Google" }
  };

  const bridge = {
    sequence: 0,
    pending: new Map(),
    available: !!(window.chrome && window.chrome.webview),
    init() {
      if (!this.available) return false;
      // 1.0.24 audit: a bridge call nobody handled used to fail silently (the button looked dead). Show its error once.
      window.addEventListener("unhandledrejection", (event) => {
        const reason = event && event.reason;
        console.error("[yajes] unhandled", reason);
        if (reason && reason.message) errorToast(reason);
      });
      window.chrome.webview.addEventListener("message", (event) => this.receive(event.data));
      return true;
    },
    send(type, payload, timeoutMs) {
      if (!this.available) return Promise.reject(new Error(t("toast.bridge")));
      // 1.0.26: every failure below reaches the pages already in plain words (see plainError).
      const id = "req-" + (++this.sequence);
      return new Promise((resolve, reject) => {
        const timer = setTimeout(() => {
          this.pending.delete(id);
          const late = new Error(t("err.offline"));
          late.code = "timeout";
          reject(late);
        }, timeoutMs || 45000);
        this.pending.set(id, { resolve, reject, timer });
        window.chrome.webview.postMessage({ id, type, payload: payload || {} });
      });
    },
    receive(message) {
      if (!message || typeof message !== "object") return;
      if (message.type === "state") {
        applyState(message.state || {});
        return;
      }
      if (message.type === "toast") {
        toast(message.message, message.kind || "info");
        return;
      }
      if (message.type === "notice") {
        // Sent by background work in the language already chosen by the app (campaign windows, Chrome support).
        showModal(String(message.title || ""), String(message.body || ""), [{ label: t("common.close"), kind: "primary" }]);
        return;
      }
      if (message.type === "leads-import") {
        try { window.dispatchEvent(new CustomEvent("yajes:leads-import", { detail: message })); } catch (error) { }
        return;
      }
      if (message.type === "maps") {
        bufferPageEvent("maps", message);
        return;
      }
      if (message.type === "campaign-run") {
        bufferPageEvent("campaignRun", message);
        // 1.0.20: the Send page shows the progress of a run in place.
        try { window.dispatchEvent(new CustomEvent("yajes:campaign-run", { detail: message })); } catch (error) { }
        return;
      }
      if (message.type === "google") {
        handleGoogleEvent(message);
        return;
      }
      if (message.type === "store") {
        // 1.0.36: progress of an assisted / Cloud API send (send-methods.js).
        try { window.dispatchEvent(new CustomEvent("yajes:store", { detail: message })); } catch (error) { }
        return;
      }
      if (message.type === "accounts") {
        // 1.0.23: every WhatsApp account with its live status (p0.js keeps the list; pages re-render on it).
        try { window.dispatchEvent(new CustomEvent("yajes:accounts", { detail: message })); } catch (error) { }
        renderChrome();
        return;
      }
      if (message.type === "navigate" && typeof message.route === "string") {
        navigate(message.route);
        return;
      }
      if (message.type === "campaign-launch") {
        openLaunchPanel(message.audience === "groups" ? "groups" : "contacts");
        return;
      }
      if (message.type === "bridgeResponse") {
        const item = this.pending.get(message.id);
        if (!item) return;
        clearTimeout(item.timer);
        this.pending.delete(message.id);
        if (message.ok) item.resolve(message.data || {});
        else {
          const error = new Error(plainError(message.error));
          // 1.0.24 (P1): a Google failure carries what fixes it; the page shows that instead of a dead-end message.
          if (message.code) { error.code = message.code; error.scope = message.scope || ""; }
          if (error.code && error.code.indexOf("google.") === 0) showGoogleFix(error);
          item.reject(error);
        }
      }
    }
  };

  function t(key, vars) {
    const lang = state.language === "ar" ? "ar" : "en";
    let value = (I18N[lang] && I18N[lang][key]) || (I18N.en && I18N.en[key]) || key;
    if (vars) {
      Object.keys(vars).forEach((name) => {
        value = value.replace(new RegExp("\\{" + name + "\\}", "g"), vars[name]);
      });
    }
    return value;
  }

  function icon(name, className) {
    return `<svg class="icon icon-${name} ${className || ""}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name] || ICONS.info}</svg>`;
  }

  // 1.0.16: a short explanation shown as an info icon with a tooltip (and read by screen readers) instead of a
  // line of text under a title. The words are the same translated text the line used to show.
  function tip(text) {
    const value = String(text == null ? "" : text).trim();
    if (!value) return "";
    return `<span class="info-tip" tabindex="0" role="img" aria-label="${esc(value)}" data-tip="${esc(value)}">${icon("info")}</span>`;
  }

  function esc(value) {
    return String(value == null ? "" : value)
      .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
  }

  function loadJson(key, fallback) {
    try {
      const raw = localStorage.getItem(key);
      return raw ? JSON.parse(raw) : fallback;
    } catch (_) {
      return fallback;
    }
  }

  function saveJson(key, value) {
    try { localStorage.setItem(key, JSON.stringify(value)); } catch (_) { }
  }

  function locale() {
    return state.language === "ar" ? "ar-SA-u-ca-gregory-nu-latn" : "en-US";
  }

  // The page, not Windows, decides the locale: any formatting call without a locale uses the app language, and any
  // Arabic locale is pinned to Latin digits and the Gregorian calendar (ar-SA would otherwise give ١٢ and Hijri dates).
  (function pinLocale() {
    const fix = (locales) => {
      if (locales === undefined || locales === null || locales === "") return locale();
      if (typeof locales === "string" && /^ar(\b|-|_)/i.test(locales) && locales.indexOf("-u-") < 0) return locales + "-u-ca-gregory-nu-latn";
      return locales;
    };
    ["NumberFormat", "DateTimeFormat"].forEach((name) => {
      const Original = Intl[name];
      const Pinned = function (locales, options) { return new Original(fix(locales), options); };
      Pinned.prototype = Original.prototype;
      Pinned.supportedLocalesOf = Original.supportedLocalesOf.bind(Original);
      Intl[name] = Pinned;
    });
    ["toLocaleString", "toLocaleDateString", "toLocaleTimeString"].forEach((name) => {
      const original = Date.prototype[name];
      Date.prototype[name] = function (locales, options) { return original.call(this, fix(locales), options); };
    });
    const numberLocale = Number.prototype.toLocaleString;
    Number.prototype.toLocaleString = function (locales, options) { return numberLocale.call(this, fix(locales), options); };
  })();

  function formatPhone(value) {
    let text = String(value === null || value === undefined ? "" : value).trim();
    if (!text) return "";
    // 1.0.27: a linked id ("1363...@lid", "lid:1363...") is not a phone number; never show its digits as "+number".
    if (/@lid$/i.test(text) || /^lid:/i.test(text)) return "";
    text = text.replace(/@(?:c\.us|g\.us|s\.whatsapp\.net|broadcast)$/i, "");
    const plus = text.startsWith("+");
    let digits = text.replace(/[^0-9]/g, "");
    if (digits.startsWith("00")) digits = digits.slice(2);
    if (digits.startsWith("966")) return "+" + digits;
    if (digits.startsWith("0") && digits.length >= 9) return "+966" + digits.slice(1);
    return (plus ? "+" : "") + digits;
  }

  // 36,756 -> 36.8K (badges and tight spots only; tables keep the full number).
  function compactNum(value) {
    const number = Number(value) || 0;
    if (number < 10000) return num(number);
    try { return latinDigits(new Intl.NumberFormat("en-US", { notation: "compact", maximumFractionDigits: 1 }).format(number)); } catch (error) { return num(number); }
  }

  function num(value) {
    return new Intl.NumberFormat(locale()).format(Number(value) || 0);
  }

  function formatTime(timestamp) {
    return formatDate(timestamp, "time");
  }

  function formatDay(timestamp) {
    return formatDate(timestamp, "day");
  }

  function greetingKey() {
    const hour = new Date().getHours();
    if (hour < 12) return "home.greeting.morning";
    if (hour < 18) return "home.greeting.afternoon";
    return "home.greeting.evening";
  }

  // UI 2.0: one answer to "is WhatsApp connected?" for the top bar, Home, Send, Accounts and Settings. The live
  // account list (p0.js, the app's "accounts" event) is the source when it has a status for the main account, so the
  // top bar can never say Online while the account row says Connecting; before that list arrives, the app's state.
  const REGISTRY_KEYS = { connected: "connected", connecting: "connecting", "logged-out": "disconnected", error: "disconnected" };
  function registryKey() {
    const reg = window.YAJES && window.YAJES.accounts;
    if (!reg || !reg.loaded || !reg.loaded()) return "";
    const list = reg.list();
    if (!list.length) return "";
    const main = list.find((item) => item.isDefault) || list[0];
    return REGISTRY_KEYS[main && main.status] || "";
  }
  function connectionKey() {
    const live = registryKey();
    if (live) return live;
    return ["connected", "qr", "connecting", "disconnected"].indexOf(state.connection) >= 0
      ? state.connection : (state.connected ? "connected" : "disconnected");
  }

  function connectionCopy() {
    const key = connectionKey();
    return {
      title: t("connection." + (key === "connected" ? "connected" : key === "qr" ? "qr" : key === "connecting" ? "connecting" : "disconnected")),
      sub: t("connection." + (key === "connected" ? "connectedSub" : key === "qr" ? "qrSub" : key === "connecting" ? "connectingSub" : "disconnectedSub"))
    };
  }

  // The one live answer to "is WhatsApp connected?" for every page (ui.whatsapp()).
  function whatsappInfo() {
    const key = connectionKey();
    return { key, connected: key === "connected", busy: key === "connecting" || key === "qr", title: connectionCopy().title, sub: connectionCopy().sub, value: connectionValue() };
  }

  // A page's own idea of the connection only counts while the app's check is still unsure (connecting); once the app
  // knows WhatsApp is connected, or that it is not, every page says the same thing.
  function whatsappConnected(pageValue) {
    const key = connectionKey();
    if (key === "connected") return true;
    if (key === "disconnected" || key === "qr") return false;
    return !!pageValue;
  }

  // One "WhatsApp is not connected" line with the button that fixes it; empty when connected.
  function whatsappNotice(textKey) {
    const info = whatsappInfo();
    if (info.connected) return "";
    const busy = info.busy;
    return `<div class="notice warning wa-offline" role="status">${icon(busy ? "qr" : "wifi")}<span>${esc(textKey ? t(textKey) : info.title + " · " + info.sub)}</span><button type="button" class="button secondary small" data-action="connect">${icon("qr")}${esc(t(busy ? "sending2.openWhatsapp" : "home.quick.connect"))}</button></div>`;
  }

  function connectionValue() {
    const key = connectionKey();
    if (key === "connected") return t("home.stats.connectionOnline");
    if (key === "qr") return t("home.stats.connectionQr");
    if (key === "connecting") return t("home.stats.connectionConnecting");
    return t("home.stats.connectionOffline");
  }

  // 1.0.33: after a QR code is scanned on WhatsApp accounts, go straight on. A link counts when the main connection
  // or one saved account turns "connected" after a state that was not connected, while the Accounts page is open.
  // During the first run Home shows the next step; afterwards the page stays and a toast confirms the link.
  let linkSeen = null;
  function linkSnapshot() {
    const reg = window.YAJES && window.YAJES.accounts;
    const list = reg && reg.loaded && reg.loaded() ? reg.list() : [];
    const accounts = {};
    list.forEach((account) => { if (account && account.id) accounts[account.id] = account.status === "connected"; });
    return { main: connectionKey() === "connected", accounts };
  }
  function checkLinked() {
    const now = linkSnapshot();
    const before = linkSeen;
    linkSeen = now;
    if (!before || !stateReceived || route !== "accounts") return;
    const linked = (now.main && !before.main) || Object.keys(now.accounts).some((id) => now.accounts[id] && before.accounts[id] === false);
    if (!linked) return;
    toast(t("ui2.ob.linked"), "success");
    if (!onboardingDone()) setTimeout(() => { if (route === "accounts") navigate("home"); }, 0);
  }
  window.addEventListener("yajes:accounts-changed", () => checkLinked());

  function applyState(next) {
    stateReceived = true;
    maybeAutoCheckUpdates();
    if (typeof next.language === "string") {
      state.language = next.language.toLowerCase().startsWith("ar") ? "ar" : "en";
      // Remembered so the next launch's loading screen is already in the right language.
      if (prefs.language !== state.language) { prefs.language = state.language; saveJson(PREFS_KEY, prefs); }
    }
    if (next.versions && typeof next.versions === "object") {
      state.versions = Object.assign({}, state.versions, next.versions);
    }
    state.version = next.version || state.versions.app || "1.0.0";
    state.webviewVersion = next.webview || state.versions.webview || "";
    state.dataFolder = next.dataFolder || "";
    state.license = next.license || "";
    state.trial = next.trial && typeof next.trial === "object" ? next.trial : null;
    const previousConnection = state.connection;
    state.connection = typeof next.connection === "string" ? next.connection : (next.connected ? "connected" : "disconnected");
    state.connected = state.connection === "connected";
    // Pages that show WhatsApp's state listen for this instead of keeping their own copy.
    if (previousConnection !== state.connection) {
      try { window.dispatchEvent(new CustomEvent("yajes:connection", { detail: whatsappInfo() })); } catch (error) { /* old engines */ }
    }
    checkLinked();
    state.counts = {
      contacts: Number(next.counts && next.counts.contacts) || (Array.isArray(next.contacts) ? next.contacts.length : 0),
      groups: Number(next.counts && next.counts.groups) || (Array.isArray(next.groups) ? next.groups.length : 0)
    };
    // 1.0.28: a push whose contacts, groups and recent chats did not change since the last one says listsSame
    // instead of sending them again (YajesForm.WebBridge.cs WebStateListsUnchanged); the page keeps what it has.
    if (!next.listsSame) {
      state.contacts = Array.isArray(next.contacts) ? next.contacts : [];
      state.groups = Array.isArray(next.groups) ? next.groups : [];
      state.recentChats = Array.isArray(next.recentChats) ? next.recentChats : [];
    }
    state.messages = {
      contacts: normalizeMessages(next.messages && next.messages.contacts),
      groups: normalizeMessages(next.messages && next.messages.groups)
    };
    if (!composerButtonsRestored) {
      composerButtonsRestored = true;
      restoreComposerButtons(next.savedButtons, next.savedButtonMeta);
    }
    state.campaign = normalizeCampaign(next.campaign);
    state.running = !!next.running;
    state.interrupted = Array.isArray(next.interrupted) ? next.interrupted : [];
    if (next.advanced && typeof next.advanced === "object") {
      state.advanced = Object.assign({}, state.advanced, next.advanced);
    }
    state.tools = Array.isArray(next.tools) ? next.tools : state.tools;
    if (next.links && typeof next.links === "object") state.links = next.links;
    scheduleStateView();
  }

  // 1.0.28: the app can send several state updates in a row (contacts sync, campaign start/stop, imports). The data
  // above is taken at once; the screen is redrawn once per frame for the newest state, and not at all when a full
  // render() already ran after it (boot, navigation), instead of once per update.
  let stateViewQueued = false;
  let renderCount = 0;
  function scheduleStateView() {
    if (stateViewQueued) return;
    stateViewQueued = true;
    const queuedAt = renderCount;
    let done = false;
    const run = () => {
      if (done) return;
      done = true;
      stateViewQueued = false;
      applyPreferences();
      if (renderCount !== queuedAt) return;
      applyStateView();
    };
    // A frame when the window is visible; the timer when it is not (minimised windows get no frames).
    requestAnimationFrame(run);
    setTimeout(run, 100);
  }

  function applyStateView() {
    applyStaticText();
    renderChrome();
    const statePage = window.YAJES.toolPages && window.YAJES.toolPages[route];
    if (statePage && typeof statePage.onState === "function") {
      statePage.onState();
      return;
    }
    const typing = document.activeElement && content.contains(document.activeElement) && isEditable(document.activeElement);
    if (!stateReceived || !typing || (!isComposeRoute() && route !== "settings")) {
      render();
    } else if (isComposeRoute()) {
      updateComposerPreview();
    }
  }

  function normalizeMessages(value) {
    const result = blank();
    if (Array.isArray(value)) {
      for (let i = 0; i < result.length; i++) result[i] = String(value[i] || "");
    }
    return result;
  }

  function restoreComposerButtons(saved, meta) {
    if (meta && typeof meta === "object") {
      Object.keys(meta).forEach((key) => {
        const item = meta[key] || {};
        composerButtonMeta[key] = { title: String(item.title || ""), footer: String(item.footer || "") };
      });
    }
    if (!saved || typeof saved !== "object") return;
    Object.keys(saved).forEach((key) => {
      const buttons = saved[key];
      if (Array.isArray(buttons) && buttons.length) composerButtons[key] = buttons;
    });
  }

  // Mirrors SendingPace.FromPreset in CampaignLogic.cs. Seconds, except pauseEvery (messages).
  const PACE_PRESETS = {
    safe: { waitFrom: 25, waitTo: 45, pauseEvery: 10, pauseFrom: 300, pauseTo: 600 },
    normal: { waitFrom: 12, waitTo: 25, pauseEvery: 20, pauseFrom: 120, pauseTo: 300 },
    fast: { waitFrom: 6, waitTo: 12, pauseEvery: 40, pauseFrom: 60, pauseTo: 120 }
  };

  // One pace vocabulary in the whole app: the campaign preset "safe" is shown as Careful, like the tool pages.
  function paceName(preset) {
    return t("pace." + (preset === "safe" ? "careful" : preset));
  }

  function normalizePace(value) {
    const preset = value && ["safe", "normal", "fast", "custom"].indexOf(value.preset) >= 0 ? value.preset : "normal";
    if (preset !== "custom") return Object.assign({ preset }, PACE_PRESETS[preset]);
    const read = (key) => Math.max(0, Math.round(Number(value[key]) || 0));
    return { preset, waitFrom: read("waitFrom"), waitTo: read("waitTo"), pauseEvery: Math.max(1, read("pauseEvery")), pauseFrom: read("pauseFrom"), pauseTo: read("pauseTo") };
  }

  function normalizeCampaign(value) {
    const attachments = {};
    const source = value && value.attachments && typeof value.attachments === "object" ? value.attachments : {};
    Object.keys(source).forEach((key) => { if (Array.isArray(source[key])) attachments[key] = source[key]; });
    return { attachments, pace: normalizePace(value && value.pace) };
  }

  function applyPreferences() {
    // Compact tables and Reduce motion were removed from Settings (1.0.12); an old saved choice no longer applies.
    document.documentElement.classList.remove("reduce-motion");
    document.body.classList.remove("compact");
    document.body.classList.toggle("dark", prefs.theme === "dark");
    document.documentElement.setAttribute("data-accent", accentId(prefs.accent));
    const app = document.getElementById("app");
    if (app) app.classList.toggle("sidebar-collapsed", !!prefs.sidebarCollapsed);
    const collapse = document.querySelector(".sidebar-collapse");
    if (collapse) collapse.setAttribute("aria-expanded", prefs.sidebarCollapsed ? "false" : "true");
    document.querySelectorAll(".nav-item").forEach((item) => {
      const label = item.querySelector("span[data-i18n]");
      if (label) item.title = label.textContent;
    });
  }

  // 1.0.28: runs on every render; a text or attribute is written only when it changes, so an unchanged side bar
  // and top bar are not re-laid out (and the page observers are not woken) on each page change.
  function setAttr(el, name, value) {
    if (el.getAttribute(name) !== value) el.setAttribute(name, value);
  }
  function setText(el, value) {
    const text = String(value);
    if (el.textContent !== text) el.textContent = text;
  }
  // Markup this code wrote last time is remembered, so the same markup is not parsed and swapped in again.
  function setHtml(el, html) {
    if (el.__yajesHtml === html && el.childNodes.length) return;
    el.__yajesHtml = html;
    el.innerHTML = html;
  }
  function applyStaticText() {
    const root = document.documentElement;
    if (root.lang !== state.language) root.lang = state.language;
    setAttr(root, "dir", state.language === "ar" ? "rtl" : "ltr");
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      if (key) { const text = t(key); if (el.textContent !== text) el.textContent = text; }
    });
    document.querySelectorAll("[data-i18n-aria]").forEach((el) => {
      const key = el.getAttribute("data-i18n-aria");
      if (key) setAttr(el, "aria-label", t(key));
    });
    document.querySelectorAll("[data-i18n-title]").forEach((el) => {
      const key = el.getAttribute("data-i18n-title");
      if (key) { setAttr(el, "title", t(key)); if (!el.hasAttribute("data-i18n-aria")) setAttr(el, "aria-label", t(key)); }
    });
    document.querySelectorAll("[data-icon]").forEach((el) => {
      el.innerHTML = icon(el.getAttribute("data-icon"));
      el.removeAttribute("data-icon");
    });
    document.querySelectorAll(".lang-button").forEach((button) => {
      button.classList.toggle("active", button.getAttribute("data-lang") === state.language);
    });
  }

  // 1.0.30: every device gets a free 3-day trial with every feature; the top bar says how long is left (or that it
  // ended) and opens the activation screen. Hidden once a key is active.
  function trialLeftText(trial) {
    const d = Math.max(0, trial.daysLeft | 0), h = Math.max(0, trial.hoursLeft | 0);
    const ar = state.language === "ar";
    if (d <= 1 && h > 0 && h < 24) {
      if (ar) return h === 1 ? "ساعة واحدة" : h === 2 ? "ساعتان" : h <= 10 ? h + " ساعات" : h + " ساعة";
      return h === 1 ? "1 hour" : h + " hours";
    }
    if (ar) return d === 1 ? "يوم واحد" : d === 2 ? "يومان" : d + " أيام";
    return d === 1 ? "1 day" : d + " days";
  }
  function renderTrialChip() {
    const chip = document.getElementById("trial-chip");
    if (!chip) return;
    const trial = state.trial;
    if (!trial || trial.activated) { chip.hidden = true; return; }
    const text = trial.active ? t("trial.chip", { left: trialLeftText(trial) }) : t("trial.chipEnded");
    const tip = (trial.active ? t("trial.tip", { days: trial.days || 3 }) : t("trial.tipEnded")) + " · " + t("trial.enterKey");
    setHtml(chip, icon("clock") + "<span>" + esc(text) + "</span>");
    setAttr(chip, "data-tip", tip);
    setAttr(chip, "aria-label", text + " · " + t("trial.enterKey"));
    setAttr(chip, "data-trial", trial.active ? "active" : "ended");
    chip.hidden = false;
  }

  function renderChrome() {
    const conn = connectionCopy();
    const key = connectionKey();
    const title = document.getElementById("connection-title");
    const subtitle = document.getElementById("connection-subtitle");
    const dot = document.getElementById("connection-dot");
    const card = document.getElementById("connection-card");
    if (title) setText(title, key === "connected" ? t("ui2.status.online") : key === "qr" ? t("ui2.status.qr") : key === "connecting" ? t("ui2.status.connecting") : t("ui2.status.offline"));
    if (subtitle) setText(subtitle, conn.sub);
    const themeButton = document.getElementById("theme-toggle");
    if (themeButton) {
      const dark = prefs.theme === "dark";
      setHtml(themeButton, icon(dark ? "sun" : "moon"));
      setAttr(themeButton, "aria-label", t(dark ? "ui2.theme.light" : "ui2.theme.dark"));
      setAttr(themeButton, "data-tip", t(dark ? "ui2.theme.light" : "ui2.theme.dark"));
    }
    const badge = document.getElementById("update-badge");
    if (badge) {
      const waiting = !!(updateInfo && updateInfo.available && !updateInfo.store);
      if (waiting) {
        setHtml(badge, icon("download") + "<span>" + esc(t("ui2.update.badge")) + "</span>");
        setAttr(badge, "data-tip", t("settings.updateAvailable").replace("{version}", updateInfo.latest || ""));
      }
      badge.hidden = !waiting;
    }
    if (dot && dot.className !== "connection-dot") dot.className = "connection-dot";
    if (card) {
      if (card.className !== "connection-card " + key) card.className = "connection-card " + key;
      setAttr(card, "aria-label", conn.title + " · " + conn.sub);
      setAttr(card, "data-tip", conn.title);
    }
    const contactCount = document.getElementById("nav-contact-count");
    if (contactCount) {
      // 1.0.21: the side bar is 192px; from 1,000 the badge reads 2K so the screen name stays on one line.
      const contacts = Number(state.counts.contacts) || 0;
      setText(contactCount, contacts >= 1000 ? (() => { try { return latinDigits(new Intl.NumberFormat("en-US", { notation: "compact", maximumFractionDigits: 1 }).format(contacts)); } catch (error) { return compactNum(contacts); } })() : compactNum(contacts));
      setAttr(contactCount, "title", num(contacts));
      contactCount.hidden = !state.counts.contacts;
    }
    const toolCount = document.getElementById("nav-tool-count");
    if (toolCount) {
      const shown = state.tools.filter((tool) => !MERGED_TOOLS[tool.id]).length;
      setText(toolCount, num(shown));
      toolCount.hidden = shown === 0;
    }
    const versionLabel = document.getElementById("version-label");
    if (versionLabel) setText(versionLabel, "v" + state.version);
    renderTrialChip();
    const favoritesGroup = document.getElementById("nav-favorites");
    const favoritesHost = document.getElementById("nav-favorites-items");
    if (favoritesGroup && favoritesHost) {
      // 1.0.25: starred tools in the side bar, in the user's order (drag, or Alt+Up / Alt+Down), saved on this PC's
      // Windows user profile (localStorage of the app's WebView2 profile).
      const items = favorites.map(toolById).filter(Boolean);
      setHtml(favoritesHost, items.map((tool) => `<div class="nav-fav" role="listitem" draggable="true" data-fav-id="${esc(tool.id)}"><button class="nav-item" data-action="open-tool" data-tool-id="${esc(tool.id)}" data-tip="${esc(toolTitle(tool) + " · " + t("ux25.fav.reorderTip"))}" aria-keyshortcuts="Alt+ArrowUp Alt+ArrowDown"><span class="icon">${icon(categoryIcon(tool.category, tool.id))}</span><span>${esc(toolTitle(tool))}</span></button><button type="button" class="nav-unstar" data-favorite="${esc(tool.id)}" aria-label="${esc(t("ux20.tools.unstar") + ": " + toolTitle(tool))}" data-tip="${esc(t("ux20.tools.unstar"))}">${icon("star")}</button></div>`).join(""));
      favoritesGroup.hidden = items.length === 0;
    }
    const recentGroup = document.getElementById("nav-recent");
    const recentHost = document.getElementById("nav-recent-items");
    if (recentGroup && recentHost) {
      const items = recentTools.filter((id) => favorites.indexOf(id) < 0).map(toolById).filter(Boolean).slice(0, 3);
      setHtml(recentHost, items.map((tool) => `<button class="nav-item nav-recent-item" data-action="open-tool" data-tool-id="${esc(tool.id)}" data-tip="${esc(toolTitle(tool))}"><span class="icon">${icon(categoryIcon(tool.category, tool.id))}</span><span>${esc(toolTitle(tool))}</span></button>`).join(""));
      recentGroup.hidden = items.length === 0;
    }
    const advancedItems = document.getElementById("nav-advanced-items");
    const advancedToggle = document.getElementById("nav-advanced-toggle");
    if (advancedItems && advancedToggle) {
      const screen = screenOf(route);
      // UI 2.0: open unless the user folded it (two items; the side bar has the room).
      const open = prefs.navAdvancedOpen !== false || !!screen.advanced;
      advancedItems.hidden = !open;
      setAttr(advancedToggle, "aria-expanded", String(open));
      advancedToggle.classList.toggle("open", open);
    }
    const profileAvatar = document.getElementById("sidebar-avatar");
    if (profileAvatar) setHtml(profileAvatar, avatarHtml());
    const profileName = document.getElementById("profile-name-label");
    if (profileName) setText(profileName, prefs.profileName || t("app.workspace"));
    const profileButton = document.getElementById("profile-trigger");
    if (profileButton) {
      setAttr(profileButton, "aria-label", t("profile.edit"));
      setAttr(profileButton, "data-tip", t("profile.edit"));
    }
    document.querySelectorAll(".lang-button").forEach((button) => {
      button.classList.toggle("active", button.getAttribute("data-lang") === state.language);
    });
    document.querySelectorAll(".nav-item").forEach((item) => {
      const itemScreen = item.getAttribute("data-screen");
      item.classList.toggle("active", itemScreen ? screenOf(route).id === itemScreen : item.getAttribute("data-route") === route);
      const label = item.querySelector("span:not(.icon):not(.nav-badge)");
      // ux20: Campaigns shows a live dot while a campaign is sending; its tooltip says so.
      const live = item.getAttribute("data-screen") === "send" && !!state.running;
      item.classList.toggle("is-live", live);
      const tipKey = item.getAttribute("data-tip-key");
      if (label && !item.closest(".nav-fav") && !item.classList.contains("nav-recent-item")) setAttr(item, "data-tip", (tipKey ? t(tipKey) : label.textContent.trim()) + (live ? " · " + t("home.next.running") : ""));
    });
  }

  function initials(name) {
    const parts = String(name || "").trim().split(/\s+/).filter(Boolean);
    if (!parts.length) return "";
    const first = Array.from(parts[0])[0] || "";
    // Arabic initials read as a word when joined, so Arabic names show one letter.
    const second = parts.length > 1 && !/[\u0600-\u06FF]/.test(first) ? (Array.from(parts[parts.length - 1])[0] || "") : "";
    return (first + second).toUpperCase();
  }

  // The user's photo, else their initials, else the app mark.
  function avatarHtml() {
    if (prefs.avatar) return `<img src="${esc(prefs.avatar)}" alt="" draggable="false">`;
    const letters = initials(prefs.profileName);
    // No photo and no name yet: the workspace's initial (never a person icon, which is the Accounts symbol).
    return `<span class="avatar-initials">${esc(letters || initials(t("app.name")))}</span>`;
  }

  function routeTitle(key) {
    return {
      home: t("nav.home"),
      composer: t("nav.composer"),
      contacts: t("nav.contacts"),
      campaigns: t("nav.campaigns"),
      leads: t("leads.title"),
      "ai-reply": t("nav.ai"),
      "contact-csv": t("contactCsv.title"),
      "group-members": t("groupMembers.title"),
      tools: t("nav.tools"),
      accounts: t("nav.accounts"),
      activity: t("nav.activity"),
      settings: t("nav.settings")
    }[key] || t("nav.home");
  }

  const CORE_ROUTES = ["home", "composer", "contacts", "campaigns", "leads", "ai-reply", "contact-csv", "group-members", "tools", "accounts", "activity", "settings"];
  // 1.0.21: six screens in the side bar. Every older route still opens: it belongs to one screen (and is shown as
  // that screen's sub-tab), and the few routes that were merged into another page open that page (ROUTE_ALIASES).
  const ROUTE_ALIASES = { overview: "home", send: "campaigns", studio: "campaigns", "quick-send": "campaigns", audience: "contacts", automation: "auto-reply", control: "settings", "accounts-settings": "settings", composer: "campaigns", compose: "campaigns", groups: "contacts", "recent-chats": "contacts" };
  // 1.0.25: five sections in the side bar (Home, Campaigns, Contacts, WhatsApp accounts, Settings) and two under
  // Advanced (Auto-reply, More tools). Tools that did the same job as a section open as that section's tab
  // (MERGED_TOOLS), so each feature has one home; every route still opens.
  const SCREENS = [
    { id: "overview", icon: "home", route: "home", routes: ["home"] },
    { id: "send", icon: "campaigns", route: "campaigns", routes: ["campaigns", "quick-send", "campaign-run", "campaign-results", "broadcast", "schedules", "templates"],
      // UI 2.0: "Quick message" and "New campaign" are one Send screen (campaigns); quick-send opens it too.
      tabs: [{ route: "campaigns", icon: "send", key: "ui2.tab.send", also: ["campaign-run", "campaign-results"] },
        { route: "broadcast", icon: "campaigns", key: "ux25.tab.allCampaigns" }, { route: "schedules", icon: "calendar", key: "ux25.tab.scheduled" }, { route: "templates", icon: "template", key: "ux25.tab.templates" }] },
    { id: "audience", icon: "contacts", route: "contacts", routes: ["contacts", "leads", "contact-csv", "group-members"] },
    { id: "whatsapp", icon: "device", route: "accounts", routes: ["accounts", "warm-up", "group-warm-up"],
      tabs: [{ route: "accounts", icon: "device", key: "ux25.tab.accounts" }, { route: "warm-up", icon: "flame", key: "ux25.tab.warm" }, { route: "group-warm-up", icon: "group", key: "ux25.tab.groupWarm" }] },
    { id: "settings", icon: "settings", route: "settings", routes: ["settings", "activity", "safety"] },
    { id: "automation", icon: "bot", route: "auto-reply", routes: ["auto-reply", "ai-reply"], advanced: true,
      tabs: [{ route: "auto-reply", icon: "bot", key: "x21.tab.rules" }, { route: "ai-reply", icon: "spark", key: "x21.tab.ai" }] },
    { id: "tools", icon: "tools", route: "tools", routes: ["tools"], advanced: true }
  ];
  // Tool id -> the section tab it now lives in. Hidden from the More tools grid (still found by its search and Ctrl K).
  const MERGED_TOOLS = {
    BroadcastStudio: "send", Scheduler: "send", MessageTemplates: "send",
    WhatsAppWarmer: "whatsapp", WhatsAppWarmerGroup: "whatsapp",
    WhatsAppAutoreplyBot: "automation", AIReply: "automation",
    SafetyCenter: "settings", GoogleMagDataExtractor: "audience"
  };
  function resolveRoute(name) {
    const key = String(name || "");
    if (key === "groups") contactsAudience = "groups";
    if (key === "recent-chats") contactsAudience = "recent";
    return ROUTE_ALIASES[key] || key;
  }
  function screenOf(name) {
    const key = ROUTE_ALIASES[name] || name;
    return SCREENS.find((screen) => screen.routes.indexOf(key) >= 0) || SCREENS.find((screen) => screen.id === "tools");
  }
  function isComposeRoute() { return route === "composer" || route === "campaigns"; }
  // Numbers, phone numbers, ratios (2/80), compact counts (63.1K) and shortcuts read left to right inside Arabic text.
  function ltr(value) { return `<span dir="ltr" class="ltr">${esc(value)}</span>`; }
  const LTR_TOKEN = /(?:\bv)?[+]?\d[\d\u00A0 ]*(?:[.,:/×\-][\u00A0 ]?\d+)*(?:\.\d+)?[KMk%]?/g;
  const LTR_SKIP = "input, textarea, select, option, script, style, svg, [dir=ltr], [dir=auto], bdi, .ltr, kbd, code, .mono";
  function ltrNumbers(root) {
    if (!root || document.documentElement.dir !== "rtl") return;
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
      acceptNode(node) {
        const text = node.nodeValue;
        if (!text || !/\d/.test(text)) return NodeFilter.FILTER_REJECT;
        const parent = node.parentElement;
        if (!parent || parent.closest(LTR_SKIP) || parent.isContentEditable) return NodeFilter.FILTER_REJECT;
        return NodeFilter.FILTER_ACCEPT;
      }
    });
    const nodes = [];
    while (walker.nextNode()) nodes.push(walker.currentNode);
    nodes.forEach((node) => {
      const text = node.nodeValue;
      LTR_TOKEN.lastIndex = 0;
      let match;
      let last = 0;
      const parts = [];
      while ((match = LTR_TOKEN.exec(text))) {
        const token = match[0].replace(/[\u00A0 ]+$/, "");
        // Plain short numbers are already shown the right way; only what bidi can reorder is wrapped.
        if (!/[+/:×%KMkv\- ,.\u00A0]/.test(token) || token.length < 2) continue;
        parts.push(text.slice(last, match.index), token);
        last = match.index + token.length;
      }
      if (!parts.length) return;
      parts.push(text.slice(last));
      const fragment = document.createDocumentFragment();
      parts.forEach((part, index) => {
        if (!part) return;
        if (index % 2) { const span = document.createElement("span"); span.dir = "ltr"; span.className = "ltr"; span.textContent = part; fragment.appendChild(span); }
        else fragment.appendChild(document.createTextNode(part));
      });
      node.parentNode.replaceChild(fragment, node);
    });
  }
  function screenTabsHtml() {
    const screen = screenOf(route);
    if (screen.id === "audience") {
      const active = route === "leads" ? "leads" : contactsAudience;
      return route === "contacts" || route === "leads" ? audienceTabs(active) : "";
    }
    if (screen.id === "settings") {
      const tabs = settingsTabList();
      const current = SETTINGS_TAB_ALIASES[settingsTab] || settingsTab;
      return `<div class="panel-tabs x21-seg" role="tablist">${tabs.map((tab) => {
        const on = route === "settings" && current === tab.id && route !== "safety";
        return `<button type="button" role="tab" aria-selected="${on}" class="panel-tab ${on ? "active" : ""}" data-settings-tab="${tab.id}">${tab.icon ? icon(tab.icon) : ""}<span>${esc(tab.label)}</span></button>`;
      }).join("")}${(() => { const on = route === "safety"; return `<button type="button" role="tab" aria-selected="${on}" class="panel-tab ${on ? "active" : ""}" data-route="safety">${icon("shield")}<span>${esc(t("ux25.tab.safety"))}</span></button>`; })()}</div>`;
    }
    if (!screen.tabs) return "";
    return `<div class="panel-tabs x21-seg" role="tablist">${screen.tabs.map((tab) => {
      const on = tab.route === route || (tab.also || []).indexOf(route) >= 0;
      return `<button type="button" role="tab" aria-selected="${on}" class="panel-tab ${on ? "active" : ""}" data-route="${tab.route}">${icon(tab.icon)}<span>${esc(t(tab.key))}</span></button>`;
    }).join("")}</div>`;
  }
  // Title, icon and sub-tabs of the current screen in the top bar.
  function paintScreenChrome() {
    const screen = screenOf(route);
    const external = (window.YAJES && window.YAJES.toolPages) || {};
    const onScreen = screen.id !== "tools" || route === "tools";
    const crumb = document.getElementById("page-crumb");
    if (crumb && route === "home") crumb.textContent = t(greetingKey()) + (prefs.profileName ? (state.language === "ar" ? "، " : ", ") + prefs.profileName : "");
    else if (crumb) crumb.textContent = onScreen ? t("x21.screen." + screen.id) : ((external[route] && external[route].titleKey) ? t(external[route].titleKey) : routeTitle(route));
    const mark = document.getElementById("screen-icon");
    if (mark) mark.innerHTML = icon(onScreen ? screen.icon : (TOOL_ICONS[Object.keys(TOOL_PAGE_ROUTES).find((id) => TOOL_PAGE_ROUTES[id] === route)] || screen.icon));
    const host = document.getElementById("screen-tabs");
    if (host) {
      const html = screenTabsHtml();
      host.innerHTML = html;
      host.hidden = !html;
      ltrNumbers(host);
    }
    document.body.setAttribute("data-screen", screen.id);
    document.body.setAttribute("data-page-route", route);
    updatePageBar();
  }
  const TOOL_ROUTE_IDS = ["active-members","add-members","ai-reply","auto-reply","broadcast","chat-export","check-links","create-groups","google-sync","group-finder","group-joiner","group-links","group-warm-up","number-checker","poll-results","safety","save-contacts","saved-numbers","schedules","social-finder","templates","warm-up","web-contacts","contact-csv","group-members"];

  // 1.0.19: tool pages (pages/*.js) load the first time their page opens, so the workspace starts with less script.
  // Loaded at start by index.html: paste-numbers (the shared paste dialog). Each file registers its route itself.
  // 1.0.28: leads (with leads-import.js) and campaign-run load on first use too; Maps and run progress that arrives
  // before they are in is kept (bufferPageEvent) and handed to them once they load, so no progress is lost.
  const LAZY_PAGES = {
    leads: "leads", "campaign-run": "campaign-run", "campaign-results": "campaign-run",
    "active-members": "active-members", "add-members": "add-members", "ai-reply": "ai-reply", "auto-reply": "auto-reply",
    broadcast: "broadcast", "chat-export": "chat-export", "check-links": "check-links", "create-groups": "create-groups",
    "google-sync": "google-sync", "group-finder": "group-finder", "group-joiner": "group-joiner", "group-links": "group-links",
    "group-warm-up": "group-warm-up", "number-checker": "number-checker", "poll-results": "poll-results", "quick-send": "quick-send",
    safety: "safety", "save-contacts": "save-contacts", "saved-numbers": "saved-numbers", schedules: "schedules",
    "social-finder": "social-finder", templates: "templates", "warm-up": "warm-up", "web-contacts": "web-contacts"
  };
  const lazyLoads = {};
  // The page was opened as index.html?v=STAMP (UI/WebUiAssets.cs); scripts added later carry the same stamp, so the
  // browser cache can never hand back a page script from an older build.
  const ASSET_STAMP = (function () { try { return new URLSearchParams(location.search).get("v") || ""; } catch (error) { return ""; } })();

  function lazyPending(name) {
    return !!LAZY_PAGES[name] && !((window.YAJES && window.YAJES.toolPages) || {})[name];
  }

  // Shared scripts a page needs loaded before its own file (path from WebUI\).
  const LAZY_DEPS = { leads: ["leads-import.js"] };
  const lazyScripts = {};
  function loadScriptOnce(path) {
    if (!lazyScripts[path]) {
      lazyScripts[path] = new Promise((resolve) => {
        const script = document.createElement("script");
        script.src = path + (ASSET_STAMP ? "?v=" + encodeURIComponent(ASSET_STAMP) : "");
        script.async = false;
        script.onload = () => resolve(true);
        script.onerror = () => {
          delete lazyScripts[path];
          script.remove();
          resolve(false);
        };
        document.body.appendChild(script);
      });
    }
    return lazyScripts[path];
  }

  /** Loads a tool page's script once; resolves true when its route is registered. */
  function loadPage(name) {
    const file = LAZY_PAGES[name];
    if (!file || !lazyPending(name)) return Promise.resolve(true);
    if (!lazyLoads[file]) {
      const deps = LAZY_DEPS[file] || [];
      lazyLoads[file] = Promise.all(deps.map(loadScriptOnce))
        .then((ok) => ok.every(Boolean) ? loadScriptOnce("pages/" + file + ".js") : false)
        .then((ok) => {
          if (!ok) delete lazyLoads[file];
          flushPageEvents();
          return !lazyPending(name);
        });
    }
    return lazyLoads[file];
  }

  // 1.0.28: background progress for a page whose script is not in yet (Maps searches, a campaign run). The page is
  // loaded at once and the messages are handed over in order; only the newest ones are kept if many arrive.
  const PAGE_EVENTS = { maps: "leads", campaignRun: "campaign-run" };
  const pageEventQueue = [];
  function bufferPageEvent(kind, message) {
    const handler = window.YAJES.events && window.YAJES.events[kind];
    if (handler && !pageEventQueue.some((item) => item[0] === kind)) { handler(message); return; }
    pageEventQueue.push([kind, message]);
    if (pageEventQueue.length > 500) pageEventQueue.splice(0, pageEventQueue.length - 500);
    loadPage(PAGE_EVENTS[kind]);
  }
  function flushPageEvents() {
    const items = pageEventQueue.splice(0);
    items.forEach((item) => {
      const handler = window.YAJES.events && window.YAJES.events[item[0]];
      if (!handler) { pageEventQueue.push(item); return; }
      try { handler(item[1]); } catch (error) { console.error(error); }
    });
  }

  // 1.0.28: once the first screen is up and the window is idle, the most used page scripts that are no longer loaded
  // at start (Maps leads, the campaign run) are read in the background, one per idle moment, so opening them later
  // is instant. Nothing on screen waits for them.
  function warmPages() {
    const idle = (fn) => (typeof requestIdleCallback === "function" ? requestIdleCallback(fn, { timeout: 8000 }) : setTimeout(fn, 200));
    setTimeout(() => idle(() => loadPage("leads").then(() => idle(() => loadPage("campaign-run")))), 2500);
  }

  // Shows the page as soon as its script is in. A spinner only when that takes more than a moment.
  function renderLazy(name) {
    paintScreenChrome();
    const spinner = setTimeout(() => {
      if (route === name && lazyPending(name)) content.innerHTML = `<div class="boot-screen page-loading"><div class="spinner"></div></div>`;
    }, 150);
    loadPage(name).then((ok) => {
      clearTimeout(spinner);
      if (route !== name) return;
      if (ok) {
        render();
        return;
      }
      toast(t("lazy.failed"), "error");
      route = "home";
      history.replaceState(null, "", "#home");
      render();
    });
  }

  function knownRoute(name) {
    const external = (window.YAJES && window.YAJES.toolPages) || {};
    if (ROUTE_ALIASES[name]) return true;
    return CORE_ROUTES.indexOf(name) >= 0 || TOOL_ROUTE_IDS.indexOf(name) >= 0 || !!external[name] || !!LAZY_PAGES[name];
  }

  function render() {
    renderCount++;
    const resolved = resolveRoute(route);
    if (resolved !== route) {
      route = resolved;
      if (location.hash !== "#" + route) history.replaceState(null, "", "#" + route);
    }
    // The activity log lives in Settings; old links and the palette still say "activity".
    if (route === "activity") {
      route = "settings";
      settingsTab = "activity";
      if (location.hash !== "#settings") history.replaceState(null, "", "#settings");
    }
    applyStaticText();
    renderChrome();
    if (lazyPending(route)) {
      renderLazy(route);
      return;
    }
    const external = (window.YAJES && window.YAJES.toolPages) || {};
    const pages = { home, composer, contacts, campaigns, "contact-csv": contactCsv, "group-members": groupMembers, tools, accounts, settings };
    if (external[route]) {
      content.innerHTML = external[route].render();
      if (typeof external[route].bind === "function") external[route].bind();
    } else {
      content.innerHTML = (pages[route] || home)();
    }
    const crumb = document.getElementById("page-crumb");
    if (crumb) crumb.textContent = (external[route] && external[route].titleKey) ? t(external[route].titleKey) : routeTitle(route);
    if (route === "accounts" && accountsCache === null && !loadingAccounts) loadAccounts();
    if (route === "settings") bindSettings();
    if (isComposeRoute()) bindComposer();
    if (route === "contacts") bindContactsSearch();
    if (route === "contact-csv" && !contactCsvState.loaded && !contactCsvState.loading) loadContactCsv();

    paintScreenChrome();
    x21AfterRender();
    if (window.YAJES.tour) window.YAJES.tour.onRender(route, state.language);
  }

  // UI 2.0: a page's header row (its title is already in the top bar) held only a few small buttons and wasted a row
  // on every screen. Its buttons (and the page's help tip) move into the top bar beside the tabs; the row is hidden.
  // Clicks are delegated, so the buttons keep working; selectors like ".page-header [data-action=…]" still match.
  // UI 2.0: "More" menus (<details class="ui2-more">) close after a pick, on a click elsewhere and on Escape.
  document.addEventListener("click", (event) => {
    document.querySelectorAll("details.ui2-more[open]").forEach((menu) => {
      const inside = menu.contains(event.target);
      if (!inside || (event.target.closest && event.target.closest(".ui2-menu-item"))) menu.open = false;
    });
  });
  document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") return;
    document.querySelectorAll("details.ui2-more[open]").forEach((menu) => { menu.open = false; const s = menu.querySelector("summary"); if (s) s.focus(); });
  });
  // UI 2.0: a row of statistic cards that are all 0 (nothing checked, sent or scheduled yet) is hidden; the page's
  // empty state already says what to do first. It shows again as soon as one number is not 0.
  let polishQueued = false;
  function polishPage() {
    polishQueued = false;
    content.querySelectorAll(".stat-grid, .bc-stats").forEach((grid) => {
      const values = Array.from(grid.querySelectorAll(".stat-value, .bc-stat strong"));
      const zero = values.length > 0 && values.every((el) => /^[0٠]$/.test(el.textContent.trim()));
      grid.classList.toggle("ui2-all-zero", zero);
    });
    trimHelperText();
  }
  // UI 2.0 copy diet (owner, 27 Dec 2026: users are not technical; no explanatory paragraphs on screen). A helper line
  // longer than a few words under a setting, a card title or an empty state becomes an (i) tip next to its title; a
  // stand-alone footnote is hidden. Short helper lines stay. Notices / warnings are never touched.
  const HELPER_SEL = ".check-row > span > small, .setting-row small, .setting-copy small, .avatar-copy small, .g-copy small, .about-head small, .sch-report-setting small, .empty-state p, p.muted, .muted.text-xs, .text-xs.subtle, .sf-hero-copy > span:not(.chip):not(.badge), .poll-connect-copy small, .poll-connect-copy span";
  function trimHelperText() {
    content.querySelectorAll(HELPER_SEL).forEach((el) => {
      if (el.dataset.ui2Trim === "1" || el.closest(".notice, .modal, table, .ui2-keep-copy")) return;
      const text = (el.textContent || "").replace(/\s+/g, " ").trim();
      if (text.length <= 44 || el.querySelector("input, button, select, a, textarea")) return;
      el.dataset.ui2Trim = "1";
      el.classList.add("ui2-trimmed");
      if (el.closest(".empty-state")) return;
      const box = el.parentElement;
      const head = box && Array.from(box.children).find((c) => c !== el && /^(STRONG|H2|H3|H4|B|LABEL)$/.test(c.tagName));
      if (head && !head.querySelector(".info-tip")) head.insertAdjacentHTML("beforeend", tip(text));
    });
  }
  function queuePolish() { if (!polishQueued) { polishQueued = true; requestAnimationFrame(polishPage); } }
  new MutationObserver(queuePolish).observe(content, { childList: true, subtree: true, characterData: true });
  function updatePageBar() {
    const bar = document.getElementById("page-bar");
    const tabs = document.getElementById("screen-tabs");
    const slot = document.getElementById("page-actions");
    if (!bar) return;
    const empty = (!tabs || tabs.hidden || !tabs.innerHTML.trim()) && (!slot || !slot.childNodes.length);
    if (bar.hidden !== empty) bar.hidden = empty;
  }
  function liftPageHeader() {
    const slot = document.getElementById("page-actions");
    if (!slot) return;
    const header = content.querySelector(".page > .page-header");
    if (!header) { if (slot.firstChild) slot.innerHTML = ""; updatePageBar(); return; }
    if (header.__ui2Slot !== slot || !header.classList.contains("ui2-lifted")) {
      // A new page: its help tip first, then its buttons.
      slot.innerHTML = "";
      header.__ui2Slot = slot;
      header.classList.add("ui2-lifted");
      const tip = header.querySelector(":scope > div:first-child .info-tip");
      if (tip) { tip.setAttribute("data-ui2-tip", ""); slot.appendChild(tip); }
    }
    const actions = header.querySelector(".header-actions");
    if (actions && Array.from(actions.childNodes).some((node) => node.nodeType === 1 || node.textContent.trim())) {
      // The page drew its buttons again: they replace the ones shown.
      Array.from(slot.childNodes).forEach((node) => { if (!(node.nodeType === 1 && node.hasAttribute("data-ui2-tip"))) node.remove(); });
      Array.from(actions.childNodes).forEach((node) => slot.appendChild(node));
      ltrNumbers(slot);
    }
    updatePageBar();
  }
  new MutationObserver((records) => {
    const again = records.some((record) => record.addedNodes.length && (record.target === content
      || (record.target.nodeType === 1 && record.target.closest && record.target.closest(".page-header .header-actions"))
      || Array.from(record.addedNodes).some((node) => node.nodeType === 1 && (node.classList.contains("page") || node.classList.contains("page-header") || node.classList.contains("header-actions")))));
    if (again) liftPageHeader();
  }).observe(content, { childList: true, subtree: true });

  // 1.0.21: per-screen extras drawn around a page after it renders (the page's own markup and code are unchanged).
  function x21AfterRender() {
    if (route === "auto-reply") automationSide();
    // UI 2.0: the Maps search bar on Contacts repeated the Map leads tab; Contacts keeps one toolbar.
    ltrNumbers(content);
  }

  // Automation: the rules page (or the AI desk) with a narrow column on the side: on/off at a glance and a test box
  // that runs a typed message through the saved rules (auto-reply.test, the inbox's own matcher) and, when nothing
  // matches and AI replies are on, through the AI (ai-reply.generate). Nothing is sent.
  const sandbox = { text: "", busy: false, result: null };
  function automationSide() {
    const page = content.querySelector(".page");
    if (!page || page.closest(".x21-split")) return;
    const wrap = document.createElement("div");
    wrap.className = "x21-split";
    page.parentNode.insertBefore(wrap, page);
    const main = document.createElement("div");
    main.className = "x21-split-main";
    main.appendChild(page);
    wrap.appendChild(main);
    const side = document.createElement("aside");
    side.className = "x21-split-side";
    side.id = "x21-sandbox";
    // UI 2.0: the Smart reply card (key and style) repeated the Smart reply tab; Reply rules keeps only "Test a reply".
    side.innerHTML = sandboxHtml();
    wrap.appendChild(side);
  }
  function openAiSettings() {
    navigate("ai-reply");
    let tries = 0;
    const focus = () => {
      const key = document.getElementById("ai-key");
      if (key) { key.scrollIntoView({ block: "center" }); key.focus(); return; }
      if (++tries < 20) setTimeout(focus, 100);
    };
    setTimeout(focus, 50);
  }
  function sandboxResultHtml() {
    const r = sandbox.result;
    if (sandbox.busy) return `<div class="x21-sb-out muted">${esc(t("common.loading"))}</div>`;
    if (!r) return "";
    if (r.error) return `<div class="x21-sb-out bad">${icon("alert")}<span dir="auto">${esc(r.error)}</span></div>`;
    if (r.kind === "rule") return `<div class="x21-sb-out ok"><div class="x21-sb-tag">${icon("bot")}${esc(r.fallback ? t("x21.sb.fallback") : t("x21.sb.rule", { word: r.keyword }))}</div><p dir="auto">${esc(r.reply || t("x21.sb.filesOnly"))}</p></div>`;
    if (r.kind === "ai") return `<div class="x21-sb-out ok"><div class="x21-sb-tag">${icon("spark")}${esc(t("x21.sb.ai"))}</div><p dir="auto">${esc(r.reply)}</p></div>`;
    return `<div class="x21-sb-out">${icon("info")}<span>${esc(t("x21.sb.none"))}</span></div>`;
  }
  function sandboxHtml() {
    return `<section class="card x21-sb">
      <header class="x21-card-head">${icon("message")}<h2>${esc(t("x21.sb.title"))}</h2></header>
      <div class="x21-sb-row"><input type="text" id="x21-sb-text" dir="auto" maxlength="500" value="${esc(sandbox.text)}" placeholder="${esc(t("x21.sb.placeholder"))}" aria-label="${esc(t("x21.sb.title"))}">
        <button type="button" class="button primary small" data-action="x21-sb-run" data-keep-label ${sandbox.busy ? "disabled" : ""}>${icon("send")}${esc(t("x21.sb.run"))}</button></div>
      <div id="x21-sb-result">${sandboxResultHtml()}</div>
    </section>`;
  }
  function runSandbox() {
    const input = document.getElementById("x21-sb-text");
    const text = (input ? input.value : sandbox.text).trim();
    sandbox.text = text;
    if (!text || sandbox.busy) return;
    sandbox.busy = true;
    const paint = () => { const host = document.getElementById("x21-sb-result"); if (host) host.innerHTML = sandboxResultHtml(); const btn = document.querySelector('[data-action="x21-sb-run"]'); if (btn) btn.disabled = sandbox.busy; };
    paint();
    bridge.send("auto-reply.test", { text }, 15000).then((data) => {
      if (data && data.matched && (data.reply || data.attachments)) return { kind: "rule", keyword: data.keyword || "", fallback: !!data.fallback, reply: data.reply || "" };
      return bridge.send("inbox.state", {}, 15000).then((inbox) => {
        const aiOn = !!(inbox && (inbox.aiEnabled || (inbox.settings && inbox.settings.aiEnabled)));
        if (!aiOn) return { kind: "none" };
        return bridge.send("ai-reply.generate", { text }, 70000).then((answer) => ({ kind: "ai", reply: (answer && answer.reply) || "" }));
      });
    }).then((result) => { sandbox.result = result; }, (error) => { sandbox.result = { error: (error && error.message) || t("toast.error") }; })
      .finally(() => { sandbox.busy = false; paint(); });
  }

  // Audience: one line to start a Google Maps search from the contacts list (the Leads page runs it).
  document.addEventListener("keydown", (event) => {
    if (event.key === "Enter" && event.target && event.target.id === "x21-sb-text") { event.preventDefault(); runSandbox(); }
  });

  function header(titleKey, subtitleKey, actionsHtml, eyebrowHtml) {
    return `<div class="page-header">
      <div>${eyebrowHtml ? `<div class="eyebrow">${eyebrowHtml}</div>` : ""}<h1>${esc(t(titleKey))}${subtitleKey ? tip(t(subtitleKey)) : ""}</h1></div>
      <div class="header-actions">${actionsHtml || ""}</div>
    </div>`;
  }

  // 1.0.18: icon button that opens the paste dialog (filled from the clipboard when it holds numbers).
  function pasteIconButton(className) {
    const label = t("home.pasteNumbers");
    return `<button type="button" class="${className}" data-action="paste-contacts" data-keep-label aria-label="${esc(label)}" data-tip="${esc(label)}" title="${esc(label)}">${icon("paste")}</button>`;
  }

  // 2.0 Overview: account health reads the Safety Center and the account list the app already keeps. Each is asked
  // for at most every 15 s while Home is open, and Home redraws only when an answer changes.
  let homeSafety = null;
  let homeSafetyAt = 0;
  let homeAccountsAt = 0;
  let homeSyncOkAt = 0;
  let homeSyncFailAt = 0;
  // 1.0.25: while Home is on screen and the window is visible, its health and recent campaigns refresh every 5 s; the
  // Sync item's age ticks in place (no full re-render unless a value changed).
  setInterval(() => {
    if (route !== "home" || document.hidden) return;
    const wasSync = homeSyncOkAt;
    loadHomeHealth();
    if (state.running && Date.now() - reportsCampaignsAt > 5000) loadReportsCampaigns(true);
    const chip = document.querySelector("[data-sync-chip]");
    if (chip && wasSync) {
      const age = Math.round((Date.now() - homeSyncOkAt) / 1000);
      const item = chip.closest(".ux25-health-item");
      const late = homeSyncFailAt > homeSyncOkAt || age > 30;
      if (item && item.classList.contains(late ? "ok" : "warn")) render();
      else if (item) item.setAttribute("data-tip", t("ux25.health.sync") + ": " + (late ? t("ux25.health.syncStale", { time: num(age) }) : t("ux25.health.syncAgo", { time: num(age) })));
    }
  }, 5000);

  function loadHomeHealth() {
    if (!bridge.available) return;
    if (Date.now() - homeSafetyAt > 4500) {
      homeSafetyAt = Date.now();
      bridge.send("safety.state", {}, 15000).then((data) => {
        const next = data ? { paused: !!data.paused, sentToday: Number(data.sentToday) || 0, dailyCap: Number(data.dailyCap) || 0 } : null;
        const changed = JSON.stringify(next) !== JSON.stringify(homeSafety);
        homeSafety = next;
        homeSyncOkAt = Date.now();
        if (changed && route === "home") render();
      }).catch(() => { homeSafetyAt = 0; homeSyncFailAt = Date.now(); });
    }
    if (!loadingAccounts && Date.now() - homeAccountsAt > 4500) {
      homeAccountsAt = Date.now();
      bridge.send("list-accounts", {}, 15000).then((data) => {
        const next = Array.isArray(data && data.accounts) ? data.accounts : [];
        const changed = JSON.stringify(next) !== JSON.stringify(accountsCache);
        accountsCache = next;
        homeSyncOkAt = Date.now();
        if (changed && route === "home") render();
      }).catch(() => { homeAccountsAt = 0; homeSyncFailAt = Date.now(); });
    }
  }

  // Campaign status words for Home; the Campaigns page's own words load with that page.
  function homeStatusLabel(status, lastRun) {
    if (status === "idle") return t(lastRun ? "home.campaigns.stopped" : "home.campaigns.idle");
    const key = "ov20.status." + status;
    const label = t(key);
    return label === key ? reportStatusLabel(status) : label;
  }

  // One row of the account health card: a tone (ok, warn, bad, live, idle), what it is, what it says, a short chip.
  function healthRow(row) {
    return `<button type="button" class="ov-health-row ${row.tone}" ${row.attrs}>
      <span class="ov-health-icon">${icon(row.icon)}</span>
      <span class="ov-health-copy"><strong>${esc(row.label)}</strong><small dir="auto">${row.detailHtml || esc(row.detail)}</small></span>
      <span class="ov-chip ${row.tone}"><span class="ov-chip-dot"></span>${esc(row.chip)}</span>
    </button>`;
  }

  function homeHealthRows(key, unfinished) {
    const conn = connectionCopy();
    const rows = [];
    rows.push({
      tone: key === "connected" ? "ok" : key === "disconnected" ? "bad" : "warn",
      icon: "wifi", label: t("ov20.health.whatsapp"), detail: conn.sub, chip: connectionValue(),
      attrs: key === "connected" ? 'data-route="accounts"' : key === "qr" ? 'data-action="open-browser"' : 'data-action="connect"'
    });
    if (accountsCache === null) {
      rows.push({ tone: "idle", icon: "device", label: t("ov20.health.accounts"), detail: t("ov20.health.checking"), chip: "…", attrs: 'data-route="accounts"' });
    } else if (!accountsCache.length) {
      rows.push({ tone: "warn", icon: "device", label: t("ov20.health.accounts"), detail: t("ov20.health.noAccounts"), chip: t("ov20.health.add"), attrs: 'data-route="accounts"' });
    } else {
      const def = accountsCache.find((account) => account.isDefault) || accountsCache[0];
      const name = def.name || def.sessionName || "—";
      rows.push({
        tone: "ok", icon: "device", label: t("ov20.health.accounts"),
        detailHtml: esc(t("ov20.health.defaultIs")).replace("{name}", `<bdi>${esc(name)}</bdi>`),
        chip: accountsCache.length === 1 ? t("ov20.health.accountOne") : t("ov20.health.accountCount", { count: num(accountsCache.length) }), attrs: 'data-route="accounts"'
      });
    }
    if (state.running) {
      rows.push({ tone: "live", icon: "gauge", label: t("ov20.health.queue"), detail: t("home.next.running"), chip: t("ov20.health.sending"), attrs: 'data-route="campaigns"' });
    } else if (unfinished.length) {
      rows.push({ tone: "warn", icon: "gauge", label: t("ov20.health.queue"), detail: unfinished.length === 1 ? t("ov20.health.unfinishedOne") : t("ov20.health.unfinished", { count: num(unfinished.length) }), chip: t("ov20.health.waiting"), attrs: 'data-route="campaigns"' });
    } else {
      rows.push({ tone: "ok", icon: "gauge", label: t("ov20.health.queue"), detail: t("ov20.health.queueEmpty"), chip: t("ov20.health.clear"), attrs: 'data-route="campaigns"' });
    }
    const safety = homeSafety;
    if (!safety) {
      rows.push({ tone: "idle", icon: "shield", label: t("ov20.health.safety"), detail: t("ov20.health.checking"), chip: "…", attrs: 'data-route="safety"' });
    } else {
      const today = t("ov20.health.today", { sent: num(safety.sentToday), cap: num(safety.dailyCap) });
      if (safety.paused) rows.push({ tone: "bad", icon: "shield", label: t("ov20.health.safety"), detail: t("ov20.health.paused"), chip: t("ov20.health.pausedChip"), attrs: 'data-route="safety"' });
      else if (safety.dailyCap > 0 && safety.sentToday >= safety.dailyCap) rows.push({ tone: "warn", icon: "shield", label: t("ov20.health.safety"), detail: t("ov20.health.capReached") + " · " + today, chip: t("ov20.health.capChip"), attrs: 'data-route="safety"' });
      else rows.push({ tone: "ok", icon: "shield", label: t("ov20.health.safety"), detail: today, chip: t("ov20.health.okChip"), attrs: 'data-route="safety"' });
    }
    // 1.0.25: Sync, when the window last got fresh state from the app (accounts and safety are re-read every 5 s on
    // Home). Stale after 30 s; a failed read shows as such, never as "live".
    const age = homeSyncOkAt ? Math.round((Date.now() - homeSyncOkAt) / 1000) : -1;
    if (age < 0) rows.push({ tone: homeSyncFailAt ? "bad" : "idle", icon: "refresh", label: t("ux25.health.sync"), detail: homeSyncFailAt ? t("ux25.health.syncFailed") : t("ov20.health.checking"), chip: homeSyncFailAt ? t("ux25.health.syncOff") : "…", attrs: 'data-action="ux25-sync-now"', sync: true });
    else if (homeSyncFailAt > homeSyncOkAt || age > 30) rows.push({ tone: "warn", icon: "refresh", label: t("ux25.health.sync"), detail: t("ux25.health.syncStale", { time: num(age) }), chip: t("ux25.health.syncLate"), attrs: 'data-action="ux25-sync-now"', sync: true });
    else rows.push({ tone: "ok", icon: "refresh", label: t("ux25.health.sync"), detail: t("ux25.health.syncAgo", { time: num(age) }), chip: t("ux25.health.syncLive"), attrs: 'data-action="ux25-sync-now"', sync: true });
    return rows;
  }

  // One line: WhatsApp | Accounts | Queue | Security | Sync. Each item opens its page; the chevron shows the details.
  function healthBarHtml(rows, healthChip) {
    const open = !!prefs.homeHealthOpen;
    return `<section class="card ux25-health ${open ? "open" : ""}" aria-label="${esc(t("ov20.health.title"))}">
      <div class="ux25-health-line">
        <span class="ux25-health-title">${icon("shield")}<strong>${esc(t("ov20.health.title"))}</strong></span>
        ${rows.map((row) => `<button type="button" class="ux25-health-item ${row.tone}" ${row.attrs} data-tip="${esc(row.label + ": " + (row.detail || row.chip))}"><span class="ov-chip-dot"></span><span class="ux25-health-label">${esc(row.label)}</span><span class="ux25-health-value"${row.sync ? " data-sync-chip" : ""}>${esc(row.chip)}</span></button>`).join("")}
        <span class="spacer"></span>${healthChip}
        <button type="button" class="icon-button ux25-health-more" data-action="ux25-health-toggle" aria-expanded="${open}" aria-label="${esc(t(open ? "ux25.health.less" : "ux25.health.more"))}" data-tip="${esc(t(open ? "ux25.health.less" : "ux25.health.more"))}">${icon("chevron")}</button>
      </div>
      ${open ? `<div class="ov-health-list ux25-health-list">${rows.map(healthRow).join("")}</div>` : ""}
    </section>`;
  }

  // 1.0.26: until the app has sent its first state, Home, Contacts and Campaigns show a loading placeholder
  // instead of zeros that look like an empty workspace.
  // 1.0.28: the loading placeholder a page shows inside itself while its first data is on the way (pages/*.js):
  // skeleton(rows, { card: false, label }) - grey bars shaped like the rows to come, announced as "Loading".
  function skeleton(rows, options) {
    const o = options || {};
    const bars = Array.from({ length: Math.max(1, rows || 4) }, (x, i) => `<div class="skeleton${i === 0 ? " tall" : ""}"></div>`).join("");
    return `<div class="${o.card === false ? "" : "card "}ds-loading" role="status" aria-busy="true"><span class="sr-only">${esc(o.label || t("ux26.loading"))}</span>${bars}</div>`;
  }

  function loadingPage(titleKey) {
    const rows = Array.from({ length: 6 }, () => '<div class="skeleton"></div>').join("");
    return `<section class="page-loading" aria-busy="true" aria-live="polite"><h1 class="page-title">${esc(t(titleKey))}</h1><p class="sr-only">${esc(t("ux26.loading"))}</p><div class="card skeleton-rows">${rows}</div></section>`;
  }

  // UI 2.0 Home: one screen, no scroll. One next action (one primary button), today's numbers (sent, replies, new
  // leads, contacts), the campaigns and the WhatsApp numbers. A number whose source cannot be read is left out
  // instead of showing an error; nothing is shown as done that the app did not report.
  const homeToday = { replies: null, repliesAt: 0, leads: null, leadsAt: 0 };
  function dayKey(value) {
    const d = value ? new Date(value) : new Date();
    return isNaN(d.getTime()) ? "" : d.getFullYear() + "-" + (d.getMonth() + 1) + "-" + d.getDate();
  }
  function loadHomeToday() {
    if (!bridge.available) return;
    const now = Date.now();
    if (now - homeToday.repliesAt > 15000) {
      homeToday.repliesAt = now;
      bridge.send("inbox.state", {}, 15000).then((data) => {
        const next = data && typeof data.repliesToday === "number" ? data.repliesToday : null;
        if (next !== homeToday.replies) { homeToday.replies = next; if (route === "home") render(); }
      }).catch(() => { if (homeToday.replies !== null) { homeToday.replies = null; if (route === "home") render(); } });
    }
    if (now - homeToday.leadsAt > 30000) {
      homeToday.leadsAt = now;
      bridge.send("leads-import.history", {}, 15000).then((data) => {
        const imports = data && Array.isArray(data.imports) ? data.imports : null;
        const today = dayKey();
        const next = imports ? imports.filter((item) => dayKey(item.at) === today).reduce((sum, item) => sum + (Number(item.added) || 0), 0) : null;
        if (next !== homeToday.leads) { homeToday.leads = next; if (route === "home") render(); }
      }).catch(() => { if (homeToday.leads !== null) { homeToday.leads = null; if (route === "home") render(); } });
    }
  }

  function homeAccounts() {
    const reg = window.YAJES.accounts;
    const live = reg && reg.loaded && reg.loaded() ? reg.list() : null;
    if (live && live.length) return live;
    return Array.isArray(accountsCache) ? accountsCache : null;
  }

  // 1.0.33: first-run steps on Home, read from the real state. Activate counts as passed while the free trial runs
  // (the top bar shows the days left); a first send is remembered so deleting campaigns later does not bring the
  // strip back. Once every step is done the strip is gone for good.
  const ONBOARD_DONE_KEY = "yajes.onboard.done.v1";
  const FIRST_SEND_KEY = "yajes.firstsend.v1";
  function lsGet(key) { try { return localStorage.getItem(key); } catch (error) { return null; } }
  function lsSet(key, value) { try { localStorage.setItem(key, value); } catch (error) { /* private mode */ } }
  function onboardingDone() { return !!lsGet(ONBOARD_DONE_KEY); }
  function onboardingState(ctx) {
    if (onboardingDone()) return null;
    const trial = state.trial;
    const activated = !trial || !!trial.activated;
    const trialOn = !!(trial && !trial.activated && trial.active);
    const sent = !!lsGet(FIRST_SEND_KEY) || ctx.sentCampaign || !!(getStarted && getStarted.testSent)
      || !!(ctx.safety && Number(ctx.safety.sentToday) > 0);
    if (sent) lsSet(FIRST_SEND_KEY, "1");
    const steps = [
      { id: "activate", done: activated, soft: trialOn },
      { id: "link", done: ctx.connected },
      { id: "contacts", done: !!(ctx.contacts || ctx.groups) },
      { id: "send", done: sent }
    ];
    const current = steps.find((step) => !step.done && !step.soft);
    if (!current) {
      if (activated) lsSet(ONBOARD_DONE_KEY, "1");
      return null;
    }
    // Until campaigns and the test-send state are read, "First send" is not claimed either way.
    if (current.id === "send" && (!reportsCampaignsLoaded || getStarted === null)) return null;
    return { steps, current };
  }

  function home() {
    if (!stateReceived && bridge.available) return loadingPage("nav.home");
    const contacts = state.counts.contacts;
    const groups = state.counts.groups;
    const key = connectionKey();
    const connected = key === "connected";
    loadGetStarted(false);
    loadHomeHealth();
    loadHomeToday();
    const unfinished = Array.isArray(state.interrupted) ? state.interrupted : [];
    const safety = homeSafety;
    const sentCampaign = reportsCampaigns.some((campaign) => Number(campaign.sent) > 0);

    // The one next action. Its button is the only primary button on Home.
    let tone = "";
    let eyebrow = "";
    let title = "";
    let body = "";
    let action = "";
    let extra = "";
    let onboard = null;
    let stepsHtml = "";
    if (!state.running && unfinished.length) {
      const c = unfinished[0];
      tone = "warn";
      eyebrow = t("rel14.resumeEyebrow");
      title = c.name || t("reports.unnamedCampaign");
      body = resumeSummary(c) + (unfinished.length > 1 ? t("rel14.resumeSep") + t("rel14.resumeMore", { count: num(unfinished.length - 1) }) : "");
      action = `<button class="button primary large" data-action="queue-resume" data-id="${esc(c.id)}" data-keep-primary>${icon("play")}${esc(t("rel14.resume"))}</button>`;
      extra = `<button class="button ghost" data-action="queue-discard" data-id="${esc(c.id)}">${esc(t("rel14.discard"))}</button>`;
    } else if (state.running) {
      tone = "live";
      eyebrow = t("home.next.runningEyebrow");
      title = t("home.next.running");
      body = t("home.next.runningBody");
      action = `<button class="button primary large" data-route="campaign-run">${icon("gauge")}${esc(t("home.next.viewProgress"))}</button>`;
    } else if ((onboard = onboardingState({ connected, contacts, groups, safety, sentCampaign }))) {
      // 1.0.33: first run. One strip with the four steps (Activate, Link WhatsApp, Add contacts, First send); the
      // current step comes from the real state and its button is the only primary button on Home.
      const cur = onboard.current;
      tone = "onboard";
      title = t("ui2.ob." + cur.id + "Title");
      if (cur.id === "activate") action = `<button class="button primary large" data-action="license-activate">${icon("shield")}${esc(t("ui2.ob.activateGo"))}</button>`;
      else if (cur.id === "link") {
        action = key === "connecting" || key === "qr"
          ? `<button class="button primary large" data-route="accounts">${icon("qr")}${esc(t("ui2.ob.linkOpen"))}</button>`
          : `<button class="button primary large" data-action="connect">${icon("qr")}${esc(t("ui2.ob.linkGo"))}</button>`;
      } else if (cur.id === "contacts") {
        action = `<button class="button primary large" data-action="import-contacts">${icon("upload")}${esc(t("ui2.home.import"))}</button>`;
        extra = pasteIconButton("button ghost icon-only");
      } else action = `<button class="button primary large" data-route="campaigns">${icon("send")}${esc(t("ui2.ob.sendGo"))}</button>`;
      stepsHtml = `<ol class="ui2-steps">${onboard.steps.map((step, index) => {
        const state2 = step.done ? "done" : step === cur ? "current" : step.soft ? "soft" : "";
        const mark = step.done ? icon("check") : step.soft ? icon("clock") : esc(num(index + 1));
        const label = esc(t("ui2.ob." + step.id));
        return `<li class="${state2}"${step === cur ? ' aria-current="step"' : ""}${step.soft && state.trial ? ` data-tip="${esc(t("trial.chip", { left: trialLeftText(state.trial) }))}"` : ""}><span class="ui2-step-dot">${mark}</span><span>${label}</span></li>`;
      }).join("")}</ol>`;
    } else if (!connected) {
      tone = "warn";
      eyebrow = t("ui2.status.offline");
      title = t("ux19.gs.connect");
      body = connectionCopy().sub;
      action = key === "connecting"
        ? `<button class="button primary large" data-route="accounts">${icon("device")}${esc(t("ui2.home.openAccounts"))}</button>`
        : `<button class="button primary large" data-action="connect">${icon("qr")}${esc(t("home.quick.connect"))}</button>`;
    } else if (safety && safety.paused) {
      tone = "warn";
      eyebrow = t("ov20.health.safety");
      title = t("cc.safety.pausedTitle");
      body = t("cc.safety.pausedBody");
      action = `<button class="button primary large" data-action="cc-safety-resume">${icon("play")}${esc(t("cc.safety.resumeAll"))}</button>`;
    } else if (!contacts && !groups) {
      eyebrow = t("home.stats.contacts");
      title = t("ux19.gs.contacts");
      body = t("home.step.contactsSub");
      action = `<button class="button primary large" data-action="import-contacts">${icon("upload")}${esc(t("ui2.home.import"))}</button>`;
      extra = pasteIconButton("button ghost icon-only");
    } else {
      tone = "ok";
      eyebrow = t("home.next.readyEyebrow");
      title = t("ui2.home.readyTitle");
      body = t("ui2.home.readyBody", { count: num(contacts || groups) });
      action = `<button class="button primary large" data-route="campaigns">${icon("send")}${esc(t("ui2.home.newCampaign"))}</button>`;
    }
    const hero = `<section class="ui2-hero ${tone}" aria-label="${esc(t("ov20.next.label"))}">
        <div class="ui2-hero-copy">${stepsHtml || `<span class="ui2-eyebrow">${tone === "live" ? '<span class="ui2-pulse"></span>' : ""}${esc(eyebrow)}</span>`}
          <h1 dir="auto">${esc(title)}</h1>${body ? `<p>${esc(body)}</p>` : ""}</div>
        <div class="ui2-hero-actions">${extra}${action}</div>
      </section>`;

    // Today's numbers. A tile whose source could not be read is not shown.
    const tiles = [];
    if (safety) {
      const cap = Number(safety.dailyCap) || 0;
      const pct = cap ? Math.min(100, Math.round(safety.sentToday / cap * 100)) : 0;
      tiles.push(`<button type="button" class="ui2-kpi" data-route="safety"><span class="ui2-kpi-label">${icon("send")}${esc(t("ui2.kpi.sent"))}</span>
        <strong>${esc(num(safety.sentToday))}</strong><small>${cap ? esc(t("ui2.kpi.ofCap", { cap: num(cap) })) : "&nbsp;"}</small>
        ${cap ? `<span class="ui2-meter${pct >= 100 ? " full" : pct >= 80 ? " high" : ""}" role="progressbar" aria-valuemin="0" aria-valuemax="${cap}" aria-valuenow="${esc(safety.sentToday)}" aria-label="${esc(t("ui2.kpi.sent"))}"><span style="width:${pct}%"></span></span>` : ""}</button>`);
    }
    if (homeToday.replies !== null) {
      tiles.push(`<button type="button" class="ui2-kpi" data-route="auto-reply"><span class="ui2-kpi-label">${icon("message")}${esc(t("ui2.kpi.replies"))}</span>
        <strong>${esc(num(homeToday.replies))}</strong><small>${esc(t("ui2.kpi.today"))}</small></button>`);
    }
    if (homeToday.leads !== null) {
      tiles.push(`<button type="button" class="ui2-kpi" data-route="leads"><span class="ui2-kpi-label">${icon("map")}${esc(t("ui2.kpi.leads"))}</span>
        <strong>${esc(num(homeToday.leads))}</strong><small>${esc(t("ui2.kpi.leadsHint"))}</small></button>`);
    }
    tiles.push(`<button type="button" class="ui2-kpi" data-route="contacts"><span class="ui2-kpi-label">${icon("contacts")}${esc(t("home.stats.contacts"))}</span>
      <strong>${esc(num(contacts))}</strong><small>${esc(t("ui2.kpi.groups", { count: num(groups) }))}</small></button>`);

    // Campaigns: the newest first, with progress.
    if (Date.now() - reportsCampaignsAt > (state.running ? 5000 : 30000)) loadReportsCampaigns(true);
    const recent = reportsCampaigns.slice().sort((x, y) => String(y.lastRun || "").localeCompare(String(x.lastRun || ""))).slice(0, 6);
    const campaignRows = recent.length
      ? recent.map((campaign) => {
        const status = String(campaign.status || "idle").toLowerCase();
        const rowTone = status === "error" ? "danger" : status === "running" ? "live" : status === "done" ? "ok" : "";
        const label = homeStatusLabel(status, campaign.lastRun);
        const when = campaign.lastRun ? formatDate(campaign.lastRun, "auto") : t("home.campaigns.notRun");
        const total = Number(campaign.total) || 0;
        const pct = total ? Math.min(100, Math.round(Number(campaign.sent) / total * 100)) : 0;
        return `<button type="button" class="ui2-row" data-route="broadcast">
          <span class="ui2-row-main"><strong><bdi>${esc(campaign.name || t("reports.unnamedCampaign"))}</bdi></strong>
            <small>${esc(t("home.campaigns.counts", { sent: num(campaign.sent), total: num(campaign.total) }))}${Number(campaign.failed) ? " · " + esc(t("home.campaigns.failed", { count: num(campaign.failed) })) : ""} · ${esc(when)}</small>
            ${total ? `<span class="ui2-meter ${rowTone}" role="progressbar" aria-valuemin="0" aria-valuemax="${esc(total)}" aria-valuenow="${esc(campaign.sent)}" aria-label="${esc(campaign.name || "")}"><span style="width:${pct}%"></span></span>` : ""}</span>
          <span class="ui2-status ${rowTone}">${esc(label)}</span>
        </button>`;
      }).join("")
      : !reportsCampaignsLoaded
        ? skeleton(3, { card: false, label: t("reports.loading") })
        : `<div class="ui2-empty">${icon("campaigns")}<strong>${esc(t("ov20.campaigns.emptyTitle"))}</strong></div>`;

    // WhatsApp numbers: live status and what each may still send today.
    const accounts = homeAccounts();
    const accountRows = accounts === null
      ? skeleton(2, { card: false })
      : !accounts.length
        ? `<div class="ui2-empty">${icon("device")}<strong>${esc(t("ov20.health.noAccounts"))}</strong><p>${esc(t("home.step.connectSub"))}</p></div>`
        : accounts.slice(0, 6).map((account) => {
          const status = account.status || ((account.isDefault || account.primary) ? (key === "connected" ? "connected" : key === "disconnected" ? "logged-out" : "connecting") : "");
          const left = typeof account.remainingToday === "number" ? t("ui2.acc.left", { count: num(account.remainingToday) }) : "";
          return `<button type="button" class="ui2-row" data-route="accounts">
            <span class="ui2-dot ${esc(status || "idle")}" aria-hidden="true"></span>
            <span class="ui2-row-main"><strong><bdi>${esc(account.name || account.sessionName || "—")}</bdi>${account.isDefault ? ` <span class="ui2-tag">${esc(t("launch.primary"))}</span>` : ""}</strong>
              <small>${account.number ? `<bdi dir="ltr">+${esc(account.number)}</bdi>` : ""}${account.number && left ? " · " : ""}${esc(left)}</small></span>
            ${status ? `<span class="ui2-status ${status === "connected" ? "ok" : status === "connecting" ? "" : "danger"}">${esc(t("acc.status." + status))}</span>` : ""}
          </button>`;
        }).join("");

    return `<div class="page home-page ui2-home">
      ${hero}
      <div class="ui2-kpis" style="--kpi-count:${tiles.length}">${tiles.join("")}</div>
      <div class="ui2-home-grid">
        <section class="card ui2-panel" aria-labelledby="home-campaigns-title">
          <header class="ui2-panel-head"><h2 id="home-campaigns-title">${esc(t("ui2.home.campaigns"))}</h2><button class="button ghost small" data-route="broadcast">${esc(t("common.viewAll"))}</button></header>
          <div class="ui2-panel-body">${campaignRows}</div>
        </section>
        <section class="card ui2-panel" aria-labelledby="home-accounts-title">
          <header class="ui2-panel-head"><h2 id="home-accounts-title">${esc(t("ui2.home.numbers"))}</h2><button class="button ghost small" data-route="accounts">${esc(t("ov20.audience.manage"))}</button></header>
          <div class="ui2-panel-body">${accountRows}</div>
        </section>
      </div>
    </div>`;
  }

  // UX 2.0 Audience (i18n-ux20-audience.js, audience.css): one header for Contacts / Recent chats / Groups / Map leads
  // with counts, a clear next action (Create campaign once there is an audience), source tabs with icons, a Can send
  // filter for groups and "ways to add" cards when the list is empty. Map leads is the Leads page (same tabs on top).
  let groupsSendFilter = "";

  function audienceLeadsCount() {
    const stats = window.YAJES.leadsStats;
    return stats && typeof stats.places === "number" ? stats.places : null;
  }

  function audienceTabs(active) {
    const leads = audienceLeadsCount();
    const tab = (kind, iconName, label, count) => {
      const on = kind === active;
      const attrs = kind === "leads" ? 'data-route="leads"' : (active === "leads" ? `data-action="aud-go" data-kind="${kind}"` : `data-audience="${kind}"`);
      return `<button type="button" class="panel-tab aud-tab ${on ? "active" : ""}" role="tab" aria-selected="${on}" ${attrs}>${icon(iconName)}<span>${esc(label)}</span>${count == null ? `<span class="count" data-aud-count="${kind}" hidden></span>` : `<span class="count" data-aud-count="${kind}">${num(count)}</span>`}</button>`;
    };
    return `<div class="panel-tabs aud-tabs" role="tablist" aria-label="${esc(t("aud.sources"))}">
      ${tab("contacts", "contacts", t("contacts.title"), state.counts.contacts)}
      ${tab("recent", "clock", t("contacts.recent"), state.recentChats.length)}
      ${tab("groups", "group", t("campaigns.groups"), state.counts.groups)}
      ${tab("leads", "map", t("aud.tab.leads"), leads)}
    </div>`;
  }

  // Count chips under the page title; each one opens its source.
  function audienceStats(active) {
    const leads = audienceLeadsCount();
    const chip = (kind, iconName, key, count) => {
      const attrs = kind === "leads" ? 'data-route="leads"' : (active === "leads" ? `data-action="aud-go" data-kind="${kind}"` : `data-audience="${kind}"`);
      return `<button type="button" class="aud-stat ${kind === active ? "active" : ""}" ${attrs} data-aud-stat="${kind}"${count == null ? " hidden" : ""}>${icon(iconName)}<span>${esc(t(key, { count: num(count || 0) }))}</span></button>`;
    };
    return `<div class="aud-stats">
      ${chip("contacts", "contacts", "aud.stat.contacts", state.counts.contacts)}
      ${chip("groups", "group", "aud.stat.groups", state.counts.groups)}
      ${chip("leads", "map", "aud.stat.leads", leads)}
    </div>`;
  }

  function audienceHeader(active, titleKey, subtitleKey, actionsHtml) {
    return `<div class="page-header aud-head">
      <div class="aud-title"><span class="aud-mark" aria-hidden="true">${icon(active === "leads" ? "map" : active === "groups" ? "group" : active === "recent" ? "clock" : "contacts")}</span>
        <div class="aud-title-copy"><h1>${esc(t(titleKey))}${subtitleKey ? tip(t(subtitleKey)) : ""}</h1>${audienceStats(active)}</div></div>
      <div class="header-actions">${actionsHtml || ""}</div>
    </div>`;
  }

  // The leads chip and tab learn the number of places once pages/leads.js has read it.
  window.addEventListener("yajes:leads-stats", () => {
    const leads = audienceLeadsCount();
    if (leads == null) return;
    document.querySelectorAll('[data-aud-count="leads"]').forEach((el) => { el.textContent = num(leads); el.hidden = false; });
    document.querySelectorAll('[data-aud-stat="leads"]').forEach((el) => {
      const label = el.querySelector("span");
      if (label) label.textContent = t("aud.stat.leads", { count: num(leads) });
      el.hidden = false;
    });
  });

  function audienceWays() {
    const way = (attrs, iconHtml, titleKey, bodyKey) => `<button type="button" class="aud-way" ${attrs}><span class="aud-way-icon">${iconHtml}</span><span class="aud-way-copy"><strong>${esc(t(titleKey))}</strong><small>${esc(t(bodyKey))}</small></span></button>`;
    return `<div class="aud-ways"><h3>${esc(t("aud.ways.title"))}</h3><div class="aud-ways-grid">
      ${way('data-action="import-contacts"', icon("upload"), "aud.ways.import", "aud.ways.importBody")}
      ${way('data-action="paste-contacts"', icon("paste"), "aud.ways.paste", "aud.ways.pasteBody")}
      ${way('data-action="google-menu" data-source="contacts"', GOOGLE_LOGO, "aud.ways.google", "aud.ways.googleBody")}
      ${way('data-route="leads"', icon("map"), "aud.ways.leads", "aud.ways.leadsBody")}
    </div></div>`;
  }

  function groupsShown() {
    const f = groupsSendFilter;
    if (!f) return state.groups;
    return state.groups.filter((g) => f === "on" ? g.canSend === true : f === "off" ? g.canSend === false : g.canSend !== true && g.canSend !== false);
  }

  function groupsFooterText() {
    return groupsSendFilter
      ? t("aud.groupsShown", { shown: num(groupsShown().length), total: num(state.counts.groups) })
      : t("contacts.groupCount", { count: num(state.counts.groups) });
  }

  // Opens Contacts on one of its tabs (used by the Map leads page tabs).
  function showAudience(kind) {
    const next = kind === "groups" || kind === "recent" ? kind : "contacts";
    if (route === "contacts" && contactsAudience === next) return;
    contactsAudience = next;
    contactsQuery = "";
    contactsSort = { key: "name", direction: 1 };
    if (route === "contacts") { render(); autoSyncAudience(next); } else navigate("contacts");
  }

  function contacts() {
    if (!stateReceived && bridge.available) return loadingPage("nav.contacts");
    const isGroups = contactsAudience === "groups";
    const isRecent = contactsAudience === "recent";
    const total = isRecent ? state.recentChats.length : (isGroups ? state.counts.groups : state.counts.contacts);
    const list = isRecent ? state.recentChats : (isGroups ? groupsShown() : state.contacts);
    const syncKey = isRecent ? "contacts.syncRecent" : (isGroups ? "contacts.syncGroups" : "contacts.syncContacts");
    const hasAudience = state.counts.contacts > 0 || state.counts.groups > 0;
    const importButton = isRecent ? "" : `<button class="button ${hasAudience ? "secondary" : "primary"}" data-keep-label data-action="${isGroups ? "import-groups" : "import-contacts"}">${icon("upload")}${esc(t(hasAudience ? "aud.import" : "contacts.import"))}</button>`;
    const campaignButton = hasAudience && !isRecent ? `<button class="button primary" data-keep-label data-action="aud-campaign" data-kind="${isGroups ? "groups" : "contacts"}">${icon("campaigns")}${esc(t("aud.createCampaign"))}</button>` : "";
    return `<div class="page aud-page">
      ${audienceHeader(contactsAudience, "contacts.title", "contacts.subtitle", `
        <button class="button secondary" data-action="open-browser">${icon("message")}${esc(t("contacts.openWhatsApp"))}</button>
        ${importButton}${campaignButton}`)}
      <div class="toolbar aud-toolbar">
        <div class="toolbar-left">${audienceTabs(contactsAudience)}</div>
        <div class="toolbar-right">
          <label class="search-field">${icon("search")}<input id="contacts-search" type="search" value="${esc(contactsQuery)}" placeholder="${esc(t(isRecent ? "contacts.searchRecent" : isGroups ? "contacts.searchGroups" : "contacts.search"))}" autocomplete="off"></label>
          ${isGroups && total > 0 ? `<select class="cp-select aud-send-filter" id="groups-send-filter" aria-label="${esc(t("aud.sendFilter"))}">
            <option value=""${groupsSendFilter === "" ? " selected" : ""}>${esc(t("aud.send.all"))}</option>
            <option value="on"${groupsSendFilter === "on" ? " selected" : ""}>${esc(t("aud.send.on"))}</option>
            <option value="off"${groupsSendFilter === "off" ? " selected" : ""}>${esc(t("aud.send.off"))}</option>
            <option value="unknown"${groupsSendFilter === "unknown" ? " selected" : ""}>${esc(t("aud.send.unknown"))}</option>
          </select>` : ""}
          ${window.YAJES.accounts ? window.YAJES.accounts.pickerHtml("sync") : ""}<button class="button secondary small ui2-icon-btn" data-action="whatsapp-sync" aria-label="${esc(t(syncKey))}" data-tip="${esc(t(syncKey))}">${icon("refresh")}<span class="sr-only">${esc(t(syncKey))}</span></button>
          ${isRecent || total === 0 ? "" : `<details class="ui2-more">
            <summary class="button secondary small" aria-label="${esc(t("ui2.more"))}">${icon("more")}<span>${esc(t("ui2.more"))}</span></summary>
            <div class="ui2-more-menu" role="menu">
              <button class="ui2-menu-item" role="menuitem" data-action="${isGroups ? "download-group-template" : "download-template"}">${icon("file")}${esc(t("contacts.template"))}</button>
              ${isGroups ? "" : `<button class="ui2-menu-item" role="menuitem" data-action="export-contacts">${icon("download")}${esc(t("contacts.export"))}</button>`}
              ${isGroups ? "" : `<button class="ui2-menu-item" role="menuitem" data-action="paste-contacts">${icon("paste")}${esc(t("contacts.paste"))}</button>`}
              ${isGroups ? "" : `<button class="ui2-menu-item g-button" role="menuitem" data-action="google-menu" data-source="contacts" title="${esc(t("google.menuTip"))}">${GOOGLE_LOGO}Google</button>`}
              <button class="ui2-menu-item danger" role="menuitem" data-action="${isGroups ? "clear-groups" : "clear-contacts"}">${icon("trash")}${esc(t("contacts.clear"))}</button>
            </div>
          </details>`}
        </div>
      </div>
      <div class="${!isGroups && !isRecent && total > 0 && window.YAJES.contactsGrid ? "cp-page" : "table-wrap"}${total === 0 ? " aud-empty-wrap" : ""}">
        ${total === 0 ? emptyState(isRecent ? "clock" : (isGroups ? "group" : "contacts"), t(isRecent ? "contacts.recentEmptyTitle" : isGroups ? "contacts.emptyGroupsTitle" : "contacts.emptyTitle"), t(isRecent ? "contacts.recentEmptyBody" : isGroups ? "contacts.emptyGroupsBody" : "contacts.emptyBody"), isRecent ? "" : `
          <button class="button primary" data-action="whatsapp-sync">${icon("refresh")}${esc(t(syncKey))}</button>
          <button class="button secondary" data-action="open-browser">${icon("external")}${esc(t("contacts.openWhatsApp"))}</button>
          ${isGroups ? `<button class="button secondary" data-action="import-groups">${icon("upload")}${esc(t("contacts.import"))}</button>` : ""}`) + (!isGroups && !isRecent ? audienceWays() : "") : (!isGroups && !isRecent && window.YAJES.contactsGrid) ? window.YAJES.contactsGrid.html() : `
          <table>
            <thead><tr>
              <th style="width:${isGroups ? "60%" : "34%"}"><button class="th-sort ${contactsSort.key === "name" ? "active" : ""}" data-sort="name">${esc(t(isGroups ? "contacts.table.group" : "contacts.table.name"))}${contactsSort.key === "name" ? (contactsSort.direction > 0 ? " ↑" : " ↓") : ""}</button></th>
              ${isGroups ? "" : `<th style="width:36%"><button class="th-sort ${contactsSort.key === "phone" ? "active" : ""}" data-sort="phone">${esc(t("contacts.table.number"))}${contactsSort.key === "phone" ? (contactsSort.direction > 0 ? " ↑" : " ↓") : ""}</button></th>`}
              <th>${esc(t(isGroups ? "contacts.table.sendable" : isRecent ? "contacts.table.type" : "contacts.table.status"))}</th>
              ${isGroups ? "" : `<th style="width:${isRecent ? "104px" : "120px"}">${esc(t("contacts.table.action"))}</th>`}
            </tr></thead>
            <tbody id="contacts-rows">${contactsRows(list, isGroups, isRecent)}</tbody>
          </table>
          <div class="table-footer"><span id="contacts-footer">${esc(isGroups ? groupsFooterText() : t(isRecent ? "contacts.recentCount" : "contacts.count", { count: num(total) }))}</span></div>`}
      </div>
    </div>`;
  }

  function contactsRows(list, isGroups, isRecent) {
    const query = contactsQuery.trim().toLowerCase();
    const key = contactsSort.key || "name";
    const sorted = list.slice().sort((left, right) => {
      const a = String(left[key] || "").toLocaleLowerCase(locale());
      const b = String(right[key] || "").toLocaleLowerCase(locale());
      return a.localeCompare(b, locale(), { numeric: true, sensitivity: "base" }) * contactsSort.direction;
    });
    const filtered = sorted.filter((item) => {
      if (!query) return true;
      return [item.name, item.phone, item.id, item.groupId].some((value) => String(value || "").toLowerCase().includes(query));
    });
    if (!list.length) return isGroups && groupsSendFilter && state.groups.length ? `<tr><td colspan="2"><div class="empty-inline">${esc(t("common.empty"))}</div></td></tr>` : "";
    if (!filtered.length) {
      return `<tr><td colspan="${isGroups ? 2 : 4}"><div class="empty-inline">${esc(t("common.empty"))}</div></td></tr>`;
    }
    return filtered.slice(0, 1000).map((item) => {
      if (isGroups) {
        const name = item.name || t("contacts.groupUnnamed");
        return `<tr>
          <td><div class="cell-main"><span class="row-avatar">${esc((name[0] || "G").toUpperCase())}</span><span class="cell-name">${esc(name)}</span></div></td>
          <td>${item.canSend === false ? `<span class="aud-can off" data-tip="${esc(t("aud.canOffTip"))}">${icon("x")}${esc(t("aud.canOff"))}</span>` : item.canSend === true ? `<span class="aud-can on">${icon("check")}${esc(t("aud.canOn"))}</span>` : `<span class="aud-can unknown" data-tip="${esc(t("aud.canUnknownTip"))}">${icon("clock")}${esc(t("aud.canUnknown"))}</span>`}</td>
        </tr>`;
      }
      if (isRecent) {
        const name = item.name || t("contacts.unnamed");
        return `<tr>
          <td><div class="cell-main"><span class="row-avatar">${esc((name[0] || "#").toUpperCase())}</span><span class="cell-name">${esc(name)}</span></div></td>
          <td><span class="mono num" dir="ltr">${esc(formatPhone(item.phone) || "—")}</span></td>
          <td><span class="badge ${item.isGroup ? "proxy" : "default"}">${esc(item.isGroup ? t("contacts.group") : t("contacts.contact"))}</span></td>
          <td><div class="row-actions"><button class="button ghost small" data-action="recent-add" data-phone="${esc(item.phone)}" data-name="${esc(item.name || "")}">${icon("plus")}${esc(t("contacts.addContact"))}</button></div></td>
        </tr>`;
      }
      const name = item.name || t("contacts.unnamed");
      return `<tr>
        <td><div class="cell-main"><span class="row-avatar">${esc((name[0] || "#").toUpperCase())}</span><span class="cell-name">${esc(name)}</span></div></td>
        <td><span class="mono num" dir="ltr">${esc(formatPhone(item.phone) || "—")}</span></td>
        <td><span class="badge default">${icon("check")}${esc(t("contacts.ready"))}</span></td>
        <td><div class="row-actions">
          <button class="icon-button" data-action="google-follow" data-name="${esc(item.name || "")}" data-phone="${esc(item.phone || "")}" title="${esc(t("google.followTip"))}" aria-label="${esc(t("google.followTip"))}">${icon("clock")}</button>
          <button class="icon-button" data-action="contact-edit" data-row="${Number(item.rowIndex)}" title="${esc(t("contacts.edit"))}" aria-label="${esc(t("contacts.edit"))}">${icon("compose")}</button>
          <button class="icon-button" data-action="contact-delete" data-row="${Number(item.rowIndex)}" title="${esc(t("contacts.delete"))}" aria-label="${esc(t("contacts.delete"))}">${icon("trash")}</button>
        </div></td>
      </tr>`;
    }).join("");
  }

  // 1.0.28: a search box filters once the user pauses typing (ms), not on every key. cancel() drops a pending run.
  function debounce(fn, ms) {
    let timer = null;
    const run = function () {
      const args = arguments;
      clearTimeout(timer);
      timer = setTimeout(() => { timer = null; fn.apply(null, args); }, ms);
    };
    run.cancel = () => { clearTimeout(timer); timer = null; };
    return run;
  }

  function bindContactsSearch() {
    // The Maps leads count on the Audience chips comes from pages/leads.js (loaded on first need, 1.0.28).
    loadPage("leads").then(() => { if (window.YAJES.leads && typeof window.YAJES.leads.loadStats === "function") window.YAJES.leads.loadStats(); });
    if (!contactsCacheLoaded && state.counts.contacts === 0) {
      contactsCacheLoaded = true;
      bridge.send("whatsapp-sync.load-cache", {}, 120000).then((data) => {
        if (data && Number(data.added) > 0) {
          toast(t("contacts.cacheLoaded", { count: num(data.added) }), "success");
        }
      }).catch(() => { });
    }
    if (contactsAudience === "contacts" && state.counts.contacts > 0 && window.YAJES.contactsGrid) window.YAJES.contactsGrid.bind();
    const input = document.getElementById("contacts-search");
    if (!input) return;
    input.addEventListener("input", debounce(() => {
      contactsQuery = input.value;
      const isGroups = contactsAudience === "groups";
      const isRecent = contactsAudience === "recent";
      const rows = document.getElementById("contacts-rows");
      if (rows) rows.innerHTML = contactsRows(isRecent ? state.recentChats : (isGroups ? groupsShown() : state.contacts), isGroups, isRecent);
    }, 120));
    const sendFilter = document.getElementById("groups-send-filter");
    if (sendFilter) sendFilter.addEventListener("change", () => {
      groupsSendFilter = sendFilter.value;
      const rows = document.getElementById("contacts-rows");
      if (rows) rows.innerHTML = contactsRows(groupsShown(), true, false);
      const footer = document.getElementById("contacts-footer");
      if (footer) footer.textContent = groupsFooterText();
    });
  }

  function editContact(rowIndex) {
    const item = state.contacts.find((contact) => Number(contact.rowIndex) === Number(rowIndex));
    if (!item) {
      toast(t("toast.error"), "error");
      return;
    }
    const body = showModal(t("contacts.editTitle"), t("contacts.editBody"), [
      { label: t("modal.cancel") },
      { label: t("modal.save"), kind: "primary", onClick: (element) => {
        const nameInput = element.querySelector("#contact-edit-name");
        const phoneInput = element.querySelector("#contact-edit-phone");
        const name = nameInput ? nameInput.value.trim() : "";
        const phone = phoneInput ? phoneInput.value.trim() : "";
        if (!phone) {
          toast(t("contacts.phoneRequired"), "error");
          return false;
        }
        bridge.send("contact-update", { rowIndex: Number(rowIndex), name, phone }).then(() => {
          toast(t("contacts.saved"), "success");
        }).catch((error) => errorToast(error));
      } }
    ]);
    body.innerHTML = `<div class="field-grid">
      <label class="field"><span>${esc(t("contacts.table.name"))}</span><input id="contact-edit-name" type="text" maxlength="120" value="${esc(item.name || "")}"></label>
      <label class="field"><span>${esc(t("contacts.table.number"))}</span><input id="contact-edit-phone" type="text" dir="ltr" value="${esc(item.phone || "")}" spellcheck="false"></label>
    </div>`;
    const phoneInput = body.querySelector("#contact-edit-phone");
    if (phoneInput) { phoneInput.focus(); phoneInput.select(); }
  }

  function deleteContact(rowIndex) {
    const item = state.contacts.find((contact) => Number(contact.rowIndex) === Number(rowIndex));
    if (!item) {
      toast(t("toast.error"), "error");
      return;
    }
    const label = item.name || formatPhone(item.phone) || t("contacts.unnamed");
    confirmAction(t("contacts.deleteTitle"), t("contacts.deleteBody", { name: label }), t("modal.remove"), () => {
      bridge.send("contact-delete", { rowIndex: Number(rowIndex) }).then(() => {
        toast(t("contacts.deleted"), "success");
      }).catch((error) => errorToast(error));
    });
  }

  // Variations: the engine keeps five message slots per audience (save-message variant 0-4). The page shows one
  // editor; the other slots appear as small chips only when one holds text or files, or after "Add variation".
  function usedVariants(audienceName) {
    const texts = state.messages[audienceName] || blank();
    let last = 0;
    for (let i = 1; i < 5; i++) {
      const files = (state.campaign.attachments[audienceName + ":" + i] || []).length;
      if (String(texts[i] || "").trim() || files || (composerButtons[audienceName + ":" + i] || []).length) last = i;
    }
    return last + 1;
  }

  function shownVariants() {
    const opened = extraVariants[audience] || 0;
    return Math.min(5, Math.max(usedVariants(audience), opened, variant + 1));
  }

  function variationBarHtml() {
    const shown = shownVariants();
    if (shown <= 1) return "";
    const chips = [];
    for (let i = 0; i < shown; i++) {
      const label = i === 0 ? t("compose3.main") : t("compose3.variation", { n: num(i + 1) });
      const active = i === variant;
      chips.push(`<span class="cmp-var${active ? " active" : ""}"><button type="button" class="cmp-var-pick" data-variant="${i}" aria-pressed="${active}">${esc(label)}</button>${i > 0 && active ? `<button type="button" class="cmp-var-x" data-action="compose3-remove-variation" data-index="${i}" title="${esc(t("compose3.removeVariation"))}" aria-label="${esc(t("compose3.removeVariation"))}">${icon("x")}</button>` : ""}</span>`);
    }
    return `<div class="cmp-vars" role="group" aria-label="${esc(t("compose3.variations"))}">${chips.join("")}<span class="cmp-vars-hint">${esc(t("compose3.variationsHint"))}</span></div>`;
  }

  // 1.0.21: the editor card and the preview are shared by Compose and the campaign studio (campaigns).
  function composerParts(partsOptions) {
    const opts = partsOptions || {};
    const isGroups = audience === "groups";
    const texts = state.messages[audience] || blank();
    const text = texts[variant] || "";
    const count = text.length;
    const segments = Math.max(1, Math.ceil(count / 153));
    const connected = connectionKey() === "connected";
    const recipients = isGroups ? state.counts.groups : state.counts.contacts;
    const options = templateOptionsHtml();
    const canAdd = shownVariants() < 5;
    const editor = `        <section class="card cmp-editor">
          ${opts.noAudience ? `<header class="ui2-step"><span class="ui2-step-n">2</span><h2>${esc(t("ux25.composer.message"))}</h2></header>` : ""}
          <div class="cmp-top">
            ${opts.noAudience ? "" : `<div class="cmp-audience-slot" id="composer-audience-slot" data-slot="audience-picker">
              <div class="panel-tabs">
                <button class="panel-tab ${!isGroups ? "active" : ""}" data-audience="contacts">${esc(t("composer.audienceContacts"))}<span class="count">${num(state.counts.contacts)}</span></button>
                <button class="panel-tab ${isGroups ? "active" : ""}" data-audience="groups">${esc(t("composer.audienceGroups"))}<span class="count">${num(state.counts.groups)}</span></button>
              </div>
            </div>`}
            <div class="cmp-template">
              <select class="select" id="template-select" data-pk-combo aria-label="${esc(t("composer.templates"))}">
                <option value="">${esc(t("compose3.templatePick"))}</option>${options}
              </select>
              <button type="button" class="icon-button" data-action="delete-template" title="${esc(t("compose3.deleteTemplate"))}" aria-label="${esc(t("compose3.deleteTemplate"))}">${icon("trash")}</button>
              <button type="button" class="button secondary small" data-action="save-template">${icon("star")}${esc(t("compose3.saveTemplate"))}</button>
            </div>
          </div>
          ${variationBarHtml()}
          <div class="format-bar cmp-format">
            <button type="button" class="format-button" data-format="bold" title="${esc(t("compose3.bold"))}" aria-label="${esc(t("compose3.bold"))}"><strong>B</strong></button>
            <button type="button" class="format-button" data-format="italic" title="${esc(t("compose3.italic"))}" aria-label="${esc(t("compose3.italic"))}"><em>I</em></button>
            <button type="button" class="format-button" data-format="strike" title="${esc(t("compose3.strike"))}" aria-label="${esc(t("compose3.strike"))}"><s>S</s></button>
            <button type="button" class="format-button" data-format="mono" title="${esc(t("compose3.mono"))}" aria-label="${esc(t("compose3.mono"))}"><code>{ }</code></button>
            <span class="cmp-sep" aria-hidden="true"></span>
            <div class="attach-wrap">
              <button type="button" class="format-button attach-button" data-action="attach-toggle" aria-haspopup="menu" aria-expanded="false" aria-controls="attach-menu" data-tip="${esc(t("composer.attach"))}">${icon("paperclip")}<span>${esc(t("composer.attach"))}</span></button>
              <div class="attach-menu" id="attach-menu" role="menu" aria-label="${esc(t("composer.attach"))}">
                ${["image", "video", "document", "audio"].map((kind) => `<button type="button" role="menuitem" class="attach-option" data-action="attach-file" data-kind="${kind}"><span class="attach-icon kind-${kind}">${icon(attachmentIcon(kind))}</span><span class="attach-option-copy"><strong>${esc(t("composer.attachKind." + kind))}</strong><small>${esc(t("composer.attachHint." + kind))}</small></span></button>`).join("")}
              </div>
            </div>
            <div class="emoji-wrap">
              <button type="button" class="format-button emoji-button" data-action="emoji-toggle" title="${esc(t("composer.emoji"))}" aria-label="${esc(t("composer.emoji"))}">${icon("smile")}</button>
              <div class="emoji-panel" id="emoji-panel" role="menu" data-grid-nav="8" aria-label="${esc(t("composer.emoji"))}">
                ${["😊","👍","🙏","🌹","🎉","✅","🔥","💚","😍","😎","🤝","📞","📦","🚚","💳","⏰","📅","📍","🛍️","🎁","🌙","⭐","💬","📢","🚀","💡","❤️","😢","😅","🤲","🕌","☕","🍽️","🕋","🌴","💼","📊","🧾","🔔","🌸"].map((emoji) => `<button type="button" role="menuitem" class="emoji-cell" data-action="insert-emoji" data-emoji="${emoji}">${emoji}</button>`).join("")}
              </div>
            </div>
            <div class="ui2-insert-wrap">
              <button type="button" class="format-button attach-button" data-action="insert-toggle" aria-haspopup="menu" aria-expanded="false" aria-controls="insert-menu">${icon("plus")}<span>${esc(t("ui2.insert"))}</span></button>
              <div class="attach-menu ui2-insert-menu" id="insert-menu" role="menu" data-grid-nav="2" aria-label="${esc(t("ui2.insert"))}">${variableChipsHtml()}</div>
            </div>
            <button type="button" class="format-button attach-button" data-action="open-buttons" data-tip="${esc(t("composer.buttons"))}">${icon("buttons")}<span>${esc(t("composer.buttons"))}</span></button>
            <button type="button" class="format-button cmp-clear" data-action="clear-message" title="${esc(t("composer.clear"))}" aria-label="${esc(t("composer.clear"))}">${icon("trash")}</button>
          </div>
          <div class="cmp-body">
            <textarea id="composer-text" dir="auto" placeholder="${esc(t("composer.placeholder"))}">${esc(text)}</textarea>
            <div class="composer-meta"><span><span id="composer-count">${esc(t("composer.characterCount", { count: num(count), segments: num(segments) }))}</span> <span id="composer-save-state" class="subtle"></span></span>${canAdd ? `<button type="button" class="cmp-link" data-action="compose3-add-variation">${icon("plus")}${esc(t("compose3.addVariation"))}</button>` : ""}</div>
            <div class="attach-list cmp-files" id="attach-list">${attachmentListHtml()}</div>
            <div id="composer-kit"></div>
          </div>
        </section>
`;
    const side = `        <aside class="cmp-side">
          <div class="phone-shell">
            <div class="phone-top">
              <div class="phone-avatar"><img src="logo.png" alt="Yajes" width="34" height="34"></div>
              <div class="phone-title"><strong>${esc(isGroups ? t("composer.audienceGroups") : t("contacts.title"))}</strong><small>${esc(t("composer.preview"))}</small></div>
              ${icon("more")}
            </div>
            <div class="phone-canvas" id="composer-preview">
              <div class="wa-files" id="wa-files">${previewFilesHtml()}</div>
              <div class="wa-bubble" id="wa-bubble"${!text.trim() && currentAttachments().length ? " hidden" : ""}>${previewBubbleHtml(text)}</div>
            </div>
            <div class="phone-note" id="preview-note">${esc(previewNote())}</div>
          </div>
          <div class="cmp-facts">
            <span>${icon("contacts")}<strong>${esc(t("composer.recipients", { count: num(recipients) }))}</strong></span>
            <span class="cmp-conn ${connected ? "ok" : ""}">${connected ? `<span class="status-dot connected"></span>${esc(t("composer.connectionReady"))}` : `${icon("plug")}<button type="button" class="cmp-link" data-action="connect">${esc(t("composer.connectionNotReady"))}</button>`}</span>
          </div>
        </aside>`;
    return { editor, side };
  }

  function composer() {
    const parts = composerParts();
    return `<div class="page page-compose3">
      ${header("composer.title", "compose3.subtitle", `
        <button class="button secondary" data-action="ux19-test-composer" title="${esc(t("ux19.test"))}" aria-label="${esc(t("ux19.test"))}">${icon("message")}${esc(t("ux19.test"))}</button>
        <button class="button primary" data-route="campaigns">${icon("campaigns")}${esc(t("composer.openCampaign"))}</button>`)}
      <div class="cmp-grid">
${parts.editor}${parts.side}
      </div>
    </div>`;
  }

  function previewText(text) {
    if (!text.trim()) return t("composer.placeholder");
    return previewVariables(text);
  }

  // The first recipient of the open audience, so the preview fills in what that person receives.
  function previewRecipient() {
    if (audience === "groups") {
      const group = (state.groups || []).find((item) => item && String(item.name || "").trim());
      return { name: group ? String(group.name) : "", number: "", real: !!group };
    }
    const contact = (state.contacts || []).find((item) => item && String(item.phone || "").trim());
    return { name: contact ? String(contact.name || "") : "", number: contact ? String(contact.phone || "") : "", real: !!contact };
  }

  // Same rules as sending (message-variables.js mirrors MessageVariables.cs). Only details the list does not
  // hold are sampled, each in the language of its token.
  function previewVariables(text) {
    const variables = window.YAJES.messageVariables;
    const recipient = previewRecipient();
    // fill = {a|b} spintax + variables, the same as MessageVariables.Fill; with no rng the first option shows.
    return variables.fill(text, {
      name: recipient.name,
      number: recipient.number,
      params: [],
      now: new Date(),
      random: () => previewRandom,
      sample: (kind, arabic) => {
        if (kind === "City") return arabic ? "الرياض" : "Riyadh";
        if (kind === "Company") return arabic ? "مؤسسة النخبة" : "Al Nukhba Trading";
        if ((kind === "FullName" || kind === "FirstName") && !recipient.name.trim()) {
          const sampleName = arabic ? "عبد الله القحطاني" : "Abdullah Alqahtani";
          return kind === "FullName" ? sampleName : variables.firstName(sampleName);
        }
        if (kind === "Phone" && audience !== "groups" && !recipient.number) return "+966551234567";
        return undefined;
      }
    });
  }

  function previewNote() {
    const recipient = previewRecipient();
    if (!recipient.real) return t("composer.previewNote");
    const label = recipient.name.trim() || formatPhone(recipient.number);
    return t(audience === "groups" ? "composer.previewForGroup" : "composer.previewFor", { name: label });
  }

  function variableChipsHtml() {
    const variables = window.YAJES.messageVariables;
    return variables.chips(state.language).map((name) => {
      const token = "[" + name + "]";
      const example = previewVariables(token) || "-";
      return `<button type="button" role="menuitem" class="ui2-insert-item" data-action="insert-var" data-token="${esc(token)}" title="${esc(t("composer.varExample", { value: example }))}"><strong dir="ltr">${esc(token)}</strong><small dir="auto">${esc(example)}</small></button>`;
    }).join("");
  }

  function attachmentIcon(kind) {
    return kind === "image" ? "image" : kind === "video" ? "video" : kind === "audio" ? "audio" : "file";
  }

  function currentAttachments() {
    return (state.campaign.attachments[audience + ":" + variant] || []).filter(Boolean);
  }

  function fileSize(bytes) {
    const value = Number(bytes) || 0;
    const format = (amount) => new Intl.NumberFormat(locale(), { maximumFractionDigits: amount < 10 ? 1 : 0 }).format(amount);
    if (value >= 1024 * 1024) return t("composer.sizeMb", { size: format(value / 1024 / 1024) });
    return t("composer.sizeKb", { size: format(Math.max(1, value / 1024)) });
  }

  // One look for an attachment everywhere (composer list, Quick send): a real thumbnail for images, a poster tile
  // for video, a file card with name, size and type for documents and audio, and a remove button.
  function fileTypeLabel(item) {
    const fromName = String(item.name || "").split(".").pop();
    const type = String(item.type || (fromName && fromName !== item.name ? fromName : "") || "").toUpperCase();
    return type.slice(0, 5);
  }

  function attachmentCardHtml(item, options) {
    const opts = options || {};
    const missing = item.exists === false;
    const kind = item.kind || "document";
    const type = fileTypeLabel(item);
    const detail = missing ? t("composer.attachMissing") : [t("composer.attachKind." + kind), type, item.size ? fileSize(item.size) : ""].filter(Boolean).join(" · ");
    const thumb = kind === "image" && item.thumb && !missing
      ? `<img class="att-thumb-img" src="${esc(item.thumb)}" alt="" loading="lazy" decoding="async">`
      : `<span class="att-glyph">${icon(attachmentIcon(kind))}</span>${kind === "video" ? `<span class="att-play">${icon("play")}</span>` : ""}${(kind === "document" || kind === "audio") && type ? `<span class="att-ext">${esc(type)}</span>` : ""}`;
    const removeAction = opts.removeAction || "attach-remove";
    const removeLabel = opts.removeLabel || t("composer.attachRemove");
    const caption = opts.caption === false ? "" : (item.captionAllowed
      ? `<input type="text" class="attach-caption" dir="auto" maxlength="1024" data-attachment-caption="${esc(item.id)}" value="${esc(item.caption || "")}" placeholder="${esc(t("composer.captionPlaceholder"))}" aria-label="${esc(t("composer.caption"))}">`
      : (kind === "audio" ? `<small class="attach-note">${esc(t("composer.voiceNote"))}</small>` : ""));
    return `<div class="att-card kind-${esc(kind)}${missing ? " missing" : ""}">
      <div class="att-thumb kind-${esc(kind)}">${thumb}</div>
      <div class="att-copy">
        <strong title="${esc(item.name)}"><bdi dir="auto">${esc(item.name)}</bdi></strong>
        <small>${esc(detail)}</small>
        ${caption}
      </div>
      <button type="button" class="icon-button att-remove" data-action="${esc(removeAction)}" data-id="${esc(item.id)}" title="${esc(removeLabel)}" aria-label="${esc(removeLabel)}">${icon("x")}</button>
    </div>`;
  }

  function attachmentListHtml() {
    return currentAttachments().map((item) => attachmentCardHtml(item)).join("");
  }

  function previewFilesHtml() {
    return currentAttachments().map((item) => {
      const caption = item.captionAllowed && String(item.caption || "").trim() ? `<div class="wa-caption">${formatWhatsApp(previewVariables(item.caption))}</div>` : "";
      const stamp = `<time>${formatClock()} <span class="tick">✓✓</span></time>`;
      if (item.kind === "audio") {
        return `<div class="wa-bubble wa-file wa-voice"><span class="wa-file-icon">${icon("audio")}</span><span class="wa-voice-wave" aria-hidden="true"></span>${stamp}</div>`;
      }
      if (item.kind === "image" && item.thumb && item.exists !== false) {
        return `<div class="wa-bubble wa-file wa-media"><img class="wa-media-img" src="${esc(item.thumb)}" alt="${esc(item.name)}" decoding="async">${caption}${stamp}</div>`;
      }
      if (item.kind === "image" || item.kind === "video") {
        const extra = item.kind === "video" ? `<span class="wa-play">${icon("play")}</span>` : "";
        return `<div class="wa-bubble wa-file wa-media"><div class="wa-media-box kind-${esc(item.kind)}">${extra || icon(attachmentIcon(item.kind))}<span><bdi>${esc(item.name)}</bdi></span>${item.size ? `<small>${esc(fileSize(item.size))}</small>` : ""}</div>${caption}${stamp}</div>`;
      }
      const type = fileTypeLabel(item);
      return `<div class="wa-bubble wa-file"><div class="wa-doc"><span class="wa-file-icon wa-doc-ext">${type ? esc(type) : icon("file")}</span><span class="wa-doc-copy"><strong><bdi>${esc(item.name)}</bdi></strong><small>${esc([type, fileSize(item.size)].filter(Boolean).join(" · "))}</small></span></div>${caption}${stamp}</div>`;
    }).join("");
  }

  function refreshAttachmentViews() {
    const list = document.getElementById("attach-list");
    if (list) list.innerHTML = attachmentListHtml();
    updatePreviewBubble();
  }

  function setAttachments(audienceName, variantIndex, items) {
    const key = audienceName + ":" + variantIndex;
    if (Array.isArray(items) && items.length) state.campaign.attachments[key] = items;
    else delete state.campaign.attachments[key];
  }

  function attachMenu() { return document.getElementById("attach-menu"); }

  // The attachment menu is a popover layer (Esc, click outside, focus back to the button), like the emoji picker.
  function closeAttachMenu(restore) {
    const menu = attachMenu();
    if (!menu) return;
    const entry = layerStack.find((item) => item.element === menu);
    if (entry) {
      if (!restore) entry.focusBefore = null;
      entry.close("pick");
    } else if (menu.classList.contains("open")) {
      menu.classList.remove("open");
    }
  }

  function toggleAttachMenu(button) {
    const menu = attachMenu();
    const trigger = button || document.querySelector('[data-action="attach-toggle"]');
    if (!menu || !trigger) return;
    popover(trigger, menu);
  }

  function attachFile(kind) {
    closeAttachMenu(false);
    const target = { audience, variant };
    bridge.send("campaign.attach", { audience: target.audience, variant: target.variant, kind }, 30 * 60 * 1000).then((data) => {
      if (!data || data.cancelled) return;
      setAttachments(target.audience, target.variant, data.attachments);
      if (isComposeRoute() && audience === target.audience && variant === target.variant) refreshAttachmentViews();
      if (data.warning) toast(data.warning, "warning");
      else toast(t("composer.attached"), "success");
    }).catch((error) => errorToast(error));
  }

  function removeAttachment(id) {
    const target = { audience, variant };
    bridge.send("campaign.attachment-remove", { audience: target.audience, variant: target.variant, id }).then((data) => {
      setAttachments(target.audience, target.variant, data && data.attachments);
      if (isComposeRoute()) refreshAttachmentViews();
    }).catch((error) => errorToast(error));
  }

  function saveCaption(id, caption) {
    const target = { audience, variant };
    const item = (state.campaign.attachments[target.audience + ":" + target.variant] || []).find((entry) => entry.id === id);
    if (item) item.caption = caption;
    updatePreviewBubble();
    clearTimeout(captionTimers[id]);
    captionTimers[id] = setTimeout(() => {
      bridge.send("campaign.attachment-caption", { audience: target.audience, variant: target.variant, id, caption })
        .catch((error) => errorToast(error));
    }, 400);
  }

  function formatWhatsApp(text) {
    let out = esc(text);
    out = out.replace(/```([^`]+)```/g, "<code>$1</code>");
    out = out.replace(/\*([^*\n]+)\*/g, "<strong>$1</strong>");
    out = out.replace(/_([^_\n]+)_/g, "<em>$1</em>");
    out = out.replace(/~([^~\n]+)~/g, "<s>$1</s>");
    return out.replace(/\n/g, "<br>");
  }

  function composerTextarea() {
    return document.getElementById("composer-text");
  }

  function notifyComposerChanged(textarea) {
    if (!textarea) return;
    textarea.dispatchEvent(new Event("input", { bubbles: true }));
  }

  function wrapComposerSelection(kind) {
    const textarea = composerTextarea();
    if (!textarea) return;
    const markers = { bold: "*", italic: "_", strike: "~", mono: "```" };
    const marker = markers[kind];
    if (!marker) return;
    const start = textarea.selectionStart || 0;
    const end = textarea.selectionEnd || start;
    const selected = textarea.value.slice(start, end);
    const closing = marker;
    const replacement = marker + selected + closing;
    textarea.setRangeText(replacement, start, end, "end");
    if (!selected) {
      const inner = start + marker.length;
      textarea.setSelectionRange(inner, inner);
    }
    textarea.focus();
    notifyComposerChanged(textarea);
  }

  function insertComposerText(value) {
    const textarea = composerTextarea();
    if (!textarea || !value) return;
    const start = textarea.selectionStart || 0;
    const end = textarea.selectionEnd || start;
    textarea.setRangeText(value, start, end, "end");
    textarea.focus();
    notifyComposerChanged(textarea);
  }

  function openButtonsModal() {
    const key = audience + ":" + variant;
    const current = composerButtons[key] || [];
    const meta = composerButtonMeta[key] || {};
    const body = showModal(t("composer.buttonsTitle"), t("composer.buttonsBody"), [
      { label: t("modal.cancel") },
      { label: t("composer.buttonsSave"), kind: "primary", onClick: (element) => {
        // Call buttons take a phone number only, link buttons a valid web address (composer-kit.js); the dialog
        // stays open with the error under the field until every filled row is valid.
        const checked = window.YAJES.composerKit.validateButtonRows(element, 3);
        if (!checked.ok) return false;
        const buttons = checked.buttons;
        const title = (element.querySelector("#buttons-title")?.value || "").trim();
        const footer = (element.querySelector("#buttons-footer")?.value || "").trim();
        bridge.send("save-buttons", { audience, variant, title, footer, buttons }).then((data) => {
          composerButtons[key] = buttons;
          composerButtonMeta[key] = data && data.count ? { title: title.slice(0, 60), footer: footer.slice(0, 60) } : { title: "", footer: "" };
          updatePreviewBubble();
          toast(data && data.count ? t("composer.buttonsSaved", { count: num(data.count) }) : t("composer.buttonsCleared"), "success");
        }).catch((error) => errorToast(error));
      } }
    ]);
    const rows = [0, 1, 2].map((i) => {
      const existing = current[i] || {};
      const value = existing.url || existing.phone || "";
      return `<div class="field-grid" style="grid-template-columns:1.1fr .7fr 1.6fr;gap:8px;margin-bottom:8px">
        <input id="btn-text-${i}" type="text" maxlength="60" placeholder="${esc(t("composer.buttonText"))}" value="${esc(existing.text || "")}">
        <select id="btn-type-${i}" class="select"><option value="url" ${existing.type === "phone" ? "" : "selected"}>${esc(t("composer.buttonLink"))}</option><option value="phone" ${existing.type === "phone" ? "selected" : ""}>${esc(t("composer.buttonCall"))}</option></select>
        <input id="btn-value-${i}" type="text" dir="ltr" autocomplete="off" spellcheck="false" value="${esc(value)}">
      </div>`;
    }).join("");
    body.innerHTML = `<div class="field-grid" style="grid-template-columns:1fr 1fr;gap:8px;margin-bottom:10px">
      <label class="field"><span>${esc(t("composer.buttonsTitleLabel"))}</span><input id="buttons-title" type="text" maxlength="60" dir="auto" value="${esc(meta.title || "")}"></label>
      <label class="field"><span>${esc(t("composer.buttonsFooterLabel"))}</span><input id="buttons-footer" type="text" maxlength="60" dir="auto" value="${esc(meta.footer || "")}"></label>
    </div>${rows}<div class="text-xs subtle">${esc(t("composer.buttonsHint"))}</div>`;
    window.YAJES.composerKit.bindButtonRows(body, 3);
  }

  function previewBubbleHtml(text) {
    const preview = previewText(text);
    const long = preview.length > 280;
    const formatted = formatWhatsApp(preview);
    const textHtml = long && !previewExpanded ? `<div class="wa-clamp">${formatted}</div>` : formatted;
    const moreHtml = long ? `<button type="button" class="wa-more" data-action="preview-expand">${esc(t(previewExpanded ? "composer.showLess" : "composer.expand"))}</button>` : "";
    const saved = composerButtons[audience + ":" + variant] || [];
    const buttonsHtml = saved.length ? `<div class="wa-buttons">${saved.map((item) => `<span class="wa-btn">${esc(item.text)}</span>`).join("")}</div>` : "";
    // Title and footer of a button message (WhatsApp shows them above and below the text).
    const meta = saved.length ? (composerButtonMeta[audience + ":" + variant] || {}) : {};
    const titleHtml = meta.title ? `<div class="wa-title" dir="auto">${esc(meta.title)}</div>` : "";
    const footerHtml = meta.footer ? `<div class="wa-footer" dir="auto">${esc(meta.footer)}</div>` : "";
    return `${titleHtml}${textHtml}${moreHtml}${footerHtml}<time>${formatClock()} <span class="tick">✓✓</span></time>${buttonsHtml}`;
  }

  function updatePreviewBubble() {
    const bubble = document.getElementById("wa-bubble");
    if (!bubble) return;
    const textarea = document.getElementById("composer-text");
    const text = textarea ? textarea.value : ((state.messages[audience] || [])[variant] || "");
    bubble.innerHTML = previewBubbleHtml(text);
    bubble.hidden = !text.trim() && currentAttachments().length > 0;
    const files = document.getElementById("wa-files");
    if (files) files.innerHTML = previewFilesHtml();
    const note = document.getElementById("preview-note");
    if (note) note.textContent = previewNote();
  }

  function formatClock() {
    try {
      return new Intl.DateTimeFormat(locale(), { hour: "2-digit", minute: "2-digit" }).format(new Date());
    } catch (_) { return ""; }
  }

  function updateComposerPreview() {
    const textarea = document.getElementById("composer-text");
    const counter = document.getElementById("composer-count");
    if (!textarea) return;
    const text = textarea.value;
    previewExpanded = false;
    updatePreviewBubble();
    const count = text.length;
    const segments = Math.max(1, Math.ceil(count / 153));
    if (counter) counter.textContent = t("composer.characterCount", { count: num(count), segments: num(segments) });
    if (state.messages[audience]) state.messages[audience][variant] = text;
  }

  // Dropdown: my quick templates, then the template library with the interface language first.
  function templateOptionsHtml() {
    const option = (item) => `<option value="${esc(item.id)}">${esc(item.name)}</option>`;
    const mine = templates.filter((item) => !item.audience || item.audience === audience);
    const first = state.language === "ar" ? "ar" : "en";
    const own = libraryTemplates.filter((item) => item.lang === first);
    const other = libraryTemplates.filter((item) => item.lang !== first);
    if (!own.length && !other.length) return mine.map(option).join("");
    let html = mine.length ? `<optgroup label="${esc(t("composer.tplMine"))}">${mine.map(option).join("")}</optgroup>` : "";
    if (own.length) html += `<optgroup label="${esc(t("composer.tplLibrary"))}">${own.map(option).join("")}</optgroup>`;
    if (other.length) html += `<optgroup label="${esc(t("composer.tplLibraryOther"))}">${other.map(option).join("")}</optgroup>`;
    return html;
  }

  function findComposerTemplate(id) {
    return templates.find((item) => item.id === id) || libraryTemplates.find((item) => item.id === id) || null;
  }

  function loadLibraryTemplates() {
    if (Date.now() - libraryLoadedAt < 15000 || !bridge.available) return;
    libraryLoadedAt = Date.now();
    bridge.send("templates.state", {}, 20000).then((data) => {
      const rows = [].concat(Array.isArray(data && data.customs) ? data.customs : [], Array.isArray(data && data.builtins) ? data.builtins : []);
      libraryTemplates = rows.filter((item) => item && item.id && item.text).map((item) => ({
        id: "lib:" + item.id,
        name: String(item.name || ""),
        text: String(item.text || ""),
        lang: item.lang === "ar" ? "ar" : "en"
      }));
      const select = document.getElementById("template-select");
      if (!select) return;
      const value = select.value;
      select.innerHTML = `<option value="">${esc(t(route === "composer" ? "compose3.templatePick" : "composer.templateNone"))}</option>${templateOptionsHtml()}`;
      select.value = value;
    }).catch(() => { libraryLoadedAt = 0; });
  }

  function bindComposer() {
    const textarea = document.getElementById("composer-text");
    const select = document.getElementById("template-select");
    if (!textarea) return;
    loadLibraryTemplates();
    // 1.0.33: the template delete button shows only while one of your own saved templates is picked.
    const deleteButton = select && select.parentElement && select.parentElement.querySelector('[data-action="delete-template"]');
    if (deleteButton) {
      const syncDelete = () => { deleteButton.hidden = !select.value || select.value.indexOf("lib:") === 0; };
      select.addEventListener("change", syncDelete);
      syncDelete();
    }
    if (window.YAJES.composerKit) {
      // Phrase library, uniqueness hint and sample variations (composer-kit.js), filled for the preview recipient.
      window.YAJES.composerKit.mount(document.getElementById("composer-kit"), textarea, {
        context: () => {
          const recipient = previewRecipient();
          return recipient.real && recipient.name.trim() ? { name: recipient.name, number: recipient.number || "+966551234567" } : {};
        }
      });
    }
    textarea.addEventListener("input", () => {
      updateComposerPreview();
      clearTimeout(composerSaveTimer);
      const saveState = document.getElementById("composer-save-state");
      if (saveState) saveState.textContent = "…";
      composerSaveTimer = setTimeout(() => { composerSaveTimer = null; saveComposer(); }, 500);
    });
    textarea.addEventListener("keydown", (event) => {
      if ((event.ctrlKey || event.metaKey) && event.key === "Enter") {
        event.preventDefault();
        saveComposer();
        if (route !== "campaigns") navigate("campaigns");
        else { const go = document.querySelector('[data-action="launch-start"]'); if (go && !go.disabled) go.click(); }
      }
    });
    if (select) {
      select.addEventListener("change", () => {
        const found = findComposerTemplate(select.value);
        selectedTemplateId = select.value;
        if (!found) return;
        textarea.value = found.text;
        updateComposerPreview();
        saveComposer();
        logActivity("templateApplied", { name: found.name });
        toast(t("composer.templateApplied"), "success");
      });
    }
  }

  function saveComposer() {
    const textarea = document.getElementById("composer-text");
    if (!textarea) return;
    const text = textarea.value;
    if (state.messages[audience]) state.messages[audience][variant] = text;
    bridge.send("save-message", { audience: audience, variant: variant, text: text })
      .then(() => {
        const saveState = document.getElementById("composer-save-state");
        if (saveState) saveState.textContent = t("composer.saved");
      })
      .catch((error) => errorToast(error));
  }

  // UI 2.0 Send: the one screen for every send (the old "Quick message" and "New campaign" merged). Three columns
  // that fit 1366x768 with no page scroll: 1 Who (contacts / a list / groups / pasted numbers, and which WhatsApp
  // number sends), 2 Message (text, files, buttons, "+ Insert" for names and dates, variations), 3 Live preview with
  // When and the one Send button. Each column scrolls on its own when it holds more than fits.
  function campaigns() {
    if (!stateReceived && bridge.available) return loadingPage("nav.campaigns");
    const texts = state.messages[audience] || blank();
    const filled = texts.map((text, index) => ({ text, index, files: (state.campaign.attachments[audience + ":" + index] || []).length }))
      .filter((item) => item.text.trim() || item.files);
    if (launch.audience !== audience && !launch.loading) loadLaunchInfo();
    const parts = composerParts({ noAudience: true });
    const running = state.running ? `<div class="ui2-banner live" role="status"><span class="ui2-pulse"></span><strong>${esc(t("home.next.running"))}</strong><span class="spacer"></span>
          <button class="button secondary small" data-route="campaign-run" data-keep-label>${icon("gauge")}${esc(t("campaigns.openLive"))}</button></div>` : "";
    return `<div class="page ui2-send">
      ${running}
      <div class="ui2-send-grid">
        <section class="card ui2-col ui2-who" id="launch-who" aria-label="${esc(t("ui2.send.who"))}">${launchPanelHtml(launchRecipients(), filled.length, "who")}</section>
        <div class="ui2-col ui2-msg" aria-label="${esc(t("ux25.composer.message"))}">${parts.editor}</div>
        <section class="card ui2-col ui2-go" aria-label="${esc(t("ui2.send.preview"))}">
          <header class="ui2-step"><span class="ui2-step-n">3</span><h2>${esc(t("ui2.send.preview"))}</h2></header>
          ${parts.side.replace('<aside class="cmp-side">', '<div class="x21-preview ui2-preview">').replace(/<\/aside>\s*$/, "</div>")}
          <div class="launch-panel" id="launch-panel">${launchPanelHtml(launchRecipients(), filled.length, "go")}</div>
        </section>
      </div>
    </div>`;
  }

  function paceDetail(pace) {
    const minutes = (seconds) => Math.max(1, Math.round(seconds / 60));
    // Arabic nouns after 3 to 10 take the plural; the upper end of a range decides.
    const unit = (name, count) => t("pace.unit." + name + (count % 100 >= 3 && count % 100 <= 10 ? ".few" : ".one"));
    return t("pace.detail", {
      waitFrom: num(pace.waitFrom), waitTo: num(pace.waitTo), every: num(pace.pauseEvery),
      pauseFrom: num(minutes(pace.pauseFrom)), pauseTo: num(minutes(pace.pauseTo)),
      secUnit: unit("sec", pace.waitTo), minUnit: unit("min", minutes(pace.pauseTo)), msgUnit: unit("msg", pace.pauseEvery)
    });
  }

  // ----- Launch panel -----
  function pad2(value) { return String(value).padStart(2, "0"); }
  function dayValue(date) { return date.getFullYear() + "-" + pad2(date.getMonth() + 1) + "-" + pad2(date.getDate()); }

  function defaultLaunchTime() {
    const at = new Date(Date.now() + 30 * 60000);
    at.setSeconds(0, 0);
    at.setMinutes(Math.ceil(at.getMinutes() / 15) * 15);
    return at;
  }

  function resetLaunch(nextAudience) {
    const at = defaultLaunchTime();
    Object.assign(launch, { audience: nextAudience, info: null, failed: false, selected: null, rotate: true, switchEvery: 10, safeMode: false, when: "now", day: dayValue(at), time: pad2(at.getHours()) + ":" + pad2(at.getMinutes()), repeat: "once", timeZone: "", name: "", busy: false });
  }

  function loadLaunchInfo() {
    const target = audience;
    resetLaunch(target);
    launch.loading = true;
    bridge.send("campaign.launch-info", { audience: target }).then((data) => {
      if (launch.audience !== target) return;
      launch.loading = false;
      launch.info = data || {};
      const accounts = Array.isArray(launch.info.accounts) ? launch.info.accounts : [];
      const primary = accounts.find((item) => item.primary) || accounts[0];
      launch.selected = new Set(primary ? [primary.sessionId] : []);
      if (launch.info.pace) state.campaign.pace = normalizePace(launch.info.pace);
      renderLaunchPanel();
    }).catch(() => {
      if (launch.audience !== target) return;
      launch.loading = false;
      launch.failed = true;
      renderLaunchPanel();
    });
  }

  // UI 2.0: the top bar status follows the live account list too.
  window.addEventListener("yajes:accounts-changed", () => renderChrome());

  // 1.0.23: the launch panel follows the live account list (added / removed / new primary reloads it; a status
  // change only repaints it, keeping the user's choices).
  window.addEventListener("yajes:accounts-changed", (event) => {
    const list = (event.detail && event.detail.accounts) || [];
    if (!launch.info || !Array.isArray(launch.info.accounts)) return;
    const known = launch.info.accounts.map((a) => a.sessionId).sort().join(",");
    const now = list.map((a) => a.sessionId).sort().join(",");
    if (known !== now) {
      const keep = launch.selected ? Array.from(launch.selected).filter((id) => now.split(",").includes(id)) : [];
      const target = launch.audience;
      bridge.send("campaign.launch-info", { audience: target }).then((data) => {
        if (launch.audience !== target) return;
        launch.info = data || {};
        const accounts = Array.isArray(launch.info.accounts) ? launch.info.accounts : [];
        const primary = accounts.find((item) => item.primary) || accounts[0];
        launch.selected = new Set(keep.length ? keep : (primary ? [primary.sessionId] : []));
        renderLaunchPanel();
      }).catch(() => { });
    } else if (route === "campaigns") {
      renderLaunchPanel();
    }
  });

  function openLaunchPanel(nextAudience) {
    audience = nextAudience;
    variant = 0;
    if (route !== "campaigns") navigate("campaigns"); else render();
    requestAnimationFrame(() => {
      const panel = document.getElementById("launch-panel");
      if (panel) panel.scrollIntoView({ behavior: prefs.reduceMotion ? "auto" : "smooth", block: "start" });
    });
  }

  function renderLaunchPanel() {
    const panel = document.getElementById("launch-panel");
    const who = document.getElementById("launch-who");
    if (!panel || route !== "campaigns") return;
    const texts = state.messages[audience] || blank();
    const messages = texts.filter((text, index) => text.trim() || (state.campaign.attachments[audience + ":" + index] || []).length).length;
    // The paste box keeps its caret: Who is redrawn only when the box is not being typed in.
    const typing = document.activeElement && document.activeElement.id === "launch-paste";
    if (who && !typing) who.innerHTML = launchPanelHtml(launchRecipients(), messages, "who");
    else if (who) { const count = document.getElementById("launch-paste-count"); if (count) count.innerHTML = pasteCountHtml(); }
    panel.innerHTML = launchPanelHtml(launchRecipients(), messages, "go");
    ltrNumbers(panel);
  }

  // UI 2.0 Send > Who: contacts and lists (the audience picker), every group, or numbers pasted in a box. Pasted
  // numbers go with the send as recipients.text (the same as the old Quick message page) and are not added to the
  // contacts; the app counts them (numbers.parse) so the count on screen is the app's own.
  function setSendSource(value) {
    const next = value === "groups" ? "groups" : value === "paste" ? "paste" : "contacts";
    if (isComposeRoute() && composerSaveTimer) { clearTimeout(composerSaveTimer); composerSaveTimer = null; saveComposer(); }
    launch.source = next;
    const nextAudience = next === "groups" ? "groups" : "contacts";
    if (nextAudience !== audience) { audience = nextAudience; variant = 0; previewExpanded = false; }
    render();
    if (next === "paste") requestAnimationFrame(() => { const box = document.getElementById("launch-paste"); if (box) box.focus(); });
  }
  let pasteTimer = null;
  let pasteSeq = 0;
  function parsePasted() {
    const text = launch.paste;
    const seq = ++pasteSeq;
    if (!text.trim()) { launch.pasteCount = null; launch.pasteBusy = false; renderLaunchPanel(); return; }
    launch.pasteBusy = true;
    bridge.send("numbers.parse", { text, target: "send" }, 60000).then((data) => {
      if (seq !== pasteSeq) return;
      launch.pasteBusy = false;
      launch.pasteCount = data && typeof data.count === "number" ? data : { count: 0 };
      renderLaunchPanel();
    }).catch((error) => {
      if (seq !== pasteSeq) return;
      launch.pasteBusy = false;
      launch.pasteCount = null;
      renderLaunchPanel();
      errorToast(error);
    });
  }
  function pasteCountHtml() {
    if (launch.pasteBusy) return `<span class="muted">${esc(t("ux26.loading"))}</span>`;
    const parsed = launch.pasteCount;
    if (!parsed) return `<span class="muted">${esc(t("ui2.paste.hint"))}</span>`;
    const extra = [];
    if (parsed.duplicates) extra.push(t("ui2.paste.dupes", { count: num(parsed.duplicates) }));
    if (parsed.invalid) extra.push(t("ui2.paste.invalid", { count: num(parsed.invalid) }));
    return `<strong>${esc(t("ui2.paste.count", { count: num(parsed.count) }))}</strong>${extra.length ? ` <span class="muted">· ${esc(extra.join(" · "))}</span>` : ""}`;
  }
  function pasteNumbersFromClipboard() {
    bridge.send("numbers.clipboard", {}, 15000).then((data) => {
      const text = String((data && data.text) || "");
      if (!text.trim()) { toast(t("ui2.paste.empty"), "info"); return; }
      launch.paste = launch.paste.trim() ? launch.paste.replace(/\s*$/, "\n") + text : text;
      const box = document.getElementById("launch-paste");
      if (box) box.value = launch.paste;
      parsePasted();
    }).catch((error) => errorToast(error));
  }

  function launchDayOptions() {
    const options = [];
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const format = new Intl.DateTimeFormat(locale(), { weekday: "short", day: "numeric", month: "short" });
    for (let i = 0; i < 60; i++) {
      const day = new Date(today.getFullYear(), today.getMonth(), today.getDate() + i);
      const label = i === 0 ? t("launch.today") : i === 1 ? t("launch.tomorrow") : format.format(day);
      options.push({ value: dayValue(day), label });
    }
    return options;
  }

  function launchTimeOptions() {
    const options = [];
    for (let minutes = 0; minutes < 24 * 60; minutes += 15) {
      const hour = Math.floor(minutes / 60);
      const minute = minutes % 60;
      const h12 = hour % 12 === 0 ? 12 : hour % 12;
      const suffix = state.language === "ar" ? (hour < 12 ? "ص" : "م") : (hour < 12 ? "AM" : "PM");
      options.push({ value: pad2(hour) + ":" + pad2(minute), label: h12 + ":" + pad2(minute) + " " + suffix });
    }
    return options;
  }

  // Contacts: the audience picker's choice (saved lists, picked contacts or all); groups: every group; pasted: the
  // numbers the app found in the box.
  // 1.0.36: what the official send ways need from the Send screen (send-methods.js): the same audience payload a QR
  // campaign sends (picker or pasted numbers), the message versions, and whether files / buttons would be left out.
  function launchContext() {
    const picker = window.YAJES.audiencePicker;
    let recipients = null;
    if (audience !== "groups" && launch.source === "paste") recipients = { mode: "pick", lists: [], add: [], remove: [], text: launch.paste };
    else if (audience !== "groups" && picker && picker.ready()) recipients = picker.payload();
    const texts = state.messages[audience] || blank();
    const hasExtras = texts.some((text, index) => (state.campaign.attachments[audience + ":" + index] || []).length > 0) || texts.filter((text) => String(text || "").trim()).length > 1;
    return { audience, source: launch.source, count: launchRecipients(), recipients, messages: texts, hasExtras, name: launch.name.trim(), stopLine: false };
  }

  function launchRecipients() {
    if (audience !== "groups" && launch.source === "paste") return launch.pasteCount ? Number(launch.pasteCount.count) || 0 : 0;
    const picker = window.YAJES.audiencePicker;
    if (audience !== "groups" && picker && picker.ready()) return picker.count();
    return audience === "groups" ? state.counts.groups : state.counts.contacts;
  }

  function launchPanelHtml(recipients, messageCount, part) {
    const isGroups = audience === "groups";
    const source = isGroups ? "groups" : (launch.source === "paste" ? "paste" : "contacts");
    // 1.0.36: the way to send (WhatsApp Web QR / assisted / Cloud API, send-methods.js). The official ways send to
    // contacts or pasted numbers (no groups) and need no WhatsApp Web account.
    const ways = window.YAJES.sendMethods;
    const official = !!(ways && ways.isOfficial());
    const sources = [["contacts", "contacts", t("ui2.who.contacts"), num(state.counts.contacts)], ["groups", "group", t("composer.audienceGroups"), num(state.counts.groups)], ["paste", "paste", t("ui2.who.paste"), ""]];
    const whoHead = `<header class="ui2-step"><span class="ui2-step-n">1</span><h2>${esc(t("ui2.send.who"))}</h2></header>
      <div class="segmented ui2-source" role="radiogroup" aria-label="${esc(t("ui2.send.who"))}">${sources.map(([value, iconName, label, count]) => `<button type="button" role="radio" aria-checked="${source === value}" class="${source === value ? "active" : ""}" data-action="ui2-source" data-value="${value}"${official && value === "groups" ? ` disabled title="${esc(t("sm.noGroups"))}"` : ""}>${icon(iconName)}<span>${esc(label)}</span>${count ? `<span class="count">${esc(count)}</span>` : ""}</button>`).join("")}</div>`;
    const head = part === "who" ? whoHead : "";
    if (part === "go" && official) {
      const pickerGo = window.YAJES.audiencePicker;
      if (source === "contacts" && pickerGo) pickerGo.bind(null, "campaigns", () => { if (route === "campaigns") renderLaunchPanel(); });
      return `<div class="card-body">${ways.selectorHtml()}${ways.goHtml(launchContext())}</div>`;
    }
    if (launch.loading || (!launch.info && !launch.failed)) {
      return head + `<div class="card-body">${skeleton(part === "who" ? 4 : 2, { card: false, label: t("launch.loading") })}</div>`;
    }
    if (launch.failed) {
      return head + (part === "who" ? "" : `<div class="card-body"><div class="notice warning">${icon("alert")}<span>${esc(t("launch.loadFailed"))}</span></div><button type="button" class="button secondary small mt-12" data-action="launch-reload">${icon("refresh")}${esc(t("common.retry"))}</button></div>`);
    }
    const info = launch.info;
    const accounts = Array.isArray(info.accounts) ? info.accounts : [];
    const selected = launch.selected || new Set();
    const selectedCount = accounts.filter((item) => selected.has(item.sessionId)).length;
    let from = "";
    if (!accounts.length) {
      from = `<div class="notice warning">${icon("alert")}<span>${esc(t("launch.noAccounts"))}</span></div><button type="button" class="button secondary small mt-8" data-route="accounts">${icon("plus")}${esc(t("launch.addAccount"))}</button>`;
    } else if (info.multiAccount) {
      // 1.0.23: every sender with its live status, number and what it may still send today.
      const live = window.YAJES.accounts;
      // 1.0.28: search (6+ numbers) and Select all / Clear above the list (shared pickers in audience-picker.js).
      const pk = window.YAJES.pickers;
      registerLaunchPicker();
      from = `${pk ? pk.toolbar("launch-accounts", { total: accounts.length, selected: selectedCount }) : ""}<div class="launch-accounts p0-senders" role="group" aria-label="${esc(t("launch.from"))}">${accounts.map((item) => `<label class="check-row launch-account"${pk ? pk.item("launch-accounts", [item.name, item.phone, item.number].filter(Boolean).join(" "), item.sessionId) : ""}><input type="checkbox" data-launch-account="${esc(item.sessionId)}" ${selected.has(item.sessionId) ? "checked" : ""}><span dir="auto">${esc(item.name || t("launch.unnamedAccount"))}</span>${item.primary ? `<span class="badge default">${esc(t("launch.primary"))}</span>` : ""}${live ? live.statusHtml(live.find(item.id || item.sessionId) || item) : ""}</label>`).join("")}</div>${accounts.length > 1 ? `<div class="p0-note">${esc(t("acc.skipNote"))}</div>` : ""}`;
    } else {
      const primary = accounts.find((item) => item.primary) || accounts[0];
      from = `<div class="audience-row"><span>${esc(t("launch.sendsFrom"))}</span><strong dir="auto">${esc(primary.name || t("launch.unnamedAccount"))}</strong></div>`;
    }
    const later = launch.when === "later";
    const schedule = later ? `<div class="launch-schedule">
        <label class="field"><span>${esc(t("launch.day"))}</span><select class="select" id="launch-day">${launchDayOptions().map((option) => `<option value="${option.value}" ${option.value === launch.day ? "selected" : ""}>${esc(option.label)}</option>`).join("")}</select></label>
        <label class="field"><span>${esc(t("launch.time"))}</span><select class="select" id="launch-time">${launchTimeOptions().map((option) => `<option value="${option.value}" ${option.value === launch.time ? "selected" : ""}>${esc(option.label)}</option>`).join("")}</select></label>
        <label class="field"><span>${esc(t("launch.repeat"))}</span><select class="select" id="launch-repeat">${["once", "daily", "weekly"].map((value) => `<option value="${value}" ${value === launch.repeat ? "selected" : ""}>${esc(t("launch.repeat." + value))}</option>`).join("")}</select></label>
        ${window.YAJES.schedule ? window.YAJES.schedule.zoneSelectHtml("launch-zone", launch.timeZone) : ""}
      </div>
      <p class="launch-hint">${esc(t("launch.scheduleNote"))}</p>` : "";
    const rotateRow = messageCount >= 2 ? `<div class="launch-row"><span class="launch-label">${esc(t("launch.messages"))}</span>
        <div class="segmented" role="radiogroup" aria-label="${esc(t("launch.messages"))}">
          <button type="button" role="radio" aria-checked="${launch.rotate}" class="${launch.rotate ? "active" : ""}" data-action="launch-rotate" data-value="rotate">${esc(t("launch.rotate"))}</button>
          <button type="button" role="radio" aria-checked="${!launch.rotate}" class="${!launch.rotate ? "active" : ""}" data-action="launch-rotate" data-value="all">${esc(t("launch.sendAll"))}</button>
        </div></div>
        <p class="launch-hint">${esc(t(launch.rotate ? "launch.rotateHint" : "launch.sendAllHint", { count: num(messageCount) }))}</p>` : "";
    const switchRow = !isGroups && info.multiAccount && selectedCount >= 2 ? `<label class="launch-row"><span class="launch-label">${esc(t("launch.switchEvery"))}</span>
        <span class="launch-inline"><input class="select launch-number" id="launch-switch" type="number" min="1" max="1000" step="1" value="${launch.switchEvery}" inputmode="numeric" dir="ltr"><span class="muted">${esc(t("launch.messagesUnit"))}</span></span></label>` : "";
    const advSent = state.advanced || {};
    const skipSentRow = `<label class="check-row launch-skip-sent"><input type="checkbox" id="launch-skip-sent" ${advSent.skipSent !== false ? "checked" : ""}><span><strong>${esc(t("settings.skipSent"))}</strong><small>${esc(t("settings.skipSentDesc", { days: num(advSent.skipSentDays === undefined ? 14 : advSent.skipSentDays) }))}</small></span></label>`;
    const safeRow = !isGroups ? `<label class="check-row launch-safe"><input type="checkbox" id="launch-safe" ${launch.safeMode ? "checked" : ""}><span><strong>${esc(t("launch.safeMode"))}</strong><small>${esc(t("launch.safeModeHint"))}</small></span></label>` : "";
    const blocked = !recipients ? t(source === "paste" ? "ui2.paste.need" : "launch.needRecipients") : !messageCount ? t("launch.needMessage") : (!accounts.length ? t("launch.noAccounts") : (info.multiAccount && !selectedCount ? t("launch.needAccount") : (ways && ways.officialOpen() ? t("sm.qrBusyOfficial") : "")));
    const picker = window.YAJES.audiencePicker;
    if (source === "contacts" && picker) {
      picker.bind(null, "campaigns", () => { if (route === "campaigns") renderLaunchPanel(); });
      recipients = picker.ready() ? picker.count() : recipients;
    }
    if (part === "who") {
      let to = "";
      if (source === "contacts" && picker) to = picker.html();
      else if (source === "groups") to = `<p class="ui2-who-note">${icon("group")}<span>${esc(t("ui2.who.allGroups", { count: num(state.counts.groups) }))}</span></p>`;
      else if (source === "paste") to = `<label class="ui2-paste"><span class="sr-only">${esc(t("ui2.who.paste"))}</span><textarea id="launch-paste" dir="ltr" spellcheck="false" placeholder="${esc(t("ui2.paste.placeholder"))}">${esc(launch.paste)}</textarea></label>
          <div class="ui2-paste-foot"><span id="launch-paste-count" role="status">${pasteCountHtml()}</span><button type="button" class="button ghost small" data-action="ui2-paste-clipboard">${icon("paste")}${esc(t("qs.paste"))}</button></div>`;
      return head + `<div class="card-body">
        <div class="launch-section ui2-to">${to}</div>
        <div class="launch-section"><span class="launch-label">${esc(t("launch.from"))}</span>${official ? ways.fromHtml() : from}</div>
      </div>`;
    }
    return `<div class="card-body">
      ${ways ? ways.selectorHtml() : ""}
      <div class="launch-section"><span class="launch-label">${esc(t("launch.when"))}</span>
        <div class="segmented" role="radiogroup" aria-label="${esc(t("launch.when"))}">
          <button type="button" role="radio" aria-checked="${!later}" class="${!later ? "active" : ""}" data-action="launch-when" data-value="now">${icon("play")}${esc(t("launch.now"))}</button>
          <button type="button" role="radio" aria-checked="${later}" class="${later ? "active" : ""}" data-action="launch-when" data-value="later">${icon("clock")}${esc(t("launch.later"))}</button>
        </div>
        ${schedule}
      </div>
      <details class="launch-advanced"${launch.advancedOpen ? " open" : ""}>
        <summary>${icon("chevron")}${esc(t("launch.more"))}</summary>
        <div class="launch-advanced-body">
          <label class="field"><span>${esc(t("launch.name"))}</span><input type="text" id="launch-name" dir="auto" maxlength="80" value="${esc(launch.name)}" placeholder="${esc(info.defaultName || "")}"></label>
          ${rotateRow}
          ${switchRow}
          ${safeRow}
          ${skipSentRow}
        </div>
      </details>
      ${blocked && (accounts.length || blocked !== t("launch.noAccounts")) ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(blocked)}</span></div>` : ""}
      <div class="launch-go">
        <button type="button" class="button primary large" data-action="launch-start" ${blocked || launch.busy || state.running ? "disabled" : ""}>${icon(later ? "clock" : "send")}${esc(later ? t("launch.schedule") : recipients ? t("ui2.send.to", { count: num(recipients) }) : t("launch.start"))}</button>
        <button type="button" class="button secondary" data-action="ux19-test-launch" ${messageCount ? "" : "disabled"}>${icon("message")}${esc(t("ux19.testShort"))}</button>
      </div>
      ${state.running ? `<p class="launch-hint">${esc(t("launch.running"))}</p>` : ""}
    </div>`;
  }

  function startLaunch() {
    if (launch.busy || !launch.info) return;
    const later = launch.when === "later";
    const payload = {
      audience,
      name: launch.name.trim(),
      accounts: Array.from(launch.selected || []),
      rotate: launch.rotate,
      switchEvery: launch.switchEvery,
      safeMode: launch.safeMode,
      when: later ? "later" : "now",
      at: later ? launch.day + "T" + launch.time : "",
      repeat: later ? launch.repeat : "once",
      // 1.0.23: the zone the day and time are in ("" = this PC).
      timeZone: later ? launch.timeZone || "" : ""
    };
    const picker = window.YAJES.audiencePicker;
    if (audience !== "groups" && launch.source === "paste") payload.recipients = { mode: "pick", lists: [], add: [], remove: [], text: launch.paste };
    else if (audience !== "groups" && picker && picker.ready()) payload.recipients = picker.payload();
    // 1.0.19: who gets it, who is skipped and why, and how long it takes; Start is on that screen.
    if (window.YAJES.ux19) window.YAJES.ux19.review(payload, { later, at: payload.at, onStart: () => sendLaunch(payload) });
    else sendLaunch(payload);
  }

  function sendLaunch(payload) {
    if (launch.busy) return;
    launch.busy = true;
    renderLaunchPanel();
    bridge.send("campaign.start", payload).then((data) => {
      launch.busy = false;
      if (data && data.scheduled) {
        logActivity("campaignScheduled");
        const when = new Date(String(data.at || payload.at));
        const label = new Intl.DateTimeFormat(locale(), { weekday: "short", day: "numeric", month: "short", hour: "numeric", minute: "2-digit" }).format(when);
        toast(t(data.repeat === "daily" ? "launch.scheduledDaily" : data.repeat === "weekly" ? "launch.scheduledWeekly" : "launch.scheduled", { when: label }), "success");
        launch.audience = "";
        render();
      } else {
        logActivity("campaignLaunched");
        toast(t("launch.opened"), "success");
        renderLaunchPanel();
      }
    }).catch((error) => {
      launch.busy = false;
      renderLaunchPanel();
      errorToast(error);
    });
  }

  // Select all / Clear on the senders list: one state change, one redraw.
  function registerLaunchPicker() {
    if (!window.YAJES.pickers) return;
    window.YAJES.pickers.register("launch-accounts", (values, on) => {
      if (!launch.selected) launch.selected = new Set();
      values.forEach((id) => { if (on) launch.selected.add(id); else launch.selected.delete(id); });
      renderLaunchPanel();
    });
  }

  function bindLaunchInputs(event) {
    const target = event.target;
    if (!target || route !== "campaigns" || !target.closest("#launch-panel, #launch-who")) return false;
    if (target.id === "launch-paste") {
      launch.paste = target.value;
      clearTimeout(pasteTimer);
      pasteTimer = setTimeout(parsePasted, 350);
      return true;
    }
    const accountId = target.getAttribute("data-launch-account");
    if (accountId !== null) {
      if (!launch.selected) launch.selected = new Set();
      if (target.checked) launch.selected.add(accountId); else launch.selected.delete(accountId);
      renderLaunchPanel();
      const again = Array.from(document.querySelectorAll("[data-launch-account]")).find((input) => input.getAttribute("data-launch-account") === accountId);
      if (again) again.focus();
      return true;
    }
    switch (target.id) {
      case "launch-day": launch.day = target.value; return true;
      case "launch-time": launch.time = target.value; return true;
      case "launch-repeat": launch.repeat = target.value; return true;
      case "launch-zone": launch.timeZone = target.value; return true;
      case "launch-name": launch.name = target.value; return true;
      case "launch-safe": launch.safeMode = target.checked; return true;
      case "launch-skip-sent": saveSkipSent(target.checked); return true;
      case "launch-switch": {
        const value = Math.trunc(Number(String(target.value).replace(/[٠-٩]/g, (d) => "٠١٢٣٤٥٦٧٨٩".indexOf(d))));
        launch.switchEvery = Number.isFinite(value) ? Math.max(1, Math.min(1000, value)) : 10;
        return true;
      }
      default: return false;
    }
  }

  // ----- 1.0.19: Send a test to me / getting-started checklist -----
  function pickerPayload() {
    if (audience !== "groups" && launch.source === "paste" && launch.paste.trim()) return { mode: "pick", lists: [], add: [], remove: [], text: launch.paste };
    const picker = window.YAJES.audiencePicker;
    return audience !== "groups" && picker && picker.ready() ? picker.payload() : undefined;
  }

  function testComposer(element) {
    if (!window.YAJES.ux19) return;
    if (composerSaveTimer) { clearTimeout(composerSaveTimer); composerSaveTimer = null; }
    // The text is saved first; the app reads the saved message, files and buttons for the test.
    saveComposer();
    window.YAJES.ux19.test({ audience, variant, recipients: pickerPayload() }, element);
  }

  function testLaunch(element) {
    if (!window.YAJES.ux19) return;
    window.YAJES.ux19.test({ audience, variant: 0, recipients: pickerPayload() }, element);
  }

  let getStarted = null;
  let getStartedAt = 0;
  function loadGetStarted(force) {
    if (!bridge.available || (!force && Date.now() - getStartedAt < 15000)) return;
    getStartedAt = Date.now();
    bridge.send("getstarted.state", {}, 15000).then((data) => {
      const before = JSON.stringify(getStarted);
      getStarted = data || {};
      if (route === "home" && before !== JSON.stringify(getStarted)) render();
    }).catch(() => { getStartedAt = 0; });
  }

  function hideGetStarted() {
    bridge.send("getstarted.hide", { hidden: true }).then(() => {
      getStarted = Object.assign({}, getStarted, { hidden: true });
      toast(t("ux19.gs.hidden"), "success");
      if (route === "home") render();
    }).catch((error) => errorToast(error));
  }

  // ----- ux20: Tools hub grouped by job (search ranks with the palette's bilingual finder) -----
  // The catalog (id, title, summary, category) comes from ToolsHub.CatalogForWeb(); this only decides which
  // job group each tool shows under. A tool missing here falls back to its own category, so new tools still show.
  const TOOL_JOBS = [
    { id: "collect", icon: "download", tools: ["GrabGroupMembers", "GrabActiveGroupMembers", "ContactListGrabber", "GrabChatList", "PollReport", "SavedNumbers"] },
    { id: "groups", icon: "group", tools: ["AutoGroupJoiner", "GroupFinder", "GetWhatsAppGroupLinksfromweb", "GroupLinkVerify", "BulkGroupGenerator", "BulkAddGroupMembers"] },
    { id: "leads", icon: "map", tools: ["GoogleMagDataExtractor", "WebsiteEmailMobileExtractor", "SocialMediaExtractor", "GoogleContactCSVGenerator", "GoogleContactsSync"] },
    { id: "automate", icon: "bot", tools: ["WhatsAppAutoreplyBot", "AIReply", "BroadcastStudio", "Scheduler", "MessageTemplates"] },
    { id: "safety", icon: "shield", tools: ["WhatsAppNumberFilter", "WhatsAppWarmer", "WhatsAppWarmerGroup", "SafetyCenter"] }
  ];
  // Tool id -> the web page it opens (mirrors YajesForm.OpenToolSwitch); used only to load a page's script when
  // the pointer rests on its tile, so the click opens it at once. Pages still load only when they are about to open.
  const TOOL_PAGE_ROUTES = {
    GrabActiveGroupMembers: "active-members", ContactListGrabber: "save-contacts", GrabChatList: "chat-export", PollReport: "poll-results",
    AutoGroupJoiner: "group-joiner", GetWhatsAppGroupLinksfromweb: "group-links", GroupFinder: "group-finder", BulkGroupGenerator: "create-groups",
    BulkAddGroupMembers: "add-members", GroupLinkVerify: "check-links", WhatsAppAutoreplyBot: "auto-reply", WhatsAppNumberFilter: "number-checker",
    WhatsAppWarmer: "warm-up", Scheduler: "schedules", WebsiteEmailMobileExtractor: "web-contacts", SocialMediaExtractor: "social-finder",
    WhatsAppWarmerGroup: "group-warm-up", AIReply: "ai-reply", BroadcastStudio: "broadcast", SavedNumbers: "saved-numbers",
    GoogleContactsSync: "google-sync", MessageTemplates: "templates", SafetyCenter: "safety"
  };

  function toolJob(tool) {
    for (let i = 0; i < TOOL_JOBS.length; i++) if (TOOL_JOBS[i].tools.indexOf(tool.id) >= 0) return TOOL_JOBS[i].id;
    const category = String(tool.category || "").toLowerCase();
    return TOOL_JOBS.some((job) => job.id === category) ? category : "automate";
  }

  function toolJobOrder(tool) {
    const job = TOOL_JOBS.find((item) => item.id === toolJob(tool));
    const index = job ? job.tools.indexOf(tool.id) : -1;
    return index < 0 ? 99 : index;
  }

  function jobLabel(id, long) {
    const key = "ux20.tools.job." + id + (long ? ".title" : "");
    const value = t(key);
    if (value !== key) return value;
    const old = t("tools.category." + id);
    return old === "tools.category." + id ? id : old;
  }

  // Tools that match the search, best first. Uses the palette's finder (Arabic and English words, synonyms,
  // Arabic letter forms); a plain text match when it is not there.
  function searchTools(list, query) {
    const finder = window.YAJES.search;
    if (finder && typeof finder.score === "function") {
      return list.map((tool) => ({ tool, score: finder.score(query, { id: tool.id, title: toolTitle(tool), sub: toolDescription(tool), keywords: (finder.keywords ? finder.keywords("tool", tool.id, tool) : "") + " " + jobLabel(toolJob(tool), true) + " " + jobLabel(toolJob(tool)) }) }))
        .filter((entry) => entry.score > 0).sort((a, b) => b.score - a.score).map((entry) => entry.tool);
    }
    const lower = query.toLowerCase();
    return list.filter((tool) => [tool.title, tool.summary, tool.category, toolTitle(tool), toolDescription(tool), jobLabel(toolJob(tool), true)].some((value) => String(value || "").toLowerCase().includes(lower)));
  }

  function toolsVisible() {
    const query = toolQuery.trim();
    // 1.0.25: tools that now live in a section (MERGED_TOOLS) leave the grid; a search still finds them.
    let list = query ? state.tools.slice() : state.tools.filter((tool) => !MERGED_TOOLS[tool.id]);
    if (toolFavoritesOnly) list = state.tools.filter((tool) => favorites.indexOf(tool.id) >= 0);
    if (toolCategory !== "all") list = list.filter((tool) => toolJob(tool) === toolCategory);
    if (query) list = searchTools(list, query);
    else list.sort((a, b) => toolJobOrder(a) - toolJobOrder(b));
    return list;
  }

  function tools() {
    const query = toolQuery.trim();
    const all = state.tools.filter((tool) => !MERGED_TOOLS[tool.id]);
    const moved = state.tools.filter((tool) => MERGED_TOOLS[tool.id]);
    if (!TOOL_JOBS.some((job) => job.id === toolCategory) && toolCategory !== "all") toolCategory = "all";
    const list = toolsVisible();
    const jobs = TOOL_JOBS.map((job) => Object.assign({}, job, { items: all.filter((tool) => toolJob(tool) === job.id).sort((a, b) => toolJobOrder(a) - toolJobOrder(b)) })).filter((job) => job.items.length);
    const recent = recentTools.map(toolById).filter(Boolean).slice(0, 4);
    const favoritesList = state.tools.filter((tool) => favorites.indexOf(tool.id) >= 0);
    const movedRow = !query && moved.length ? `<div class="ux25-moved" role="note"><span class="ux25-moved-label">${icon("info")}${esc(t("ux25.tools.moved"))}</span>${moved.map((tool) => `<button type="button" class="recent-chip" data-tool-id="${esc(tool.id)}" data-tip="${esc(t("ux25.tools.movedTip", { section: t("ux25.screen." + MERGED_TOOLS[tool.id]) }))}">${icon(categoryIcon(tool.category, tool.id))}<span>${esc(toolTitle(tool))}</span><small>${esc(t("ux25.screen." + MERGED_TOOLS[tool.id]))}</small></button>`).join("")}</div>` : "";
    const grouped = !toolFavoritesOnly && toolCategory === "all" && !query;
    const chip = (id, label, count) => `<button type="button" class="category-chip ${!toolFavoritesOnly && toolCategory === id ? "active" : ""}" data-category="${id}" aria-pressed="${!toolFavoritesOnly && toolCategory === id}">${esc(label)}<span class="tools20-chip-count">${esc(num(count))}</span></button>`;
    const strip = (label, iconName, items, kind) => items.length ? `<div class="tools20-strip ${kind}"><span class="tools20-strip-label">${icon(iconName)}${esc(label)}</span><div class="recent-tools">${items.map((tool) => `<button type="button" class="recent-chip" data-tool-id="${esc(tool.id)}">${icon(categoryIcon(tool.category, tool.id))}<span>${esc(toolTitle(tool))}</span></button>`).join("")}</div></div>` : "";

    // 1.0.21: one grid of icon tiles (five per row), filtered by the chips and the search; favorites and recent on top.
    let body;
    if (!all.length) {
      body = emptyState("tools", t("ux20.tools.noneTitle"), t("ux20.tools.noneBody"), "");
    } else if (toolFavoritesOnly && !favoritesList.length) {
      body = emptyState("star", t("tools.emptyTitle"), t("tools.favoritesEmpty"), `<button class="button primary" data-action="toggle-favorites">${esc(t("tools.all"))}</button>`);
    } else if (!list.length) {
      body = emptyState("search", t("tools.emptyTitle"), query ? t("ux20.tools.noMatch", { query: query }) : t("tools.emptyBody"),
        `${query ? `<button class="button secondary" data-action="tools-clear-search">${icon("x")}${esc(t("ux20.tools.clearSearch"))}</button>` : ""}${toolCategory !== "all" || toolFavoritesOnly ? `<button class="button primary" data-action="tools-show-all">${esc(t("tools.all"))}</button>` : ""}`);
    } else {
      body = `<div class="x21-tool-grid" role="list">${list.map((tool, index) => toolTile(tool, !!query && index === 0)).join("")}</div>`;
    }

    return `<div class="page tools20 x21-tools">
      <h1 class="sr-only">${esc(t("tools.title"))}</h1>
      <div class="x21-tools-bar">
        <label class="search-field tools20-search">${icon("search")}<input id="tool-search" type="search" value="${esc(toolQuery)}" placeholder="${esc(t("x21.tools.search"))}" aria-label="${esc(t("tools.search"))}" autocomplete="off" spellcheck="false"><kbd aria-hidden="true">/</kbd></label>
        <div class="tool-categories" role="group" aria-label="${esc(t("ux20.tools.filterLabel"))}">
          ${chip("all", t("tools.category.all"), all.length)}
          ${jobs.map((job) => chip(job.id, jobLabel(job.id), job.items.length)).join("")}
          <button type="button" class="category-chip ${toolFavoritesOnly ? "active" : ""}" data-action="toggle-favorites" aria-pressed="${toolFavoritesOnly}">${icon("star")}${esc(t("tools.favorites"))}${favoritesList.length ? `<span class="tools20-chip-count">${esc(num(favoritesList.length))}</span>` : ""}</button>
        </div>
      </div>
      ${body}
      ${grouped ? movedRow : ""}
    </div>`;
  }

  function toolShortTitle(tool) {
    const key = "x21.tool." + tool.id;
    const value = t(key);
    return value === key ? toolTitle(tool) : value;
  }

  function toolTile(tool, first) {
    const favorite = favorites.indexOf(tool.id) >= 0;
    const title = toolTitle(tool);
    const job = toolJob(tool);
    return `<div class="tool-row x21-tool ${first ? "first-match" : ""}" data-job="${job}" role="listitem" data-tip="${esc(toolDescription(tool))}">
      <span class="tool-tile">${icon(categoryIcon(tool.category, tool.id))}</span>
      <span class="x21-tool-name">${esc(toolShortTitle(tool))}</span>
      <button type="button" class="favorite-button ${favorite ? "active" : ""}" data-favorite="${esc(tool.id)}" title="${esc(favorite ? t("ux20.tools.unstar") : t("ux20.tools.star"))}" aria-label="${esc((favorite ? t("ux20.tools.unstar") : t("ux20.tools.star")) + ": " + title)}" aria-pressed="${favorite}">${icon("star")}</button>
      <button type="button" class="tool-card-open" data-tool-id="${esc(tool.id)}" data-tool-route="${esc(TOOL_PAGE_ROUTES[tool.id] || "")}" aria-label="${esc(t("tools.open") + " " + title)}"></button>
    </div>`;
  }

  function emptyState(iconName, title, body, actions) {
    return `<div class="empty-state">
      <div class="empty-icon">${icon(iconName)}</div>
      <h3>${esc(title)}</h3>
      <p>${esc(body)}</p>
      <div class="header-actions">${actions || ""}</div>
    </div>`;
  }

  function accounts() {
    ccLoad(false);
    const list = accountsCache || [];
    const conn = connectionCopy();
    const key = connectionKey();
    const connected = key === "connected";
    const rows = list.map((account) => {
      const name = account.name || account.sessionName || "—";
      // Skip the Arabic article so "المبيعات" shows م, not ا.
      const letter = Array.from(name.trim().replace(/^ال(?=\S{2,})/, ""))[0] || "?";
      return `<div class="account-card">
        <div class="account-avatar">${esc(letter.toUpperCase())}</div>
        <div class="account-copy"><strong><span class="truncate">${esc(name)}</span>${account.isDefault ? `<span class="badge default">${esc(t("accounts.default"))}</span>` : ""}</strong>${account.proxy ? `<small>${esc(t("accounts.proxy"))}: <bdi dir="ltr">${esc(account.proxy)}</bdi></small>` : ""}</div>
        <span class="cc-chips">${ccAccountChips(account, true)}</span>
        <div class="account-actions">
          ${window.YAJES.accounts && window.YAJES.accounts.connectButtonHtml ? window.YAJES.accounts.connectButtonHtml(account) : ""}
          ${account.isDefault ? "" : `<button class="icon-button" data-action="set-default-account" data-account-id="${esc(account.id || "")}" title="${esc(t("accounts.setDefault"))}" aria-label="${esc(t("accounts.setDefault"))}">${icon("star")}</button>`}
          <button class="icon-button" data-action="account-proxy" data-account-session="${esc(account.sessionId || "")}" data-account-name="${esc(name)}" title="${esc(t("accounts.proxyTitle"))}" aria-label="${esc(t("accounts.proxyTitle"))}">${icon("server")}</button>
          <button class="icon-button" data-action="open-account" data-account-session="${esc(account.sessionId || "")}" title="${esc(t("accounts.openSession"))}" aria-label="${esc(t("accounts.openSession"))}">${icon("external")}</button>
          ${account.isDefault ? "" : `<button class="icon-button danger" data-action="delete-account" data-account-session="${esc(account.sessionId || "")}" data-account-name="${esc(name)}" title="${esc(t("accounts.delete"))}" aria-label="${esc(t("accounts.delete"))}">${icon("trash")}</button>`}
        </div>
      </div>`;
    }).join("");
    const body = loadingAccounts && !list.length
      ? skeleton(3)
      : list.length
        ? `<div class="account-list">${rows}</div>`
        : `<div class="card">${emptyState("accounts", t("accounts.empty"), t("accounts.emptyBody"), `<button class="button primary" data-action="add-account">${icon("plus")}${esc(t("accounts.add"))}</button>`)}</div>`;
    return `<div class="page narrow">
      ${header("accounts.title", "accounts.subtitle", list.length ? `<button class="button primary" data-action="add-account">${icon("plus")}${esc(t("accounts.add"))}</button>` : "")}
      <div class="health-strip ${key}">
        <div class="account-avatar">${icon(connected ? "check" : "wifi")}</div>
        <div class="account-copy"><strong>${esc(conn.title)}</strong><small>${esc(conn.sub)}</small></div>
        ${connected
          ? `<button class="button secondary small" data-action="open-browser">${icon("external")}${esc(t("contacts.openWhatsApp"))}</button>`
          : `<button class="button secondary small" data-action="connect">${icon("qr")}${esc(t("home.quick.connect"))}</button>`}
      </div>
      <div class="section-heading"><h2>${esc(t("accounts.list"))}${list.length ? tip(t("accounts.intro")) : ""}</h2>${list.length ? ccChip("muted", "", list.length === 1 ? t("cc.accounts.one") : t("cc.accounts.count", { count: num(list.length) })) : ""}${window.YAJES.accounts && window.YAJES.accounts.connectAllHtml ? window.YAJES.accounts.connectAllHtml() : ""}</div>
      ${body}
    </div>`;
  }

  function contactCsv() {
    const rows = contactCsvState.rows;
    if (!rows.length) {
      return `<div class="page">
        ${header("contactCsv.title", "contactCsv.subtitle", "")}
        <div class="card">${emptyState("upload", t("contactCsv.empty"), t("contactCsv.emptyBody"), `<button class="button primary" data-action="contact-csv-upload">${icon("upload")}${esc(t("contactCsv.upload"))}</button><button class="button secondary" data-action="contact-csv-paste">${icon("paste")}${esc(t("contactCsv.paste"))}</button>`)}</div>
      </div>`;
    }
    const named = rows.filter((row) => row.name && row.name.trim()).length;
    const missing = rows.length - named;
    const source = contactCsvState.fileName
      ? t("contactCsv.fileLoaded", { name: contactCsvState.fileName })
      : (contactCsvState.source === "paste" ? t("contactCsv.pastedSource") : t("contactCsv.notLoaded"));
    return `<div class="page">
      ${header("contactCsv.title", "contactCsv.subtitle", `
        <button class="button secondary" data-action="contact-csv-paste">${icon("paste")}${esc(t("contactCsv.paste"))}</button>
        <button class="button secondary" data-action="contact-csv-upload">${icon("upload")}${esc(t("contactCsv.upload"))}</button>`)}
      <div class="card pad mb-16 csv-file">
        <div class="csv-file-main">${icon("folder")}<div><div class="csv-file-name"><bdi>${esc(source)}</bdi></div>
          <div class="csv-file-hint">${esc(contactCsvState.truncated ? t("contactCsv.truncated", { count: num(rows.length) }) : t("contactCsv.uploadHint"))}</div></div></div>
        <div class="csv-facts">
          <span>${esc(t("contactCsv.factNumbers"))} <strong>${num(rows.length)}</strong></span>
          <span>${esc(t("contactCsv.factNamed"))} <strong>${num(named)}</strong></span>
          ${missing ? `<span class="warn">${esc(t("contactCsv.factMissing"))} <strong>${num(missing)}</strong></span>
          <button class="button secondary small" data-action="contact-csv-generate">${icon("spark")}${esc(t("contactCsv.generate"))}</button>` : ""}
        </div>
      </div>
      <div class="toolbar">
        <div class="toolbar-left"><label class="search-field">${icon("search")}<input id="contact-csv-search" type="search" value="${esc(contactCsvState.query)}" placeholder="${esc(t("contactCsv.search"))}" autocomplete="off"></label></div>
        <div class="toolbar-right">
          <button class="icon-button danger" data-action="contact-csv-clear" title="${esc(t("contactCsv.clear"))}" aria-label="${esc(t("contactCsv.clear"))}">${icon("trash")}</button>
          <button class="button primary" data-action="contact-csv-export">${icon("download")}${esc(t("contactCsv.export"))}</button>
        </div>
      </div>
      <div id="contact-csv-results">${contactCsvResults()}</div>
    </div>`;
  }

  function contactCsvFiltered() {
    const query = contactCsvState.query.trim().toLowerCase();
    return contactCsvState.rows.map((row, index) => ({ row, index })).filter(({ row }) => {
      if (!query) return true;
      return String(row.number || "").toLowerCase().includes(query) || String(row.name || "").toLowerCase().includes(query);
    });
  }

  function contactCsvResults() {
    const filtered = contactCsvFiltered();
    if (!filtered.length) {
      return `<div class="card">${emptyState("search", t("contactCsv.noMatch"), t("contactCsv.noMatchBody"), window.YAJES.pickers ? window.YAJES.pickers.clearSearchButton("contact-csv-search") : "")}</div>`;
    }
    const pages = Math.max(1, Math.ceil(filtered.length / CONTACT_CSV_PAGE_SIZE));
    const page = Math.min(Math.max(0, contactCsvState.page), pages - 1);
    contactCsvState.page = page;
    const start = page * CONTACT_CSV_PAGE_SIZE;
    const slice = filtered.slice(start, start + CONTACT_CSV_PAGE_SIZE);
    const body = slice.map(({ row, index }) => `<tr>
      <td class="muted">${num(index + 1)}</td>
      <td><bdi class="mono num" dir="ltr">${esc(window.YAJES.pasteNumbers ? window.YAJES.pasteNumbers.format(row.number) : row.number)}</bdi></td>
      <td>${row.name ? `<bdi>${esc(row.name)}</bdi>` : `<span class="csv-name-missing">${esc(t("contactCsv.noName"))}</span>`}</td>
      <td class="csv-row-actions"><button class="icon-button" data-action="contact-csv-rename" data-row-index="${index}" data-row-name="${esc(row.name || "")}" title="${esc(t("contactCsv.rename"))}" aria-label="${esc(t("contactCsv.rename"))}">${icon("compose")}</button></td>
    </tr>`).join("");
    return `<div class="table-wrap">
      <table>
        <colgroup><col style="width:64px"><col style="width:34%"><col><col style="width:64px"></colgroup>
        <thead><tr><th>${esc(t("contactCsv.index"))}</th><th>${esc(t("contactCsv.number"))}</th><th>${esc(t("contactCsv.name"))}</th><th></th></tr></thead>
        <tbody>${body}</tbody>
      </table>
      <div class="table-footer">
        <span>${esc(t("contactCsv.showing", { from: num(start + 1), to: num(start + slice.length), total: num(filtered.length) }))}</span>
        <div class="pager">
          <button class="button ghost small" data-action="contact-csv-page" data-page="${page - 1}" ${page <= 0 ? "disabled" : ""}>${esc(t("contactCsv.prev"))}</button>
          <span class="text-xs subtle">${esc(t("contactCsv.page", { page: num(page + 1), pages: num(pages) }))}</span>
          <button class="button ghost small" data-action="contact-csv-page" data-page="${page + 1}" ${page >= pages - 1 ? "disabled" : ""}>${esc(t("contactCsv.next"))}</button>
        </div>
      </div>
    </div>`;
  }

  function refreshContactCsvResults() {
    const host = document.getElementById("contact-csv-results");
    if (!host) {
      if (route === "contact-csv") render();
      return;
    }
    host.innerHTML = contactCsvResults();
  }

  function applyContactCsvSnapshot(data) {
    if (!data) return;
    contactCsvState.rows = Array.isArray(data.rows) ? data.rows : [];
    contactCsvState.fileName = data.fileName || "";
    contactCsvState.filePath = data.filePath || "";
    contactCsvState.source = data.source || "";
    contactCsvState.skipped = Number(data.skipped) || 0;
    contactCsvState.truncated = !!data.truncated;
    contactCsvState.loaded = true;
    contactCsvState.page = 0;
    if (route === "contact-csv") render();
  }

  function loadContactCsv() {
    if (contactCsvState.loading) return;
    contactCsvState.loading = true;
    bridge.send("contacts-file-state", {}).then((data) => {
      contactCsvState.loading = false;
      applyContactCsvSnapshot(data);
    }).catch((error) => {
      contactCsvState.loading = false;
      contactCsvState.loaded = true;
      errorToast(error);
      if (route === "contact-csv") render();
    });
  }

  function uploadContactCsv() {
    bridge.send("contacts-file-pick", {}, 600000).then((data) => {
      if (!data || data.cancelled) return;
      applyContactCsvSnapshot(data);
      toast(t("contactCsv.loadedToast", { count: num(contactCsvState.rows.length) }), "success");
      if (contactCsvState.skipped) toast(t("contactCsv.skipped", { count: num(contactCsvState.skipped) }), "info");
      if (contactCsvState.truncated) toast(t("contactCsv.truncated", { count: num(contactCsvState.rows.length) }), "warning");
    }).catch((error) => errorToast(error));
  }

  function openContactCsvGenerate() {
    if (!contactCsvState.rows.length) {
      toast(t("contactCsv.emptyExport"), "warning");
      return;
    }
    if (!contactCsvState.rows.some((row) => !row.name || !row.name.trim())) {
      toast(t("contactCsv.allNamed"), "info");
      return;
    }
    const body = showModal(t("contactCsv.modalTitle"), t("contactCsv.modalBody"), [
      { label: t("modal.cancel") },
      { label: t("contactCsv.generateNow"), kind: "primary", onClick: (element) => {
        const prefix = element.querySelector("#csv-prefix");
        const increment = element.querySelector("#csv-increment");
        const suffix = element.querySelector("#csv-suffix");
        bridge.send("contacts-file-generate", {
          prefix: prefix ? prefix.value : "",
          increment: increment ? Number(increment.value) || 1 : 1,
          suffix: suffix ? suffix.value : ""
        }).then((data) => {
          applyContactCsvSnapshot(data.snapshot || data);
          toast(t("contactCsv.generatedToast", { count: num(data.generated || 0) }), "success");
        }).catch((error) => errorToast(error));
      } }
    ]);
    body.innerHTML = `<div class="field-grid">
      <label class="field"><span>${esc(t("contactCsv.prefix"))}</span><input id="csv-prefix" type="text" value="${esc(t("contactCsv.defaultPrefix"))}" maxlength="60" autocomplete="off"></label>
      <label class="field"><span>${esc(t("contactCsv.increment"))}</span><input id="csv-increment" type="number" value="1" min="1" max="100000" step="1"></label>
      <label class="field" style="grid-column:1/-1"><span>${esc(t("contactCsv.suffix"))}</span><input id="csv-suffix" type="text" value="" maxlength="60" autocomplete="off"></label>
    </div>`;
    const input = document.getElementById("csv-prefix");
    if (input) { input.focus(); input.select(); }
  }

  function openContactCsvPaste() {
    window.YAJES.pasteNumbers.open({
      title: t("contactCsv.pasteTitle"),
      body: t("contactCsv.pasteBody"),
      target: "contacts-file",
      commit: (text) => bridge.send("contacts-file-paste", { text }, 120000),
      done: (data) => applyContactCsvSnapshot(data.snapshot || {})
    });
  }

  function renameContactCsv(element) {
    const index = Number(element.getAttribute("data-row-index"));
    const current = element.getAttribute("data-row-name") || "";
    promptAction(t("contactCsv.renameTitle"), t("contactCsv.nameLabel"), current, (value) => {
      bridge.send("contacts-file-rename", { index: index, name: value }).then((data) => {
        applyContactCsvSnapshot(data);
        toast(t("contactCsv.renamed"), "success");
      }).catch((error) => errorToast(error));
    });
  }

  function exportContactCsv() {
    if (!contactCsvState.rows.length) {
      toast(t("contactCsv.emptyExport"), "warning");
      return;
    }
    if (!contactCsvState.rows.some((row) => row.name && row.name.trim())) {
      toast(t("contactCsv.needNames"), "warning");
      return;
    }
    bridge.send("contacts-file-export", {}).then((data) => {
      if (!data || data.cancelled || !data.path) return;
      logActivity("exportContacts", { value: data.path });
      toast(t("contactCsv.exportedToast", { count: num(data.exported), path: data.path }), "success");
      if (data.skipped) toast(t("contactCsv.exportSkipped", { count: num(data.skipped) }), "warning");
    }).catch((error) => errorToast(error));
  }

  function clearContactCsv() {
    if (!contactCsvState.rows.length) return;
    confirmAction(t("contactCsv.clearTitle"), t("contactCsv.clearBody"), t("modal.remove"), () => {
      bridge.send("contacts-file-clear", {}).then((data) => {
        applyContactCsvSnapshot(data);
        toast(t("contactCsv.cleared"), "success");
      }).catch((error) => errorToast(error));
    });
  }

  function groupMembers() {
    const connected = connectionKey() === "connected";
    const busy = groupMembersState.loading || groupMembersState.extracting;
    const selectedCount = groupMembersState.selected.size;
    let body;
    if (groupMembersState.extracting) {
      body = `<div class="card pad gm-loading">${icon("refresh")}<div><strong>${esc(t("groupMembers.extracting"))}</strong><p>${esc(t("groupMembers.extractingBody"))}</p></div></div>`;
    } else if (groupMembersState.result) {
      body = groupMembersResult();
    } else if (groupMembersState.loading) {
      body = `<div class="card pad gm-loading">${icon("refresh")}<div><strong>${esc(t("groupMembers.loading"))}</strong><p>${esc(t("groupMembers.loadingBody"))}</p></div></div>`;
    } else if (groupMembersState.groups.length) {
      const filtered = groupMembersFiltered();
      const allSelected = filtered.length > 0 && filtered.every((group) => groupMembersState.selected.has(group.id));
      body = `<div class="toolbar">
        <div class="toolbar-left"><label class="search-field">${icon("search")}<input id="gm-search" type="search" value="${esc(groupMembersState.query)}" placeholder="${esc(t("groupMembers.search"))}" autocomplete="off"></label></div>
        <div class="toolbar-right">
          <button class="button ghost small" data-action="group-members-select-all">${esc(t(allSelected ? "groupMembers.selectNone" : "groupMembers.selectAll"))}</button>
          <span class="text-xs subtle" id="gm-selected-count">${esc(t("groupMembers.selected", { count: num(selectedCount) }))}</span>
          <button class="button primary" data-action="group-members-extract" ${selectedCount ? "" : "disabled"}>${icon("download")}${esc(t("groupMembers.extract"))}</button>
        </div>
      </div>
      <div class="card gm-list" id="gm-list">${groupMembersRows()}</div>`;
    } else {
      body = `<div class="card">${emptyState("contacts", t("groupMembers.noGroups"), t("groupMembers.noGroupsBody"), "")}</div>`;
    }
    return `<div class="page">
      ${header("groupMembers.title", "groupMembers.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("groupMembers.back"))}</button>
        <button class="button secondary" data-action="group-members-open">${icon("qr")}${esc(t("groupMembers.open"))}</button>
        <span class="notice" style="padding:6px 9px;border:0;background:${connected ? "var(--success-soft)" : "var(--surface-soft)"};color:${connected ? "var(--success)" : "var(--muted)"}">${icon(connected ? "check" : "plug")}${esc(connected ? t("groupMembers.connected") : t("groupMembers.notConnected"))}</span>`)}
      <div class="gm-steps">
        <div class="card pad">
          <div class="gm-step-head"><span class="gm-step">1</span><div><h2>${esc(t("groupMembers.connectTitle"))}</h2><p>${esc(t("groupMembers.connectBody"))}</p></div></div>
          <div class="gm-status ${connected ? "ok" : "warn"}">${icon(connected ? "check" : "wifi")}<span>${esc(connected ? t("groupMembers.connected") : t("groupMembers.notConnected"))}</span></div>
        </div>
        <div class="card pad">
          <div class="gm-step-head"><span class="gm-step">2</span><div><h2>${esc(t("groupMembers.chooseTitle"))}</h2><p>${esc(t("groupMembers.chooseBody"))}</p></div></div>
          <div class="gm-actions">
            <button class="button secondary" data-action="group-members-load" data-mode="group" ${busy || !connected ? "disabled" : ""}>${icon("contacts")}${esc(t("groupMembers.loadGroups"))}</button>
            <button class="button secondary" data-action="group-members-load" data-mode="community" ${busy || !connected ? "disabled" : ""}>${icon("accounts")}${esc(t("groupMembers.loadCommunities"))}</button>
          </div>
        </div>
      </div>
      ${body}
    </div>`;
  }

  function groupMembersFiltered() {
    const query = groupMembersState.query.trim().toLowerCase();
    return groupMembersState.groups.filter((group) => {
      if (!query) return true;
      return String(group.name || "").toLowerCase().includes(query) || String(group.id || "").toLowerCase().includes(query);
    });
  }

  function groupMembersRows() {
    const rows = groupMembersFiltered();
    if (!rows.length) {
      return `<div class="empty-inline">${esc(t("groupMembers.noMatch"))}</div>`;
    }
    return rows.map((group) => `<label class="gm-row">
      <input type="checkbox" data-group-id="${esc(group.id)}" ${groupMembersState.selected.has(group.id) ? "checked" : ""}>
      <span class="gm-row-name">${esc(group.name || t("contacts.groupUnnamed"))}</span>
    </label>`).join("");
  }

  function groupMembersResult() {
    const result = groupMembersState.result;
    const members = Array.isArray(result.members) ? result.members : [];
    const errors = Array.isArray(result.errors) ? result.errors : [];
    const rows = members.map((member) => `<tr><td class="mono">${esc(member.number)}</td><td>${esc(member.country || "—")}</td></tr>`).join("");
    return `<div class="stat-grid" style="grid-template-columns:repeat(3,minmax(0,1fr))">
      <div class="stat"><div class="stat-top"><span>${esc(t("groupMembers.groups"))}</span><span class="stat-icon">${icon("contacts")}</span></div><div class="stat-value">${num(result.groups)}</div><div class="stat-foot">${esc(t("groupMembers.groupsFoot"))}</div></div>
      <div class="stat"><div class="stat-top"><span>${esc(t("groupMembers.members"))}</span><span class="stat-icon">${icon("accounts")}</span></div><div class="stat-value">${num(result.count)}</div><div class="stat-foot">${esc(t("groupMembers.membersFoot"))}</div></div>
      <div class="stat"><div class="stat-top"><span>${esc(t("groupMembers.duplicates"))}</span><span class="stat-icon">${icon("alert")}</span></div><div class="stat-value">${num(result.duplicates)}</div><div class="stat-foot">${esc(t("groupMembers.duplicatesFoot"))}</div></div>
    </div>
    <div class="section-head" style="margin-top:0">
      <div><h2>${esc(t("groupMembers.resultTitle"))}</h2><p>${esc(t("groupMembers.resultBody", { groups: num(result.groups), count: num(result.count) }))}</p></div>
      <div class="toolbar-right">
        <button class="button primary" data-action="group-members-save">${icon("download")}${esc(t("groupMembers.save"))}</button>
        <button class="button secondary" data-action="group-members-reset">${icon("refresh")}${esc(t("groupMembers.startOver"))}</button>
      </div>
    </div>
    ${members.length ? `<div class="table-wrap"><table>
      <thead><tr><th>${esc(t("groupMembers.number"))}</th><th style="width:28%">${esc(t("groupMembers.country"))}</th></tr></thead>
      <tbody>${rows}</tbody>
    </table></div>` : ""}
    ${result.count > members.length ? `<p class="paste-hint">${esc(t("groupMembers.showing", { count: num(members.length) }))}</p>` : ""}
    ${errors.length ? `<div class="card pad gm-errors"><strong>${esc(t("groupMembers.errors", { count: num(errors.length) }))}</strong><ul>${errors.map((error) => `<li>${esc(error.group)}: ${esc(error.message)}</li>`).join("")}</ul></div>` : ""}`;
  }

  function refreshGroupMembersList() {
    const host = document.getElementById("gm-list");
    if (host) host.innerHTML = groupMembersRows();
  }

  function updateGroupMembersSelection() {
    const count = groupMembersState.selected.size;
    const label = document.getElementById("gm-selected-count");
    if (label) label.textContent = t("groupMembers.selected", { count: num(count) });
    const extract = document.querySelector("[data-action='group-members-extract']");
    if (extract) extract.disabled = count === 0;
  }

  function loadGroupMembers(mode) {
    if (groupMembersState.loading || groupMembersState.extracting) return;
    groupMembersState.loading = true;
    groupMembersState.mode = mode;
    groupMembersState.groups = [];
    groupMembersState.selected.clear();
    groupMembersState.result = null;
    groupMembersState.query = "";
    render();
    bridge.send("group-members-list", { type: mode }, 180000).then((data) => {
      groupMembersState.groups = Array.isArray(data.groups) ? data.groups : [];
      groupMembersState.selected.clear();
      toast(t(mode === "community" ? "groupMembers.loadedCommunities" : "groupMembers.loadedGroups", { count: num(groupMembersState.groups.length) }), groupMembersState.groups.length ? "success" : "info");
    }).catch((error) => errorToast(error)).finally(() => {
      groupMembersState.loading = false;
      render();
    });
  }

  function extractGroupMembers() {
    const ids = Array.from(groupMembersState.selected);
    if (!ids.length) {
      toast(t("groupMembers.selectFirst"), "warning");
      return;
    }
    groupMembersState.extracting = true;
    render();
    bridge.send("group-members-extract", { ids: ids }, 900000).then((data) => {
      groupMembersState.result = {
        groups: Number(data.groups) || 0,
        count: Number(data.count) || 0,
        duplicates: Number(data.duplicates) || 0,
        members: Array.isArray(data.members) ? data.members : [],
        errors: Array.isArray(data.errors) ? data.errors : []
      };
      toast(t("groupMembers.extracted", { count: num(groupMembersState.result.count) }), groupMembersState.result.count ? "success" : "info");
    }).catch((error) => errorToast(error)).finally(() => {
      groupMembersState.extracting = false;
      render();
    });
  }

  function saveGroupMembers() {
    if (!groupMembersState.result || !groupMembersState.result.count) {
      toast(t("groupMembers.saveEmpty"), "warning");
      return;
    }
    bridge.send("group-members-save", {}, 900000).then((data) => {
      if (!data || data.cancelled || !data.path) return;
      toast(t("groupMembers.saved", { count: num(data.exported), path: data.path }), "success");
      logActivity("groupMembersSaved", { value: data.path });
    }).catch((error) => errorToast(error));
  }

  function resetGroupMembers() {
    groupMembersState.mode = "";
    groupMembersState.groups = [];
    groupMembersState.selected.clear();
    groupMembersState.query = "";
    groupMembersState.result = null;
    render();
  }

  function activityRowFull(entry) {
    return `<div class="log-row"><span class="log-time">${esc(formatDay(entry.ts))} · ${esc(formatTime(entry.ts))}</span><span class="log-copy">${esc(activityText(entry))}</span><span class="log-kind">${esc(activityKindLabel(entry.kind))}</span></div>`;
  }

  function activityKindLabel(kind) {
    const entry = ACTIVITY_TEXT[kind];
    if (entry) return entry[state.language] || entry.en;
    return String(kind || "").replace(/([a-z0-9])([A-Z])/g, "$1 $2").replace(/^./, (character) => character.toUpperCase());
  }

  function activityText(entry) {
    const base = ACTIVITY_TEXT[entry.kind] ? ACTIVITY_TEXT[entry.kind][state.language] || ACTIVITY_TEXT[entry.kind].en : entry.kind;
    const extra = entry.value || entry.name || "";
    return extra ? base + " · " + extra : base;
  }

  function activitySummary() {
    const cutoff = Date.now() - 30 * 24 * 60 * 60 * 1000;
    const counts = {};
    let total = 0;
    activity.forEach((entry) => {
      if ((Number(entry.ts) || 0) < cutoff) return;
      const kind = entry.kind || "other";
      counts[kind] = (counts[kind] || 0) + 1;
      total += 1;
    });
    const kinds = Object.keys(counts).sort((left, right) => counts[right] - counts[left]);
    if (!kinds.length) return `<div class="empty-inline">${esc(t("reports.noActivity"))}</div>`;
    return kinds.map((kind) => `<div class="audience-row"><span>${esc(activityKindLabel(kind))}</span><strong>${num(counts[kind])}</strong></div>`).join("")
      + `<div class="audience-row"><span>${esc(t("reports.total"))}</span><strong>${num(total)}</strong></div>`;
  }

  function exportActivityCsv() {
    if (!activity.length) {
      toast(t("reports.exportEmpty"), "warning");
      return;
    }
    const rows = [[t("reports.csvDate"), t("reports.csvTime"), t("reports.csvAction"), t("reports.csvDetails")]].concat(activity.map((entry) => {
      const date = new Date(Number(entry.ts) || Date.now());
      return [
        date.toISOString().slice(0, 10),
        date.toISOString().slice(11, 19),
        activityKindLabel(entry.kind),
        entry.value || entry.name || ""
      ];
    }));
    const csv = rows.map((row) => row.map((cell) => `"${String(cell == null ? "" : cell).replace(/"/g, '""')}"`).join(",")).join("\r\n");
    const blob = new Blob(["\ufeff" + csv], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = "yajes-activity-" + new Date().toISOString().slice(0, 10) + ".csv";
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
    toast(t("reports.exported"), "success");
  }

  function reportStatusLabel(status) {
    const key = "broadcast.status." + String(status || "idle").toLowerCase();
    const label = t(key);
    return label === key ? t("reports.statusUnknown") : label;
  }

  function reportCampaignRow(campaign) {
    const status = String(campaign.status || "idle").toLowerCase();
    const badge = status === "error" ? "danger" : status === "running" || status === "done" ? "default" : "proxy";
    return `<div class="account-card">
      <div class="account-avatar">${icon("campaigns")}</div>
      <div class="account-copy">
        <strong>${esc(campaign.name || t("reports.unnamedCampaign"))}</strong>
        <small>${esc(t("reports.sent"))}: ${num(campaign.sent)} · ${esc(t("reports.failed"))}: ${num(campaign.failed)} · ${esc(t("reports.skipped"))}: ${num(campaign.skipped)}</small>
      </div>
      <span class="badge ${badge}">${esc(reportStatusLabel(status))}</span>
      <div class="account-actions"><button class="icon-button" data-action="google-sheets-campaign" data-id="${esc(campaign.id)}" title="${esc(t("google.sheetsTip"))}" aria-label="${esc(t("google.sheetsTip"))}">${icon("layers")}</button><button class="button secondary small" data-action="save-broadcast-report" data-id="${esc(campaign.id)}">${icon("download")}${esc(t("reports.saveReport"))}</button></div>
    </div>`;
  }

  // Block list (Settings > Sending): numbers that never get a message. Replaces the old Settings window's block list.
  let blockList = null;
  let blockListLoading = false;

  function loadBlockList(force) {
    if ((blockList && !force) || blockListLoading) return;
    blockListLoading = true;
    bridge.send("blocklist.get", {}).then((data) => {
      blockList = Array.isArray(data && data.numbers) ? data.numbers : [];
    }).catch(() => {
      blockList = [];
    }).finally(() => {
      blockListLoading = false;
      if (route === "settings" && settingsTab === "sending") render();
    });
  }

  function saveBlockList() {
    const box = document.getElementById("blocklist-numbers");
    if (!box) return;
    const numbers = box.value.split(/[\s,;]+/).map((n) => latinDigits(n).replace(/[^0-9]/g, "")).filter((n) => n.length >= 5);
    const unique = Array.from(new Set(numbers));
    bridge.send("blocklist.save", { numbers: unique }).then((data) => {
      blockList = Array.isArray(data && data.numbers) ? data.numbers : unique;
      render();
      toast(t("rel14.blockSaved", { count: blockList.length }), "success");
    }).catch((error) => errorToast(error));
  }

  function blockListCard() {
    loadBlockList();
    const count = blockList ? blockList.length : 0;
    const body = blockList === null
      ? skeleton(3, { card: false, label: t("reports.loading") })
      : `<label class="field"><span>${esc(t("rel14.blockNumbers"))}</span><textarea id="blocklist-numbers" class="blocklist-box" rows="6" dir="ltr" spellcheck="false" placeholder="9665XXXXXXXX">${esc(blockList.join("\n"))}</textarea></label>
        <div class="flex items-center gap-8 mt-12"><button type="button" class="button primary small" data-action="blocklist-save">${icon("check")}${esc(t("common.save"))}</button><span class="text-sm muted">${esc(t("rel14.blockCount", { count }))}</span></div>`;
    return settingsCard(t("rel14.blockTitle"), t("rel14.blockDesc"), body);
  }

  // Campaigns left unfinished by a crash, power cut or restart (crash-safe sending queue). Shown on Home and on the
  // campaign page; "Resume" continues with the numbers not sent yet and never sends to a number twice.
  function resumeSummary(c) {
    let text = t("rel14.resumeSummary", { sent: num(c.sent || 0), total: num(c.total || 0), left: num(c.left || 0) });
    if (c.interrupted > 0) text += t("rel14.resumeSep") + t("rel14.resumeInterrupted", { count: num(c.interrupted) });
    return text;
  }

  function resumeCardsHtml() {
    const list = Array.isArray(state.interrupted) ? state.interrupted : [];
    if (!list.length) return "";
    return `<section class="card resume-card"><div class="card-header"><div><h2>${esc(t("rel14.resumeTitle"))}</h2><p>${esc(t("rel14.resumeBody"))}</p></div></div><div class="card-body">${list.map((c) => `<div class="resume-row">
        <div class="resume-copy"><strong dir="auto">${esc(c.name || t("reports.unnamedCampaign"))}</strong><small>${c.paused ? esc(t("run.hold.paused")) + " · " : ""}${esc(t(c.kind === "groups" ? "run.kind.groups" : "run.kind.contacts"))} · ${esc(resumeSummary(c))}${c.at ? " · " + esc(formatDate(c.at, "auto")) : ""}</small></div>
        <div class="resume-actions"><button type="button" class="button primary small" data-action="queue-resume" data-id="${esc(c.id)}" data-keep-primary>${icon("play")}${esc(t("rel14.resume"))}</button><button type="button" class="button ghost small" data-action="queue-discard" data-id="${esc(c.id)}">${esc(t("rel14.discard"))}</button></div>
      </div>`).join("")}</div></section>`;
  }

  function resumeQueued(id) {
    if (!id) return;
    bridge.send("send-queue.resume", { id }).then(() => {
      toast(t("rel14.resumed"), "success");
      navigate("campaign-run");
    }).catch((error) => errorToast(error));
  }

  function discardQueued(id) {
    if (!id) return;
    confirmAction(t("rel14.discardTitle"), t("rel14.discardBody"), t("rel14.discard"), () => {
      bridge.send("send-queue.discard", { id }).then(() => {
        state.interrupted = (state.interrupted || []).filter((c) => c.id !== id);
        render();
      }).catch((error) => errorToast(error));
    });
  }

  function loadReportsCampaigns(force) {
    if ((reportsCampaignsLoaded && !force) || reportsCampaignsLoading) return;
    reportsCampaignsLoading = true;
    reportsCampaignsAt = Date.now();
    bridge.send("broadcast.state", {}, 15000).then((data) => {
      reportsCampaigns = Array.isArray(data && data.campaigns) ? data.campaigns : [];
    }).catch(() => {
      reportsCampaigns = [];
    }).finally(() => {
      reportsCampaignsLoading = false;
      reportsCampaignsLoaded = true;
      if ((route === "settings" && (settingsTab === "activity" || settingsTab === "advanced")) || route === "home") render();
    });
  }

  function maybeAutoCheckUpdates() {
    if (updateAutoChecked) return;
    updateAutoChecked = true;
    setTimeout(() => checkForUpdates(true), 4000);
  }

  // thenInstall (1.0.21 "Update now"): when a newer version is found, the install dialog opens right away.
  function checkForUpdates(auto, thenInstall) {
    if (updateCheckInFlight) return;
    updateCheckInFlight = true;
    if (!auto && route === "settings" && settingsTab === "about") render();
    bridge.send("updates.check", {}, 60000).then((data) => {
      updateInfo = data || null;
      if (data && data.available && thenInstall) installUpdate();
      else if (data && data.available) toast(t("settings.updateAvailable").replace("{version}", data.latest || ""), "info");
      else if (!auto) toast(data && data.store ? t("settings.updateStore") : data && data.configured === false ? t("settings.updateNotConfigured") : t("settings.upToDate"), data && data.configured === false ? "info" : "success");
    }).catch((error) => {
      if (!auto) errorToast(error, "settings.updateFailed");
    }).finally(() => {
      updateCheckInFlight = false;
      renderChrome();
      if (route === "settings" && settingsTab === "about") render();
    });
  }

  function installUpdate() {
    if (!updateInfo || !updateInfo.available || !updateInfo.url) return;
    // Asked here, in the app's own dialog: the app closes, installs the update and reopens.
    showModal(t("settings.updateConfirmTitle", { version: updateInfo.latest || "" }), t("settings.updateConfirmBody"), [
      { label: t("common.cancel"), kind: "ghost" },
      { label: t("settings.updateConfirmAction"), kind: "primary", onClick: () => { startUpdateDownload(); } }
    ]);
  }

  function startUpdateDownload() {
    toast(t("settings.updateDownloading"), "info");
    bridge.send("updates.install", { url: updateInfo.url, sha256: updateInfo.sha256, version: updateInfo.latest }, 600000).then(() => {
      toast(t("settings.updateStarted"), "success");
    }).catch((error) => errorToast(error, "settings.updateFailed"));
  }

  function saveBroadcastReport(id) {
    if (!id) return;
    bridge.send("broadcast.export-report", { id: id }, 600000).then((data) => {
      if (data && data.saved && data.path) toast(t("reports.reportSaved", { path: data.path }), "success");
    }).catch((error) => errorToast(error));
  }

  // ----- Google (Settings › Integrations, Contacts, Leads, Calendar, Sheets) -----
  const GOOGLE_LOGO = '<svg class="g-logo" viewBox="0 0 48 48" aria-hidden="true"><path fill="#EA4335" d="M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z"/><path fill="#4285F4" d="M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z"/><path fill="#FBBC05" d="M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z"/><path fill="#34A853" d="M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z"/></svg>';
  let google = { available: true, connected: false, needsReconnect: false, connecting: false, email: "", name: "", contacts: false, calendar: false, sheets: false, privacyUrl: "" };
  let googleLoaded = false;
  let googleReview = false;
  let googleBusyModal = null;

  function betaBadge() {
    return `<span class="badge beta">${esc(t("google.beta"))}</span>`;
  }

  function setGoogleStatus(next) {
    if (!next || typeof next !== "object") return;
    google = Object.assign({}, google, next);
    googleLoaded = true;
    if (google.connected) googleReview = false;
    if (route === "settings" && (settingsTab === "integrations" || settingsTab === "overview")) render();
  }

  function loadGoogleStatus() {
    bridge.send("google.status", {}, 15000).then(setGoogleStatus).catch(() => { googleLoaded = true; });
  }

  function handleGoogleEvent(message) {
    if (message.status) setGoogleStatus(message.status);
    if (message.consent) googleConsentStep(message.consent.feature === "calendar" ? "calendar" : "contacts");
    if (message.progress && googleBusyModal) {
      const line = document.getElementById("google-progress");
      if (line) line.textContent = t("google.progress", { done: num(message.progress.done), total: num(message.progress.total) });
    }
  }

  function googleCard() {
    const g = google;
    let status = t("google.statusOff");
    let action = `<button class="button primary" data-action="google-connect">${GOOGLE_LOGO}${esc(t("google.connect"))}</button>`;
    let chip = "";
    if (g.available === false) {
      status = t("google.statusUnavailable");
      action = "";
    } else if (g.connecting) {
      status = t("google.statusWaiting");
      action = `<button class="button secondary" disabled>${esc(t("google.waiting"))}</button><button class="button ghost" data-action="google-cancel">${esc(t("modal.cancel"))}</button>`;
    } else if (g.needsReconnect) {
      status = t("google.statusExpired");
      chip = `<span class="badge danger">${esc(t("google.chipExpired"))}</span>`;
      action = `<button class="button primary" data-action="google-connect">${GOOGLE_LOGO}${esc(t("google.reconnect"))}</button>`;
    } else if (g.connected) {
      status = g.email ? t("google.statusOn", { email: g.email }) : t("google.statusOnNoEmail");
      chip = `<span class="badge default">${icon("check")}${esc(t("google.chipOn"))}</span>`;
      action = "";
    }
    // 1.0.18: a feature not allowed yet is asked for the first time it is used (not an error any more).
    const later = g.incremental !== false;
    const feature = (key, ok, iconName) => `<div class="g-feature${g.connected && ok ? " on" : ""}">
        <span class="g-feature-icon">${icon(g.connected ? (ok ? "check" : (later ? iconName : "alert")) : iconName)}</span>
        <span class="g-feature-copy"><strong>${esc(t("google.f." + key))}</strong><small>${esc(t(g.connected && !ok ? (later ? "google.f.later" : "google.f.missing") : "google.f." + key + "Desc"))}</small></span>
      </div>`;
    const notice = (g.needsReconnect
      ? `<div class="notice warning mt-12">${icon("alert")}<span>${esc(t("google.expiredNote"))}</span></div>`
      : googleReview && !g.connected
        ? `<div class="notice mt-12">${icon("info")}<span>${esc(t("google.review"))}</span></div>`
        : "")
      // 1.0.18: Google shows "Google hasn't verified this app" until it finishes its review; say so before the user meets it.
      + (g.available !== false ? `<div class="notice mt-12 g-unverified">${icon("info")}<span>${esc(t("google.unverifiedNote"))}</span></div>` : "");
    return `<section class="card settings-card google-card">
      <div class="card-body">
        <div class="g-head">
          <span class="g-mark">${GOOGLE_LOGO}</span>
          <div class="g-copy"><strong>${esc(t("google.menu.title"))} ${betaBadge()} ${chip}</strong><small>${esc(status)}</small></div>
          ${action ? `<div class="g-action">${action}</div>` : ""}
        </div>
        ${notice}
        <div class="g-features">
          ${feature("contacts", g.contacts || g.contactsRead, "contacts")}
          ${feature("calendar", g.calendar, "calendar")}
          ${feature("sheets", g.sheets, "layers")}
        </div>
        <div class="g-foot">
          <span class="spacer"></span>
          <button class="text-link" data-action="google-privacy">${esc(t("google.privacy"))}</button>
          ${g.connected || g.needsReconnect ? `<button class="button ghost small danger-text" data-action="google-disconnect">${esc(t("google.disconnect"))}</button>` : ""}
        </div>
      </div>
    </section>`;
  }

  function googleConnect() {
    if (google.connecting) return;
    google.connecting = true;
    googleReview = false;
    if (route === "settings") render();
    toast(t("google.openingBrowser"), "info");
    bridge.send("google.connect", {}, 330000).then((data) => {
      google.connecting = false;
      if (data && data.status) setGoogleStatus(data.status);
      if (data && data.connected) {
        toast(t("google.connected"), "success");
        logActivity("googleConnected");
      } else if (data && data.review) {
        googleReview = true;
        if (route !== "settings" || settingsTab !== "integrations") toast(t("google.review"), "info");
      }
      if (route === "settings") render();
    }).catch((error) => {
      google.connecting = false;
      if (route === "settings") render();
      errorToast(error);
    });
  }

  function googleDisconnect() {
    confirmAction(t("google.disconnectTitle"), t("google.disconnectBody"), t("google.disconnect"), () => {
      bridge.send("google.disconnect", {}, 30000).then((data) => {
        if (data && data.status) setGoogleStatus(data.status);
        toast(t("google.disconnected"), "success");
      }).catch((error) => errorToast(error));
    });
  }

  function openIntegrations() {
    settingsTab = "integrations";
    if (route === "settings") render();
    else navigate("settings");
  }

  // Returns true when Google is ready; otherwise explains and offers to connect.
  function googleReady() {
    if (google.connected) return true;
    showModal(t(google.needsReconnect ? "google.needReconnectTitle" : "google.needTitle"), t(google.needsReconnect ? "google.expiredNote" : "google.needBody"), [
      { label: t("modal.cancel") },
      { label: t(google.needsReconnect ? "google.reconnect" : "google.openIntegrations"), kind: "primary", onClick: () => { openIntegrations(); } }
    ]);
    return false;
  }

  function googleBusy(title) {
    const body = showModal(title, t("google.busyBody"), []);
    body.innerHTML = `<div class="g-busy"><span class="spinner" aria-hidden="true"></span><span id="google-progress">${esc(t("google.working"))}</span></div>`;
    googleBusyModal = body;
    modalLayer.onclick = null;
  }

  // 1.0.18: Contacts and Calendar are asked from Google the first time they are used. While Google's page is open in
  // the browser, the busy dialog (or a toast when there is none) says what to allow, and that Google's "not verified"
  // screen is expected for now.
  function googleConsentStep(feature) {
    const text = t("google.consentStep", { feature: t("google.f." + feature) });
    if (!googleBusyModal) {
      toast(text, "info");
      return;
    }
    googleBusyModal.innerHTML = `<div class="g-busy"><span class="spinner" aria-hidden="true"></span><span id="google-progress">${esc(text)}</span></div>
      <div class="notice mt-12 g-unverified">${icon("info")}<span>${esc(t("google.unverifiedNote"))}</span></div>
      <div class="modal-actions"><button type="button" class="button ghost" id="google-consent-cancel">${esc(t("modal.cancel"))}</button></div>`;
    const cancel = document.getElementById("google-consent-cancel");
    if (cancel) cancel.addEventListener("click", () => { bridge.send("google.cancel", {}).catch(() => { }); });
  }

  function googleBusyDone() {
    if (googleBusyModal) {
      googleBusyModal = null;
      closeModal();
    }
  }

  function leadsJobId() {
    return window.YAJES.leads && window.YAJES.leads.jobId ? window.YAJES.leads.jobId() : "";
  }

  function leadsQuery() {
    return window.YAJES.leads ? window.YAJES.leads.query() : "";
  }

  function openGoogleMenu(source) {
    if (!googleReady()) return;
    const rows = source === "leads"
      ? [["google-save", "contacts", "google.menu.saveLeads", "google.menu.saveLeadsDesc"], ["google-sheets", "layers", "google.menu.sheets", "google.menu.sheetsLeadsDesc"]]
      : [["google-save", "contacts", "google.menu.save", "google.menu.saveDesc"], ["google-import", "download", "google.menu.import", "google.menu.importDesc"], ["google-sheets", "layers", "google.menu.sheets", "google.menu.sheetsDesc"]];
    const body = showModal(t("google.menu.title"), google.email ? t("google.menu.account", { email: google.email }) : "", [{ label: t("modal.cancel") }]);
    body.innerHTML = `<div class="g-menu">${rows.map(([action, iconName, title, desc]) => `<button class="quick-row" data-g-menu="${action}"><span class="quick-icon">${icon(iconName)}</span><span class="quick-copy"><span class="row-title">${esc(t(title))}</span><span class="row-sub">${esc(t(desc))}</span></span>${icon("chevron", "chevron")}</button>`).join("")}</div>`;
    body.querySelectorAll("[data-g-menu]").forEach((button) => button.addEventListener("click", () => {
      const action = button.getAttribute("data-g-menu");
      closeModal();
      if (action === "google-save") googleSaveContacts(source);
      else if (action === "google-import") googleImportContacts();
      else googleExportSheet(source);
    }));
  }

  function googleSaveContacts(source) {
    if (!googleReady()) return;
    googleBusy(t("google.savingTitle"));
    bridge.send("google.contacts-save", { source: source, q: source === "leads" ? leadsQuery() : "", jobId: source === "leads" ? leadsJobId() : "" }, 900000).then((data) => {
      googleBusyDone();
      logActivity("googleContactsSaved");
      const line = (key, value, tone) => Number(value) > 0 || key === "added" ? `<div class="g-sum-row${tone ? " " + tone : ""}"><span>${esc(t("google.sum." + key))}</span><strong>${num(value)}</strong></div>` : "";
      const body = showModal(t(Number(data.added) > 0 ? "google.sum.title" : "google.sum.titleNone"), t("google.sum.label", { label: data.label || "Yajes Plus" }), [
        { label: t("google.openContacts"), onClick: () => { bridge.send("google.open", { url: data.url || "https://contacts.google.com/" }).catch(() => { }); } },
        { label: t("google.done"), kind: "primary" }
      ]);
      body.innerHTML = `<div class="g-summary">
        ${line("added", data.added, "good")}${line("already", data.already)}${line("duplicates", data.duplicates)}${line("noNumber", data.noNumber)}${line("failed", data.failed, "bad")}
      </div>`;
    }).catch((error) => {
      googleBusyDone();
      errorToast(error);
    });
  }

  function googleImportContacts() {
    if (!googleReady()) return;
    googleBusy(t("google.importingTitle"));
    bridge.send("google.contacts-import", {}, 600000).then((data) => {
      googleBusyDone();
      logActivity("googleContactsImported");
      if (Number(data.added) > 0) toast(t("google.imported", { count: num(data.added) }), "success");
      else toast(t(Number(data.found) > 0 ? "google.importedNone" : "google.importedEmpty"), "info");
    }).catch((error) => {
      googleBusyDone();
      errorToast(error);
    });
  }

  function googleExportSheet(source, id) {
    if (!googleReady()) return;
    googleBusy(t("google.sheetTitle"));
    bridge.send("google.sheets-export", { source: source, q: source === "leads" ? leadsQuery() : "", jobId: source === "leads" ? leadsJobId() : "", id: id || "" }, 900000).then((data) => {
      googleBusyDone();
      logActivity("googleSheetExported");
      toast(t("google.sheetDone", { count: num(data.rows || 0) }), "success");
    }).catch((error) => {
      googleBusyDone();
      errorToast(error);
    });
  }

  function isoDate(date) {
    const pad = (value) => String(value).padStart(2, "0");
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
  }

  function openFollowUp(name, phone) {
    if (!googleReady()) return;
    const who = name || formatPhone(phone) || phone;
    const tomorrow = new Date(Date.now() + 86400000);
    const body = showModal(t("google.followTitle"), t("google.followBody", { name: who }), [
      { label: t("modal.cancel") },
      { label: t("google.followSave"), kind: "primary", onClick: (element) => {
        const value = (id) => { const input = element.querySelector("#" + id); return input ? input.value.trim() : ""; };
        const date = value("follow-date");
        const time = value("follow-time");
        if (!date || !time) {
          toast(t("google.followMissing"), "error");
          return false;
        }
        bridge.send("google.followup", { name: name || "", phone: phone || "", date, time, note: value("follow-note") }, 330000).then(() => {
          logActivity("googleFollowUp");
          toast(t("google.followDone"), "success");
        }).catch((error) => errorToast(error));
      } }
    ]);
    body.innerHTML = `<div class="field-grid">
        <label class="field"><span>${esc(t("google.followDate"))}</span><input id="follow-date" type="date" value="${isoDate(tomorrow)}" min="${isoDate(new Date())}"></label>
        <label class="field"><span>${esc(t("google.followTime"))}</span><input id="follow-time" type="time" value="10:00"></label>
      </div>
      <label class="field mt-12"><span>${esc(t("google.followNote"))}</span><textarea id="follow-note" rows="3" maxlength="500" dir="auto" placeholder="${esc(t("google.followNoteHint"))}"></textarea></label>`;
  }

  function settingRow(title, desc, control, extraClass) {
    const keep = /\bkeep-desc\b/.test(extraClass || "");
    return `<div class="setting-row${extraClass ? " " + extraClass : ""}"><div class="setting-copy"><strong>${esc(title)}${keep ? "" : tip(desc)}</strong>${keep && desc ? `<small>${esc(desc)}</small>` : ""}</div><div class="setting-control">${control}</div></div>`;
  }

  function settingsCard(title, desc, rows, actions) {
    const head = title ? `<div class="card-header"><div><h2>${esc(title)}${tip(desc)}</h2></div>${actions ? `<div class="card-actions">${actions}</div>` : ""}</div>` : "";
    return `<section class="card settings-card">${head}<div class="card-body">${rows}</div></section>`;
  }

  function switchControl(id, checked, label) {
    return `<label class="switch"><input id="${id}" type="checkbox" ${checked ? "checked" : ""} aria-label="${esc(label)}"><span></span></label>`;
  }

  // ----- UX 2.0: Control center (Settings › Control center, and the health chips on Accounts) -----
  // One screen for accounts, safety and setup. Everything shown comes from the app: the connection the app already
  // tracks (WaReadiness, through state.connection), list-accounts, warm-up.accounts (which account windows are open),
  // safety.state, google.status and updates.check. Every switch here is the same switch (same id, same
  // saved key) as on its own tab, so nothing is saved twice or in a new place.
  const cc = { loading: false, loaded: false, at: 0, safety: null, open: null, busy: false };

  function ccShown() {
    return route === "accounts";
  }

  function ccRender() {
    if (ccShown()) render();
  }

  function ccLoad(force) {
    if (cc.loading || (!force && cc.loaded && Date.now() - cc.at < 15000)) return;
    cc.loading = true;
    // Deferred: this runs while a page is being drawn, and loadAccounts draws on its own.
    setTimeout(() => {
      if (accountsCache === null && !loadingAccounts) loadAccounts();
      if (route === "settings" && !googleLoaded) loadGoogleStatus();
    }, 0);
    const quiet = (promise) => promise.then((data) => data || null, () => null);
    const wantSafety = route === "settings";
    Promise.all([
      wantSafety ? quiet(bridge.send("safety.state", {}, 15000)) : Promise.resolve(cc.safety),
      quiet(bridge.send("warm-up.accounts", {}, 15000))
    ]).then((results) => {
      if (results[0]) cc.safety = results[0];
      if (results[1] && Array.isArray(results[1].accounts)) {
        cc.open = {};
        results[1].accounts.forEach((item) => { if (item && item.sessionId) cc.open[item.sessionId] = !!item.open; });
      }
      cc.loaded = true;
      cc.at = Date.now();
    }).finally(() => {
      cc.loading = false;
      ccRender();
    });
  }

  function ccChip(kind, iconName, text) {
    return `<span class="cc-chip ${kind || ""}">${iconName ? icon(iconName) : ""}<span>${esc(text)}</span></span>`;
  }

  // Health of one account: the default account is the one the app watches (connected / QR / connecting / offline);
  // for every account, whether its WhatsApp window is open now (the same "open" the warm-up page shows).
  function ccAccountChips(account, noProxy) {
    const chips = [];
    // 1.0.23: each account's own live status, number and today's capacity (the account registry).
    const live = window.YAJES.accounts && window.YAJES.accounts.find(account.id || account.sessionId);
    if (live) {
      chips.push(window.YAJES.accounts.statusHtml(live));
      if (account.proxy && !noProxy) chips.push(ccChip("muted", "server", t("accounts.proxy")));
      return chips.join("");
    }
    if (account.isDefault) {
      const key = connectionKey();
      chips.push(`<span class="cc-chip ${key === "connected" ? "success" : key === "qr" || key === "connecting" ? "warning" : ""}"><span class="status-dot ${key}"></span><span>${esc(connectionValue())}</span></span>`);
    }
    if (cc.open && Object.prototype.hasOwnProperty.call(cc.open, account.sessionId || "")) {
      chips.push(cc.open[account.sessionId] ? ccChip("", "", t("cc.accounts.open")) : ccChip("muted", "", t("cc.accounts.closed")));
    }
    if (account.proxy && !noProxy) chips.push(ccChip("muted", "server", t("accounts.proxy")));
    return chips.join("");
  }

  // UI 2.0: the Settings Overview cards (safety, workspace, Google, status chips) were removed; each lives in its own tab.

  function ccSafetyToggle(pause) {
    if (cc.busy) return;
    cc.busy = true;
    bridge.send(pause ? "safety.pause-all" : "safety.resume-all", {}).then((data) => {
      if (data) cc.safety = data;
      toast(t(pause ? "cc.safety.pausedTitle" : "cc.safety.active"), pause ? "info" : "success");
    }).catch((error) => errorToast(error)).finally(() => {
      cc.busy = false;
      ccRender();
    });
  }

  // Settings tabs (1.0.12): General (profile, language, look) / Sending / Connections / Maps / Advanced (activity
  // and reports) / About. Older tab ids still open the tab that now holds their content.
  // UI 2.0: the Overview tab repeated the other tabs and is gone; old links to it open General.
  const SETTINGS_TAB_ALIASES = { appearance: "general", activity: "advanced", connections: "integrations", overview: "general" };

  function settingsTabList() {
    return [
      { id: "general", label: t("settings.general"), icon: "settings" },
      { id: "sending", label: t("settings.tabSending"), icon: "campaigns" },
      { id: "integrations", label: t("settings.tabConnections"), icon: "plug" },
      { id: "maps", label: t("settings.tabMaps"), icon: "map" },
      { id: "advanced", label: t("settings.advanced"), icon: "activity" },
      { id: "about", label: t("settings.about"), icon: "info" }
    ];
  }

  function settings() {
    const tabs = settingsTabList();
    settingsTab = SETTINGS_TAB_ALIASES[settingsTab] || settingsTab;
    if (!tabs.some((tab) => tab.id === settingsTab)) settingsTab = "general";
    let body = "";
    let bodyClass = "";
    const adv = state.advanced || {};
    if (settingsTab === "general") {
      const picker = `<div class="avatar-picker" id="avatar-drop" data-dropzone>
          <div class="avatar-preview">${avatarHtml()}</div>
          <div class="avatar-copy">
            <strong>${esc(t("settings.profileAvatar"))}</strong>
            <small>${esc(t("settings.profileAvatarHint"))}</small>
            <div class="avatar-actions">
              <button type="button" class="button secondary small" data-action="avatar-choose">${icon("upload")}${esc(t(prefs.avatar ? "settings.profileAvatarChange" : "settings.profileAvatarChoose"))}</button>
              ${prefs.avatar ? `<button type="button" class="button ghost small" data-action="avatar-remove">${icon("trash")}${esc(t("common.remove"))}</button>` : ""}
            </div>
          </div>
          <input id="profile-avatar" type="file" accept="image/png,image/jpeg,image/webp,image/gif,image/bmp" hidden>
        </div>
        <label class="field mt-16"><span>${esc(t("settings.profileName"))}</span><input id="profile-name" type="text" dir="auto" maxlength="60" value="${esc(prefs.profileName || "")}" placeholder="${esc(t("app.workspace"))}" autocomplete="name"></label>`;
      const dark = prefs.theme === "dark";
      const swatches = `<div class="accent-swatches" role="radiogroup" aria-label="${esc(t("settings.accent"))}">${ACCENTS.map((accent) => {
        const selected = accentId(prefs.accent) === accent.id;
        const label = t("accent." + accent.id);
        return `<button type="button" class="accent-swatch${selected ? " selected" : ""}" role="radio" aria-checked="${selected}" data-action="set-accent" data-accent="${accent.id}" title="${esc(label)}" aria-label="${esc(label)}" style="--sw-a:${accent.light};--sw-b:${accent.dark}"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.2 4.2L19 7" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/></svg></button>`;
      }).join("")}</div>`;
      bodyClass = "two-col ui2-general";
      body = settingsCard(t("settings.profile"), t("settings.profileDesc"), picker)
        // UI 2.0: language and dark / light live in the top bar only.
        + settingsCard(t("settings.appearance"), "",
          settingRow(t("settings.accent"), t("settings.accentDesc"), swatches)
          + settingRow(t("settings.reset"), t("settings.resetDesc"), `<button class="button secondary small" data-action="reset-prefs">${icon("refresh")}${esc(t("settings.reset"))}</button>`))
        // 1.0.23: keep running in the tray, start with Windows, schedule notifications (p0-schedule.js).
        + (window.YAJES.background ? window.YAJES.background.cardHtml() : "");
    } else if (settingsTab === "sending") {
      body = paceSettingsHtml()
        + `<div class="settings-pair">`
        + settingsCard(t("settings.sending"), "",
          settingRow(t("settings.hideLinkPreviews"), t("settings.hideLinkPreviewsDesc"), switchControl("adv-link-previews", adv.disableLinkPreview, t("settings.hideLinkPreviews")))
          + settingRow(t("settings.skipMissing"), t("settings.skipMissingDesc"), switchControl("adv-filter-numbers", adv.filterNumbers, t("settings.skipMissing")))
          + settingRow(t("settings.skipSent"), t("settings.skipSentDesc", { days: num(adv.skipSentDays === undefined ? 14 : adv.skipSentDays) }), switchControl("adv-skip-sent", adv.skipSent !== false, t("settings.skipSent")))
          + settingRow(t("settings.typing"), t("settings.typingDesc"), switchControl("adv-typing", adv.typingIndicator === true, t("settings.typing"))))
        + settingsCard(t("settings.phoneNumbers"), "",
          settingRow(t("settings.countryCode"), t("settings.countryCodeDesc"), `<div class="input-affix" dir="ltr"><span>+</span><input class="select" id="adv-country-code" type="text" inputmode="numeric" maxlength="4" value="${esc(adv.countryCode || "966")}" aria-label="${esc(t("settings.countryCode"))}"></div>`)
          + settingRow(t("settings.autoPrefix"), t("settings.autoPrefixDesc"), switchControl("adv-auto-prefix", adv.autoPrefixLocalNumbers !== false, t("settings.autoPrefix"))))
        + `</div>`
        + blockListCard()
        // 1.0.28: customers who asked to stop, the stop line (compliance.js).
        + (window.YAJES.compliance ? window.YAJES.compliance.optOutCardHtml() : "");
    } else if (settingsTab === "integrations") {
      if (!googleLoaded) loadGoogleStatus();
      body = settingsCard("", "",
          settingRow(t("settings.whatsappAccounts"), t("settings.whatsappAccountsDesc"), `<button class="button secondary small" data-action="open-accounts">${icon("device")}${esc(t("settings.manageAccounts"))}</button>`))
        // 1.0.36: the official WhatsApp Business Cloud API (Send > Cloud API), send-methods.js.
        + (window.YAJES.sendMethods ? window.YAJES.sendMethods.cloudCardHtml() : "")
        + googleCard();
    } else if (settingsTab === "maps") {
      body = settingsCard(t("settings.mapsSection"), "",
          settingRow(t("settings.mapsLayout"), t("settings.mapsLayoutDesc"), `<select class="select" id="adv-maps-layout" aria-label="${esc(t("settings.mapsLayout"))}"><option value="1" ${Number(adv.mapsLayout) !== 2 ? "selected" : ""}>${esc(t("settings.mapsNew"))}</option><option value="2" ${Number(adv.mapsLayout) === 2 ? "selected" : ""}>${esc(t("settings.mapsClassic"))}</option></select>`)
          + settingRow(t("settings.scrollDelay"), t("settings.scrollDelayDesc"), `<div class="flex items-center gap-8"><input class="select" id="adv-scroll-delay" type="number" min="1" max="60" value="${Number(adv.scrollDelay) || 2}" style="width:74px" aria-label="${esc(t("settings.scrollDelay"))}"><span class="text-sm muted">${esc(t("settings.seconds"))}</span></div>`));
    } else if (settingsTab === "advanced") {
      loadReportsCampaigns();
      const list = activity.length
        ? `<details class="summary-box"><summary>${icon("activity")}${esc(t("reports.summary"))}</summary><div class="summary-body">${activitySummary()}</div></details><div class="activity-list">${activity.slice(0, 8).map(activityRowFull).join("")}</div>${activity.length > 8 ? `<details class="activity-more"><summary>${esc(t("ui2.activity.showAll", { count: num(activity.length) }))}</summary><div class="activity-list">${activity.slice(8).map(activityRowFull).join("")}</div></details>` : ""}`
        : emptyState("activity", t("activity.empty"), t("activity.emptyBody"), "");
      const campaignsBody = !reportsCampaignsLoaded
        ? skeleton(3, { card: false, label: t("reports.loading") })
        : reportsCampaigns.length
          ? `<div class="account-list">${reportsCampaigns.map(reportCampaignRow).join("")}</div>`
          : `<div class="empty-inline">${esc(t("reports.campaignsEmpty"))}</div>`;
      // 1.0.28: backup and restore in one file (compliance.js).
      body = (window.YAJES.compliance ? window.YAJES.compliance.backupCardHtml() : "")
        + settingsCard(t("activity.title"), t("activity.subtitle"), list, activity.length
          ? `<button class="button secondary small" data-action="export-activity">${icon("download")}${esc(t("reports.export"))}</button><button class="button ghost small danger-text" data-action="clear-activity">${icon("trash")}${esc(t("activity.clear"))}</button>`
          : "")
        // UI 2.0: the campaigns report card shows only when there is a campaign to report (no empty card).
        + (reportsCampaignsLoaded && !reportsCampaigns.length ? "" : settingsCard(t("reports.campaigns"), t("reports.campaignsHint"),
          campaignsBody));
    } else {
      const info = updateInfo;
      let updateStatus = t("settings.updateAuto");
      if (updateCheckInFlight) updateStatus = t("settings.updateChecking");
      else if (info && info.store) updateStatus = t("settings.updateStore");
      else if (info && info.configured === false) updateStatus = t("settings.updateNotConfigured");
      else if (info && info.available) updateStatus = t("settings.updateAvailable").replace("{version}", info.latest || "");
      else if (info) updateStatus = t("settings.upToDate");
      const updateButton = info && info.store ? "" : info && info.available
        ? `<button class="button primary small" data-action="install-update">${icon("download")}${esc(t("settings.updateInstall"))}</button>`
        : `<button class="button secondary small" data-action="check-updates" ${updateCheckInFlight ? "disabled" : ""}>${icon("refresh")}${esc(t("settings.updateCheck"))}</button>`;
      const notes = info && info.available && info.notes ? `<p class="update-notes">${esc(info.notes)}</p>` : "";
      body = `<section class="card settings-card"><div class="card-body">
          <div class="about-head"><span class="about-mark"><img src="logo.png" alt="" draggable="false"></span><div><strong>${esc(t("app.name"))}</strong><small>${esc(t("settings.aboutText"))}</small></div></div>
          ${settingRow(t("settings.versionLabel", { version: state.version }), updateStatus, updateButton, info && info.available ? "highlight keep-desc" : "keep-desc")}
          ${notes}
          ${settingRow(t("settings.dataFolder"), t("settings.dataFolderDesc"), `<button class="button secondary small" data-action="open-folder">${icon("folder")}${esc(t("settings.openFolder"))}</button>`)}
          ${settingRow(t("settings.support"), t("settings.supportDesc"), `<div class="about-links"><button class="button secondary small" data-action="open-site" data-url="help">${icon("mail")}${esc(t("settings.emailSupport"))}</button><button class="button ghost small" data-action="open-site" data-url="site">${icon("globe")}${esc(t("settings.website"))}</button><button class="button ghost small" data-action="open-site" data-url="terms">${icon("doc")}${esc(t("settings.terms"))}</button></div>`)}
          ${settingRow(t("settings.webview"), "", `<span class="text-sm muted selectable" dir="ltr">${esc(state.webviewVersion || "—")}</span>`)}
        </div></section>`;
    }
    return `<div class="page narrow">
      ${header("settings.title", "settings.subtitle", "")}
      <div class="settings-layout">
        <div class="settings-nav" role="tablist">${tabs.map((tab) => `<button role="tab" aria-selected="${settingsTab === tab.id}" class="${settingsTab === tab.id ? "active" : ""}" data-settings-tab="${tab.id}">${tab.icon ? icon(tab.icon) : ""}${esc(tab.label)}${tab.beta ? betaBadge() : ""}</button>`).join("")}</div>
        <div class="settings-body${bodyClass ? " " + bodyClass : ""}">${body}</div>
      </div>
    </div>`;
  }

  function bindSettings() {
    const nameInput = document.getElementById("profile-name");
    if (nameInput) {
      nameInput.addEventListener("change", () => {
        prefs.profileName = nameInput.value.trim();
        delete prefs.profileCompany;
        saveJson(PREFS_KEY, prefs);
        renderChrome();
        const preview = document.querySelector(".avatar-preview");
        if (preview) preview.innerHTML = avatarHtml();
        toast(t("settings.profileSaved"), "success");
      });
    }
    const avatarInput = document.getElementById("profile-avatar");
    if (avatarInput) avatarInput.addEventListener("change", () => useAvatarFile(avatarInput.files && avatarInput.files[0]));
    const drop = document.getElementById("avatar-drop");
    if (drop) {
      const has = (event) => event.dataTransfer && Array.from(event.dataTransfer.types || []).indexOf("Files") >= 0;
      drop.addEventListener("dragenter", (event) => { if (has(event)) { event.preventDefault(); drop.classList.add("dragging"); } });
      drop.addEventListener("dragover", (event) => { if (has(event)) { event.preventDefault(); event.dataTransfer.dropEffect = "copy"; } });
      drop.addEventListener("dragleave", (event) => { if (!drop.contains(event.relatedTarget)) drop.classList.remove("dragging"); });
      drop.addEventListener("drop", (event) => {
        event.preventDefault();
        drop.classList.remove("dragging");
        useAvatarFile(event.dataTransfer && event.dataTransfer.files && event.dataTransfer.files[0]);
      });
    }
    ["adv-link-previews", "adv-filter-numbers", "adv-maps-layout", "adv-scroll-delay", "adv-country-code", "adv-auto-prefix"].forEach((id) => {
      const input = document.getElementById(id);
      if (input) input.addEventListener("change", saveAdvancedSettings);
    });
    const skipSent = document.getElementById("adv-skip-sent");
    if (skipSent) skipSent.addEventListener("change", () => saveSkipSent(skipSent.checked));
    const typing = document.getElementById("adv-typing");
    if (typing) typing.addEventListener("change", () => saveTyping(typing.checked));
    if (window.YAJES.background && document.getElementById("p0-background-card")) window.YAJES.background.bind();
  }

  // 1.0.18: "Skip numbers already sent" (the Safety Center cooldown). Saved on its own so it never touches the other
  // sending settings; the same switch is in Settings > Sending and in the campaign's More options.
  function saveSkipSent(enabled) {
    bridge.send("save-skip-sent", { enabled: !!enabled }).then((data) => {
      state.advanced = Object.assign({}, state.advanced, { skipSent: !!(data && data.skipSent !== undefined ? data.skipSent : enabled) });
      cc.at = 0; // the Safety Center cooldown is this same switch; read it again on the control center
      if (route === "settings" && settingsTab === "overview") ccLoad(true);
      toast(t(enabled ? "settings.skipSentOn" : "settings.skipSentOff"), "success");
      if (route === "campaigns") renderLaunchPanel();
    }).catch((error) => errorToast(error));
  }

  // 1.0.19: "typing…" before each message (off by default). Saved with the other sending settings; only this key changes.
  function saveTyping(enabled) {
    const adv = state.advanced || {};
    const payload = {
      disableLinkPreview: adv.disableLinkPreview !== false,
      filterNumbers: adv.filterNumbers !== false,
      mapsLayout: Number(adv.mapsLayout) || 1,
      scrollDelay: Number(adv.scrollDelay) || 2,
      countryCode: String(adv.countryCode || "966"),
      autoPrefixLocalNumbers: adv.autoPrefixLocalNumbers !== false,
      typingIndicator: !!enabled
    };
    bridge.send("save-advanced", payload).then(() => {
      state.advanced = Object.assign({}, state.advanced, { typingIndicator: !!enabled });
      toast(t(enabled ? "settings.typingOn" : "settings.typingOff"), "success");
    }).catch((error) => errorToast(error));
  }

  function useAvatarFile(file) {
    if (!file) return;
    if (!/^image\//.test(file.type || "")) {
      toast(t("settings.profileAvatarFailed"), "error");
      return;
    }
    shrinkImage(file, 128).then((dataUrl) => {
      prefs.avatar = dataUrl;
      saveJson(PREFS_KEY, prefs);
      render();
      toast(t("settings.profileSaved"), "success");
    }).catch(() => toast(t("settings.profileAvatarFailed"), "error"));
  }

  function shrinkImage(file, size) {
    return new Promise((resolve, reject) => {
      const url = URL.createObjectURL(file);
      const image = new Image();
      image.onload = () => {
        const side = Math.min(image.naturalWidth, image.naturalHeight);
        const canvas = document.createElement("canvas");
        canvas.width = size;
        canvas.height = size;
        canvas.getContext("2d").drawImage(image, (image.naturalWidth - side) / 2, (image.naturalHeight - side) / 2, side, side, 0, 0, size, size);
        URL.revokeObjectURL(url);
        resolve(canvas.toDataURL("image/png"));
      };
      image.onerror = () => {
        URL.revokeObjectURL(url);
        reject(new Error("image"));
      };
      image.src = url;
    });
  }

  function toolById(id) {
    return state.tools.find((tool) => tool.id === id) || null;
  }

  function toolTitle(tool) {
    const key = "tool." + tool.title;
    const translated = t(key);
    return translated === key ? tool.title : translated;
  }

  function toolDescription(tool) {
    const key = "toolDesc." + tool.id;
    const translated = t(key);
    return translated === key ? (tool.summary || "") : translated;
  }

  const TOOL_ICONS = {
    GrabGroupMembers: "group", GrabActiveGroupMembers: "activity", ContactListGrabber: "contacts", GrabChatList: "message",
    PollReport: "poll", AutoGroupJoiner: "join", GetWhatsAppGroupLinksfromweb: "link", GroupFinder: "search",
    BulkGroupGenerator: "group-plus", BulkAddGroupMembers: "user-plus", GroupLinkVerify: "link-check",
    WhatsAppAutoreplyBot: "bot", WhatsAppNumberFilter: "phone-check", WhatsAppWarmer: "flame", WhatsAppWarmerGroup: "flame",
    Scheduler: "calendar", GoogleMagDataExtractor: "map", WebsiteEmailMobileExtractor: "globe", SocialMediaExtractor: "share",
    GoogleContactCSVGenerator: "file", AIReply: "spark", BroadcastStudio: "campaigns", SavedNumbers: "bookmark",
    GoogleContactsSync: "refresh", MessageTemplates: "template", SafetyCenter: "shield"
  };

  function categoryIcon(category, toolId) {
    if (toolId && TOOL_ICONS[toolId]) return TOOL_ICONS[toolId];
    const key = String(category || "").toLowerCase();
    if (key === "collect") return "download";
    if (key === "groups") return "group";
    if (key === "automate") return "bolt";
    if (key === "leads") return "map";
    return "tools";
  }

  function navigate(nextRoute) {
    if (!nextRoute) return;
    if (!knownRoute(nextRoute)) nextRoute = "home";
    nextRoute = resolveRoute(nextRoute);
    if (nextRoute === route) {
      render();
      return;
    }
    route = nextRoute;
    location.hash = nextRoute;
    closeMobileNav();
    render();
    content.scrollTop = 0;
    if (route === "contacts") autoSyncAudience(contactsAudience);
  }

  function closeMobileNav() {
    const entry = layerStack.find((item) => item.element === nav);
    if (entry) { entry.focusBefore = null; entry.close("close"); }
    nav.classList.remove("open");
  }

  function logActivity(kind, data) {
    const entry = Object.assign({ kind: kind, ts: Date.now() }, data || {});
    activity.unshift(entry);
    activity = activity.slice(0, 200);
    saveJson(ACTIVITY_KEY, activity);
  }

  // 1.0.24 (P1): one card at the top of the page with the button that fixes a Google problem (connect, sign in
  // again, grant the permission, update). The page's own error toast for the same failure is skipped.
  var googleFix = null;
  function showGoogleFix(error) {
    const code = String(error.code || "").replace(/^google\./, "");
    googleFix = { code: code, message: error.message, at: Date.now() };
    const old = document.getElementById("gfix");
    if (old) old.remove();
    if (!content) return;
    let action = "";
    if (code === "not-connected") action = `<button type="button" class="button primary small" data-action="google-connect">${esc(t("gfix.connect"))}</button>`;
    else if (code === "reconnect" || code === "permission") action = `<button type="button" class="button primary small" data-action="google-connect">${esc(t("gfix.signin"))}</button>`;
    else if (code === "not-configured") action = `<button type="button" class="button primary small" data-action="check-updates">${esc(t("gfix.update"))}</button>`;
    const card = document.createElement("div");
    card.id = "gfix";
    card.className = "gfix";
    card.setAttribute("role", "alert");
    card.innerHTML = `<div class="gfix-copy"><strong>${esc(t("gfix." + code + ".title"))}</strong><p>${esc(t("gfix." + code + ".body"))}</p></div>
      <div class="gfix-actions">${action}<button type="button" class="button ghost small" data-gfix-dismiss>${esc(t("gfix.dismiss"))}</button></div>`;
    card.addEventListener("click", (event) => {
      if (event.target.closest("[data-gfix-dismiss]") || event.target.closest("[data-action]")) setTimeout(() => card.remove(), 0);
    });
    content.prepend(card);
  }

  // ---- 1.0.26: plain error messages ----------------------------------------------------------------------------
  // One place turns a failed bridge call into words a user can act on (Arabic + English). Messages the app wrote for
  // people pass through; technical text (exceptions, stack traces, codes) becomes the plain "try again / restart" line.
  const TECHNICAL_ERROR = /exception|stack ?trace|object reference|null ?reference|nullreference|sqlite|hresult|system\.[a-z]|\bat [A-Z][\w.]+\(|0x[0-9a-f]{6,}|is not a function|cannot read propert|undefined|unexpected token|json|timed? ?out|socket|webview2?|\bnan\b/i;
  function plainError(raw, fallbackKey) {
    const text = String(raw == null ? "" : raw).trim();
    if (!text) return t(fallbackKey || "err.generic");
    if (/timed? ?out|did not respond|no response/i.test(text)) return t("err.offline");
    if (/network|internet|connection (was )?(refused|reset|closed)|name resolution|\bdns\b|unreachable/i.test(text)) return t("err.network");
    if (TECHNICAL_ERROR.test(text) || text.length > 280) return t(fallbackKey || "err.generic");
    return text;
  }
  function errorToast(error, fallbackKey) {
    const message = error && typeof error === "object" ? error.message : error;
    toast(plainError(message, fallbackKey), "error");
  }

  // UI 2.0: a toast may carry the next step as one button (e.g. "Send" after an import), so the user never has to go looking.
  function toast(message, kind, action) {
    if (kind === "error" && googleFix && message === googleFix.message && Date.now() - googleFix.at < 3000) return;
    // 1.0.26: every error toast, from any page or from the app, is shown in plain words.
    if (kind === "error") message = plainError(message);
    if (!message) return;
    const card = document.createElement("div");
    card.className = "toast " + (kind || "info");
    const iconName = kind === "success" ? "check" : kind === "error" ? "alert" : kind === "warning" ? "alert" : "info";
    card.innerHTML = `${icon(iconName)}<span class="toast-copy">${esc(message)}</span><button aria-label="${esc(t("common.close"))}">${icon("x")}</button>`;
    card.querySelector("button").addEventListener("click", () => card.remove());
    if (action && action.label && typeof action.run === "function") {
      const next = document.createElement("button");
      next.type = "button";
      next.className = "button primary small toast-next";
      next.innerHTML = `${icon(action.icon || "send")}<span>${esc(action.label)}</span>`;
      next.addEventListener("click", () => { card.remove(); action.run(); });
      card.insertBefore(next, card.lastElementChild);
    }
    toastStack.appendChild(card);
    setTimeout(() => { if (card.parentNode) card.remove(); }, action ? 9000 : 4600);
  }

  let modalCloseLayer = null;
  // ---- First run -------------------------------------------------------------------------------------
  // 1.0.33: the first-run welcome window (five steps in a dialog) is retired. Home's inline strip shows the same
  // steps (Activate, Link WhatsApp, Add contacts, First send) from the real state, so nothing pops up on start.
  function maybeShowOnboarding() { /* retired in 1.0.33: see onboardingState() */ }

  // 1.0.33 copy pass for dialogs: in a dialog with a form, a long description line goes into an (i) tip beside the
  // title, and long helper lines inside the form become tips beside their label. Dialogs that only say something
  // (a confirmation, a message from the app) keep their text. Warnings, notices and errors are never touched.
  let modalPolishQueued = false;
  function compactModal() {
    modalPolishQueued = false;
    const modal = modalLayer.querySelector(".modal");
    if (!modal) return;
    const bodyEl = modal.querySelector(".modal-body");
    const form = bodyEl && bodyEl.querySelector("input:not([type=hidden]):not([type=checkbox]):not([type=radio]), textarea, select");
    const desc = modal.querySelector("#modal-desc");
    const titleEl = modal.querySelector("#modal-title");
    if (desc && form && !desc.dataset.ui2Trim && (desc.textContent || "").trim().length > 40) {
      desc.dataset.ui2Trim = "1";
      desc.classList.add("sr-only");
      if (titleEl && !titleEl.querySelector(".info-tip")) titleEl.insertAdjacentHTML("beforeend", tip(desc.textContent));
    }
    if (!bodyEl) return;
    bodyEl.querySelectorAll(".muted.text-xs, p.muted, .field-hint, .setting-row small, .check-row > span > small").forEach((el) => {
      if (el.dataset.ui2Trim === "1" || el.closest(".notice, table, .ui2-keep-copy, [role=alert], [role=status]") || /error|warn/.test(el.className)) return;
      const text = (el.textContent || "").replace(/\s+/g, " ").trim();
      if (text.length <= 44 || el.querySelector("input, button, select, a, textarea")) return;
      el.dataset.ui2Trim = "1";
      el.classList.add("ui2-trimmed");
      const box = el.parentElement;
      const head = box && Array.from(box.children).find((c) => c !== el && /^(STRONG|H2|H3|H4|B|LABEL|SPAN)$/.test(c.tagName) && !c.classList.contains("ui2-trimmed") && (c.textContent || "").trim().length < 60 && !c.querySelector("input, textarea, select"));
      const target = head || titleEl;
      if (target && !target.querySelector(".info-tip")) target.insertAdjacentHTML("beforeend", tip(text));
    });
  }
  function queueModalPolish() { if (!modalPolishQueued) { modalPolishQueued = true; requestAnimationFrame(compactModal); } }

  function showModal(title, body, actions, options) {
    const opts = options || {};
    // A modal opened from another modal replaces it; focus still returns to what opened the first one.
    const focusBefore = modalLayer.classList.contains("open") ? modalFocusBefore : document.activeElement;
    if (modalCloseLayer) { const close = modalCloseLayer; modalCloseLayer = null; close("replace"); }
    modalFocusBefore = focusBefore;
    const list = Array.isArray(actions) ? actions : [];
    modalLayer.innerHTML = `<div class="modal${opts.wide ? " wide" : ""}" role="dialog" aria-modal="true" aria-labelledby="modal-title"${body ? ' aria-describedby="modal-desc"' : ""}>
      <div class="modal-head"><div><h3 id="modal-title">${esc(title)}</h3>${body ? `<p id="modal-desc">${esc(body)}</p>` : ""}</div>
        <button type="button" class="icon-button modal-close" data-modal-close aria-label="${esc(t("common.close"))}">${icon("x")}</button></div>
      <div class="modal-body" id="modal-body"></div>
      ${list.length ? `<div class="modal-actions">${list.map((action, index) => `<button type="button" class="button ${action.kind || "secondary"}" data-modal-index="${index}">${esc(action.label)}</button>`).join("")}</div>` : ""}
    </div>`;
    modalLayer.classList.add("open");
    queueModalPolish();
    if (!modalLayer.__ui2Observed) {
      modalLayer.__ui2Observed = true;
      new MutationObserver(queueModalPolish).observe(modalLayer, { childList: true, subtree: true });
    }
    modalLayer.querySelectorAll("[data-modal-index]").forEach((button) => {
      button.addEventListener("click", () => {
        const action = list[Number(button.getAttribute("data-modal-index"))];
        const bodyElement = document.getElementById("modal-body");
        if (action.onClick && action.onClick(bodyElement) === false) return;
        closeModal();
      });
    });
    modalLayer.querySelector("[data-modal-close]").addEventListener("click", () => closeModal());
    modalLayer.onclick = null;
    modalLayer.onkeydown = (event) => {
      trapFocus(modalLayer, event);
      // Enter in a single-line field runs the primary action.
      if (event.key === "Enter" && event.target && event.target.tagName === "INPUT" && !event.isComposing) {
        const primary = modalLayer.querySelector(".modal-actions .button.primary:not([disabled])");
        if (primary) { event.preventDefault(); primary.click(); }
      }
    };
    modalCloseLayer = openLayer(modalLayer, {
      backdrop: modalLayer,
      focusBefore: focusBefore,
      onClose: (reason) => {
        modalCloseLayer = null;
        if (reason === "replace") return;
        modalLayer.classList.remove("open");
        modalLayer.innerHTML = "";
        modalLayer.onkeydown = null;
        modalFocusBefore = null;
        if (typeof opts.onClose === "function") opts.onClose(reason);
      }
    });
    requestAnimationFrame(() => {
      if (modalLayer.contains(document.activeElement)) return;
      const target = modalLayer.querySelector(".modal-body input:not([type=hidden]), .modal-body textarea, .modal-body select, .modal-actions .button.primary, .modal-actions .button");
      if (target) target.focus();
    });
    return document.getElementById("modal-body");
  }

  function closeModal() {
    if (modalCloseLayer) { modalCloseLayer("close"); return; }
    modalLayer.classList.remove("open");
    modalLayer.innerHTML = "";
    modalLayer.onkeydown = null;
    const target = modalFocusBefore;
    modalFocusBefore = null;
    restoreFocus(target);
  }

  function focusableElements(container) {
    if (!container) return [];
    return Array.from(container.querySelectorAll('button:not([disabled]), [href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'))
      .filter((element) => element.offsetParent !== null || element === document.activeElement);
  }

  function trapFocus(container, event) {
    if (!container || event.key !== "Tab") return;
    const items = focusableElements(container);
    if (!items.length) return;
    const first = items[0];
    const last = items[items.length - 1];
    const inside = container.contains(document.activeElement);
    if (event.shiftKey && (document.activeElement === first || !inside)) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && (document.activeElement === last || !inside)) {
      event.preventDefault();
      first.focus();
    }
  }

  function restoreFocus(element) {
    if (!element || !document.contains(element) || typeof element.focus !== "function") return;
    try { element.focus(); } catch (error) {}
  }

  // ---- Layers -------------------------------------------------------------------------------------------
  // Every dialog and popover is a layer: Esc closes the top one, a click outside it closes it, and focus goes
  // back to whatever opened it. Pages use YAJES.ui.layer(...) / YAJES.ui.popover(...) instead of their own code.
  const layerStack = [];
  function openLayer(element, options) {
    const opts = options || {};
    const existing = layerStack.find((entry) => entry.element === element);
    if (existing) return existing.close;
    const entry = {
      element: element,
      trigger: opts.trigger || null,
      onClose: typeof opts.onClose === "function" ? opts.onClose : null,
      // Modal layers close on their own backdrop; popovers close on any click outside them and their trigger.
      backdrop: opts.backdrop || null,
      focusBefore: opts.returnFocus === false ? null : (opts.focusBefore || document.activeElement),
      closed: false
    };
    entry.close = (reason) => closeLayerEntry(entry, reason);
    layerStack.push(entry);
    return entry.close;
  }
  function closeLayerEntry(entry, reason) {
    if (!entry || entry.closed) return;
    entry.closed = true;
    const index = layerStack.indexOf(entry);
    if (index >= 0) layerStack.splice(index, 1);
    try { if (entry.onClose) entry.onClose(reason || "close"); } catch (error) { }
    // Only take focus back when it was inside the layer (or nowhere); a click outside keeps its own focus.
    const active = document.activeElement;
    if (reason === "replace") return;
    if (reason !== "outside" || !active || active === document.body || (entry.element && entry.element.contains(active))) {
      restoreFocus(entry.focusBefore || entry.trigger);
    }
  }
  function topLayer() {
    for (let i = layerStack.length - 1; i >= 0; i--) {
      const entry = layerStack[i];
      if (entry.element && document.contains(entry.element)) return entry;
      layerStack.splice(i, 1);
    }
    return null;
  }
  document.addEventListener("pointerdown", (event) => {
    const entry = topLayer();
    if (!entry) return;
    const target = event.target;
    if (entry.backdrop) {
      if (target === entry.backdrop) entry.close("outside");
      return;
    }
    if (entry.element.contains(target) || (entry.trigger && entry.trigger.contains(target))) return;
    entry.close("outside");
  }, true);
  document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") return;
    const entry = topLayer();
    if (!entry) return;
    event.preventDefault();
    event.stopPropagation();
    entry.close("escape");
  }, true);

  // A popover panel that belongs to a trigger button. Toggles on the trigger, arrow keys move through a grid or
  // list of buttons inside it, Esc / click outside close it and focus returns to the trigger.
  function popover(trigger, panel, options) {
    if (!trigger || !panel) return null;
    const opts = options || {};
    const open = panel.classList.contains("open");
    const entry = layerStack.find((item) => item.element === panel);
    if (open || entry) {
      if (entry) entry.close("toggle"); else panel.classList.remove("open");
      return null;
    }
    panel.classList.add("open");
    trigger.setAttribute("aria-expanded", "true");
    const close = openLayer(panel, {
      trigger: trigger,
      focusBefore: trigger,
      onClose: (reason) => {
        panel.classList.remove("open");
        trigger.setAttribute("aria-expanded", "false");
        if (opts.onClose) opts.onClose(reason);
      }
    });
    if (opts.focus !== false) {
      const first = panel.querySelector("button:not([disabled]), input, [tabindex='0']");
      if (first) requestAnimationFrame(() => first.focus());
    }
    return close;
  }
  // Arrow-key movement inside [data-grid-nav] containers (emoji grid, menus).
  document.addEventListener("keydown", (event) => {
    if (["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown", "Home", "End"].indexOf(event.key) < 0) return;
    const grid = event.target && event.target.closest && event.target.closest("[data-grid-nav]");
    if (!grid || event.target.tagName !== "BUTTON") return;
    const items = Array.from(grid.querySelectorAll("button:not([disabled])"));
    const index = items.indexOf(event.target);
    if (index < 0) return;
    const columns = Math.max(1, Number(grid.getAttribute("data-grid-nav")) || 1);
    const rtl = document.documentElement.dir === "rtl";
    let next = index;
    if (event.key === "ArrowRight") next = index + (rtl ? -1 : 1);
    else if (event.key === "ArrowLeft") next = index + (rtl ? 1 : -1);
    else if (event.key === "ArrowDown") next = index + columns;
    else if (event.key === "ArrowUp") next = index - columns;
    else if (event.key === "Home") next = 0;
    else if (event.key === "End") next = items.length - 1;
    if (next < 0 || next >= items.length) return;
    event.preventDefault();
    items[next].focus();
  });

  // ---- Digits and typed fields ----------------------------------------------------------------------------
  // WebView2 follows the Windows locale, so native number/time/date inputs can show Arabic-Indic digits in an
  // English interface. Every such input is turned into a plain text field that accepts both digit sets, shows
  // Latin digits and still returns the same value format the native input would (".value" is unchanged for pages).
  function latinDigits(value) {
    return String(value == null ? "" : value)
      .replace(/[\u0660-\u0669]/g, (d) => String(d.charCodeAt(0) - 0x0660))
      .replace(/[\u06F0-\u06F9]/g, (d) => String(d.charCodeAt(0) - 0x06F0))
      .replace(/\u066B/g, ".").replace(/\u066C/g, ",").replace(/[\u200E\u200F\u061C\u2066-\u2069]/g, "");
  }
  function parseTimeText(text) {
    let s = latinDigits(text).trim().toLowerCase();
    if (!s) return "";
    const pm = /(pm|p\.m\.|م|مساء)/.test(s);
    const am = /(am|a\.m\.|ص|صباح)/.test(s);
    s = s.replace(/[^0-9:.]/g, "");
    let hours;
    let minutes;
    const parts = s.split(/[:.]/).filter((part) => part !== "");
    if (parts.length >= 2) { hours = Number(parts[0]); minutes = Number(parts[1]); }
    else if (/^\d{3,4}$/.test(s)) { hours = Number(s.slice(0, s.length - 2)); minutes = Number(s.slice(-2)); }
    else if (/^\d{1,2}$/.test(s)) { hours = Number(s); minutes = 0; }
    else return "";
    if (pm && hours < 12) hours += 12;
    if (am && hours === 12) hours = 0;
    if (!(hours >= 0 && hours <= 23 && minutes >= 0 && minutes <= 59)) return "";
    return pad2(hours) + ":" + pad2(minutes);
  }
  function parseDateText(text) {
    const s = latinDigits(text).trim();
    if (!s) return "";
    let match = s.match(/^(\d{4})[-/.](\d{1,2})[-/.](\d{1,2})$/);
    let year; let month; let day;
    if (match) { year = +match[1]; month = +match[2]; day = +match[3]; }
    else if ((match = s.match(/^(\d{1,2})[-/.](\d{1,2})[-/.](\d{4})$/))) { day = +match[1]; month = +match[2]; year = +match[3]; }
    else return "";
    const date = new Date(year, month - 1, day);
    if (date.getFullYear() !== year || date.getMonth() !== month - 1 || date.getDate() !== day) return "";
    return year + "-" + pad2(month) + "-" + pad2(day);
  }
  function parseNumberText(text) {
    let s = latinDigits(text).replace(/[,\s]/g, "").trim();
    if (!s) return "";
    const negative = s.startsWith("-");
    s = s.replace(/[^0-9.]/g, "");
    const dot = s.indexOf(".");
    if (dot >= 0) s = s.slice(0, dot + 1) + s.slice(dot + 1).replace(/\./g, "");
    if (!s || s === ".") return "";
    return (negative ? "-" : "") + s;
  }
  const FIELD_KINDS = ["number", "time", "date", "datetime-local"];
  const nativeValue = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, "value");
  function fieldCanonical(kind, raw) {
    if (kind === "number") return parseNumberText(raw);
    if (kind === "time") return parseTimeText(raw);
    if (kind === "date") return parseDateText(raw);
    const s = latinDigits(raw).trim().replace("T", " ");
    const match = s.match(/^(\S+)\s+(\S+.*)$/);
    if (!match) return "";
    const date = parseDateText(match[1]);
    const time = parseTimeText(match[2]);
    return date && time ? date + "T" + time : "";
  }
  function fieldDisplay(kind, value) {
    const text = latinDigits(value);
    if (kind === "datetime-local") return text.replace("T", " ");
    return text;
  }
  function clampNumber(input, value) {
    if (value === "") return value;
    let number = Number(value);
    if (!Number.isFinite(number)) return "";
    const min = input.getAttribute("min");
    const max = input.getAttribute("max");
    const step = input.getAttribute("step");
    if (min !== null && min !== "" && number < Number(min)) number = Number(min);
    if (max !== null && max !== "" && number > Number(max)) number = Number(max);
    if (!step || step === "1" || /^\d+$/.test(step)) number = Math.round(number);
    const decimals = step && step.indexOf(".") >= 0 ? step.split(".")[1].length : 0;
    return decimals ? String(Number(number.toFixed(decimals))) : String(number);
  }
  function upgradeField(input) {
    const kind = input.getAttribute("type");
    if (FIELD_KINDS.indexOf(kind) < 0 || input.hasAttribute("data-field")) return;
    const current = nativeValue.get.call(input);
    input.setAttribute("data-field", kind);
    input.setAttribute("type", "text");
    input.setAttribute("dir", "ltr");
    input.setAttribute("autocomplete", "off");
    input.setAttribute("spellcheck", "false");
    if (!input.hasAttribute("inputmode")) input.setAttribute("inputmode", kind === "number" && /\./.test(input.getAttribute("step") || "") ? "decimal" : "numeric");
    if (!input.getAttribute("placeholder")) {
      input.setAttribute("placeholder", kind === "time" ? "09:00" : kind === "date" ? "2026-12-31" : kind === "datetime-local" ? "2026-12-31 09:00" : "");
    }
    if (kind === "time") input.setAttribute("maxlength", "8");
    Object.defineProperty(input, "value", {
      configurable: true,
      get() { return fieldCanonical(kind, nativeValue.get.call(this)); },
      set(next) { nativeValue.set.call(this, fieldDisplay(kind, next)); }
    });
    nativeValue.set.call(input, fieldDisplay(kind, current));
  }
  function upgradeFields(root) {
    const scope = root && root.querySelectorAll ? root : document;
    if (scope.matches && scope.matches("input")) { upgradeField(scope); return; }
    scope.querySelectorAll("input[type='number'], input[type='time'], input[type='date'], input[type='datetime-local']").forEach(upgradeField);
  }
  // Pace: delay boxes become one choice (Careful, Normal, Fast) with a plain summary; Custom shows the boxes.
  // A page marks its delay grid with data-pace-normal='{"waitFrom":4,...}' (its own defaults) and optional
  // data-pace-gap="between joins" and data-pace-unit="groups", and each box with data-pace="pauseEvery|batch|pauseFrom|pauseTo|waitFrom|waitTo".
  // Choosing a pace writes the boxes and fires input and change, so the page keeps reading its own fields.
  const PACE_COUNTS = { pauseEvery: true, batch: true };
  function pacePresets(normal) {
    const scaled = (factor) => {
      const out = {};
      Object.keys(normal).forEach((key) => {
        const value = Number(normal[key]) || 0;
        if (PACE_COUNTS[key]) out[key] = Math.max(1, Math.round(value / factor));
        else out[key] = value === 0 ? 0 : Math.max(1, Math.round(value * factor));
      });
      if (out.waitTo < out.waitFrom) out.waitTo = out.waitFrom;
      if (out.pauseTo < out.pauseFrom) out.pauseTo = out.pauseFrom;
      return out;
    };
    return { careful: scaled(2), normal: Object.assign({}, normal), fast: scaled(0.5) };
  }
  function paceSummary(values, gap, unit) {
    const range = (a, b) => (a === b ? String(a) : a + "\u2013" + b);
    const parts = [];
    if (values.batch === 1 && values.waitFrom != null) parts.push(t("pace.batchOne", { range: range(values.waitFrom, values.waitTo) }));
    else if (values.batch != null && values.waitFrom != null) parts.push(t("pace.batchWait", { count: values.batch, range: range(values.waitFrom, values.waitTo) }));
    else if (values.waitFrom != null) parts.push(t("pace.wait", { range: range(values.waitFrom, values.waitTo), gap: gap || t("pace.gap") }));
    if (values.pauseFrom != null && (values.pauseTo || values.pauseFrom)) {
      parts.push(values.pauseEvery != null
        ? t("pace.rest", { range: range(values.pauseFrom, values.pauseTo), count: values.pauseEvery, unit: unit || t("pace.unit") })
        : t("pace.round", { range: range(values.pauseFrom, values.pauseTo) }));
    }
    return parts.join(t("pace.and")) + t("pace.end");
  }
  function mountPace(grid) {
    if (!grid || grid.getAttribute("data-pace-ready")) return;
    let normal;
    try { normal = JSON.parse(grid.getAttribute("data-pace-normal") || "{}"); } catch (error) { return; }
    const inputs = {};
    grid.querySelectorAll("[data-pace]").forEach((input) => { inputs[input.getAttribute("data-pace")] = input; });
    const keys = Object.keys(normal).filter((key) => inputs[key]);
    if (!keys.length) return;
    grid.setAttribute("data-pace-ready", "1");
    const presets = pacePresets(normal);
    const gap = grid.getAttribute("data-pace-gap") || "";
    const unit = grid.getAttribute("data-pace-unit") || "";
    const read = () => {
      const values = {};
      keys.forEach((key) => {
        const number = parseInt(latinDigits(inputs[key].value), 10);
        values[key] = isFinite(number) ? number : 0;
      });
      return values;
    };
    const matches = (values, preset) => keys.every((key) => Number(preset[key]) === values[key]);
    const modeOf = (values) => ["careful", "normal", "fast"].find((name) => matches(values, presets[name])) || "custom";
    const bar = document.createElement("div");
    bar.className = "pace";
    bar.innerHTML = `<div class="segmented pace-choice" role="radiogroup" aria-label="${esc(t("pace.label"))}">${["careful", "normal", "fast", "custom"].map((name) =>
      `<button type="button" role="radio" data-pace-mode="${name}">${esc(t("pace." + name))}</button>`).join("")}</div><p class="pace-summary"></p>`;
    grid.parentNode.insertBefore(bar, grid);
    const summary = bar.querySelector(".pace-summary");
    let mode = modeOf(read());
    const show = () => {
      bar.querySelectorAll("[data-pace-mode]").forEach((button) => {
        const on = button.getAttribute("data-pace-mode") === mode;
        button.classList.toggle("active", on);
        button.setAttribute("aria-checked", on ? "true" : "false");
      });
      grid.hidden = mode !== "custom";
      summary.textContent = paceSummary(read(), gap, unit);
    };
    bar.addEventListener("click", (event) => {
      const button = event.target.closest("[data-pace-mode]");
      if (!button) return;
      mode = button.getAttribute("data-pace-mode");
      if (mode !== "custom") {
        keys.forEach((key) => {
          inputs[key].value = String(presets[mode][key]);
          inputs[key].dispatchEvent(new Event("input", { bubbles: true }));
          inputs[key].dispatchEvent(new Event("change", { bubbles: true }));
        });
      }
      show();
      if (mode === "custom") inputs[keys[0]].focus();
    });
    grid.addEventListener("input", () => { summary.textContent = paceSummary(read(), gap, unit); });
    show();
  }
  function mountPaces(root) {
    if (!root || !root.querySelectorAll) return;
    if (root.matches && root.matches("[data-pace-normal]")) mountPace(root);
    root.querySelectorAll("[data-pace-normal]").forEach(mountPace);
  }
  new MutationObserver((records) => {
    records.forEach((record) => record.addedNodes.forEach((node) => { if (node.nodeType === 1) { upgradeFields(node); mountPaces(node); } }));
  }).observe(document.documentElement, { childList: true, subtree: true });
  // Typing: Arabic-Indic digits become Latin as they are typed; characters a field cannot take are dropped.
  document.addEventListener("input", (event) => {
    const input = event.target;
    const kind = input && input.getAttribute && input.getAttribute("data-field");
    if (!kind) return;
    const raw = nativeValue.get.call(input);
    const allowed = kind === "number" ? /[^0-9.\-]/g : kind === "time" ? /[^0-9:apmAPM .\u0645\u0635]/g : kind === "date" ? /[^0-9\-/.]/g : /[^0-9\-/:. T]/g;
    const cleaned = latinDigits(raw).replace(allowed, "");
    if (cleaned !== raw) {
      const caret = input.selectionStart;
      nativeValue.set.call(input, cleaned);
      try { input.setSelectionRange(Math.max(0, caret - (raw.length - cleaned.length)), Math.max(0, caret - (raw.length - cleaned.length))); } catch (error) { }
    }
  }, true);
  // Leaving the field (change fires first, in the capture phase, so pages read the tidy value).
  document.addEventListener("change", (event) => {
    const input = event.target;
    const kind = input && input.getAttribute && input.getAttribute("data-field");
    if (!kind) return;
    let value = fieldCanonical(kind, nativeValue.get.call(input));
    if (kind === "number") value = clampNumber(input, value);
    input.classList.toggle("field-invalid", !value && nativeValue.get.call(input).trim() !== "");
    if (value || !nativeValue.get.call(input).trim()) nativeValue.set.call(input, fieldDisplay(kind, value));
  }, true);
  // Arrow keys step numbers, minutes and days.
  document.addEventListener("keydown", (event) => {
    if (event.key !== "ArrowUp" && event.key !== "ArrowDown") return;
    const input = event.target;
    const kind = input && input.getAttribute && input.getAttribute("data-field");
    if (!kind || input.readOnly || input.disabled) return;
    const direction = event.key === "ArrowUp" ? 1 : -1;
    const value = input.value;
    let next = "";
    if (kind === "number") {
      const step = Number(input.getAttribute("step")) || 1;
      next = clampNumber(input, String((Number(value) || 0) + direction * step * (event.shiftKey ? 10 : 1)));
    } else if (kind === "time") {
      const base = value || "09:00";
      const total = (Number(base.slice(0, 2)) * 60 + Number(base.slice(3, 5)) + direction * (event.shiftKey ? 60 : 5) + 1440) % 1440;
      next = pad2(Math.floor(total / 60)) + ":" + pad2(total % 60);
    } else if (kind === "date") {
      const date = value ? new Date(value + "T00:00:00") : new Date();
      date.setDate(date.getDate() + direction);
      next = date.getFullYear() + "-" + pad2(date.getMonth() + 1) + "-" + pad2(date.getDate());
    } else return;
    event.preventDefault();
    input.value = next;
    input.dispatchEvent(new Event("input", { bubbles: true }));
    input.dispatchEvent(new Event("change", { bubbles: true }));
  });

  // ---- Dates and times ------------------------------------------------------------------------------------
  // One formatter for the whole app: Gregorian calendar, Latin digits, month names in the interface language.
  // The result is wrapped in Unicode isolate marks so a date inside Arabic text never reorders ("17/12/2026" can
  // otherwise show as "172026/12/"). Pass { plain: true } for files and exports.
  function toDate(value) {
    if (value instanceof Date) return value;
    if (value === null || value === undefined || value === "") return null;
    if (typeof value === "number") return new Date(value < 1e12 ? value * 1000 : value);
    const text = latinDigits(value).trim();
    if (/^\d+$/.test(text)) return toDate(Number(text));
    // "/Date(1700000000000)/" from .NET serializers
    const dotnet = text.match(/\/Date\((-?\d+)/);
    if (dotnet) return new Date(Number(dotnet[1]));
    const date = new Date(/^\d{4}-\d{2}-\d{2} \d/.test(text) ? text.replace(" ", "T") : text);
    return isNaN(date.getTime()) ? null : date;
  }
  const DATE_STYLES = {
    date: { day: "numeric", month: "short", year: "numeric" },
    day: { day: "numeric", month: "short" },
    weekday: { weekday: "long", day: "numeric", month: "long" },
    time: { hour: "numeric", minute: "2-digit" },
    dateTime: { day: "numeric", month: "short", year: "numeric", hour: "numeric", minute: "2-digit" },
    dayTime: { day: "numeric", month: "short", hour: "numeric", minute: "2-digit" }
  };
  function formatDate(value, style, options) {
    const date = toDate(value);
    if (!date) return "";
    const opts = options || {};
    let key = style || "date";
    if (key === "auto") {
      // Today: the time; this year: day and month with time; older: the full date.
      const now = new Date();
      key = date.toDateString() === now.toDateString() ? "time" : date.getFullYear() === now.getFullYear() ? "dayTime" : "date";
    }
    let text;
    try {
      text = new Intl.DateTimeFormat(locale(), DATE_STYLES[key] || DATE_STYLES.date).format(date);
    } catch (error) {
      text = date.toISOString().slice(0, 16).replace("T", " ");
    }
    text = latinDigits(text);
    return opts.plain ? text : "\u2068" + text + "\u2069";
  }

  function confirmAction(title, body, label, callback) {
    showModal(title, body, [
      { label: t("modal.cancel") },
      { label: label, kind: "danger", onClick: callback }
    ]);
  }

  function promptAction(title, label, value, callback) {
    const body = showModal(title, "", [
      { label: t("modal.cancel") },
      { label: t("modal.save"), kind: "primary", onClick: (element) => {
        const input = element.querySelector("input");
        if (!input || !input.value.trim()) return false;
        callback(input.value.trim());
      } }
    ]);
    body.innerHTML = `<label class="field"><span>${esc(label)}</span><input type="text" value="${esc(value || "")}" maxlength="80"></label>`;
    const input = body.querySelector("input");
    if (input) { input.focus(); input.select(); }
  }

  function saveAdvancedSettings() {
    const linkPreviews = document.getElementById("adv-link-previews");
    const filterNumbers = document.getElementById("adv-filter-numbers");
    const mapsLayout = document.getElementById("adv-maps-layout");
    const scrollDelay = document.getElementById("adv-scroll-delay");
    const countryCode = document.getElementById("adv-country-code");
    const autoPrefix = document.getElementById("adv-auto-prefix");
    const adv = state.advanced || {};
    const payload = {
      disableLinkPreview: linkPreviews ? linkPreviews.checked : adv.disableLinkPreview !== false,
      filterNumbers: filterNumbers ? filterNumbers.checked : adv.filterNumbers !== false,
      mapsLayout: mapsLayout ? Number(mapsLayout.value) || 1 : Number(adv.mapsLayout) || 1,
      scrollDelay: scrollDelay ? Math.max(1, Math.min(60, Number(scrollDelay.value) || 2)) : Number(adv.scrollDelay) || 2,
      countryCode: countryCode ? countryCode.value.replace(/[^0-9]/g, "").slice(0, 4) || "966" : String(adv.countryCode || "966"),
      autoPrefixLocalNumbers: autoPrefix ? autoPrefix.checked : adv.autoPrefixLocalNumbers !== false
    };
    if (scrollDelay) scrollDelay.value = payload.scrollDelay;
    if (countryCode) countryCode.value = payload.countryCode;
    bridge.send("save-advanced", payload).then(() => {
      state.advanced = Object.assign({}, state.advanced, payload);
      toast(t("settings.advancedSaved"), "success");
    }).catch((error) => errorToast(error));
  }

  function savePace(preset, custom) {
    const payload = Object.assign({ preset }, custom || {});
    return bridge.send("campaign.pace-save", payload).then((data) => {
      state.campaign.pace = normalizePace(data && data.pace);
      logActivity("pacingSaved");
      toast(t("pace.saved", { pace: paceName(state.campaign.pace.preset) }), "success");
      if (route === "settings") render();
    }).catch((error) => errorToast(error));
  }

  function saveCustomPace() {
    const read = (id) => {
      const element = document.getElementById(id);
      const value = element ? Number(String(element.value).replace(/[٠-٩]/g, (d) => "٠١٢٣٤٥٦٧٨٩".indexOf(d))) : NaN;
      return Number.isFinite(value) ? Math.trunc(value) : NaN;
    };
    const custom = { waitFrom: read("pace-wait-from"), waitTo: read("pace-wait-to"), pauseEvery: read("pace-every"), pauseFrom: read("pace-pause-from") * 60, pauseTo: read("pace-pause-to") * 60 };
    const valid = custom.waitFrom >= 1 && custom.waitTo >= custom.waitFrom && custom.waitTo <= 3600
      && custom.pauseEvery >= 1 && custom.pauseEvery <= 1000
      && custom.pauseFrom >= 60 && custom.pauseTo >= custom.pauseFrom && custom.pauseTo <= 3600;
    if (!valid) {
      toast(t("pace.invalid"), "warning");
      return;
    }
    savePace("custom", custom);
  }

  function paceSettingsHtml() {
    const pace = state.campaign.pace;
    const cards = ["safe", "normal", "fast"].map((preset) => {
      const values = Object.assign({ preset }, PACE_PRESETS[preset]);
      const active = pace.preset === preset;
      return `<button type="button" role="radio" aria-checked="${active}" class="pace-option${active ? " active" : ""}" data-action="set-pace" data-pace="${preset}">
        <span class="pace-option-head"><strong>${esc(paceName(preset))}</strong>${preset === "safe" ? `<span class="badge default">${esc(t("pace.recommended"))}</span>` : ""}</span>
        <small>${esc(t("pace." + preset + "Desc"))}</small>
        <span class="pace-option-detail">${esc(paceDetail(values))}</span>
      </button>`;
    }).join("");
    const custom = pace.preset === "custom" ? pace : Object.assign({ preset: "custom" }, PACE_PRESETS[pace.preset]);
    const minutes = (seconds) => Math.max(1, Math.round(seconds / 60));
    const field = (id, label, value, unit, max) => `<label class="field"><span>${esc(label)}</span><span class="launch-inline"><input class="select" id="${id}" type="number" min="1" max="${max}" step="1" inputmode="numeric" dir="ltr" value="${value}"><span class="muted">${esc(unit)}</span></span></label>`;
    return settingsCard(t("pace.title"), t("pace.subtitle"),
      `<div class="pace-options" role="radiogroup" aria-label="${esc(t("pace.title"))}">${cards}</div>
      ${pace.preset === "custom" ? `<div class="notice mt-12">${icon("gauge")}<span>${esc(t("pace.customActive", { detail: paceDetail(pace) }))}</span></div>` : ""}
      <details class="launch-advanced mt-12"${pace.preset === "custom" ? " open" : ""}>
        <summary>${icon("chevron")}${esc(t("pace.customTitle"))}</summary>
        <div class="launch-advanced-body">
          <div class="field-grid">
            ${field("pace-wait-from", t("pace.waitFrom"), custom.waitFrom, t("pace.seconds"), 3600)}
            ${field("pace-wait-to", t("pace.waitTo"), custom.waitTo, t("pace.seconds"), 3600)}
            ${field("pace-every", t("pace.every"), custom.pauseEvery, t("pace.messages"), 1000)}
            <span></span>
            ${field("pace-pause-from", t("pace.pauseFrom"), minutes(custom.pauseFrom), t("pace.minutes"), 60)}
            ${field("pace-pause-to", t("pace.pauseTo"), minutes(custom.pauseTo), t("pace.minutes"), 60)}
          </div>
          <button type="button" class="button secondary small mt-12" data-action="save-custom-pace">${esc(t("pace.saveCustom"))}</button>
        </div>
      </details>
      <p class="launch-hint mt-12">${esc(t("pace.appliesTo"))}</p>`);
  }

  function loadAccounts() {
    if (loadingAccounts) return;
    loadingAccounts = true;
    render();
    bridge.send("list-accounts", {}).then((data) => {
      accountsCache = Array.isArray(data.accounts) ? data.accounts : [];
      loadingAccounts = false;
      ccRender();
    }).catch(() => {
      loadingAccounts = false;
      accountsCache = [];
      ccRender();
    });
  }

  function openTool(id) {
    recentsAdd(id);
    const tool = toolById(id);
    if (tool) logActivity("toolOpened", { value: toolTitle(tool) });
    bridge.send("open-tool", { id: id, title: tool ? toolTitle(tool) : id }).catch((error) => errorToast(error));
  }

  function recentsAdd(id) {
    recentTools = [id].concat(recentTools.filter((item) => item !== id)).slice(0, 5);
    saveJson(RECENT_KEY, recentTools);
  }

  function moveFavorite(id, toIndex) {
    const from = favorites.indexOf(id);
    if (from < 0) return;
    const next = favorites.filter((item) => item !== id);
    next.splice(Math.max(0, Math.min(next.length, toIndex)), 0, id);
    favorites = next;
    saveJson(FAVORITES_KEY, favorites);
    renderChrome();
    const moved = document.querySelector(`.nav-fav[data-fav-id="${CSS.escape(id)}"] .nav-item`);
    if (moved) moved.focus();
  }

  function toggleFavorite(id) {
    favorites = favorites.indexOf(id) >= 0 ? favorites.filter((item) => item !== id) : favorites.concat(id);
    saveJson(FAVORITES_KEY, favorites);
    render();
  }

  function saveTemplate() {
    const text = (state.messages[audience] || [])[variant] || "";
    if (!text.trim()) {
      toast(t("campaigns.noMessages"), "warning");
      return;
    }
    promptAction(t("composer.saveTemplate"), t("composer.templateName"), "", (name) => {
      templates.unshift({ id: "tpl_" + Date.now(), name: name, text: text, audience: audience, updated: Date.now() });
      saveJson(TEMPLATES_KEY, templates);
      logActivity("templateSaved", { value: name });
      toast(t("composer.templateSaved"), "success");
      render();
    });
  }

  function deleteSelectedTemplate() {
    const select = document.getElementById("template-select");
    const id = select && select.value;
    if (!id) {
      toast(t("composer.templateNone"), "info");
      return;
    }
    if (id.indexOf("lib:") === 0) {
      toast(t("composer.tplLibraryManage"), "info");
      return;
    }
    const found = templates.find((item) => item.id === id);
    if (!found) return;
    confirmAction(t("common.delete"), found.name, t("modal.remove"), () => {
      templates = templates.filter((item) => item.id !== id);
      saveJson(TEMPLATES_KEY, templates);
      toast(t("composer.templateDeleted"), "success");
      render();
    });
  }

  // 1.0.23: account pages and the Overview follow the live account list.
  window.addEventListener("yajes:accounts-changed", (event) => {
    const list = (event.detail && event.detail.accounts) || [];
    const known = (accountsCache || []).map((a) => a.sessionId).sort().join(",");
    const now = list.map((a) => a.sessionId).sort().join(",");
    if (accountsCache !== null && known !== now) {
      refreshAccounts();
      return;
    }
    if (route === "accounts" || route === "settings" || route === "home") {
      try { ccRender(); } catch (error) { }
    }
    // 1.0.33: Home's WhatsApp numbers panel shows each number's live status as soon as it is known.
    if (route === "home" && !modalLayer.classList.contains("open")) render();
  });

  function refreshAccounts() {
    accountsCache = null;
    if (route === "accounts") loadAccounts();
  }

  function setDefaultAccount(id) {
    if (!id) return;
    bridge.send("set-default-account", { id: id }).then(() => {
      if (accountsCache) {
        accountsCache = accountsCache.map((account) => Object.assign({}, account, { isDefault: account.id === id }));
      }
      logActivity("accountsOpened", { value: t("accounts.defaultSet") });
      toast(t("accounts.defaultSet"), "success");
      render();
    }).catch((error) => errorToast(error));
  }

  function openAccountSession(sessionId) {
    bridge.send("open-account", { sessionId: sessionId || "" }).catch((error) => errorToast(error));
  }

  function openAddAccount() {
    const body = showModal(t("accounts.addTitle"), t("accounts.addBody"), [
      { label: t("modal.cancel") },
      { label: t("accounts.add"), kind: "primary", onClick: (element) => {
        const input = element.querySelector("#account-name");
        const name = input ? input.value.trim() : "";
        if (!name) {
          toast(t("accounts.addNameRequired"), "error");
          return false;
        }
        bridge.send("add-account", { name: name }).then(() => {
          toast(t("accounts.addSuccess"), "success");
          refreshAccounts();
        }).catch((error) => errorToast(error));
      } }
    ]);
    body.innerHTML = `<label class="field"><span>${esc(t("accounts.addName"))}</span><input id="account-name" type="text" maxlength="20" placeholder="${esc(t("accounts.addNameHint"))}" autocomplete="off"></label>`;
    const input = body.querySelector("#account-name");
    if (input) input.focus();
  }

  function openAccountProxy(sessionId, name) {
    if (!sessionId) return;
    const account = (accountsCache || []).find((item) => item.sessionId === sessionId) || {};
    let server = "";
    let port = "";
    if (account.proxy) {
      const parts = String(account.proxy).split(":");
      server = parts[0] || "";
      port = parts[1] || "";
    }
    const body = showModal(t("accounts.proxyTitle") + " — " + name, t("accounts.proxyBody"), [
      { label: t("modal.cancel") },
      { label: t("accounts.proxySave"), kind: "primary", onClick: (element) => {
        const value = (id) => {
          const input = element.querySelector("#" + id);
          return input ? input.value.trim() : "";
        };
        const enabledInput = element.querySelector("#proxy-enabled");
        bridge.send("account-save-proxy", {
          sessionId: sessionId,
          server: value("proxy-server"),
          port: value("proxy-port"),
          user: value("proxy-user"),
          password: value("proxy-password"),
          enabled: enabledInput ? enabledInput.checked : false
        }).then(() => {
          toast(t("accounts.proxySaved"), "success");
          refreshAccounts();
        }).catch((error) => errorToast(error));
      } }
    ]);
    body.innerHTML = `<div class="field-grid">
      <label class="field"><span>${esc(t("accounts.proxyServer"))}</span><input id="proxy-server" type="text" dir="ltr" value="${esc(server)}" placeholder="127.0.0.1"></label>
      <label class="field"><span>${esc(t("accounts.proxyPort"))}</span><input id="proxy-port" type="text" dir="ltr" value="${esc(port)}" placeholder="8080"></label>
      <label class="field"><span>${esc(t("accounts.proxyUser"))}</span><input id="proxy-user" type="text" dir="ltr" autocomplete="off"></label>
      <label class="field"><span>${esc(t("accounts.proxyPassword"))}</span><input id="proxy-password" type="password" dir="ltr" autocomplete="off"></label>
    </div>
    <label class="check-row"><input id="proxy-enabled" type="checkbox" ${account.proxy ? "checked" : ""}><span>${esc(t("accounts.proxyEnabled"))}</span></label>`;
  }

  function deleteAccount(sessionId, name) {
    if (!sessionId) return;
    confirmAction(t("accounts.deleteTitle"), t("accounts.deleteBody"), t("modal.remove"), () => {
      bridge.send("delete-account", { sessionId: sessionId }).then(() => {
        toast(t("accounts.deleted"), "success");
        refreshAccounts();
      }).catch((error) => errorToast(error));
    });
  }

  // External links go only to Yajes Plus's own site and support address.
  function openSite(url) {
    const target = url === "help" ? appLinks().help : url === "terms" ? termsUrl() : siteUrl();
    if (!target) return;
    try { window.open(target, "_blank"); } catch (error) { }
  }

  function openFolder() {
    bridge.send("open-folder", {}).then(() => {
      logActivity("folderOpened");
      toast(t("settings.folderOpened"), "success");
    }).catch(() => toast(t("settings.folderFailed"), "error"));
  }

  function setLanguage(language) {
    const next = language === "ar" ? "ar" : "en";
    if (next === state.language) return;
    state.language = next;
    prefs.language = next;
    saveJson(PREFS_KEY, prefs);
    logActivity("languageChanged", { value: languageLabel(next) });
    applyStaticText();
    render();
    bridge.send("set-language", { language: next }).catch((error) => errorToast(error));
    toast(t("settings.langChanged", { language: languageLabel(next) }), "success");
  }

  function languageLabel(code) {
    return code === "ar" ? "العربية" : "English";
  }

  function setPreference(key, value) {
    prefs[key] = value;
    saveJson(PREFS_KEY, prefs);
    applyPreferences();
    render();
  }

  function resetPreferences() {
    prefs.reduceMotion = false;
    prefs.compact = false;
    prefs.sidebarCollapsed = false;
    prefs.theme = "light";
    prefs.accent = "yajes";
    saveJson(PREFS_KEY, prefs);
    closeMobileNav();
    applyPreferences();
    render();
    toast(t("settings.resetDone"), "success");
  }

  function openAdvanced() {
    logActivity("settingsOpened");
    bridge.send("open-settings", {}).catch((error) => errorToast(error));
  }

  function openBrowser() {
    logActivity("browserOpened");
    bridge.send("open-whatsapp", {}).catch((error) => errorToast(error));
  }

  function connect() {
    if (connectionKey() === "connected") {
      navigate("accounts");
    } else {
      openBrowser();
    }
  }

  function handleAction(action, element) {
    const externalActions = (window.YAJES && window.YAJES.toolActions) || {};
    if (externalActions[action]) {
      externalActions[action](element);
      return;
    }
    switch (action) {
      case "x21-sb-run": runSandbox(); break;
      case "x21-ai-open": openAiSettings(); break;
      case "x21-update-now": checkForUpdates(false, true); break;
      case "license-activate": bridge.send("license.activate", {}, 600000).catch(() => {}); break;
      case "toggle-sidebar":
        if (window.innerWidth > 1000) {
          prefs.sidebarCollapsed = !prefs.sidebarCollapsed;
          saveJson(PREFS_KEY, prefs);
          applyPreferences();
        } else if (nav.classList.contains("open")) {
          closeMobileNav();
        } else {
          nav.classList.add("open");
          openLayer(nav, { trigger: element, onClose: () => nav.classList.remove("open") });
        }
        break;
      case "search": openPalette(); break;
      case "toggle-theme": setPreference("theme", prefs.theme === "dark" ? "light" : "dark"); break;
      case "connect": connect(); break;
      case "open-browser": openBrowser(); break;
      case "aud-campaign": openLaunchPanel(element && element.getAttribute("data-kind") === "groups" ? "groups" : "contacts"); break;
      case "aud-go": showAudience(element && element.getAttribute("data-kind")); break;
      case "open-settings": navigate("settings"); break;
      case "open-profile": settingsTab = "general"; navigate("settings"); break;
      case "open-accounts": navigate("accounts"); break;
      case "show-groups": contactsAudience = "groups"; contactsQuery = ""; navigate("contacts"); break;
      case "open-site": openSite(element.getAttribute("data-url")); break;
      case "open-tool": openTool(element.getAttribute("data-tool-id")); break;
      case "favorite": toggleFavorite(element.getAttribute("data-favorite")); break;
      case "ux25-toggle-advanced": prefs.navAdvancedOpen = !(element.getAttribute("aria-expanded") === "true"); if (!prefs.navAdvancedOpen && screenOf(route).advanced) prefs.navAdvancedOpen = true; saveJson(PREFS_KEY, prefs); renderChrome(); break;
      case "ux25-toggle-preview": prefs.composerPreview = prefs.composerPreview === false; saveJson(PREFS_KEY, prefs); render(); break;
      case "ux25-health-toggle": prefs.homeHealthOpen = !prefs.homeHealthOpen; saveJson(PREFS_KEY, prefs); render(); break;
      case "ux25-sync-now": homeSafetyAt = 0; homeAccountsAt = 0; loadHomeHealth(); break;
      case "toggle-favorites": toolFavoritesOnly = !toolFavoritesOnly; toolCategory = "all"; render(); break;
      case "tools-clear-search": toolQuery = ""; render(); { const box = document.getElementById("tool-search"); if (box) box.focus(); } break;
      case "tools-show-all": toolQuery = ""; toolCategory = "all"; toolFavoritesOnly = false; render(); break;
      case "set-theme": setPreference("theme", element.getAttribute("data-theme") === "dark" ? "dark" : "light"); break;
      case "avatar-choose": { const input = document.getElementById("profile-avatar"); if (input) { input.value = ""; input.click(); } break; }
      case "avatar-remove": delete prefs.avatar; saveJson(PREFS_KEY, prefs); render(); break;
      case "open-activity": settingsTab = "activity"; navigate("settings"); break;
      case "set-accent": setPreference("accent", accentId(element && element.dataset.accent)); break;
      case "reset-prefs": resetPreferences(); break;
      case "blocklist-save": saveBlockList(); break;
      case "queue-resume": resumeQueued(element.getAttribute("data-id")); break;
      case "queue-discard": discardQueued(element.getAttribute("data-id")); break;
      case "save-template": saveTemplate(); break;
      case "ux19-test-composer": testComposer(element); break;
      case "ux19-test-launch": testLaunch(element); break;
      case "ux19-gs-hide": hideGetStarted(); break;
      case "delete-template": deleteSelectedTemplate(); break;
      case "insert-toggle": popover(element, document.getElementById("insert-menu")); break;
      case "insert-var": {
        const menu = document.getElementById("insert-menu");
        const entry = menu && layerStack.find((item) => item.element === menu);
        if (entry) { entry.focusBefore = null; entry.close("pick"); } else if (menu) menu.classList.remove("open");
        insertVariable(element.getAttribute("data-token"));
        break;
      }
      case "ui2-source": setSendSource(element.getAttribute("data-value")); break;
      case "ui2-paste-clipboard": pasteNumbersFromClipboard(); break;
      case "preview-expand": previewExpanded = !previewExpanded; updatePreviewBubble(); break;
      case "open-buttons": openButtonsModal(); break;
      case "emoji-toggle": popover(element, document.getElementById("emoji-panel")); break;
      case "insert-emoji": {
        // Close first (focus goes back to the picker button), then put the emoji where the caret was.
        const panel = document.getElementById("emoji-panel");
        const entry = layerStack.find((item) => item.element === panel);
        if (entry) { entry.focusBefore = null; entry.close("pick"); } else if (panel) panel.classList.remove("open");
        insertComposerText(element.getAttribute("data-emoji") || "");
        break;
      }
      case "clear-message": clearMessage(); break;
      case "compose3-add-variation": addVariation(); break;
      case "compose3-remove-variation": removeVariation(Number(element.getAttribute("data-index")) || 0); break;
      case "attach-toggle": toggleAttachMenu(element); break;
      case "attach-file": attachFile(element.getAttribute("data-kind") || "image"); break;
      case "attach-remove": removeAttachment(element.getAttribute("data-id") || ""); break;
      case "open-pace-settings":
        settingsTab = "sending";
        if (modalLayer.classList.contains("open")) closeModal();
        navigate("settings");
        break;
      case "set-pace": savePace(element.getAttribute("data-pace") || "normal"); break;
      case "cc-safety-pause": ccSafetyToggle(true); break;
      case "open-control-center": settingsTab = "general"; navigate("settings"); break;
      case "cc-safety-resume": ccSafetyToggle(false); break;
      case "save-custom-pace": saveCustomPace(); break;
      case "launch-when": launch.when = element.getAttribute("data-value") === "later" ? "later" : "now"; renderLaunchPanel(); break;
      case "launch-rotate": launch.rotate = element.getAttribute("data-value") !== "all"; launch.advancedOpen = true; renderLaunchPanel(); break;
      case "launch-start": startLaunch(); break;
      case "launch-reload": launch.audience = ""; loadLaunchInfo(); renderLaunchPanel(); break;
      case "pause-campaign": bridge.send("pause-campaign", {}).catch((error) => errorToast(error)); break;
      case "stop-campaign": bridge.send("stop-campaign", {}).catch((error) => errorToast(error)); break;
      case "import-contacts":
        // Import wizard (contacts-plus.js): column choice and counts before anything is added. Direct import until it loads.
        if (window.YAJES.importWizard) window.YAJES.importWizard.open(); else importRows("import-contacts", false);
        break;
      case "whatsapp-sync": syncWhatsApp(); break;
      case "recent-add": addRecentContact(element.getAttribute("data-phone"), element.getAttribute("data-name")); break;
      case "window-minimize": bridge.send("window-minimize", {}).catch((error) => errorToast(error)); break;
      case "window-toggle-maximize": bridge.send("window-toggle-maximize", {}).catch((error) => errorToast(error)); break;
      case "window-close": bridge.send("window-close", {}).catch((error) => errorToast(error)); break;
      case "contact-edit": editContact(Number(element.getAttribute("data-row"))); break;
      case "contact-delete": deleteContact(Number(element.getAttribute("data-row"))); break;
      case "import-groups": importRows("import-groups", true); break;
      case "paste-contacts": openPasteContacts(); break;
      case "download-template": bridge.send("download-template", {}).catch((error) => errorToast(error)); break;
      case "download-group-template": bridge.send("download-group-template", {}).catch((error) => errorToast(error)); break;
      case "export-contacts": exportContacts(); break;
      case "clear-contacts": clearRows("contacts"); break;
      case "clear-groups": clearRows("groups"); break;
      case "open-folder": openFolder(); break;
      case "check-updates": checkForUpdates(false); break;
      case "install-update": installUpdate(); break;
      case "open-advanced": openAdvanced(); break;
      case "add-account": openAddAccount(); break;
      case "account-proxy": openAccountProxy(element.getAttribute("data-account-session"), element.getAttribute("data-account-name")); break;
      case "set-default-account": setDefaultAccount(element.getAttribute("data-account-id")); break;
      case "open-account": openAccountSession(element.getAttribute("data-account-session")); break;
      case "delete-account": deleteAccount(element.getAttribute("data-account-session"), element.getAttribute("data-account-name")); break;
      case "contact-csv-upload": uploadContactCsv(); break;
      case "contact-csv-paste": openContactCsvPaste(); break;
      case "contact-csv-generate": openContactCsvGenerate(); break;
      case "contact-csv-export": exportContactCsv(); break;
      case "contact-csv-clear": clearContactCsv(); break;
      case "contact-csv-rename": renameContactCsv(element); break;
      case "contact-csv-page": contactCsvState.page = Math.max(0, Number(element.getAttribute("data-page")) || 0); refreshContactCsvResults(); break;
      case "group-members-open": logActivity("browserOpened"); bridge.send("open-whatsapp", {}).catch((error) => errorToast(error)); break;
      case "group-members-load": loadGroupMembers(element.getAttribute("data-mode") || "group"); break;
      case "group-members-select-all": {
        const filtered = groupMembersFiltered();
        const allSelected = filtered.length > 0 && filtered.every((group) => groupMembersState.selected.has(group.id));
        filtered.forEach((group) => { if (allSelected) groupMembersState.selected.delete(group.id); else groupMembersState.selected.add(group.id); });
        render();
        break;
      }
      case "group-members-extract": extractGroupMembers(); break;
      case "group-members-save": saveGroupMembers(); break;
      case "group-members-reset": resetGroupMembers(); break;
      case "clear-activity": confirmAction(t("activity.clear"), t("activity.subtitle"), t("modal.remove"), () => {
        activity = []; saveJson(ACTIVITY_KEY, activity); render(); toast(t("activity.cleared"), "success");
      }); break;
      case "export-activity": exportActivityCsv(); break;
      case "google-connect": googleConnect(); break;
      case "google-cancel": bridge.send("google.cancel", {}).catch(() => { }); break;
      case "google-disconnect": googleDisconnect(); break;
      case "google-privacy": bridge.send("google.open", { url: termsUrl() }).catch(() => { }); break;
      case "google-menu": openGoogleMenu(element.getAttribute("data-source") || "contacts"); break;
      case "google-follow": openFollowUp(element.getAttribute("data-name") || "", element.getAttribute("data-phone") || ""); break;
      case "google-save-leads": googleSaveContacts("leads"); break;
      case "google-sheets-leads": googleExportSheet("leads"); break;
      case "google-sheets-campaign": googleExportSheet("campaigns", element.getAttribute("data-id") || ""); break;
      case "save-broadcast-report": saveBroadcastReport(element.getAttribute("data-id")); break;
      default: break;
    }
  }

  function syncWhatsApp() {
    const kind = contactsAudience === "recent" ? "recent" : contactsAudience === "groups" ? "groups" : "contacts";
    const command = kind === "recent" ? "whatsapp-sync.recent" : kind === "groups" ? "whatsapp-sync.groups" : "whatsapp-sync.contacts";
    toast(t(kind === "recent" ? "contacts.syncingRecent" : kind === "groups" ? "contacts.syncingGroups" : "contacts.syncingContacts"), "info");
    bridge.send(command, {}, 240000).then((data) => {
      const count = data && typeof data.count === "number" ? data.count : (data && Array.isArray(data.rows) ? data.rows.length : 0);
      toast(t("contacts.synced", { count: num(count) }), "success");
    }).catch((error) => errorToast(error));
  }

  const autoSyncInFlight = { contacts: false, groups: false, recent: false };
  function autoSyncAudience(kind) {
    if (!kind || autoSyncInFlight[kind] || connectionKey() !== "connected") return;
    const list = kind === "recent" ? state.recentChats : kind === "groups" ? state.groups : state.contacts;
    if (list && list.length) return;
    const command = kind === "recent" ? "whatsapp-sync.recent" : kind === "groups" ? "whatsapp-sync.groups" : "whatsapp-sync.contacts";
    autoSyncInFlight[kind] = true;
    bridge.send(command, {}, 240000).then((data) => {
      if (kind === "recent" && data && Array.isArray(data.rows) && data.rows.length) state.recentChats = data.rows;
      if (route === "contacts" && contactsAudience === kind) render();
    }).catch(() => { }).finally(() => { autoSyncInFlight[kind] = false; });
  }

  function addRecentContact(phone, name) {
    if (!phone) return;
    bridge.send("whatsapp-sync.add-recent", { phone: phone, name: name || "" }).then((data) => {
      toast(t(data && data.exists ? "contacts.alreadyAdded" : "contacts.added"), data && data.exists ? "info" : "success");
    }).catch((error) => errorToast(error));
  }

  function importRows(command, groups) {
    // Any file type is read in C# (YajesForm.FileImport.cs); the result says what was added and what was skipped.
    bridge.send(command, {}, 600000).then((data) => {
      if (!data || data.cancelled) return;
      const added = Number(data.added) || 0;
      const parts = [];
      if (added > 0) parts.push(t(groups ? "import.addedGroups" : "import.added", { count: num(added) }));
      if (data.duplicates) parts.push(t("import.duplicates", { count: num(data.duplicates) }));
      if (data.invalid) parts.push(t("import.invalid", { count: num(data.invalid) }));
      if (data.existing) parts.push(t("import.existing", { count: num(data.existing) }));
      if (data.overLimit) parts.push(t("import.overLimit", { count: num(data.overLimit) }));
      if (added > 0) {
        logActivity(groups ? "importGroups" : "importContacts", { value: String(added) });
        toast(parts.join(" · "), "success");
      } else if (parts.length) {
        toast(t(groups ? "import.noneGroups" : "import.none") + ": " + parts.join(" · "), "info");
      } else {
        toast(t(groups ? "import.noGroups" : "import.noNumbers"), "warning");
      }
    }).catch((error) => errorToast(error));
  }

  function openPasteContacts() {
    window.YAJES.pasteNumbers.open({
      title: t("contacts.pasteTitle"),
      body: t("contacts.pasteBody"),
      target: "contacts",
      commit: (text) => bridge.send("paste-contacts", { text }, 120000),
      done: (data) => { if (data.added) logActivity("importContacts", { value: String(data.added) }); }
    });
  }

  function exportContacts() {
    if (!state.counts.contacts) {
      toast(t("contacts.exportEmpty"), "warning");
      return;
    }
    bridge.send("export-contacts", {}).then((data) => {
      if (!data || data.cancelled || !data.path) return;
      logActivity("exportContacts", { value: data.path });
      toast(t("contacts.exported", { path: data.path }), "success");
    }).catch((error) => errorToast(error));
  }

  function clearRows(kind) {
    const isGroups = kind === "groups";
    const count = isGroups ? state.counts.groups : state.counts.contacts;
    if (!count) return;
    confirmAction(t(isGroups ? "contacts.clearGroupsTitle" : "contacts.clearTitle"), t(isGroups ? "contacts.clearGroupsBody" : "contacts.clearBody"), t("modal.remove"), () => {
      bridge.send(isGroups ? "clear-groups" : "clear-contacts", {}).then(() => {
        logActivity(isGroups ? "clearGroups" : "clearContacts");
        toast(t(isGroups ? "contacts.groupsCleared" : "contacts.cleared"), "success");
        if (isGroups) { state.groups = []; state.counts.groups = 0; }
        else { state.contacts = []; state.counts.contacts = 0; }
        render();
      }).catch((error) => errorToast(error));
    });
  }

  function insertVariable(token) {
    const textarea = document.getElementById("composer-text");
    if (!textarea) return;
    const start = textarea.selectionStart || 0;
    const end = textarea.selectionEnd || 0;
    textarea.value = textarea.value.slice(0, start) + token + textarea.value.slice(end);
    textarea.selectionStart = textarea.selectionEnd = start + token.length;
    textarea.focus();
    updateComposerPreview();
    clearTimeout(composerSaveTimer);
    composerSaveTimer = setTimeout(saveComposer, 400);
  }

  function addVariation() {
    const next = shownVariants();
    if (next >= 5) return;
    saveComposer();
    extraVariants[audience] = next + 1;
    variant = next;
    previewExpanded = false;
    render();
    const textarea = composerTextarea();
    if (textarea) textarea.focus();
  }

  // Empties one variation slot (text, files and buttons) so the engine skips it, then shows the main message.
  function removeVariation(index) {
    if (index < 1 || index > 4) return;
    const target = { audience, index };
    const key = target.audience + ":" + index;
    const finish = () => {
      if (state.messages[target.audience]) state.messages[target.audience][index] = "";
      extraVariants[target.audience] = 0;
      if (audience === target.audience) variant = 0;
      if (isComposeRoute()) render();
    };
    const files = (state.campaign.attachments[key] || []).slice();
    const hasContent = String(((state.messages[target.audience] || [])[index]) || "").trim() || files.length || (composerButtons[key] || []).length;
    const run = () => {
      const jobs = [bridge.send("save-message", { audience: target.audience, variant: index, text: "" })];
      files.forEach((item) => jobs.push(bridge.send("campaign.attachment-remove", { audience: target.audience, variant: index, id: item.id }).catch(() => null)));
      if ((composerButtons[key] || []).length) {
        jobs.push(bridge.send("save-buttons", { audience: target.audience, variant: index, title: "", footer: "", buttons: [] }).then(() => {
          delete composerButtons[key];
          delete composerButtonMeta[key];
        }));
      }
      Promise.all(jobs).then(() => {
        delete state.campaign.attachments[key];
        finish();
      }).catch((error) => errorToast(error));
    };
    if (!hasContent) { finish(); return; }
    confirmAction(t("compose3.removeVariationTitle"), t("compose3.removeVariationBody", { n: num(index + 1) }), t("modal.remove"), run);
  }

  function clearMessage() {
    const textarea = document.getElementById("composer-text");
    if (!textarea || !textarea.value.trim()) return;
    confirmAction(t("composer.clearConfirm"), t("composer.clearConfirmBody"), t("modal.remove"), () => {
      textarea.value = "";
      updateComposerPreview();
      saveComposer();
      logActivity("messageCleared");
      toast(t("composer.clear"), "success");
    });
  }

  let paletteCloseLayer = null;
  function openPalette() {
    if (paletteOpen) return;
    paletteFocusBefore = document.activeElement;
    paletteOpen = true;
    palette.classList.add("open");
    palette.setAttribute("aria-hidden", "false");
    // Search covers pages, tools, Settings items and synonyms in both languages (shell.js builds the index).
    const finder = window.YAJES.search || null;
    const pages = [
      { id: "home", title: t("x21.screen.overview"), icon: "home" },
      { id: "composer", title: t("nav.composer"), icon: "compose" },
      { id: "auto-reply", title: t("x21.tab.rules"), icon: "bot" },
      { id: "contacts", title: t("nav.contacts"), icon: "contacts" },
      { id: "campaigns", title: t("ui2.tab.send"), icon: "send" },
      { id: "broadcast", title: t("nav.campaigns"), icon: "campaigns" },
      { id: "leads", title: t("nav.leads"), icon: "map" },
      { id: "ai-reply", title: t("nav.ai"), icon: "spark" },
      { id: "tools", title: t("nav.tools"), icon: "tools" },
      { id: "accounts", title: t("nav.accounts"), icon: "device" },
      { id: "settings", title: t("nav.settings"), icon: "settings" }
    ].map((page) => Object.assign({ type: "page", keywords: finder ? finder.keywords("page", page.id) : "" }, page));
    const seen = new Set(pages.map((page) => page.id));
    const tools = state.tools.filter((tool) => !seen.has(tool.id))
      .map((tool) => ({ id: tool.id, title: toolTitle(tool), type: "tool", icon: categoryIcon(tool.category, tool.id), keywords: toolDescription(tool) + " " + (finder ? finder.keywords("tool", tool.id, tool) : "") }));
    const settingItems = finder ? finder.settings().map((item) => ({ id: item.tab, title: item.title, type: "setting", icon: item.icon || "settings", sub: item.sub, keywords: item.keywords })) : [];
    const people = state.contacts.slice(0, 400).map((contact) => ({ id: contact.phone, title: contact.name || formatPhone(contact.phone), type: "contact", icon: "contacts", sub: contact.name ? formatPhone(contact.phone) : "" }));
    const groups = [
      { key: "page", label: t("palette.pages"), items: pages },
      { key: "tool", label: t("palette.tools"), items: tools },
      { key: "setting", label: t("palette.settings"), items: settingItems },
      { key: "contact", label: t("palette.contacts"), items: people }
    ];
    palette.innerHTML = `<div class="command-box" role="dialog" aria-modal="true" aria-label="${esc(t("top.command"))}">
      <div class="command-input">${icon("search")}<input id="palette-input" type="text" role="combobox" aria-expanded="true" aria-controls="palette-results" placeholder="${esc(t("top.command"))}" autocomplete="off" spellcheck="false"><kbd>Esc</kbd></div>
      <div class="command-results" id="palette-results" role="listbox"></div>
    </div>`;
    const input = document.getElementById("palette-input");
    const results = document.getElementById("palette-results");
    const normalize = (value) => latinDigits(String(value || "")).toLowerCase().replace(/[\u064B-\u0652\u0640]/g, "").replace(/[أإآ]/g, "ا").replace(/ة/g, "ه").replace(/ى/g, "ي").trim();
    const choose = (button) => {
      const type = button.getAttribute("data-palette-type");
      const id = button.getAttribute("data-palette-id");
      closePalette(true);
      if (type === "tool") openTool(id);
      else if (type === "setting") { settingsTab = id || "general"; navigate("settings"); }
      else if (type === "contact") { contactsQuery = id || ""; navigate("contacts"); }
      else navigate(id);
    };
    const setActive = (button) => {
      results.querySelectorAll(".command-item.active").forEach((item) => { item.classList.remove("active"); item.setAttribute("aria-selected", "false"); });
      if (!button) { input.removeAttribute("aria-activedescendant"); return; }
      button.classList.add("active");
      button.setAttribute("aria-selected", "true");
      input.setAttribute("aria-activedescendant", button.id);
      button.scrollIntoView({ block: "nearest" });
    };
    const paint = (query) => {
      const q = normalize(query);
      let index = 0;
      const html = groups.map((group) => {
        const limit = q ? 8 : group.key === "page" ? pages.length : group.key === "tool" ? 6 : 0;
        const matches = !q ? group.items.slice(0, limit)
          : finder ? group.items.map((item) => ({ item, score: finder.score(query, item) })).filter((entry) => entry.score > 0).sort((a, b) => b.score - a.score).slice(0, limit).map((entry) => entry.item)
          : group.items.filter((item) => [item.title, item.sub, item.keywords, item.id].some((value) => normalize(value).includes(q))).slice(0, limit);
        if (!matches.length) return "";
        return `<div class="command-group" role="presentation"><div class="command-group-label">${esc(group.label)}</div>${matches.map((item) => `<button type="button" class="command-item" role="option" aria-selected="false" id="palette-item-${index++}" data-palette-type="${esc(item.type)}" data-palette-id="${esc(item.id)}" data-tip="">${icon(item.icon)}<span class="command-title">${esc(item.title)}</span>${item.sub ? `<small><bdi>${esc(item.sub)}</bdi></small>` : ""}</button>`).join("")}</div>`;
      }).join("");
      results.innerHTML = html || `<div class="command-empty">${esc(t("palette.empty"))}</div>`;
      setActive(results.querySelector(".command-item"));
    };
    results.addEventListener("click", (event) => {
      const button = event.target.closest(".command-item");
      if (button) choose(button);
    });
    results.addEventListener("mousemove", (event) => {
      const button = event.target.closest(".command-item");
      if (button && !button.classList.contains("active")) setActive(button);
    });
    input.addEventListener("input", () => paint(input.value));
    input.addEventListener("keydown", (event) => {
      const items = Array.from(results.querySelectorAll(".command-item"));
      const current = items.indexOf(results.querySelector(".command-item.active"));
      if (event.key === "ArrowDown" || event.key === "ArrowUp") {
        event.preventDefault();
        if (!items.length) return;
        const next = event.key === "ArrowDown" ? (current + 1) % items.length : (current - 1 + items.length) % items.length;
        setActive(items[next]);
      } else if (event.key === "Enter") {
        event.preventDefault();
        if (items[current]) choose(items[current]);
      } else if (event.key === "Tab") {
        event.preventDefault();
      }
    });
    paletteCloseLayer = openLayer(palette, { backdrop: palette, focusBefore: paletteFocusBefore, onClose: () => closePaletteNow() });
    paint("");
    requestAnimationFrame(() => input.focus());
  }

  function closePaletteNow() {
    paletteOpen = false;
    paletteCloseLayer = null;
    palette.classList.remove("open");
    palette.setAttribute("aria-hidden", "true");
    palette.innerHTML = "";
    paletteFocusBefore = null;
  }

  // keepFocus: the user picked a result, so the page it opens takes focus instead of the old element.
  function closePalette(keepFocus) {
    if (!paletteCloseLayer) { closePaletteNow(); return; }
    const close = paletteCloseLayer;
    if (keepFocus) {
      const entry = layerStack.find((item) => item.element === palette);
      if (entry) entry.focusBefore = null;
    }
    close("close");
  }

  document.addEventListener("click", (event) => {
    const routeButton = event.target.closest("[data-route]");
    if (routeButton) {
      event.preventDefault();
      const next = routeButton.getAttribute("data-route");
      if (next && next !== route) navigate(next);
      else if (next === route) render();
      return;
    }
    const actionButton = event.target.closest("[data-action]");
    if (actionButton) {
      const action = actionButton.getAttribute("data-action");
      if (action) handleAction(action, actionButton);
      return;
    }
    const sortButton = event.target.closest("[data-sort]");
    if (sortButton) {
      const key = sortButton.getAttribute("data-sort");
      contactsSort = { key: key, direction: contactsSort.key === key ? -contactsSort.direction : 1 };
      render();
      return;
    }
    const favorite = event.target.closest("[data-favorite]");
    if (favorite) {
      event.preventDefault();
      event.stopPropagation();
      toggleFavorite(favorite.getAttribute("data-favorite"));
      return;
    }
    const toolCard = event.target.closest("[data-tool-id]");
    if (toolCard) {
      event.preventDefault();
      openTool(toolCard.getAttribute("data-tool-id"));
      return;
    }
    const formatButton = event.target.closest("[data-format]");
    if (formatButton) {
      wrapComposerSelection(formatButton.getAttribute("data-format"));
      return;
    }
    const audienceButton = event.target.closest("[data-audience]");
    if (audienceButton) {
      const nextAudience = audienceButton.getAttribute("data-audience") === "groups"
        ? "groups"
        : audienceButton.getAttribute("data-audience") === "recent" ? "recent" : "contacts";
      if (route === "contacts") {
        contactsAudience = nextAudience;
        contactsQuery = "";
        contactsSort = { key: "name", direction: 1 };
      } else {
        if (isComposeRoute() && composerSaveTimer) { clearTimeout(composerSaveTimer); composerSaveTimer = null; saveComposer(); }
        audience = nextAudience;
        previewExpanded = false;
        if (route === "composer" || route === "campaigns") variant = 0;
      }
      render();
      if (route === "contacts") autoSyncAudience(nextAudience);
      return;
    }
    const variantButton = event.target.closest("[data-variant]");
    if (variantButton) {
      // Save what was typed in the open variation before the editor switches to another one.
      if (isComposeRoute() && composerSaveTimer) { clearTimeout(composerSaveTimer); composerSaveTimer = null; saveComposer(); }
      variant = Number(variantButton.getAttribute("data-variant")) || 0;
      previewExpanded = false;
      render();
      return;
    }
    const categoryButton = event.target.closest("[data-category]");
    if (categoryButton) {
      toolCategory = categoryButton.getAttribute("data-category") || "all";
      toolFavoritesOnly = false;
      render();
      return;
    }
    const languageButton = event.target.closest("[data-language]");
    if (languageButton) {
      setLanguage(languageButton.getAttribute("data-language"));
      return;
    }
    const langButton = event.target.closest("[data-lang]");
    if (langButton) {
      setLanguage(langButton.getAttribute("data-lang"));
      return;
    }
    const settingsButton = event.target.closest("[data-settings-tab]");
    if (settingsButton) {
      settingsTab = settingsButton.getAttribute("data-settings-tab") || "general";
      if (route !== "settings") navigate("settings"); else render();
      return;
    }
    const navItem = event.target.closest(".nav-item");
    if (navItem) {
      navigate(navItem.getAttribute("data-route"));
    }
  });

  document.addEventListener("keydown", (event) => {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
      event.preventDefault();
      if (paletteOpen) closePalette(); else openPalette();
      return;
    }
    if (event.key === "Escape") {
      // Open dialogs and popovers handle Esc themselves (see Layers); this only folds the narrow-window menu.
      closeMobileNav();
      return;
    }
  });

  // ux20 Tools hub: "/" jumps to the search, Enter opens the best match, Esc clears, Down moves into the list.
  document.addEventListener("keydown", (event) => {
    if (route !== "tools" || event.defaultPrevented || paletteOpen) return;
    const box = document.getElementById("tool-search");
    if (!box) return;
    if (event.target === box) {
      if (event.key === "Enter" && toolQuery.trim()) {
        const best = toolsVisible()[0];
        if (best) { event.preventDefault(); openTool(best.id); }
      } else if (event.key === "Escape" && toolQuery) {
        event.preventDefault();
        event.stopPropagation();
        toolQuery = "";
        render();
        const next = document.getElementById("tool-search");
        if (next) next.focus();
      } else if (event.key === "ArrowDown") {
        const firstTool = content.querySelector(".tool-row .tool-card-open");
        if (firstTool) { event.preventDefault(); firstTool.focus(); }
      }
      return;
    }
    if (event.key === "/" && !event.ctrlKey && !event.metaKey && !event.altKey && !isEditable(document.activeElement) && !layerStack.length) {
      event.preventDefault();
      box.focus();
      box.select();
    }
  }, true);

  // ux20: a tool page's script loads when the pointer or focus rests on its tile, so the click opens it at once.
  let toolPrefetchTimer = null;
  function prefetchToolPage(event) {
    if (route !== "tools" || !event.target || !event.target.closest) return;
    const opener = event.target.closest("[data-tool-route]");
    clearTimeout(toolPrefetchTimer);
    if (!opener) return;
    const name = opener.getAttribute("data-tool-route");
    if (!name || !lazyPending(name)) return;
    toolPrefetchTimer = setTimeout(() => { loadPage(name); }, 180);
  }
  document.addEventListener("pointerover", prefetchToolPage);
  document.addEventListener("focusin", prefetchToolPage);

  // Composer captions and the launch panel are re-created on render; their inputs are handled by delegation.
  document.addEventListener("input", (event) => {
    const captionId = event.target && event.target.getAttribute && event.target.getAttribute("data-attachment-caption");
    if (captionId) saveCaption(captionId, event.target.value);
    else if (event.target && (event.target.id === "launch-name" || event.target.id === "launch-paste")) bindLaunchInputs(event);
  });
  document.addEventListener("change", (event) => { bindLaunchInputs(event); });
  document.addEventListener("toggle", (event) => {
    const details = event.target;
    if (details && details.classList && details.classList.contains("launch-advanced") && details.closest("#launch-panel")) launch.advancedOpen = details.open;
  }, true);

  // Tool search input is re-created on render; filtering is handled by delegation below.
  document.addEventListener("input", (event) => {
    if (event.target && event.target.id === "contact-csv-search") {
      contactCsvState.query = event.target.value;
      contactCsvState.page = 0;
      contactCsvSearch();
      return;
    }
    if (event.target && event.target.id === "gm-search") {
      groupMembersState.query = event.target.value;
      groupMembersSearch();
      return;
    }
    if (event.target && event.target.id === "tool-search") {
      toolQuery = event.target.value;
      toolSearch();
    }
  });
  // 1.0.28: the lists redraw once typing pauses; the query itself is kept on every key.
  const contactCsvSearch = debounce(() => refreshContactCsvResults(), 120);
  const groupMembersSearch = debounce(() => refreshGroupMembersList(), 120);
  const toolSearch = debounce(() => {
    if (route !== "tools") return;
    const field = document.getElementById("tool-search");
    const focus = field && document.activeElement === field ? field.selectionStart : null;
    render();
    const next = document.getElementById("tool-search");
    if (next && focus !== null) { next.focus(); try { next.setSelectionRange(focus, focus); } catch (_) { } }
  }, 150);

  document.addEventListener("change", (event) => {
    const target = event.target;
    if (target && target.matches && target.matches("input[data-group-id]")) {
      const id = target.getAttribute("data-group-id");
      if (target.checked) groupMembersState.selected.add(id);
      else groupMembersState.selected.delete(id);
      updateGroupMembersSelection();
    }
  });

  window.addEventListener("hashchange", () => {
    const hashed = (location.hash || "").replace(/^#/, "");
    if (!hashed || hashed === route) return;
    if (!knownRoute(hashed)) {
      route = "home";
      history.replaceState(null, "", "#home");
      render();
      return;
    }
    const next = resolveRoute(hashed);
    if (next !== hashed) history.replaceState(null, "", "#" + next);
    if (next === route) { render(); return; }
    route = next;
    render();
  });

  // One primary action per screen. A page header button that repeats the empty state's call to action is hidden
  // while the empty state shows; otherwise the empty state's (or the first enabled) primary stays primary and the
  // rest become secondary. Re-runs whenever the page changes, so it follows enabled/disabled updates too.
  function buttonKey(button) {
    return button.getAttribute("data-action") || button.getAttribute("data-route") || button.getAttribute("data-leads-action") || (button.textContent || "").trim();
  }
  function normalizePrimaries() {
    content.querySelectorAll("[data-dup-hidden]").forEach((button) => { button.hidden = false; button.removeAttribute("data-dup-hidden"); });
    content.querySelectorAll(".button[data-demoted]").forEach((button) => { button.classList.add("primary"); button.classList.remove("secondary"); button.removeAttribute("data-demoted"); });
    // 1.0.28: every visibility read happens before any write below, so the page is laid out once, not once per button.
    const all = Array.from(content.querySelectorAll(".button.primary"));
    const shown = new Map();
    all.forEach((button) => shown.set(button, button.offsetParent !== null && !button.closest(".modal")));
    const visible = (button) => shown.has(button) ? shown.get(button) : button.offsetParent !== null && !button.closest(".modal");
    const empties = Array.from(content.querySelectorAll(".empty-state .button.primary")).filter(visible);
    const emptyKeys = empties.map(buttonKey);
    const duplicates = [];
    content.querySelectorAll(".page-header .button.primary").forEach((button) => {
      if (visible(button) && emptyKeys.indexOf(buttonKey(button)) >= 0) { duplicates.push(button); shown.set(button, false); }
    });
    // A button marked data-keep-primary (Resume on a campaign left unfinished, one per row) is the screen's main
    // action: it stays primary and every other primary on the screen becomes secondary.
    const pinned = all.filter((button) => button.hasAttribute("data-keep-primary") && visible(button));
    const primaries = all.filter((button) => visible(button) && !button.hasAttribute("data-keep-primary"));
    duplicates.forEach((button) => { button.hidden = true; button.setAttribute("data-dup-hidden", ""); });
    if (!pinned.length && primaries.length < 2) return;
    const keep = pinned.length ? null : empties.find(visible) || primaries.find((button) => !button.disabled) || primaries[0];
    primaries.forEach((button) => {
      if (button === keep) return;
      button.classList.remove("primary");
      button.classList.add("secondary");
      button.setAttribute("data-demoted", "");
    });
  }
  // 1.0.16: secondary buttons in a page header and quiet (ghost) buttons in toolbars show their icon only. The words
  // stay on the button for screen readers (aria-label) and as its tooltip, in the interface language. The label is
  // wrapped, not removed, so a button that turns primary shows it again (CSS), and a page that rewrites a button's
  // text gets a fresh aria-label on the next pass.
  const ICON_ONLY = ".page-header .header-actions .button, .list-actions .button.ghost, .toolbar .button.ghost";
  // A page's main action (start, stop, new, add, scan...) keeps its words even when it is not primary.
  const MAIN_ACTION = /(^|-)(start|stop|toggle|new|scan|add|launch|resume|run)$/;
  function iconOnlyButtons() {
    content.querySelectorAll(ICON_ONLY).forEach((button) => {
      if (button.hasAttribute("data-keep-label") || button.closest(".modal")) return;
      if (MAIN_ACTION.test(button.getAttribute("data-action") || button.getAttribute("data-leads-action") || "")) return;
      const graphic = button.querySelector(":scope > svg, :scope > img");
      const wrapped = button.querySelector(":scope > .ux-label");
      const loose = Array.from(button.childNodes).filter((node) => node.nodeType === 3 && node.textContent.trim());
      if (!graphic || (!wrapped && !loose.length)) {
        if (button.hasAttribute("data-ux-icon")) {
          button.removeAttribute("data-ux-icon");
          if (button.getAttribute("data-ux-aria") === "1") { button.removeAttribute("aria-label"); button.removeAttribute("data-tip"); }
          button.removeAttribute("data-ux-aria");
        }
        return;
      }
      let label = wrapped;
      if (!label) {
        label = document.createElement("span");
        label.className = "ux-label";
        loose[0].parentNode.insertBefore(label, loose[0]);
        loose.forEach((node) => label.appendChild(node));
      } else if (loose.length) {
        loose.forEach((node) => label.appendChild(node));
      }
      const words = label.textContent.replace(/\s+/g, " ").trim();
      button.setAttribute("data-ux-icon", "");
      if (!button.hasAttribute("aria-label") || button.getAttribute("data-ux-aria") === "1") {
        button.setAttribute("aria-label", words);
        button.setAttribute("data-ux-aria", "1");
      }
      if (!button.hasAttribute("title")) button.setAttribute("data-tip", button.getAttribute("aria-label") || words);
    });
  }
  // 1.0.16: on tool pages, the one-line explanation right under a section title becomes an info icon on that title
  // (same text, as tooltip and aria-label). Lines with numbers (counts, results), links or controls stay visible, and
  // empty states, dialogs and the phone preview keep their text. The line is hidden, not removed, so a page that
  // rewrites it still works; the icon follows the new text on the next pass.
  const TIP_SKIP = ".empty-state, .empty-inline, .modal, #modal-layer, .phone, .tool-card, .setting-copy, table, .notice, [data-keep-desc]";
  // Warnings, missing parts, unfinished campaigns and empty states keep their words on screen.
  const ALERT_CLASS = /(warn|alert|error|danger|resume|interrupt|unavail|missing|empty|banner|callout|notice)/i;
  function alertLike(node) {
    for (let el = node; el && el !== content; el = el.parentElement) {
      if (ALERT_CLASS.test(el.className && el.className.baseVal == null ? el.className : "")) return true;
    }
    return false;
  }
  function textTips() {
    content.querySelectorAll(".page h2 + p, .page h3 + p").forEach((line) => {
      const heading = line.previousElementSibling;
      if (!heading || line.closest(TIP_SKIP) || heading.closest(".page-header") || alertLike(line)) return;
      const text = line.textContent.replace(/\s+/g, " ").trim();
      const own = heading.querySelector(":scope > .info-tip.ux-auto");
      const usable = text && !/\d/.test(text) && !line.querySelector("a, button, input, select, textarea, svg, img");
      if (!usable) {
        if (own) own.remove();
        if (line.classList.contains("ux-tipped")) line.classList.remove("ux-tipped");
        return;
      }
      if (heading.querySelector(":scope > .info-tip:not(.ux-auto)")) return;
      if (own) {
        if (own.getAttribute("data-tip") !== text) { own.setAttribute("data-tip", text); own.setAttribute("aria-label", text); }
      } else {
        heading.insertAdjacentHTML("beforeend", tip(text));
        heading.lastElementChild.classList.add("ux-auto");
      }
      if (!line.classList.contains("ux-tipped")) line.classList.add("ux-tipped");
    });
  }
  let primariesQueued = false;
  const primariesWatch = { childList: true, subtree: true, attributes: true, attributeFilter: ["disabled", "hidden"] };
  // 1.0.28: rows a long list draws while it scrolls (table.cp-vt: Contacts, Maps leads) hold no page buttons or
  // headings, so a change only there gets the number fix on those rows instead of a pass over the whole page.
  let primariesFull = false;
  const primariesRows = new Set();
  const primariesObserver = new MutationObserver((records) => {
    records.forEach((record) => {
      if (primariesFull) return;
      const target = record.target.nodeType === 1 ? record.target : record.target.parentElement;
      const body = record.type === "childList" && target && target.closest ? target.closest("table.cp-vt > tbody") : null;
      if (body) primariesRows.add(body);
      else primariesFull = true;
    });
    if (primariesQueued) return;
    primariesQueued = true;
    requestAnimationFrame(() => {
      primariesQueued = false;
      const full = primariesFull;
      const rows = Array.from(primariesRows);
      primariesFull = false;
      primariesRows.clear();
      primariesObserver.disconnect();
      try {
        if (full) {
          try { normalizePrimaries(); } catch (_) { }
          try { iconOnlyButtons(); } catch (_) { }
          try { textTips(); } catch (_) { }
          ltrNumbers(content);
        } else {
          rows.forEach((body) => { if (body.isConnected) ltrNumbers(body); });
        }
      } finally { primariesObserver.observe(content, primariesWatch); }
    });
  });
  primariesObserver.observe(content, primariesWatch);

  // Desktop feel: interface text is not selectable, copyable or draggable. Fields the user types in
  // (inputs, textareas, selects, contenteditable, anything marked .selectable) keep normal behaviour.
  function isEditable(node) {
    const el = node && node.nodeType === 1 ? node : node && node.parentElement;
    if (!el || !el.closest) return false;
    return !!el.closest('input, textarea, select, [contenteditable=""], [contenteditable="true"], .selectable');
  }
  document.addEventListener("contextmenu", (event) => { if (!isEditable(event.target)) event.preventDefault(); });
  document.addEventListener("selectstart", (event) => { if (!isEditable(event.target)) event.preventDefault(); });
  document.addEventListener("dragstart", (event) => {
    const el = event.target && event.target.nodeType === 1 ? event.target : event.target && event.target.parentElement;
    if (!isEditable(el) && !(el && el.closest && el.closest('[draggable="true"]'))) event.preventDefault();
  });
  // A file dropped outside a drop zone would make the web view navigate away from the app.
  document.addEventListener("dragover", (event) => { if (!(event.target.closest && event.target.closest("[data-dropzone]"))) { event.preventDefault(); event.dataTransfer.dropEffect = "none"; } });
  document.addEventListener("drop", (event) => { if (!(event.target.closest && event.target.closest("[data-dropzone]"))) event.preventDefault(); });
  document.addEventListener("keydown", (event) => {
    if ((event.ctrlKey || event.metaKey) && !event.altKey && event.key.toLowerCase() === "a" && !isEditable(document.activeElement)) event.preventDefault();
  });

  // Tooltips for icon-only and collapsed controls, in the interface language. Reads data-tip, then title
  // (moved to data-tip so the native tooltip never doubles up), then aria-label, then the button's own label.
  const tooltip = document.createElement("div");
  tooltip.className = "tooltip";
  tooltip.setAttribute("role", "tooltip");
  document.body.appendChild(tooltip);
  let tooltipTimer = null;
  let tooltipFor = null;
  function hideTooltip() {
    clearTimeout(tooltipTimer);
    tooltipFor = null;
    tooltip.classList.remove("show");
  }
  function tooltipText(el) {
    if (el.hasAttribute("title")) {
      const title = el.getAttribute("title");
      el.removeAttribute("title");
      if (title && !el.hasAttribute("data-tip")) el.setAttribute("data-tip", title);
    }
    const flat = (value) => String(value || "").replace(/\s+/g, " ").trim();
    const explicit = flat(el.getAttribute("data-tip") || el.getAttribute("aria-label"));
    const shown = flat(el.innerText);
    if (explicit) {
      // Skip when the same words are already on screen (expanded nav items, labelled buttons).
      const squash = (value) => value.replace(/\s+/g, "");
      return shown && squash(shown).indexOf(squash(explicit)) >= 0 ? "" : explicit;
    }
    // No explicit tooltip: only show the element's own text when it is cut off.
    if (!shown) return "";
    const clipped = el.scrollWidth > el.clientWidth + 1 || Array.from(el.querySelectorAll("span, strong, small")).some((child) => child.scrollWidth > child.clientWidth + 1);
    return clipped ? shown : "";
  }
  document.addEventListener("mouseover", (event) => {
    const el = event.target.closest && event.target.closest("[data-tip], [title], button, [role='button'], a[href]");
    if (el === tooltipFor) return;
    hideTooltip();
    if (!el || el.closest("#ytour") || el.closest(".tooltip")) return;
    const text = tooltipText(el);
    if (!text) return;
    tooltipFor = el;
    tooltipTimer = setTimeout(() => {
      if (!document.contains(el)) return;
      tooltip.textContent = text;
      tooltip.classList.add("show");
      const box = el.getBoundingClientRect();
      const tip = tooltip.getBoundingClientRect();
      let top = box.bottom + 8;
      if (top + tip.height > innerHeight - 6) top = box.top - tip.height - 8;
      let left = box.left + box.width / 2 - tip.width / 2;
      // Rail items: show beside the icon, towards the content.
      if (el.closest(".sidebar") && box.width < 80) {
        top = box.top + box.height / 2 - tip.height / 2;
        left = document.documentElement.dir === "rtl" ? box.left - tip.width - 10 : box.right + 10;
      }
      tooltip.style.top = Math.max(6, top) + "px";
      tooltip.style.left = Math.max(6, Math.min(left, innerWidth - tip.width - 6)) + "px";
    }, 380);
  });
  // Keyboard users get the same tooltip on info tips and icon-only buttons.
  document.addEventListener("focusin", (event) => {
    const el = event.target && event.target.closest && event.target.closest(".info-tip, [data-ux-icon]");
    if (!el || el === tooltipFor) return;
    el.dispatchEvent(new MouseEvent("mouseover", { bubbles: true }));
  });
  document.addEventListener("focusout", (event) => { if (event.target === tooltipFor) hideTooltip(); });
  document.addEventListener("mousedown", hideTooltip, true);
  document.addEventListener("keydown", hideTooltip, true);

  // 1.0.25: reorder side bar favourites by dragging, or with Alt+Up / Alt+Down on a focused favourite.
  let dragFav = null;
  document.addEventListener("dragstart", (event) => {
    const row = event.target.closest && event.target.closest(".nav-fav");
    if (!row) return;
    dragFav = row.getAttribute("data-fav-id");
    row.classList.add("dragging");
    try { event.dataTransfer.effectAllowed = "move"; event.dataTransfer.setData("text/plain", dragFav); } catch (error) { /* ignore */ }
  });
  document.addEventListener("dragover", (event) => {
    if (!dragFav || !event.target.closest || !event.target.closest("#nav-favorites-items")) return;
    event.preventDefault();
  });
  document.addEventListener("drop", (event) => {
    if (!dragFav || !event.target.closest) return;
    const row = event.target.closest(".nav-fav");
    const id = dragFav;
    dragFav = null;
    if (!row || !event.target.closest("#nav-favorites-items")) return;
    event.preventDefault();
    const target = row.getAttribute("data-fav-id");
    if (target === id) return;
    const rect = row.getBoundingClientRect();
    const after = event.clientY > rect.top + rect.height / 2;
    const rest = favorites.filter((item) => item !== id);
    moveFavorite(id, rest.indexOf(target) + (after ? 1 : 0));
  });
  document.addEventListener("dragend", () => {
    dragFav = null;
    document.querySelectorAll(".nav-fav.dragging").forEach((row) => row.classList.remove("dragging"));
  });
  document.addEventListener("keydown", (event) => {
    if (!event.altKey || (event.key !== "ArrowUp" && event.key !== "ArrowDown")) return;
    const row = document.activeElement && document.activeElement.closest && document.activeElement.closest(".nav-fav");
    if (!row) return;
    event.preventDefault();
    const id = row.getAttribute("data-fav-id");
    moveFavorite(id, favorites.indexOf(id) + (event.key === "ArrowUp" ? -1 : 1));
  });
  document.addEventListener("scroll", hideTooltip, true);
  window.addEventListener("blur", hideTooltip);

  window.YAJES = window.YAJES || {};
  window.YAJES.toolPages = window.YAJES.toolPages || {};
  window.YAJES.toolActions = window.YAJES.toolActions || {};
  window.YAJES.ui = {
    errorToast: errorToast,
    plainError: plainError,
    t, esc, icon, tip, header, emptyState, skeleton, toast, num, bridge, showModal, closeModal, render, navigate, logActivity,
    confirmAction, promptAction,
    // Attachment cards shared with Quick send: attachmentCard(item, { removeAction, caption: false }).
    attachmentCard: (item, options) => attachmentCardHtml(item, options), fileSize: (bytes) => fileSize(bytes),
    // Shared behaviour for every page: layer() for any custom dialog or popover (Esc, click outside, focus return),
    // popover(trigger, panel) for menus and pickers, formatDate(value, "date" | "dateTime" | "time" | "day" | "auto"),
    // latinDigits(text) to read numbers typed in either digit set, upgradeFields(root) is automatic for new inputs.
    layer: openLayer, popover, formatDate, latinDigits, upgradeFields, terms: termsUrl,
    // 1.0.19: loadPage(route) loads a tool page's script ahead of time (pages load the first time they open).
    loadPage,
    // 1.0.21: ltr(value) wraps a number, phone, ratio or shortcut for Arabic text; screenOf(route) names its screen.
    ltr, ltrNumbers, screenOf: (name) => screenOf(name || route).id,
    formatWhatsApp: (text) => formatWhatsApp(text),
    // Delay grids marked data-pace-normal get the Careful / Normal / Fast / Custom choice on their own (see mountPace).
    state: () => state,
    // 1.0.19: the composer's own saved templates, for the "/" saved replies list (ux19.js).
    templates: () => templates,
    refreshGetStarted: () => { getStartedAt = 0; },
    resumeCards: resumeCardsHtml,
    whatsapp: whatsappInfo,
    whatsappConnected,
    whatsappNotice,
    google: () => google,
    // ux20 (maps): opens Campaigns at the launch panel for contacts or groups (a campaign started from Maps leads).
    openLaunch: (kind) => openLaunchPanel(kind === "groups" ? "groups" : "contacts"),
    googleBadge: betaBadge,
    googleLogo: GOOGLE_LOGO,
    openIntegrations
  };
  // UX 2.0 Audience: the same header, count chips and source tabs on the Leads page (pages/leads.js).
  window.YAJES.ui.audienceHeader = audienceHeader;
  window.YAJES.ui.debounce = debounce;
  window.YAJES.ui.audienceTabs = audienceTabs;
  window.YAJES.ui.openLaunch = (kind) => openLaunchPanel(kind === "groups" ? "groups" : "contacts");
  // 1.0.36: send-methods.js redraws column 3 of Send, reads its audience and opens Settings > Connections.
  window.YAJES.ui.renderLaunch = () => { if (route === "campaigns") renderLaunchPanel(); };
  window.YAJES.ui.launchContext = launchContext;
  window.YAJES.ui.setSendSource = setSendSource;
  window.YAJES.ui.openSettingsTab = (tab) => { settingsTab = tab; navigate("settings"); };
  window.YAJES.registerToolPage = function (routeName, definition) {
    const def = definition || {};
    if (typeof def.render !== "function") throw new Error("registerToolPage needs a render function: " + routeName);
    window.YAJES.toolPages[routeName] = def;
    if (def.actions) Object.assign(window.YAJES.toolActions, def.actions);
  };

  // Contacts import wizard, saved views and long lists (contacts-plus.js + .css), loaded without delaying the first screen.
  (function loadContactsPlus() {
    const script = document.createElement("script");
    script.src = "contacts-plus.js" + (location.search || "");
    script.async = true;
    document.head.appendChild(script);
  })();

  const bootWatchdog = setTimeout(() => {
    if (!document.querySelector(".boot-screen")) return;
    content.innerHTML = `<div class="boot-screen"><div class="boot-mark"><img src="logo.png" alt="Yajes" width="30" height="30"></div><p>${esc(t("boot.slow"))}</p><button class="button secondary mt-12" onclick="location.reload()">${esc(t("common.retry"))}</button></div>`;
  }, 20000);
  const bootFailed = (error) => {
    clearTimeout(bootWatchdog);
    content.innerHTML = `<div class="boot-screen"><div class="boot-mark"><img src="logo.png" alt="Yajes" width="30" height="30"></div><p>${esc((error && error.message) || t("toast.error"))}</p><button class="button secondary mt-12" onclick="location.reload()">${esc(t("common.retry"))}</button></div>`;
  };
  // Boot after every page script has registered, so a fast bridge reply cannot render a tool route too early.
  const bridgeReady = bridge.init();
  const boot = () => {
    if (!bridgeReady) {
      clearTimeout(bootWatchdog);
      content.innerHTML = `<div class="boot-screen"><div class="boot-mark"><img src="logo.png" alt="Yajes" width="30" height="30"></div><p>${esc(t("toast.bridge"))}</p></div>`;
    } else {
      const initial = (location.hash || "").replace(/^#/, "");
      if (initial && knownRoute(initial)) route = resolveRoute(initial);
      bridge.send("ready", { route: route }).then((data) => {
        try {
          if (data && data.state) applyState(data.state);
          else if (data) applyState(data);
          const initialRoute = (location.hash || "").replace(/^#/, "");
          if (initialRoute && !knownRoute(initialRoute)) {
            route = "home";
            history.replaceState(null, "", "#home");
          }
          render();
          clearTimeout(bootWatchdog);
          loadGoogleStatus();
          maybeShowOnboarding();
          warmPages();
        } catch (error) {
          bootFailed(error);
        }
      }).catch(bootFailed);
    }
  };
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", boot);
  else boot();
})();

