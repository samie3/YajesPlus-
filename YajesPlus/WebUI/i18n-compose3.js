/* Compose round 3 strings: one message editor with optional variations, template row, attachment cards. Merged into i18n.js dictionaries. */
(function () {
  "use strict";
  var I = window.YAJES && window.YAJES.i18n;
  if (!I || typeof I.add !== "function") return;

  I.add("en", {
    "compose3.subtitle": "Write your message and see it as WhatsApp shows it.",
    "compose3.templatePick": "Start from a template",
    "compose3.saveTemplate": "Save as template",
    "compose3.deleteTemplate": "Delete selected template",
    "compose3.addVariation": "Add variation",
    "compose3.main": "Main message",
    "compose3.variation": "Variation {n}",
    "compose3.variations": "Message variations",
    "compose3.variationsHint": "Each recipient gets one of them",
    "compose3.removeVariation": "Remove this variation",
    "compose3.removeVariationTitle": "Remove this variation?",
    "compose3.removeVariationBody": "Variation {n} and its files will be removed. The main message stays.",
    "compose3.bold": "Bold",
    "compose3.italic": "Italic",
    "compose3.strike": "Strikethrough",
    "compose3.mono": "Monospace",
    "compose3.removeFile": "Remove file"
  });

  I.add("ar", {
    "compose3.subtitle": "اكتب رسالتك وشاهدها كما تظهر في واتساب.",
    "compose3.templatePick": "ابدأ من قالب",
    "compose3.saveTemplate": "حفظ كقالب",
    "compose3.deleteTemplate": "حذف القالب المحدد",
    "compose3.addVariation": "إضافة صيغة أخرى",
    "compose3.main": "الرسالة الأساسية",
    "compose3.variation": "الصيغة {n}",
    "compose3.variations": "صيغ الرسالة",
    "compose3.variationsHint": "يستلم كل شخص صيغة واحدة منها",
    "compose3.removeVariation": "إزالة هذه الصيغة",
    "compose3.removeVariationTitle": "إزالة هذه الصيغة؟",
    "compose3.removeVariationBody": "ستُزال الصيغة {n} وملفاتها. تبقى الرسالة الأساسية.",
    "compose3.bold": "غامق",
    "compose3.italic": "مائل",
    "compose3.strike": "يتوسطه خط",
    "compose3.mono": "خط ثابت العرض",
    "compose3.removeFile": "إزالة الملف"
  });
})();
