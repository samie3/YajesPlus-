(function () {
  "use strict";

  // 1.0.26: saved Google Maps searches that add their new leads to the contacts by themselves ("la."), and the plain
  // error messages shared by the pages. Loaded after the other i18n files, so a key here replaces the older text.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.i18n || typeof YAJES.i18n.add !== "function") return;
  // Skip to content (first Tab stop): moves keyboard focus past the side bar to the page.
  document.addEventListener("click", function (event) {
    var skip = event.target && event.target.closest && event.target.closest(".skip-link");
    if (!skip) return;
    var content = document.getElementById("content");
    if (content) content.focus();
  });
  YAJES.i18n.add("en", {
    "trial.chip": "Free trial: {left} left",
    "trial.chipEnded": "Free trial ended",
    "trial.tip": "Every device gets a free {days}-day trial with every feature, no key and no sign-up",
    "trial.tipEnded": "The free trial on this device has ended. An activation key keeps every feature on",
    "trial.enterKey": "Enter activation key",
    "pk.search": "Search…",
    "pk.selectAll": "Select all",
    "pk.clear": "Clear",
    "pk.count": "{selected} of {total} selected",
    "pk.noMatch": "Nothing matches the search.",
    "pk.clearSearch": "Clear search",
    "la.toggle": "Keep it up to date: refresh every day and add new leads to my contacts",
    "la.hint": "Runs this search once a day (while this PC is on) and adds businesses with a phone number to your contacts. Numbers you already have are not added twice and saved names are kept.",
    "la.list": "Also add them to this list",
    "la.listPlaceholder": "List name (leave empty for contacts only)",
    "la.chip": "Adds to contacts",
    "la.chipList": "Adds to “{list}”",
    "la.chipTip": "New leads go to your contacts after every run.",
    "la.chipLast": "Last run added {count} new contacts ({date}).",
    "la.added": "{count} new contacts were added from this search.",
    "err.offline": "Yajes Plus isn't answering. Wait a moment; if it stays like this, restart the app.",
    "err.generic": "That didn't work. Try again; if it keeps happening, restart Yajes Plus.",
    "err.network": "No internet connection. Check your connection, then try again.",
    "ux26.loading": "Loading…",
    "ux26.skip": "Skip to content"
  });
  YAJES.i18n.add("ar", {
    "trial.chip": "تجربة مجانية: متبقٍ {left}",
    "trial.chipEnded": "انتهت التجربة المجانية",
    "trial.tip": "كل جهاز يحصل على تجربة مجانية لمدة {days} أيام بكل المزايا، بلا مفتاح ولا تسجيل",
    "trial.tipEnded": "انتهت التجربة المجانية على هذا الجهاز. مفتاح التفعيل يُبقي كل المزايا متاحة",
    "trial.enterKey": "إدخال مفتاح التفعيل",
    "pk.search": "ابحث…",
    "pk.selectAll": "تحديد الكل",
    "pk.clear": "مسح التحديد",
    "pk.count": "تم تحديد {selected} من {total}",
    "pk.noMatch": "لا توجد نتيجة مطابقة للبحث.",
    "pk.clearSearch": "مسح البحث",
    "la.toggle": "أبقِه محدّثًا: حدّث يوميًا وأضف النتائج الجديدة إلى جهات الاتصال",
    "la.hint": "يشغّل هذا البحث مرة يوميًا (ما دام الجهاز يعمل) ويضيف الأنشطة التي لها رقم هاتف إلى جهات الاتصال. الأرقام الموجودة لا تُضاف مرتين وتبقى الأسماء المحفوظة كما هي.",
    "la.list": "وأضفها أيضًا إلى هذه القائمة",
    "la.listPlaceholder": "اسم القائمة (اتركه فارغًا لجهات الاتصال فقط)",
    "la.chip": "يضيف إلى جهات الاتصال",
    "la.chipList": "يضيف إلى «{list}»",
    "la.chipTip": "تذهب النتائج الجديدة إلى جهات الاتصال بعد كل تشغيل.",
    "la.chipLast": "أضاف آخر تشغيل {count} جهة اتصال جديدة ({date}).",
    "la.added": "أُضيفت {count} جهة اتصال جديدة من هذا البحث.",
    "err.offline": "يجيس بلس لا يستجيب. انتظر قليلًا، وإذا استمر ذلك أعد تشغيل التطبيق.",
    "err.generic": "لم تنجح العملية. حاول مرة أخرى، وإذا تكرر ذلك أعد تشغيل يجيس بلس.",
    "err.network": "لا يوجد اتصال بالإنترنت. تحقّق من الاتصال ثم حاول مرة أخرى.",
    "ux26.loading": "جارٍ التحميل…",
    "ux26.skip": "تخطَّ إلى المحتوى"
  });
})();
