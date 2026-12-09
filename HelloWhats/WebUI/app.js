(function () {
  "use strict";

  const I18N = window.YAJES.i18n;
  const content = document.getElementById("content");
  const nav = document.getElementById("sidebar");
  const toastStack = document.getElementById("toast-stack");
  const modalLayer = document.getElementById("modal-layer");
  const palette = document.getElementById("command-palette");

  const PREFS_KEY = "yajes.prefs.v1";
  const ACTIVITY_KEY = "yajes.activity.v1";
  const FAVORITES_KEY = "yajes.favorites.v1";
  const RECENT_KEY = "yajes.recent.v1";
  const TEMPLATES_KEY = "yajes.templates.v1";

  const blank = () => ["", "", "", "", ""];
  const state = {
    language: "en",
    connection: "disconnected",
    connected: false,
    version: "1.0.0",
    versions: { app: "1.0.0", webview: "" },
    dataFolder: "",
    license: "",
    counts: { contacts: 0, groups: 0 },
    contacts: [],
    groups: [],
    messages: { contacts: blank(), groups: blank() },
    pacing: {
      contacts: { pauseEvery: 1, pauseFrom: 0, pauseTo: 0, waitFrom: 0, waitTo: 0 },
      groups: { pauseEvery: 1, pauseFrom: 0, pauseTo: 0, waitFrom: 0, waitTo: 0 }
    },
    running: false,
    advanced: { disableLinkPreview: true, filterNumbers: true, mapsLayout: 1, scrollDelay: 2, browserType: 2 },
    tools: []
  };

  let route = "home";
  let audience = "contacts";
  let variant = 0;
  let contactsAudience = "contacts";
  let contactsQuery = "";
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
  let composerSaveTimer = null;
  let stateReceived = false;

  const prefs = loadJson(PREFS_KEY, { reduceMotion: false, compact: false, sidebarCollapsed: false, language: null });
  let recentTools = loadJson(RECENT_KEY, []);
  let favorites = loadJson(FAVORITES_KEY, []);
  let templates = loadJson(TEMPLATES_KEY, []);
  let activity = loadJson(ACTIVITY_KEY, []);

  const ICONS = {
    home: '<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.7V21h14V9.7"/><path d="M9.5 21v-6h5v6"/>',
    compose: '<path d="M12 20h9"/><path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L8 18l-4 1 1-4Z"/>',
    contacts: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>',
    campaigns: '<path d="m3 11 18-5v12L3 14v-3Z"/><path d="M11.6 16.8a3 3 0 1 1-5.8-1.6"/>',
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
    upload: '<path d="M12 16V4"/><path d="m7 9 5-5 5 5"/><path d="M4 20h16"/>',
    paste: '<rect x="7" y="4" width="10" height="17" rx="2"/><path d="M9 4h6v3H9z"/><path d="M9 11h6M9 15h6"/>',
    download: '<path d="M12 4v12"/><path d="m7 11 5 5 5-5"/><path d="M4 20h16"/>',
    trash: '<path d="M4 7h16"/><path d="M9 7V4h6v3"/><path d="m6 7 1 14h10l1-14"/><path d="M10 11v6M14 11v6"/>',
    arrow: '<path d="M4 12h16"/><path d="m14 6 6 6-6 6"/>',
    external: '<path d="M14 4h6v6"/><path d="m20 4-9 9"/><path d="M20 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1h5"/>',
    message: '<path d="M21 11.5a8.4 8.4 0 0 1-9 8.4 9 9 0 0 1-3.8-.9L3 21l1.9-5a8.4 8.4 0 0 1-.9-3.8 8.5 8.5 0 0 1 8.5-8.5 8.4 8.4 0 0 1 8.5 8.4Z"/>',
    star: '<path d="m12 3 2.8 5.7 6.2.9-4.5 4.4 1.1 6.2L12 17.3 6.4 20.2l1.1-6.2L3 9.6l6.2-.9Z"/>',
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
    map: '<path d="m3 6 6-3 6 3 6-3v15l-6 3-6-3-6 3Z"/><path d="M9 3v15M15 6v15"/>'
  };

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
    pacingSaved: { en: "Sending pace saved", ar: "تم حفظ وتيرة الإرسال" },
    toolOpened: { en: "Tool opened", ar: "تم فتح أداة" },
    languageChanged: { en: "Language changed", ar: "تم تغيير اللغة" },
    campaignLaunched: { en: "Campaign launcher opened", ar: "تم فتح نافذة إطلاق الحملة" },
    browserOpened: { en: "WhatsApp browser opened", ar: "تم فتح متصفح واتساب" },
    accountsOpened: { en: "Accounts opened", ar: "تم فتح الحسابات" },
    settingsOpened: { en: "Advanced settings opened", ar: "تم فتح الإعدادات المتقدمة" },
    folderOpened: { en: "Data folder opened", ar: "تم فتح مجلد البيانات" }
  };

  const bridge = {
    sequence: 0,
    pending: new Map(),
    available: !!(window.chrome && window.chrome.webview),
    init() {
      if (!this.available) return false;
      window.chrome.webview.addEventListener("message", (event) => this.receive(event.data));
      return true;
    },
    send(type, payload, timeoutMs) {
      if (!this.available) return Promise.reject(new Error(t("toast.bridge")));
      const id = "req-" + (++this.sequence);
      return new Promise((resolve, reject) => {
        const timer = setTimeout(() => {
          this.pending.delete(id);
          reject(new Error(t("toast.error")));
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
      if (message.type === "maps") {
        handleMapsEvent(message);
        return;
      }
      if (message.type === "navigate" && typeof message.route === "string") {
        navigate(message.route);
        return;
      }
      if (message.type === "bridgeResponse") {
        const item = this.pending.get(message.id);
        if (!item) return;
        clearTimeout(item.timer);
        this.pending.delete(message.id);
        if (message.ok) item.resolve(message.data || {});
        else item.reject(new Error(message.error || t("toast.error")));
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
    return `<svg class="icon ${className || ""}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name] || ICONS.info}</svg>`;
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

  function num(value) {
    return new Intl.NumberFormat(locale()).format(Number(value) || 0);
  }

  function formatTime(timestamp) {
    try {
      return new Intl.DateTimeFormat(locale(), { hour: "2-digit", minute: "2-digit" }).format(new Date(timestamp));
    } catch (_) { return ""; }
  }

  function formatDay(timestamp) {
    try {
      return new Intl.DateTimeFormat(locale(), { month: "short", day: "numeric" }).format(new Date(timestamp));
    } catch (_) { return ""; }
  }

  function greetingKey() {
    const hour = new Date().getHours();
    if (hour < 12) return "home.greeting.morning";
    if (hour < 18) return "home.greeting.afternoon";
    return "home.greeting.evening";
  }

  function connectionKey() {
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

  function connectionValue() {
    const key = connectionKey();
    if (key === "connected") return t("home.stats.connectionOnline");
    if (key === "qr") return t("home.stats.connectionQr");
    if (key === "connecting") return t("home.stats.connectionConnecting");
    return t("home.stats.connectionOffline");
  }

  function applyState(next) {
    stateReceived = true;
    if (typeof next.language === "string") {
      state.language = next.language.toLowerCase().startsWith("ar") ? "ar" : "en";
    }
    if (next.versions && typeof next.versions === "object") {
      state.versions = Object.assign({}, state.versions, next.versions);
    }
    state.version = next.version || state.versions.app || "1.0.0";
    state.webviewVersion = next.webview || state.versions.webview || "";
    state.dataFolder = next.dataFolder || "";
    state.license = next.license || "";
    state.connection = typeof next.connection === "string" ? next.connection : (next.connected ? "connected" : "disconnected");
    state.connected = state.connection === "connected";
    state.counts = {
      contacts: Number(next.counts && next.counts.contacts) || (Array.isArray(next.contacts) ? next.contacts.length : 0),
      groups: Number(next.counts && next.counts.groups) || (Array.isArray(next.groups) ? next.groups.length : 0)
    };
    state.contacts = Array.isArray(next.contacts) ? next.contacts : [];
    state.groups = Array.isArray(next.groups) ? next.groups : [];
    state.messages = {
      contacts: normalizeMessages(next.messages && next.messages.contacts),
      groups: normalizeMessages(next.messages && next.messages.groups)
    };
    state.pacing = normalizePacing(next.pacing);
    state.running = !!next.running;
    if (next.advanced && typeof next.advanced === "object") {
      state.advanced = Object.assign({}, state.advanced, next.advanced);
    }
    state.tools = Array.isArray(next.tools) ? next.tools : state.tools;
    applyPreferences();
    applyStaticText();
    renderChrome();
    if (route === "leads") {
      renderLeadsLive();
      return;
    }
    if (!stateReceived || route !== "composer" || !document.activeElement || !content.contains(document.activeElement)) {
      render();
    } else {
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

  function normalizePacing(value) {
    const base = () => ({ pauseEvery: 1, pauseFrom: 0, pauseTo: 0, waitFrom: 0, waitTo: 0 });
    const pick = (item) => {
      const result = base();
      if (!item) return result;
      result.pauseEvery = Math.max(1, Number(item.pauseEvery || item.pauseAfter) || 1);
      result.pauseFrom = Number(item.pauseFrom) || 0;
      result.pauseTo = Number(item.pauseTo) || 0;
      result.waitFrom = Number(item.waitFrom) || 0;
      result.waitTo = Number(item.waitTo) || 0;
      return result;
    };
    return { contacts: pick(value && value.contacts), groups: pick(value && value.groups) };
  }

  function applyPreferences() {
    document.documentElement.classList.toggle("reduce-motion", !!prefs.reduceMotion);
    document.body.classList.toggle("compact", !!prefs.compact);
    const app = document.getElementById("app");
    if (app) app.classList.toggle("sidebar-collapsed", !!prefs.sidebarCollapsed);
    const collapse = document.querySelector(".sidebar-collapse");
    if (collapse) collapse.setAttribute("aria-expanded", prefs.sidebarCollapsed ? "false" : "true");
    document.querySelectorAll(".nav-item").forEach((item) => {
      const label = item.querySelector("span[data-i18n]");
      if (label) item.title = label.textContent;
    });
  }

  function applyStaticText() {
    document.documentElement.lang = state.language;
    document.documentElement.dir = state.language === "ar" ? "rtl" : "ltr";
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      if (key) el.textContent = t(key);
    });
    document.querySelectorAll("[data-icon]").forEach((el) => {
      el.innerHTML = icon(el.getAttribute("data-icon"));
      el.removeAttribute("data-icon");
    });
    document.querySelectorAll(".lang-button").forEach((button) => {
      button.classList.toggle("active", button.getAttribute("data-lang") === state.language);
    });
  }

  function renderChrome() {
    const conn = connectionCopy();
    const key = connectionKey();
    const title = document.getElementById("connection-title");
    const subtitle = document.getElementById("connection-subtitle");
    const dot = document.getElementById("connection-dot");
    const card = document.getElementById("connection-card");
    if (title) title.textContent = conn.title;
    if (subtitle) subtitle.textContent = conn.sub;
    if (dot) dot.className = "connection-dot";
    if (card) {
      card.className = "connection-card " + key;
    }
    const topbarPing = document.querySelector("#topbar-connection .status-ping");
    if (topbarPing) topbarPing.className = "status-ping " + key;
    const contactCount = document.getElementById("nav-contact-count");
    if (contactCount) contactCount.textContent = num(state.counts.contacts);
    const versionLabel = document.getElementById("version-label");
    if (versionLabel) versionLabel.textContent = "v" + state.version;
    document.querySelectorAll(".lang-button").forEach((button) => {
      button.classList.toggle("active", button.getAttribute("data-lang") === state.language);
    });
    document.querySelectorAll(".nav-item").forEach((item) => {
      item.classList.toggle("active", item.getAttribute("data-route") === route);
    });
  }

  function routeTitle(key) {
    return {
      home: t("nav.home"),
      composer: t("nav.composer"),
      contacts: t("nav.contacts"),
      campaigns: t("nav.campaigns"),
      leads: t("leads.title"),
      "contact-csv": t("contactCsv.title"),
      "group-members": t("groupMembers.title"),
      tools: t("nav.tools"),
      accounts: t("nav.accounts"),
      activity: t("nav.activity"),
      settings: t("nav.settings")
    }[key] || t("nav.home");
  }

  function render() {
    applyStaticText();
    renderChrome();
    const external = (window.YAJES && window.YAJES.toolPages) || {};
    const pages = { home, composer, contacts, campaigns, leads, "contact-csv": contactCsv, "group-members": groupMembers, tools, accounts, activity: activityPage, settings };
    if (external[route]) {
      content.innerHTML = external[route].render();
      if (typeof external[route].bind === "function") external[route].bind();
    } else {
      content.innerHTML = (pages[route] || home)();
    }
    const crumb = document.getElementById("page-crumb");
    if (crumb) crumb.textContent = (external[route] && external[route].titleKey) ? t(external[route].titleKey) : routeTitle(route);
    if (route === "accounts" && accountsCache === null && !loadingAccounts) loadAccounts();
    if (route === "leads") {
      loadLeads();
      bindLeads();
      if (!leadsState.resultsLoaded && !leadsState.resultsLoading) loadLeadsResults();
    }
    if (route === "settings") bindSettings();
    if (route === "composer") bindComposer();
    if (route === "contacts") bindContactsSearch();
    if (route === "contact-csv" && !contactCsvState.loaded && !contactCsvState.loading) loadContactCsv();
  }

  function header(titleKey, subtitleKey, actionsHtml) {
    return `<div class="page-header">
      <div><h1>${esc(t(titleKey))}</h1><p>${esc(t(subtitleKey))}</p></div>
      <div class="header-actions">${actionsHtml || ""}</div>
    </div>`;
  }

  function home() {
    const contacts = state.counts.contacts;
    const groups = state.counts.groups;
    const hasMessage = state.messages.contacts.some((m) => m.trim()) || state.messages.groups.some((m) => m.trim());
    const connected = connectionKey() === "connected";
    const done = [contacts > 0, hasMessage, connected].filter(Boolean).length;
    const total = 3;
    const pct = Math.round((done / total) * 100);
    const circumference = 2 * Math.PI * 31;
    const offset = circumference - (circumference * pct) / 100;
    const ready = done === total;
    const conn = connectionCopy();
    const recent = recentTools.map(toolById).filter(Boolean).slice(0, 4);
    const logRows = activity.slice(0, 4).map(activityRow).join("") || `<div class="empty-inline">${esc(t("home.activityEmpty"))}</div>`;
    const recentChips = recent.length
      ? recent.map((tool) => `<button class="recent-chip" data-tool-id="${esc(tool.id)}">${icon(categoryIcon(tool.category))}<span>${esc(toolTitle(tool))}</span></button>`).join("")
      : `<div class="empty-inline">${esc(t("home.recentToolsEmpty"))}</div>`;

    return `<div class="page">
      <div class="page-header">
        <div><div class="eyebrow">${icon("spark")}<span>${esc(formatDay(Date.now()))}</span></div><h1>${esc(t(greetingKey()))}</h1><p>${esc(t("home.subtitle"))}</p></div>
        <div class="header-actions">
          <button class="button secondary" data-route="contacts">${icon("upload")}${esc(t("contacts.import"))}</button>
          <button class="button primary" data-route="composer">${icon("compose")}${esc(t("nav.composer"))}</button>
        </div>
      </div>

      <section class="hero">
        <div class="hero-copy">
          <div class="eyebrow">${icon(ready ? "check" : "target")}<span>${esc(ready ? t("campaigns.readiness") : t("campaigns.notReady"))}</span></div>
          <h2>${esc(t(ready ? "home.hero.title" : "home.hero.titleSetup"))}</h2>
          <p>${esc(t(ready ? "home.hero.body" : "home.hero.bodySetup"))}</p>
          <div class="hero-actions">
            <button class="button primary" data-route="${ready ? "campaigns" : "contacts"}">${icon(ready ? "campaigns" : "upload")}${esc(t(ready ? "home.hero.review" : "home.hero.continue"))}</button>
            <button class="button secondary" data-route="composer">${icon("compose")}${esc(t("home.hero.compose"))}</button>
          </div>
        </div>
        <div class="hero-side">
          <div class="readiness-ring">
            <svg width="76" height="76" viewBox="0 0 76 76">
              <circle class="ring-track" cx="38" cy="38" r="31"></circle>
              <circle class="ring-value" cx="38" cy="38" r="31" stroke-dasharray="${circumference}" stroke-dashoffset="${offset}"></circle>
            </svg>
            <span>${done}/${total}</span>
          </div>
          <div class="readiness-label"><strong>${esc(t("home.readiness"))}</strong><small>${esc(t("home.readinessSub", { done: done, total: total }))}</small></div>
        </div>
      </section>

      <div class="stat-grid">
        ${statCard("contacts", t("home.stats.contacts"), num(contacts), contacts === 1 ? t("home.stats.contactsFoot") : t("home.stats.contactsFoot"), "contacts")}
        ${statCard("campaigns", t("home.stats.groups"), num(groups), t("home.stats.groupsFoot"), "campaigns")}
        ${statCard("message", t("home.stats.message"), hasMessage ? "1" : "0", hasMessage ? t("home.stats.messageFoot") : t("home.stats.noMessageFoot"), "compose")}
        ${statCard("wifi", t("home.stats.connection"), connectionValue(), connected ? t("home.stats.connectedFoot") : t("home.stats.disconnectedFoot"), "server")}
      </div>

      <div class="home-grid">
        <div class="card">
          <div class="card-header"><div><h2>${esc(t("home.quick.title"))}</h2><p>${esc(t("home.quick.subtitle"))}</p></div><button class="text-link" data-route="campaigns">${esc(t("home.hero.review"))}</button></div>
          <div class="card-body quick-list">
            ${quickRow("upload", t("home.quick.import"), t("home.quick.importSub"), "import-contacts", "")}
            ${quickRow("compose", t("home.quick.compose"), t("home.quick.composeSub"), "", "composer")}
            ${quickRow("plug", t("home.quick.connect"), t("home.quick.connectSub"), "connect", "")}
            ${quickRow("campaigns", t("home.quick.launch"), t("home.quick.launchSub"), "", "campaigns")}
          </div>
        </div>
        <div>
          <div class="card mb-16">
            <div class="card-header"><div><h2>${esc(t("home.recentTools"))}</h2></div><button class="text-link" data-route="tools">${esc(t("common.viewAll"))}</button></div>
            <div class="card-body"><div class="recent-tools">${recentChips}</div></div>
          </div>
          <div class="card">
            <div class="card-header"><div><h2>${esc(t("home.activity"))}</h2></div><button class="text-link" data-route="activity">${esc(t("home.viewActivity"))}</button></div>
            <div class="card-body activity-list">${logRows}</div>
          </div>
        </div>
      </div>
    </div>`;
  }

  function statCard(iconName, label, value, foot, action) {
    return `<button class="stat" data-route="${action}" style="text-align:start;border:1px solid var(--line)">
      <div class="stat-top"><span>${esc(label)}</span><span class="stat-icon">${icon(iconName)}</span></div>
      <div class="stat-value">${esc(value)}</div>
      <div class="stat-foot">${esc(foot)}</div>
    </button>`;
  }

  function quickRow(iconName, title, sub, action, routeName) {
    const routeAttribute = routeName ? ` data-route="${routeName}"` : "";
    const actionAttribute = action ? ` data-action="${action}"` : "";
    return `<button class="quick-row"${routeAttribute}${actionAttribute}>
      <span class="quick-icon">${icon(iconName)}</span>
      <span class="quick-copy"><span class="row-title">${esc(title)}</span><span class="row-sub">${esc(sub)}</span></span>
      ${icon("chevron", "chevron")}
    </button>`;
  }

  function contacts() {
    const isGroups = contactsAudience === "groups";
    const total = isGroups ? state.counts.groups : state.counts.contacts;
    const list = isGroups ? state.groups : state.contacts;
    const columnCount = isGroups ? 3 : 2;
    return `<div class="page">
      ${header("contacts.title", "contacts.subtitle", `
        <button class="button secondary" data-action="${isGroups ? "download-group-template" : "download-template"}">${icon("download")}${esc(t("contacts.template"))}</button>
        <button class="button secondary" data-action="export-contacts" ${isGroups ? "disabled" : ""}>${icon("download")}${esc(t("contacts.export"))}</button>
        <button class="button secondary" data-action="${isGroups ? "clear-groups" : "clear-contacts"}">${icon("trash")}${esc(t("contacts.clear"))}</button>
        ${isGroups ? "" : `<button class="button secondary" data-action="paste-contacts">${icon("paste")}${esc(t("contacts.paste"))}</button>`}
        <button class="button primary" data-action="${isGroups ? "import-groups" : "import-contacts"}">${icon("upload")}${esc(t("contacts.import"))}</button>`)}
      <div class="toolbar">
        <div class="toolbar-left">
          <div class="panel-tabs">
            <button class="panel-tab ${!isGroups ? "active" : ""}" data-audience="contacts">${esc(t("contacts.title"))}<span class="count">${num(state.counts.contacts)}</span></button>
            <button class="panel-tab ${isGroups ? "active" : ""}" data-audience="groups">${esc(t("campaigns.groups"))}<span class="count">${num(state.counts.groups)}</span></button>
          </div>
        </div>
        <div class="toolbar-right">
          <label class="search-field">${icon("search")}<input id="contacts-search" type="search" value="${esc(contactsQuery)}" placeholder="${esc(t("contacts.search"))}" autocomplete="off"></label>
        </div>
      </div>
      <div class="table-wrap">
        ${total === 0 ? emptyState(isGroups ? "campaigns" : "contacts", t(isGroups ? "contacts.emptyGroupsTitle" : "contacts.emptyTitle"), t(isGroups ? "contacts.emptyGroupsBody" : "contacts.emptyBody"), `
          <button class="button primary" data-action="${isGroups ? "import-groups" : "import-contacts"}">${icon("upload")}${esc(t("contacts.import"))}</button>
          ${isGroups ? "" : `<button class="button secondary" data-action="paste-contacts">${icon("paste")}${esc(t("contacts.paste"))}</button>`}
          <button class="button secondary" data-action="${isGroups ? "download-group-template" : "download-template"}">${icon("download")}${esc(t("contacts.template"))}</button>`) : `
          <table>
            <thead><tr>
              <th style="width:34%"><button class="th-sort ${contactsSort.key === "name" ? "active" : ""}" data-sort="name">${esc(t(isGroups ? "contacts.table.group" : "contacts.table.name"))}${contactsSort.key === "name" ? (contactsSort.direction > 0 ? " ↑" : " ↓") : ""}</button></th>
              <th style="width:36%"><button class="th-sort ${contactsSort.key === (isGroups ? "groupId" : "phone") ? "active" : ""}" data-sort="${isGroups ? "groupId" : "phone"}">${esc(t(isGroups ? "contacts.table.id" : "contacts.table.number"))}${contactsSort.key === (isGroups ? "groupId" : "phone") ? (contactsSort.direction > 0 ? " ↑" : " ↓") : ""}</button></th>
              <th>${esc(t(isGroups ? "contacts.table.sendable" : "contacts.table.status"))}</th>
            </tr></thead>
            <tbody id="contacts-rows">${contactsRows(list, isGroups)}</tbody>
          </table>
          <div class="table-footer"><span id="contacts-footer">${esc(t(isGroups ? "contacts.groupCount" : "contacts.count", { count: num(total) }))}</span><span class="subtle">${esc(isGroups ? t("contacts.table.sendable") : t("contacts.table.status"))}</span></div>`}
      </div>
    </div>`;
  }

  function contactsRows(list, isGroups) {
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
    if (!list.length) return "";
    if (!filtered.length) {
      return `<tr><td colspan="${isGroups ? 3 : 2}"><div class="empty-inline">${esc(t("common.empty"))}</div></td></tr>`;
    }
    return filtered.slice(0, 1000).map((item) => {
      if (isGroups) {
        const name = item.name || t("contacts.groupUnnamed");
        return `<tr>
          <td><div class="cell-main"><span class="row-avatar">${esc((name[0] || "G").toUpperCase())}</span><span class="cell-name">${esc(name)}</span></div></td>
          <td><span class="mono">${esc(item.groupId || item.id || "—")}</span></td>
          <td>${item.canSend === false ? `<span class="badge proxy">${esc(t("common.off"))}</span>` : `<span class="badge default">${icon("check")}${esc(t("common.on"))}</span>`}</td>
        </tr>`;
      }
      const name = item.name || t("contacts.unnamed");
      return `<tr>
        <td><div class="cell-main"><span class="row-avatar">${esc((name[0] || "#").toUpperCase())}</span><span class="cell-name">${esc(name)}</span></div></td>
        <td><span class="mono">${esc(item.phone || "—")}</span></td>
        <td><span class="badge default">${icon("check")}${esc(t("contacts.ready"))}</span></td>
      </tr>`;
    }).join("");
  }

  function bindContactsSearch() {
    const input = document.getElementById("contacts-search");
    if (!input) return;
    input.addEventListener("input", () => {
      contactsQuery = input.value;
      const isGroups = contactsAudience === "groups";
      const rows = document.getElementById("contacts-rows");
      if (rows) rows.innerHTML = contactsRows(isGroups ? state.groups : state.contacts, isGroups);
    });
  }

  function composer() {
    const isGroups = audience === "groups";
    const texts = state.messages[audience] || blank();
    const text = texts[variant] || "";
    const count = text.length;
    const segments = Math.max(1, Math.ceil(count / 153));
    const conn = connectionCopy();
    const recipients = isGroups ? state.counts.groups : state.counts.contacts;
    const templatesForAudience = templates.filter((item) => !item.audience || item.audience === audience);
    const options = templatesForAudience.map((item) => `<option value="${esc(item.id)}">${esc(item.name)}</option>`).join("");
    const preview = previewText(text);
    return `<div class="page">
      ${header("composer.title", "composer.subtitle", `
        <button class="button secondary" data-action="save-template">${icon("star")}${esc(t("composer.saveTemplate"))}</button>
        <button class="button primary" data-route="campaigns">${icon("campaigns")}${esc(t("composer.openCampaign"))}</button>`)}
      <div class="toolbar">
        <div class="panel-tabs">
          <button class="panel-tab ${!isGroups ? "active" : ""}" data-audience="contacts">${esc(t("composer.audienceContacts"))}<span class="count">${num(state.counts.contacts)}</span></button>
          <button class="panel-tab ${isGroups ? "active" : ""}" data-audience="groups">${esc(t("composer.audienceGroups"))}<span class="count">${num(state.counts.groups)}</span></button>
        </div>
        <div class="toolbar-right"><span class="notice" style="padding:6px 9px;border:0;background:${conn.title === t("connection.connected") ? "var(--success-soft)" : "var(--surface-soft)"};color:${conn.title === t("connection.connected") ? "var(--success)" : "var(--muted)"}">${icon(conn.title === t("connection.connected") ? "check" : "plug")}${esc(conn.title === t("connection.connected") ? t("composer.connectionReady") : t("composer.connectionNotReady"))}</span></div>
      </div>
      <div class="composer-grid">
        <div class="card composer-card">
          <div class="composer-head">
            <div class="toolbar">
              <div class="variant-bar">
                ${[0, 1, 2, 3, 4].map((i) => `<button class="variant-tab ${i === variant ? "active" : ""}" data-variant="${i}">${esc(t("composer.variant", { n: i + 1 }))}</button>`).join("")}
              </div>
              <div class="toolbar-right">
                <select class="select" id="template-select" aria-label="${esc(t("composer.templates"))}">
                  <option value="">${esc(t("composer.templateNone"))}</option>${options}
                </select>
                <button class="button secondary small" data-action="delete-template" title="${esc(t("common.delete"))}">${icon("trash")}</button>
              </div>
            </div>
          </div>
          <div class="composer-body">
            <textarea id="composer-text" placeholder="${esc(t("composer.placeholder"))}">${esc(text)}</textarea>
            <div class="composer-meta"><span id="composer-count">${esc(t("composer.characterCount", { count: num(count), segments: num(segments) }))}</span><span id="composer-save-state" class="subtle"></span></div>
            <div class="token-row">
              <span class="token-label">${esc(t("composer.variables"))}</span>
              <button class="token" data-action="insert-var" data-token="[NAME]">${esc(t("composer.varName"))}</button>
              <button class="token" data-action="insert-var" data-token="[PHONE]">${esc(t("composer.varPhone"))}</button>
              <button class="token" data-action="insert-var" data-token="[DATE]">${esc(t("composer.varDate"))}</button>
              <button class="token" data-action="insert-var" data-token="[RANDOM]">${esc(t("composer.varRandom"))}</button>
              <button class="token" data-action="insert-var" data-token="[GREETING]">${esc(t("composer.varGreeting"))}</button>
            </div>
          </div>
          <div class="composer-actions">
            <button class="button ghost" data-action="clear-message">${icon("trash")}${esc(t("composer.clear"))}</button>
            <div class="flex items-center gap-8"><span class="text-xs subtle">${esc(t("composer.audience"))}: ${esc(isGroups ? t("composer.audienceGroups") : t("composer.audienceContacts"))}</span><button class="button primary small" data-route="campaigns">${esc(t("composer.openCampaign"))}${icon("arrow")}</button></div>
          </div>
        </div>
        <div class="preview-column">
          <div class="phone-shell">
            <div class="phone-top">
              <div class="phone-avatar">Y</div>
              <div class="phone-title"><strong>${esc(isGroups ? t("composer.audienceGroups") : t("contacts.title"))}</strong><small>${esc(t("composer.preview"))}</small></div>
              ${icon("more")}
            </div>
            <div class="phone-canvas" id="composer-preview">
              <div class="wa-bubble" id="wa-bubble">${esc(preview)}<time>${formatClock()} <span class="tick">✓✓</span></time></div>
            </div>
            <div class="phone-note">${esc(t("composer.previewNote"))}</div>
          </div>
          <div class="card pad preview-side-card">
            <div class="audience-row"><span>${esc(t("composer.audience"))}</span><strong>${esc(t("composer.recipients", { count: num(recipients) }))}</strong></div>
            <div class="audience-row"><span>${esc(t("home.stats.message"))}</span><strong>${text.trim() ? esc(t("composer.saved")) : "—"}</strong></div>
            <div class="audience-row"><span>${esc(t("home.stats.connection"))}</span><strong style="color:${conn.title === t("connection.connected") ? "var(--success)" : "var(--muted)"}">${esc(conn.title)}</strong></div>
            <div class="notice mt-12">${icon("info")}<span>${esc(t("composer.deliveryNote"))}</span></div>
          </div>
        </div>
      </div>
    </div>`;
  }

  function previewText(text) {
    if (!text.trim()) return t("composer.placeholder");
    const name = state.language === "ar" ? "أحمد" : "Ahmed";
    const greeting = state.language === "ar" ? "السلام عليكم" : "Hello";
    return text
      .replace(/\[NAME\]/gi, name)
      .replace(/\[PHONE\]/gi, "966 55 123 4567")
      .replace(/\[DATE\]/gi, new Intl.DateTimeFormat(locale(), { dateStyle: "medium" }).format(new Date()))
      .replace(/\[RANDOM\]/gi, "4827")
      .replace(/\[GREETING\]/gi, greeting);
  }

  function formatClock() {
    try {
      return new Intl.DateTimeFormat(locale(), { hour: "2-digit", minute: "2-digit" }).format(new Date());
    } catch (_) { return ""; }
  }

  function updateComposerPreview() {
    const textarea = document.getElementById("composer-text");
    const bubble = document.getElementById("wa-bubble");
    const counter = document.getElementById("composer-count");
    if (!textarea) return;
    const text = textarea.value;
    const count = text.length;
    const segments = Math.max(1, Math.ceil(count / 153));
    if (bubble) bubble.innerHTML = esc(previewText(text)) + `<time>${formatClock()} <span class="tick">✓✓</span></time>`;
    if (counter) counter.textContent = t("composer.characterCount", { count: num(count), segments: num(segments) });
    if (state.messages[audience]) state.messages[audience][variant] = text;
  }

  function bindComposer() {
    const textarea = document.getElementById("composer-text");
    const select = document.getElementById("template-select");
    if (!textarea) return;
    textarea.addEventListener("input", () => {
      updateComposerPreview();
      clearTimeout(composerSaveTimer);
      const saveState = document.getElementById("composer-save-state");
      if (saveState) saveState.textContent = "…";
      composerSaveTimer = setTimeout(() => saveComposer(), 500);
    });
    textarea.addEventListener("keydown", (event) => {
      if ((event.ctrlKey || event.metaKey) && event.key === "Enter") {
        event.preventDefault();
        saveComposer();
        navigate("campaigns");
      }
    });
    if (select) {
      select.addEventListener("change", () => {
        const found = templates.find((item) => item.id === select.value);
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
      .catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function campaigns() {
    const isGroups = audience === "groups";
    const recipients = isGroups ? state.counts.groups : state.counts.contacts;
    const texts = state.messages[audience] || blank();
    const messages = texts.filter((item) => item.trim());
    const conn = connectionCopy();
    const connected = connectionKey() === "connected";
    const done = [recipients > 0, messages.length > 0, connected];
    const ready = done.every(Boolean);
    const pace = state.pacing[audience] || state.pacing.contacts;
    const summary = messages.length ? texts.map((text, index) => text.trim() ? `<div class="message-row"><span class="message-index">${index + 1}</span><span class="message-text">${esc(text)}</span></div>` : "").join("") : `<div class="empty-inline">${esc(t("campaigns.noMessages"))}</div>`;
    return `<div class="page">
      ${header("campaigns.title", "campaigns.subtitle", `
        <button class="button secondary" data-route="composer">${icon("compose")}${esc(t("campaigns.edit"))}</button>
        <button class="button primary" data-action="launch-campaign">${icon("campaigns")}${esc(t("campaigns.launch"))}</button>`)}
      <div class="toolbar">
        <div class="panel-tabs">
          <button class="panel-tab ${!isGroups ? "active" : ""}" data-audience="contacts">${esc(t("campaigns.contacts"))}<span class="count">${num(state.counts.contacts)}</span></button>
          <button class="panel-tab ${isGroups ? "active" : ""}" data-audience="groups">${esc(t("campaigns.groups"))}<span class="count">${num(state.counts.groups)}</span></button>
        </div>
        <span class="notice ${ready ? "success" : "warning"}" style="padding:7px 10px">${icon(ready ? "check" : "alert")}${esc(ready ? t("campaigns.readiness") : t("campaigns.notReady"))}</span>
      </div>
      <div class="campaign-grid">
        <div>
          <div class="card mb-16">
            <div class="card-header"><div><h2>${esc(t("campaigns.checklist"))}</h2><p>${esc(t("campaigns.subtitle"))}</p></div></div>
            <div class="card-body steps">
              ${stepRow(1, done[0], t(done[0] ? "campaigns.step.contacts" : "campaigns.step.contactsPending"), t(done[0] ? "campaigns.step.contactsDesc" : "campaigns.step.contactsEmpty", { count: num(recipients) }), "contacts", "upload")}
              ${stepRow(2, done[1], t(done[1] ? "campaigns.step.message" : "campaigns.step.messagePending"), t(done[1] ? "campaigns.step.messageDesc" : "campaigns.step.messageEmpty"), "composer", "compose")}
              ${stepRow(3, done[2], t(done[2] ? "campaigns.step.connection" : "campaigns.step.connectionPending"), t(done[2] ? "campaigns.step.connectionDesc" : "campaigns.step.connectionEmpty"), "connect", "wifi")}
            </div>
          </div>
          <div class="card mb-16">
            <div class="card-header"><div><h2>${esc(t("campaigns.messages"))}</h2><p>${esc(t("campaigns.messagesDesc"))}</p></div><button class="text-link" data-route="composer">${esc(t("campaigns.edit"))}</button></div>
            <div class="card-body message-summary">${summary}</div>
          </div>
          <div class="card">
            <div class="card-header"><div><h2>${esc(t("campaigns.pacing"))}</h2><p>${esc(t("campaigns.pacingDesc"))}</p></div><button class="button secondary small" data-action="save-pacing">${esc(t("campaigns.savePacing"))}</button></div>
            <div class="card-body">
              <div class="field-grid">
                <div class="field"><label>${esc(t("campaigns.pauseAfter"))} (${esc(t("campaigns.messagesUnit"))})</label><input id="pace-every" type="number" min="1" max="86400" value="${Number(pace.pauseEvery) || 1}"></div>
                <div class="field"><label>${esc(t("campaigns.for"))} (${esc(t("campaigns.from"))})</label><input id="pace-pause-from" type="number" min="0" max="86400" value="${Number(pace.pauseFrom) || 0}"></div>
                <div class="field"><label>${esc(t("campaigns.for"))} (${esc(t("campaigns.to"))})</label><input id="pace-pause-to" type="number" min="0" max="86400" value="${Number(pace.pauseTo) || 0}"></div>
                <div class="field"><label>${esc(t("campaigns.waitBetween"))} (${esc(t("campaigns.from"))})</label><input id="pace-wait-from" type="number" min="0" max="86400" value="${Number(pace.waitFrom) || 0}"></div>
                <div class="field"><label>${esc(t("campaigns.waitBetween"))} (${esc(t("campaigns.to"))})</label><input id="pace-wait-to" type="number" min="0" max="86400" value="${Number(pace.waitTo) || 0}"></div>
              </div>
              <div class="notice mt-12">${icon("clock")}<span>${esc(t("campaigns.groupNote"))}</span></div>
            </div>
          </div>
        </div>
        <div>
          <div class="card mb-16">
            <div class="card-header"><div><h2>${esc(t("campaigns.launch"))}</h2><p>${esc(t("campaigns.launchNote"))}</p></div></div>
            <div class="card-body">
              <div class="notice ${ready ? "success" : "warning"}">${icon(ready ? "check" : "alert")}<span>${esc(ready ? t("campaigns.readiness") : t("campaigns.launchBlockedBody"))}</span></div>
              <button class="button primary mt-12" style="width:100%" data-action="launch-campaign" ${ready ? "" : "disabled"}>${icon("campaigns")}${esc(t("campaigns.launch"))}</button>
            </div>
          </div>
          <div class="card mb-16">
            <div class="card-header"><div><h2>${esc(t("campaigns.status"))}</h2><p>${esc(state.running ? t("campaigns.activeDesc") : t("campaigns.noActiveDesc"))}</p></div></div>
            <div class="card-body">
              <div class="audience-row"><span>${esc(t("home.stats.connection"))}</span><strong style="color:${connected ? "var(--success)" : "var(--muted)"}">${esc(conn.title)}</strong></div>
              <div class="audience-row"><span>${esc(t("composer.recipients", { count: num(recipients) }))}</span><strong>${esc(isGroups ? t("campaigns.groups") : t("campaigns.contacts"))}</strong></div>
              <div class="flex gap-8 mt-12">
                <button class="button secondary" style="flex:1" data-action="pause-campaign" ${state.running ? "" : "disabled"}>${icon("pause")}${esc(t("campaigns.pause"))}</button>
                <button class="button danger" style="flex:1" data-action="stop-campaign" ${state.running ? "" : "disabled"}>${icon("x")}${esc(t("campaigns.stop"))}</button>
              </div>
            </div>
          </div>
          <div class="notice">${icon("info")}<span>${esc(t("campaigns.groupNote"))}</span></div>
        </div>
      </div>
    </div>`;
  }

  function stepRow(number, done, title, description, action, iconName) {
    return `<div class="step ${done ? "done" : ""}">
      <span class="step-marker">${done ? icon("check") : number}</span>
      <span class="step-copy"><strong>${esc(title)}</strong><small>${esc(description)}</small></span>
      ${done ? "" : `<button class="button secondary small step-action" data-${action === "connect" ? "action" : "route"}="${action}">${icon(iconName)}${esc(action === "connect" ? t("home.quick.connect") : action === "composer" ? t("campaigns.edit") : t("contacts.import"))}</button>`}
    </div>`;
  }

  function tools() {
    const query = toolQuery.trim().toLowerCase();
    const categories = [
      { id: "all", key: "tools.category.all" },
      { id: "collect", key: "tools.category.collect" },
      { id: "groups", key: "tools.category.groups" },
      { id: "automate", key: "tools.category.automate" },
      { id: "leads", key: "tools.category.leads" }
    ];
    let list = state.tools.slice();
    if (toolFavoritesOnly) list = list.filter((tool) => favorites.indexOf(tool.id) >= 0);
    if (toolCategory !== "all") list = list.filter((tool) => String(tool.category || "").toLowerCase() === toolCategory);
    if (query) {
      list = list.filter((tool) => [tool.title, tool.summary, tool.category, toolTitle(tool), toolDescription(tool)].some((value) => String(value || "").toLowerCase().includes(query)));
    }
    const recent = recentTools.map(toolById).filter(Boolean).slice(0, 4);
    const favoritesList = state.tools.filter((tool) => favorites.indexOf(tool.id) >= 0);
    const showSections = !toolFavoritesOnly && toolCategory === "all" && !query;
    const cards = list.map(toolCard).join("");
    return `<div class="page">
      ${header("tools.title", "tools.subtitle", `<button class="button secondary" data-route="accounts">${icon("wifi")}${esc(connectionCopy().title)}</button>`)}
      <div class="toolbar">
        <div class="toolbar-left"><label class="search-field">${icon("search")}<input id="tool-search" type="search" value="${esc(toolQuery)}" placeholder="${esc(t("tools.search"))}" autocomplete="off"></label></div>
        <div class="toolbar-right"><button class="button ${toolFavoritesOnly ? "primary" : "secondary"}" data-action="toggle-favorites">${icon("star")}${esc(t("tools.favorites"))}</button></div>
      </div>
      <div class="tool-categories">
        ${categories.map((category) => `<button class="category-chip ${!toolFavoritesOnly && toolCategory === category.id ? "active" : ""}" data-category="${category.id}">${esc(t(category.key))}</button>`).join("")}
      </div>
      ${showSections && recent.length ? `<div class="section-heading"><h2>${esc(t("tools.recent"))}</h2></div><div class="recent-tools mb-16">${recent.map((tool) => `<button class="recent-chip" data-tool-id="${esc(tool.id)}">${icon(categoryIcon(tool.category))}<span>${esc(toolTitle(tool))}</span></button>`).join("")}</div>` : ""}
      ${toolFavoritesOnly && !favoritesList.length ? emptyState("star", t("tools.emptyTitle"), t("tools.favoritesEmpty"), `<button class="button primary" data-action="toggle-favorites">${esc(t("tools.all"))}</button>`) : `
        <div class="section-heading"><h2>${esc(toolFavoritesOnly ? t("tools.favorites") : toolCategory === "all" ? t("tools.all") : t("tools.category." + toolCategory))}</h2><span class="text-xs subtle">${esc(t("tools.count", { count: num(list.length) }))}</span></div>
        ${list.length ? `<div class="tool-grid">${cards}</div>` : emptyState("search", t("tools.emptyTitle"), t("tools.emptyBody"), "")}`}
    </div>`;
  }

  function toolCard(tool) {
    const favorite = favorites.indexOf(tool.id) >= 0;
    return `<div class="tool-card" role="button" tabindex="0" data-tool-id="${esc(tool.id)}">
      <div class="tool-card-top">
        <span class="tool-tile">${icon(categoryIcon(tool.category))}</span>
        <button class="favorite-button ${favorite ? "active" : ""}" data-favorite="${esc(tool.id)}" title="${esc(t("tools.favorites"))}">${icon("star")}</button>
      </div>
      <h3>${esc(toolTitle(tool))}</h3>
      <p>${esc(toolDescription(tool))}</p>
      <div class="tool-meta"><span class="tag">${esc(t("tools.category." + String(tool.category || "").toLowerCase()))}</span><span class="open-hint">${esc(t("tools.open"))}${icon("arrow")}</span></div>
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
    const list = accountsCache || [];
    const conn = connectionCopy();
    const rows = list.length ? list.map((account) => {
      const name = account.name || account.sessionName || "—";
      return `<div class="account-card">
        <div class="account-avatar">${esc(name.charAt(0).toUpperCase())}</div>
        <div class="account-copy"><strong>${esc(name)} ${account.isDefault ? `<span class="badge default">${esc(t("accounts.default"))}</span>` : ""}</strong><small>${esc(account.proxy ? t("accounts.proxy") + ": " + account.proxy : t("accounts.healthNote"))}</small></div>
        <span class="badge ${conn.title === t("connection.connected") ? "default" : "proxy"}">${esc(conn.title)}</span>
        <div class="account-actions">
          <button class="icon-button" data-action="set-default-account" data-account-id="${esc(account.id || "")}" title="${esc(t("accounts.setDefault"))}" ${account.isDefault ? "disabled" : ""}>${icon("star")}</button>
          <button class="icon-button" data-action="open-account" data-account-session="${esc(account.sessionId || "")}" title="${esc(t("accounts.openSession"))}">${icon("external")}</button>
          <button class="icon-button" data-action="delete-account" data-account-session="${esc(account.sessionId || "")}" data-account-name="${esc(name)}" title="${esc(t("accounts.delete"))}" ${account.isDefault ? "disabled" : ""}>${icon("trash")}</button>
        </div>
      </div>`;
    }).join("") : emptyState("accounts", t("accounts.empty"), t("accounts.emptyBody"), `<button class="button primary" data-action="open-browser">${icon("qr")}${esc(t("accounts.openBrowser"))}</button>`);
    return `<div class="page narrow">
      ${header("accounts.title", "accounts.subtitle", `
        <button class="button secondary" data-action="manage-accounts">${icon("settings")}${esc(t("accounts.manage"))}</button>
        <button class="button primary" data-action="open-browser">${icon("qr")}${esc(t("accounts.openBrowser"))}</button>`)}
      <div class="card mb-16">
        <div class="card-header"><div><h2>${esc(t("accounts.health"))}</h2><p>${esc(t("accounts.healthNote"))}</p></div></div>
        <div class="card-body">
          <div class="account-card" style="border:0;padding:4px 0">
            <div class="account-avatar">${conn.title === t("connection.connected") ? icon("check") : icon("wifi")}</div>
            <div class="account-copy"><strong>${esc(conn.title)}</strong><small>${esc(conn.sub)}</small></div>
            <button class="button secondary small" data-action="connect">${esc(conn.title === t("connection.connected") ? t("common.open") : t("home.quick.connect"))}</button>
          </div>
        </div>
      </div>
      <div class="section-heading"><h2>${esc(t("accounts.list"))}</h2><span class="text-xs subtle">${loadingAccounts ? esc(t("common.loading")) : esc(t("accounts.intro"))}</span></div>
      ${loadingAccounts ? `<div class="card pad muted">${esc(t("common.loading"))}</div>` : (list.length ? `<div class="account-list">${rows}</div>` : `<div class="card">${rows}</div>`)}
    </div>`;
  }

  function contactCsv() {
    const rows = contactCsvState.rows;
    const named = rows.filter((row) => row.name && row.name.trim()).length;
    const missing = rows.length - named;
    const fileLine = contactCsvState.fileName
      ? t("contactCsv.fileLoaded", { name: contactCsvState.fileName })
      : (contactCsvState.source === "paste" ? t("contactCsv.pastedSource") : t("contactCsv.notLoaded"));
    const truncated = contactCsvState.truncated
      ? t("contactCsv.truncated", { count: num(rows.length) })
      : t("contactCsv.formats");
    return `<div class="page">
      ${header("contactCsv.title", "contactCsv.subtitle", `
        <button class="button ghost" data-route="tools">${icon("arrow")}${esc(t("contactCsv.back"))}</button>
        <button class="button secondary" data-action="contact-csv-generate" ${rows.length ? "" : "disabled"}>${icon("spark")}${esc(t("contactCsv.generate"))}</button>
        <button class="button secondary" data-action="contact-csv-paste">${icon("paste")}${esc(t("contactCsv.paste"))}</button>
        <button class="button primary" data-action="contact-csv-upload">${icon("upload")}${esc(t("contactCsv.upload"))}</button>`)}
      <div class="card pad mb-16 csv-file">
        <div class="csv-file-main">${icon("folder")}<div><div class="csv-file-name">${esc(fileLine)}</div><div class="csv-file-hint">${esc(t("contactCsv.uploadHint"))}</div></div></div>
        <span class="text-xs subtle">${esc(truncated)}</span>
      </div>
      <div class="stat-grid" style="grid-template-columns:repeat(3,minmax(0,1fr))">
        <div class="stat"><div class="stat-top"><span>${esc(t("contactCsv.rows"))}</span><span class="stat-icon">${icon("contacts")}</span></div><div class="stat-value">${num(rows.length)}</div><div class="stat-foot">${esc(t("contactCsv.rowsFoot"))}</div></div>
        <div class="stat"><div class="stat-top"><span>${esc(t("contactCsv.named"))}</span><span class="stat-icon">${icon("check")}</span></div><div class="stat-value">${num(named)}</div><div class="stat-foot">${esc(t("contactCsv.namedFoot"))}</div></div>
        <div class="stat"><div class="stat-top"><span>${esc(t("contactCsv.missing"))}</span><span class="stat-icon">${icon("alert")}</span></div><div class="stat-value">${num(missing)}</div><div class="stat-foot">${esc(t("contactCsv.missingFoot"))}</div></div>
      </div>
      <div class="toolbar">
        <div class="toolbar-left"><label class="search-field">${icon("search")}<input id="contact-csv-search" type="search" value="${esc(contactCsvState.query)}" placeholder="${esc(t("contactCsv.search"))}" autocomplete="off"></label></div>
        <div class="toolbar-right">
          <button class="button secondary" data-action="contact-csv-export" ${rows.length ? "" : "disabled"}>${icon("download")}${esc(t("contactCsv.export"))}</button>
          <button class="button danger" data-action="contact-csv-clear" ${rows.length ? "" : "disabled"}>${icon("trash")}${esc(t("contactCsv.clear"))}</button>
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
    if (!contactCsvState.rows.length) {
      return `<div class="card">${emptyState("upload", t("contactCsv.empty"), t("contactCsv.emptyBody"), `<button class="button primary" data-action="contact-csv-upload">${icon("upload")}${esc(t("contactCsv.upload"))}</button><button class="button secondary" data-action="contact-csv-paste">${icon("paste")}${esc(t("contactCsv.paste"))}</button>`)}</div>`;
    }
    const filtered = contactCsvFiltered();
    if (!filtered.length) {
      return `<div class="card">${emptyState("search", t("contactCsv.noMatch"), t("contactCsv.noMatchBody"), "")}</div>`;
    }
    const pages = Math.max(1, Math.ceil(filtered.length / CONTACT_CSV_PAGE_SIZE));
    const page = Math.min(Math.max(0, contactCsvState.page), pages - 1);
    contactCsvState.page = page;
    const start = page * CONTACT_CSV_PAGE_SIZE;
    const slice = filtered.slice(start, start + CONTACT_CSV_PAGE_SIZE);
    const body = slice.map(({ row, index }) => `<tr>
      <td class="muted">${num(index + 1)}</td>
      <td class="mono">${esc(row.number)}</td>
      <td>${row.name ? esc(row.name) : `<span class="csv-name-missing">${esc(t("contactCsv.noName"))}</span>`}</td>
      <td class="csv-row-actions"><button class="button ghost small" data-action="contact-csv-rename" data-row-index="${index}" data-row-name="${esc(row.name || "")}">${icon("compose")}${esc(t("contactCsv.rename"))}</button></td>
    </tr>`).join("");
    return `<div class="table-wrap">
      <table>
        <colgroup><col style="width:64px"><col style="width:34%"><col><col style="width:124px"></colgroup>
        <thead><tr><th>${esc(t("contactCsv.index"))}</th><th>${esc(t("contactCsv.number"))}</th><th>${esc(t("contactCsv.name"))}</th><th class="align-end">${esc(t("contactCsv.edit"))}</th></tr></thead>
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
      toast(error.message || t("toast.error"), "error");
      if (route === "contact-csv") render();
    });
  }

  function uploadContactCsv() {
    bridge.send("contacts-file-pick", {}).then((data) => {
      if (!data || data.cancelled) return;
      applyContactCsvSnapshot(data);
      toast(t("contactCsv.loadedToast", { count: num(contactCsvState.rows.length) }), "success");
      if (contactCsvState.skipped) toast(t("contactCsv.skipped", { count: num(contactCsvState.skipped) }), "info");
      if (contactCsvState.truncated) toast(t("contactCsv.truncated", { count: num(contactCsvState.rows.length) }), "warning");
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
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
        }).catch((error) => toast(error.message || t("toast.error"), "error"));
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
    const body = showModal(t("contactCsv.pasteTitle"), t("contactCsv.pasteBody"), [
      { label: t("modal.cancel") },
      { label: t("contactCsv.pasteAction"), kind: "primary", onClick: (element) => {
        const area = element.querySelector("#csv-paste-text");
        const text = area ? area.value : "";
        if (!text.trim()) {
          toast(t("contactCsv.pasteEmpty"), "warning");
          return false;
        }
        bridge.send("contacts-file-paste", { text }).then((data) => {
          applyContactCsvSnapshot(data.snapshot || {});
          const parts = [];
          if (data.added) parts.push(t("contactCsv.pasteAdded", { count: num(data.added) }));
          if (data.duplicates) parts.push(t("contactCsv.pasteDuplicates", { count: num(data.duplicates) }));
          if (data.invalid) parts.push(t("contactCsv.pasteInvalid", { count: num(data.invalid) }));
          toast(parts.join(" ") || t("contactCsv.pasteNoChange"), data.added ? "success" : "info");
          closeModal();
        }).catch((error) => toast(error.message || t("toast.error"), "error"));
        return false;
      } }
    ]);
    body.innerHTML = `<label class="field"><span>${esc(t("contactCsv.pasteLabel"))}</span><textarea id="csv-paste-text" class="paste-area" placeholder="${esc(t("contactCsv.pastePlaceholder"))}" spellcheck="false"></textarea></label>
      <p class="paste-hint">${esc(t("contactCsv.pasteHint"))}</p>`;
    const area = document.getElementById("csv-paste-text");
    if (area) area.focus();
  }

  function renameContactCsv(element) {
    const index = Number(element.getAttribute("data-row-index"));
    const current = element.getAttribute("data-row-name") || "";
    promptAction(t("contactCsv.renameTitle"), t("contactCsv.nameLabel"), current, (value) => {
      bridge.send("contacts-file-rename", { index: index, name: value }).then((data) => {
        applyContactCsvSnapshot(data);
        toast(t("contactCsv.renamed"), "success");
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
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
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function clearContactCsv() {
    if (!contactCsvState.rows.length) return;
    confirmAction(t("contactCsv.clearTitle"), t("contactCsv.clearBody"), t("modal.remove"), () => {
      bridge.send("contacts-file-clear", {}).then((data) => {
        applyContactCsvSnapshot(data);
        toast(t("contactCsv.cleared"), "success");
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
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
      <span class="gm-row-name">${esc(group.name || group.id)}</span>
      <span class="gm-row-id">${esc(group.id)}</span>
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
    }).catch((error) => toast(error.message || t("toast.error"), "error")).finally(() => {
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
    }).catch((error) => toast(error.message || t("toast.error"), "error")).finally(() => {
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
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function resetGroupMembers() {
    groupMembersState.mode = "";
    groupMembersState.groups = [];
    groupMembersState.selected.clear();
    groupMembersState.query = "";
    groupMembersState.result = null;
    render();
  }

  function activityPage() {
    const rows = activity.length ? activity.map(activityRowFull).join("") : emptyState("activity", t("activity.empty"), t("activity.emptyBody"), "");
    return `<div class="page narrow">
      ${header("activity.title", "activity.subtitle", `<button class="button secondary" data-action="clear-activity" ${activity.length ? "" : "disabled"}>${icon("trash")}${esc(t("activity.clear"))}</button>`)}
      <div class="card"><div class="card-body">${rows}</div></div>
    </div>`;
  }

  function activityRow(entry) {
    return `<div class="activity-item"><span class="activity-dot"></span><span class="activity-copy"><strong>${esc(activityText(entry))}</strong><small>${esc(formatTime(entry.ts))}</small></span></div>`;
  }

  function activityRowFull(entry) {
    return `<div class="log-row"><span class="log-time">${esc(formatDay(entry.ts))} · ${esc(formatTime(entry.ts))}</span><span class="log-copy">${esc(activityText(entry))}</span><span class="log-kind">${esc(entry.kind)}</span></div>`;
  }

  function activityText(entry) {
    const base = ACTIVITY_TEXT[entry.kind] ? ACTIVITY_TEXT[entry.kind][state.language] || ACTIVITY_TEXT[entry.kind].en : entry.kind;
    const extra = entry.value || entry.name || "";
    return extra ? base + " · " + extra : base;
  }

  function settings() {
    const tabs = [
      { id: "general", label: t("settings.general") },
      { id: "appearance", label: t("settings.appearance") },
      { id: "advanced", label: t("settings.advanced") },
      { id: "data", label: t("settings.data") },
      { id: "about", label: t("settings.about") }
    ];
    let body = "";
    if (settingsTab === "general") {
      body = `<div class="card mb-16">
        <div class="card-header"><div><h2>${esc(t("settings.language"))}</h2><p>${esc(t("settings.languageDesc"))}</p></div></div>
        <div class="card-body">
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.language"))}</strong><small>${esc(t("settings.languageDesc"))}</small></div>
            <div class="segmented"><button data-language="en" class="${state.language === "en" ? "active" : ""}">English</button><button data-language="ar" class="${state.language === "ar" ? "active" : ""}">العربية</button></div>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.advanced"))}</strong><small>${esc(t("settings.advancedDesc"))}</small></div><button class="button secondary small" data-settings-tab="advanced">${esc(t("settings.openAdvanced"))}</button></div>
        </div>
      </div>`;
    } else if (settingsTab === "appearance") {
      body = `<div class="card mb-16">
        <div class="card-header"><div><h2>${esc(t("settings.appearance"))}</h2></div></div>
        <div class="card-body">
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.reduceMotion"))}</strong><small>${esc(t("settings.reduceMotionDesc"))}</small></div>
            <button class="segmented" data-action="toggle-motion"><span class="${prefs.reduceMotion ? "active" : ""}">${esc(t("common.on"))}</span><span class="${!prefs.reduceMotion ? "active" : ""}">${esc(t("common.off"))}</span></button>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.compact"))}</strong><small>${esc(t("settings.compactDesc"))}</small></div>
            <button class="segmented" data-action="toggle-compact"><span class="${prefs.compact ? "active" : ""}">${esc(t("common.on"))}</span><span class="${!prefs.compact ? "active" : ""}">${esc(t("common.off"))}</span></button>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.reset"))}</strong><small>${esc(t("settings.resetDone"))}</small></div><button class="button secondary small" data-action="reset-prefs">${esc(t("settings.reset"))}</button></div>
        </div>
      </div>`;
    } else if (settingsTab === "advanced") {
      const adv = state.advanced || {};
      body = `<div class="card mb-16">
        <div class="card-header"><div><h2>${esc(t("settings.behaviour"))}</h2><p>${esc(t("settings.advancedDesc"))}</p></div></div>
        <div class="card-body">
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.hideLinkPreviews"))}</strong><small>${esc(t("settings.hideLinkPreviewsDesc"))}</small></div>
            <label class="switch"><input id="adv-link-previews" type="checkbox" ${adv.disableLinkPreview ? "checked" : ""}><span></span></label>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.skipMissing"))}</strong><small>${esc(t("settings.skipMissingDesc"))}</small></div>
            <label class="switch"><input id="adv-filter-numbers" type="checkbox" ${adv.filterNumbers ? "checked" : ""}><span></span></label>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.mapsLayout"))}</strong><small>${esc(t("settings.mapsLayoutDesc"))}</small></div>
            <select class="select" id="adv-maps-layout"><option value="1" ${Number(adv.mapsLayout) !== 2 ? "selected" : ""}>${esc(t("settings.mapsNew"))}</option><option value="2" ${Number(adv.mapsLayout) === 2 ? "selected" : ""}>${esc(t("settings.mapsClassic"))}</option></select>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.scrollDelay"))}</strong><small>${esc(t("settings.scrollDelayDesc"))}</small></div>
            <div class="flex items-center gap-8"><input class="select" id="adv-scroll-delay" type="number" min="1" max="60" value="${Number(adv.scrollDelay) || 2}" style="width:74px"><span class="text-xs subtle">${esc(t("settings.seconds"))}</span></div>
          </div>
          <div class="setting-row"><div class="setting-copy"><strong>${esc(t("settings.builtInBrowser"))}</strong><small>${esc(t("settings.builtInBrowserDesc"))}</small></div><span class="badge default">${esc(t("settings.builtInBrowserValue"))}</span></div>
          <div class="flex" style="justify-content:flex-end;padding-top:14px"><button class="button primary" data-action="save-advanced-settings">${esc(t("settings.saveAdvanced"))}</button></div>
        </div>
      </div>`;
    } else if (settingsTab === "data") {
      body = `<div class="card mb-16">
        <div class="card-header"><div><h2>${esc(t("settings.data"))}</h2></div></div>
        <div class="card-body">
          <dl class="kv"><dt>${esc(t("settings.dataFolder"))}</dt><dd>${esc(state.dataFolder || "—")}</dd></dl>
          <dl class="kv"><dt>${esc(t("settings.version"))}</dt><dd>${esc(state.version)}</dd></dl>
          <dl class="kv"><dt>${esc(t("settings.webview"))}</dt><dd>${esc(state.webviewVersion || "—")}</dd></dl>
          <div class="flex gap-8 mt-12"><button class="button secondary small" data-action="open-folder">${icon("folder")}${esc(t("settings.openFolder"))}</button><button class="button secondary small" data-route="accounts">${icon("accounts")}${esc(t("accounts.manage"))}</button></div>
        </div>
      </div>`;
    } else {
      body = `<div class="card mb-16">
        <div class="card-header"><div><h2>${esc(t("settings.about"))}</h2></div></div>
        <div class="card-body">
          <p class="muted" style="margin-top:0">${esc(t("settings.aboutText"))}</p>
          <dl class="kv"><dt>${esc(t("settings.version"))}</dt><dd>${esc(state.version)}</dd></dl>
          <dl class="kv"><dt>${esc(t("settings.webview"))}</dt><dd>${esc(state.webviewVersion || "—")}</dd></dl>
          <dl class="kv"><dt>${esc(t("settings.license"))}</dt><dd>${esc(state.license || "—")}</dd></dl>
          <dl class="kv"><dt>${esc(t("settings.dataFolder"))}</dt><dd>${esc(state.dataFolder || "—")}</dd></dl>
        </div>
      </div>`;
    }
    return `<div class="page narrow">
      ${header("settings.title", "settings.subtitle", "")}
      <div class="settings-layout">
        <div class="settings-nav">${tabs.map((tab) => `<button class="${settingsTab === tab.id ? "active" : ""}" data-settings-tab="${tab.id}">${esc(tab.label)}</button>`).join("")}</div>
        <div>${body}</div>
      </div>
    </div>`;
  }

  function bindSettings() {
    // Settings uses delegated events; this hook is kept for page-specific focus work.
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

  function categoryIcon(category) {
    const key = String(category || "").toLowerCase();
    if (key === "collect") return "download";
    if (key === "groups") return "contacts";
    if (key === "automate") return "spark";
    if (key === "leads") return "map";
    return "tools";
  }

  // ---- Leads: Google Maps data pipeline with daily refresh and dedupe ----
  const leadsState = {
    loaded: false,
    loading: false,
    data: null,
    query: "",
    offset: 0,
    limit: 50,
    results: [],
    resultsTotal: 0,
    resultsLoaded: false,
    resultsLoading: false,
    searchTimer: null
  };

  function leadsSnapshot() {
    const data = leadsState.data || {};
    return {
      engine: data.engine || { installed: false, version: "" },
      schedule: data.schedule || { enabled: false, time: "09:00" },
      stats: data.stats || { places: 0, jobs: 0, runs: 0, lastSeen: "" },
      dailyRunning: !!data.dailyRunning,
      jobs: Array.isArray(data.jobs) ? data.jobs : []
    };
  }

  function loadLeads(force) {
    if (leadsState.loading || (leadsState.loaded && !force)) return;
    leadsState.loading = true;
    bridge.send("maps-state").then((data) => {
      leadsState.loading = false;
      leadsState.loaded = true;
      leadsState.data = data.state || {};
      if (route === "leads") renderLeadsLive();
    }).catch((error) => {
      leadsState.loading = false;
      toast(error.message || t("toast.error"), "error");
    });
  }

  function loadLeadsResults() {
    leadsState.resultsLoading = true;
    bridge.send("maps-results", { q: leadsState.query, offset: leadsState.offset, limit: leadsState.limit }).then((data) => {
      leadsState.resultsLoading = false;
      leadsState.resultsLoaded = true;
      leadsState.results = Array.isArray(data.rows) ? data.rows : [];
      leadsState.resultsTotal = Number(data.total) || 0;
      updateLeadsResults();
    }).catch((error) => {
      leadsState.resultsLoading = false;
      toast(error.message || t("toast.error"), "error");
    });
  }

  function leadsDate(value) {
    if (!value) return "";
    try {
      return new Date(value).toLocaleString(locale());
    } catch (error) {
      return String(value);
    }
  }

  function leadsStatusLabel(status) {
    const key = "leads.status." + (status || "idle");
    const value = t(key);
    return value === key ? String(status || "") : value;
  }

  function leadsStatusClass(status) {
    if (status === "running" || status === "done") return "default";
    if (status === "failed") return "danger";
    return "proxy";
  }

  function leadsEngineNotice() {
    return `<div class="notice warning">${icon("alert")}<span>${esc(t("leads.engineMissing"))}</span></div>`;
  }

  function leadsStats(snap) {
    const stats = snap.stats;
    return [
      [t("leads.statPlaces"), num(stats.places), "map"],
      [t("leads.statJobs"), num(stats.jobs), "target"],
      [t("leads.statRuns"), num(stats.runs), "activity"],
      [t("leads.statLastSeen"), leadsDate(stats.lastSeen) || "—", "clock"]
    ].map((item) => `<div class="stat"><div class="stat-top"><span>${esc(item[0])}</span><span class="stat-icon">${icon(item[2])}</span></div><div class="stat-value">${esc(item[1])}</div></div>`).join("");
  }

  function leadsProgress(job) {
    return `<span class="badge proxy">${esc(t("leads.statFound"))} ${num(job.found)}</span>
      <span class="badge default">${icon("check")}${esc(t("leads.statNew"))} ${num(job.inserted)}</span>
      <span class="badge proxy">${esc(t("leads.statUpdated"))} ${num(job.updated)}</span>
      <span class="badge proxy">${esc(t("leads.statUnchanged"))} ${num(job.unchanged)}</span>`;
  }

  function leadsQueriesSummary(job) {
    const queries = String(job.queries || "").split("\n").filter((line) => line.trim());
    if (!queries.length) return "";
    return queries[0] + (queries.length > 1 ? ` +${queries.length - 1}` : "");
  }

  function leadsJobCard(job) {
    const running = job.status === "running";
    const canResume = ["paused", "failed", "cancelled"].indexOf(job.status) >= 0;
    return `<div class="card job-card">
      <div class="job-head">
        <div class="job-title">
          <strong>${esc(job.name)}</strong>
          <span class="badge ${leadsStatusClass(job.status)}">${esc(leadsStatusLabel(job.status))}</span>
          ${job.daily ? `<span class="badge default">${icon("clock")}${esc(t("leads.daily"))}</span>` : ""}
        </div>
        <div class="job-actions">
          ${running
            ? `<button class="button secondary small" data-leads-action="pause" data-job="${esc(job.id)}">${icon("pause")}${esc(t("leads.pause"))}</button>
               <button class="button secondary small" data-leads-action="cancel" data-job="${esc(job.id)}">${icon("x")}${esc(t("leads.cancel"))}</button>`
            : `<button class="button primary small" data-leads-action="start" data-job="${esc(job.id)}">${icon("play")}${esc(canResume ? t("leads.resume") : t("leads.start"))}</button>
               <button class="button secondary small" data-leads-action="edit" data-job="${esc(job.id)}">${esc(t("leads.edit"))}</button>
               <button class="button secondary small" data-leads-action="delete" data-job="${esc(job.id)}" aria-label="${esc(t("leads.delete"))}">${icon("trash")}</button>`}
        </div>
      </div>
      <div class="job-meta">
        <span>${esc(leadsQueriesSummary(job))}</span>
        <span>${esc(t("leads.lastRun"))}: ${esc(leadsDate(job.lastRunAt) || "—")}</span>
      </div>
      <div class="job-progress" id="leads-progress-${esc(job.id)}">${leadsProgress(job)}</div>
      ${job.lastError ? `<div class="job-error">${esc(job.lastError)}</div>` : ""}
    </div>`;
  }

  function leadsJobs(snap) {
    if (!snap.jobs.length) {
      return `<div class="card pad"><div class="empty-inline">${esc(t("leads.jobsEmpty"))}</div><button class="button primary small" data-leads-action="new">${icon("plus")}${esc(t("leads.newJob"))}</button></div>`;
    }
    return snap.jobs.map(leadsJobCard).join("");
  }

  function leadsResultsTable() {
    if (leadsState.resultsLoading && !leadsState.results.length) {
      return `<div class="empty-inline">${esc(t("leads.loading"))}</div>`;
    }
    if (!leadsState.results.length) {
      return `<div class="empty-inline">${esc(t("leads.resultsEmpty"))}</div>`;
    }
    const rows = leadsState.results.map((row) => `<tr>
      <td><div class="cell-main"><span class="row-avatar">${esc((row.title || "#").charAt(0).toUpperCase())}</span><span class="cell-name">${esc(row.title)}</span></div><div class="subtle">${esc(row.category || "")}</div></td>
      <td><span class="mono">${esc(row.phone || "—")}</span></td>
      <td><span class="mono">${esc(row.website || "—")}</span></td>
      <td>${esc(row.address || "")}</td>
      <td>${row.rating ? `<span class="badge default">${icon("star")}${esc(row.rating)}</span>` : "—"}</td>
      <td><span class="subtle">${esc(leadsDate(row.lastSeen))}</span></td>
    </tr>`).join("");
    const from = leadsState.offset + 1;
    const to = Math.min(leadsState.offset + leadsState.limit, leadsState.resultsTotal);
    return `<table>
      <thead><tr>
        <th>${esc(t("leads.colBusiness"))}</th>
        <th>${esc(t("leads.colPhone"))}</th>
        <th>${esc(t("leads.colWebsite"))}</th>
        <th>${esc(t("leads.colAddress"))}</th>
        <th>${esc(t("leads.colRating"))}</th>
        <th>${esc(t("leads.colLastSeen"))}</th>
      </tr></thead>
      <tbody>${rows}</tbody>
    </table>
    <div class="table-footer">
      <span>${esc(t("leads.resultsCount", { from: num(from), to: num(to), total: num(leadsState.resultsTotal) }))}</span>
      <div class="pager">
        <button class="button secondary small" data-leads-action="prev" ${leadsState.offset === 0 ? "disabled" : ""}>${esc(t("leads.prev"))}</button>
        <button class="button secondary small" data-leads-action="next" ${to >= leadsState.resultsTotal ? "disabled" : ""}>${esc(t("leads.next"))}</button>
      </div>
    </div>`;
  }

  function updateLeadsResults() {
    const host = document.getElementById("leads-results");
    if (host) host.innerHTML = leadsResultsTable();
  }

  function renderLeadsLive() {
    if (route !== "leads") return;
    const heading = document.querySelector("#content .page-header h1");
    if (heading) heading.textContent = t("leads.title");
    const subtitle = document.querySelector("#content .page-header p");
    if (subtitle) subtitle.textContent = t("leads.subtitle");
    const snap = leadsSnapshot();
    const stats = document.getElementById("leads-stats");
    if (stats) stats.innerHTML = leadsStats(snap);
    const jobs = document.getElementById("leads-jobs");
    if (jobs) jobs.innerHTML = leadsJobs(snap);
    const engine = document.getElementById("leads-engine");
    if (engine) engine.innerHTML = snap.engine.installed ? "" : leadsEngineNotice();
    const enabled = document.getElementById("leads-schedule-enabled");
    if (enabled && document.activeElement !== enabled) enabled.checked = snap.schedule.enabled;
    const time = document.getElementById("leads-schedule-time");
    if (time && document.activeElement !== time) time.value = snap.schedule.time;
    const running = document.getElementById("leads-daily-running");
    if (running) running.innerHTML = snap.dailyRunning ? `<span class="badge default">${esc(t("leads.dailyRunning"))}</span>` : "";
  }

  function leads() {
    const snap = leadsSnapshot();
    return `<div class="page">
      ${header("leads.title", "leads.subtitle", `
        <button class="button secondary" data-leads-action="refresh">${icon("refresh")}${esc(t("leads.refresh"))}</button>
        <button class="button primary" data-leads-action="new">${icon("plus")}${esc(t("leads.newJob"))}</button>`)}
      <div id="leads-engine">${snap.engine.installed ? "" : leadsEngineNotice()}</div>
      <div class="stat-grid" id="leads-stats">${leadsStats(snap)}</div>
      <div class="card leads-schedule">
        <div class="card-header"><div><h2>${esc(t("leads.scheduleTitle"))}</h2><p>${esc(t("leads.scheduleDesc"))}</p></div>
          <label class="switch"><input id="leads-schedule-enabled" type="checkbox" ${snap.schedule.enabled ? "checked" : ""}><span></span></label>
        </div>
        <div class="card-body leads-schedule-body">
          <label class="field"><span>${esc(t("leads.scheduleTime"))}</span><input id="leads-schedule-time" type="time" value="${esc(snap.schedule.time)}"></label>
          <span id="leads-daily-running">${snap.dailyRunning ? `<span class="badge default">${esc(t("leads.dailyRunning"))}</span>` : ""}</span>
          <span class="subtle">${esc(t("leads.scheduleHint"))}</span>
        </div>
      </div>
      <div class="section-head"><div><h2>${esc(t("leads.jobsTitle"))}</h2><p>${esc(t("leads.jobsSubtitle"))}</p></div></div>
      <div class="job-grid" id="leads-jobs">${leadsJobs(snap)}</div>
      <div class="section-head"><div><h2>${esc(t("leads.resultsTitle"))}</h2><p>${esc(t("leads.resultsSubtitle"))}</p></div>
        <div class="toolbar-right">
          <label class="search-field">${icon("search")}<input id="leads-results-search" type="search" value="${esc(leadsState.query)}" placeholder="${esc(t("leads.resultsSearch"))}" autocomplete="off"></label>
          <button class="button secondary small" data-leads-action="to-contacts">${icon("contacts")}${esc(t("leads.toContacts"))}</button>
          <button class="button secondary small" data-leads-action="export">${icon("download")}${esc(t("leads.export"))}</button>
        </div>
      </div>
      <div class="table-wrap" id="leads-results">${leadsResultsTable()}</div>
    </div>`;
  }

  function bindLeads() {
    const search = document.getElementById("leads-results-search");
    if (search) {
      search.addEventListener("input", () => {
        leadsState.query = search.value;
        clearTimeout(leadsState.searchTimer);
        leadsState.searchTimer = setTimeout(() => {
          leadsState.offset = 0;
          loadLeadsResults();
        }, 350);
      });
    }
    const enabled = document.getElementById("leads-schedule-enabled");
    const time = document.getElementById("leads-schedule-time");
    const saveSchedule = () => {
      bridge.send("maps-schedule-set", { enabled: !!(enabled && enabled.checked), time: (time && time.value) || "09:00" }).then((data) => {
        leadsState.data = data.state || leadsState.data;
        renderLeadsLive();
        toast(t("leads.scheduleSaved"), "success");
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
    };
    if (enabled) enabled.addEventListener("change", saveSchedule);
    if (time) time.addEventListener("change", saveSchedule);
  }

  function openLeadsJobModal(job) {
    const body = showModal(job ? t("leads.editTitle") : t("leads.newTitle"), t("leads.formHint"), [
      { label: t("modal.cancel") },
      { label: t("leads.save"), kind: "primary", onClick: (element) => saveLeadsJob(element, job) }
    ]);
    body.innerHTML = `<div class="field-grid">
        <label class="field"><span>${esc(t("leads.formName"))}</span><input id="leads-job-name" type="text" maxlength="80" value="${esc(job ? job.name : "")}"></label>
        <label class="field"><span>${esc(t("leads.formLang"))}</span><select id="leads-job-lang"><option value="en" ${!job || job.lang !== "ar" ? "selected" : ""}>English</option><option value="ar" ${job && job.lang === "ar" ? "selected" : ""}>العربية</option></select></label>
      </div>
      <label class="field"><span>${esc(t("leads.formQueries"))}</span><textarea id="leads-job-queries" rows="5" placeholder="${esc(t("leads.formQueriesPlaceholder"))}">${esc(job ? job.queries : "")}</textarea></label>
      <div class="field-grid">
        <label class="field"><span>${esc(t("leads.formDepth"))}</span><input id="leads-job-depth" type="number" min="1" max="200" value="${job ? Number(job.depth) || 10 : 10}"></label>
        <div class="leads-checks">
          <label><input id="leads-job-email" type="checkbox" ${job && job.email ? "checked" : ""}> ${esc(t("leads.formEmail"))}</label>
          <label><input id="leads-job-daily" type="checkbox" ${job && job.daily ? "checked" : ""}> ${esc(t("leads.formDaily"))}</label>
        </div>
      </div>`;
    const name = document.getElementById("leads-job-name");
    if (name) name.focus();
  }

  function saveLeadsJob(element, job) {
    const value = (id) => {
      const input = element.querySelector("#" + id);
      return input ? input.value : "";
    };
    const checked = (id) => {
      const input = element.querySelector("#" + id);
      return !!(input && input.checked);
    };
    const payload = {
      id: job ? job.id : "",
      name: value("leads-job-name"),
      queries: value("leads-job-queries"),
      depth: value("leads-job-depth") === "" ? 10 : Number(value("leads-job-depth")),
      lang: value("leads-job-lang") || "en",
      email: checked("leads-job-email"),
      daily: checked("leads-job-daily")
    };
    if (!payload.queries.trim()) {
      toast(t("leads.queriesRequired"), "error");
      return false;
    }
    bridge.send("maps-save-job", payload).then((data) => {
      leadsState.data = data.state || leadsState.data;
      renderLeadsLive();
      toast(t("leads.saved"), "success");
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
    return true;
  }

  function handleLeadsAction(action, element) {
    const jobId = element.getAttribute("data-job") || "";
    const findJob = () => leadsSnapshot().jobs.find((item) => item.id === jobId);
    if (action === "refresh") {
      loadLeads(true);
      loadLeadsResults();
      return;
    }
    if (action === "new" || action === "edit") {
      if (action === "edit" && !findJob()) return;
      openLeadsJobModal(action === "edit" ? findJob() : null);
      return;
    }
    if (action === "delete") {
      const job = findJob();
      if (!job) return;
      confirmAction(t("leads.deleteTitle"), t("leads.deleteBody", { name: job.name }), t("leads.delete"), () => {
        bridge.send("maps-delete-job", { id: jobId }).then((data) => {
          leadsState.data = data.state || leadsState.data;
          renderLeadsLive();
          toast(t("leads.deleted"), "success");
        }).catch((error) => toast(error.message || t("toast.error"), "error"));
      });
      return;
    }
    if (action === "start" || action === "pause" || action === "cancel") {
      if (!findJob()) return;
      const type = action === "start" ? "maps-start" : action === "pause" ? "maps-pause" : "maps-cancel";
      bridge.send(type, { id: jobId }).then((data) => {
        if (data.state) {
          leadsState.data = data.state;
          renderLeadsLive();
        }
        if (action === "start") toast(data.resumed ? t("leads.resumedToast") : t("leads.startedToast"), "success");
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
      return;
    }
    if (action === "prev") {
      leadsState.offset = Math.max(0, leadsState.offset - leadsState.limit);
      loadLeadsResults();
      return;
    }
    if (action === "next") {
      leadsState.offset += leadsState.limit;
      loadLeadsResults();
      return;
    }
    if (action === "to-contacts") {
      bridge.send("maps-to-contacts", { q: leadsState.query }).then((data) => {
        toast(t("leads.toContactsDone", { count: num(data.added || 0) }), "success");
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
      return;
    }
    if (action === "export") {
      bridge.send("maps-export", { q: leadsState.query }).then((data) => {
        if (data && data.cancelled) return;
        toast(t("leads.exported", { count: num((data && data.count) || 0) }), "success");
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
    }
  }

  function handleMapsEvent(message) {
    const jobs = leadsState.data && Array.isArray(leadsState.data.jobs) ? leadsState.data.jobs : [];
    const job = jobs.find((item) => item.id === message.jobId);
    if (job) {
      job.status = message.status || job.status;
      job.found = Number(message.found) || 0;
      job.inserted = Number(message.inserted) || 0;
      job.updated = Number(message.updated) || 0;
      job.unchanged = Number(message.unchanged) || 0;
      if (message.error) job.lastError = message.error;
      const progress = document.getElementById("leads-progress-" + job.id);
      if (progress) progress.innerHTML = leadsProgress(job);
    }
    if (message.kind === "finished") {
      loadLeads(true);
      leadsState.resultsLoaded = false;
      loadLeadsResults();
      if (message.status === "done") toast(t("leads.finishedToast", { count: num(message.inserted) }), "success");
      else if (message.status === "failed") toast(message.error || t("toast.error"), "error");
    }
  }

  function navigate(nextRoute) {
    if (!nextRoute || nextRoute === route) {
      if (nextRoute) render();
      return;
    }
    route = nextRoute;
    location.hash = nextRoute;
    closeMobileNav();
    render();
    content.scrollTop = 0;
  }

  function closeMobileNav() {
    nav.classList.remove("open");
  }

  function logActivity(kind, data) {
    const entry = Object.assign({ kind: kind, ts: Date.now() }, data || {});
    activity.unshift(entry);
    activity = activity.slice(0, 200);
    saveJson(ACTIVITY_KEY, activity);
  }

  function toast(message, kind) {
    if (!message) return;
    const card = document.createElement("div");
    card.className = "toast " + (kind || "info");
    const iconName = kind === "success" ? "check" : kind === "error" ? "alert" : kind === "warning" ? "alert" : "info";
    card.innerHTML = `${icon(iconName)}<span class="toast-copy">${esc(message)}</span><button aria-label="${esc(t("common.close"))}">${icon("x")}</button>`;
    card.querySelector("button").addEventListener("click", () => card.remove());
    toastStack.appendChild(card);
    setTimeout(() => { if (card.parentNode) card.remove(); }, 4600);
  }

  function showModal(title, body, actions) {
    modalLayer.innerHTML = `<div class="modal" role="dialog" aria-modal="true">
      <div class="modal-head"><h3>${esc(title)}</h3><p>${esc(body)}</p></div>
      <div class="modal-body" id="modal-body"></div>
      <div class="modal-actions">${actions.map((action, index) => `<button class="button ${action.kind || "secondary"}" data-modal-index="${index}">${esc(action.label)}</button>`).join("")}</div>
    </div>`;
    modalLayer.classList.add("open");
    modalLayer.querySelectorAll("[data-modal-index]").forEach((button) => {
      button.addEventListener("click", () => {
        const action = actions[Number(button.getAttribute("data-modal-index"))];
        const bodyElement = document.getElementById("modal-body");
        if (action.onClick && action.onClick(bodyElement) === false) return;
        closeModal();
      });
    });
    modalLayer.onclick = (event) => { if (event.target === modalLayer) closeModal(); };
    return document.getElementById("modal-body");
  }

  function closeModal() {
    modalLayer.classList.remove("open");
    modalLayer.innerHTML = "";
  }

  function confirmAction(title, body, label, callback) {
    showModal(title, body, [
      { label: t("modal.cancel") },
      { label: label, kind: "primary", onClick: callback }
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

  function sendCommand(type, payload, options) {
    const opts = options || {};
    if (opts.toast !== false) {
      const pending = bridge.send(type, payload);
      pending.catch((error) => toast(error.message || t("toast.error"), "error"));
      return pending;
    }
    return bridge.send(type, payload);
  }

  function updatePacing() {
    const read = (id, fallback) => {
      const element = document.getElementById(id);
      const value = element ? Number(element.value) : fallback;
      return Number.isFinite(value) ? Math.max(0, Math.min(86400, Math.trunc(value))) : fallback;
    };
    const payload = {
      audience: audience,
      pauseEvery: read("pace-every", 1) || 1,
      pauseFrom: read("pace-pause-from", 0),
      pauseTo: read("pace-pause-to", 0),
      waitFrom: read("pace-wait-from", 0),
      waitTo: read("pace-wait-to", 0)
    };
    if (payload.pauseTo < payload.pauseFrom || payload.waitTo < payload.waitFrom) {
      toast(t("campaigns.pacingInvalid"), "warning");
      return Promise.resolve();
    }
    return bridge.send("save-pacing", payload).then(() => {
      state.pacing[audience] = payload;
      logActivity("pacingSaved");
      toast(t("campaigns.pacingSaved"), "success");
      render();
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function saveAdvancedSettings() {
    const linkPreviews = document.getElementById("adv-link-previews");
    const filterNumbers = document.getElementById("adv-filter-numbers");
    const mapsLayout = document.getElementById("adv-maps-layout");
    const scrollDelay = document.getElementById("adv-scroll-delay");
    const payload = {
      disableLinkPreview: linkPreviews ? linkPreviews.checked : true,
      filterNumbers: filterNumbers ? filterNumbers.checked : true,
      mapsLayout: mapsLayout ? Number(mapsLayout.value) || 1 : 1,
      scrollDelay: scrollDelay ? Math.max(1, Math.min(60, Number(scrollDelay.value) || 2)) : 2
    };
    bridge.send("save-advanced", payload).then(() => {
      state.advanced = Object.assign({}, state.advanced, payload);
      toast(t("settings.advancedSaved"), "success");
      render();
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function launchCampaign() {
    const recipients = audience === "groups" ? state.counts.groups : state.counts.contacts;
    const hasMessage = (state.messages[audience] || []).some((item) => item.trim());
    if (!recipients || !hasMessage || connectionKey() !== "connected") {
      showModal(t("campaigns.launchBlocked"), t("campaigns.launchBlockedBody"), [{ label: t("modal.ok"), kind: "primary" }]);
      return;
    }
    logActivity("campaignLaunched");
    bridge.send("start-campaign", { audience: audience }).then(() => {
      toast(t("toast.launchOpened"), "info");
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function loadAccounts() {
    if (loadingAccounts) return;
    loadingAccounts = true;
    render();
    bridge.send("list-accounts", {}).then((data) => {
      accountsCache = Array.isArray(data.accounts) ? data.accounts : [];
      loadingAccounts = false;
      if (route === "accounts") render();
    }).catch(() => {
      loadingAccounts = false;
      accountsCache = [];
      if (route === "accounts") render();
    });
  }

  function openTool(id) {
    recentsAdd(id);
    const tool = toolById(id);
    if (tool) logActivity("toolOpened", { value: toolTitle(tool) });
    bridge.send("open-tool", { id: id, title: tool ? toolTitle(tool) : id }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function recentsAdd(id) {
    recentTools = [id].concat(recentTools.filter((item) => item !== id)).slice(0, 5);
    saveJson(RECENT_KEY, recentTools);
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
    const found = templates.find((item) => item.id === id);
    if (!found) return;
    confirmAction(t("common.delete"), found.name, t("modal.remove"), () => {
      templates = templates.filter((item) => item.id !== id);
      saveJson(TEMPLATES_KEY, templates);
      toast(t("composer.templateDeleted"), "success");
      render();
    });
  }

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
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function openAccountSession(sessionId) {
    bridge.send("open-account", { sessionId: sessionId || "" }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function deleteAccount(sessionId, name) {
    if (!sessionId) return;
    confirmAction(t("accounts.deleteTitle"), t("accounts.deleteBody"), t("modal.remove"), () => {
      bridge.send("delete-account", { sessionId: sessionId }).then(() => {
        toast(t("accounts.deleted"), "success");
        refreshAccounts();
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
    });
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
    bridge.send("set-language", { language: next }).catch((error) => toast(error.message || t("toast.error"), "error"));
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
    toast(t("settings.saved"), "success");
  }

  function resetPreferences() {
    prefs.reduceMotion = false;
    prefs.compact = false;
    saveJson(PREFS_KEY, prefs);
    applyPreferences();
    render();
    toast(t("settings.resetDone"), "success");
  }

  function openAdvanced() {
    logActivity("settingsOpened");
    bridge.send("open-settings", {}).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function openBrowser() {
    logActivity("browserOpened");
    bridge.send("open-whatsapp", {}).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function openAccounts() {
    logActivity("accountsOpened");
    accountsCache = null;
    navigate("accounts");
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
      case "toggle-sidebar":
        if (window.innerWidth > 1000) {
          prefs.sidebarCollapsed = !prefs.sidebarCollapsed;
          saveJson(PREFS_KEY, prefs);
          applyPreferences();
        } else {
          nav.classList.toggle("open");
        }
        break;
      case "search": openPalette(); break;
      case "connect": connect(); break;
      case "open-browser": openBrowser(); break;
      case "open-settings": navigate("settings"); break;
      case "open-tool": openTool(element.getAttribute("data-tool-id")); break;
      case "favorite": toggleFavorite(element.getAttribute("data-favorite")); break;
      case "toggle-favorites": toolFavoritesOnly = !toolFavoritesOnly; toolCategory = "all"; render(); break;
      case "toggle-motion": setPreference("reduceMotion", !prefs.reduceMotion); break;
      case "toggle-compact": setPreference("compact", !prefs.compact); break;
      case "reset-prefs": resetPreferences(); break;
      case "save-template": saveTemplate(); break;
      case "delete-template": deleteSelectedTemplate(); break;
      case "insert-var": insertVariable(element.getAttribute("data-token")); break;
      case "clear-message": clearMessage(); break;
      case "save-pacing": updatePacing(); break;
      case "save-advanced-settings": saveAdvancedSettings(); break;
      case "launch-campaign": launchCampaign(); break;
      case "pause-campaign": bridge.send("pause-campaign", {}).catch((error) => toast(error.message || t("toast.error"), "error")); break;
      case "stop-campaign": bridge.send("stop-campaign", {}).catch((error) => toast(error.message || t("toast.error"), "error")); break;
      case "import-contacts": importRows("import-contacts", false); break;
      case "import-groups": importRows("import-groups", true); break;
      case "paste-contacts": openPasteContacts(); break;
      case "download-template": bridge.send("download-template", {}).catch((error) => toast(error.message || t("toast.error"), "error")); break;
      case "download-group-template": bridge.send("download-group-template", {}).catch((error) => toast(error.message || t("toast.error"), "error")); break;
      case "export-contacts": exportContacts(); break;
      case "clear-contacts": clearRows("contacts"); break;
      case "clear-groups": clearRows("groups"); break;
      case "open-folder": openFolder(); break;
      case "open-advanced": openAdvanced(); break;
      case "manage-accounts": logActivity("accountsOpened"); bridge.send("open-accounts", {}).catch((error) => toast(error.message || t("toast.error"), "error")); break;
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
      case "group-members-open": logActivity("browserOpened"); bridge.send("open-whatsapp", {}).catch((error) => toast(error.message || t("toast.error"), "error")); break;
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
      default: break;
    }
  }

  function importRows(command, groups) {
    const before = groups ? state.counts.groups : state.counts.contacts;
    bridge.send(command, {}).then((data) => {
      const after = data && typeof data.count === "number" ? data.count : before;
      const delta = Math.max(0, after - before);
      if (delta > 0) {
        logActivity(groups ? "importGroups" : "importContacts", { value: String(delta) });
        toast(t(groups ? "contacts.importedGroups" : "contacts.imported", { count: delta }), "success");
      } else {
        toast(t("contacts.importNoChange"), "info");
      }
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
  }

  function openPasteContacts() {
    const body = showModal(t("contacts.pasteTitle"), t("contacts.pasteBody"), [
      { label: t("modal.cancel") },
      { label: t("contacts.pasteAction"), kind: "primary", onClick: (element) => {
        const area = element.querySelector("#paste-contacts-text");
        const text = area ? area.value : "";
        if (!text.trim()) {
          toast(t("contacts.pasteEmpty"), "warning");
          return false;
        }
        bridge.send("paste-contacts", { text }).then((data) => {
          const parts = [];
          if (data.added) parts.push(t("contacts.pasteAdded", { count: num(data.added) }));
          if (data.duplicates) parts.push(t("contacts.pasteDuplicates", { count: num(data.duplicates) }));
          if (data.invalid) parts.push(t("contacts.pasteInvalid", { count: num(data.invalid) }));
          toast(parts.join(" ") || t("contacts.pasteNoChange"), data.added ? "success" : "info");
          if (data.added) logActivity("importContacts", { value: String(data.added) });
          closeModal();
        }).catch((error) => toast(error.message || t("toast.error"), "error"));
        return false;
      } }
    ]);
    body.innerHTML = `<label class="field"><span>${esc(t("contacts.pasteLabel"))}</span><textarea id="paste-contacts-text" class="paste-area" placeholder="${esc(t("contacts.pastePlaceholder"))}" spellcheck="false"></textarea></label>
      <p class="paste-hint">${esc(t("contacts.pasteHint"))}</p>`;
    const area = document.getElementById("paste-contacts-text");
    if (area) area.focus();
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
    }).catch((error) => toast(error.message || t("toast.error"), "error"));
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
      }).catch((error) => toast(error.message || t("toast.error"), "error"));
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

  function openPalette() {
    paletteOpen = true;
    palette.classList.add("open");
    palette.setAttribute("aria-hidden", "false");
    const pages = [
      { id: "home", title: t("nav.home"), icon: "home" },
      { id: "composer", title: t("nav.composer"), icon: "compose" },
      { id: "contacts", title: t("nav.contacts"), icon: "contacts" },
      { id: "campaigns", title: t("nav.campaigns"), icon: "campaigns" },
      { id: "tools", title: t("nav.tools"), icon: "tools" },
      { id: "accounts", title: t("nav.accounts"), icon: "accounts" },
      { id: "activity", title: t("nav.activity"), icon: "activity" },
      { id: "settings", title: t("nav.settings"), icon: "settings" }
    ];
    const tools = state.tools.map((tool) => ({ id: tool.id, title: toolTitle(tool), type: "tool", icon: categoryIcon(tool.category), sub: t("nav.tools") }));
    const contacts = state.contacts.slice(0, 6).map((contact) => ({ id: contact.phone, title: contact.name || contact.phone, type: "contact", icon: "contacts", sub: contact.phone }));
    const items = pages.map((page) => Object.assign({ type: "page", sub: t("nav.workspace") }, page)).concat(tools, contacts);
    palette.innerHTML = `<div class="command-box" role="dialog" aria-modal="true">
      <div class="command-input">${icon("search")}<input id="palette-input" type="search" placeholder="${esc(t("top.command"))}" autocomplete="off"><kbd style="font-size:10px;color:var(--subtle)">Esc</kbd></div>
      <div class="command-results" id="palette-results"></div>
    </div>`;
    const input = document.getElementById("palette-input");
    const results = document.getElementById("palette-results");
    const paint = (query) => {
      const q = String(query || "").toLowerCase().trim();
      const filtered = items.filter((item) => !q || [item.title, item.sub].some((value) => String(value || "").toLowerCase().includes(q))).slice(0, 12);
      results.innerHTML = filtered.length ? filtered.map((item, index) => `<button class="command-item ${index === 0 ? "active" : ""}" data-palette-type="${esc(item.type)}" data-palette-id="${esc(item.id)}">${icon(item.icon)}<span>${esc(item.title)}</span><small>${esc(item.sub || "")}</small></button>`).join("") : `<div class="empty-inline" style="padding:18px 12px">${esc(t("common.empty"))}</div>`;
      results.querySelectorAll("[data-palette-type]").forEach((button) => {
        button.addEventListener("click", () => {
          const type = button.getAttribute("data-palette-type");
          const id = button.getAttribute("data-palette-id");
          closePalette();
          if (type === "tool") openTool(id);
          else if (type === "contact") { contactsQuery = id || ""; navigate("contacts"); }
          else navigate(id);
        });
      });
    };
    input.addEventListener("input", () => paint(input.value));
    input.addEventListener("keydown", (event) => {
      if (event.key === "Enter") {
        const first = results.querySelector("[data-palette-type]");
        if (first) first.click();
      }
    });
    palette.onclick = (event) => { if (event.target === palette) closePalette(); };
    paint("");
    setTimeout(() => input.focus(), 20);
  }

  function closePalette() {
    paletteOpen = false;
    palette.classList.remove("open");
    palette.setAttribute("aria-hidden", "true");
    palette.innerHTML = "";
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
    const leadsButton = event.target.closest("[data-leads-action]");
    if (leadsButton) {
      event.preventDefault();
      handleLeadsAction(leadsButton.getAttribute("data-leads-action"), leadsButton);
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
    const audienceButton = event.target.closest("[data-audience]");
    if (audienceButton) {
      const nextAudience = audienceButton.getAttribute("data-audience") === "groups" ? "groups" : "contacts";
      if (route === "contacts") {
        contactsAudience = nextAudience;
        contactsQuery = "";
        contactsSort = { key: "name", direction: 1 };
      } else {
        audience = nextAudience;
        if (route === "composer" || route === "campaigns") variant = 0;
      }
      render();
      return;
    }
    const variantButton = event.target.closest("[data-variant]");
    if (variantButton) {
      variant = Number(variantButton.getAttribute("data-variant")) || 0;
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
      render();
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
      if (paletteOpen) closePalette();
      else if (modalLayer.classList.contains("open")) closeModal();
      else closeMobileNav();
      return;
    }
    if (event.key === "Enter" && event.target && event.target.matches(".tool-card")) {
      openTool(event.target.getAttribute("data-tool-id"));
    }
  });

  // Tool search input is re-created on render; filtering is handled by delegation below.
  document.addEventListener("input", (event) => {
    if (event.target && event.target.id === "contact-csv-search") {
      contactCsvState.query = event.target.value;
      contactCsvState.page = 0;
      refreshContactCsvResults();
      return;
    }
    if (event.target && event.target.id === "gm-search") {
      groupMembersState.query = event.target.value;
      refreshGroupMembersList();
      return;
    }
    if (event.target && event.target.id === "tool-search") {
      toolQuery = event.target.value;
      const focus = event.target.selectionStart;
      render();
      const next = document.getElementById("tool-search");
      if (next) { next.focus(); try { next.setSelectionRange(focus, focus); } catch (_) { } }
    }
  });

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
    const next = (location.hash || "").replace(/^#/, "");
    if (next && next !== route) { route = next; render(); }
  });

  window.YAJES = window.YAJES || {};
  window.YAJES.toolPages = window.YAJES.toolPages || {};
  window.YAJES.toolActions = window.YAJES.toolActions || {};
  window.YAJES.ui = {
    t, esc, icon, header, emptyState, toast, num, bridge, showModal, closeModal, render, navigate, logActivity,
    state: () => state
  };
  window.YAJES.registerToolPage = function (routeName, definition) {
    const def = definition || {};
    if (typeof def.render !== "function") throw new Error("registerToolPage needs a render function: " + routeName);
    window.YAJES.toolPages[routeName] = def;
    if (def.actions) Object.assign(window.YAJES.toolActions, def.actions);
  };

  if (!bridge.init()) {
    content.innerHTML = `<div class="boot-screen"><div class="boot-mark">Y</div><p>${esc(t("toast.bridge"))}</p></div>`;
  } else {
    const initial = (location.hash || "").replace(/^#/, "");
    if (["home", "composer", "contacts", "campaigns", "leads", "contact-csv", "group-members", "tools", "accounts", "activity", "settings"].indexOf(initial) >= 0 || (window.YAJES.toolPages && window.YAJES.toolPages[initial])) route = initial;
    bridge.send("ready", { route: route }).then((data) => {
      if (data && data.state) applyState(data.state);
      else if (data) applyState(data);
      render();
    }).catch((error) => {
      content.innerHTML = `<div class="boot-screen"><div class="boot-mark">Y</div><p>${esc(error.message || t("toast.error"))}</p><button class="button secondary mt-12" onclick="location.reload()">${esc(t("common.retry"))}</button></div>`;
    });
  }
})();
