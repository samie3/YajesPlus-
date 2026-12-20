// Strings for the Google Maps leads page added in 1.0.12 (live map, in-app WhatsApp message, per-search export).
// Merged into the shared dictionaries; keys start with "lmap." so they never clash with leads.js.
(function () {
  "use strict";
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.i18n || typeof YAJES.i18n.add !== "function") return;

  YAJES.i18n.add("en", {
    "lmap.title": "Map",
    "lmap.live": "Live",
    "lmap.liveFound": "{count} places on the map so far",
    "lmap.liveWaiting": "Pins appear here as places are found…",
    "lmap.count": "{count} places on the map",
    "lmap.countOne": "1 place on the map",
    "lmap.none": "No places with a location yet.",
    "lmap.hide": "Hide map",
    "lmap.show": "Show map",
    "lmap.fit": "Show all pins",
    "lmap.loadFailed": "The map could not load. Your leads are still listed below.",
    "lmap.offline": "Map tiles need internet. Pins still show where each place is.",
    "lmap.message": "Message on WhatsApp",
    "lmap.exportJob": "Export this search",
    "lmap.newBadge": "New",
    "lmap.chatTitle": "Message {name}",
    "lmap.chatTitleNoName": "WhatsApp message",
    "lmap.chatHint": "Sent from your WhatsApp account connected in Yajes Plus.",
    "lmap.chatTo": "To",
    "lmap.chatPlaceholder": "Write your message…",
    "lmap.chatSend": "Send",
    "lmap.chatOpen": "Open chat in WhatsApp",
    "lmap.chatSending": "Sending…",
    "lmap.chatSent": "Message sent.",
    "lmap.chatEmpty": "Write a message first.",
    "lmap.chatOpened": "Chat opened in the WhatsApp window.",
    "lmap.notConnectedTitle": "Please connect WhatsApp",
    "lmap.notConnectedBody": "Connect your WhatsApp account in Yajes Plus to message this business from here. It takes a minute: scan the QR code with your phone.",
    "lmap.connect": "Connect WhatsApp"
  });

  YAJES.i18n.add("ar", {
    "lmap.title": "الخريطة",
    "lmap.live": "مباشر",
    "lmap.liveFound": "على الخريطة حتى الآن: {count}",
    "lmap.liveWaiting": "تظهر الدبابيس هنا فور العثور على الأماكن…",
    "lmap.count": "على الخريطة: {count}",
    "lmap.countOne": "مكان واحد على الخريطة",
    "lmap.none": "لا توجد أماكن لها موقع بعد.",
    "lmap.hide": "إخفاء الخريطة",
    "lmap.show": "إظهار الخريطة",
    "lmap.fit": "عرض كل الدبابيس",
    "lmap.loadFailed": "تعذر تحميل الخريطة. العملاء ما زالوا في القائمة بالأسفل.",
    "lmap.offline": "صور الخريطة تحتاج إلى إنترنت. الدبابيس تظهر موقع كل مكان.",
    "lmap.message": "مراسلة على واتساب",
    "lmap.exportJob": "تصدير هذا البحث",
    "lmap.newBadge": "جديد",
    "lmap.chatTitle": "مراسلة {name}",
    "lmap.chatTitleNoName": "رسالة واتساب",
    "lmap.chatHint": "تُرسل من حساب واتساب المربوط في ياجس بلس.",
    "lmap.chatTo": "إلى",
    "lmap.chatPlaceholder": "اكتب رسالتك…",
    "lmap.chatSend": "إرسال",
    "lmap.chatOpen": "فتح المحادثة في واتساب",
    "lmap.chatSending": "جارٍ الإرسال…",
    "lmap.chatSent": "أُرسلت الرسالة.",
    "lmap.chatEmpty": "اكتب الرسالة أولًا.",
    "lmap.chatOpened": "فُتحت المحادثة في نافذة واتساب.",
    "lmap.notConnectedTitle": "يرجى ربط واتساب",
    "lmap.notConnectedBody": "اربط حساب واتساب في ياجس بلس لتراسل هذا النشاط من هنا. يستغرق ذلك دقيقة: امسح رمز QR بهاتفك.",
    "lmap.connect": "ربط واتساب"
  });
})();
