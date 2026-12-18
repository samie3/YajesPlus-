// Pipeline (CRM): lead pipeline board, tags and saved segments, lead score and follow-up reminders.
// Talks to the "crm." commands in YajesPlus/Crm/YajesForm.Crm.cs. Hooks used by other pages:
//   YAJES.crm.campaignAudienceHtml(isGroups)   Campaigns page: load a saved segment into the contact list.
//   YAJES.crm.attachSegmentPicker(slot, cb)    Broadcast editor: fill the targets from a saved segment.
//   YAJES.settingsTabs                         Settings: the "Pipeline" tab (stages, lost reasons, score weights).
(function () {
  "use strict";

  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;

  YAJES.i18n.add("en", {
    "nav.crm": "Pipeline",
    "crm.title": "Pipeline",
    "crm.subtitle": "Move leads and contacts through your sales stages, tag them, score them and never miss a follow-up.",
    "crm.viewBoard": "Board",
    "crm.viewList": "List",
    "crm.viewReminders": "Follow-ups",
    "crm.search": "Search name, phone, tag…",
    "crm.filters": "Filters",
    "crm.filtersActive": "Filters ({count})",
    "crm.segment": "Segment",
    "crm.segmentNone": "All leads and contacts",
    "crm.loading": "Loading the pipeline…",
    "crm.loadFailed": "The pipeline could not be loaded.",
    "crm.retry": "Try again",
    "crm.emptyTitle": "No leads or contacts yet",
    "crm.emptyBody": "Find businesses in Leads or import contacts, and they appear here in the New stage.",
    "crm.goLeads": "Find leads",
    "crm.goContacts": "Import contacts",
    "crm.noMatch": "Nothing matches these filters",
    "crm.noMatchBody": "Change or clear the filters to see more.",
    "crm.clearFilters": "Clear filters",
    "crm.matching": "{shown} of {total} match",
    "crm.columnEmpty": "Drop cards here",
    "crm.columnMore": "+{count} more. Use filters or the list to see them.",
    "crm.dragHint": "Drag a card to another stage. Click it for details.",
    "crm.kind.lead": "Lead",
    "crm.kind.contact": "Contact",
    "crm.source.contacts": "Contact list",
    "crm.source.maps": "Google Maps",
    "crm.source.crm": "Saved in pipeline",
    "crm.score": "Score",
    "crm.scoreTip": "Lead score {score} of {max}",
    "crm.replied": "Replied",
    "crm.dueTip": "Follow-up due {when}",
    "crm.stage.new": "New",
    "crm.stage.contacted": "Contacted",
    "crm.stage.interested": "Interested",
    "crm.stage.negotiation": "Negotiation",
    "crm.stage.won": "Won",
    "crm.stage.lost": "Lost",
    "crm.lost.price": "Price too high",
    "crm.lost.no-response": "No response",
    "crm.lost.competitor": "Chose a competitor",
    "crm.lost.not-interested": "Not interested",
    "crm.lost.wrong-number": "Wrong number",
    "crm.lost.other": "Other",
    "crm.lostTitle": "Why was this lead lost?",
    "crm.lostBody": "{name} moves to {stage}.",
    "crm.lostReason": "Reason",
    "crm.lostDetail": "Details (optional)",
    "crm.lostSave": "Mark as lost",
    "crm.lostMissing": "Pick a reason.",
    "crm.moved": "Moved to {stage}",
    "crm.f.kind": "Type",
    "crm.f.kindAll": "Leads and contacts",
    "crm.f.kindLead": "Leads only",
    "crm.f.kindContact": "Contacts only",
    "crm.f.city": "City",
    "crm.f.cityHint": "Riyadh, Jeddah",
    "crm.f.category": "Category",
    "crm.f.categoryHint": "Restaurant, Cafe",
    "crm.f.rating": "Rating at least",
    "crm.f.reviews": "Reviews at least",
    "crm.f.website": "Website",
    "crm.f.email": "Email",
    "crm.f.phone": "Phone number",
    "crm.f.any": "Any",
    "crm.f.yes": "Has one",
    "crm.f.no": "Has none",
    "crm.f.tags": "Tags",
    "crm.f.tagsHint": "vip, hot",
    "crm.f.tagMode": "Match",
    "crm.f.tagAny": "Any tag",
    "crm.f.tagAll": "All tags",
    "crm.f.stages": "Stages",
    "crm.f.contacted": "Last contacted",
    "crm.f.contactedAny": "Any time",
    "crm.f.contactedWithin": "In the last",
    "crm.f.contactedOlder": "Not in the last",
    "crm.f.contactedNever": "Never",
    "crm.f.days": "days",
    "crm.f.scoreMin": "Score from",
    "crm.f.scoreMax": "Score to",
    "crm.f.apply": "Apply",
    "crm.f.clear": "Clear",
    "crm.saveSegment": "Save as segment",
    "crm.segmentTitle": "Save segment",
    "crm.segmentBody": "Saves these filters under a name. Campaigns and broadcasts can send to it, and it updates as your data changes.",
    "crm.segmentName": "Segment name",
    "crm.segmentSaved": "Segment \"{name}\" saved",
    "crm.segmentUpdate": "Update \"{name}\"",
    "crm.segmentDelete": "Delete segment",
    "crm.segmentDeleteTitle": "Delete this segment?",
    "crm.segmentDeleteBody": "\"{name}\" is removed. Leads, contacts and tags stay as they are.",
    "crm.segmentDeleted": "Segment deleted",
    "crm.bulkTag": "Tag all matching",
    "crm.bulkTagTitle": "Tag everyone who matches",
    "crm.bulkTagBody": "Adds or removes one tag on all {count} leads and contacts that match the current filters.",
    "crm.bulkTagAdd": "Add tag",
    "crm.bulkTagRemove": "Remove tag",
    "crm.bulkTagged": "Tag \"{tag}\" updated on {count}",
    "crm.tag": "Tag",
    "crm.col.name": "Name",
    "crm.col.phone": "Phone",
    "crm.col.stage": "Stage",
    "crm.col.score": "Score",
    "crm.col.rating": "Rating",
    "crm.col.reviews": "Reviews",
    "crm.col.tags": "Tags",
    "crm.col.contacted": "Last contacted",
    "crm.col.next": "Next follow-up",
    "crm.col.actions": "Actions",
    "crm.never": "Never",
    "crm.showing": "Showing {from}–{to} of {total}",
    "crm.prev": "Previous",
    "crm.next": "Next",
    "crm.details": "Details",
    "crm.detailTitle": "{name}",
    "crm.unnamed": "No name",
    "crm.field.phone": "Phone",
    "crm.field.website": "Website",
    "crm.field.email": "Email",
    "crm.field.address": "Address",
    "crm.field.category": "Category",
    "crm.field.rating": "Rating",
    "crm.field.reviews": "{count} reviews",
    "crm.field.source": "Lead source",
    "crm.field.sourceHint": "Where this lead came from",
    "crm.field.stage": "Stage",
    "crm.field.tags": "Tags",
    "crm.field.tagsHint": "Comma-separated, such as vip, hot",
    "crm.field.lastContacted": "Last contacted",
    "crm.field.lostReason": "Lost reason",
    "crm.field.score": "Lead score",
    "crm.save": "Save",
    "crm.saved": "Saved",
    "crm.markContacted": "Mark contacted",
    "crm.contactedDone": "Marked as contacted",
    "crm.followUp": "Follow up",
    "crm.followTitle": "Follow up with {name}",
    "crm.followBody": "Pick when to be reminded. Due follow-ups show on the Follow-ups tab and the Pipeline badge.",
    "crm.followIn": "Follow up in",
    "crm.followDays": "days",
    "crm.followTime": "At",
    "crm.followNote": "Note (optional)",
    "crm.followNoteHint": "Send the price list",
    "crm.followCalendar": "Also add to Google Calendar",
    "crm.followCalendarOff": "Connect Google in Settings › Integrations to also add follow-ups to Google Calendar.",
    "crm.followSave": "Set reminder",
    "crm.followSaved": "Reminder set for {when}",
    "crm.followSavedGoogle": "Reminder set for {when} and added to Google Calendar",
    "crm.followGoogleFailed": "Reminder set for {when}. Google Calendar was not updated: {error}",
    "crm.followDaysInvalid": "Enter a number of days from 0 to 3650.",
    "crm.today": "Today",
    "crm.tomorrow": "Tomorrow",
    "crm.inDays": "In {count} days",
    "crm.r.empty": "No follow-ups yet",
    "crm.r.emptyBody": "Use Follow up on any lead or contact to get reminded in a few days.",
    "crm.r.showAll": "Show done",
    "crm.r.overdue": "Overdue",
    "crm.r.dueToday": "Due today",
    "crm.r.upcoming": "Upcoming",
    "crm.r.done": "Done",
    "crm.r.markDone": "Done",
    "crm.r.reopen": "Reopen",
    "crm.r.snooze": "Snooze 1 day",
    "crm.r.delete": "Delete",
    "crm.r.deleteTitle": "Delete this reminder?",
    "crm.r.deleteBody": "The reminder for {name} is removed, and its Google Calendar event too.",
    "crm.r.inGoogle": "In Google Calendar",
    "crm.r.openGoogle": "Open in Google Calendar",
    "crm.r.dueToast": "Follow-up due: {name}",
    "crm.r.dueToastMany": "{count} follow-ups are due",
    "crm.r.open": "Open",
    "crm.settingsTab": "Pipeline",
    "crm.set.stages": "Pipeline stages",
    "crm.set.stagesDesc": "Rename, reorder, add or remove stages. New, Won and Lost always stay. Leads in a removed stage move to New.",
    "crm.set.addStage": "Add stage",
    "crm.set.stageName": "Stage name",
    "crm.set.newStage": "New stage",
    "crm.set.up": "Move up",
    "crm.set.down": "Move down",
    "crm.set.remove": "Remove",
    "crm.set.lost": "Lost reasons",
    "crm.set.lostDesc": "The reasons offered when a lead is moved to Lost.",
    "crm.set.addReason": "Add reason",
    "crm.set.newReason": "New reason",
    "crm.set.weights": "Lead score",
    "crm.set.weightsDesc": "Points a lead earns. Website, email and replied count in full; rating counts as a share of 5 stars; reviews as a share of the review target.",
    "crm.set.wWebsite": "Has a website",
    "crm.set.wEmail": "Has an email",
    "crm.set.wRating": "Rating (5 stars)",
    "crm.set.wReviews": "Reviews",
    "crm.set.wReplied": "Replied on WhatsApp",
    "crm.set.reviewTarget": "Review target",
    "crm.set.reviewTargetDesc": "Reviews needed for full review points.",
    "crm.set.points": "points",
    "crm.set.max": "Highest possible score: {max}",
    "crm.set.save": "Save pipeline settings",
    "crm.set.saved": "Pipeline settings saved",
    "crm.set.reset": "Restore defaults",
    "crm.camp.title": "Send to a saved segment",
    "crm.camp.desc": "Load the people in a Pipeline segment into your contact list for this campaign.",
    "crm.camp.pick": "Choose a segment",
    "crm.camp.none": "No saved segments yet. Create one from the filters on the Pipeline page.",
    "crm.camp.replace": "Use as contact list",
    "crm.camp.append": "Add to contact list",
    "crm.camp.replaceTitle": "Replace the contact list?",
    "crm.camp.replaceBody": "Your current contact list is cleared and filled with the {name} segment.",
    "crm.camp.loaded": "{count} contacts added from {name}",
    "crm.camp.pickFirst": "Choose a segment first.",
    "crm.bc.segment": "From segment",
    "crm.bc.loaded": "{count} numbers loaded from {name}",
    "crm.bc.empty": "Nobody in {name} has a phone number."
  });

  YAJES.i18n.add("ar", {
    "nav.crm": "مسار المبيعات",
    "crm.title": "مسار المبيعات",
    "crm.subtitle": "انقل العملاء المحتملين وجهات الاتصال بين مراحل البيع، وأضف لهم وسومًا وتقييمًا، ولا تفوّت أي متابعة.",
    "crm.viewBoard": "اللوحة",
    "crm.viewList": "القائمة",
    "crm.viewReminders": "المتابعات",
    "crm.search": "ابحث بالاسم أو الرقم أو الوسم…",
    "crm.filters": "الفلاتر",
    "crm.filtersActive": "الفلاتر ({count})",
    "crm.segment": "الشريحة",
    "crm.segmentNone": "كل العملاء وجهات الاتصال",
    "crm.loading": "جارٍ تحميل مسار المبيعات…",
    "crm.loadFailed": "تعذر تحميل مسار المبيعات.",
    "crm.retry": "أعد المحاولة",
    "crm.emptyTitle": "لا يوجد عملاء محتملون أو جهات اتصال بعد",
    "crm.emptyBody": "ابحث عن أنشطة تجارية في العملاء المحتملين أو استورد جهات اتصال، وستظهر هنا في مرحلة جديد.",
    "crm.goLeads": "ابحث عن عملاء",
    "crm.goContacts": "استيراد جهات الاتصال",
    "crm.noMatch": "لا توجد نتائج مطابقة لهذه الفلاتر",
    "crm.noMatchBody": "غيّر الفلاتر أو امسحها لعرض المزيد.",
    "crm.clearFilters": "مسح الفلاتر",
    "crm.matching": "{shown} من {total} مطابق",
    "crm.columnEmpty": "أفلت البطاقات هنا",
    "crm.columnMore": "+{count} أخرى. استخدم الفلاتر أو القائمة لعرضها.",
    "crm.dragHint": "اسحب البطاقة إلى مرحلة أخرى. انقر عليها لعرض التفاصيل.",
    "crm.kind.lead": "عميل محتمل",
    "crm.kind.contact": "جهة اتصال",
    "crm.source.contacts": "قائمة جهات الاتصال",
    "crm.source.maps": "خرائط Google",
    "crm.source.crm": "محفوظ في مسار المبيعات",
    "crm.score": "التقييم",
    "crm.scoreTip": "تقييم العميل {score} من {max}",
    "crm.replied": "ردّ",
    "crm.dueTip": "موعد المتابعة {when}",
    "crm.stage.new": "جديد",
    "crm.stage.contacted": "تم التواصل",
    "crm.stage.interested": "مهتم",
    "crm.stage.negotiation": "تفاوض",
    "crm.stage.won": "تم الكسب",
    "crm.stage.lost": "خسارة",
    "crm.lost.price": "السعر مرتفع",
    "crm.lost.no-response": "لا يوجد رد",
    "crm.lost.competitor": "اختار منافسًا",
    "crm.lost.not-interested": "غير مهتم",
    "crm.lost.wrong-number": "رقم خاطئ",
    "crm.lost.other": "سبب آخر",
    "crm.lostTitle": "لماذا خسرت هذا العميل؟",
    "crm.lostBody": "سينتقل {name} إلى {stage}.",
    "crm.lostReason": "السبب",
    "crm.lostDetail": "تفاصيل (اختياري)",
    "crm.lostSave": "تحديد كخسارة",
    "crm.lostMissing": "اختر سببًا.",
    "crm.moved": "تم النقل إلى {stage}",
    "crm.f.kind": "النوع",
    "crm.f.kindAll": "العملاء وجهات الاتصال",
    "crm.f.kindLead": "العملاء المحتملون فقط",
    "crm.f.kindContact": "جهات الاتصال فقط",
    "crm.f.city": "المدينة",
    "crm.f.cityHint": "الرياض، جدة",
    "crm.f.category": "الفئة",
    "crm.f.categoryHint": "مطعم، مقهى",
    "crm.f.rating": "التقييم على الأقل",
    "crm.f.reviews": "المراجعات على الأقل",
    "crm.f.website": "الموقع الإلكتروني",
    "crm.f.email": "البريد الإلكتروني",
    "crm.f.phone": "رقم الهاتف",
    "crm.f.any": "الكل",
    "crm.f.yes": "موجود",
    "crm.f.no": "غير موجود",
    "crm.f.tags": "الوسوم",
    "crm.f.tagsHint": "مميز، ساخن",
    "crm.f.tagMode": "المطابقة",
    "crm.f.tagAny": "أي وسم",
    "crm.f.tagAll": "كل الوسوم",
    "crm.f.stages": "المراحل",
    "crm.f.contacted": "آخر تواصل",
    "crm.f.contactedAny": "أي وقت",
    "crm.f.contactedWithin": "خلال آخر",
    "crm.f.contactedOlder": "ليس خلال آخر",
    "crm.f.contactedNever": "أبدًا",
    "crm.f.days": "يوم",
    "crm.f.scoreMin": "التقييم من",
    "crm.f.scoreMax": "التقييم إلى",
    "crm.f.apply": "تطبيق",
    "crm.f.clear": "مسح",
    "crm.saveSegment": "حفظ كشريحة",
    "crm.segmentTitle": "حفظ الشريحة",
    "crm.segmentBody": "تحفظ هذه الفلاتر باسم. يمكن للحملات والبث الإرسال إليها، وتتحدث مع تغيّر بياناتك.",
    "crm.segmentName": "اسم الشريحة",
    "crm.segmentSaved": "تم حفظ الشريحة \"{name}\"",
    "crm.segmentUpdate": "تحديث \"{name}\"",
    "crm.segmentDelete": "حذف الشريحة",
    "crm.segmentDeleteTitle": "حذف هذه الشريحة؟",
    "crm.segmentDeleteBody": "ستُحذف \"{name}\". يبقى العملاء وجهات الاتصال والوسوم كما هي.",
    "crm.segmentDeleted": "تم حذف الشريحة",
    "crm.bulkTag": "وسم كل المطابقين",
    "crm.bulkTagTitle": "وسم كل من يطابق الفلاتر",
    "crm.bulkTagBody": "يضيف وسمًا واحدًا أو يزيله من كل الـ {count} المطابقين للفلاتر الحالية.",
    "crm.bulkTagAdd": "إضافة الوسم",
    "crm.bulkTagRemove": "إزالة الوسم",
    "crm.bulkTagged": "تم تحديث الوسم \"{tag}\" على {count}",
    "crm.tag": "الوسم",
    "crm.col.name": "الاسم",
    "crm.col.phone": "الهاتف",
    "crm.col.stage": "المرحلة",
    "crm.col.score": "التقييم",
    "crm.col.rating": "النجوم",
    "crm.col.reviews": "المراجعات",
    "crm.col.tags": "الوسوم",
    "crm.col.contacted": "آخر تواصل",
    "crm.col.next": "المتابعة القادمة",
    "crm.col.actions": "الإجراءات",
    "crm.never": "أبدًا",
    "crm.showing": "عرض {from}–{to} من {total}",
    "crm.prev": "السابق",
    "crm.next": "التالي",
    "crm.details": "التفاصيل",
    "crm.detailTitle": "{name}",
    "crm.unnamed": "بدون اسم",
    "crm.field.phone": "الهاتف",
    "crm.field.website": "الموقع الإلكتروني",
    "crm.field.email": "البريد الإلكتروني",
    "crm.field.address": "العنوان",
    "crm.field.category": "الفئة",
    "crm.field.rating": "التقييم",
    "crm.field.reviews": "{count} مراجعة",
    "crm.field.source": "مصدر العميل",
    "crm.field.sourceHint": "من أين جاء هذا العميل",
    "crm.field.stage": "المرحلة",
    "crm.field.tags": "الوسوم",
    "crm.field.tagsHint": "مفصولة بفواصل، مثل مميز، ساخن",
    "crm.field.lastContacted": "آخر تواصل",
    "crm.field.lostReason": "سبب الخسارة",
    "crm.field.score": "تقييم العميل",
    "crm.save": "حفظ",
    "crm.saved": "تم الحفظ",
    "crm.markContacted": "تم التواصل",
    "crm.contactedDone": "تم تسجيل التواصل",
    "crm.followUp": "متابعة",
    "crm.followTitle": "متابعة {name}",
    "crm.followBody": "اختر متى تريد التذكير. تظهر المتابعات المستحقة في تبويب المتابعات وعلى شارة مسار المبيعات.",
    "crm.followIn": "تابع بعد",
    "crm.followDays": "يوم",
    "crm.followTime": "الساعة",
    "crm.followNote": "ملاحظة (اختياري)",
    "crm.followNoteHint": "أرسل قائمة الأسعار",
    "crm.followCalendar": "أضفها أيضًا إلى تقويم Google",
    "crm.followCalendarOff": "اربط حساب Google من الإعدادات › التكاملات لإضافة المتابعات إلى تقويم Google أيضًا.",
    "crm.followSave": "ضبط التذكير",
    "crm.followSaved": "تم ضبط التذكير في {when}",
    "crm.followSavedGoogle": "تم ضبط التذكير في {when} وإضافته إلى تقويم Google",
    "crm.followGoogleFailed": "تم ضبط التذكير في {when}. لم يُحدَّث تقويم Google: {error}",
    "crm.followDaysInvalid": "أدخل عدد أيام من 0 إلى 3650.",
    "crm.today": "اليوم",
    "crm.tomorrow": "غدًا",
    "crm.inDays": "بعد {count} يوم",
    "crm.r.empty": "لا توجد متابعات بعد",
    "crm.r.emptyBody": "استخدم زر المتابعة على أي عميل أو جهة اتصال ليتم تذكيرك بعد أيام.",
    "crm.r.showAll": "عرض المنتهية",
    "crm.r.overdue": "متأخرة",
    "crm.r.dueToday": "مستحقة اليوم",
    "crm.r.upcoming": "قادمة",
    "crm.r.done": "منتهية",
    "crm.r.markDone": "تم",
    "crm.r.reopen": "إعادة فتح",
    "crm.r.snooze": "تأجيل يوم",
    "crm.r.delete": "حذف",
    "crm.r.deleteTitle": "حذف هذا التذكير؟",
    "crm.r.deleteBody": "سيُحذف تذكير {name}، وكذلك حدثه في تقويم Google.",
    "crm.r.inGoogle": "في تقويم Google",
    "crm.r.openGoogle": "فتح في تقويم Google",
    "crm.r.dueToast": "متابعة مستحقة: {name}",
    "crm.r.dueToastMany": "{count} متابعات مستحقة",
    "crm.r.open": "فتح",
    "crm.settingsTab": "مسار المبيعات",
    "crm.set.stages": "مراحل المسار",
    "crm.set.stagesDesc": "أعد تسمية المراحل أو رتّبها أو أضف وأزل منها. تبقى مراحل جديد وتم الكسب وخسارة دائمًا. ينتقل العملاء في المرحلة المحذوفة إلى جديد.",
    "crm.set.addStage": "إضافة مرحلة",
    "crm.set.stageName": "اسم المرحلة",
    "crm.set.newStage": "مرحلة جديدة",
    "crm.set.up": "تحريك لأعلى",
    "crm.set.down": "تحريك لأسفل",
    "crm.set.remove": "إزالة",
    "crm.set.lost": "أسباب الخسارة",
    "crm.set.lostDesc": "الأسباب المعروضة عند نقل عميل إلى خسارة.",
    "crm.set.addReason": "إضافة سبب",
    "crm.set.newReason": "سبب جديد",
    "crm.set.weights": "تقييم العميل",
    "crm.set.weightsDesc": "النقاط التي يكسبها العميل. الموقع والبريد والرد تُحسب كاملة؛ التقييم كنسبة من 5 نجوم؛ والمراجعات كنسبة من الهدف.",
    "crm.set.wWebsite": "لديه موقع إلكتروني",
    "crm.set.wEmail": "لديه بريد إلكتروني",
    "crm.set.wRating": "التقييم (5 نجوم)",
    "crm.set.wReviews": "المراجعات",
    "crm.set.wReplied": "ردّ على واتساب",
    "crm.set.reviewTarget": "هدف المراجعات",
    "crm.set.reviewTargetDesc": "عدد المراجعات اللازم للحصول على كامل نقاط المراجعات.",
    "crm.set.points": "نقطة",
    "crm.set.max": "أعلى تقييم ممكن: {max}",
    "crm.set.save": "حفظ إعدادات المسار",
    "crm.set.saved": "تم حفظ إعدادات المسار",
    "crm.set.reset": "استعادة الافتراضي",
    "crm.camp.title": "الإرسال إلى شريحة محفوظة",
    "crm.camp.desc": "حمّل أشخاص شريحة من مسار المبيعات إلى قائمة جهات الاتصال لهذه الحملة.",
    "crm.camp.pick": "اختر شريحة",
    "crm.camp.none": "لا توجد شرائح محفوظة بعد. أنشئ واحدة من الفلاتر في صفحة مسار المبيعات.",
    "crm.camp.replace": "استخدامها كقائمة جهات الاتصال",
    "crm.camp.append": "إضافتها إلى جهات الاتصال",
    "crm.camp.replaceTitle": "استبدال قائمة جهات الاتصال؟",
    "crm.camp.replaceBody": "ستُمسح قائمة جهات الاتصال الحالية وتُملأ بشريحة {name}.",
    "crm.camp.loaded": "تمت إضافة {count} جهة اتصال من {name}",
    "crm.camp.pickFirst": "اختر شريحة أولًا.",
    "crm.bc.segment": "من شريحة",
    "crm.bc.loaded": "تم تحميل {count} رقمًا من {name}",
    "crm.bc.empty": "لا يوجد أحد في {name} لديه رقم هاتف."
  });

  var STYLE_ID = "crm-page-style";
  var LIST_PAGE = 100;
  var PER_STAGE = 60;
  var DUE_POLL_MS = 60000;
  var VIEW_KEY = "yajes.crm.view.v1";

  function blankFilter() {
    return { q: "", kind: "all", city: "", category: "", ratingMin: null, reviewsMin: null, hasWebsite: "any", hasEmail: "any", hasPhone: "any", tags: [], tagMode: "any", stages: [], contacted: "any", contactedDays: 7, scoreMin: null, scoreMax: null };
  }

  var state = {
    meta: null,
    metaLoading: false,
    view: (function () { try { var v = localStorage.getItem(VIEW_KEY); return v === "list" || v === "reminders" ? v : "board"; } catch (e) { return "board"; } })(),
    filter: blankFilter(),
    segmentId: "",
    filtersOpen: false,
    sort: "score",
    dir: -1,
    offset: 0,
    data: null,
    loading: false,
    error: "",
    seq: 0,
    reminders: null,
    remindersAll: false,
    dragKey: "",
    searchTimer: null,
    notified: {},
    dueCount: 0,
    settingsDraft: null
  };

  function t(key, vars) { return ui.t(key, vars); }
  function esc(value) { return ui.esc(value); }
  function icon(name) { return ui.icon(name); }
  function num(value) { return ui.num(value); }
  function send(type, payload, timeout) { return ui.bridge.send(type, payload || {}, timeout); }
  function fail(error) { ui.toast((error && error.message) || t("toast.error"), "error"); }

  function injectStyle() {
    if (document.getElementById(STYLE_ID)) return;
    var style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = [
      ".crm-page .crm-board{display:flex;gap:12px;overflow-x:auto;padding-bottom:10px;align-items:flex-start}",
      ".crm-col{flex:0 0 252px;min-width:252px;background:var(--surface-soft);border:1px solid var(--line);border-radius:var(--radius);display:flex;flex-direction:column;max-height:calc(100vh - 290px)}",
      ".crm-col.drop{border-color:var(--brand-line, var(--line-strong));box-shadow:0 0 0 3px var(--brand-soft, rgba(0,0,0,.05))}",
      ".crm-col-head{display:flex;align-items:center;justify-content:space-between;gap:8px;padding:10px 12px;border-bottom:1px solid var(--line);font-weight:650;font-size:12.5px}",
      ".crm-col-head .crm-count{min-width:22px;padding:1px 7px;border-radius:10px;background:var(--surface);border:1px solid var(--line);font-size:11px;text-align:center;color:var(--muted)}",
      ".crm-col-head.won{color:var(--success)}.crm-col-head.lost{color:var(--danger)}",
      ".crm-col-body{padding:8px;display:flex;flex-direction:column;gap:8px;overflow-y:auto;min-height:80px}",
      ".crm-col-empty{color:var(--subtle);font-size:11.5px;text-align:center;padding:18px 6px;border:1px dashed var(--line);border-radius:8px}",
      ".crm-col-more{color:var(--muted);font-size:11px;text-align:center;padding:4px}",
      ".crm-card{background:var(--surface);border:1px solid var(--line);border-radius:10px;padding:9px 10px;box-shadow:var(--shadow-xs);cursor:grab;display:flex;flex-direction:column;gap:5px;text-align:start;font:inherit;color:inherit;width:100%}",
      ".crm-card:hover{border-color:var(--line-strong)}",
      ".crm-card.dragging{opacity:.45}",
      ".crm-card-top{display:flex;align-items:flex-start;justify-content:space-between;gap:6px}",
      ".crm-card-name{font-weight:600;font-size:12.5px;line-height:1.35;overflow:hidden;text-overflow:ellipsis;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical}",
      ".crm-card-sub{color:var(--muted);font-size:11px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}",
      ".crm-card-row{display:flex;flex-wrap:wrap;gap:4px;align-items:center}",
      ".crm-score{flex:0 0 auto;display:inline-flex;align-items:center;justify-content:center;min-width:30px;height:20px;padding:0 6px;border-radius:10px;font-size:10.5px;font-weight:700;background:var(--surface-strong);color:var(--ink-soft)}",
      ".crm-score.hi{background:var(--success-soft);color:var(--success)}.crm-score.mid{background:var(--warning-soft);color:var(--warning)}",
      ".crm-src{display:inline-flex;align-items:center;gap:3px;padding:1px 6px;border-radius:6px;background:var(--surface-strong);color:var(--muted);font-size:10px;max-width:100%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}",
      ".crm-tag{display:inline-flex;align-items:center;padding:1px 7px;border-radius:10px;background:var(--brand-soft, var(--surface-strong));color:var(--brand-ink, var(--ink-soft));font-size:10px;font-weight:600}",
      ".crm-due{display:inline-flex;align-items:center;gap:3px;color:var(--warning);font-size:10.5px;font-weight:600}.crm-due.over{color:var(--danger)}",
      ".crm-due .icon,.crm-src .icon{width:12px;height:12px}",
      ".crm-lost{color:var(--danger);font-size:10.5px}",
      ".crm-replied{color:var(--success);font-size:10.5px;font-weight:600}",
      ".crm-filters{margin-bottom:14px}",
      ".crm-filters .card-body{padding-top:14px}",
      ".crm-fgrid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px 12px}",
      ".crm-fgrid .field span{color:var(--muted);font-size:11px;font-weight:500}",
      ".crm-fgrid .field input,.crm-fgrid .field select{height:32px;padding:0 8px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font-size:12px}",
      ".crm-inline{display:flex;gap:6px;align-items:center}.crm-inline select{flex:1}.crm-inline input{width:70px}",
      ".crm-stage-chips{display:flex;flex-wrap:wrap;gap:6px}",
      ".crm-chip{display:inline-flex;align-items:center;gap:5px;height:28px;padding:0 10px;border:1px solid var(--line);border-radius:14px;background:var(--surface);font-size:11.5px;cursor:pointer}",
      ".crm-chip input{margin:0}",
      ".crm-factions{display:flex;flex-wrap:wrap;gap:8px;margin-top:14px;align-items:center}.crm-factions .spacer{flex:1}",
      ".crm-page .crm-table td{vertical-align:middle}",
      ".crm-page .crm-table td:first-child{min-width:220px}",
      ".crm-page .crm-table .cell-name{max-width:260px;white-space:normal;overflow:visible}",
      ".crm-page .crm-th{border:0;background:transparent;color:inherit;font:inherit;padding:0;cursor:pointer}",
      ".crm-page .crm-th.active{color:var(--ink)}",
      ".crm-bar{display:inline-flex;align-items:center;gap:6px}.crm-bar i{display:inline-block;width:46px;height:5px;border-radius:3px;background:var(--surface-strong);overflow:hidden}.crm-bar i b{display:block;height:100%;background:var(--brand, var(--success))}",
      ".crm-actions{display:flex;gap:4px;justify-content:flex-end}",
      ".crm-actions .icon-button{width:30px;height:30px}",
      ".crm-rem{display:flex;align-items:center;gap:12px;padding:12px 16px;border-bottom:1px solid var(--line)}.crm-rem:last-child{border-bottom:0}",
      ".crm-rem-main{flex:1;min-width:0}.crm-rem-main strong{display:block;font-size:13px}.crm-rem-main small{color:var(--muted);font-size:11.5px}",
      ".crm-rem-note{color:var(--ink-soft);font-size:12px;margin-top:3px;white-space:pre-wrap}",
      ".crm-badge{display:inline-flex;align-items:center;padding:2px 8px;border-radius:6px;font-size:10.5px;font-weight:700}",
      ".crm-badge.over{background:var(--danger-soft);color:var(--danger)}.crm-badge.today{background:var(--warning-soft);color:var(--warning)}.crm-badge.up{background:var(--surface-strong);color:var(--muted)}.crm-badge.done{background:var(--success-soft);color:var(--success)}",
      ".crm-tabcount{margin-inline-start:5px;padding:0 6px;border-radius:9px;background:var(--danger);color:#fff;font-size:10px}",
      ".crm-detail dl{display:grid;grid-template-columns:130px 1fr;gap:6px 12px;margin:0 0 14px;font-size:12.5px}.crm-detail dt{color:var(--muted)}.crm-detail dd{margin:0;word-break:break-word}",
      ".crm-detail .field{margin-top:10px}",
      ".crm-detail-actions{display:flex;flex-wrap:wrap;gap:8px;margin-top:14px}",
      ".crm-quick{display:flex;gap:6px;flex-wrap:wrap;margin-top:6px}",
      ".crm-set-row{display:flex;gap:6px;align-items:center;margin-bottom:6px}.crm-set-row input{flex:1;height:32px;padding:0 9px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font-size:12.5px}",
      ".crm-set-row .crm-set-id{width:92px;color:var(--subtle);font-size:10.5px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}",
      ".crm-weights{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px 12px}",
      ".crm-weights .field input{height:32px;padding:0 9px;border:1px solid var(--line);border-radius:8px;background:var(--surface)}",
      ".crm-camp select{width:100%}",
      ".crm-camp .crm-camp-actions{display:flex;gap:8px;flex-wrap:wrap;margin-top:10px}",
      ".bc-crm-slot{display:inline-flex;gap:6px;align-items:center}.bc-crm-slot select{height:30px;border:1px solid var(--line);border-radius:8px;background:var(--surface);font-size:11.5px;padding:0 6px;max-width:190px}",
      "@media (max-width:1100px){.crm-fgrid{grid-template-columns:repeat(2,minmax(0,1fr))}.crm-weights{grid-template-columns:repeat(2,minmax(0,1fr))}}"
    ].join("\n");
    document.head.appendChild(style);
  }

  // ----- Labels ------------------------------------------------------------------------------

  function translated(key, fallback) {
    var value = t(key);
    return value === key ? fallback : value;
  }

  function stageList() {
    return state.meta && Array.isArray(state.meta.stages) ? state.meta.stages : [];
  }

  function stageName(id) {
    var stage = stageList().filter(function (item) { return item.id === id; })[0];
    if (stage && stage.name) return stage.name;
    return translated("crm.stage." + id, id || "");
  }

  function reasonList() {
    return state.meta && Array.isArray(state.meta.lostReasons) ? state.meta.lostReasons : [];
  }

  function reasonName(id) {
    var reason = reasonList().filter(function (item) { return item.id === id; })[0];
    if (reason && reason.name) return reason.name;
    return translated("crm.lost." + id, id || "");
  }

  // Stored as "reasonId" or "reasonId: details".
  function lostText(value) {
    if (!value) return "";
    var index = value.indexOf(":");
    var id = index >= 0 ? value.slice(0, index) : value;
    var detail = index >= 0 ? value.slice(index + 1).trim() : "";
    return reasonName(id) + (detail ? " · " + detail : "");
  }

  function sourceText(record) {
    if (record.source) return record.source;
    if (record.origin === "maps") return t("crm.source.maps");
    if (record.origin === "crm") return t("crm.source.crm");
    return t("crm.source.contacts");
  }

  function parseLocal(value) {
    if (!value) return null;
    var m = /^(\d{4})-(\d{2})-(\d{2})[ T](\d{2}):(\d{2})/.exec(value);
    if (!m) return null;
    return new Date(+m[1], +m[2] - 1, +m[3], +m[4], +m[5]);
  }

  function whenText(value) {
    var date = parseLocal(value);
    if (!date) return "";
    var lang = ui.state().language === "ar" ? "ar" : "en";
    try {
      return new Intl.DateTimeFormat(lang, { dateStyle: "medium", timeStyle: "short" }).format(date);
    } catch (e) {
      return date.toLocaleString();
    }
  }

  function dayText(value) {
    var date = parseLocal(value);
    if (!date) return "";
    var lang = ui.state().language === "ar" ? "ar" : "en";
    try {
      return new Intl.DateTimeFormat(lang, { dateStyle: "medium" }).format(date);
    } catch (e) {
      return date.toLocaleDateString();
    }
  }

  function isOverdue(value) {
    var date = parseLocal(value);
    return !!date && date.getTime() <= Date.now();
  }

  function scoreClass(score) {
    var max = (state.meta && state.meta.maxScore) || 100;
    var ratio = max > 0 ? score / max : 0;
    return ratio >= 0.6 ? "hi" : ratio >= 0.3 ? "mid" : "";
  }

  function activeFilterCount() {
    var f = state.filter;
    var count = 0;
    if (f.kind && f.kind !== "all") count++;
    if (f.city) count++;
    if (f.category) count++;
    if (f.ratingMin) count++;
    if (f.reviewsMin) count++;
    if (f.hasWebsite !== "any") count++;
    if (f.hasEmail !== "any") count++;
    if (f.hasPhone !== "any") count++;
    if (f.tags && f.tags.length) count++;
    if (f.stages && f.stages.length) count++;
    if (f.contacted && f.contacted !== "any") count++;
    if (f.scoreMin != null && f.scoreMin !== "") count++;
    if (f.scoreMax != null && f.scoreMax !== "") count++;
    return count;
  }

  // ----- Data --------------------------------------------------------------------------------

  function loadMeta(force) {
    if (state.metaLoading || (state.meta && !force)) return Promise.resolve(state.meta);
    state.metaLoading = true;
    return send("crm.state").then(function (data) {
      state.metaLoading = false;
      state.meta = data || {};
      setDueCount(state.meta.dueCount || 0);
      return state.meta;
    }).catch(function (error) {
      state.metaLoading = false;
      throw error;
    });
  }

  function load() {
    var seq = ++state.seq;
    state.loading = true;
    state.error = "";
    refreshBody();
    loadMeta(false).then(function () {
      if (state.view === "reminders") return loadReminders(seq);
      var payload = { filter: state.filter, sort: state.sort, dir: state.dir, view: state.view, perStage: PER_STAGE, offset: state.offset, limit: LIST_PAGE };
      return send("crm.query", payload, 60000).then(function (data) {
        if (seq !== state.seq) return;
        state.data = data || {};
        state.loading = false;
        refreshBody();
      });
    }).catch(function (error) {
      if (seq !== state.seq) return;
      state.loading = false;
      state.error = (error && error.message) || t("crm.loadFailed");
      refreshBody();
    });
  }

  function loadReminders(seq) {
    return send("crm.reminders", { show: state.remindersAll ? "all" : "open" }).then(function (data) {
      if (seq && seq !== state.seq) return;
      state.reminders = data || { rows: [] };
      state.loading = false;
      setDueCount(state.reminders.dueCount || 0);
      refreshBody();
    });
  }

  function isCurrentRoute() {
    return (location.hash || "").replace(/^#/, "") === "crm" && !!document.getElementById("crm-body");
  }

  function refreshBody() {
    if (!isCurrentRoute()) return;
    var host = document.getElementById("crm-body");
    if (host) host.innerHTML = bodyHtml();
    var toolbar = document.getElementById("crm-toolbar");
    if (toolbar) toolbar.innerHTML = toolbarHtml();
    var filters = document.getElementById("crm-filters");
    if (filters) filters.innerHTML = state.filtersOpen && state.view !== "reminders" ? filtersHtml() : "";
    bindDynamic();
  }

  // ----- Due badge ---------------------------------------------------------------------------

  function setDueCount(count) {
    state.dueCount = Number(count) || 0;
    var badge = document.getElementById("nav-crm-due");
    if (badge) {
      badge.textContent = num(state.dueCount);
      badge.hidden = state.dueCount <= 0;
    }
  }

  function pollDue() {
    send("crm.due").then(function (data) {
      setDueCount(data && data.dueCount);
      var fresh = (data && Array.isArray(data.due) ? data.due : []).filter(function (item) { return !state.notified[item.id]; });
      fresh.forEach(function (item) { state.notified[item.id] = true; });
      if (fresh.length === 1) ui.toast(t("crm.r.dueToast", { name: fresh[0].name || fresh[0].phone || "" }), "warning");
      else if (fresh.length > 1) ui.toast(t("crm.r.dueToastMany", { count: num(fresh.length) }), "warning");
    }).catch(function () { });
  }

  // ----- Page --------------------------------------------------------------------------------

  function pageHtml() {
    injectStyle();
    if (!state.meta && !state.metaLoading) state.loading = true;
    setTimeout(load, 0);
    return '<div class="page crm-page">' +
      ui.header("crm.title", "crm.subtitle",
        '<button class="button secondary" data-action="crm-open-settings">' + icon("settings") + esc(t("nav.settings")) + "</button>" +
        '<button class="button primary" data-action="crm-save-segment">' + icon("layers") + esc(t("crm.saveSegment")) + "</button>") +
      '<div class="toolbar" id="crm-toolbar">' + toolbarHtml() + "</div>" +
      '<div id="crm-filters">' + (state.filtersOpen && state.view !== "reminders" ? filtersHtml() : "") + "</div>" +
      '<div id="crm-body">' + bodyHtml() + "</div>" +
      "</div>";
  }

  function toolbarHtml() {
    var due = state.dueCount > 0 ? '<span class="crm-tabcount">' + num(state.dueCount) + "</span>" : "";
    var segments = state.meta && Array.isArray(state.meta.segments) ? state.meta.segments : [];
    var filterCount = activeFilterCount();
    var reminders = state.view === "reminders";
    return '<div class="toolbar-left"><div class="panel-tabs">' +
        '<button class="panel-tab ' + (state.view === "board" ? "active" : "") + '" data-action="crm-view" data-view="board">' + esc(t("crm.viewBoard")) + "</button>" +
        '<button class="panel-tab ' + (state.view === "list" ? "active" : "") + '" data-action="crm-view" data-view="list">' + esc(t("crm.viewList")) + "</button>" +
        '<button class="panel-tab ' + (reminders ? "active" : "") + '" data-action="crm-view" data-view="reminders">' + esc(t("crm.viewReminders")) + due + "</button>" +
      "</div></div>" +
      '<div class="toolbar-right">' +
        (reminders
          ? '<label class="crm-chip"><input type="checkbox" id="crm-rem-all"' + (state.remindersAll ? " checked" : "") + ">" + esc(t("crm.r.showAll")) + "</label>"
          : '<select class="select" id="crm-segment" aria-label="' + esc(t("crm.segment")) + '"><option value="">' + esc(t("crm.segmentNone")) + "</option>" +
              segments.map(function (segment) { return '<option value="' + esc(segment.id) + '"' + (segment.id === state.segmentId ? " selected" : "") + ">" + esc(segment.name) + "</option>"; }).join("") +
            "</select>" +
            '<button class="button ' + (filterCount ? "secondary" : "ghost") + ' small" data-action="crm-toggle-filters">' + icon("layers") + esc(filterCount ? t("crm.filtersActive", { count: filterCount }) : t("crm.filters")) + "</button>" +
            '<label class="search-field">' + icon("search") + '<input id="crm-search" type="search" value="' + esc(state.filter.q || "") + '" placeholder="' + esc(t("crm.search")) + '" autocomplete="off"></label>') +
      "</div>";
  }

  function yesNoSelect(id, value, labelKey) {
    return '<label class="field"><span>' + esc(t(labelKey)) + '</span><select id="' + id + '">' +
      ["any", "yes", "no"].map(function (option) { return '<option value="' + option + '"' + (value === option ? " selected" : "") + ">" + esc(t("crm.f." + option)) + "</option>"; }).join("") +
      "</select></label>";
  }

  function filtersHtml() {
    var f = state.filter;
    var segment = currentSegment();
    var stages = stageList();
    return '<section class="card crm-filters"><div class="card-body">' +
      '<div class="crm-fgrid">' +
        '<label class="field"><span>' + esc(t("crm.f.kind")) + '</span><select id="crm-f-kind">' +
          [["all", "crm.f.kindAll"], ["lead", "crm.f.kindLead"], ["contact", "crm.f.kindContact"]].map(function (o) { return '<option value="' + o[0] + '"' + (f.kind === o[0] ? " selected" : "") + ">" + esc(t(o[1])) + "</option>"; }).join("") +
        "</select></label>" +
        '<label class="field"><span>' + esc(t("crm.f.city")) + '</span><input id="crm-f-city" type="text" dir="auto" value="' + esc(f.city || "") + '" placeholder="' + esc(t("crm.f.cityHint")) + '"></label>' +
        '<label class="field"><span>' + esc(t("crm.f.category")) + '</span><input id="crm-f-category" type="text" dir="auto" value="' + esc(f.category || "") + '" placeholder="' + esc(t("crm.f.categoryHint")) + '"></label>' +
        '<label class="field"><span>' + esc(t("crm.f.tags")) + '</span><input id="crm-f-tags" type="text" dir="auto" list="crm-tag-list" value="' + esc((f.tags || []).join(", ")) + '" placeholder="' + esc(t("crm.f.tagsHint")) + '"></label>' +
        '<label class="field"><span>' + esc(t("crm.f.rating")) + '</span><input id="crm-f-rating" type="number" min="0" max="5" step="0.1" value="' + esc(f.ratingMin == null ? "" : f.ratingMin) + '"></label>' +
        '<label class="field"><span>' + esc(t("crm.f.reviews")) + '</span><input id="crm-f-reviews" type="number" min="0" step="1" value="' + esc(f.reviewsMin == null ? "" : f.reviewsMin) + '"></label>' +
        yesNoSelect("crm-f-website", f.hasWebsite, "crm.f.website") +
        yesNoSelect("crm-f-email", f.hasEmail, "crm.f.email") +
        yesNoSelect("crm-f-phone", f.hasPhone, "crm.f.phone") +
        '<label class="field"><span>' + esc(t("crm.f.tagMode")) + '</span><select id="crm-f-tagmode"><option value="any"' + (f.tagMode !== "all" ? " selected" : "") + ">" + esc(t("crm.f.tagAny")) + '</option><option value="all"' + (f.tagMode === "all" ? " selected" : "") + ">" + esc(t("crm.f.tagAll")) + "</option></select></label>" +
        '<div class="field"><span>' + esc(t("crm.f.contacted")) + '</span><div class="crm-inline"><select id="crm-f-contacted">' +
          [["any", "crm.f.contactedAny"], ["within", "crm.f.contactedWithin"], ["older", "crm.f.contactedOlder"], ["never", "crm.f.contactedNever"]].map(function (o) { return '<option value="' + o[0] + '"' + (f.contacted === o[0] ? " selected" : "") + ">" + esc(t(o[1])) + "</option>"; }).join("") +
          '</select><input id="crm-f-days" type="number" min="0" max="3650" value="' + esc(f.contactedDays == null ? 7 : f.contactedDays) + '" aria-label="' + esc(t("crm.f.days")) + '"><span class="text-xs subtle">' + esc(t("crm.f.days")) + "</span></div></div>" +
        '<div class="field"><span>' + esc(t("crm.score")) + '</span><div class="crm-inline"><input id="crm-f-smin" type="number" min="0" max="500" placeholder="' + esc(t("crm.f.scoreMin")) + '" value="' + esc(f.scoreMin == null ? "" : f.scoreMin) + '" style="width:auto;flex:1"><span>–</span><input id="crm-f-smax" type="number" min="0" max="500" placeholder="' + esc(t("crm.f.scoreMax")) + '" value="' + esc(f.scoreMax == null ? "" : f.scoreMax) + '" style="width:auto;flex:1"></div></div>' +
      "</div>" +
      '<div class="field mt-12"><span class="text-xs subtle">' + esc(t("crm.f.stages")) + '</span><div class="crm-stage-chips">' +
        stages.map(function (stage) { return '<label class="crm-chip"><input type="checkbox" class="crm-f-stage" value="' + esc(stage.id) + '"' + ((f.stages || []).indexOf(stage.id) >= 0 ? " checked" : "") + ">" + esc(stageName(stage.id)) + "</label>"; }).join("") +
      "</div></div>" +
      '<datalist id="crm-tag-list">' + ((state.meta && state.meta.tags) || []).map(function (item) { return '<option value="' + esc(item.tag) + '">'; }).join("") + "</datalist>" +
      '<div class="crm-factions">' +
        '<button class="button primary small" data-action="crm-apply-filters">' + icon("check") + esc(t("crm.f.apply")) + "</button>" +
        '<button class="button ghost small" data-action="crm-clear-filters">' + icon("x") + esc(t("crm.f.clear")) + "</button>" +
        '<span class="spacer"></span>' +
        '<button class="button ghost small" data-action="crm-bulk-tag">' + icon("plus") + esc(t("crm.bulkTag")) + "</button>" +
        (segment ? '<button class="button ghost small danger-text" data-action="crm-delete-segment">' + icon("trash") + esc(t("crm.segmentDelete")) + "</button>" : "") +
        '<button class="button secondary small" data-action="crm-save-segment">' + icon("layers") + esc(segment ? t("crm.segmentUpdate", { name: segment.name }) : t("crm.saveSegment")) + "</button>" +
      "</div>" +
      "</div></section>";
  }

  function currentSegment() {
    var segments = state.meta && Array.isArray(state.meta.segments) ? state.meta.segments : [];
    return segments.filter(function (item) { return item.id === state.segmentId; })[0] || null;
  }

  function readFilterForm() {
    var value = function (id) { var el = document.getElementById(id); return el ? el.value.trim() : ""; };
    var numberOrNull = function (id) { var v = value(id); if (v === "") return null; var n = Number(v); return isFinite(n) ? n : null; };
    if (!document.getElementById("crm-f-kind")) return;
    var f = state.filter;
    f.kind = value("crm-f-kind") || "all";
    f.city = value("crm-f-city");
    f.category = value("crm-f-category");
    f.tags = value("crm-f-tags").split(/[,،]/).map(function (s) { return s.trim().replace(/^#/, ""); }).filter(Boolean);
    f.tagMode = value("crm-f-tagmode") || "any";
    f.ratingMin = numberOrNull("crm-f-rating");
    f.reviewsMin = numberOrNull("crm-f-reviews");
    if (f.reviewsMin != null) f.reviewsMin = Math.max(0, Math.round(f.reviewsMin));
    f.hasWebsite = value("crm-f-website") || "any";
    f.hasEmail = value("crm-f-email") || "any";
    f.hasPhone = value("crm-f-phone") || "any";
    f.contacted = value("crm-f-contacted") || "any";
    var days = numberOrNull("crm-f-days");
    f.contactedDays = days == null ? 7 : Math.max(0, Math.min(3650, Math.round(days)));
    f.scoreMin = numberOrNull("crm-f-smin");
    f.scoreMax = numberOrNull("crm-f-smax");
    if (f.scoreMin != null) f.scoreMin = Math.round(f.scoreMin);
    if (f.scoreMax != null) f.scoreMax = Math.round(f.scoreMax);
    f.stages = Array.prototype.slice.call(document.querySelectorAll(".crm-f-stage:checked")).map(function (el) { return el.value; });
  }

  function bodyHtml() {
    if (state.error) {
      return ui.emptyState("alert", t("crm.loadFailed"), state.error, '<button class="button secondary" data-action="crm-reload">' + icon("refresh") + esc(t("crm.retry")) + "</button>");
    }
    if (state.view === "reminders") return remindersHtml();
    if (state.loading && !state.data) return '<div class="table-wrap"><div class="empty-inline">' + esc(t("crm.loading")) + "</div></div>";
    var data = state.data || {};
    if (!data.all) {
      return ui.emptyState("target", t("crm.emptyTitle"), t("crm.emptyBody"),
        '<button class="button primary" data-route="leads">' + icon("map") + esc(t("crm.goLeads")) + "</button>" +
        '<button class="button secondary" data-route="contacts">' + icon("upload") + esc(t("crm.goContacts")) + "</button>");
    }
    var summary = '<div class="text-xs subtle" style="margin:-4px 0 10px">' + esc(t("crm.matching", { shown: num(data.total || 0), total: num(data.all || 0) })) +
      (state.view === "board" ? " · " + esc(t("crm.dragHint")) : "") + "</div>";
    if (state.view === "list") return summary + listHtml(data);
    return summary + boardHtml(data);
  }

  // ----- Board -------------------------------------------------------------------------------

  function cardHtml(record) {
    var name = record.name || t("crm.unnamed");
    var sub = [record.category, record.city].filter(Boolean).join(" · ") || ui.esc(record.phone || "");
    var tags = (record.tags || []).slice(0, 4).map(function (tag) { return '<span class="crm-tag">' + esc(tag) + "</span>"; }).join("");
    var due = record.nextReminder ? '<span class="crm-due ' + (isOverdue(record.nextReminder) ? "over" : "") + '" title="' + esc(t("crm.dueTip", { when: whenText(record.nextReminder) })) + '">' + icon("clock") + esc(dayText(record.nextReminder)) + "</span>" : "";
    var max = (state.meta && state.meta.maxScore) || 100;
    return '<div class="crm-card" draggable="true" role="button" tabindex="0" data-action="crm-open" data-key="' + esc(record.key) + '">' +
      '<div class="crm-card-top"><span class="crm-card-name">' + esc(name) + '</span><span class="crm-score ' + scoreClass(record.score) + '" title="' + esc(t("crm.scoreTip", { score: record.score, max: max })) + '">' + num(record.score) + "</span></div>" +
      '<div class="crm-card-sub" dir="auto">' + esc(sub) + "</div>" +
      '<div class="crm-card-row"><span class="crm-src" title="' + esc(t("crm.field.source")) + '">' + icon(record.kind === "lead" ? "map" : "contacts") + esc(sourceText(record)) + "</span>" +
        (record.replied ? '<span class="crm-replied">' + esc(t("crm.replied")) + "</span>" : "") + due + "</div>" +
      (record.stage === "lost" && record.lostReason ? '<div class="crm-lost">' + esc(lostText(record.lostReason)) + "</div>" : "") +
      (tags ? '<div class="crm-card-row">' + tags + "</div>" : "") +
      "</div>";
  }

  function boardHtml(data) {
    var counts = data.counts || {};
    var columns = data.columns || {};
    return '<div class="crm-board">' + stageList().map(function (stage) {
      var cards = columns[stage.id] || [];
      var count = counts[stage.id] || 0;
      var more = count - cards.length;
      return '<section class="crm-col" data-dropzone data-stage="' + esc(stage.id) + '">' +
        '<div class="crm-col-head ' + (stage.id === "won" || stage.id === "lost" ? stage.id : "") + '"><span>' + esc(stageName(stage.id)) + '</span><span class="crm-count">' + num(count) + "</span></div>" +
        '<div class="crm-col-body">' +
          (cards.length ? cards.map(cardHtml).join("") : '<div class="crm-col-empty">' + esc(t("crm.columnEmpty")) + "</div>") +
          (more > 0 ? '<div class="crm-col-more">' + esc(t("crm.columnMore", { count: num(more) })) + "</div>" : "") +
        "</div></section>";
    }).join("") + "</div>";
  }

  function findRecord(key) {
    var data = state.data || {};
    var pool = [];
    if (Array.isArray(data.rows)) pool = pool.concat(data.rows);
    if (data.columns) Object.keys(data.columns).forEach(function (id) { pool = pool.concat(data.columns[id] || []); });
    return pool.filter(function (item) { return item.key === key; })[0] || null;
  }

  function bindBoard() {
    document.querySelectorAll(".crm-card[draggable]").forEach(function (card) {
      card.addEventListener("dragstart", function (event) {
        state.dragKey = card.getAttribute("data-key") || "";
        card.classList.add("dragging");
        try { event.dataTransfer.setData("text/plain", state.dragKey); event.dataTransfer.effectAllowed = "move"; } catch (e) { }
      });
      card.addEventListener("dragend", function () {
        card.classList.remove("dragging");
        document.querySelectorAll(".crm-col.drop").forEach(function (col) { col.classList.remove("drop"); });
      });
      card.addEventListener("keydown", function (event) {
        if (event.key === "Enter" || event.key === " ") { event.preventDefault(); openRecord(card.getAttribute("data-key")); }
      });
    });
    document.querySelectorAll(".crm-col[data-stage]").forEach(function (col) {
      col.addEventListener("dragover", function (event) {
        if (!state.dragKey) return;
        event.preventDefault();
        try { event.dataTransfer.dropEffect = "move"; } catch (e) { }
        col.classList.add("drop");
      });
      col.addEventListener("dragleave", function (event) {
        if (!col.contains(event.relatedTarget)) col.classList.remove("drop");
      });
      col.addEventListener("drop", function (event) {
        event.preventDefault();
        col.classList.remove("drop");
        var key = state.dragKey;
        state.dragKey = "";
        var stage = col.getAttribute("data-stage");
        var record = findRecord(key);
        if (!key || !record || record.stage === stage) return;
        moveTo(record, stage);
      });
    });
  }

  function moveTo(record, stage, after) {
    if (stage === "lost") {
      askLostReason(record, function (reason) { commitStage(record, stage, reason, after); });
      return;
    }
    commitStage(record, stage, "", after);
  }

  function commitStage(record, stage, reason, after) {
    send("crm.set-stage", { key: record.key, stage: stage, lostReason: reason || "" }).then(function () {
      ui.toast(t("crm.moved", { stage: stageName(stage) }), "success");
      if (typeof after === "function") after();
      load();
    }).catch(fail);
  }

  function askLostReason(record, done) {
    var body = ui.showModal(t("crm.lostTitle"), t("crm.lostBody", { name: record.name || record.phone || "", stage: stageName("lost") }), [
      { label: t("modal.cancel") },
      { label: t("crm.lostSave"), kind: "danger", onClick: function (element) {
        var reason = element.querySelector("#crm-lost-reason").value;
        var detail = element.querySelector("#crm-lost-detail").value.trim().replace(/\s+/g, " ").slice(0, 100);
        if (!reason) { ui.toast(t("crm.lostMissing"), "warning"); return false; }
        done(detail ? reason + ": " + detail : reason);
      } }
    ]);
    body.innerHTML = '<label class="field"><span>' + esc(t("crm.lostReason")) + '</span><select id="crm-lost-reason"><option value="">—</option>' +
      reasonList().map(function (reason) { return '<option value="' + esc(reason.id) + '">' + esc(reasonName(reason.id)) + "</option>"; }).join("") +
      '</select></label><label class="field mt-12"><span>' + esc(t("crm.lostDetail")) + '</span><input id="crm-lost-detail" type="text" dir="auto" maxlength="100"></label>';
  }

  // ----- List --------------------------------------------------------------------------------

  function th(key, labelKey) {
    var active = state.sort === key;
    return '<th><button class="crm-th ' + (active ? "active" : "") + '" data-action="crm-sort" data-key="' + key + '">' + esc(t(labelKey)) + (active ? (state.dir > 0 ? " ↑" : " ↓") : "") + "</button></th>";
  }

  function listHtml(data) {
    var rows = Array.isArray(data.rows) ? data.rows : [];
    if (!rows.length) {
      return ui.emptyState("search", t("crm.noMatch"), t("crm.noMatchBody"), '<button class="button secondary" data-action="crm-clear-filters">' + icon("x") + esc(t("crm.clearFilters")) + "</button>");
    }
    var max = data.maxScore || 100;
    var body = rows.map(function (record) {
      var name = record.name || t("crm.unnamed");
      var pct = max > 0 ? Math.max(0, Math.min(100, Math.round(record.score * 100 / max))) : 0;
      return "<tr>" +
        '<td><div class="cell-main"><span class="row-avatar">' + esc((name[0] || "#").toUpperCase()) + '</span><span class="cell-name">' + esc(name) + "</span></div>" +
          '<div class="subtle text-xs" dir="auto">' + esc([record.category, record.city].filter(Boolean).join(" · ")) + ' <span class="crm-src">' + esc(sourceText(record)) + "</span></div></td>" +
        '<td><span class="mono num" dir="ltr">' + esc(record.phone || "—") + "</span></td>" +
        "<td>" + esc(stageName(record.stage)) + (record.stage === "lost" && record.lostReason ? '<div class="crm-lost">' + esc(lostText(record.lostReason)) + "</div>" : "") + "</td>" +
        '<td><span class="crm-bar"><span class="crm-score ' + scoreClass(record.score) + '">' + num(record.score) + "</span><i><b style=\"width:" + pct + '%"></b></i></span></td>' +
        "<td>" + (record.rating ? esc(record.rating) : "—") + "</td>" +
        "<td>" + (record.reviews ? num(record.reviews) : "—") + "</td>" +
        '<td><div class="crm-card-row">' + (record.tags || []).map(function (tag) { return '<span class="crm-tag">' + esc(tag) + "</span>"; }).join("") + "</div></td>" +
        '<td class="nowrap">' + (record.lastContacted ? esc(dayText(record.lastContacted)) : '<span class="subtle">' + esc(t("crm.never")) + "</span>") + (record.replied ? '<div class="crm-replied">' + esc(t("crm.replied")) + "</div>" : "") + "</td>" +
        '<td class="nowrap">' + (record.nextReminder ? '<span class="crm-due ' + (isOverdue(record.nextReminder) ? "over" : "") + '">' + icon("clock") + esc(dayText(record.nextReminder)) + "</span>" : "—") + "</td>" +
        '<td><div class="crm-actions">' +
          '<button class="icon-button" data-action="crm-follow" data-key="' + esc(record.key) + '" title="' + esc(t("crm.followUp")) + '" aria-label="' + esc(t("crm.followUp")) + '">' + icon("clock") + "</button>" +
          '<button class="icon-button" data-action="crm-open" data-key="' + esc(record.key) + '" title="' + esc(t("crm.details")) + '" aria-label="' + esc(t("crm.details")) + '">' + icon("more") + "</button>" +
        "</div></td>" +
      "</tr>";
    }).join("");
    var from = (data.offset || 0) + 1;
    var to = Math.min((data.offset || 0) + rows.length, data.total || 0);
    return '<div class="table-wrap"><table class="crm-table"><thead><tr>' +
      th("name", "crm.col.name") + "<th>" + esc(t("crm.col.phone")) + "</th>" + th("stage", "crm.col.stage") + th("score", "crm.col.score") +
      th("rating", "crm.col.rating") + th("reviews", "crm.col.reviews") + "<th>" + esc(t("crm.col.tags")) + "</th>" + th("lastContacted", "crm.col.contacted") +
      th("nextReminder", "crm.col.next") + '<th style="width:84px">' + esc(t("crm.col.actions")) + "</th>" +
      "</tr></thead><tbody>" + body + "</tbody></table>" +
      '<div class="table-footer"><span>' + esc(t("crm.showing", { from: num(from), to: num(to), total: num(data.total || 0) })) + '</span><div class="pager">' +
        '<button class="button secondary small" data-action="crm-page" data-dir="-1"' + ((data.offset || 0) <= 0 ? " disabled" : "") + ">" + esc(t("crm.prev")) + "</button>" +
        '<button class="button secondary small" data-action="crm-page" data-dir="1"' + (to >= (data.total || 0) ? " disabled" : "") + ">" + esc(t("crm.next")) + "</button>" +
      "</div></div></div>";
  }

  // ----- Record details ----------------------------------------------------------------------

  function openRecord(key) {
    var record = findRecord(key);
    if (!record) return;
    var max = (state.meta && state.meta.maxScore) || 100;
    var body = ui.showModal(t("crm.detailTitle", { name: record.name || t("crm.unnamed") }), "", [
      { label: t("modal.cancel") },
      { label: t("crm.save"), kind: "primary", onClick: function (element) {
        var tags = element.querySelector("#crm-d-tags").value.split(/[,،]/).map(function (s) { return s.trim().replace(/^#/, ""); }).filter(Boolean);
        var source = element.querySelector("#crm-d-source").value.trim();
        var stage = element.querySelector("#crm-d-stage").value;
        send("crm.record-save", { key: record.key, tags: tags, source: source }).then(function () {
          if (stage && stage !== record.stage) {
            moveTo(record, stage, function () { loadMeta(true); });
          } else {
            ui.toast(t("crm.saved"), "success");
            loadMeta(true).then(load, load);
          }
        }).catch(fail);
      } }
    ]);
    var rows = [];
    function row(label, value) { if (value) rows.push("<dt>" + esc(label) + "</dt><dd>" + value + "</dd>"); }
    row(t("crm.field.phone"), record.phone ? '<span class="mono selectable" dir="ltr">' + esc(record.phone) + "</span>" : "");
    row(t("crm.field.category"), esc(record.category || ""));
    row(t("crm.field.address"), record.address ? '<span class="selectable" dir="auto">' + esc(record.address) + "</span>" : "");
    row(t("crm.field.website"), record.website ? '<span class="selectable" dir="ltr">' + esc(record.website) + "</span>" : "");
    row(t("crm.field.email"), record.email ? '<span class="selectable" dir="ltr">' + esc(record.email) + "</span>" : "");
    row(t("crm.field.rating"), record.rating ? esc(record.rating) + " ★ · " + esc(t("crm.field.reviews", { count: num(record.reviews || 0) })) : "");
    row(t("crm.field.score"), '<span class="crm-score ' + scoreClass(record.score) + '">' + num(record.score) + "</span> / " + num(max) + (record.replied ? ' · <span class="crm-replied">' + esc(t("crm.replied")) + "</span>" : ""));
    row(t("crm.field.lastContacted"), record.lastContacted ? esc(whenText(record.lastContacted)) : esc(t("crm.never")));
    if (record.stage === "lost") row(t("crm.field.lostReason"), esc(lostText(record.lostReason)));
    body.innerHTML = '<div class="crm-detail"><dl>' + rows.join("") + "</dl>" +
      '<label class="field"><span>' + esc(t("crm.field.stage")) + '</span><select id="crm-d-stage">' +
        stageList().map(function (stage) { return '<option value="' + esc(stage.id) + '"' + (stage.id === record.stage ? " selected" : "") + ">" + esc(stageName(stage.id)) + "</option>"; }).join("") +
      "</select></label>" +
      '<label class="field"><span>' + esc(t("crm.field.tags")) + '</span><input id="crm-d-tags" type="text" dir="auto" list="crm-d-tag-list" value="' + esc((record.tags || []).join(", ")) + '" placeholder="' + esc(t("crm.field.tagsHint")) + '"></label>' +
      '<datalist id="crm-d-tag-list">' + ((state.meta && state.meta.tags) || []).map(function (item) { return '<option value="' + esc(item.tag) + '">'; }).join("") + "</datalist>" +
      '<label class="field"><span>' + esc(t("crm.field.source")) + '</span><input id="crm-d-source" type="text" dir="auto" maxlength="80" value="' + esc(record.source || "") + '" placeholder="' + esc(sourceText(record)) + '"></label>' +
      '<div class="crm-detail-actions">' +
        '<button type="button" class="button secondary small" id="crm-d-follow">' + icon("clock") + esc(t("crm.followUp")) + "</button>" +
        '<button type="button" class="button ghost small" id="crm-d-touch">' + icon("check") + esc(t("crm.markContacted")) + "</button>" +
      "</div></div>";
    body.querySelector("#crm-d-follow").onclick = function () { ui.closeModal(); openFollowUp(record); };
    body.querySelector("#crm-d-touch").onclick = function () {
      send("crm.touch", { key: record.key }).then(function () { ui.closeModal(); ui.toast(t("crm.contactedDone"), "success"); load(); }).catch(fail);
    };
  }

  // ----- Follow-ups --------------------------------------------------------------------------

  function openFollowUp(record) {
    if (!record) return;
    var google = state.meta && state.meta.google ? state.meta.google : {};
    var body = ui.showModal(t("crm.followTitle", { name: record.name || record.phone || "" }), t("crm.followBody"), [
      { label: t("modal.cancel") },
      { label: t("crm.followSave"), kind: "primary", onClick: function (element) {
        var days = Number(element.querySelector("#crm-fu-days").value);
        if (!isFinite(days) || days < 0 || days > 3650 || Math.round(days) !== days) { ui.toast(t("crm.followDaysInvalid"), "warning"); return false; }
        var time = element.querySelector("#crm-fu-time").value || "10:00";
        var note = element.querySelector("#crm-fu-note").value;
        var calendarBox = element.querySelector("#crm-fu-cal");
        var calendar = !!(calendarBox && calendarBox.checked);
        send("crm.reminder-add", { key: record.key, days: days, time: time, note: note, calendar: calendar }, 120000).then(function (data) {
          var when = whenText(data && data.reminder ? data.reminder.dueAt : "");
          if (data && data.google === "added") ui.toast(t("crm.followSavedGoogle", { when: when }), "success");
          else if (data && data.google === "failed") ui.toast(t("crm.followGoogleFailed", { when: when, error: data.googleMessage || "" }), "warning");
          else ui.toast(t("crm.followSaved", { when: when }), "success");
          pollDue();
          load();
        }).catch(fail);
      } }
    ]);
    body.innerHTML = '<div class="field-grid">' +
        '<label class="field"><span>' + esc(t("crm.followIn")) + '</span><div class="crm-inline"><input id="crm-fu-days" type="number" min="0" max="3650" step="1" value="3" style="width:90px"><span class="text-sm muted">' + esc(t("crm.followDays")) + "</span></div></label>" +
        '<label class="field"><span>' + esc(t("crm.followTime")) + '</span><input id="crm-fu-time" type="time" value="10:00"></label>' +
      "</div>" +
      '<div class="crm-quick">' + [1, 3, 7, 14, 30].map(function (d) { return '<button type="button" class="crm-chip" data-days="' + d + '">' + esc(d === 1 ? t("crm.tomorrow") : t("crm.inDays", { count: num(d) })) + "</button>"; }).join("") + "</div>" +
      '<label class="field mt-12"><span>' + esc(t("crm.followNote")) + '</span><textarea id="crm-fu-note" rows="3" maxlength="500" dir="auto" placeholder="' + esc(t("crm.followNoteHint")) + '"></textarea></label>' +
      (google.calendar
        ? '<label class="crm-chip mt-12"><input type="checkbox" id="crm-fu-cal" checked>' + esc(t("crm.followCalendar")) + "</label>"
        : '<div class="notice compact mt-12">' + icon("info") + "<span>" + esc(t("crm.followCalendarOff")) + "</span></div>");
    body.querySelectorAll("[data-days]").forEach(function (chip) {
      chip.onclick = function () { body.querySelector("#crm-fu-days").value = chip.getAttribute("data-days"); };
    });
  }

  function reminderBadge(item) {
    if (item.done) return '<span class="crm-badge done">' + esc(t("crm.r.done")) + "</span>";
    if (item.due && !item.today) return '<span class="crm-badge over">' + esc(t("crm.r.overdue")) + "</span>";
    if (item.today) return '<span class="crm-badge today">' + esc(t("crm.r.dueToday")) + "</span>";
    return '<span class="crm-badge up">' + esc(t("crm.r.upcoming")) + "</span>";
  }

  function remindersHtml() {
    if (!state.reminders) return '<div class="table-wrap"><div class="empty-inline">' + esc(t("crm.loading")) + "</div></div>";
    var rows = Array.isArray(state.reminders.rows) ? state.reminders.rows : [];
    if (!rows.length) return ui.emptyState("clock", t("crm.r.empty"), t("crm.r.emptyBody"), '<button class="button secondary" data-action="crm-view" data-view="list">' + esc(t("crm.viewList")) + "</button>");
    return '<div class="table-wrap">' + rows.map(function (item) {
      var who = item.name || item.phone || "";
      return '<div class="crm-rem">' + reminderBadge(item) +
        '<div class="crm-rem-main"><strong dir="auto">' + esc(who) + "</strong><small>" + esc(whenText(item.dueAt)) +
          (item.phone && item.name ? ' · <span dir="ltr">' + esc(item.phone) + "</span>" : "") +
          (item.inGoogle ? " · " + esc(t("crm.r.inGoogle")) : "") + "</small>" +
          (item.note ? '<div class="crm-rem-note" dir="auto">' + esc(item.note) + "</div>" : "") + "</div>" +
        '<div class="crm-actions">' +
          (item.googleLink ? '<button class="icon-button" data-action="crm-rem-google" data-url="' + esc(item.googleLink) + '" title="' + esc(t("crm.r.openGoogle")) + '" aria-label="' + esc(t("crm.r.openGoogle")) + '">' + icon("external") + "</button>" : "") +
          (item.done ? "" : '<button class="icon-button" data-action="crm-rem-snooze" data-id="' + item.id + '" title="' + esc(t("crm.r.snooze")) + '" aria-label="' + esc(t("crm.r.snooze")) + '">' + icon("clock") + "</button>") +
          '<button class="button ' + (item.done ? "ghost" : "secondary") + ' small" data-action="crm-rem-done" data-id="' + item.id + '" data-done="' + (item.done ? "0" : "1") + '">' + (item.done ? icon("refresh") + esc(t("crm.r.reopen")) : icon("check") + esc(t("crm.r.markDone"))) + "</button>" +
          '<button class="icon-button" data-action="crm-rem-delete" data-id="' + item.id + '" data-name="' + esc(who) + '" title="' + esc(t("crm.r.delete")) + '" aria-label="' + esc(t("crm.r.delete")) + '">' + icon("trash") + "</button>" +
        "</div></div>";
    }).join("") + "</div>";
  }

  function reminderCommand(type, payload) {
    payload.show = state.remindersAll ? "all" : "open";
    send(type, payload).then(function (data) {
      state.reminders = data || { rows: [] };
      setDueCount(state.reminders.dueCount || 0);
      refreshBody();
    }).catch(fail);
  }

  // ----- Segments and tags -------------------------------------------------------------------

  function saveSegment() {
    readFilterForm();
    var segment = currentSegment();
    var body = ui.showModal(t("crm.segmentTitle"), t("crm.segmentBody"), [
      { label: t("modal.cancel") },
      { label: t("modal.save"), kind: "primary", onClick: function (element) {
        var name = element.querySelector("input").value.trim();
        if (!name) return false;
        var asNew = !segment || name !== segment.name;
        send("crm.segment-save", { id: asNew ? "" : segment.id, name: name, filter: state.filter }).then(function (data) {
          state.segmentId = data.id || "";
          if (state.meta) state.meta.segments = data.segments || [];
          ui.toast(t("crm.segmentSaved", { name: name }), "success");
          refreshBody();
        }).catch(fail);
      } }
    ]);
    body.innerHTML = '<label class="field"><span>' + esc(t("crm.segmentName")) + '</span><input type="text" dir="auto" maxlength="80" value="' + esc(segment ? segment.name : "") + '"></label>';
    var input = body.querySelector("input");
    if (input) { input.focus(); input.select(); }
  }

  function deleteSegment() {
    var segment = currentSegment();
    if (!segment) return;
    ui.showModal(t("crm.segmentDeleteTitle"), t("crm.segmentDeleteBody", { name: segment.name }), [
      { label: t("modal.cancel") },
      { label: t("crm.segmentDelete"), kind: "danger", onClick: function () {
        send("crm.segment-delete", { id: segment.id }).then(function (data) {
          if (state.meta) state.meta.segments = data.segments || [];
          state.segmentId = "";
          ui.toast(t("crm.segmentDeleted"), "success");
          refreshBody();
        }).catch(fail);
      } }
    ]);
  }

  function applySegment(id) {
    state.segmentId = id || "";
    var segment = currentSegment();
    var q = state.filter.q || "";
    state.filter = Object.assign(blankFilter(), segment ? JSON.parse(JSON.stringify(segment.filter || {})) : {});
    if (!segment) state.filter.q = q;
    state.offset = 0;
    load();
  }

  function bulkTag() {
    readFilterForm();
    var total = state.data ? state.data.total || 0 : 0;
    var run = function (element, remove) {
      var tag = element.querySelector("input").value.trim();
      if (!tag) return false;
      send("crm.tags-bulk", { filter: state.filter, tag: tag, remove: remove }, 60000).then(function (data) {
        ui.toast(t("crm.bulkTagged", { tag: tag, count: num(data.changed || 0) }), "success");
        loadMeta(true).then(load, load);
      }).catch(fail);
    };
    var body = ui.showModal(t("crm.bulkTagTitle"), t("crm.bulkTagBody", { count: num(total) }), [
      { label: t("modal.cancel") },
      { label: t("crm.bulkTagRemove"), onClick: function (element) { return run(element, true); } },
      { label: t("crm.bulkTagAdd"), kind: "primary", onClick: function (element) { return run(element, false); } }
    ]);
    body.innerHTML = '<label class="field"><span>' + esc(t("crm.tag")) + '</span><input type="text" dir="auto" maxlength="32" list="crm-b-tag-list"></label>' +
      '<datalist id="crm-b-tag-list">' + ((state.meta && state.meta.tags) || []).map(function (item) { return '<option value="' + esc(item.tag) + '">'; }).join("") + "</datalist>";
  }

  // ----- Binding -----------------------------------------------------------------------------

  function bindDynamic() {
    var search = document.getElementById("crm-search");
    if (search && !search.dataset.bound) {
      search.dataset.bound = "1";
      search.addEventListener("input", function () {
        clearTimeout(state.searchTimer);
        state.searchTimer = setTimeout(function () {
          state.filter.q = search.value.trim();
          state.offset = 0;
          load();
        }, 300);
      });
    }
    var segment = document.getElementById("crm-segment");
    if (segment && !segment.dataset.bound) {
      segment.dataset.bound = "1";
      segment.addEventListener("change", function () { applySegment(segment.value); });
    }
    var all = document.getElementById("crm-rem-all");
    if (all && !all.dataset.bound) {
      all.dataset.bound = "1";
      all.addEventListener("change", function () { state.remindersAll = all.checked; load(); });
    }
    var filters = document.getElementById("crm-filters");
    if (filters && !filters.dataset.bound) {
      filters.dataset.bound = "1";
      filters.addEventListener("keydown", function (event) {
        if (event.key === "Enter" && event.target && event.target.tagName === "INPUT") { event.preventDefault(); applyFilters(); }
      });
    }
    if (state.view === "board") bindBoard();
  }

  function applyFilters() {
    readFilterForm();
    state.offset = 0;
    load();
  }

  function setView(view) {
    state.view = view === "list" || view === "reminders" ? view : "board";
    try { localStorage.setItem(VIEW_KEY, state.view); } catch (e) { }
    state.offset = 0;
    state.data = null;
    load();
  }

  // ----- Settings tab ------------------------------------------------------------------------

  function cloneMeta() {
    var meta = state.meta || {};
    return {
      stages: (meta.stages || []).map(function (s) { return { id: s.id, name: s.name || "" }; }),
      lostReasons: (meta.lostReasons || []).map(function (s) { return { id: s.id, name: s.name || "" }; }),
      weights: Object.assign({ website: 15, email: 15, rating: 20, reviews: 20, replied: 30, reviewTarget: 100 }, meta.weights || {})
    };
  }

  var LOCKED_STAGES = ["new", "won", "lost"];

  function optionRows(list, kind) {
    return list.map(function (item, index) {
      var placeholder = kind === "stage" ? translated("crm.stage." + item.id, t("crm.set.newStage")) : translated("crm.lost." + item.id, t("crm.set.newReason"));
      var locked = kind === "stage" && LOCKED_STAGES.indexOf(item.id) >= 0;
      return '<div class="crm-set-row">' +
        '<input type="text" dir="auto" maxlength="40" data-crm-set="' + kind + '" data-index="' + index + '" value="' + esc(item.name || "") + '" placeholder="' + esc(placeholder) + '" aria-label="' + esc(t("crm.set.stageName")) + '">' +
        '<button type="button" class="icon-button" data-action="crm-set-move" data-kind="' + kind + '" data-index="' + index + '" data-dir="-1" title="' + esc(t("crm.set.up")) + '" aria-label="' + esc(t("crm.set.up")) + '"' + (index === 0 ? " disabled" : "") + ">↑</button>" +
        '<button type="button" class="icon-button" data-action="crm-set-move" data-kind="' + kind + '" data-index="' + index + '" data-dir="1" title="' + esc(t("crm.set.down")) + '" aria-label="' + esc(t("crm.set.down")) + '"' + (index === list.length - 1 ? " disabled" : "") + ">↓</button>" +
        '<button type="button" class="icon-button" data-action="crm-set-remove" data-kind="' + kind + '" data-index="' + index + '" title="' + esc(t("crm.set.remove")) + '" aria-label="' + esc(t("crm.set.remove")) + '"' + (locked ? " disabled" : "") + ">" + icon("trash") + "</button>" +
        "</div>";
    }).join("");
  }

  function weightField(key, labelKey, descKey) {
    var draft = state.settingsDraft;
    return '<label class="field"><span>' + esc(t(labelKey)) + (descKey ? "" : " (" + esc(t("crm.set.points")) + ")") + '</span><input type="number" min="' + (key === "reviewTarget" ? 1 : 0) + '" max="' + (key === "reviewTarget" ? 100000 : 100) + '" data-crm-weight="' + key + '" value="' + esc(draft.weights[key]) + '"' + (descKey ? ' title="' + esc(t(descKey)) + '"' : "") + "></label>";
  }

  function settingsHtml() {
    injectStyle();
    if (!state.meta) {
      loadMeta(false).then(function () { if (document.getElementById("crm-settings-loading")) { state.settingsDraft = cloneMeta(); ui.render(); } }).catch(fail);
      return '<section class="card settings-card" id="crm-settings-loading"><div class="card-body"><div class="empty-inline">' + esc(t("crm.loading")) + "</div></div></section>";
    }
    // Coming from another tab or page starts from what is saved; re-renders inside the tab keep the edits.
    if (!state.settingsDraft || !document.getElementById("crm-settings")) state.settingsDraft = cloneMeta();
    var draft = state.settingsDraft;
    var max = ["website", "email", "rating", "reviews", "replied"].reduce(function (sum, key) { return sum + (Number(draft.weights[key]) || 0); }, 0);
    return '<div id="crm-settings">' +
      '<section class="card settings-card"><div class="card-header"><div><h2>' + esc(t("crm.set.stages")) + "</h2><p>" + esc(t("crm.set.stagesDesc")) + '</p></div><div class="card-actions"><button type="button" class="button secondary small" data-action="crm-set-add" data-kind="stage">' + icon("plus") + esc(t("crm.set.addStage")) + "</button></div></div>" +
        '<div class="card-body">' + optionRows(draft.stages, "stage") + "</div></section>" +
      '<section class="card settings-card"><div class="card-header"><div><h2>' + esc(t("crm.set.lost")) + "</h2><p>" + esc(t("crm.set.lostDesc")) + '</p></div><div class="card-actions"><button type="button" class="button secondary small" data-action="crm-set-add" data-kind="reason">' + icon("plus") + esc(t("crm.set.addReason")) + "</button></div></div>" +
        '<div class="card-body">' + optionRows(draft.lostReasons, "reason") + "</div></section>" +
      '<section class="card settings-card"><div class="card-header"><div><h2>' + esc(t("crm.set.weights")) + "</h2><p>" + esc(t("crm.set.weightsDesc")) + "</p></div></div>" +
        '<div class="card-body"><div class="crm-weights">' +
          weightField("website", "crm.set.wWebsite") + weightField("email", "crm.set.wEmail") + weightField("rating", "crm.set.wRating") +
          weightField("reviews", "crm.set.wReviews") + weightField("replied", "crm.set.wReplied") + weightField("reviewTarget", "crm.set.reviewTarget", "crm.set.reviewTargetDesc") +
        '</div><p class="text-xs subtle mt-12" id="crm-set-max">' + esc(t("crm.set.max", { max: num(max) })) + "</p>" +
        '<div class="crm-factions"><button type="button" class="button ghost small" data-action="crm-set-reset">' + icon("refresh") + esc(t("crm.set.reset")) + '</button><span class="spacer"></span><button type="button" class="button primary small" data-action="crm-set-save">' + icon("check") + esc(t("crm.set.save")) + "</button></div>" +
      "</div></section></div>";
  }

  function readSettingsForm() {
    var draft = state.settingsDraft;
    if (!draft) return;
    document.querySelectorAll("[data-crm-set]").forEach(function (input) {
      var list = input.getAttribute("data-crm-set") === "stage" ? draft.stages : draft.lostReasons;
      var item = list[Number(input.getAttribute("data-index"))];
      if (item) item.name = input.value.trim();
    });
    document.querySelectorAll("[data-crm-weight]").forEach(function (input) {
      var value = Math.round(Number(input.value));
      if (isFinite(value)) draft.weights[input.getAttribute("data-crm-weight")] = value;
    });
  }

  function bindSettings() {
    document.querySelectorAll("[data-crm-weight]").forEach(function (input) {
      input.addEventListener("input", function () {
        readSettingsForm();
        var w = state.settingsDraft.weights;
        var max = ["website", "email", "rating", "reviews", "replied"].reduce(function (sum, key) { return sum + Math.max(0, Number(w[key]) || 0); }, 0);
        var label = document.getElementById("crm-set-max");
        if (label) label.textContent = t("crm.set.max", { max: num(max) });
      });
    });
  }

  function newOptionId(list, prefix) {
    var n = list.length + 1;
    var ids = list.map(function (item) { return item.id; });
    while (ids.indexOf(prefix + n) >= 0) n++;
    return prefix + n;
  }

  // ----- Hooks for Campaigns and Broadcast ---------------------------------------------------

  function campaignAudienceHtml(isGroups) {
    if (isGroups) return "";
    injectStyle();
    if (!state.meta) {
      if (!state.metaLoading) {
        loadMeta(false).then(function () {
          if ((location.hash || "").replace(/^#/, "") === "campaigns" && document.getElementById("crm-camp")) ui.render();
        }).catch(function () { });
      }
      return "";
    }
    var segments = Array.isArray(state.meta.segments) ? state.meta.segments : [];
    return '<div class="card mb-16 crm-camp" id="crm-camp"><div class="card-header"><div><h2>' + esc(t("crm.camp.title")) + "</h2><p>" + esc(t("crm.camp.desc")) + "</p></div></div>" +
      '<div class="card-body">' + (segments.length
        ? '<select class="select" id="crm-camp-segment" aria-label="' + esc(t("crm.camp.pick")) + '"><option value="">' + esc(t("crm.camp.pick")) + "</option>" +
            segments.map(function (segment) { return '<option value="' + esc(segment.id) + '">' + esc(segment.name) + "</option>"; }).join("") + "</select>" +
          '<div class="crm-camp-actions"><button type="button" class="button secondary small" data-action="crm-camp-load" data-mode="replace">' + icon("contacts") + esc(t("crm.camp.replace")) + "</button>" +
          '<button type="button" class="button ghost small" data-action="crm-camp-load" data-mode="append">' + icon("plus") + esc(t("crm.camp.append")) + "</button></div>"
        : '<div class="empty-inline">' + esc(t("crm.camp.none")) + '</div><button type="button" class="button ghost small" data-route="crm">' + icon("target") + esc(t("crm.title")) + "</button>") +
      "</div></div>";
  }

  function campaignLoad(element) {
    var select = document.getElementById("crm-camp-segment");
    var id = select ? select.value : "";
    if (!id) { ui.toast(t("crm.camp.pickFirst"), "warning"); return; }
    var mode = element.getAttribute("data-mode") === "replace" ? "replace" : "append";
    var name = select.options[select.selectedIndex].text;
    var run = function () {
      send("crm.segment-to-contacts", { id: id, mode: mode }, 60000).then(function (data) {
        ui.toast(t("crm.camp.loaded", { count: num(data.added || 0), name: data.name || name }), "success");
      }).catch(fail);
    };
    if (mode === "replace" && ui.state().counts && ui.state().counts.contacts > 0) {
      ui.showModal(t("crm.camp.replaceTitle"), t("crm.camp.replaceBody", { name: name }), [
        { label: t("modal.cancel") },
        { label: t("crm.camp.replace"), kind: "danger", onClick: run }
      ]);
    } else {
      run();
    }
  }

  // Broadcast editor: a "From segment" picker next to the target import buttons. onNumbers(numbers) fills the targets.
  function attachSegmentPicker(slot, onNumbers) {
    if (!slot || typeof onNumbers !== "function") return;
    injectStyle();
    slot.classList.add("bc-crm-slot");
    var draw = function () {
      var segments = state.meta && Array.isArray(state.meta.segments) ? state.meta.segments : [];
      if (!segments.length) { slot.innerHTML = ""; return; }
      slot.innerHTML = '<select aria-label="' + esc(t("crm.bc.segment")) + '"><option value="">' + esc(t("crm.bc.segment")) + "…</option>" +
        segments.map(function (segment) { return '<option value="' + esc(segment.id) + '">' + esc(segment.name) + "</option>"; }).join("") + "</select>";
      var select = slot.querySelector("select");
      select.onchange = function () {
        var id = select.value;
        if (!id) return;
        var name = select.options[select.selectedIndex].text;
        send("crm.segment-numbers", { id: id }, 60000).then(function (data) {
          select.value = "";
          var numbers = data && Array.isArray(data.numbers) ? data.numbers : [];
          if (!numbers.length) { ui.toast(t("crm.bc.empty", { name: name }), "warning"); return; }
          onNumbers(numbers);
          ui.toast(t("crm.bc.loaded", { count: num(numbers.length), name: name }), "success");
        }).catch(fail);
      };
    };
    if (state.meta) draw();
    else loadMeta(false).then(draw).catch(function () { });
  }

  // ----- Registration ------------------------------------------------------------------------

  var actions = {
    "crm-view": function (el) { setView(el.getAttribute("data-view")); },
    "crm-reload": function () { loadMeta(true).then(load, load); },
    "crm-toggle-filters": function () { state.filtersOpen = !state.filtersOpen; refreshBody(); },
    "crm-apply-filters": applyFilters,
    "crm-clear-filters": function () { var q = state.filter.q; state.filter = blankFilter(); state.filter.q = q || ""; state.segmentId = ""; state.offset = 0; load(); },
    "crm-save-segment": saveSegment,
    "crm-delete-segment": deleteSegment,
    "crm-bulk-tag": bulkTag,
    "crm-open": function (el) { openRecord(el.getAttribute("data-key")); },
    "crm-follow": function (el) { openFollowUp(findRecord(el.getAttribute("data-key"))); },
    "crm-sort": function (el) {
      var key = el.getAttribute("data-key");
      if (state.sort === key) state.dir = -state.dir;
      else { state.sort = key; state.dir = key === "name" || key === "stage" || key === "nextReminder" ? 1 : -1; }
      state.offset = 0;
      load();
    },
    "crm-page": function (el) {
      var dir = Number(el.getAttribute("data-dir")) || 0;
      state.offset = Math.max(0, state.offset + dir * LIST_PAGE);
      load();
    },
    "crm-rem-done": function (el) { reminderCommand("crm.reminder-done", { id: Number(el.getAttribute("data-id")), done: el.getAttribute("data-done") === "1" }); },
    "crm-rem-snooze": function (el) { reminderCommand("crm.reminder-snooze", { id: Number(el.getAttribute("data-id")), days: 1 }); },
    "crm-rem-delete": function (el) {
      var id = Number(el.getAttribute("data-id"));
      ui.showModal(t("crm.r.deleteTitle"), t("crm.r.deleteBody", { name: el.getAttribute("data-name") || "" }), [
        { label: t("modal.cancel") },
        { label: t("crm.r.delete"), kind: "danger", onClick: function () { reminderCommand("crm.reminder-delete", { id: id }); } }
      ]);
    },
    "crm-rem-google": function (el) { send("google.open", { url: el.getAttribute("data-url") || "" }).catch(fail); },
    "crm-open-settings": function () { if (YAJES.openSettingsTab) YAJES.openSettingsTab("crm"); else ui.navigate("settings"); },
    "crm-camp-load": campaignLoad,
    "crm-set-add": function (el) {
      readSettingsForm();
      var draft = state.settingsDraft;
      if (el.getAttribute("data-kind") === "stage") {
        var lostIndex = draft.stages.map(function (s) { return s.id; }).indexOf("won");
        var stage = { id: newOptionId(draft.stages, "stage-"), name: t("crm.set.newStage") };
        if (lostIndex < 0) draft.stages.push(stage); else draft.stages.splice(lostIndex, 0, stage);
      } else {
        draft.lostReasons.push({ id: newOptionId(draft.lostReasons, "reason-"), name: t("crm.set.newReason") });
      }
      ui.render();
    },
    "crm-set-remove": function (el) {
      readSettingsForm();
      var list = el.getAttribute("data-kind") === "stage" ? state.settingsDraft.stages : state.settingsDraft.lostReasons;
      list.splice(Number(el.getAttribute("data-index")), 1);
      ui.render();
    },
    "crm-set-move": function (el) {
      readSettingsForm();
      var list = el.getAttribute("data-kind") === "stage" ? state.settingsDraft.stages : state.settingsDraft.lostReasons;
      var index = Number(el.getAttribute("data-index"));
      var target = index + (Number(el.getAttribute("data-dir")) || 0);
      if (target < 0 || target >= list.length) return;
      var item = list.splice(index, 1)[0];
      list.splice(target, 0, item);
      ui.render();
    },
    "crm-set-reset": function () {
      state.settingsDraft = {
        stages: ["new", "contacted", "interested", "negotiation", "won", "lost"].map(function (id) { return { id: id, name: "" }; }),
        lostReasons: ["price", "no-response", "competitor", "not-interested", "wrong-number", "other"].map(function (id) { return { id: id, name: "" }; }),
        weights: { website: 15, email: 15, rating: 20, reviews: 20, replied: 30, reviewTarget: 100 }
      };
      ui.render();
    },
    "crm-set-save": function () {
      readSettingsForm();
      var draft = state.settingsDraft;
      // A name equal to the built-in one is stored empty so it follows the app language.
      var clean = function (list, prefix) {
        return list.map(function (item) {
          var builtIn = translated(prefix + item.id, null);
          return { id: item.id, name: builtIn !== null && item.name === builtIn ? "" : item.name };
        });
      };
      send("crm.settings-save", { stages: clean(draft.stages, "crm.stage."), lostReasons: clean(draft.lostReasons, "crm.lost."), weights: draft.weights }).then(function (data) {
        state.meta = data || state.meta;
        state.settingsDraft = cloneMeta();
        state.data = null;
        ui.toast(t("crm.set.saved"), "success");
        ui.render();
      }).catch(fail);
    }
  };

  YAJES.registerToolPage("crm", {
    titleKey: "crm.title",
    render: pageHtml,
    bind: function () { bindDynamic(); },
    actions: actions
  });

  YAJES.crm = {
    campaignAudienceHtml: campaignAudienceHtml,
    attachSegmentPicker: attachSegmentPicker,
    refresh: function () { loadMeta(true).catch(function () { }); }
  };

  YAJES.settingsTabs = YAJES.settingsTabs || [];
  YAJES.settingsTabs.push({
    id: "crm",
    labelKey: "crm.settingsTab",
    render: settingsHtml,
    bind: bindSettings
  });

  // Keep the Pipeline badge current while the app is open.
  setTimeout(pollDue, 4000);
  setInterval(pollDue, DUE_POLL_MS);
})();
