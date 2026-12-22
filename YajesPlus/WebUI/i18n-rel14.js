(function () {
  "use strict";

  // Strings added in 1.0.14: the block list in Settings, the number check inside the campaign page (it replaced the
  // old Quick filter window) and resuming a campaign after a crash, power cut or restart. Merged into the main dictionaries.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.i18n || typeof YAJES.i18n.add !== "function") return;

  YAJES.i18n.add("en", {
    "rel14.blockTitle": "Block list",
    "rel14.blockDesc": "Numbers that never get a message from your campaigns.",
    "rel14.blockNumbers": "One number per line, with the country code",
    "rel14.blockCount": "{count} numbers blocked",
    "rel14.blockSaved": "Block list saved ({count} numbers)",

    "run.state.checking": "Checking numbers",
    "rel14.checkProgress": "{done} of {total} numbers checked on WhatsApp before sending",
    "rel14.skipCheck": "Skip the check and send",
    "rel14.skipCheckHint": "Sends to every number without checking that it is on WhatsApp first.",
    "run.reason.Interrupted": "Not sent again: the app stopped while sending to this one",

    "rel14.resumeEyebrow": "Campaign not finished",
    "rel14.resumeTitle": "Campaigns not finished",
    "rel14.resumeBody": "These campaigns stopped because the app or the PC closed. Resume sends only to the numbers that did not get the message yet.",
    "rel14.resumeSummary": "{sent} of {total} sent, {left} left",
    "rel14.resumeSep": ". ",
    "rel14.resumeInterrupted": "{count} stopped mid-send will not be sent again",
    "rel14.resumeMore": "{count} more on the campaign page",
    "rel14.resume": "Resume campaign",
    "rel14.resumed": "Campaign resumed",
    "rel14.discard": "Discard",
    "rel14.discardTitle": "Discard this campaign?",
    "rel14.discardBody": "The numbers left will not be sent to. Messages already sent are not affected."
  });

  YAJES.i18n.add("ar", {
    "rel14.blockTitle": "قائمة الحظر",
    "rel14.blockDesc": "أرقام لا تصلها أي رسالة من حملاتك.",
    "rel14.blockNumbers": "رقم واحد في كل سطر، مع رمز الدولة",
    "rel14.blockCount": "عدد الأرقام المحظورة: {count}",
    "rel14.blockSaved": "حُفظت قائمة الحظر ({count} رقم)",

    "run.state.checking": "جارٍ التحقق من الأرقام",
    "rel14.checkProgress": "تم التحقق من {done} من {total} رقم على واتساب قبل الإرسال",
    "rel14.skipCheck": "تخطَّ التحقق وأرسل",
    "rel14.skipCheckHint": "يرسل إلى كل الأرقام دون التحقق أولًا من وجودها على واتساب.",
    "run.reason.Interrupted": "لم يُرسل مرة أخرى: توقف التطبيق أثناء الإرسال لهذا الرقم",

    "rel14.resumeEyebrow": "حملة لم تكتمل",
    "rel14.resumeTitle": "حملات لم تكتمل",
    "rel14.resumeBody": "توقفت هذه الحملات لأن التطبيق أو الجهاز أُغلق. الاستئناف يرسل فقط إلى الأرقام التي لم تصلها الرسالة بعد.",
    "rel14.resumeSummary": "أُرسل إلى {sent} من {total}، والمتبقي {left}",
    "rel14.resumeSep": "، ",
    "rel14.resumeInterrupted": "{count} توقف الإرسال إليها في منتصفه ولن يُعاد الإرسال إليها",
    "rel14.resumeMore": "و{count} أخرى في صفحة الحملة",
    "rel14.resume": "استئناف الحملة",
    "rel14.resumed": "استُؤنفت الحملة",
    "rel14.discard": "تجاهل",
    "rel14.discardTitle": "تجاهل هذه الحملة؟",
    "rel14.discardBody": "لن يُرسل إلى الأرقام المتبقية. الرسائل التي أُرسلت لا تتأثر."
  });
})();
