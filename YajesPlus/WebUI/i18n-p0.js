(function () {
  "use strict";

  // 1.0.23 (P0): every WhatsApp account at once (live status), multi-number sending, campaign controls, schedules.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.i18n || typeof YAJES.i18n.add !== "function") return;

  YAJES.i18n.add("en", {
    "acc.status.connected": "Connected",
    "acc.status.connecting": "Connecting",
    "acc.status.logged-out": "Signed out",
    "acc.status.error": "Problem",
    "acc.detail.not linked yet": "Not linked yet: open it and scan the QR code",
    "acc.detail.scan the QR code": "Scan the QR code to sign in again",
    "acc.detail.open in another window": "Open in another window: press \"Use here\"",
    "acc.detail.not responding": "Not responding (reloading)",
    "acc.remaining": "{count} left today",
    "acc.remainingNone": "Daily limit reached",
    "acc.sentRun": "{count} sent in this campaign",
    "acc.connectAll": "Connect all",
    "acc.open": "Open",
    "acc.skipNote": "A signed-out account is skipped; its recipients go to the next ready account.",
    "acc.pick": "Account",
    "acc.pickHint": "Which WhatsApp number this uses",
    "acc.noneReady": "No account is connected yet.",
    "run.hold.paused": "Paused",
    "run.hold.safety": "Paused from the Safety Center",
    "run.dailyLimit": "Every chosen number reached its daily limit. The rest stay pending; resume tomorrow.",
    "sched.missed.title": "Scheduled campaigns were missed",
    "sched.missed.body": "These were due while Yajes Plus was closed or busy. Send them now, or skip them?",
    "sched.missed.runNow": "Send now",
    "sched.missed.skip": "Skip",
    "settings.tray": "Keep running in the tray when closed",
    "settings.trayDesc": "Closing the window keeps Yajes Plus in the notification area so schedules still start. Right-click the tray icon to quit.",
    "settings.startup": "Start with Windows",
    "settings.startupDesc": "Opens Yajes Plus minimized in the tray when you sign in to Windows, so schedules run without opening it yourself.",
    "settings.background": "Background"
  });

  YAJES.i18n.add("ar", {
    "acc.status.connected": "متصل",
    "acc.status.connecting": "جارٍ الاتصال",
    "acc.status.logged-out": "غير مسجّل الدخول",
    "acc.status.error": "مشكلة",
    "acc.detail.not linked yet": "غير مربوط بعد: افتحه وامسح رمز QR",
    "acc.detail.scan the QR code": "امسح رمز QR لتسجيل الدخول من جديد",
    "acc.detail.open in another window": "مفتوح في نافذة أخرى: اضغط \"استخدام هنا\"",
    "acc.detail.not responding": "لا يستجيب (تتم إعادة التحميل)",
    "acc.remaining": "متبقٍ اليوم {count}",
    "acc.remainingNone": "بلغ الحد اليومي",
    "acc.sentRun": "أُرسلت {count} في هذه الحملة",
    "acc.connectAll": "اتصال الكل",
    "acc.open": "فتح",
    "acc.skipNote": "يتم تخطي الحساب غير المتصل، وينتقل مستلموه إلى الحساب الجاهز التالي.",
    "acc.pick": "الحساب",
    "acc.pickHint": "رقم واتساب الذي يُستخدم",
    "acc.noneReady": "لا يوجد حساب متصل بعد.",
    "run.hold.paused": "متوقفة مؤقتًا",
    "run.hold.safety": "متوقفة مؤقتًا من مركز الأمان",
    "run.dailyLimit": "بلغت كل الأرقام المختارة حدها اليومي. يبقى الباقي معلّقًا؛ استأنف غدًا.",
    "sched.missed.title": "فاتت حملات مجدولة",
    "sched.missed.body": "حان موعدها بينما كان ياجس بلس مغلقًا أو مشغولًا. هل تريد إرسالها الآن أم تخطيها؟",
    "sched.missed.runNow": "إرسال الآن",
    "sched.missed.skip": "تخطي",
    "settings.tray": "البقاء في شريط المهام عند الإغلاق",
    "settings.trayDesc": "عند إغلاق النافذة يبقى ياجس بلس في منطقة الإشعارات لتبدأ الجداول في وقتها. انقر بزر الفأرة الأيمن على الأيقونة للخروج.",
    "settings.startup": "التشغيل مع ويندوز",
    "settings.startupDesc": "يفتح ياجس بلس مصغّرًا في شريط المهام عند تسجيل الدخول إلى ويندوز لتعمل الجداول دون فتحه بنفسك.",
    "settings.background": "التشغيل في الخلفية"
  });
})();
