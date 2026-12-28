// Yajes Plus, Microsoft Store edition workspace (store.html; C# side YajesForm.StoreEdition.cs).
// Arabic first (right to left), English as the second language. Messages go out two ways, and the app never sends,
// clicks or types anything in WhatsApp by itself: "assisted send" (the app opens a WhatsApp click-to-chat link with the
// text typed in, the user presses Send) and the official WhatsApp Business Cloud API with the user's own Meta credentials.
// "Website & support" (Home, Help, Settings › About) opens plus.yaajes.com through store.open-link; keep its wording
// neutral (Microsoft Store policy): it is a help page, never a place to get other features.
(function () {
  "use strict";

  const I18N = {
    "app.name": { ar: "ياجس بلس", en: "Yajes Plus" },
    "app.tag": { ar: "مراسلة عملائك", en: "Messages to your customers" },
    "nav.home": { ar: "الرئيسية", en: "Home" },
    "nav.send": { ar: "رسالة جديدة", en: "New message" },
    "nav.run": { ar: "الإرسال الحالي", en: "Current send" },
    "nav.contacts": { ar: "جهات الاتصال والموافقة", en: "Contacts & consent" },
    "nav.optout": { ar: "قائمة إلغاء الاشتراك", en: "Opt-out list" },
    "nav.history": { ar: "السجل والتذكيرات", en: "History & reminders" },
    "nav.help": { ar: "المساعدة", en: "Help" },
    "nav.settings": { ar: "الإعدادات", en: "Settings" },
    "common.loading": { ar: "جارٍ التحميل…", en: "Loading…" },
    "common.save": { ar: "حفظ", en: "Save" },
    "common.cancel": { ar: "إلغاء", en: "Cancel" },
    "common.close": { ar: "إغلاق", en: "Close" },
    "common.saved": { ar: "تم الحفظ", en: "Saved" },
    "common.error": { ar: "حدث خطأ. حاول مرة أخرى.", en: "Something went wrong. Please try again." },
    "common.offline": { ar: "التطبيق لا يستجيب. أعد تشغيله إن استمر ذلك.", en: "The app is not answering. Restart it if this continues." },
    "common.search": { ar: "بحث بالاسم أو الرقم أو المدينة", en: "Search by name, number or city" },
    "common.none": { ar: "لا شيء بعد.", en: "Nothing yet." },
    "allow.ended": { ar: "انتهت التجربة المجانية: الإرسال متوقف", en: "Free trial ended: sending is paused" },
    "allow.unlocked": { ar: "مفعّل بمفتاح: بدون حد يومي", en: "Activated with a key: no daily limit" },
    "allow.unlock": { ar: "إدخال مفتاح التفعيل", en: "Enter activation key" },
    "trial.active": { ar: "تجربة مجانية: متبقٍ {left} على هذا الجهاز، بدون حد يومي", en: "Free trial: {left} left on this device, no daily cap" },
    "trial.ended": { ar: "انتهت التجربة المجانية ({days} أيام). لمتابعة الإرسال يلزم مفتاح تفعيل.", en: "Your free {days}-day trial has ended. An activation key is needed to keep sending." },
    "trial.about": { ar: "كل جهاز يحصل تلقائيًا على تجربة مجانية لمدة {days} أيام بكل المزايا وبدون حد يومي، بلا مفتاح ولا تسجيل. بعدها يلزم مفتاح تفعيل من المطوّر لمتابعة الإرسال، وتبقى جهات اتصالك وقوالبك وسجلّك متاحة.", en: "Every device gets a free {days}-day trial automatically, with every feature and no daily cap, with no key and no sign-up. After it, an activation key from the developer is needed to keep sending; your contacts, templates and history stay available." },
    "lock.title": { ar: "انتهت تجربتك المجانية", en: "Your free trial has ended" },
    "lock.body": { ar: "لمتابعة استخدام ياجس بلس احصل على مفتاح تفعيل منّا: تواصل معنا عبر موقعنا أو بالبريد، ثم أدخل المفتاح هنا ليعود الإرسال.", en: "To keep using Yajes Plus, get an activation key from us: contact us on our website or by email, then enter the key here and sending starts again." },
    "lock.keep": { ar: "جهات اتصالك وقوالبك وسجلّك والنسخة الاحتياطية تبقى متاحة؛ الإرسال فقط متوقف.", en: "Your contacts, templates, history and backup stay available; only sending is paused." },
    "home.title": { ar: "أهلًا بك", en: "Welcome" },
    "home.intro": { ar: "أرسل رسائل مخصّصة لعملائك الذين وافقوا على تواصلك، من جهازك.", en: "Send personalised messages to your own customers who agreed to hear from you, from your PC." },
    "home.contacts": { ar: "جهات الاتصال", en: "Contacts" },
    "home.agreed": { ar: "وافقوا على التواصل", en: "Agreed to hear from you" },
    "home.notMarked": { ar: "بدون موافقة مسجلة", en: "No agreement recorded" },
    "home.optedOut": { ar: "ألغوا الاشتراك", en: "Opted out" },
    "home.start": { ar: "ابدأ رسالة جديدة", en: "Start a new message" },
    "home.addContacts": { ar: "أضف جهات اتصال", en: "Add contacts" },
    "home.how": { ar: "كيف يعمل", en: "How it works" },
    "home.how1": { ar: "أضف عملاءك وحدد من وافق على استلام رسائلك ومن أين جاءت الموافقة.", en: "Add your customers and mark who agreed to get your messages, and where the agreement came from." },
    "home.how2": { ar: "اكتب رسالة مخصّصة ([NAME] يصبح اسم الشخص) مع سطر لإيقاف الرسائل.", en: "Write a personalised message ([NAME] becomes the person's name) with a line to stop messages." },
    "home.how3": { ar: "أرسل بمساعدتك: يفتح التطبيق المحادثة في واتساب والنص جاهز، وأنت تضغط إرسال. أو عبر WhatsApp Business Cloud API الرسمي بحسابك.", en: "Assisted send: the app opens the chat in WhatsApp with the text ready and you press Send. Or use the official WhatsApp Business Cloud API with your own account." },
    "home.current": { ar: "إرسال مفتوح", en: "A send is open" },
    "home.continue": { ar: "متابعة", en: "Continue" },
    "home.due": { ar: "حان موعد إرسال مجدول: {title}", en: "A scheduled send is due: {title}" },
    "home.disclaimer": { ar: "ياجس بلس منتج مستقل وغير تابع لواتساب أو Meta ولا معتمد منها. راسل فقط من وافق على تواصلك والتزم بسياسات واتساب.", en: "Yajes Plus is an independent product, not affiliated with or endorsed by WhatsApp or Meta. Message only people who agreed to hear from you and follow WhatsApp's policies." },
    "send.title": { ar: "رسالة جديدة", en: "New message" },
    "send.how": { ar: "طريقة الإرسال", en: "How to send" },
    "send.assisted": { ar: "بمساعدتك (أنت تضغط إرسال)", en: "Assisted (you press Send)" },
    "send.cloud": { ar: "WhatsApp Business Cloud API", en: "WhatsApp Business Cloud API" },
    "send.assistedHint": { ar: "يفتح التطبيق محادثة كل شخص في واتساب والرسالة مكتوبة، وأنت تضغط إرسال ثم «تم، التالي».", en: "The app opens each person's chat in WhatsApp with the message typed in; you press Send, then \"Sent, next\"." },
    "send.cloudHint": { ar: "إرسال رسمي عبر حسابك في Meta. خارج نافذة 24 ساعة يلزم قالب معتمد من Meta.", en: "Official sending through your own Meta account. Outside the 24-hour window an approved Meta template is needed." },
    "send.cloudMissing": { ar: "لم تربط Cloud API بعد. اربطه من الإعدادات.", en: "The Cloud API is not connected yet. Connect it in Settings." },
    "send.who": { ar: "إلى من؟", en: "Who gets it?" },
    "send.who.optin": { ar: "من وافقوا على التواصل", en: "People who agreed" },
    "send.who.contacts": { ar: "كل جهات الاتصال", en: "All contacts" },
    "send.who.list": { ar: "قائمة محفوظة", en: "A saved list" },
    "send.who.paste": { ar: "أرقام ألصقها", en: "Numbers I paste" },
    "send.pickList": { ar: "اختر القائمة", en: "Choose the list" },
    "send.smart": { ar: "قائمة ذكية", en: "smart list" },
    "send.pasteHere": { ar: "رقم في كل سطر، ويمكن كتابة الاسم بجانبه", en: "One number per line, a name next to it if you like" },
    "send.confirm": { ar: "أؤكد أن هؤلاء الأشخاص وافقوا على استلام رسائلي (سيُسجّل ذلك كمصدر موافقتهم).", en: "I confirm these people agreed to receive my messages (this is recorded as their consent)." },
    "send.confirmHint": { ar: "بدون التأكيد يُرسل فقط لمن سُجّلت موافقته.", en: "Without this, only people with a recorded agreement get it." },
    "send.message": { ar: "الرسالة", en: "Message" },
    "send.messageHint": { ar: "[NAME] أو [الاسم] يُستبدل باسم الشخص.", en: "[NAME] or [الاسم] becomes the person's name." },
    "send.template": { ar: "قالب محفوظ", en: "Saved template" },
    "send.templatePick": { ar: "استخدم قالبًا…", en: "Use a template…" },
    "send.saveTemplate": { ar: "حفظ كقالب", en: "Save as template" },
    "send.templateName": { ar: "اسم القالب", en: "Template name" },
    "send.optout": { ar: "أضف سطرًا لإيقاف الرسائل في آخر الرسالة", en: "Add a line to stop messages at the end" },
    "send.cloudKind": { ar: "نوع الرسالة", en: "Message type" },
    "send.kind.text": { ar: "نص (خلال 24 ساعة من آخر رسالة منهم)", en: "Text (within 24 hours of their last message)" },
    "send.kind.template": { ar: "قالب معتمد من Meta", en: "Approved Meta template" },
    "send.tplName": { ar: "اسم القالب في Meta", en: "Template name in Meta" },
    "send.tplLang": { ar: "رمز اللغة", en: "Language code" },
    "send.tplParams": { ar: "متغيرات النص بالترتيب ({{1}}, {{2}} …)", en: "Body variables in order ({{1}}, {{2}} …)" },
    "send.tplParamsHint": { ar: "مثال: [NAME], [DATE] — افصل بفاصلة.", en: "For example: [NAME], [DATE] — separate with commas." },
    "send.tplLoad": { ar: "عرض قوالبي المعتمدة", en: "Show my approved templates" },
    "send.tplOptout": { ar: "أضف زر «إيقاف العروض» أو سطر إلغاء الاشتراك داخل القالب نفسه في WhatsApp Manager.", en: "Add Meta's \"Stop promotions\" button or an opt-out line inside the template itself in WhatsApp Manager." },
    "send.preview": { ar: "معاينة", en: "Preview" },
    "send.check": { ar: "تحقق من المستلمين", en: "Check recipients" },
    "send.counts": { ar: "سيستلمها {send}. لن يستلمها: {optedOut} ألغوا الاشتراك، {noConsent} بدون موافقة، {invalid} أرقام غير صالحة، {duplicates} مكررة.", en: "{send} will get it. Left out: {optedOut} opted out, {noConsent} without agreement, {invalid} not valid, {duplicates} repeated." },
    "send.withConfirm": { ar: "مع التأكيد على الموافقة: {n}.", en: "With your confirmation of consent: {n}." },
    "send.overLimit": { ar: "متبقٍ لك اليوم {n} رسالة في النسخة المجانية؛ يمكنك المتابعة غدًا لبقية الأشخاص.", en: "{n} free messages are left today; you can continue with the rest tomorrow." },
    "send.start": { ar: "ابدأ الإرسال", en: "Start sending" },
    "send.schedule": { ar: "جدولة", en: "Schedule" },
    "send.when": { ar: "متى؟", en: "When?" },
    "send.autoStart": { ar: "ابدأ تلقائيًا في الموعد (Cloud API فقط، والتطبيق مفتوح)", en: "Start by itself at that time (Cloud API only, while the app is open)" },
    "send.scheduleHint": { ar: "يذكّرك التطبيق في الموعد وهو مفتوح.", en: "The app reminds you at that time while it is open." },
    "send.scheduled": { ar: "تمت الجدولة", en: "Scheduled" },
    "send.titleField": { ar: "اسم لهذا الإرسال (اختياري)", en: "Name for this send (optional)" },
    "run.title": { ar: "الإرسال الحالي", en: "Current send" },
    "run.none": { ar: "لا يوجد إرسال مفتوح.", en: "No send is open." },
    "run.progress": { ar: "{done} من {total}", en: "{done} of {total}" },
    "run.sent": { ar: "أُرسلت", en: "Sent" },
    "run.skipped": { ar: "تُخطيت", en: "Skipped" },
    "run.failed": { ar: "لم تُرسل", en: "Not sent" },
    "run.optout": { ar: "طلب الإيقاف", en: "Asked to stop" },
    "run.pending": { ar: "بانتظار", en: "Waiting" },
    "run.opened": { ar: "فُتحت", en: "Opened" },
    "run.open": { ar: "افتح في واتساب", en: "Open in WhatsApp" },
    "run.openWeb": { ar: "افتح في المتصفح", en: "Open in the browser" },
    "run.markSent": { ar: "تم الإرسال، التالي", en: "Sent, next" },
    "run.skip": { ar: "تخطَّ", en: "Skip" },
    "run.stopReq": { ar: "طلب إيقاف الرسائل", en: "Asked to stop messages" },
    "run.assistedHelp": { ar: "1) افتح في واتساب  2) اضغط إرسال في واتساب  3) ارجع هنا واضغط «تم الإرسال، التالي». التطبيق لا يرسل شيئًا بنفسه.", en: "1) Open in WhatsApp  2) Press Send in WhatsApp  3) Come back and press \"Sent, next\". The app sends nothing by itself." },
    "run.stop": { ar: "إيقاف الإرسال", en: "Stop this send" },
    "run.resume": { ar: "متابعة", en: "Continue" },
    "run.closeDone": { ar: "إغلاق ونقله إلى السجل", en: "Close and move to history" },
    "run.finished": { ar: "اكتمل الإرسال.", en: "This send is complete." },
    "run.status.running": { ar: "يعمل", en: "Running" },
    "run.status.paused": { ar: "متوقف مؤقتًا", en: "Paused" },
    "run.status.limit": { ar: "وصل للحد اليومي", en: "Daily limit reached" },
    "run.status.finished": { ar: "اكتمل", en: "Complete" },
    "run.status.stopped": { ar: "أوقف", en: "Stopped" },
    "run.stopConfirm": { ar: "إيقاف هذا الإرسال؟ من لم يستلم بعد لن يستلم.", en: "Stop this send? People who did not get it yet will not get it." },
    "run.cloudRunning": { ar: "يُرسل عبر Cloud API… يمكنك استخدام التطبيق أثناء ذلك.", en: "Sending through the Cloud API… you can keep using the app." },
    "contacts.title": { ar: "جهات الاتصال والموافقة", en: "Contacts & consent" },
    "contacts.filter.all": { ar: "الكل", en: "All" },
    "contacts.filter.optin": { ar: "وافقوا", en: "Agreed" },
    "contacts.filter.nooptin": { ar: "بدون موافقة", en: "No agreement" },
    "contacts.filter.optout": { ar: "ألغوا الاشتراك", en: "Opted out" },
    "contacts.name": { ar: "الاسم", en: "Name" },
    "contacts.phone": { ar: "الرقم", en: "Number" },
    "contacts.city": { ar: "المدينة", en: "City" },
    "contacts.consent": { ar: "الموافقة", en: "Consent" },
    "contacts.agreed": { ar: "وافق", en: "Agreed" },
    "contacts.notMarked": { ar: "غير محددة", en: "Not recorded" },
    "contacts.optedOut": { ar: "ألغى الاشتراك", en: "Opted out" },
    "contacts.selected": { ar: "{n} محدد", en: "{n} selected" },
    "contacts.selectShown": { ar: "تحديد الظاهر", en: "Select shown" },
    "contacts.clearSel": { ar: "إلغاء التحديد", en: "Clear selection" },
    "contacts.markAgreed": { ar: "سجّل الموافقة", en: "Record agreement" },
    "contacts.unmark": { ar: "احذف الموافقة", en: "Remove agreement" },
    "contacts.toOptout": { ar: "أضف لإلغاء الاشتراك", en: "Add to opt-out list" },
    "contacts.fromOptout": { ar: "أزل من إلغاء الاشتراك", en: "Remove from opt-out list" },
    "contacts.source": { ar: "كيف وافقوا؟", en: "How did they agree?" },
    "contacts.sourceHint": { ar: "مثال: نموذج الحجز، طلبوا في المحل، اشتركوا من الموقع", en: "For example: booking form, asked in the shop, signed up on the website" },
    "contacts.add": { ar: "إضافة جهات اتصال", en: "Add contacts" },
    "contacts.paste": { ar: "الصق الأرقام (رقم في كل سطر مع الاسم إن وجد)", en: "Paste numbers (one per line, with the name if you have it)" },
    "contacts.fromFile": { ar: "من ملف Excel أو CSV", en: "From an Excel or CSV file" },
    "contacts.theyAgreed": { ar: "هؤلاء وافقوا على استلام رسائلي", en: "These people agreed to receive my messages" },
    "contacts.added": { ar: "أُضيف {added}. مكرر {duplicates}، موجود {existing}، غير صالح {invalid}.", en: "{added} added. {duplicates} repeated, {existing} already there, {invalid} not valid." },
    "contacts.more": { ar: "عرض المزيد", en: "Show more" },
    "contacts.total": { ar: "{n} جهة اتصال", en: "{n} contacts" },
    "contacts.source.confirmed-at-send": { ar: "أكدتَ موافقتهم عند الإرسال", en: "You confirmed it when sending" },
    "optout.title": { ar: "قائمة إلغاء الاشتراك", en: "Opt-out list" },
    "optout.intro": { ar: "لا يُرسل أي شيء لهذه الأرقام أبدًا. أضف كل من يطلب إيقاف الرسائل.", en: "Nothing is ever sent to these numbers. Add everyone who asks to stop." },
    "optout.add": { ar: "أضف أرقامًا", en: "Add numbers" },
    "optout.remove": { ar: "إزالة", en: "Remove" },
    "optout.count": { ar: "{n} رقم", en: "{n} numbers" },
    "history.title": { ar: "السجل والتذكيرات", en: "History & reminders" },
    "history.reminders": { ar: "إرسالات مجدولة", en: "Scheduled sends" },
    "history.sends": { ar: "إرسالات سابقة", en: "Past sends" },
    "history.start": { ar: "ابدأ الآن", en: "Start now" },
    "history.delete": { ar: "حذف", en: "Delete" },
    "history.auto": { ar: "تلقائي", en: "Automatic" },
    "history.due": { ar: "حان موعده", en: "Due" },
    "history.waiting": { ar: "مجدول", en: "Scheduled" },
    "history.row": { ar: "{sent} أُرسلت · {failed} لم تُرسل · {skipped} تُخطيت · {optedOut} طلبوا الإيقاف", en: "{sent} sent · {failed} not sent · {skipped} skipped · {optedOut} asked to stop" },
    "mode.assisted": { ar: "بمساعدتك", en: "Assisted" },
    "mode.cloud": { ar: "Cloud API", en: "Cloud API" },
    "settings.title": { ar: "الإعدادات", en: "Settings" },
    "settings.sending": { ar: "الإرسال", en: "Sending" },
    "settings.defaultMode": { ar: "طريقة الإرسال الافتراضية", en: "Default way to send" },
    "settings.openIn": { ar: "افتح المحادثات في", en: "Open chats in" },
    "settings.openApp": { ar: "تطبيق واتساب لويندوز", en: "WhatsApp for Windows" },
    "settings.openWeb": { ar: "واتساب في المتصفح", en: "WhatsApp in the browser" },
    "settings.optoutLine": { ar: "سطر إيقاف الرسائل", en: "Opt-out line" },
    "settings.optoutLineHint": { ar: "اتركه فارغًا لاستخدام السطر الافتراضي بلغة الرسالة.", en: "Leave empty to use the default line in the message's language." },
    "settings.cloud": { ar: "WhatsApp Business Cloud API (اختياري)", en: "WhatsApp Business Cloud API (optional)" },
    "settings.cloudIntro": { ar: "للإرسال الرسمي من رقم أعمالك. تحتاج تطبيقًا في Meta for Developers مع منتج WhatsApp، ورقمًا مسجلًا، ورمز وصول دائمًا (System user token).", en: "For official sending from your business number. You need an app in Meta for Developers with the WhatsApp product, a registered number and a permanent access token (system user token)." },
    "settings.phoneId": { ar: "Phone number ID", en: "Phone number ID" },
    "settings.wabaId": { ar: "WhatsApp Business account ID (لعرض القوالب)", en: "WhatsApp Business account ID (to list templates)" },
    "settings.token": { ar: "رمز الوصول (يُحفظ مشفّرًا على هذا الجهاز)", en: "Access token (kept encrypted on this PC)" },
    "settings.tokenKeep": { ar: "اتركه فارغًا للإبقاء على الرمز المحفوظ", en: "Leave empty to keep the saved token" },
    "settings.apiVersion": { ar: "إصدار Graph API", en: "Graph API version" },
    "settings.connect": { ar: "تحقق واحفظ", en: "Check and save" },
    "settings.disconnect": { ar: "إزالة الربط", en: "Disconnect" },
    "settings.connected": { ar: "مربوط: {name} {number}", en: "Connected: {name} {number}" },
    "settings.notConnected": { ar: "غير مربوط", en: "Not connected" },
    "settings.cloudHelp": { ar: "دليل Meta للبدء", en: "Meta's getting-started guide" },
    "settings.activation": { ar: "التفعيل", en: "Activation" },
    "settings.about": { ar: "حول", en: "About" },
    "settings.version": { ar: "الإصدار {v} · نسخة متجر Microsoft", en: "Version {v} · Microsoft Store edition" },
    "settings.privacy": { ar: "سياسة الخصوصية", en: "Privacy policy" },
    "settings.terms": { ar: "الشروط", en: "Terms" },
    "settings.data": { ar: "كل بياناتك محفوظة على هذا الجهاز فقط. ياجس بلس ليس له خادم ولا يجمع بياناتك.", en: "All your data stays on this PC. Yajes Plus has no server and does not collect your data." },
    "settings.language": { ar: "اللغة", en: "Language" },
    "settings.updates": { ar: "التحديثات تصل من متجر Microsoft تلقائيًا.", en: "Updates come from the Microsoft Store automatically." },
    "support.title": { ar: "الموقع والدعم", en: "Website & support" },
    "support.intro": { ar: "أدلة الاستخدام والأسئلة الشائعة وطرق التواصل معنا على موقع ياجس بلس.", en: "Guides, frequently asked questions and ways to reach us on the Yajes Plus website." },
    "support.site": { ar: "افتح الموقع", en: "Open the website" },
    "support.contact": { ar: "راسلنا بالبريد", en: "Email us" },
    "support.email": { ar: "البريد:", en: "Email:" },
    "help.title": { ar: "المساعدة", en: "Help" },
    "help.steps": { ar: "خطوات الإرسال", en: "Sending, step by step" },
    "help.consent": { ar: "راسل فقط من وافق على تواصلك، وسجّل من أين جاءت موافقته. من يطلب الإيقاف يُضاف إلى قائمة إلغاء الاشتراك ولا يستلم شيئًا بعدها.", en: "Message only people who agreed to hear from you, and record where their agreement came from. Anyone who asks to stop goes on the opt-out list and gets nothing after that." },
    "help.data": { ar: "بياناتك تبقى على هذا الجهاز. إن احتجت مساعدة فنحن هنا.", en: "Your data stays on this PC. If you need a hand, we are here." }
  };
  const SUPPORT_SITE = "https://plus.yaajes.com/";
  const SUPPORT_EMAIL = "help@yaajes.com";
  function supportSite() { return (state && state.support && state.support.site) || SUPPORT_SITE; }
  function supportEmail() { return (state && state.support && state.support.email) || SUPPORT_EMAIL; }

  let lang = (document.documentElement.lang || "ar") === "en" ? "en" : "ar";
  let state = null;
  let route = "home";
  const draft = { mode: "", source: "optin", listId: "", text: "", confirm: false, message: "", addOptOutLine: true, cloudKind: "text", templateName: "", templateLanguage: "ar", templateParameters: "", title: "", preview: null, at: "", autoStart: false };
  const contactsView = { q: "", filter: "all", rows: [], total: 0, limit: 200, selected: new Set(), loading: false };
  let templates = null;
  let cloudTemplates = null;
  let optouts = null;

  function t(key, vars) {
    const entry = I18N[key];
    let text = entry ? (entry[lang] || entry.en) : key;
    if (vars) Object.keys(vars).forEach((name) => { text = text.split("{" + name + "}").join(String(vars[name])); });
    return text;
  }
  function esc(value) {
    return String(value == null ? "" : value).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  }
  function phone(value) { return `<bdi class="ltr" dir="ltr">+${esc(value)}</bdi>`; }
  function num(value) { return `<bdi dir="ltr">${esc(value)}</bdi>`; }
  // 1.0.30: the free 3-day trial of this device (state.trial from TrialClock.ForWeb): "2 days" / "يومان", the last day in hours.
  function trialLeft(trial) {
    const d = Math.max(0, trial.daysLeft | 0), h = Math.max(0, trial.hoursLeft | 0);
    if (d <= 1 && h > 0 && h < 24) {
      if (lang === "ar") return h === 1 ? "ساعة واحدة" : h === 2 ? "ساعتان" : h <= 10 ? h + " ساعات" : h + " ساعة";
      return h === 1 ? "1 hour" : h + " hours";
    }
    if (lang === "ar") return d === 1 ? "يوم واحد" : d === 2 ? "يومان" : d + " أيام";
    return d === 1 ? "1 day" : d + " days";
  }
  function trialActive() { return !!(state && !state.unlocked && state.trial && state.trial.active); }
  function trialEnded() { return !!(state && !state.unlocked && state.trial && !state.trial.active); }
  // Owner, 27 Dec 2026: nothing free after the trial. After the trial (and without a key) sending is locked; the page shows
  // "Your free trial has ended" with the contact links and the key field. Contacts, templates, history, backup stay.
  function locked() { return !!(state && !state.unlocked && (state.locked === true || trialEnded())); }
  function trialEndedCard(id) {
    return `<div class="card stack" id="${id}" data-trial="locked"><h2>${esc(t("lock.title"))}</h2>
        <p>${esc(t("lock.body"))}</p>
        <p class="muted small">${esc(t("lock.keep"))}</p>
        <div class="row"><button type="button" class="btn primary" data-do="unlock">${esc(t("allow.unlock"))}</button>
          <button type="button" class="btn" data-do="open-site">${icon("globe")}${esc(t("support.site"))}</button>
          <button type="button" class="btn" data-do="contact">${esc(t("support.contact"))}</button></div>
        <p class="muted small" dir="ltr">${esc(supportSite())} · ${esc(supportEmail())}</p></div>`;
  }

  // ----- bridge -----------------------------------------------------------------------------------------------------
  const bridge = {
    seq: 0,
    pending: new Map(),
    ok: !!(window.chrome && window.chrome.webview),
    init() {
      if (!this.ok) return;
      window.chrome.webview.addEventListener("message", (event) => this.receive(event.data));
    },
    send(type, payload, timeoutMs) {
      if (!this.ok) return Promise.reject(new Error(t("common.offline")));
      const id = "s-" + (++this.seq);
      return new Promise((resolve, reject) => {
        const timer = setTimeout(() => { this.pending.delete(id); reject(new Error(t("common.offline"))); }, timeoutMs || 60000);
        this.pending.set(id, { resolve, reject, timer });
        window.chrome.webview.postMessage({ id, type, payload: payload || {} });
      });
    },
    receive(message) {
      if (!message || typeof message !== "object") return;
      if (message.type === "bridgeResponse") {
        const item = this.pending.get(message.id);
        if (!item) return;
        clearTimeout(item.timer);
        this.pending.delete(message.id);
        if (message.ok) item.resolve(message.data || {});
        else item.reject(new Error(message.error || t("common.error")));
        return;
      }
      if (message.type === "store") { onStoreEvent(message); return; }
      if (message.type === "toast") { toast(message.message, message.kind); return; }
      if (message.type === "notice") { modal(esc(message.title || ""), `<p>${esc(message.body || "")}</p>`, [{ label: t("common.close") }]); return; }
      if (message.type === "state") { scheduleRefresh(); }
    }
  };

  let refreshTimer = 0;
  function scheduleRefresh() {
    clearTimeout(refreshTimer);
    refreshTimer = setTimeout(() => refresh(), 400);
  }
  function refresh() {
    return bridge.send("store.state", {}).then((data) => { state = data; render(); }).catch(showError);
  }
  function onStoreEvent(message) {
    if (message.kind === "session" && state) {
      state.session = message.data;
      if (route === "run" || route === "home") render(); else renderChrome();
      return;
    }
    if (message.kind === "reminder-due") toast(t("home.due", { title: (message.data && message.data.title) || t("nav.send") }));
    if (message.kind === "reminder-started") toast(t("run.cloudRunning"));
    refresh();
  }

  // ----- small ui helpers ---------------------------------------------------------------------------------------
  function toast(text, kind) {
    const host = document.getElementById("st-toasts");
    const el = document.createElement("div");
    el.className = "toast" + (kind === "error" ? " error" : "");
    el.textContent = text;
    host.appendChild(el);
    setTimeout(() => el.remove(), kind === "error" ? 7000 : 3500);
  }
  function showError(error) { toast((error && error.message) || t("common.error"), "error"); }
  function modal(titleHtml, bodyHtml, buttons) {
    const host = document.getElementById("st-modal");
    return new Promise((resolve) => {
      host.innerHTML = `<div class="modal" role="dialog" aria-modal="true"><h2>${titleHtml}</h2><div class="stack">${bodyHtml}</div><div class="row end">${(buttons || []).map((b, i) => `<button type="button" class="btn ${b.primary ? "primary" : ""}" data-modal="${i}">${esc(b.label)}</button>`).join("")}</div></div>`;
      host.querySelectorAll("[data-modal]").forEach((button) => button.addEventListener("click", () => {
        const choice = buttons[Number(button.getAttribute("data-modal"))];
        const values = {};
        host.querySelectorAll("[data-field]").forEach((field) => { values[field.getAttribute("data-field")] = field.type === "checkbox" ? field.checked : field.value; });
        host.innerHTML = "";
        resolve(choice && choice.value !== undefined ? { value: choice.value, fields: values } : null);
      }));
      const first = host.querySelector("input, textarea, .btn.primary");
      if (first) first.focus();
    });
  }
  function confirmBox(text) {
    return modal(esc(t("app.name")), `<p>${esc(text)}</p>`, [{ label: t("common.cancel") }, { label: "OK", primary: true, value: true }]).then((r) => !!(r && r.value));
  }

  const ICONS = {
    home: '<path d="M3 11l9-7 9 7v9a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"/>',
    send: '<path d="M22 2L11 13M22 2l-7 20-4-9-9-4z"/>',
    run: '<path d="M12 2v4M12 18v4M4.9 4.9l2.8 2.8M16.3 16.3l2.8 2.8M2 12h4M18 12h4"/>',
    contacts: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.9M16 3.1a4 4 0 0 1 0 7.8"/>',
    optout: '<circle cx="12" cy="12" r="9"/><path d="M5.7 5.7l12.6 12.6"/>',
    history: '<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5M12 7v5l3 2"/>',
    help: '<circle cx="12" cy="12" r="9"/><path d="M9.1 9a3 3 0 0 1 5.8 1c0 2-3 2.5-3 4.5"/><path d="M12 17.5h.01"/>',
    globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
    settings: '<circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z"/>'
  };
  function icon(name) { return `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name] || ""}</svg>`; }

  const ROUTES = ["home", "send", "run", "contacts", "optout", "history", "help", "settings"];

  // ----- chrome -----------------------------------------------------------------------------------------------------
  function applyLanguage() {
    document.documentElement.lang = lang;
    document.documentElement.dir = lang === "ar" ? "rtl" : "ltr";
    document.title = t("app.name");
    document.querySelectorAll("[data-t]").forEach((el) => { el.textContent = t(el.getAttribute("data-t")); });
    document.querySelectorAll("[data-lang]").forEach((b) => b.setAttribute("aria-pressed", String(b.getAttribute("data-lang") === lang)));
  }
  function renderChrome() {
    const nav = document.getElementById("st-nav");
    nav.innerHTML = ROUTES.map((name) => {
      let badge = "";
      if (name === "run" && state && state.session && state.session.pending > 0) badge = ` <span class="chip brand">${num(state.session.pending)}</span>`;
      return `<button type="button" data-route="${name}" ${route === name ? 'aria-current="page"' : ""}><span class="ico">${icon(name)}</span><span class="lbl">${esc(t("nav." + name))}</span>${badge}</button>`;
    }).join("");
    document.getElementById("st-title").textContent = t("nav." + route);
    const allowance = document.getElementById("st-allowance");
    if (state) {
      if (state.unlocked) allowance.innerHTML = `<div>${esc(t("allow.unlocked"))}</div>`;
      else if (trialActive()) allowance.innerHTML = `<div class="st-trial" data-trial="active">${esc(t("trial.active", { left: trialLeft(state.trial) }))}</div><button type="button" class="btn small" data-do="unlock">${esc(t("allow.unlock"))}</button>`;
      else allowance.innerHTML = `<div class="st-trial" data-trial="ended">${esc(t("allow.ended"))}</div><button type="button" class="btn small" data-do="unlock">${esc(t("allow.unlock"))}</button>`;
    }
  }

  function render() {
    applyLanguage();
    renderChrome();
    const content = document.getElementById("st-content");
    if (!state) { content.innerHTML = `<div class="st-boot"><div class="st-spin"></div></div>`; return; }
    const pages = { home: homePage, send: sendPage, run: runPage, contacts: contactsPage, optout: optoutPage, history: historyPage, help: helpPage, settings: settingsPage };
    const page = locked() && (route === "send" || route === "run") ? () => trialEndedCard("st-trial-ended") : (pages[route] || homePage);
    content.innerHTML = `<div class="st-page">${page()}</div>`;
    afterRender();
  }
  function go(name) {
    route = ROUTES.indexOf(name) >= 0 ? name : "home";
    if (location.hash !== "#" + route) history.replaceState(null, "", "#" + route);
    render();
    document.getElementById("st-content").scrollTop = 0;
  }

  // ----- home -------------------------------------------------------------------------------------------------------
  function homePage() {
    const c = state.counts || {};
    const s = state.session;
    const due = (state.reminders || []).filter((r) => r.status === "due");
    return `${locked() ? trialEndedCard("st-home-trial-ended") : ""}
      <div class="card"><h2>${esc(t("home.title"))}</h2><p class="muted">${esc(t("home.intro"))}</p>
        <div class="row"><button type="button" class="btn primary" data-route="send">${esc(t("home.start"))}</button><button type="button" class="btn" data-route="contacts">${esc(t("home.addContacts"))}</button><span style="flex:1"></span><button type="button" class="btn small" data-do="open-site" id="st-home-support">${icon("globe")}${esc(t("support.title"))}</button></div></div>
      ${s ? `<div class="note ${s.status === "running" ? "ok" : "warn"} row"><strong>${esc(t("home.current"))}:</strong> ${esc(s.title || t("mode." + s.mode))} · ${esc(t("run.progress", { done: s.total - s.pending, total: s.total }))} <button type="button" class="btn small" data-route="run">${esc(t("home.continue"))}</button></div>` : ""}
      ${due.map((r) => `<div class="note warn row">${esc(t("home.due", { title: r.title || t("nav.send") }))} <button type="button" class="btn small" data-do="reminder-start" data-id="${esc(r.id)}">${esc(t("history.start"))}</button></div>`).join("")}
      <div class="st-grid">
        <div class="card stat"><b>${num(c.contacts || 0)}</b><span>${esc(t("home.contacts"))}</span></div>
        <div class="card stat"><b>${num(c.optedIn || 0)}</b><span>${esc(t("home.agreed"))}</span></div>
        <div class="card stat"><b>${num(c.noConsent || 0)}</b><span>${esc(t("home.notMarked"))}</span></div>
        <div class="card stat"><b>${num(c.optedOut || 0)}</b><span>${esc(t("home.optedOut"))}</span></div>
      </div>
      <div class="card"><h2>${esc(t("home.how"))}</h2><ol class="steps"><li>${esc(t("home.how1"))}</li><li>${esc(t("home.how2"))}</li><li>${esc(t("home.how3"))}</li></ol></div>
      <p class="muted small">${esc(t("home.disclaimer"))}</p>`;
  }

  // ----- help and support -------------------------------------------------------------------------------------------
  function supportCard(id) {
    return `<div class="card stack" id="${id}"><h2>${esc(t("support.title"))}</h2>
        <p class="muted small">${esc(t("support.intro"))}</p>
        <div class="row"><button type="button" class="btn primary" data-do="open-site">${icon("globe")}${esc(t("support.site"))}</button>
          <button type="button" class="btn" data-do="contact">${esc(t("support.contact"))}</button>
          <span class="muted small">${esc(t("support.email"))} ${num(supportEmail())}</span></div></div>`;
  }
  function helpPage() {
    return `
      <div class="card"><h2>${esc(t("help.steps"))}</h2><ol class="steps"><li>${esc(t("home.how1"))}</li><li>${esc(t("home.how2"))}</li><li>${esc(t("home.how3"))}</li></ol></div>
      <div class="card"><p>${esc(t("help.consent"))}</p><p class="muted small">${esc(t("help.data"))}</p></div>
      ${supportCard("st-help-support")}
      <div class="card" data-trial="help"><p>${esc(t("trial.about", { days: (state.trial && state.trial.days) || 3, limit: state.freeLimit }))}</p>${trialActive() ? `<p class="muted small">${esc(t("trial.active", { left: trialLeft(state.trial) }))}</p>` : trialEnded() ? `<p class="muted small">${esc(t("trial.ended", { days: state.trial.days, limit: state.freeLimit }))}</p>` : ""}</div>
      <p class="muted small">${esc(t("home.disclaimer"))}</p>`;
  }

  // ----- new message ------------------------------------------------------------------------------------------------
  function sendPage() {
    const mode = draft.mode || state.settings.mode || "assisted";
    const cloud = state.cloud || {};
    const lists = state.lists || [];
    const seg = (name, value, label) => `<button type="button" data-set="${name}" data-value="${esc(value)}" aria-pressed="${String(draft[name] === value || (name === "mode" && mode === value))}">${esc(label)}</button>`;
    const p = draft.preview;
    const remaining = state.remaining;
    return `
      <div class="st-two">
        <div class="stack">
          <div class="card stack">
            <h2>${esc(t("send.how"))}</h2>
            <div class="seg">${seg("mode", "assisted", t("send.assisted"))}${seg("mode", "cloud", t("send.cloud"))}</div>
            <p class="muted small">${esc(mode === "cloud" ? t("send.cloudHint") : t("send.assistedHint"))}</p>
            ${mode === "cloud" && !cloud.configured ? `<div class="note warn row">${esc(t("send.cloudMissing"))} <button type="button" class="btn small" data-route="settings">${esc(t("nav.settings"))}</button></div>` : ""}
          </div>
          <div class="card stack">
            <h2>${esc(t("send.who"))}</h2>
            <div class="seg">${seg("source", "optin", t("send.who.optin"))}${seg("source", "contacts", t("send.who.contacts"))}${seg("source", "list", t("send.who.list"))}${seg("source", "paste", t("send.who.paste"))}</div>
            ${draft.source === "list" ? `<label class="field">${esc(t("send.pickList"))}<select data-bind="listId"><option value="">—</option>${lists.map((l) => `<option value="${esc(l.id)}" ${draft.listId === l.id ? "selected" : ""}>${esc(l.name)}${l.smart ? " (" + esc(t("send.smart")) + ")" : " (" + l.count + ")"}</option>`).join("")}</select></label>` : ""}
            ${draft.source === "paste" ? `<label class="field">${esc(t("send.pasteHere"))}<textarea data-bind="text" dir="auto">${esc(draft.text)}</textarea></label>` : ""}
            ${draft.source !== "optin" ? `<label class="check"><input type="checkbox" data-bind="confirm" ${draft.confirm ? "checked" : ""}><span>${esc(t("send.confirm"))}<br><small class="muted">${esc(t("send.confirmHint"))}</small></span></label>` : ""}
          </div>
          <div class="card stack">
            <h2>${esc(t("send.message"))}</h2>
            ${mode === "cloud" ? `<div class="seg">${seg("cloudKind", "text", t("send.kind.text"))}${seg("cloudKind", "template", t("send.kind.template"))}</div>` : ""}
            ${mode === "cloud" && draft.cloudKind === "template" ? templateFields() : messageFields()}
          </div>
        </div>
        <div class="stack">
          <div class="card stack">
            <h2>${esc(t("send.preview"))}</h2>
            <button type="button" class="btn" data-do="preview">${esc(t("send.check"))}</button>
            ${p ? `<p class="small">${esc(t("send.counts", { send: p.send, optedOut: p.optedOut, noConsent: p.noConsent, invalid: p.invalid, duplicates: p.duplicates }))}</p>
              ${draft.source !== "optin" && !draft.confirm && p.withConfirmation > p.send ? `<p class="small muted">${esc(t("send.withConfirm", { n: p.withConfirmation }))}</p>` : ""}
              ${p.preview ? `<div class="bubble" dir="auto">${esc(p.preview)}</div>` : ""}
              ${remaining >= 0 && p.send > remaining ? `<div class="note warn">${esc(t("send.overLimit", { n: remaining }))}</div>` : ""}` : ""}
            <label class="field">${esc(t("send.titleField"))}<input type="text" data-bind="title" value="${esc(draft.title)}" maxlength="80"></label>
            <button type="button" class="btn primary" data-do="start">${esc(t("send.start"))}</button>
          </div>
          <div class="card stack">
            <h2>${esc(t("send.schedule"))}</h2>
            <label class="field">${esc(t("send.when"))}<input type="datetime-local" data-bind="at" value="${esc(draft.at)}"></label>
            ${mode === "cloud" ? `<label class="check"><input type="checkbox" data-bind="autoStart" ${draft.autoStart ? "checked" : ""}><span>${esc(t("send.autoStart"))}</span></label>` : `<p class="muted small">${esc(t("send.scheduleHint"))}</p>`}
            <button type="button" class="btn" data-do="schedule">${esc(t("send.schedule"))}</button>
          </div>
        </div>
      </div>`;
  }
  function messageFields() {
    const list = templates ? templates.customs.concat(templates.builtins) : [];
    return `
      <div class="row"><select data-do-change="use-template" aria-label="${esc(t("send.template"))}"><option value="">${esc(t("send.templatePick"))}</option>${list.map((tpl) => `<option value="${esc(tpl.id)}">${esc(tpl.name)}</option>`).join("")}</select>
        <button type="button" class="btn small" data-do="save-template">${esc(t("send.saveTemplate"))}</button></div>
      <label class="field"><textarea data-bind="message" dir="auto" maxlength="4096">${esc(draft.message)}</textarea><small>${esc(t("send.messageHint"))}</small></label>
      <label class="check"><input type="checkbox" data-bind="addOptOutLine" ${draft.addOptOutLine ? "checked" : ""}><span>${esc(t("send.optout"))}<br><small class="muted" dir="auto">${esc(state.settings.optOutLine || (/[\u0600-\u06FF]/.test(draft.message) || (!draft.message && lang === "ar") ? state.settings.defaultOptOutAr : state.settings.defaultOptOutEn))}</small></span></label>`;
  }
  function templateFields() {
    return `
      <div class="row"><button type="button" class="btn small" data-do="load-cloud-templates">${esc(t("send.tplLoad"))}</button></div>
      ${cloudTemplates ? `<div class="scroll"><table class="t"><tbody>${cloudTemplates.map((tpl, i) => `<tr><td><strong>${esc(tpl.name)}</strong> <span class="chip">${esc(tpl.language)}</span> <span class="chip ${tpl.status === "APPROVED" ? "ok" : "warn"}">${esc(tpl.status)}</span><div class="small muted" dir="auto">${esc(tpl.body)}</div></td><td><button type="button" class="btn small" data-do="pick-cloud-template" data-index="${i}">OK</button></td></tr>`).join("")}</tbody></table></div>` : ""}
      <label class="field">${esc(t("send.tplName"))}<input type="text" data-bind="templateName" value="${esc(draft.templateName)}" dir="ltr"></label>
      <label class="field">${esc(t("send.tplLang"))}<input type="text" data-bind="templateLanguage" value="${esc(draft.templateLanguage)}" dir="ltr" maxlength="10"></label>
      <label class="field">${esc(t("send.tplParams"))}<input type="text" data-bind="templateParameters" value="${esc(draft.templateParameters)}" dir="auto"><small>${esc(t("send.tplParamsHint"))}</small></label>
      <div class="note">${esc(t("send.tplOptout"))}</div>`;
  }
  function draftPayload() {
    const mode = draft.mode || state.settings.mode || "assisted";
    return {
      mode,
      audience: { source: draft.source, listId: draft.listId, text: draft.text },
      confirm: draft.source !== "optin" && !!draft.confirm,
      message: draft.message,
      addOptOutLine: !!draft.addOptOutLine,
      cloudKind: draft.cloudKind,
      templateName: draft.templateName,
      templateLanguage: draft.templateLanguage,
      templateParameters: draft.templateParameters,
      title: draft.title
    };
  }

  // ----- current send -----------------------------------------------------------------------------------------------
  function statusChip(status) {
    const kind = { sent: "ok", failed: "err", optout: "warn", skipped: "", pending: "", opened: "brand" }[status] || "";
    return `<span class="chip ${kind}">${esc(t("run." + status))}</span>`;
  }
  function runPage() {
    const s = state.session;
    if (!s) return `<div class="card empty">${esc(t("run.none"))}<div class="row" style="justify-content:center;margin-top:10px"><button type="button" class="btn primary" data-route="send">${esc(t("home.start"))}</button></div></div>`;
    const done = s.total - s.pending;
    const pct = Math.round(100 * done / Math.max(1, s.total));
    const current = s.current;
    const finished = s.status === "finished" || s.status === "stopped";
    const openWeb = state.settings.openIn === "web";
    let main = "";
    if (finished) main = `<div class="note ok">${esc(t("run.finished"))}</div>`;
    else if (s.mode === "assisted" && current) {
      main = `<div class="card stack">
        <div class="person">${esc(current.name || "—")} ${phone(current.phone)}</div>
        <div class="bubble" dir="auto">${esc(current.message)}</div>
        <p class="muted small">${esc(t("run.assistedHelp"))}</p>
        <div class="row">
          <button type="button" class="btn primary" data-do="open">${esc(openWeb ? t("run.openWeb") : t("run.open"))}</button>
          <button type="button" class="btn" data-do="mark" data-status="sent">${esc(t("run.markSent"))}</button>
          <button type="button" class="btn" data-do="mark" data-status="skipped">${esc(t("run.skip"))}</button>
          <button type="button" class="btn danger" data-do="mark" data-status="optout">${esc(t("run.stopReq"))}</button>
        </div></div>`;
    } else if (s.mode === "cloud") {
      main = `<div class="card stack">${s.status === "running" ? `<p>${esc(t("run.cloudRunning"))}</p>` : ""}${s.problem ? `<div class="note err">${esc(s.problem)}</div>` : ""}
        ${s.status !== "running" ? `<div class="row"><button type="button" class="btn primary" data-do="resume">${esc(t("run.resume"))}</button></div>` : ""}</div>`;
    }
    if (s.mode === "assisted" && s.problem && !finished) main = `<div class="note warn">${esc(s.problem)}</div>` + main;
    return `
      <div class="card stack">
        <div class="row" style="justify-content:space-between"><h2>${esc(s.title || t("mode." + s.mode))} <span class="chip">${esc(t("mode." + s.mode))}</span> <span class="chip ${s.status === "running" ? "ok" : "warn"}">${esc(t("run.status." + s.status))}</span></h2>
          <div class="row">${finished ? `<button type="button" class="btn" data-do="close-run">${esc(t("run.closeDone"))}</button>` : `<button type="button" class="btn danger" data-do="stop-run">${esc(t("run.stop"))}</button>`}</div></div>
        <div class="progress"><i style="width:${pct}%"></i></div>
        <div class="row small"><span>${esc(t("run.progress", { done, total: s.total }))}</span> · <span>${esc(t("run.sent"))}: ${num(s.sent)}</span> · <span>${esc(t("run.failed"))}: ${num(s.failed)}</span> · <span>${esc(t("run.skipped"))}: ${num(s.skipped)}</span> · <span>${esc(t("run.optout"))}: ${num(s.optedOut)}</span></div>
      </div>
      ${main}
      <div class="card"><div class="scroll"><table class="t"><thead><tr><th>#</th><th>${esc(t("contacts.name"))}</th><th>${esc(t("contacts.phone"))}</th><th></th><th></th></tr></thead><tbody>
        ${(s.items || []).map((item) => `<tr ${item.i === s.index && !finished ? 'style="background:var(--brand-soft)"' : ""}><td>${num(item.i + 1)}</td><td dir="auto">${esc(item.name)}</td><td>${phone(item.phone)}</td><td>${statusChip(item.status)}</td><td class="small muted">${esc(item.detail || "")}${s.mode === "assisted" && !finished && item.status !== "sent" && item.status !== "optout" ? ` <button type="button" class="btn small" data-do="goto" data-index="${item.i}">${esc(t("run.open"))}</button>` : ""}</td></tr>`).join("")}
      </tbody></table></div></div>`;
  }

  // ----- contacts and consent -------------------------------------------------------------------------------------
  function consentCell(row) {
    if (row.optOut) return `<span class="chip err">${esc(t("contacts.optedOut"))}</span>`;
    if (row.optIn) {
      const known = I18N["contacts.source." + row.source];
      return `<span class="chip ok">${esc(t("contacts.agreed"))}</span> <span class="small muted" dir="auto">${esc(known ? t("contacts.source." + row.source) : row.source)}</span>`;
    }
    return `<span class="chip">${esc(t("contacts.notMarked"))}</span>`;
  }
  function contactsPage() {
    const v = contactsView;
    const chip = (name) => `<button type="button" data-filter="${name}" aria-pressed="${String(v.filter === name)}">${esc(t("contacts.filter." + name))}</button>`;
    const sel = v.selected.size;
    return `
      <div class="card stack">
        <div class="row"><input type="search" id="st-q" placeholder="${esc(t("common.search"))}" value="${esc(v.q)}" style="max-width:320px"><div class="seg">${chip("all")}${chip("optin")}${chip("nooptin")}${chip("optout")}</div>
          <span class="muted small">${esc(t("contacts.total", { n: v.total }))}</span><span style="flex:1"></span><button type="button" class="btn primary" data-do="add-contacts">${esc(t("contacts.add"))}</button></div>
        <div class="row small"><button type="button" class="btn small" data-do="select-shown">${esc(t("contacts.selectShown"))}</button><button type="button" class="btn small" data-do="clear-sel" ${sel ? "" : "disabled"}>${esc(t("contacts.clearSel"))}</button><span>${esc(t("contacts.selected", { n: sel }))}</span>
          <button type="button" class="btn small" data-do="mark-agreed" ${sel ? "" : "disabled"}>${esc(t("contacts.markAgreed"))}</button>
          <button type="button" class="btn small" data-do="unmark" ${sel ? "" : "disabled"}>${esc(t("contacts.unmark"))}</button>
          <button type="button" class="btn small danger" data-do="to-optout" ${sel ? "" : "disabled"}>${esc(t("contacts.toOptout"))}</button>
          <button type="button" class="btn small" data-do="from-optout" ${sel ? "" : "disabled"}>${esc(t("contacts.fromOptout"))}</button></div>
        <div class="scroll"><table class="t"><thead><tr><th></th><th>${esc(t("contacts.name"))}</th><th>${esc(t("contacts.phone"))}</th><th>${esc(t("contacts.city"))}</th><th>${esc(t("contacts.consent"))}</th></tr></thead><tbody>
          ${v.loading && !v.rows.length ? `<tr><td colspan="5" class="empty">${esc(t("common.loading"))}</td></tr>` : ""}
          ${!v.loading && !v.rows.length ? `<tr><td colspan="5" class="empty">${esc(t("common.none"))}</td></tr>` : ""}
          ${v.rows.map((row) => `<tr><td><input type="checkbox" data-pick="${esc(row.phone)}" ${v.selected.has(row.phone) ? "checked" : ""} aria-label="${esc(row.name || row.phone)}"></td><td dir="auto">${esc(row.name)}</td><td>${phone(row.phone)}</td><td dir="auto">${esc(row.city)}</td><td>${consentCell(row)}</td></tr>`).join("")}
        </tbody></table></div>
        ${v.rows.length < v.total ? `<div class="row"><button type="button" class="btn small" data-do="more">${esc(t("contacts.more"))}</button></div>` : ""}
      </div>`;
  }
  function loadContacts(reset) {
    const v = contactsView;
    if (reset) v.rows = [];
    v.loading = true;
    return bridge.send("store.contacts", { q: v.q, filter: v.filter, offset: v.rows.length, limit: v.limit }).then((data) => {
      v.rows = v.rows.concat(data.rows || []);
      v.total = data.total || 0;
      v.loading = false;
      if (route === "contacts") render();
    }).catch((error) => { v.loading = false; showError(error); });
  }

  // ----- opt-out list -----------------------------------------------------------------------------------------------
  function optoutPage() {
    const list = optouts || [];
    return `
      <div class="card stack"><p class="muted">${esc(t("optout.intro"))}</p>
        <div class="row"><button type="button" class="btn primary" data-do="optout-add">${esc(t("optout.add"))}</button><span class="muted small">${esc(t("optout.count", { n: list.length }))}</span></div>
        <div class="scroll"><table class="t"><tbody>${list.length ? list.map((p) => `<tr><td>${phone(p)}</td><td style="text-align:end"><button type="button" class="btn small" data-do="optout-remove" data-phone="${esc(p)}">${esc(t("optout.remove"))}</button></td></tr>`).join("") : `<tr><td class="empty">${esc(optouts ? t("common.none") : t("common.loading"))}</td></tr>`}</tbody></table></div>
      </div>`;
  }
  function loadOptouts() {
    return bridge.send("store.optout.list", {}).then((data) => { optouts = data.phones || []; if (route === "optout") render(); }).catch(showError);
  }

  // ----- history and reminders --------------------------------------------------------------------------------------
  function localTime(iso) {
    if (!iso) return "";
    const d = new Date(iso);
    return isNaN(d) ? iso : d.toLocaleString(lang === "ar" ? "ar-SA-u-nu-latn" : "en-GB", { dateStyle: "medium", timeStyle: "short" });
  }
  function historyPage() {
    const reminders = state.reminders || [];
    const history = state.history || [];
    return `
      <div class="card"><h2>${esc(t("history.reminders"))}</h2>
        ${reminders.length ? `<table class="t"><tbody>${reminders.map((r) => `<tr><td dir="auto">${esc(r.title || t("nav.send"))}</td><td>${num(localTime(r.at))}</td><td><span class="chip">${esc(t("mode." + r.mode))}</span> ${r.autoStart ? `<span class="chip brand">${esc(t("history.auto"))}</span>` : ""} <span class="chip ${r.status === "due" ? "warn" : ""}">${esc(t(r.status === "due" ? "history.due" : "history.waiting"))}</span></td><td style="text-align:end"><button type="button" class="btn small" data-do="reminder-start" data-id="${esc(r.id)}">${esc(t("history.start"))}</button> <button type="button" class="btn small danger" data-do="reminder-delete" data-id="${esc(r.id)}">${esc(t("history.delete"))}</button></td></tr>`).join("")}</tbody></table>` : `<p class="muted">${esc(t("common.none"))}</p>`}
      </div>
      <div class="card"><h2>${esc(t("history.sends"))}</h2>
        ${history.length ? `<table class="t"><tbody>${history.map((h) => `<tr><td dir="auto">${esc(h.title || t("mode." + h.mode))}</td><td>${num(localTime(h.created))}</td><td><span class="chip">${esc(t("mode." + h.mode))}</span> <span class="chip">${esc(t("run.status." + h.status))}</span></td><td class="small">${esc(t("history.row", { sent: h.sent, failed: h.failed, skipped: h.skipped, optedOut: h.optedOut }))}</td></tr>`).join("")}</tbody></table>` : `<p class="muted">${esc(t("common.none"))}</p>`}
      </div>`;
  }

  // ----- settings ---------------------------------------------------------------------------------------------------
  function settingsPage() {
    const s = state.settings;
    const c = state.cloud || {};
    const links = state.links || {};
    const pressed = (a, b) => String(a === b);
    return `
      <div class="card stack"><h2>${esc(t("settings.sending"))}</h2>
        <div class="field"><span>${esc(t("settings.defaultMode"))}</span><div class="seg"><button type="button" data-setting="mode" data-value="assisted" aria-pressed="${pressed(s.mode, "assisted")}">${esc(t("send.assisted"))}</button><button type="button" data-setting="mode" data-value="cloud" aria-pressed="${pressed(s.mode, "cloud")}">${esc(t("send.cloud"))}</button></div></div>
        <div class="field"><span>${esc(t("settings.openIn"))}</span><div class="seg"><button type="button" data-setting="openIn" data-value="app" aria-pressed="${pressed(s.openIn, "app")}">${esc(t("settings.openApp"))}</button><button type="button" data-setting="openIn" data-value="web" aria-pressed="${pressed(s.openIn, "web")}">${esc(t("settings.openWeb"))}</button></div></div>
        <label class="check"><input type="checkbox" id="st-optout-default" ${s.addOptOutLine ? "checked" : ""}><span>${esc(t("send.optout"))}</span></label>
        <label class="field">${esc(t("settings.optoutLine"))}<input type="text" id="st-optout-line" value="${esc(s.optOutLine)}" maxlength="200" dir="auto" placeholder="${esc(lang === "ar" ? s.defaultOptOutAr : s.defaultOptOutEn)}"><small>${esc(t("settings.optoutLineHint"))}</small></label>
        <div class="row"><button type="button" class="btn" data-do="save-sending">${esc(t("common.save"))}</button></div>
      </div>
      <div class="card stack"><h2>${esc(t("settings.cloud"))}</h2>
        <p class="muted small">${esc(t("settings.cloudIntro"))} <a href="https://developers.facebook.com/docs/whatsapp/cloud-api/get-started" target="_blank" rel="noopener">${esc(t("settings.cloudHelp"))}</a></p>
        <div class="note ${c.configured ? "ok" : ""}">${c.configured ? esc(t("settings.connected", { name: c.verifiedName || "", number: c.displayNumber || "" })) : esc(t("settings.notConnected"))}</div>
        <label class="field">${esc(t("settings.phoneId"))}<input type="text" id="st-cloud-phone" value="${esc(c.phoneNumberId || "")}" dir="ltr" inputmode="numeric"></label>
        <label class="field">${esc(t("settings.wabaId"))}<input type="text" id="st-cloud-waba" value="${esc(c.businessAccountId || "")}" dir="ltr" inputmode="numeric"></label>
        <label class="field">${esc(t("settings.token"))}<input type="password" id="st-cloud-token" value="" dir="ltr" autocomplete="off" placeholder="${esc(c.hasToken ? t("settings.tokenKeep") : "")}"></label>
        <label class="field">${esc(t("settings.apiVersion"))}<input type="text" id="st-cloud-version" value="${esc(c.apiVersion || "v27.0")}" dir="ltr" maxlength="8" style="max-width:120px"></label>
        <div class="row"><button type="button" class="btn primary" data-do="cloud-save">${esc(t("settings.connect"))}</button>${c.configured || c.hasToken ? `<button type="button" class="btn danger" data-do="cloud-clear">${esc(t("settings.disconnect"))}</button>` : ""}</div>
      </div>
      <div class="card stack"><h2>${esc(t("settings.activation"))}</h2>
        <p>${esc(state.unlocked ? t("allow.unlocked") : trialActive() ? t("trial.active", { left: trialLeft(state.trial) }) : trialEnded() ? t("trial.ended", { days: state.trial.days, limit: state.freeLimit }) : t("trial.about", { days: (state.trial && state.trial.days) || 3 }))}</p>
        ${state.unlocked ? "" : `<p class="muted small" data-trial="about">${esc(t("trial.about", { days: (state.trial && state.trial.days) || 3, limit: state.freeLimit }))}</p>`}
        ${state.unlocked ? "" : `<div class="row"><button type="button" class="btn" data-do="unlock">${esc(t("allow.unlock"))}</button></div>`}
      </div>
      <div class="card stack"><h2>${esc(t("settings.about"))}</h2>
        <p>${esc(t("settings.version", { v: state.version }))}</p>
        <p class="muted small">${esc(t("settings.data"))} ${esc(t("settings.updates"))}</p>
        <p class="muted small">${esc(t("home.disclaimer"))}</p>
        <div class="row"><a href="${esc(lang === "ar" ? state.privacyAr : state.privacyEn)}" target="_blank" rel="noopener">${esc(t("settings.privacy"))}</a> · <a href="${esc(lang === "ar" ? links.termsAr : links.termsEn)}" target="_blank" rel="noopener">${esc(t("settings.terms"))}</a></div>
      </div>
      ${supportCard("st-settings-support")}`;
  }

  // ----- after render: bind inputs ----------------------------------------------------------------------------------
  function afterRender() {
    document.querySelectorAll("[data-bind]").forEach((el) => {
      const name = el.getAttribute("data-bind");
      const update = () => { draft[name] = el.type === "checkbox" ? el.checked : el.value; if (name === "source" || name === "confirm" || name === "listId") draft.preview = null; };
      el.addEventListener(el.type === "checkbox" || el.tagName === "SELECT" ? "change" : "input", update);
      if (name === "confirm") el.addEventListener("change", () => render());
    });
    const q = document.getElementById("st-q");
    if (q) {
      let timer = 0;
      q.addEventListener("input", () => { clearTimeout(timer); timer = setTimeout(() => { contactsView.q = q.value; loadContacts(true); }, 300); });
    }
    const pick = document.querySelector("[data-do-change='use-template']");
    if (pick) pick.addEventListener("change", () => {
      const list = templates ? templates.customs.concat(templates.builtins) : [];
      const found = list.find((tpl) => tpl.id === pick.value);
      if (found) { draft.message = found.text || ""; draft.preview = null; render(); }
    });
    if (route === "send" && !templates) bridge.send("templates.state", {}).then((data) => { templates = { customs: data.customs || [], builtins: data.builtins || [] }; if (route === "send") render(); }).catch(() => { templates = { customs: [], builtins: [] }; });
  }

  // ----- actions ------------------------------------------------------------------------------------------------------
  function selectedPhones() { return Array.from(contactsView.selected); }
  function afterChange(message) {
    if (message) toast(message);
    contactsView.selected.clear();
    loadContacts(true);
    refresh();
  }
  function askSource() {
    return modal(esc(t("contacts.markAgreed")), `<label class="field">${esc(t("contacts.source"))}<input type="text" data-field="source" maxlength="120" dir="auto" placeholder="${esc(t("contacts.sourceHint"))}"></label>`,
      [{ label: t("common.cancel") }, { label: t("common.save"), primary: true, value: true }]).then((r) => (r && r.value ? String(r.fields.source || "").trim() : null));
  }
  const ACTIONS = {
    unlock() { return bridge.send("store.unlock", {}); },
    "open-site"() { return bridge.send("store.open-link", { url: supportSite() }); },
    contact() { return bridge.send("store.open-link", { url: "mailto:" + supportEmail() }); },
    preview() {
      return bridge.send("store.preview", draftPayload()).then((data) => { draft.preview = data; render(); });
    },
    start() {
      return bridge.send("store.session.start", draftPayload()).then((data) => {
        draft.preview = null;
        state.session = data.session;
        go("run");
        refresh();
      });
    },
    schedule() {
      if (!draft.at) { toast(t("send.when"), "error"); return null; }
      return bridge.send("store.reminder.save", { at: draft.at, title: draft.title, autoStart: !!draft.autoStart, draft: draftPayload() }).then(() => { toast(t("send.scheduled")); draft.at = ""; refresh(); });
    },
    "save-template"() {
      if (!draft.message.trim()) { toast(t("send.message"), "error"); return null; }
      return modal(esc(t("send.saveTemplate")), `<label class="field">${esc(t("send.templateName"))}<input type="text" data-field="name" maxlength="80" dir="auto"></label>`, [{ label: t("common.cancel") }, { label: t("common.save"), primary: true, value: true }]).then((r) => {
        if (!r || !r.value) return null;
        return bridge.send("templates.save", { name: r.fields.name, text: draft.message, category: "greetings", lang }).then(() => { templates = null; toast(t("common.saved")); render(); });
      });
    },
    "load-cloud-templates"() {
      return bridge.send("store.cloud.templates", {}, 60000).then((data) => { cloudTemplates = data.templates || []; render(); });
    },
    "pick-cloud-template"(el) {
      const tpl = (cloudTemplates || [])[Number(el.getAttribute("data-index"))];
      if (!tpl) return null;
      draft.templateName = tpl.name; draft.templateLanguage = tpl.language || draft.templateLanguage;
      if (tpl.variables > 0 && !draft.templateParameters) draft.templateParameters = ["[NAME]"].concat(Array(Math.max(0, tpl.variables - 1)).fill("-")).join(", ");
      render();
      return null;
    },
    open(el) {
      const s = state.session;
      return bridge.send("store.session.open", { index: s ? s.index : 0 }).then((data) => { state.session = data.session; render(); });
    },
    goto(el) {
      return bridge.send("store.session.open", { index: Number(el.getAttribute("data-index")) }).then((data) => { state.session = data.session; render(); });
    },
    mark(el) {
      const s = state.session;
      return bridge.send("store.session.mark", { index: s.index, status: el.getAttribute("data-status") }).then((data) => { state.session = data.session; render(); refresh(); });
    },
    resume() { return bridge.send("store.session.resume", {}).then((data) => { state.session = data.session; render(); }); },
    "stop-run"() {
      return confirmBox(t("run.stopConfirm")).then((yes) => yes ? bridge.send("store.session.stop", {}).then(() => refresh()) : null);
    },
    "close-run"() { return bridge.send("store.session.close", {}).then(() => refresh()); },
    "add-contacts"() {
      return modal(esc(t("contacts.add")), `
        <div class="row"><button type="button" class="btn small" id="st-from-file">${esc(t("contacts.fromFile"))}</button></div>
        <label class="field">${esc(t("contacts.paste"))}<textarea data-field="text" id="st-add-text" dir="auto"></textarea></label>
        <label class="check"><input type="checkbox" data-field="optIn"><span>${esc(t("contacts.theyAgreed"))}</span></label>
        <label class="field">${esc(t("contacts.source"))}<input type="text" data-field="source" maxlength="120" dir="auto" placeholder="${esc(t("contacts.sourceHint"))}"></label>`,
        [{ label: t("common.cancel") }, { label: t("common.save"), primary: true, value: true }]).then((r) => {
        if (!r || !r.value) return null;
        return bridge.send("store.contacts.add", { text: r.fields.text, optIn: !!r.fields.optIn, source: r.fields.source }).then((data) => afterChange(t("contacts.added", { added: data.added || 0, duplicates: data.duplicates || 0, existing: data.existing || 0, invalid: data.invalid || 0 })));
      });
    },
    "select-shown"() { contactsView.rows.forEach((row) => contactsView.selected.add(row.phone)); render(); return null; },
    "clear-sel"() { contactsView.selected.clear(); render(); return null; },
    "mark-agreed"() {
      return askSource().then((source) => source === null ? null : bridge.send("store.consent.set", { phones: selectedPhones(), optIn: true, source }).then(() => afterChange(t("common.saved"))));
    },
    unmark() { return bridge.send("store.consent.set", { phones: selectedPhones(), optIn: false }).then(() => afterChange(t("common.saved"))); },
    "to-optout"() { return bridge.send("store.optout.set", { phones: selectedPhones(), optOut: true }).then(() => { optouts = null; afterChange(t("common.saved")); }); },
    "from-optout"() { return bridge.send("store.optout.set", { phones: selectedPhones(), optOut: false }).then(() => { optouts = null; afterChange(t("common.saved")); }); },
    more() { return loadContacts(false); },
    "optout-add"() {
      return modal(esc(t("optout.add")), `<label class="field">${esc(t("contacts.paste"))}<textarea data-field="text" dir="auto"></textarea></label>`, [{ label: t("common.cancel") }, { label: t("common.save"), primary: true, value: true }]).then((r) => {
        if (!r || !r.value) return null;
        return bridge.send("store.optout.add", { text: r.fields.text }).then(() => { toast(t("common.saved")); loadOptouts(); refresh(); });
      });
    },
    "optout-remove"(el) {
      return bridge.send("store.optout.set", { phones: [el.getAttribute("data-phone")], optOut: false }).then(() => { loadOptouts(); refresh(); });
    },
    "reminder-start"(el) {
      return bridge.send("store.reminder.start", { id: el.getAttribute("data-id") }).then((data) => { state.session = data.session; go("run"); refresh(); });
    },
    "reminder-delete"(el) { return bridge.send("store.reminder.delete", { id: el.getAttribute("data-id") }).then(() => refresh()); },
    "save-sending"() {
      return bridge.send("store.settings.save", { addOptOutLine: document.getElementById("st-optout-default").checked, optOutLine: document.getElementById("st-optout-line").value }).then(() => { toast(t("common.saved")); refresh(); });
    },
    "cloud-save"() {
      return bridge.send("store.cloud.save", {
        phoneNumberId: document.getElementById("st-cloud-phone").value,
        businessAccountId: document.getElementById("st-cloud-waba").value,
        token: document.getElementById("st-cloud-token").value,
        apiVersion: document.getElementById("st-cloud-version").value
      }, 60000).then((data) => { toast(t("settings.connected", { name: data.verifiedName || "", number: data.displayNumber || "" })); refresh(); });
    },
    "cloud-clear"() { return bridge.send("store.cloud.clear", {}).then(() => refresh()); }
  };

  document.addEventListener("click", (event) => {
    const routeEl = event.target.closest("[data-route]");
    if (routeEl) { event.preventDefault(); go(routeEl.getAttribute("data-route")); return; }
    const win = event.target.closest("[data-win]");
    if (win) { bridge.send(win.getAttribute("data-win") === "window-close" ? "window-close" : win.getAttribute("data-win") === "window-minimize" ? "window-minimize" : "window-toggle-maximize", {}).catch(() => {}); return; }
    const langEl = event.target.closest("[data-lang]");
    if (langEl) {
      const next = langEl.getAttribute("data-lang") === "en" ? "en" : "ar";
      if (next !== lang) bridge.send("set-language", { language: next }).catch(() => {}).then(() => { lang = next; render(); });
      return;
    }
    const set = event.target.closest("[data-set]");
    if (set) { draft[set.getAttribute("data-set")] = set.getAttribute("data-value"); draft.preview = null; render(); return; }
    const setting = event.target.closest("[data-setting]");
    if (setting) {
      const payload = {}; payload[setting.getAttribute("data-setting")] = setting.getAttribute("data-value");
      if (setting.getAttribute("data-setting") === "mode") draft.mode = "";
      bridge.send("store.settings.save", payload).then(() => refresh()).catch(showError);
      return;
    }
    const filter = event.target.closest("[data-filter]");
    if (filter) { contactsView.filter = filter.getAttribute("data-filter"); contactsView.selected.clear(); loadContacts(true); render(); return; }
    const pickBox = event.target.closest("[data-pick]");
    if (pickBox) {
      const key = pickBox.getAttribute("data-pick");
      if (pickBox.checked) contactsView.selected.add(key); else contactsView.selected.delete(key);
      render();
      return;
    }
    const action = event.target.closest("[data-do]");
    if (action && ACTIONS[action.getAttribute("data-do")]) {
      if (action.disabled) return;
      action.disabled = true;
      Promise.resolve().then(() => ACTIONS[action.getAttribute("data-do")](action)).catch(showError).then(() => { action.disabled = false; });
    }
  });
  document.addEventListener("click", (event) => {
    if (event.target && event.target.id === "st-from-file") {
      bridge.send("numbers.file", {}, 120000).then((data) => {
        if (!data || data.cancelled) return;
        const box = document.getElementById("st-add-text");
        if (box) box.value = (box.value ? box.value + "\n" : "") + (data.text || "");
      }).catch(showError);
    }
  });
  window.addEventListener("hashchange", () => { const name = (location.hash || "").replace(/^#/, ""); if (name !== route && ROUTES.indexOf(name) >= 0) go(name); });

  const originalGo = go;
  go = function (name) {
    originalGo(name);
    if (route === "contacts") loadContacts(true);
    if (route === "optout") loadOptouts();
    if (route === "run" || route === "history" || route === "home") refresh();
  };

  // ----- boot -------------------------------------------------------------------------------------------------------
  bridge.init();
  applyLanguage();
  if (!bridge.ok) {
    document.getElementById("st-content").innerHTML = `<div class="st-boot"><p>${esc(t("common.offline"))}</p></div>`;
    return;
  }
  bridge.send("ready", { lang: document.documentElement.lang, dir: document.documentElement.dir }).then((data) => {
    state = (data && data.state) || data;
    lang = state && state.language === "en" ? "en" : "ar";
    const initial = (location.hash || "").replace(/^#/, "");
    route = ROUTES.indexOf(initial) >= 0 ? initial : (state && state.session && state.session.status !== "finished" ? "run" : "home");
    draft.addOptOutLine = !!(state && state.settings && state.settings.addOptOutLine);
    render();
    if (route === "contacts") loadContacts(true);
    if (route === "optout") loadOptouts();
  }).catch((error) => {
    document.getElementById("st-content").innerHTML = `<div class="st-boot"><p>${esc((error && error.message) || t("common.error"))}</p></div>`;
  });
})();
