/* Strings for the content team (import any file, button title/footer, templates by language). Merged into i18n.js. */
(function () {
  "use strict";
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.i18n || !YAJES.i18n.add) return;

  YAJES.i18n.add("en", {
    "import.added": "{count} contacts added",
    "import.addedGroups": "{count} groups added",
    "import.duplicates": "{count} repeated",
    "import.invalid": "{count} not valid",
    "import.existing": "{count} already in your list",
    "import.overLimit": "{count} over the list limit",
    "import.none": "No new contacts in that file",
    "import.noneGroups": "No new groups in that file",
    "import.noNumbers": "No phone numbers were found in that file.",
    "import.noGroups": "No group ids were found in that file.",
    "composer.tplMine": "My quick templates",
    "composer.tplLibrary": "Template library",
    "composer.tplLibraryOther": "Other languages",
    "composer.tplLibraryManage": "Library templates are edited or deleted on the Templates page.",
    "templates.autoLang": "Language follows the text until you pick one."
  });

  YAJES.i18n.add("ar", {
    "import.added": "تمت إضافة {count} جهة اتصال",
    "import.addedGroups": "تمت إضافة {count} مجموعة",
    "import.duplicates": "{count} مكرر",
    "import.invalid": "{count} غير صالح",
    "import.existing": "{count} موجود في قائمتك",
    "import.overLimit": "{count} فوق حد القائمة",
    "import.none": "لا توجد جهات اتصال جديدة في هذا الملف",
    "import.noneGroups": "لا توجد مجموعات جديدة في هذا الملف",
    "import.noNumbers": "لم يتم العثور على أرقام هواتف في هذا الملف.",
    "import.noGroups": "لم يتم العثور على معرفات مجموعات في هذا الملف.",
    "composer.tplMine": "قوالبي السريعة",
    "composer.tplLibrary": "مكتبة القوالب",
    "composer.tplLibraryOther": "لغات أخرى",
    "composer.tplLibraryManage": "تُعدَّل قوالب المكتبة أو تُحذف من صفحة القوالب.",
    "templates.autoLang": "تتبع اللغة النص حتى تختارها بنفسك."
  });
})();
