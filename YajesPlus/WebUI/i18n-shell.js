/* Shell team strings (1.0.12): search, guides ("Guide" / "شرح"), fix buttons. Merged into i18n.js dictionaries. */
(function () {
  "use strict";
  var I = window.YAJES && window.YAJES.i18n;
  if (!I || typeof I.add !== "function") return;

  I.add("en", {
    "nav.expand": "Expand navigation",
    "settings.tabSending": "Sending",
    "settings.tabConnections": "Connections",
    "settings.tabMaps": "Maps",
    "settings.sending": "Message options",
    "settings.whatsappAccounts": "WhatsApp accounts",
    "settings.whatsappAccountsDesc": "Add, connect or remove the numbers you send from.",
    "settings.manageAccounts": "Manage accounts",
    "settings.profileDesc": "Shown in the sidebar.",
    "contacts.subtitle": "Build the audience for your next campaign.",
    "activity.subtitle": "What you have done in this workspace.",
    "palette.settings": "Settings",
    "search.inSettings": "Settings › {tab}",
    "settings.resetDesc": "Puts the mode and colour back to how they were at the start.",

    "fix.connectWhatsApp": "Connect WhatsApp",
    "fix.connectGoogle": "Connect Google",
    "fix.tapToFix": "Click to fix",

    "tour.ui.title": "Quick guide",
    "tour.ui.button": "Guide",
    "tour.ui.skip": "Skip",
    "tour.generic.again": "Press Guide any time to see this again.",

    "tour.home.1": "Start here: connect WhatsApp by scanning the code with your phone.",
    "tour.home.2": "Add your customers' numbers in Contacts.",
    "tour.home.3": "Write your message, then send it from Campaigns.",
    "tour.home.4": "Press Guide on any page for a quick how-to.",

    "tour.accounts.1": "See here whether WhatsApp is connected.",
    "tour.accounts.2": "Click to open WhatsApp and scan the code with your phone.",
    "tour.accounts.3": "More than one number? Add another account.",
    "tour.accounts.4": "All your accounts. Pick the default one here.",

    "tour.contacts.1": "Import numbers from an Excel file.",
    "tour.contacts.2": "Or paste numbers you copied.",
    "tour.contacts.3": "Or pull your contacts from WhatsApp in one click.",
    "tour.contacts.4": "Switch between contacts, chats and groups.",
    "tour.contacts.5": "Your list. Edit or delete any number.",

    "tour.composer.1": "Write up to five versions; sending rotates them.",
    "tour.composer.2": "Type the message as the customer will see it.",
    "tour.composer.3": "Add the name or date; it fills in for each number.",
    "tour.composer.4": "Or start from a saved message.",
    "tour.composer.5": "Done? Go to Campaigns to send.",

    "tour.campaigns.1": "Choose who gets it: contacts or groups.",
    "tour.campaigns.2": "Check everything is ready.",
    "tour.campaigns.3": "Pick the account and time, then start.",
    "tour.campaigns.4": "The sending pace lives in Settings.",
    "tour.campaigns.5": "Pause or stop sending here.",

    "tour.leads.1": "New search: a business type and a city.",
    "tour.leads.2": "Your places and searches at a glance.",
    "tour.leads.3": "Turn on the daily refresh to keep them up to date.",
    "tour.leads.4": "Send the numbers to Contacts.",
    "tour.leads.5": "Or download them for Excel.",

    "tour.settings.1": "Settings are grouped in these tabs.",
    "tour.settings.2": "Your name and picture for the sidebar.",
    "tour.settings.3": "Switch between Arabic and English.",
    "tour.settings.4": "You can also switch language from the top bar.",

    "tour.integrations.1": "Link your Google account here.",
    "tour.integrations.2": "Press to sign in with Google in your browser.",
    "tour.integrations.3": "Then save numbers to Google Contacts, follow-ups to Calendar and lists to Sheets.",
    "tour.integrations.4": "Disconnect here any time.",

    "tour.tools.1": "Search all tools by name.",
    "tour.tools.2": "Or filter by kind.",
    "tour.tools.3": "Click a card to open the tool.",
    "tour.tools.4": "Star the ones you use; they appear in the sidebar.",

    "tour.contact-csv.1": "Turn your number list into a Google Contacts file.",
    "tour.contact-csv.2": "Upload an Excel or CSV file, or paste numbers.",
    "tour.contact-csv.3": "Or generate numbers from a pattern.",
    "tour.contact-csv.4": "Download the file and import it in Google Contacts.",

    "tour.group-members.1": "Save everyone in a WhatsApp group to a file.",
    "tour.group-members.2": "Load your groups from WhatsApp.",
    "tour.group-members.3": "Pick groups, then get their members.",
    "tour.group-members.4": "Save the members to Contacts or a file.",

    "tour.active-members.1": "Find the people who post the most in a group.",
    "tour.active-members.2": "Load your groups and pick one.",
    "tour.active-members.3": "Press to count each member's messages.",
    "tour.active-members.4": "Export the list to Excel.",

    "tour.add-members.1": "Add many numbers to your groups.",
    "tour.add-members.2": "Choose the group.",
    "tour.add-members.3": "Paste the numbers or import a file.",
    "tour.add-members.4": "Start. It pauses between adds to keep you safe.",

    "tour.ai-reply.1": "Let AI write replies to your customers.",
    "tour.ai-reply.2": "Pick the AI service and add its key.",
    "tour.ai-reply.3": "Tell it how to answer: your business, tone and rules.",
    "tour.ai-reply.4": "Test it here like a customer would.",
    "tour.ai-reply.5": "Save when you like the answers.",

    "tour.auto-reply.1": "Reply on its own when a message arrives.",
    "tour.auto-reply.2": "Add a rule: a word and the reply to send.",
    "tour.auto-reply.3": "Choose extras like AI replies and saving numbers.",
    "tour.auto-reply.4": "Turn replies on here.",

    "tour.broadcast.1": "Schedule status posts, group sends and broadcasts.",
    "tour.broadcast.2": "Create a new broadcast.",
    "tour.broadcast.3": "Your broadcasts: run, edit or stop them.",
    "tour.broadcast.4": "Set daily limits to stay safe.",

    "tour.chat-export.1": "Export your chat list with names and numbers.",
    "tour.chat-export.2": "Load your chats from WhatsApp.",
    "tour.chat-export.3": "Pick the chats you want.",
    "tour.chat-export.4": "Download them to Excel.",

    "tour.check-links.1": "Find out which group invite links still work.",
    "tour.check-links.2": "Paste the links or import a file.",
    "tour.check-links.3": "Start the check.",
    "tour.check-links.4": "See the results and export the working links.",

    "tour.create-groups.1": "Create many groups from a list of names.",
    "tour.create-groups.2": "Type the names and settings.",
    "tour.create-groups.3": "Preview the groups before creating them.",
    "tour.create-groups.4": "Start. Groups are made one by one with pauses.",

    "tour.google-sync.1": "Move contacts between Yajes Plus and Google.",
    "tour.google-sync.2": "Pull your contacts from Google.",
    "tour.google-sync.3": "Or import a file of numbers.",
    "tour.google-sync.4": "Send the selected contacts to Google.",

    "tour.group-finder.1": "Search public WhatsApp groups by keyword.",
    "tour.group-finder.2": "Type the keywords, one per line.",
    "tour.group-finder.3": "Start the search.",
    "tour.group-finder.4": "Found groups show here; join or export them.",

    "tour.group-joiner.1": "Join many groups from invite links.",
    "tour.group-joiner.2": "Paste or add the links.",
    "tour.group-joiner.3": "Check the list of links.",
    "tour.group-joiner.4": "Start. It waits between joins to stay safe.",

    "tour.group-links.1": "Collect group invite links from the web.",
    "tour.group-links.2": "Type what the groups are about.",
    "tour.group-links.3": "Pick cities or a language to narrow it.",
    "tour.group-links.4": "Start the search.",
    "tour.group-links.5": "The links show here; export them.",

    "tour.group-warm-up.1": "Warm up an account through group chats.",
    "tour.group-warm-up.2": "Follow the steps in order.",
    "tour.group-warm-up.3": "Connect WhatsApp first.",
    "tour.group-warm-up.4": "Then go on and start.",

    "tour.number-checker.1": "See which numbers have WhatsApp.",
    "tour.number-checker.2": "Import or paste your numbers.",
    "tour.number-checker.3": "Start the check.",
    "tour.number-checker.4": "Export the numbers that have WhatsApp.",

    "tour.poll-results.1": "Save the answers from a WhatsApp poll.",
    "tour.poll-results.2": "Find the polls in your chats.",
    "tour.poll-results.3": "Pick a poll to see who voted what.",
    "tour.poll-results.4": "Save the results to a file.",

    "tour.safety.1": "Keep your account safe while sending.",
    "tour.safety.2": "Set a daily sending cap.",
    "tour.safety.3": "Add a cooldown so nobody gets messaged too often.",
    "tour.safety.4": "Review recent sends here.",

    "tour.save-contacts.1": "Save your WhatsApp contacts to a file.",
    "tour.save-contacts.2": "Get your contacts from WhatsApp.",
    "tour.save-contacts.3": "Pick the ones you want.",
    "tour.save-contacts.4": "Download them.",

    "tour.saved-numbers.1": "Every number seen in your chats, saved for you.",
    "tour.saved-numbers.2": "Totals at a glance.",
    "tour.saved-numbers.3": "Search or filter incoming and outgoing.",
    "tour.saved-numbers.4": "Export them to Excel or Google.",

    "tour.schedules.1": "Messages scheduled for later.",
    "tour.schedules.2": "What is waiting and what was sent.",
    "tour.schedules.3": "Run, pause or delete a schedule here.",
    "tour.schedules.4": "Refresh to see the latest.",

    "tour.social-finder.1": "Find social profiles and contacts on the web.",
    "tour.social-finder.2": "Type keywords, one per line.",
    "tour.social-finder.3": "Pick the sites to search.",
    "tour.social-finder.4": "Start the search.",
    "tour.social-finder.5": "Export what it finds.",

    "tour.templates.1": "Ready-made marketing messages in Arabic and English.",
    "tour.templates.2": "Filter by type or search.",
    "tour.templates.3": "Use, copy or edit any template.",
    "tour.templates.4": "Or write your own.",

    "tour.warm-up.1": "Build up activity safely on a new account.",
    "tour.warm-up.2": "Follow the steps in order.",
    "tour.warm-up.3": "Connect WhatsApp first.",
    "tour.warm-up.4": "Then go on and start.",

    "tour.web-contacts.1": "Find emails and phone numbers on websites.",
    "tour.web-contacts.2": "Paste the website addresses.",
    "tour.web-contacts.3": "Choose how deep to look.",
    "tour.web-contacts.4": "Start; results show as they come."
  });

  I.add("ar", {
    "nav.expand": "توسيع القائمة الجانبية",
    "settings.tabSending": "الإرسال",
    "settings.tabConnections": "الاتصالات",
    "settings.tabMaps": "الخرائط",
    "settings.sending": "خيارات الرسائل",
    "settings.whatsappAccounts": "حسابات واتساب",
    "settings.whatsappAccountsDesc": "أضف الأرقام التي ترسل منها أو اربطها أو احذفها.",
    "settings.manageAccounts": "إدارة الحسابات",
    "settings.profileDesc": "يظهر في الشريط الجانبي.",
    "contacts.subtitle": "جهّز جمهور حملتك القادمة.",
    "activity.subtitle": "ما قمت به في مساحة العمل.",
    "palette.settings": "الإعدادات",
    "search.inSettings": "الإعدادات › {tab}",
    "settings.resetDesc": "يعيد الوضع واللون كما كانا في البداية.",

    "fix.connectWhatsApp": "اربط واتساب",
    "fix.connectGoogle": "اربط Google",
    "fix.tapToFix": "اضغط للإصلاح",

    "tour.ui.title": "شرح سريع",
    "tour.ui.button": "شرح",
    "tour.ui.skip": "تخطي",
    "tour.generic.again": "اضغط «شرح» متى شئت لتشاهد هذا مرة أخرى.",

    "tour.home.1": "ابدأ من هنا: اربط واتساب وامسح الرمز بهاتفك.",
    "tour.home.2": "أضف أرقام عملائك من جهات الاتصال.",
    "tour.home.3": "اكتب رسالتك ثم أرسلها من الحملات.",
    "tour.home.4": "اضغط «شرح» في أي صفحة لترى طريقة استخدامها.",

    "tour.accounts.1": "هنا ترى هل واتساب متصل.",
    "tour.accounts.2": "اضغط لفتح واتساب وامسح الرمز بهاتفك.",
    "tour.accounts.3": "عندك أكثر من رقم؟ أضف حسابًا آخر.",
    "tour.accounts.4": "حساباتك كلها، ومنها تختار الحساب الافتراضي.",

    "tour.contacts.1": "استورد الأرقام من ملف Excel.",
    "tour.contacts.2": "أو الصق أرقامًا نسختها.",
    "tour.contacts.3": "أو اسحب جهات اتصالك من واتساب بضغطة.",
    "tour.contacts.4": "بدّل بين جهات الاتصال والمحادثات والمجموعات.",
    "tour.contacts.5": "هذه قائمتك، عدّل أو احذف أي رقم.",

    "tour.composer.1": "اكتب حتى خمس صيغ، ويتناوب الإرسال بينها.",
    "tour.composer.2": "اكتب الرسالة كما سيراها العميل.",
    "tour.composer.3": "أضف الاسم أو التاريخ ويُملأ لكل رقم.",
    "tour.composer.4": "أو ابدأ من رسالة محفوظة.",
    "tour.composer.5": "انتهيت؟ انتقل إلى الحملات للإرسال.",

    "tour.campaigns.1": "اختر من تصله الرسالة: جهات اتصال أو مجموعات.",
    "tour.campaigns.2": "تأكد أن كل شيء جاهز.",
    "tour.campaigns.3": "اختر الحساب والوقت ثم ابدأ.",
    "tour.campaigns.4": "سرعة الإرسال تُضبط من الإعدادات.",
    "tour.campaigns.5": "من هنا توقف الإرسال مؤقتًا أو نهائيًا.",

    "tour.leads.1": "بحث جديد: نوع النشاط والمدينة.",
    "tour.leads.2": "أماكنك وعمليات البحث في لمحة.",
    "tour.leads.3": "فعّل التحديث اليومي لتبقى محدّثة.",
    "tour.leads.4": "انقل الأرقام إلى جهات الاتصال.",
    "tour.leads.5": "أو نزّلها لملف Excel.",

    "tour.settings.1": "الإعدادات مقسمة في هذه الأقسام.",
    "tour.settings.2": "اسمك وصورتك في القائمة الجانبية.",
    "tour.settings.3": "بدّل بين العربية والإنجليزية.",
    "tour.settings.4": "ويمكنك تبديل اللغة من الشريط العلوي أيضًا.",

    "tour.integrations.1": "من هنا تربط حسابك في Google.",
    "tour.integrations.2": "اضغط لتسجيل الدخول إلى Google في المتصفح.",
    "tour.integrations.3": "بعدها تُحفظ الأرقام في جهات اتصال Google، والمتابعات في التقويم، والقوائم في الجداول.",
    "tour.integrations.4": "يمكنك إلغاء الربط من هنا متى شئت.",

    "tour.tools.1": "ابحث في كل الأدوات بالاسم.",
    "tour.tools.2": "أو صفِّها حسب النوع.",
    "tour.tools.3": "اضغط أي بطاقة لفتح الأداة.",
    "tour.tools.4": "ميّز ما تستخدمه بنجمة ليظهر في القائمة الجانبية.",

    "tour.contact-csv.1": "حوّل قائمة أرقامك إلى ملف جهات اتصال Google.",
    "tour.contact-csv.2": "ارفع ملف Excel أو CSV أو الصق الأرقام.",
    "tour.contact-csv.3": "أو ولّد أرقامًا من نمط.",
    "tour.contact-csv.4": "نزّل الملف واستورده في جهات اتصال Google.",

    "tour.group-members.1": "احفظ كل أعضاء مجموعة واتساب في ملف.",
    "tour.group-members.2": "حمّل مجموعاتك من واتساب.",
    "tour.group-members.3": "اختر المجموعات ثم استخرج أعضاءها.",
    "tour.group-members.4": "احفظ الأعضاء في جهات الاتصال أو في ملف.",

    "tour.active-members.1": "اعرف أكثر الأعضاء نشاطًا في المجموعة.",
    "tour.active-members.2": "حمّل مجموعاتك واختر واحدة.",
    "tour.active-members.3": "اضغط لعدّ رسائل كل عضو.",
    "tour.active-members.4": "صدّر القائمة إلى Excel.",

    "tour.add-members.1": "أضف أرقامًا كثيرة إلى مجموعاتك.",
    "tour.add-members.2": "اختر المجموعة.",
    "tour.add-members.3": "الصق الأرقام أو استورد ملفًا.",
    "tour.add-members.4": "ابدأ، وتتخلل الإضافة فترات انتظار لحمايتك.",

    "tour.ai-reply.1": "دع الذكاء الاصطناعي يكتب الردود لعملائك.",
    "tour.ai-reply.2": "اختر خدمة الذكاء الاصطناعي وأضف مفتاحها.",
    "tour.ai-reply.3": "أخبره كيف يرد: نشاطك وأسلوبك وقواعدك.",
    "tour.ai-reply.4": "جرّبه هنا كأنك عميل.",
    "tour.ai-reply.5": "احفظ عندما تعجبك الردود.",

    "tour.auto-reply.1": "رد تلقائي عند وصول أي رسالة.",
    "tour.auto-reply.2": "أضف قاعدة: كلمة والرد الذي يُرسل.",
    "tour.auto-reply.3": "اختر إضافات مثل الرد الذكي وحفظ الأرقام.",
    "tour.auto-reply.4": "شغّل الردود من هنا.",

    "tour.broadcast.1": "جدول الحالات والإرسال للمجموعات وقوائم البث.",
    "tour.broadcast.2": "أنشئ بثًا جديدًا.",
    "tour.broadcast.3": "قائمة البث: شغّل أو عدّل أو أوقف.",
    "tour.broadcast.4": "حدّد سقفًا يوميًا لتبقى آمنًا.",

    "tour.chat-export.1": "صدّر قائمة محادثاتك بالأسماء والأرقام.",
    "tour.chat-export.2": "حمّل محادثاتك من واتساب.",
    "tour.chat-export.3": "اختر المحادثات التي تريدها.",
    "tour.chat-export.4": "نزّلها إلى Excel.",

    "tour.check-links.1": "اعرف أي روابط دعوة المجموعات ما زالت تعمل.",
    "tour.check-links.2": "الصق الروابط أو استورد ملفًا.",
    "tour.check-links.3": "ابدأ الفحص.",
    "tour.check-links.4": "شاهد النتائج وصدّر الروابط الصالحة.",

    "tour.create-groups.1": "أنشئ مجموعات كثيرة من قائمة أسماء.",
    "tour.create-groups.2": "اكتب الأسماء والإعدادات.",
    "tour.create-groups.3": "عاين المجموعات قبل إنشائها.",
    "tour.create-groups.4": "ابدأ، وتُنشأ واحدة تلو الأخرى مع فترات انتظار.",

    "tour.google-sync.1": "انقل جهات الاتصال بين ياجس بلس وGoogle.",
    "tour.google-sync.2": "اسحب جهات اتصالك من Google.",
    "tour.google-sync.3": "أو استورد ملف أرقام.",
    "tour.google-sync.4": "أرسل جهات الاتصال المختارة إلى Google.",

    "tour.group-finder.1": "ابحث عن مجموعات واتساب العامة بالكلمات.",
    "tour.group-finder.2": "اكتب الكلمات، كل كلمة في سطر.",
    "tour.group-finder.3": "ابدأ البحث.",
    "tour.group-finder.4": "تظهر المجموعات هنا، انضم إليها أو صدّرها.",

    "tour.group-joiner.1": "انضم إلى مجموعات كثيرة من روابط الدعوة.",
    "tour.group-joiner.2": "الصق الروابط أو أضفها.",
    "tour.group-joiner.3": "راجع قائمة الروابط.",
    "tour.group-joiner.4": "ابدأ، وينتظر بين كل انضمام وآخر لحمايتك.",

    "tour.group-links.1": "اجمع روابط دعوة المجموعات من الإنترنت.",
    "tour.group-links.2": "اكتب موضوع المجموعات.",
    "tour.group-links.3": "اختر مدنًا أو لغة لتضييق البحث.",
    "tour.group-links.4": "ابدأ البحث.",
    "tour.group-links.5": "تظهر الروابط هنا، صدّرها.",

    "tour.group-warm-up.1": "هيّئ الحساب عبر محادثات المجموعات.",
    "tour.group-warm-up.2": "اتبع الخطوات بالترتيب.",
    "tour.group-warm-up.3": "اربط واتساب أولًا.",
    "tour.group-warm-up.4": "ثم تابع وابدأ.",

    "tour.number-checker.1": "اعرف أي الأرقام عليها واتساب.",
    "tour.number-checker.2": "استورد أرقامك أو الصقها.",
    "tour.number-checker.3": "ابدأ الفحص.",
    "tour.number-checker.4": "صدّر الأرقام التي عليها واتساب.",

    "tour.poll-results.1": "احفظ إجابات تصويت واتساب.",
    "tour.poll-results.2": "ابحث عن التصويتات في محادثاتك.",
    "tour.poll-results.3": "اختر تصويتًا لترى من صوّت لماذا.",
    "tour.poll-results.4": "احفظ النتائج في ملف.",

    "tour.safety.1": "احمِ حسابك أثناء الإرسال.",
    "tour.safety.2": "حدّد سقف الإرسال اليومي.",
    "tour.safety.3": "أضف فترة راحة حتى لا تراسل أحدًا كثيرًا.",
    "tour.safety.4": "راجع آخر الرسائل المرسلة هنا.",

    "tour.save-contacts.1": "احفظ جهات اتصال واتساب في ملف.",
    "tour.save-contacts.2": "اجلب جهات اتصالك من واتساب.",
    "tour.save-contacts.3": "اختر ما تريد منها.",
    "tour.save-contacts.4": "نزّلها.",

    "tour.saved-numbers.1": "كل رقم ظهر في محادثاتك محفوظ لك.",
    "tour.saved-numbers.2": "الأعداد في لمحة.",
    "tour.saved-numbers.3": "ابحث أو صفِّ الوارد والصادر.",
    "tour.saved-numbers.4": "صدّرها إلى Excel أو Google.",

    "tour.schedules.1": "الرسائل المجدولة لوقت لاحق.",
    "tour.schedules.2": "ما ينتظر الإرسال وما أُرسل.",
    "tour.schedules.3": "شغّل أو أوقف أو احذف أي جدولة من هنا.",
    "tour.schedules.4": "حدّث لترى آخر الحالات.",

    "tour.social-finder.1": "ابحث عن حسابات وجهات اتصال في مواقع التواصل.",
    "tour.social-finder.2": "اكتب الكلمات، كل كلمة في سطر.",
    "tour.social-finder.3": "اختر المواقع التي تبحث فيها.",
    "tour.social-finder.4": "ابدأ البحث.",
    "tour.social-finder.5": "صدّر النتائج.",

    "tour.templates.1": "رسائل تسويقية جاهزة بالعربية والإنجليزية.",
    "tour.templates.2": "صفِّ حسب النوع أو ابحث.",
    "tour.templates.3": "استخدم أي قالب أو انسخه أو عدّله.",
    "tour.templates.4": "أو اكتب قالبك الخاص.",

    "tour.warm-up.1": "ابنِ نشاطًا آمنًا لحساب جديد.",
    "tour.warm-up.2": "اتبع الخطوات بالترتيب.",
    "tour.warm-up.3": "اربط واتساب أولًا.",
    "tour.warm-up.4": "ثم تابع وابدأ.",

    "tour.web-contacts.1": "اعثر على الإيميلات وأرقام الهواتف في المواقع.",
    "tour.web-contacts.2": "الصق عناوين المواقع.",
    "tour.web-contacts.3": "اختر عمق البحث.",
    "tour.web-contacts.4": "ابدأ، وتظهر النتائج أولًا بأول."
  });
})();
