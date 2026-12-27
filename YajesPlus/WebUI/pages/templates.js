(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "templates.title": "Message templates",
    "templates.subtitle": "Ready-made messages for offers, orders and reminders. Open any template in the composer.",
    "templates.new": "New template",
    "templates.import": "Import",
    "templates.export": "Export CSV",
    "templates.search": "Search templates",
    "templates.allCategories": "All",
    "templates.allLanguages": "All languages",
    "templates.category.greetings": "Greetings",
    "templates.category.offers": "Offers",
    "templates.category.orders": "Orders",
    "templates.category.support": "Support",
    "templates.category.reminders": "Reminders",
    "templates.category.seasonal": "Seasonal",
    "templates.lang.en": "English",
    "templates.lang.ar": "Arabic",
    "templates.builtin": "Built-in",
    "templates.custom": "Custom",
    "templates.count": "{count} templates",
    "templates.loading": "Loading templates…",
    "templates.loadFailed": "The templates could not be loaded.",
    "templates.empty": "No templates yet",
    "templates.emptyBody": "Create your first template or import a CSV file to get started.",
    "templates.noMatch": "No matching templates",
    "templates.noMatchBody": "Try another search, category or language.",
    "templates.copy": "Copy text",
    "templates.copied": "Template copied.",
    "templates.copyFailed": "The text could not be copied.",
    "templates.use": "Use",
    "templates.useTitle": "Use in composer",
    "templates.useBody": "Choose where this message goes, then open it in the composer.",
    "templates.previewLabel": "Preview",
    "templates.usePreviewNote": "Variables such as [NAME] are replaced for each recipient when the campaign is sent.",
    "templates.audience": "Audience",
    "templates.audienceContacts": "Contacts",
    "templates.audienceGroups": "Groups",
    "templates.slot": "Message slot",
    "templates.useAction": "Use in composer",
    "templates.used": "Template added to the composer.",
    "templates.edit": "Edit",
    "templates.editTitle": "Edit template",
    "templates.copyTitle": "Duplicate and edit",
    "templates.newTitle": "New template",
    "templates.builtinReadonly": "Built-in templates are read-only. Saving creates your own copy.",
    "templates.name": "Template name",
    "templates.namePlaceholder": "For example: Weekend offer",
    "templates.category": "Category",
    "templates.language": "Language",
    "templates.text": "Message text",
    "templates.textPlaceholder": "Hello [NAME], ...",
    "templates.variablesLabel": "Variables",
    "templates.variablesHint": "Variables: [NAME] [FIRST_NAME] [PHONE] [DATE] [TIME] [DAY] [RANDOM], and choices such as {good|great}.",
    "templates.nameRequired": "Enter a template name.",
    "templates.textRequired": "Write the template message.",
    "templates.saved": "Template saved.",
    "templates.deleted": "Template deleted.",
    "templates.duplicated": "Template duplicated.",
    "templates.delete": "Delete",
    "templates.deleteTitle": "Delete template?",
    "templates.deleteBody": "Delete \"{name}\"? This cannot be undone.",
    "templates.duplicate": "Duplicate",
    "templates.importTitle": "Import templates",
    "templates.importBody": "Paste CSV rows or plain text. Imported templates are added as custom templates.",
    "templates.importLabel": "CSV or text",
    "templates.importHint": "CSV or tab-separated columns: name, category, language, text. The header row is optional. In text mode, separate templates with a blank line and put the name on the first line.",
    "templates.importFormat": "Format",
    "templates.importCsv": "CSV",
    "templates.importText": "Plain text",
    "templates.importPlaceholder": "name,category,lang,text\nWeekend offer,offers,en,\"Hi [NAME], enjoy 20% off this weekend.\"",
    "templates.importAction": "Import templates",
    "templates.importEmpty": "Paste at least one template to import.",
    "templates.imported": "{added} templates imported.",
    "templates.importSkipped": "{count} rows were skipped.",
    "templates.importNone": "No templates were added. Check the format and try again.",
    "templates.exported": "Exported {count} templates.",
    "templates.note": "Built-in templates come in English and Arabic. Your language is shown first.",
    "templates.copySuffix": "Copy"
  });

  YAJES.i18n.add("ar", {
    "templates.title": "قوالب الرسائل",
    "templates.subtitle": "رسائل جاهزة للعروض والطلبات والتذكيرات. افتح أي قالب في محرر الرسائل.",
    "templates.new": "قالب جديد",
    "templates.import": "استيراد",
    "templates.export": "تصدير CSV",
    "templates.search": "بحث في القوالب",
    "templates.allCategories": "الكل",
    "templates.allLanguages": "كل اللغات",
    "templates.category.greetings": "ترحيب",
    "templates.category.offers": "عروض",
    "templates.category.orders": "طلبات",
    "templates.category.support": "دعم",
    "templates.category.reminders": "تذكير",
    "templates.category.seasonal": "مواسم",
    "templates.lang.en": "الإنجليزية",
    "templates.lang.ar": "العربية",
    "templates.builtin": "مدمج",
    "templates.custom": "مخصص",
    "templates.count": "{count} قالبًا",
    "templates.loading": "جارٍ تحميل القوالب…",
    "templates.loadFailed": "تعذر تحميل القوالب.",
    "templates.empty": "لا توجد قوالب بعد",
    "templates.emptyBody": "أنشئ قالبك الأول أو استورد ملف CSV للبدء.",
    "templates.noMatch": "لا توجد قوالب مطابقة",
    "templates.noMatchBody": "جرّب بحثًا أو تصنيفًا أو لغة أخرى.",
    "templates.copy": "نسخ النص",
    "templates.copied": "تم نسخ القالب.",
    "templates.copyFailed": "تعذر نسخ النص.",
    "templates.use": "استخدام",
    "templates.useTitle": "استخدام في الإنشاء",
    "templates.useBody": "اختر وجهة الرسالة ثم افتحها في شاشة الإنشاء.",
    "templates.previewLabel": "معاينة",
    "templates.usePreviewNote": "يتم استبدال المتغيرات مثل [NAME] لكل مستلم عند إرسال الحملة.",
    "templates.audience": "الجمهور",
    "templates.audienceContacts": "جهات الاتصال",
    "templates.audienceGroups": "المجموعات",
    "templates.slot": "خانة الرسالة",
    "templates.useAction": "استخدام في الإنشاء",
    "templates.used": "تمت إضافة القالب إلى شاشة الإنشاء.",
    "templates.edit": "تعديل",
    "templates.editTitle": "تعديل القالب",
    "templates.copyTitle": "نسخ وتعديل",
    "templates.newTitle": "قالب جديد",
    "templates.builtinReadonly": "القوالب المدمجة للقراءة فقط. الحفظ ينشئ نسخة خاصة بك.",
    "templates.name": "اسم القالب",
    "templates.namePlaceholder": "مثال: عرض الويكند",
    "templates.category": "التصنيف",
    "templates.language": "اللغة",
    "templates.text": "نص الرسالة",
    "templates.textPlaceholder": "مرحبًا [NAME]، ...",
    "templates.variablesLabel": "المتغيرات",
    "templates.variablesHint": "المتغيرات: [NAME] [الاسم الأول] [PHONE] [DATE] [TIME] [DAY] [RANDOM]، وخيارات مثل {جيد|ممتاز}.",
    "templates.nameRequired": "أدخل اسم القالب.",
    "templates.textRequired": "اكتب نص القالب.",
    "templates.saved": "تم حفظ القالب.",
    "templates.deleted": "تم حذف القالب.",
    "templates.duplicated": "تم نسخ القالب.",
    "templates.delete": "حذف",
    "templates.deleteTitle": "حذف القالب؟",
    "templates.deleteBody": "هل تريد حذف \"{name}\"؟ لا يمكن التراجع عن ذلك.",
    "templates.duplicate": "نسخ",
    "templates.importTitle": "استيراد القوالب",
    "templates.importBody": "الصق صفوف CSV أو نصًا عاديًا. تُضاف القوالب المستوردة كقوالب مخصصة.",
    "templates.importLabel": "CSV أو نص",
    "templates.importHint": "ملف CSV أو أعمدة مفصولة بعلامة جدولة: الاسم، الفئة، اللغة، النص. صف العناوين اختياري. في وضع النص، افصل القوالب بسطر فارغ واكتب الاسم في السطر الأول.",
    "templates.importFormat": "الصيغة",
    "templates.importCsv": "CSV",
    "templates.importText": "نص عادي",
    "templates.importPlaceholder": "name,category,lang,text\nعرض الويكند,offers,ar,\"مرحبًا [NAME]، استفد من خصم 20% هذا الويكند.\"",
    "templates.importAction": "استيراد القوالب",
    "templates.importEmpty": "الصق قالبًا واحدًا على الأقل للاستيراد.",
    "templates.imported": "تم استيراد {added} قالبًا.",
    "templates.importSkipped": "تم تجاهل {count} صفًا.",
    "templates.importNone": "لم تتم إضافة أي قالب. تحقق من الصيغة وحاول مجددًا.",
    "templates.exported": "تم تصدير {count} قالبًا.",
    "templates.note": "القوالب الجاهزة متوفرة بالعربية والإنجليزية، وتظهر لغتك أولًا.",
    "templates.copySuffix": "نسخة"
  });

  var STYLE_ID = "templates-page-style";
  var CATEGORIES = ["greetings", "offers", "orders", "support", "reminders", "seasonal"];
  var LANGS = ["en", "ar"];
  var state = {
    loaded: false,
    loading: false,
    builtins: [],
    customs: [],
    path: "",
    sampleName: "",
    sampleNumber: "",
    error: "",
    query: "",
    category: "all",
    lang: "all",
    langChosen: false,
    audience: "contacts",
    variant: 0
  };

  function t(key, vars) {
    return ui.t(key, vars);
  }

  function esc(value) {
    return ui.esc(value);
  }

  function icon(name) {
    return ui.icon(name);
  }

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function isRtl() {
    return document.documentElement.dir === "rtl";
  }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".tpl-page .tpl-toolbar{margin-bottom:10px}",
      ".tpl-page .tpl-toolbar .search-field input{width:260px}",
      ".tpl-page .tpl-chips{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:12px}",
      ".tpl-page .tpl-chip{height:29px;display:inline-flex;align-items:center;gap:7px;padding:0 11px;border:1px solid var(--line);border-radius:999px;background:var(--surface);color:var(--muted);font-size:11.5px;font-weight:600}",
      ".tpl-page .tpl-chip:hover{border-color:var(--line-strong);color:var(--ink)}",
      ".tpl-page .tpl-chip.active{background:var(--brand-soft);border-color:var(--brand-line-soft);color:var(--brand-ink)}",
      ".tpl-page .tpl-chip .tpl-chip-count{min-width:18px;height:18px;padding:0 5px;display:inline-grid;place-items:center;border-radius:999px;background:var(--surface-strong);color:var(--muted);font-size:10px}",
      ".tpl-page .tpl-chip.active .tpl-chip-count{background:#fff;color:var(--brand-ink)}",
      ".tpl-page .tpl-vars{display:flex;align-items:flex-start;gap:7px;margin:0 0 14px;color:var(--muted);font-size:11px}",
      ".tpl-page .tpl-vars .icon{width:14px;height:14px;flex:none;margin-top:1px}",
      ".tpl-page .tpl-grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(275px,1fr));gap:12px}",
      ".tpl-page .tpl-card{display:flex;flex-direction:column;gap:9px;padding:14px 15px;min-height:215px}",
      ".tpl-page .tpl-card-top{display:flex;align-items:flex-start;justify-content:space-between;gap:8px}",
      ".tpl-page .tpl-badges{display:flex;align-items:center;gap:5px;flex-wrap:wrap}",
      ".tpl-page .tpl-actions{display:flex;align-items:center;gap:2px;flex:none}",
      ".tpl-page .tpl-actions .button.icon-only{width:28px;min-height:28px}",
      ".tpl-page .tpl-actions .icon{width:14px;height:14px}",
      ".tpl-page .tpl-name{margin:0;font-size:13.5px;font-weight:650;line-height:1.35;overflow-wrap:anywhere}",
      ".tpl-page .tpl-preview{margin:0;flex:1;color:var(--muted);font-size:12px;line-height:1.6;white-space:pre-line;overflow-wrap:anywhere;unicode-bidi:plaintext;display:-webkit-box;-webkit-line-clamp:5;-webkit-box-orient:vertical;overflow:hidden}",
      ".tpl-page .tpl-foot{display:flex;align-items:center;justify-content:space-between;gap:8px;margin-top:auto;padding-top:10px;border-top:1px solid var(--line)}",
      ".tpl-page .tpl-foot .button{flex:none}",
      ".tpl-page .tpl-header-count{display:inline-flex;align-items:center;gap:5px;white-space:nowrap}",
      ".tpl-page .tpl-header-count .icon{width:12px;height:12px}",
      ".tpl-use-preview{white-space:pre-line;unicode-bidi:plaintext;background:var(--surface-soft);border:1px solid var(--line);border-radius:10px;padding:12px;font-size:12.5px;line-height:1.65;max-height:230px;overflow:auto}",
      ".tpl-use-label{margin:0 0 6px;color:var(--muted);font-size:11px;font-weight:600}",
      ".tpl-use .segmented button{min-width:40px}",
      ".tpl-form .field input,.tpl-form .field select{width:100%}",
      ".tpl-form .tpl-textarea{width:100%;min-height:170px;resize:vertical;padding:10px 12px;border:1px solid var(--line);border-radius:10px;background:var(--surface);color:var(--ink);font-family:inherit;font-size:12.5px;line-height:1.7;outline:none}",
      ".tpl-form .tpl-textarea:focus{border-color:var(--brand-line);box-shadow:0 0 0 3px var(--brand-soft)}",
      ".tpl-form .tpl-error{display:none;margin:4px 0 0;color:var(--danger);font-size:11px;font-weight:500}",
      ".tpl-form .tpl-error.show{display:block}"
    ].join("\n");
    document.head.appendChild(style);
  }

  function categoryLabel(category) {
    var key = "templates.category." + category;
    var label = t(key);
    return label === key ? (category || "") : label;
  }

  function allItems() {
    return (state.customs || []).concat(state.builtins || []);
  }

  function templateById(id) {
    var items = allItems();
    for (var index = 0; index < items.length; index++) {
      if (items[index].id === id) return items[index];
    }
    return null;
  }

  // The language filter starts on the interface language; under "All" that language comes first.
  function uiLang() {
    return isRtl() ? "ar" : "en";
  }

  function activeLang() {
    return state.langChosen ? state.lang : uiLang();
  }

  function languageFirst(items) {
    var first = uiLang();
    return items.map(function (item, index) { return { item: item, index: index }; }).sort(function (a, b) {
      var rank = (a.item.lang === first ? 0 : 1) - (b.item.lang === first ? 0 : 1);
      return rank || a.index - b.index;
    }).map(function (entry) { return entry.item; });
  }

  // Share of Arabic letters outside [VARIABLES]: "ar" from 30%, "en" when there are Latin letters, else "".
  function detectLang(text) {
    var clean = String(text || "").replace(/\[[^\]]*\]/g, " ");
    var arabic = (clean.match(/[\u0621-\u064A\u066E-\u06D3\u06FA-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFC]/g) || []).length;
    var latin = (clean.match(/[A-Za-z]/g) || []).length;
    if (!arabic && !latin) return "";
    return arabic * 10 >= (arabic + latin) * 3 ? "ar" : "en";
  }
  YAJES.detectTextLang = detectLang;

  function filteredItems() {
    var query = state.query.trim().toLowerCase();
    var lang = activeLang();
    return languageFirst(allItems()).filter(function (item) {
      if (state.category !== "all" && item.category !== state.category) return false;
      if (lang !== "all" && item.lang !== lang) return false;
      if (!query) return true;
      return [item.name, item.text, categoryLabel(item.category), item.lang === "ar" ? t("templates.lang.ar") : t("templates.lang.en")].some(function (value) {
        return String(value == null ? "" : value).toLowerCase().indexOf(query) >= 0;
      });
    });
  }

  function chipsHtml() {
    var languageItems = allItems().filter(function (item) {
      var lang = activeLang();
      return lang === "all" || item.lang === lang;
    });
    var chips = [{ id: "all", label: t("templates.allCategories"), count: languageItems.length }];
    CATEGORIES.forEach(function (category) {
      chips.push({
        id: category,
        label: categoryLabel(category),
        count: languageItems.filter(function (item) { return item.category === category; }).length
      });
    });
    return chips.map(function (chip) {
      return '<button class="tpl-chip' + (state.category === chip.id ? " active" : "") + '" data-action="templates-category" data-category="' + esc(chip.id) + '">' +
        esc(chip.label) + '<span class="tpl-chip-count">' + ui.num(chip.count) + "</span></button>";
    }).join("");
  }

  function langFilterHtml() {
    var options = [
      { id: "all", short: t("common.all"), label: t("templates.allLanguages") },
      { id: "en", short: "EN", label: t("templates.lang.en") },
      { id: "ar", short: "ع", label: t("templates.lang.ar") }
    ];
    return options.map(function (option) {
      return '<button type="button" data-action="templates-lang" data-lang="' + esc(option.id) + '" class="' + (activeLang() === option.id ? "active" : "") + '" title="' + esc(option.label) + '">' + esc(option.short) + "</button>";
    }).join("");
  }

  function cardHtml(item) {
    var builtin = !!item.builtin;
    var topAction = '<button class="button ghost small icon-only" data-action="templates-copy" data-id="' + esc(item.id) + '" title="' + esc(t("templates.copy")) + '" aria-label="' + esc(t("templates.copy")) + '">' + icon("paste") + "</button>";
    var footActions =
      '<button class="button ghost small icon-only" data-action="templates-edit" data-id="' + esc(item.id) + '" title="' + esc(builtin ? t("templates.copyTitle") : t("templates.edit")) + '" aria-label="' + esc(builtin ? t("templates.copyTitle") : t("templates.edit")) + '">' + icon("compose") + "</button>" +
      '<button class="button ghost small icon-only" data-action="templates-duplicate" data-id="' + esc(item.id) + '" title="' + esc(t("templates.duplicate")) + '" aria-label="' + esc(t("templates.duplicate")) + '">' + icon("layers") + "</button>";
    if (!builtin) {
      footActions += '<button class="button danger small icon-only" data-action="templates-delete" data-id="' + esc(item.id) + '" title="' + esc(t("templates.delete")) + '" aria-label="' + esc(t("templates.delete")) + '">' + icon("trash") + "</button>";
    }
    return '<article class="card tpl-card">' +
      '<div class="tpl-card-top"><div class="tpl-badges">' +
        '<span class="badge default">' + esc(categoryLabel(item.category)) + "</span>" +
        '<span class="badge proxy">' + esc(String(item.lang || "").toUpperCase()) + "</span>" +
        '<span class="badge proxy">' + esc(builtin ? t("templates.builtin") : t("templates.custom")) + "</span>" +
      '</div><div class="tpl-actions">' + topAction + "</div></div>" +
      '<h3 class="tpl-name" dir="auto">' + esc(item.name) + "</h3>" +
      '<p class="tpl-preview" dir="auto">' + esc(item.preview || item.text) + "</p>" +
      '<div class="tpl-foot">' +
        '<button class="button primary small" data-action="templates-use" data-id="' + esc(item.id) + '">' + icon("compose") + esc(t("templates.use")) + "</button>" +
        '<div class="tpl-actions">' + footActions + "</div>" +
      "</div>" +
    "</article>";
  }

  function gridHtml() {
    if (state.error) {
      return '<div class="notice warning">' + icon("alert") + "<span>" + esc(state.error) + "</span></div>";
    }
    if (!state.loaded) {
      return ui.skeleton(5, { label: t("templates.loading") });
    }
    var items = filteredItems();
    if (!items.length) {
      if (!allItems().length) {
        return '<div class="card">' + ui.emptyState("message", t("templates.empty"), t("templates.emptyBody"),
          '<button class="button primary" data-action="templates-new">' + icon("plus") + esc(t("templates.new")) + "</button>") + "</div>";
      }
      return '<div class="card">' + ui.emptyState("search", t("templates.noMatch"), t("templates.noMatchBody"), (YAJES.pickers ? YAJES.pickers.clearSearchButton("tpl-search") : "")) + "</div>";
    }
    return '<div class="tpl-grid">' + items.map(cardHtml).join("") + "</div>";
  }

  function countHtml() {
    return icon("message") + "<span>" + esc(t("templates.count", { count: ui.num(allItems().length) })) + "</span>";
  }

  function pageHtml() {
    return '<div class="page tpl-page">' +
      ui.header("templates.title", "templates.subtitle",
        '<span class="badge default tpl-header-count" id="tpl-count">' + countHtml() + "</span>" +
        '<button class="button secondary" data-action="templates-refresh">' + icon("refresh") + esc(t("common.refresh")) + "</button>" +
        '<button class="button secondary" data-action="templates-export">' + icon("download") + esc(t("templates.export")) + "</button>" +
        '<button class="button secondary" data-action="templates-import">' + icon("upload") + esc(t("templates.import")) + "</button>" +
        '<button class="button primary" data-action="templates-new">' + icon("plus") + esc(t("templates.new")) + "</button>") +
      '<div class="toolbar tpl-toolbar">' +
        '<div class="toolbar-left"><label class="search-field">' + icon("search") +
          '<input id="tpl-search" type="search" value="' + esc(state.query) + '" placeholder="' + esc(t("templates.search")) + '" autocomplete="off">' +
        "</label></div>" +
        '<div class="toolbar-right"><div class="segmented" id="tpl-lang-filter">' + langFilterHtml() + "</div></div>" +
      "</div>" +
      '<div class="tpl-chips" id="tpl-chips">' + chipsHtml() + "</div>" +
      // 1.0.33: one word and an (i) tip with the list, instead of a line of codes.
      '<p class="tpl-vars"><span>' + esc(t("templates.variablesLabel")) + "</span>" + (YAJES.ui && YAJES.ui.tip ? YAJES.ui.tip(t("templates.variablesHint")) : "") + "</p>" +
      '<div id="tpl-grid">' + gridHtml() + "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("templates.note")) + "</p>" +
    "</div>";
  }

  function paint() {
    var count = document.getElementById("tpl-count");
    if (count) count.innerHTML = countHtml();
    var chips = document.getElementById("tpl-chips");
    if (chips) chips.innerHTML = chipsHtml();
    var lang = document.getElementById("tpl-lang-filter");
    if (lang) lang.innerHTML = langFilterHtml();
    var grid = document.getElementById("tpl-grid");
    if (grid) grid.innerHTML = gridHtml();
  }

  function reload(force) {
    if (state.loading) return;
    if (state.loaded && !force) return;
    state.loading = true;
    ui.bridge.send("templates.state", {}).then(function (data) {
      var payload = data || {};
      state.builtins = Array.isArray(payload.builtins) ? payload.builtins : [];
      state.customs = Array.isArray(payload.customs) ? payload.customs : [];
      state.path = payload.path || "";
      state.sampleName = payload.sampleName || (isRtl() ? "أحمد" : "Ahmed");
      state.sampleNumber = payload.sampleNumber || "+966500000000";
      state.loaded = true;
      state.error = "";
    }).catch(function (error) {
      state.loaded = true;
      state.error = error.message || t("templates.loadFailed");
    }).finally(function () {
      state.loading = false;
      if (currentRoute() === "templates") paint();
    });
  }

  function categoryOptions(selected) {
    return CATEGORIES.map(function (category) {
      return '<option value="' + esc(category) + '"' + (category === selected ? " selected" : "") + ">" + esc(categoryLabel(category)) + "</option>";
    }).join("");
  }

  function langOptions(selected) {
    return LANGS.map(function (lang) {
      return '<option value="' + esc(lang) + '"' + (lang === selected ? " selected" : "") + ">" + esc(t("templates.lang." + lang)) + "</option>";
    }).join("");
  }

  function copyName(name) {
    var suffix = " " + t("templates.copySuffix");
    var max = Math.max(1, 80 - suffix.length);
    var base = String(name || "").slice(0, max).trim();
    return (base + suffix).slice(0, 80);
  }

  function openEditor(template) {
    var builtin = !!(template && template.builtin);
    var editing = template && !builtin ? template : null;
    var draft = {
      name: template ? (builtin ? copyName(template.name) : template.name) : "",
      category: template ? template.category : "greetings",
      lang: template ? template.lang : (isRtl() ? "ar" : "en"),
      text: template ? template.text : ""
    };
    var title = template ? (builtin ? t("templates.copyTitle") : t("templates.editTitle")) : t("templates.newTitle");
    var body = ui.showModal(title, builtin ? t("templates.builtinReadonly") : "", [
      { label: t("common.cancel") },
      { label: t("common.save"), kind: "primary", onClick: function (element) { return saveEditor(element, editing); } }
    ]);
    body.innerHTML = '<div class="tpl-form">' +
      '<label class="field"><span>' + esc(t("templates.name")) + '</span><input id="tpl-name" type="text" maxlength="80" dir="auto" value="' + esc(draft.name) + '" placeholder="' + esc(t("templates.namePlaceholder")) + '"></label>' +
      '<div class="field-grid mt-12">' +
        '<label class="field"><span>' + esc(t("templates.category")) + '</span><select id="tpl-category">' + categoryOptions(draft.category) + "</select></label>" +
        '<label class="field"><span>' + esc(t("templates.language")) + '</span><select id="tpl-lang">' + langOptions(draft.lang) + "</select></label>" +
      "</div>" +
      '<label class="field mt-12"><span>' + esc(t("templates.text")) + (YAJES.ui && YAJES.ui.tip ? YAJES.ui.tip(t("templates.variablesHint")) : "") + '</span><textarea id="tpl-text" class="tpl-textarea" maxlength="8000" dir="auto" spellcheck="false" placeholder="' + esc(t("templates.textPlaceholder")) + '">' + esc(draft.text) + "</textarea></label>" +
      '<div id="tpl-kit"></div>' +
      '<p class="tpl-error" id="tpl-error"></p>' +
    "</div>";
    // Phrase library, uniqueness hint and sample variations (composer-kit.js).
    if (YAJES.composerKit) YAJES.composerKit.mount(body.querySelector("#tpl-kit"), body.querySelector("#tpl-text"));
    // Language follows the text (Arabic letter share) until the user picks one.
    var langSelect = body.querySelector("#tpl-lang");
    var textArea = body.querySelector("#tpl-text");
    if (langSelect && textArea) {
      var langPicked = !!editing;
      langSelect.title = t("templates.autoLang");
      langSelect.addEventListener("change", function () { langPicked = true; });
      textArea.addEventListener("input", function () {
        if (langPicked) return;
        var found = detectLang(textArea.value);
        if (found && langSelect.value !== found) langSelect.value = found;
      });
    }
    var nameInput = body.querySelector("#tpl-name");
    if (nameInput) nameInput.focus();
  }

  function showFormError(body, message) {
    var error = body.querySelector("#tpl-error");
    if (!error) return;
    error.textContent = message;
    error.classList.add("show");
  }

  function clearFormError(body) {
    var error = body.querySelector("#tpl-error");
    if (!error) return;
    error.textContent = "";
    error.classList.remove("show");
  }

  function saveEditor(body, editing) {
    if (!body || body.getAttribute("data-saving") === "1") return false;
    var nameInput = body.querySelector("#tpl-name");
    var categorySelect = body.querySelector("#tpl-category");
    var langSelect = body.querySelector("#tpl-lang");
    var textInput = body.querySelector("#tpl-text");
    var name = nameInput ? nameInput.value.trim() : "";
    var text = textInput ? textInput.value.trim() : "";
    clearFormError(body);
    if (!name) {
      showFormError(body, t("templates.nameRequired"));
      ui.toast(t("templates.nameRequired"), "warning");
      if (nameInput) nameInput.focus();
      return false;
    }
    if (!text) {
      showFormError(body, t("templates.textRequired"));
      ui.toast(t("templates.textRequired"), "warning");
      if (textInput) textInput.focus();
      return false;
    }
    body.setAttribute("data-saving", "1");
    var payload = {
      name: name,
      category: categorySelect ? categorySelect.value : "greetings",
      lang: langSelect ? langSelect.value : "en",
      text: text
    };
    if (editing && editing.id) payload.id = editing.id;
    ui.bridge.send("templates.save", payload).then(function () {
      ui.closeModal();
      ui.toast(t("templates.saved"), "success");
      reload(true);
    }).catch(function (error) {
      body.removeAttribute("data-saving");
      showFormError(body, window.YAJES.ui.plainError(error && error.message));
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
    return false;
  }

  function confirmDelete(template) {
    ui.showModal(t("templates.deleteTitle"), t("templates.deleteBody", { name: template.name }), [
      { label: t("common.cancel") },
      {
        label: t("common.delete"),
        kind: "danger",
        onClick: function () {
          ui.bridge.send("templates.delete", { id: template.id }).then(function () {
            ui.closeModal();
            ui.toast(t("templates.deleted"), "success");
            reload(true);
          }).catch(function (error) {
            ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
          });
          return false;
        }
      }
    ]);
  }

  function duplicateTemplate(template) {
    ui.bridge.send("templates.duplicate", { id: template.id }).then(function () {
      ui.toast(t("templates.duplicated"), "success");
      reload(true);
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  function legacyCopy(text) {
    return new Promise(function (resolve, reject) {
      var area = document.createElement("textarea");
      area.value = text;
      area.setAttribute("readonly", "");
      area.style.position = "fixed";
      area.style.top = "-1000px";
      area.style.opacity = "0";
      document.body.appendChild(area);
      area.focus();
      area.select();
      var copied = false;
      try {
        copied = document.execCommand("copy");
      } catch (error) {
        copied = false;
      }
      document.body.removeChild(area);
      if (copied) resolve();
      else reject(new Error(t("templates.copyFailed")));
    });
  }

  function copyText(text) {
    if (navigator.clipboard && navigator.clipboard.writeText) {
      try {
        return navigator.clipboard.writeText(text).catch(function () {
          return legacyCopy(text);
        });
      } catch (error) {
        return legacyCopy(text);
      }
    }
    return legacyCopy(text);
  }

  function copyTemplate(template) {
    copyText(template.text || "").then(function () {
      ui.toast(t("templates.copied"), "success");
    }).catch(function (error) {
      ui.toast(error.message || t("templates.copyFailed"), "error");
    });
  }

  function audienceButtons() {
    return '<button type="button" data-action="templates-use-audience" data-audience="contacts" class="' + (state.audience === "contacts" ? "active" : "") + '">' + esc(t("templates.audienceContacts")) + "</button>" +
      '<button type="button" data-action="templates-use-audience" data-audience="groups" class="' + (state.audience === "groups" ? "active" : "") + '">' + esc(t("templates.audienceGroups")) + "</button>";
  }

  function variantButtons() {
    var html = "";
    for (var index = 0; index < 5; index++) {
      html += '<button type="button" data-action="templates-use-variant" data-variant="' + index + '" class="' + (state.variant === index ? "active" : "") + '">' + (index + 1) + "</button>";
    }
    return html;
  }

  function paintUseChoices(body) {
    body.querySelectorAll("[data-audience]").forEach(function (button) {
      button.classList.toggle("active", button.getAttribute("data-audience") === state.audience);
    });
    body.querySelectorAll("[data-variant]").forEach(function (button) {
      button.classList.toggle("active", Number(button.getAttribute("data-variant")) === state.variant);
    });
  }

  function applyComposerSlot(text, targetAudience, targetVariant) {
    var shared = typeof ui.state === "function" ? ui.state() : null;
    if (shared && shared.messages && shared.messages[targetAudience]) {
      shared.messages[targetAudience][targetVariant] = text;
    }
    var attempts = 0;
    function bind() {
      if (!document.getElementById("composer-text")) {
        attempts++;
        if (attempts < 20) window.setTimeout(bind, 50);
        return;
      }
      var audienceButton = document.querySelector('.panel-tab[data-audience="' + targetAudience + '"]');
      if (audienceButton) audienceButton.click();
      var variantButton = document.querySelector('.variant-tab[data-variant="' + targetVariant + '"]');
      if (variantButton) variantButton.click();
    }
    window.setTimeout(bind, 0);
  }

  function useInComposer(template, body) {
    if (!body || body.getAttribute("data-busy") === "1") return false;
    body.setAttribute("data-busy", "1");
    var targetAudience = state.audience;
    var targetVariant = state.variant;
    ui.bridge.send("save-message", {
      audience: targetAudience,
      variant: targetVariant,
      text: template.text || ""
    }).then(function () {
      ui.closeModal();
      ui.toast(t("templates.used"), "success");
      location.hash = "composer";
      applyComposerSlot(template.text || "", targetAudience, targetVariant);
    }).catch(function (error) {
      body.removeAttribute("data-busy");
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
    return false;
  }

  function openUse(template) {
    var body = ui.showModal(t("templates.useTitle"), t("templates.useBody"), [
      { label: t("common.cancel") },
      { label: t("templates.useAction"), kind: "primary", onClick: function () { return useInComposer(template, body); } }
    ]);
    body.innerHTML = '<div class="tpl-use">' +
      '<p class="tpl-use-label">' + esc(t("templates.previewLabel")) + "</p>" +
      '<div class="tpl-use-preview" id="tpl-use-preview" dir="auto">' + esc(template.preview || template.text) + "</div>" +
      '<p class="tpl-use-label mt-12">' + esc(t("templates.audience")) + "</p>" +
      '<div class="segmented" id="tpl-use-audience">' + audienceButtons() + "</div>" +
      '<p class="tpl-use-label mt-12">' + esc(t("templates.slot")) + "</p>" +
      '<div class="segmented" id="tpl-use-variant">' + variantButtons() + "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("templates.usePreviewNote")) + "</p>" +
    "</div>";
    ui.bridge.send("templates.preview", {
      id: template.id,
      name: template.lang === "ar" ? "أحمد" : "Ahmed",
      number: state.sampleNumber
    }).then(function (data) {
      var preview = document.getElementById("tpl-use-preview");
      if (preview && data && data.preview) preview.textContent = data.preview;
    }).catch(function () { });
  }

  function openImport() {
    var body = ui.showModal(t("templates.importTitle"), t("templates.importBody"), [
      { label: t("common.cancel") },
      { label: t("templates.importAction"), kind: "primary", onClick: function (element) { return runImport(element); } }
    ]);
    body.innerHTML = '<div class="tpl-form">' +
      '<label class="field"><span>' + esc(t("templates.importFormat")) + '</span><select id="tpl-import-format">' +
        '<option value="csv">' + esc(t("templates.importCsv")) + "</option>" +
        '<option value="text">' + esc(t("templates.importText")) + "</option>" +
      "</select></label>" +
      '<label class="field mt-12"><span>' + esc(t("templates.importLabel")) + '</span><textarea id="tpl-import-text" class="tpl-textarea" dir="auto" spellcheck="false" placeholder="' + esc(t("templates.importPlaceholder")) + '"></textarea></label>' +
      '<div class="field-grid mt-12">' +
        '<label class="field"><span>' + esc(t("templates.category")) + '</span><select id="tpl-import-category">' + categoryOptions("greetings") + "</select></label>" +
        '<label class="field"><span>' + esc(t("templates.language")) + '</span><select id="tpl-import-lang">' + langOptions(isRtl() ? "ar" : "en") + "</select></label>" +
      "</div>" +
      '<p class="muted text-xs mt-12">' + esc(t("templates.importHint")) + "</p>" +
    "</div>";
    var textarea = body.querySelector("#tpl-import-text");
    if (textarea) textarea.focus();
  }

  function runImport(body) {
    if (!body || body.getAttribute("data-busy") === "1") return false;
    var textarea = body.querySelector("#tpl-import-text");
    var text = textarea ? textarea.value.trim() : "";
    if (!text) {
      ui.toast(t("templates.importEmpty"), "warning");
      if (textarea) textarea.focus();
      return false;
    }
    var formatSelect = body.querySelector("#tpl-import-format");
    var categorySelect = body.querySelector("#tpl-import-category");
    var langSelect = body.querySelector("#tpl-import-lang");
    body.setAttribute("data-busy", "1");
    ui.bridge.send("templates.import", {
      text: text,
      format: formatSelect ? formatSelect.value : "csv",
      category: categorySelect ? categorySelect.value : "greetings",
      lang: langSelect ? langSelect.value : (isRtl() ? "ar" : "en")
    }, 120000).then(function (data) {
      var added = data && data.added ? Number(data.added) : 0;
      var skipped = data && data.skipped ? Number(data.skipped) : 0;
      if (!added) {
        body.removeAttribute("data-busy");
        ui.toast(t("templates.importNone"), "warning");
        return;
      }
      ui.closeModal();
      ui.toast(t("templates.imported", { added: ui.num(added) }), "success");
      if (skipped) ui.toast(t("templates.importSkipped", { count: ui.num(skipped) }), "warning");
      reload(true);
    }).catch(function (error) {
      body.removeAttribute("data-busy");
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
    return false;
  }

  function exportTemplates() {
    ui.bridge.send("templates.export", { includeBuiltins: true }, 180000).then(function (data) {
      if (data && data.saved) {
        ui.toast(t("templates.exported", { count: ui.num(data.count) }), "success");
      }
    }).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
    });
  }

  injectStyle();

  YAJES.registerToolPage("templates", {
    titleKey: "templates.title",
    render: pageHtml,
    bind: function () {
      var search = document.getElementById("tpl-search");
      if (search) {
        // 1.0.28: the grid redraws once typing pauses.
        search.oninput = ui.debounce(function () {
          state.query = search.value;
          var grid = document.getElementById("tpl-grid");
          if (grid) grid.innerHTML = gridHtml();
        }, 120);
      }
      reload(false);
    },
    actions: {
      "templates-refresh": function () { reload(true); },
      "templates-new": function () { openEditor(null); },
      "templates-import": openImport,
      "templates-export": exportTemplates,
      "templates-category": function (element) {
        state.category = element.getAttribute("data-category") || "all";
        paint();
      },
      "templates-lang": function (element) {
        state.lang = element.getAttribute("data-lang") || "all";
        state.langChosen = true;
        paint();
      },
      "templates-copy": function (element) {
        var template = templateById(element.getAttribute("data-id"));
        if (template) copyTemplate(template);
      },
      "templates-edit": function (element) {
        var template = templateById(element.getAttribute("data-id"));
        if (template) openEditor(template);
      },
      "templates-duplicate": function (element) {
        var template = templateById(element.getAttribute("data-id"));
        if (template) duplicateTemplate(template);
      },
      "templates-delete": function (element) {
        var template = templateById(element.getAttribute("data-id"));
        if (template) confirmDelete(template);
      },
      "templates-use": function (element) {
        var template = templateById(element.getAttribute("data-id"));
        if (template) openUse(template);
      },
      "templates-use-audience": function (element) {
        state.audience = element.getAttribute("data-audience") || "contacts";
        var body = element.closest(".modal-body");
        if (body) paintUseChoices(body);
      },
      "templates-use-variant": function (element) {
        state.variant = Math.max(0, Math.min(4, Number(element.getAttribute("data-variant")) || 0));
        var body = element.closest(".modal-body");
        if (body) paintUseChoices(body);
      }
    }
  });
})();

