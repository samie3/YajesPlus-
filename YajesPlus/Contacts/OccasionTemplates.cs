using System.Collections.Generic;

namespace YajesPlus.Contacts;

/// <summary>One built-in template in both languages.</summary>
public sealed class OccasionTemplate
{
	public string Key { get; set; } = "";

	public string NameEn { get; set; } = "";

	public string NameAr { get; set; } = "";

	/// <summary>One of the template categories (YajesForm.Templates.cs TemplateCategories).</summary>
	public string Category { get; set; } = "";

	public string TextEn { get; set; } = "";

	public string TextAr { get; set; } = "";
}

/// <summary>1.0.28: Saudi occasion templates for messages to your own customers, Arabic and English, each ending with the
/// line that tells the customer how to stop (OptOutLine.Arabic / OptOutLine.English). Shown first in Templates; tested
/// in tools/tests/opt-out (every one has its stop line, its variables, and none of the words we never use).</summary>
public static class OccasionTemplates
{
	private static string En(string body) => body + "\n\n" + OptOutLine.English;

	private static string Ar(string body) => body + "\n\n" + OptOutLine.Arabic;

	public static IReadOnlyList<OccasionTemplate> All { get; } = new List<OccasionTemplate>
	{
		new OccasionTemplate
		{
			Key = "occasion-ramadan", NameEn = "Ramadan Kareem", NameAr = "رمضان كريم", Category = "seasonal",
			TextEn = En("Ramadan Kareem, [FIRST_NAME].\nMay this blessed month bring you and your family peace and happiness. Our Ramadan hours and offers are ready whenever you need us."),
			TextAr = Ar("رمضان كريم يا [الاسم الأول]،\nنسأل الله أن يكون شهرًا مباركًا عليك وعلى أهلك. مواعيدنا وعروضنا في رمضان جاهزة متى احتجتنا.")
		},
		new OccasionTemplate
		{
			Key = "occasion-eid-fitr", NameEn = "Eid al-Fitr", NameAr = "عيد الفطر", Category = "seasonal",
			TextEn = En("Eid al-Fitr Mubarak, [FIRST_NAME].\nWishing you and your loved ones a joyful Eid. Thank you for being one of our customers."),
			TextAr = Ar("عيد فطر مبارك يا [الاسم الأول]،\nكل عام وأنت وأحبابك بخير، وشكرًا لأنك من عملائنا.")
		},
		new OccasionTemplate
		{
			Key = "occasion-eid-adha", NameEn = "Eid al-Adha", NameAr = "عيد الأضحى", Category = "seasonal",
			TextEn = En("Eid al-Adha Mubarak, [FIRST_NAME].\nMay Allah accept from us and from you. Wishing you a blessed Eid with your family."),
			TextAr = Ar("عيد أضحى مبارك يا [الاسم الأول]،\nتقبّل الله منا ومنكم، وأعاده عليكم بالخير والبركة.")
		},
		new OccasionTemplate
		{
			Key = "occasion-national-day", NameEn = "Saudi National Day (23 Sep)", NameAr = "اليوم الوطني (23 سبتمبر)", Category = "seasonal",
			TextEn = En("Happy Saudi National Day, [FIRST_NAME]!\nToday we celebrate our country together. Our National Day offer is open until the end of the week."),
			TextAr = Ar("كل عام والوطن بخير يا [الاسم الأول]،\nنحتفل معكم باليوم الوطني السعودي، وعرض اليوم الوطني متاح حتى نهاية الأسبوع.")
		},
		new OccasionTemplate
		{
			Key = "occasion-founding-day", NameEn = "Founding Day (22 Feb)", NameAr = "يوم التأسيس (22 فبراير)", Category = "seasonal",
			TextEn = En("Happy Founding Day, [FIRST_NAME].\nToday we remember where the story of our country began. Wishing you a proud and happy day."),
			TextAr = Ar("يوم تأسيس سعيد يا [الاسم الأول]،\nنستذكر اليوم بداية قصة وطننا، يوم بدينا. كل عام ونحن بخير.")
		},
		new OccasionTemplate
		{
			Key = "occasion-new-offer", NameEn = "New offer", NameAr = "عرض جديد", Category = "offers",
			TextEn = En("Hi [FIRST_NAME], we have a new offer for you: {10%|15%|20%} off your next order this week.\nReply to this message to order or to ask about it."),
			TextAr = Ar("أهلًا [الاسم الأول]، عندنا عرض جديد لك: خصم {10%|15%|20%} على طلبك القادم هذا الأسبوع.\nرد على هذه الرسالة للطلب أو للاستفسار.")
		},
		new OccasionTemplate
		{
			Key = "occasion-appointment", NameEn = "Appointment reminder (confirm)", NameAr = "تذكير بموعد (تأكيد)", Category = "reminders",
			TextEn = En("Hi [FIRST_NAME], this is a reminder of your appointment with us.\nReply YES to confirm, or message us to change the time."),
			TextAr = Ar("أهلًا [الاسم الأول]، نذكّرك بموعدك معنا.\nأرسل «نعم» للتأكيد، أو راسلنا لتغيير الموعد.")
		}
	};
}
