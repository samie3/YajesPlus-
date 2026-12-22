(function () {
  "use strict";

  // Strings added in 1.0.16 (simpler screens): tooltips for the composer's format buttons, which had English-only
  // titles. Merged into the main dictionaries.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.i18n || typeof YAJES.i18n.add !== "function") return;

  YAJES.i18n.add("en", {
    "ux16.bold": "Bold",
    "ux16.italic": "Italic",
    "ux16.strike": "Strikethrough",
    "ux16.mono": "Monospace"
  });

  YAJES.i18n.add("ar", {
    "ux16.bold": "عريض",
    "ux16.italic": "مائل",
    "ux16.strike": "يتوسطه خط",
    "ux16.mono": "خط ثابت العرض"
  });
})();
