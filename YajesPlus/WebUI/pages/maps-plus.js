// Yajes Plus 1.1.0 (feat/maps): "Maps power tools" - duplicate clean-up, website/email enrichment, whole-city grid
// searches and filtered export for Google Maps leads. Opened from the Leads page; talks to YajesForm.MapsPlus.cs.
(function () {
  "use strict";

  const ui = window.YAJES.ui;

  window.YAJES.i18n.add("en", {
    "mapsPlus.title": "Maps power tools",
    "mapsPlus.subtitle": "Clean duplicates, enrich leads, cover a whole city and export exactly the leads you need.",
    "mapsPlus.open": "Power tools",
    "mapsPlus.openTip": "Duplicates, enrichment, whole-city coverage and filtered export",
    "mapsPlus.back": "Back to Leads",
    "mapsPlus.refresh": "Refresh",
    "mapsPlus.loading": "Loading…",
    "mapsPlus.statPlaces": "Leads",
    "mapsPlus.statPhone": "With phone",
    "mapsPlus.statEmail": "With email",
    "mapsPlus.statValid": "Verified emails",
    "mapsPlus.statSocial": "With social profiles",
    "mapsPlus.statDuplicates": "Duplicates found",
    "mapsPlus.cleanTitle": "Duplicates",
    "mapsPlus.cleanDesc": "Phone numbers are saved in international format (+966…) and the same place found twice is merged into one lead, keeping every detail. This happens after every search; use the button to clean what you already have.",
    "mapsPlus.cleanAction": "Clean duplicates",
    "mapsPlus.cleaning": "Cleaning…",
    "mapsPlus.cleanDone": "{merged} duplicates merged, {phones} phone numbers normalised.",
    "mapsPlus.cleanNone": "No duplicates found. {phones} phone numbers normalised.",
    "mapsPlus.byPhone": "Also merge leads that share a phone number",
    "mapsPlus.byPhoneHint": "Unified 9200 and toll-free 800 numbers are shared by branches, so they never merge leads.",
    "mapsPlus.countryHint": "Local numbers use your default country code (+{code}) from Settings.",
    "mapsPlus.mergedToast": "{name}: {count} duplicates merged.",
    "mapsPlus.enrichTitle": "Enrichment",
    "mapsPlus.enrichDesc": "Visits each business website once to find Instagram, Facebook, X, LinkedIn, TikTok and Snapchat profiles and contact emails, then checks every email's domain has a mail server (DNS only, nothing is sent).",
    "mapsPlus.enrichAction": "Enrich leads now",
    "mapsPlus.enrichAll": "Check every website again",
    "mapsPlus.enrichStop": "Stop",
    "mapsPlus.enrichRunning": "Checking websites and emails {done} of {total}…",
    "mapsPlus.enrichDone": "Enrichment finished: {improved} leads got new profiles or emails.",
    "mapsPlus.enrichStopped": "Enrichment stopped. Run it again to continue.",
    "mapsPlus.enrichNothing": "Nothing to enrich: every website has been checked.",
    "mapsPlus.enrichPerJob": "To enrich automatically after each search, turn on Enrichment in a search's settings below.",
    "mapsPlus.jobsTitle": "Searches",
    "mapsPlus.jobsDesc": "Turn on whole-city coverage or automatic enrichment for each saved search.",
    "mapsPlus.jobsEmpty": "No searches yet. Create one on the Leads page.",
    "mapsPlus.jobSettings": "Settings",
    "mapsPlus.jobRunning": "Running",
    "mapsPlus.gridOn": "Whole city",
    "mapsPlus.enrichOn": "Enrichment",
    "mapsPlus.engineEmailOn": "Engine email search",
    "mapsPlus.tiles": "Tiles {done} of {total}",
    "mapsPlus.tilesFailed": "{count} failed",
    "mapsPlus.tilesReset": "Start tiles over",
    "mapsPlus.tilesResetDone": "Tiles reset. The next start covers the whole area again.",
    "mapsPlus.lastMerged": "Last run: {count} duplicates merged",
    "mapsPlus.tileLive": "Map tile {tile} of {tiles}",
    "mapsPlus.optionsTitle": "Search settings",
    "mapsPlus.optionsHint": "Applies to: {name}",
    "mapsPlus.optEnrich": "Enrich after each run (social profiles and email check)",
    "mapsPlus.optGrid": "Cover the whole area with a grid of map tiles",
    "mapsPlus.optGridHint": "Google Maps shows about 120 places per search. The grid runs your searches from many points so you get the places beyond that limit. Each tile takes about as long as one normal search.",
    "mapsPlus.optCity": "City",
    "mapsPlus.optCustom": "Custom area",
    "mapsPlus.optLat": "Centre latitude",
    "mapsPlus.optLng": "Centre longitude",
    "mapsPlus.optRadius": "Radius (km)",
    "mapsPlus.optTile": "Tile size (km)",
    "mapsPlus.optZoom": "Map zoom",
    "mapsPlus.optZoomAuto": "Auto ({zoom})",
    "mapsPlus.optEstimate": "{count} tiles",
    "mapsPlus.optTooMany": "{count} tiles: the limit is {max}. Use bigger tiles or a smaller radius.",
    "mapsPlus.optEngineEmail": "The engine's own email search is set in the search form on the Leads page (Advanced).",
    "mapsPlus.save": "Save",
    "mapsPlus.saved": "Search settings saved.",
    "mapsPlus.exportTitle": "Export with filters",
    "mapsPlus.exportDesc": "Pick the leads to export. The preview shows exactly what will be exported.",
    "mapsPlus.fSearch": "Search text",
    "mapsPlus.fMinRating": "Minimum rating",
    "mapsPlus.fMinReviews": "Minimum reviews",
    "mapsPlus.fAny": "Any",
    "mapsPlus.fHasPhone": "Has phone",
    "mapsPlus.fHasWebsite": "Has website",
    "mapsPlus.fHasEmail": "Has email",
    "mapsPlus.fValidEmail": "Verified email only",
    "mapsPlus.fHasSocial": "Has social profile",
    "mapsPlus.fCategories": "Categories",
    "mapsPlus.fCategoriesAll": "All categories",
    "mapsPlus.fCategoriesCount": "{count} selected",
    "mapsPlus.fClear": "Clear filters",
    "mapsPlus.matches": "{count} leads match",
    "mapsPlus.exportCsv": "CSV",
    "mapsPlus.exportXlsx": "Excel",
    "mapsPlus.exportSheets": "Google Sheets",
    "mapsPlus.exported": "{count} leads exported.",
    "mapsPlus.exportedSheet": "{count} leads exported to Google Sheets.",
    "mapsPlus.colBusiness": "Business",
    "mapsPlus.colPhone": "Phone",
    "mapsPlus.colEmail": "Email",
    "mapsPlus.colSocial": "Profiles",
    "mapsPlus.colRating": "Rating",
    "mapsPlus.previewEmpty": "No leads match these filters.",
    "mapsPlus.previewMore": "Showing the first {shown} of {total}.",
    "mapsPlus.email.valid": "Valid",
    "mapsPlus.email.no_mx": "No mail server",
    "mapsPlus.email.invalid": "Invalid",
    "mapsPlus.email.unknown": "Not verified",
    "mapsPlus.email.unchecked": "Not checked",
    "mapsPlus.email.validTip": "The domain has a mail server (MX record).",
    "mapsPlus.email.no_mxTip": "The domain exists but has no mail server; mail will probably bounce.",
    "mapsPlus.email.invalidTip": "The address is malformed or its domain does not exist.",
    "mapsPlus.email.unknownTip": "The DNS lookup did not answer. Try enrichment again later.",
    "mapsPlus.email.uncheckedTip": "Run enrichment to check this email.",
    "mapsPlus.phoneRawTip": "As shown on Google Maps: {raw}"
  });

  window.YAJES.i18n.add("ar", {
    "mapsPlus.title": "أدوات الخرائط المتقدمة",
    "mapsPlus.subtitle": "نظّف المكررات، أثرِ بيانات العملاء، غطِّ المدينة كاملة وصدّر النتائج التي تحتاجها بالضبط.",
    "mapsPlus.open": "أدوات متقدمة",
    "mapsPlus.openTip": "المكررات والإثراء وتغطية المدينة والتصدير المفلتر",
    "mapsPlus.back": "العودة إلى العملاء المحتملين",
    "mapsPlus.refresh": "تحديث",
    "mapsPlus.loading": "جارٍ التحميل…",
    "mapsPlus.statPlaces": "العملاء المحتملون",
    "mapsPlus.statPhone": "لديهم رقم جوال",
    "mapsPlus.statEmail": "لديهم بريد",
    "mapsPlus.statValid": "بريد موثّق",
    "mapsPlus.statSocial": "لديهم حسابات تواصل",
    "mapsPlus.statDuplicates": "مكررات موجودة",
    "mapsPlus.cleanTitle": "المكررات",
    "mapsPlus.cleanDesc": "تُحفظ أرقام الجوال بالصيغة الدولية (‎+966…) ويُدمج المكان نفسه إذا ظهر مرتين في عميل واحد مع الاحتفاظ بكل التفاصيل. يحدث هذا بعد كل بحث؛ استخدم الزر لتنظيف البيانات الموجودة.",
    "mapsPlus.cleanAction": "تنظيف المكررات",
    "mapsPlus.cleaning": "جارٍ التنظيف…",
    "mapsPlus.cleanDone": "دُمج {merged} مكرر، ووُحّد {phones} رقم جوال.",
    "mapsPlus.cleanNone": "لا توجد مكررات. وُحّد {phones} رقم جوال.",
    "mapsPlus.byPhone": "ادمج أيضًا العملاء الذين يتشاركون رقم الجوال نفسه",
    "mapsPlus.byPhoneHint": "الأرقام الموحدة 9200 والمجانية 800 تتشاركها الفروع، لذلك لا تُستخدم للدمج.",
    "mapsPlus.countryHint": "تُستخدم مقدمة الدولة الافتراضية (‎+{code}) من الإعدادات للأرقام المحلية.",
    "mapsPlus.mergedToast": "{name}: دُمج {count} مكرر.",
    "mapsPlus.enrichTitle": "الإثراء",
    "mapsPlus.enrichDesc": "يزور موقع كل نشاط مرة واحدة لإيجاد حسابات Instagram وFacebook وX وLinkedIn وTikTok وSnapchat وعناوين البريد، ثم يتحقق أن نطاق كل بريد لديه خادم بريد (عبر DNS فقط، دون إرسال أي رسالة).",
    "mapsPlus.enrichAction": "أثرِ البيانات الآن",
    "mapsPlus.enrichAll": "افحص كل المواقع من جديد",
    "mapsPlus.enrichStop": "إيقاف",
    "mapsPlus.enrichRunning": "جارٍ فحص المواقع والبريد {done} من {total}…",
    "mapsPlus.enrichDone": "اكتمل الإثراء: {improved} عميل حصل على حسابات أو بريد جديد.",
    "mapsPlus.enrichStopped": "توقف الإثراء. شغّله مرة أخرى للمتابعة.",
    "mapsPlus.enrichNothing": "لا يوجد ما يحتاج إثراء: تم فحص كل المواقع.",
    "mapsPlus.enrichPerJob": "للإثراء تلقائيًا بعد كل بحث، فعّل الإثراء من إعدادات البحث بالأسفل.",
    "mapsPlus.jobsTitle": "عمليات البحث",
    "mapsPlus.jobsDesc": "فعّل تغطية المدينة كاملة أو الإثراء التلقائي لكل بحث محفوظ.",
    "mapsPlus.jobsEmpty": "لا توجد عمليات بحث بعد. أنشئ بحثًا من صفحة العملاء المحتملين.",
    "mapsPlus.jobSettings": "الإعدادات",
    "mapsPlus.jobRunning": "قيد التشغيل",
    "mapsPlus.gridOn": "المدينة كاملة",
    "mapsPlus.enrichOn": "الإثراء",
    "mapsPlus.engineEmailOn": "بحث البريد في المحرك",
    "mapsPlus.tiles": "المربعات {done} من {total}",
    "mapsPlus.tilesFailed": "{count} لم تكتمل",
    "mapsPlus.tilesReset": "ابدأ المربعات من جديد",
    "mapsPlus.tilesResetDone": "أُعيد ضبط المربعات. التشغيل القادم يغطي المنطقة كاملة من جديد.",
    "mapsPlus.lastMerged": "آخر تشغيل: دُمج {count} مكرر",
    "mapsPlus.tileLive": "مربع الخريطة {tile} من {tiles}",
    "mapsPlus.optionsTitle": "إعدادات البحث",
    "mapsPlus.optionsHint": "ينطبق على: {name}",
    "mapsPlus.optEnrich": "أثرِ البيانات بعد كل تشغيل (حسابات التواصل وفحص البريد)",
    "mapsPlus.optGrid": "غطِّ المنطقة كاملة بشبكة من مربعات الخريطة",
    "mapsPlus.optGridHint": "يعرض Google Maps نحو 120 مكانًا لكل بحث. تشغّل الشبكة عمليات البحث من نقاط كثيرة لتحصل على الأماكن التي تتجاوز هذا الحد. كل مربع يستغرق تقريبًا وقت بحث عادي واحد.",
    "mapsPlus.optCity": "المدينة",
    "mapsPlus.optCustom": "منطقة مخصصة",
    "mapsPlus.optLat": "خط عرض المركز",
    "mapsPlus.optLng": "خط طول المركز",
    "mapsPlus.optRadius": "نصف القطر (كم)",
    "mapsPlus.optTile": "حجم المربع (كم)",
    "mapsPlus.optZoom": "تكبير الخريطة",
    "mapsPlus.optZoomAuto": "تلقائي ({zoom})",
    "mapsPlus.optEstimate": "{count} مربع",
    "mapsPlus.optTooMany": "{count} مربع: الحد {max}. كبّر المربعات أو صغّر نصف القطر.",
    "mapsPlus.optEngineEmail": "بحث البريد الخاص بالمحرك يُضبط من نموذج البحث في صفحة العملاء المحتملين (خيارات متقدمة).",
    "mapsPlus.save": "حفظ",
    "mapsPlus.saved": "حُفظت إعدادات البحث.",
    "mapsPlus.exportTitle": "تصدير مع فلاتر",
    "mapsPlus.exportDesc": "اختر العملاء الذين تريد تصديرهم. المعاينة تعرض بالضبط ما سيُصدَّر.",
    "mapsPlus.fSearch": "نص البحث",
    "mapsPlus.fMinRating": "أقل تقييم",
    "mapsPlus.fMinReviews": "أقل عدد مراجعات",
    "mapsPlus.fAny": "الكل",
    "mapsPlus.fHasPhone": "لديه رقم جوال",
    "mapsPlus.fHasWebsite": "لديه موقع",
    "mapsPlus.fHasEmail": "لديه بريد",
    "mapsPlus.fValidEmail": "بريد موثّق فقط",
    "mapsPlus.fHasSocial": "لديه حساب تواصل",
    "mapsPlus.fCategories": "التصنيفات",
    "mapsPlus.fCategoriesAll": "كل التصنيفات",
    "mapsPlus.fCategoriesCount": "{count} محدد",
    "mapsPlus.fClear": "مسح الفلاتر",
    "mapsPlus.matches": "{count} عميل مطابق",
    "mapsPlus.exportCsv": "CSV",
    "mapsPlus.exportXlsx": "Excel",
    "mapsPlus.exportSheets": "Google Sheets",
    "mapsPlus.exported": "صُدّر {count} عميل.",
    "mapsPlus.exportedSheet": "صُدّر {count} عميل إلى Google Sheets.",
    "mapsPlus.colBusiness": "النشاط",
    "mapsPlus.colPhone": "الجوال",
    "mapsPlus.colEmail": "البريد",
    "mapsPlus.colSocial": "الحسابات",
    "mapsPlus.colRating": "التقييم",
    "mapsPlus.previewEmpty": "لا توجد نتائج تطابق هذه الفلاتر.",
    "mapsPlus.previewMore": "تُعرض أول {shown} من {total}.",
    "mapsPlus.email.valid": "صالح",
    "mapsPlus.email.no_mx": "لا يوجد خادم بريد",
    "mapsPlus.email.invalid": "غير صالح",
    "mapsPlus.email.unknown": "لم يتم التحقق",
    "mapsPlus.email.unchecked": "لم يُفحص",
    "mapsPlus.email.validTip": "النطاق لديه خادم بريد (سجل MX).",
    "mapsPlus.email.no_mxTip": "النطاق موجود لكن بدون خادم بريد؛ غالبًا ستُرد الرسائل.",
    "mapsPlus.email.invalidTip": "العنوان غير صحيح أو نطاقه غير موجود.",
    "mapsPlus.email.unknownTip": "لم يُجب استعلام DNS. أعد الإثراء لاحقًا.",
    "mapsPlus.email.uncheckedTip": "شغّل الإثراء لفحص هذا البريد.",
    "mapsPlus.phoneRawTip": "كما يظهر في Google Maps: {raw}"
  });

  const ROUTE = "maps-plus";
  const PREVIEW_LIMIT = 50;
  const SOCIAL_LABELS = { instagram: "Instagram", facebook: "Facebook", x: "X", linkedin: "LinkedIn", tiktok: "TikTok", snapchat: "Snapchat" };
  const EMPTY_FILTERS = { q: "", minRating: 0, minReviews: 0, hasPhone: false, hasWebsite: false, hasEmail: false, validEmail: false, hasSocial: false, categories: [] };

  const state = {
    data: null,
    loading: false,
    cleaning: false,
    enrich: { running: false, done: 0, total: 0 },
    live: {},
    categories: [],
    filters: Object.assign({}, EMPTY_FILTERS, { categories: [] }),
    preview: { total: 0, rows: [], loading: false },
    previewTimer: null,
    exporting: false
  };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value == null ? "" : String(value));
  }

  function arabic() {
    return (ui.state() || {}).language === "ar";
  }

  function ensureStyle() {
    if (document.getElementById("maps-plus-style")) return;
    const style = document.createElement("style");
    style.id = "maps-plus-style";
    style.textContent = [
      ".mp-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }",
      "@media (max-width: 1000px) { .mp-grid { grid-template-columns: 1fr; } }",
      ".mp-card-body { padding: 0 20px 18px; display: flex; flex-direction: column; gap: 10px; }",
      ".mp-actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }",
      ".mp-hint { color: var(--muted); font-size: 11.5px; margin: 0; }",
      ".mp-badge { display: inline-flex; align-items: center; gap: 5px; padding: 2px 8px; border-radius: 999px; font-size: 10.5px; font-weight: 650; white-space: nowrap; }",
      ".mp-badge .mp-dot { width: 6px; height: 6px; border-radius: 50%; background: currentColor; }",
      ".mp-badge.valid { background: var(--success-soft); color: var(--success); }",
      ".mp-badge.no_mx { background: var(--warning-soft); color: var(--warning); }",
      ".mp-badge.invalid { background: var(--danger-soft); color: var(--danger); }",
      ".mp-badge.unknown, .mp-badge.unchecked { background: var(--surface-strong); color: var(--muted); }",
      ".mp-bar { height: 8px; border-radius: 999px; background: var(--surface-strong); overflow: hidden; }",
      ".mp-bar span { display: block; height: 100%; background: linear-gradient(90deg, var(--brand), var(--whatsapp-accent)); transition: width .35s var(--ease); }",
      ".mp-job { display: flex; flex-direction: column; gap: 8px; padding: 14px 16px; }",
      ".mp-job-head { display: flex; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap; }",
      ".mp-job-tags { display: flex; gap: 6px; flex-wrap: wrap; align-items: center; }",
      ".mp-filters { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 10px 12px; align-items: end; }",
      "@media (max-width: 1100px) { .mp-filters { grid-template-columns: repeat(2, minmax(0, 1fr)); } }",
      ".mp-checks { display: flex; flex-wrap: wrap; gap: 4px 16px; }",
      ".mp-cats { max-height: 180px; overflow: auto; border: 1px solid var(--line); border-radius: 10px; padding: 4px 10px; }",
      ".mp-socials { display: flex; flex-wrap: wrap; gap: 4px; }",
      ".mp-socials button { font: inherit; font-size: 10.5px; padding: 2px 7px; border: 0; border-radius: 999px; background: var(--brand-soft); color: var(--brand-ink); cursor: pointer; }",
      ".mp-email { display: flex; flex-direction: column; gap: 3px; }",
      ".mp-email span.mono { font-size: 11.5px; }",
      ".mp-estimate { font-size: 12px; font-weight: 600; }",
      ".mp-estimate.bad { color: var(--danger); }"
    ].join("\n");
    document.head.appendChild(style);
  }

  // ----- Data ----------------------------------------------------------------------------------

  function load() {
    if (state.loading) return;
    state.loading = true;
    ui.bridge.send("maps-plus-state", {}, 120000).then((data) => {
      state.loading = false;
      state.data = data || {};
      if (state.data.enrich) state.enrich = Object.assign({}, state.enrich, state.data.enrich);
      update();
    }).catch((error) => {
      state.loading = false;
      ui.toast(error.message || t("toast.error"), "error");
    });
    ui.bridge.send("maps-plus-categories", {}).then((data) => {
      state.categories = Array.isArray(data.categories) ? data.categories : [];
      const host = document.getElementById("mp-cats");
      if (host) host.innerHTML = categoriesHtml();
    }).catch(() => { });
    loadPreview();
  }

  function filtersPayload() {
    const f = state.filters;
    return {
      q: f.q || "",
      minRating: Number(f.minRating) || 0,
      minReviews: Number(f.minReviews) || 0,
      hasPhone: !!f.hasPhone,
      hasWebsite: !!f.hasWebsite,
      hasEmail: !!f.hasEmail,
      validEmail: !!f.validEmail,
      hasSocial: !!f.hasSocial,
      categories: f.categories.slice()
    };
  }

  function loadPreview() {
    state.preview.loading = true;
    ui.bridge.send("maps-plus-preview", { filters: filtersPayload(), offset: 0, limit: PREVIEW_LIMIT }, 120000).then((data) => {
      state.preview = { total: Number(data.total) || 0, rows: Array.isArray(data.rows) ? data.rows : [], loading: false };
      const host = document.getElementById("mp-preview");
      if (host) host.innerHTML = previewHtml();
      const count = document.getElementById("mp-match-count");
      if (count) count.textContent = t("mapsPlus.matches", { count: ui.num(state.preview.total) });
      syncExportButtons();
    }).catch((error) => {
      state.preview.loading = false;
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function schedulePreview() {
    clearTimeout(state.previewTimer);
    state.previewTimer = setTimeout(loadPreview, 300);
  }

  // ----- Rendering ----------------------------------------------------------------------------

  function data() {
    return state.data || { stats: {}, jobs: [], cities: [], limits: {}, duplicates: 0, mergeByPhone: true, countryCode: "966" };
  }

  function statsHtml() {
    const d = data();
    const s = d.stats || {};
    const card = (label, value, iconName) => `<div class="stat"><div class="stat-top"><span>${esc(label)}</span><span class="stat-icon">${ui.icon(iconName)}</span></div><div class="stat-value">${esc(value)}</div></div>`;
    return `<div class="stat-grid">
      ${card(t("mapsPlus.statPlaces"), ui.num(s.places), "map")}
      ${card(t("mapsPlus.statPhone"), ui.num(s.withPhone), "contacts")}
      ${card(t("mapsPlus.statEmail"), ui.num(s.withEmail) + " · " + ui.num(s.validEmail) + " ✓", "message")}
      ${card(t("mapsPlus.statDuplicates"), ui.num(d.duplicates), "layers")}
    </div>`;
  }

  function cleanHtml() {
    const d = data();
    return `<div class="card">
      <div class="card-header"><div><h2>${esc(t("mapsPlus.cleanTitle"))}</h2><p>${esc(t("mapsPlus.cleanDesc"))}</p></div></div>
      <div class="mp-card-body">
        <label class="check-row"><input id="mp-by-phone" type="checkbox" ${d.mergeByPhone ? "checked" : ""}><span>${esc(t("mapsPlus.byPhone"))}</span></label>
        <p class="mp-hint">${esc(t("mapsPlus.byPhoneHint"))} ${esc(t("mapsPlus.countryHint", { code: d.countryCode || "966" }))}</p>
        <div class="mp-actions">
          <button class="button primary" data-action="maps-plus-clean" ${state.cleaning ? "disabled" : ""}>${ui.icon("check")}${esc(state.cleaning ? t("mapsPlus.cleaning") : t("mapsPlus.cleanAction"))}</button>
          <span class="badge proxy">${esc(t("mapsPlus.statDuplicates"))}: ${esc(ui.num(d.duplicates))}</span>
        </div>
      </div>
    </div>`;
  }

  function enrichHtml() {
    const e = state.enrich;
    const percent = e.total > 0 ? Math.round(e.done * 100 / e.total) : 0;
    const s = data().stats || {};
    return `<div class="card">
      <div class="card-header"><div><h2>${esc(t("mapsPlus.enrichTitle"))}</h2><p>${esc(t("mapsPlus.enrichDesc"))}</p></div></div>
      <div class="mp-card-body">
        <div class="mp-actions">
          ${e.running
            ? `<button class="button danger" data-action="maps-plus-enrich-stop">${ui.icon("x")}${esc(t("mapsPlus.enrichStop"))}</button>`
            : `<button class="button primary" data-action="maps-plus-enrich">${ui.icon("spark")}${esc(t("mapsPlus.enrichAction"))}</button>
               <button class="button ghost" data-action="maps-plus-enrich-all">${ui.icon("refresh")}${esc(t("mapsPlus.enrichAll"))}</button>`}
          <span class="badge proxy">${esc(t("mapsPlus.statSocial"))}: ${esc(ui.num(s.withSocial))}</span>
          <span class="badge proxy">${esc(t("mapsPlus.statValid"))}: ${esc(ui.num(s.validEmail))}</span>
        </div>
        ${e.running ? `<div><div class="mp-bar"><span style="width:${percent}%"></span></div><p class="mp-hint mt-8">${esc(t("mapsPlus.enrichRunning", { done: ui.num(e.done), total: ui.num(e.total) }))}</p></div>` : ""}
        <p class="mp-hint">${esc(t("mapsPlus.enrichPerJob"))}</p>
      </div>
    </div>`;
  }

  function jobHtml(job) {
    const tiles = job.tiles || { total: 0, done: 0, failed: 0 };
    const live = state.live[job.id];
    const percent = tiles.total > 0 ? Math.round(tiles.done * 100 / tiles.total) : 0;
    return `<div class="card mp-job">
      <div class="mp-job-head">
        <div class="mp-job-tags">
          <strong>${esc(job.name)}</strong>
          ${job.running ? `<span class="badge default">${esc(t("mapsPlus.jobRunning"))}</span>` : ""}
          ${job.grid ? `<span class="badge default">${ui.icon("map")}${esc(t("mapsPlus.gridOn"))}</span>` : ""}
          ${job.enrich ? `<span class="badge default">${ui.icon("spark")}${esc(t("mapsPlus.enrichOn"))}</span>` : ""}
          ${job.engineEmail ? `<span class="badge proxy">${esc(t("mapsPlus.engineEmailOn"))}</span>` : ""}
        </div>
        <div class="mp-actions">
          ${job.grid && !job.running && (tiles.done > 0 || tiles.failed > 0) ? `<button class="button ghost small" data-action="maps-plus-tiles-reset" data-job="${esc(job.id)}">${ui.icon("refresh")}${esc(t("mapsPlus.tilesReset"))}</button>` : ""}
          <button class="button secondary small" data-action="maps-plus-job" data-job="${esc(job.id)}" ${job.running ? "disabled" : ""}>${ui.icon("settings")}${esc(t("mapsPlus.jobSettings"))}</button>
        </div>
      </div>
      ${job.grid ? `<div>
        <div class="mp-bar"><span style="width:${percent}%"></span></div>
        <p class="mp-hint mt-8">${esc(t("mapsPlus.tiles", { done: ui.num(tiles.done), total: ui.num(tiles.total) }))}${tiles.failed ? " · " + esc(t("mapsPlus.tilesFailed", { count: ui.num(tiles.failed) })) : ""}${live && live.tile ? " · " + esc(t("mapsPlus.tileLive", { tile: ui.num(live.tile), tiles: ui.num(live.tiles) })) : ""}</p>
      </div>` : ""}
      ${job.lastMerged ? `<p class="mp-hint">${esc(t("mapsPlus.lastMerged", { count: ui.num(job.lastMerged) }))}</p>` : ""}
    </div>`;
  }

  function jobsHtml() {
    const jobs = data().jobs || [];
    if (!jobs.length) return `<div class="card pad"><div class="empty-inline">${esc(t("mapsPlus.jobsEmpty"))}</div></div>`;
    return jobs.map(jobHtml).join("");
  }

  function categoriesHtml() {
    if (!state.categories.length) return `<span class="mp-hint">${esc(t("mapsPlus.fCategoriesAll"))}</span>`;
    return state.categories.map((item) => {
      const checked = state.filters.categories.indexOf(item.name) >= 0;
      return `<label class="check-row"><input type="checkbox" data-mp-cat="${esc(item.name)}" ${checked ? "checked" : ""}><span>${esc(item.name)} <span class="subtle">(${esc(ui.num(item.count))})</span></span></label>`;
    }).join("");
  }

  function filtersHtml() {
    const f = state.filters;
    const ratingOptions = [0, 3, 3.5, 4, 4.5].map((value) => `<option value="${value}" ${Number(f.minRating) === value ? "selected" : ""}>${value ? esc(String(value)) + "+" : esc(t("mapsPlus.fAny"))}</option>`).join("");
    const check = (id, key, label) => `<label class="check-row"><input type="checkbox" data-mp-filter="${key}" id="${id}" ${f[key] ? "checked" : ""}><span>${esc(t(label))}</span></label>`;
    return `<div class="mp-filters">
        <label class="field"><span>${esc(t("mapsPlus.fSearch"))}</span><input id="mp-f-q" type="search" value="${esc(f.q)}" autocomplete="off"></label>
        <label class="field"><span>${esc(t("mapsPlus.fMinRating"))}</span><select id="mp-f-rating">${ratingOptions}</select></label>
        <label class="field"><span>${esc(t("mapsPlus.fMinReviews"))}</span><input id="mp-f-reviews" type="number" min="0" step="1" value="${Number(f.minReviews) || 0}"></label>
        <div class="field"><button class="button ghost small" data-action="maps-plus-filters-clear">${ui.icon("x")}${esc(t("mapsPlus.fClear"))}</button></div>
      </div>
      <div class="mp-checks mt-8">
        ${check("mp-f-phone", "hasPhone", "mapsPlus.fHasPhone")}
        ${check("mp-f-website", "hasWebsite", "mapsPlus.fHasWebsite")}
        ${check("mp-f-email", "hasEmail", "mapsPlus.fHasEmail")}
        ${check("mp-f-valid", "validEmail", "mapsPlus.fValidEmail")}
        ${check("mp-f-social", "hasSocial", "mapsPlus.fHasSocial")}
      </div>
      <details class="advanced-box mt-8">
        <summary>${esc(t("mapsPlus.fCategories"))} <span class="subtle" id="mp-cat-count">${esc(f.categories.length ? t("mapsPlus.fCategoriesCount", { count: ui.num(f.categories.length) }) : t("mapsPlus.fCategoriesAll"))}</span></summary>
        <div class="mp-cats" id="mp-cats">${categoriesHtml()}</div>
      </details>`;
  }

  function emailBadge(status) {
    const key = status || "unchecked";
    return `<span class="mp-badge ${esc(key)}" title="${esc(t("mapsPlus.email." + key + "Tip"))}"><span class="mp-dot"></span>${esc(t("mapsPlus.email." + key))}</span>`;
  }

  function previewHtml() {
    const p = state.preview;
    if (p.loading && !p.rows.length) return `<div class="empty-inline">${esc(t("mapsPlus.loading"))}</div>`;
    if (!p.rows.length) return `<div class="empty-inline">${esc(t("mapsPlus.previewEmpty"))}</div>`;
    const rows = p.rows.map((row) => {
      const checks = row.emailChecks || {};
      const emails = String(row.emails || "").split(",").map((item) => item.trim()).filter(Boolean);
      const emailCell = emails.length
        ? `<div class="mp-email">${emails.slice(0, 3).map((email) => `<span><span class="mono" dir="ltr">${esc(email)}</span> ${emailBadge(checks[email] || checks[email.toLowerCase()] || "")}</span>`).join("")}</div>`
        : "—";
      const socials = row.socials || {};
      const socialCell = Object.keys(SOCIAL_LABELS).filter((key) => socials[key]).map((key) => `<button type="button" data-action="maps-plus-open-link" data-url="${esc(socials[key])}" title="${esc(socials[key])}">${esc(SOCIAL_LABELS[key])}</button>`).join("");
      return `<tr>
        <td><div class="cell-name">${esc(row.title)}</div><div class="subtle">${esc(row.category || "")}</div></td>
        <td><span class="mono num" dir="ltr" title="${row.phoneRaw ? esc(t("mapsPlus.phoneRawTip", { raw: row.phoneRaw })) : ""}">${esc(row.phone || "—")}</span></td>
        <td>${emailCell}</td>
        <td>${socialCell ? `<div class="mp-socials">${socialCell}</div>` : "—"}</td>
        <td>${row.rating ? `<span class="badge default">${ui.icon("star")}${esc(row.rating)}</span> <span class="subtle">(${esc(ui.num(row.reviews))})</span>` : "—"}</td>
      </tr>`;
    }).join("");
    return `<table>
      <colgroup><col style="width:26%"><col style="width:16%"><col style="width:28%"><col style="width:18%"><col style="width:12%"></colgroup>
      <thead><tr><th>${esc(t("mapsPlus.colBusiness"))}</th><th>${esc(t("mapsPlus.colPhone"))}</th><th>${esc(t("mapsPlus.colEmail"))}</th><th>${esc(t("mapsPlus.colSocial"))}</th><th>${esc(t("mapsPlus.colRating"))}</th></tr></thead>
      <tbody>${rows}</tbody>
    </table>
    ${p.total > p.rows.length ? `<div class="table-footer"><span>${esc(t("mapsPlus.previewMore", { shown: ui.num(p.rows.length), total: ui.num(p.total) }))}</span></div>` : ""}`;
  }

  function exportHtml() {
    return `<div class="card">
      <div class="card-header"><div><h2>${esc(t("mapsPlus.exportTitle"))}</h2><p>${esc(t("mapsPlus.exportDesc"))}</p></div></div>
      <div class="mp-card-body">
        ${filtersHtml()}
        <div class="mp-actions">
          <strong id="mp-match-count">${esc(t("mapsPlus.matches", { count: ui.num(state.preview.total) }))}</strong>
          <span style="flex:1"></span>
          <button class="button secondary small" data-action="maps-plus-export" data-format="csv">${ui.icon("download")}${esc(t("mapsPlus.exportCsv"))}</button>
          <button class="button secondary small" data-action="maps-plus-export" data-format="xlsx">${ui.icon("download")}${esc(t("mapsPlus.exportXlsx"))}</button>
          <button class="button secondary small" data-action="maps-plus-export" data-format="sheets">${ui.icon("layers")}${esc(t("mapsPlus.exportSheets"))}</button>
        </div>
        <div class="table-wrap" id="mp-preview">${previewHtml()}</div>
      </div>
    </div>`;
  }

  function renderPage() {
    ensureStyle();
    if (!state.data && !state.loading) setTimeout(load, 0);
    return `<div class="page" id="mp-root">
      ${ui.header("mapsPlus.title", "mapsPlus.subtitle", `
        <button class="button ghost" data-route="leads">${ui.icon("arrow")}${esc(t("mapsPlus.back"))}</button>
        <button class="button secondary" data-action="maps-plus-refresh">${ui.icon("refresh")}${esc(t("mapsPlus.refresh"))}</button>`)}
      <div id="mp-stats">${statsHtml()}</div>
      <div class="mp-grid mt-12">
        <div id="mp-clean">${cleanHtml()}</div>
        <div id="mp-enrich">${enrichHtml()}</div>
      </div>
      <div class="section-head"><div><h2>${esc(t("mapsPlus.jobsTitle"))}</h2><p>${esc(t("mapsPlus.jobsDesc"))}</p></div></div>
      <div class="job-grid" id="mp-jobs">${jobsHtml()}</div>
      <div class="mt-16" id="mp-export">${exportHtml()}</div>
    </div>`;
  }

  function update() {
    if (!document.getElementById("mp-root")) return;
    const set = (id, html) => { const el = document.getElementById(id); if (el) el.innerHTML = html; };
    set("mp-stats", statsHtml());
    set("mp-clean", cleanHtml());
    set("mp-enrich", enrichHtml());
    set("mp-jobs", jobsHtml());
    bindClean();
  }

  function syncExportButtons() {
    document.querySelectorAll("[data-action='maps-plus-export']").forEach((button) => {
      button.disabled = state.exporting || state.preview.total === 0;
    });
  }

  // ----- Binding ------------------------------------------------------------------------------

  function bindClean() {
    const byPhone = document.getElementById("mp-by-phone");
    if (byPhone && !byPhone.dataset.bound) {
      byPhone.dataset.bound = "1";
      byPhone.addEventListener("change", () => {
        ui.bridge.send("maps-plus-settings-save", { mergeByPhone: byPhone.checked }, 120000).then((result) => {
          if (result.state) state.data = result.state;
          update();
        }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
      });
    }
  }

  function bind() {
    bindClean();
    const q = document.getElementById("mp-f-q");
    if (q) q.addEventListener("input", () => { state.filters.q = q.value; schedulePreview(); });
    const rating = document.getElementById("mp-f-rating");
    if (rating) rating.addEventListener("change", () => { state.filters.minRating = Number(rating.value) || 0; schedulePreview(); });
    const reviews = document.getElementById("mp-f-reviews");
    if (reviews) reviews.addEventListener("input", () => { state.filters.minReviews = Math.max(0, Math.floor(Number(reviews.value) || 0)); schedulePreview(); });
    document.querySelectorAll("[data-mp-filter]").forEach((input) => input.addEventListener("change", () => {
      state.filters[input.getAttribute("data-mp-filter")] = input.checked;
      schedulePreview();
    }));
    const cats = document.getElementById("mp-cats");
    if (cats) cats.addEventListener("change", (event) => {
      const input = event.target;
      if (!input || !input.hasAttribute("data-mp-cat")) return;
      const name = input.getAttribute("data-mp-cat");
      const list = state.filters.categories.filter((item) => item !== name);
      if (input.checked) list.push(name);
      state.filters.categories = list;
      const count = document.getElementById("mp-cat-count");
      if (count) count.textContent = list.length ? t("mapsPlus.fCategoriesCount", { count: ui.num(list.length) }) : t("mapsPlus.fCategoriesAll");
      schedulePreview();
    });
    syncExportButtons();
  }

  // ----- Actions ------------------------------------------------------------------------------

  function clean() {
    if (state.cleaning) return;
    state.cleaning = true;
    update();
    ui.bridge.send("maps-plus-clean", {}, 900000).then((result) => {
      state.cleaning = false;
      if (result.state) state.data = result.state;
      update();
      loadPreview();
      ui.toast(Number(result.merged) > 0
        ? t("mapsPlus.cleanDone", { merged: ui.num(result.merged), phones: ui.num(result.phones) })
        : t("mapsPlus.cleanNone", { phones: ui.num(result.phones) }), "success");
    }).catch((error) => {
      state.cleaning = false;
      update();
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  function startEnrich(onlyMissing) {
    ui.bridge.send("maps-plus-enrich", { onlyMissing: onlyMissing }).then(() => {
      state.enrich = { running: true, done: 0, total: 0 };
      update();
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function findJob(id) {
    return (data().jobs || []).find((job) => job.id === id);
  }

  function cityName(city) {
    return arabic() ? city.ar : city.en;
  }

  function openJobOptions(job) {
    const d = data();
    const cities = d.cities || [];
    const limits = d.limits || { maxTiles: 600 };
    const current = cities.find((city) => city.id === job.city);
    const preset = current || (job.city === "custom" ? null : cities.find((city) => city.id === "riyadh"));
    const lat = job.latitude || (preset ? preset.lat : 0);
    const lng = job.longitude || (preset ? preset.lng : 0);
    const radius = job.grid || job.latitude ? job.radiusKm : (preset ? preset.radiusKm : 10);
    const tile = job.grid || job.latitude ? job.tileKm : (preset ? preset.tileKm : 3);
    const body = ui.showModal(t("mapsPlus.optionsTitle"), t("mapsPlus.optionsHint", { name: job.name }), [
      { label: t("modal.cancel") },
      { label: t("mapsPlus.save"), kind: "primary", onClick: (element) => saveJobOptions(element, job) }
    ]);
    const zoomOptions = [0, 11, 12, 13, 14, 15, 16, 17].map((value) => `<option value="${value}" ${Number(job.zoom) === value ? "selected" : ""}>${value ? value : ""}</option>`).join("");
    body.innerHTML = `<label class="check-row"><input id="mp-o-enrich" type="checkbox" ${job.enrich ? "checked" : ""}><span>${esc(t("mapsPlus.optEnrich"))}</span></label>
      <p class="mp-hint">${esc(t("mapsPlus.optEngineEmail"))}</p>
      <label class="check-row mt-8"><input id="mp-o-grid" type="checkbox" ${job.grid ? "checked" : ""}><span>${esc(t("mapsPlus.optGrid"))}</span></label>
      <p class="mp-hint">${esc(t("mapsPlus.optGridHint"))}</p>
      <div id="mp-o-gridbox" class="mt-8" ${job.grid ? "" : "hidden"}>
        <label class="field"><span>${esc(t("mapsPlus.optCity"))}</span><select id="mp-o-city">
          ${cities.map((city) => `<option value="${esc(city.id)}" ${preset && preset.id === city.id ? "selected" : ""}>${esc(cityName(city))}</option>`).join("")}
          <option value="custom" ${!preset ? "selected" : ""}>${esc(t("mapsPlus.optCustom"))}</option>
        </select></label>
        <div class="field-grid mt-8">
          <label class="field"><span>${esc(t("mapsPlus.optLat"))}</span><input id="mp-o-lat" type="number" step="0.0001" min="-85" max="85" value="${esc(lat)}" dir="ltr"></label>
          <label class="field"><span>${esc(t("mapsPlus.optLng"))}</span><input id="mp-o-lng" type="number" step="0.0001" min="-180" max="180" value="${esc(lng)}" dir="ltr"></label>
        </div>
        <div class="field-grid mt-8">
          <label class="field"><span>${esc(t("mapsPlus.optRadius"))}</span><input id="mp-o-radius" type="number" step="0.5" min="${esc(limits.minRadiusKm || 0.5)}" max="${esc(limits.maxRadiusKm || 60)}" value="${esc(radius)}"></label>
          <label class="field"><span>${esc(t("mapsPlus.optTile"))}</span><input id="mp-o-tile" type="number" step="0.5" min="${esc(limits.minTileKm || 0.5)}" max="${esc(limits.maxTileKm || 10)}" value="${esc(tile)}"></label>
        </div>
        <div class="field-grid mt-8">
          <label class="field"><span>${esc(t("mapsPlus.optZoom"))}</span><select id="mp-o-zoom">${zoomOptions}</select></label>
          <div class="field"><span>&nbsp;</span><span class="mp-estimate" id="mp-o-estimate"></span></div>
        </div>
      </div>`;
    const el = (id) => body.querySelector("#" + id);
    const autoZoom = (km) => km <= 1 ? 16 : km <= 2 ? 15 : km <= 4 ? 14 : km <= 8 ? 13 : 12;
    let estimateTimer = null;
    const refresh = () => {
      const zoom = el("mp-o-zoom");
      if (zoom && zoom.options[0]) zoom.options[0].textContent = t("mapsPlus.optZoomAuto", { zoom: autoZoom(Number(el("mp-o-tile").value) || 3) });
      clearTimeout(estimateTimer);
      estimateTimer = setTimeout(() => {
        ui.bridge.send("maps-plus-grid-estimate", {
          latitude: Number(el("mp-o-lat").value) || 0,
          longitude: Number(el("mp-o-lng").value) || 0,
          radiusKm: Number(el("mp-o-radius").value) || 0,
          tileKm: Number(el("mp-o-tile").value) || 0
        }).then((result) => {
          const target = el("mp-o-estimate");
          if (!target) return;
          const count = Number(result.tiles) || 0;
          const max = Number(limits.maxTiles) || 600;
          target.className = "mp-estimate" + (count > max ? " bad" : "");
          target.textContent = count > max ? t("mapsPlus.optTooMany", { count: ui.num(count), max: ui.num(max) }) : t("mapsPlus.optEstimate", { count: ui.num(count) });
        }).catch(() => { });
      }, 200);
    };
    el("mp-o-grid").addEventListener("change", () => { el("mp-o-gridbox").hidden = !el("mp-o-grid").checked; refresh(); });
    el("mp-o-city").addEventListener("change", () => {
      const city = cities.find((item) => item.id === el("mp-o-city").value);
      if (city) {
        el("mp-o-lat").value = city.lat;
        el("mp-o-lng").value = city.lng;
        el("mp-o-radius").value = city.radiusKm;
        el("mp-o-tile").value = city.tileKm;
      }
      refresh();
    });
    ["mp-o-lat", "mp-o-lng", "mp-o-radius", "mp-o-tile"].forEach((id) => el(id).addEventListener("input", () => {
      if (id === "mp-o-lat" || id === "mp-o-lng") el("mp-o-city").value = "custom";
      refresh();
    }));
    refresh();
  }

  function saveJobOptions(element, job) {
    const value = (id) => { const input = element.querySelector("#" + id); return input ? input.value : ""; };
    const checked = (id) => { const input = element.querySelector("#" + id); return !!(input && input.checked); };
    const payload = {
      jobId: job.id,
      enrich: checked("mp-o-enrich"),
      grid: checked("mp-o-grid"),
      city: value("mp-o-city"),
      latitude: Number(value("mp-o-lat")) || 0,
      longitude: Number(value("mp-o-lng")) || 0,
      radiusKm: Number(value("mp-o-radius")) || 0,
      tileKm: Number(value("mp-o-tile")) || 0,
      zoom: Number(value("mp-o-zoom")) || 0
    };
    if (!payload.grid) {
      // Keep the area the user typed so turning the grid back on restores it.
      payload.radiusKm = payload.radiusKm || job.radiusKm || 10;
      payload.tileKm = payload.tileKm || job.tileKm || 3;
    }
    ui.bridge.send("maps-plus-job-options-save", payload, 120000).then((result) => {
      ui.closeModal();
      if (result.state) state.data = result.state;
      update();
      ui.toast(t("mapsPlus.saved"), "success");
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
    return false;
  }

  function resetTiles(jobId) {
    ui.bridge.send("maps-plus-tiles-reset", { jobId: jobId }, 120000).then((result) => {
      if (result.state) state.data = result.state;
      update();
      ui.toast(t("mapsPlus.tilesResetDone"), "success");
    }).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
  }

  function exportLeads(format) {
    if (state.exporting) return;
    if (format === "sheets") {
      const g = typeof ui.google === "function" ? ui.google() : null;
      if (!g || !g.connected) {
        if (typeof ui.openIntegrations === "function") ui.openIntegrations();
        return;
      }
    }
    state.exporting = true;
    syncExportButtons();
    ui.bridge.send("maps-plus-export", { format: format, filters: filtersPayload() }, 900000).then((result) => {
      state.exporting = false;
      syncExportButtons();
      if (!result || result.cancelled) return;
      ui.toast(format === "sheets" ? t("mapsPlus.exportedSheet", { count: ui.num(result.count || 0) }) : t("mapsPlus.exported", { count: ui.num(result.count || 0) }), "success");
      if (format === "sheets") ui.logActivity("googleSheetExported");
    }).catch((error) => {
      state.exporting = false;
      syncExportButtons();
      ui.toast(error.message || t("toast.error"), "error");
    });
  }

  // ----- Live events (runs and enrichment) -----------------------------------------------------

  function onMessage(message) {
    if (!message || typeof message !== "object") return;
    if (message.type === "maps") {
      if (message.kind === "progress" && message.jobId) {
        state.live[message.jobId] = { tile: Number(message.tile) || 0, tiles: Number(message.tiles) || 0 };
        if (message.tile && document.getElementById("mp-root")) {
          const job = findJob(message.jobId);
          if (job) {
            job.running = true;
            if (job.tiles) job.tiles.done = Math.max(job.tiles.done, (Number(message.tile) || 1) - 1);
            const host = document.getElementById("mp-jobs");
            if (host) host.innerHTML = jobsHtml();
          }
        }
      }
      if (message.kind === "finished") {
        delete state.live[message.jobId];
        if (Number(message.merged) > 0) {
          const job = findJob(message.jobId);
          ui.toast(t("mapsPlus.mergedToast", { name: job ? job.name : t("mapsPlus.title"), count: ui.num(message.merged) }), "info");
        }
        if (document.getElementById("mp-root")) load();
        else state.data = null;
      }
      return;
    }
    if (message.type !== "maps-plus") return;
    if (message.kind === "enrich") {
      state.enrich = { running: true, done: Number(message.done) || 0, total: Number(message.total) || 0 };
      const host = document.getElementById("mp-enrich");
      if (host) host.innerHTML = enrichHtml();
    } else if (message.kind === "enrich-finished") {
      state.enrich = { running: false, done: Number(message.done) || 0, total: Number(message.total) || 0 };
      if (message.error) ui.toast(message.error, "error");
      else if (message.stopped) ui.toast(t("mapsPlus.enrichStopped"), "info");
      else if (!Number(message.total)) ui.toast(t("mapsPlus.enrichNothing"), "info");
      else ui.toast(t("mapsPlus.enrichDone", { improved: ui.num(message.improved || 0) }), "success");
      if (document.getElementById("mp-root")) load();
    }
  }

  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener("message", (event) => onMessage(event.data));
  }

  window.YAJES.registerToolPage(ROUTE, {
    titleKey: "mapsPlus.title",
    render: renderPage,
    bind: bind,
    actions: {
      "maps-plus-open": function () { ui.navigate(ROUTE); },
      "maps-plus-refresh": function () { load(); },
      "maps-plus-clean": clean,
      "maps-plus-enrich": function () { startEnrich(true); },
      "maps-plus-enrich-all": function () { startEnrich(false); },
      "maps-plus-enrich-stop": function () {
        ui.bridge.send("maps-plus-enrich-stop", {}).catch((error) => ui.toast(error.message || t("toast.error"), "error"));
      },
      "maps-plus-job": function (element) {
        const job = findJob(element.getAttribute("data-job") || "");
        if (job) openJobOptions(job);
      },
      "maps-plus-tiles-reset": function (element) { resetTiles(element.getAttribute("data-job") || ""); },
      "maps-plus-export": function (element) { exportLeads(element.getAttribute("data-format") || "csv"); },
      "maps-plus-filters-clear": function () {
        state.filters = Object.assign({}, EMPTY_FILTERS, { categories: [] });
        const host = document.getElementById("mp-export");
        if (host) host.innerHTML = exportHtml();
        bind();
        loadPreview();
      },
      "maps-plus-open-link": function (element) {
        const url = element.getAttribute("data-url") || "";
        if (/^https:\/\//i.test(url)) ui.bridge.send("maps-plus-open-link", { url: url }).catch(() => { });
      }
    }
  });
})();
