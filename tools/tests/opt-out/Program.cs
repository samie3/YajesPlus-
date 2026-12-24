using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using YajesPlus.Contacts;

// 1.0.28 (compliance): opt-out keywords, keys, send-path exclusions, the stop line and the occasion templates.
// No app, no WhatsApp: pure functions, plus a read of the app's source to prove every send path asks the exclusions.
internal static class Program
{
	private static int passed;
	private static readonly List<string> failures = new List<string>();
	private static readonly StringBuilder Report = new StringBuilder();

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok) { passed++; Report.AppendLine("- ok: " + name); }
		else { failures.Add(name); Report.AppendLine("- FAILED: " + name + (detail.Length > 0 ? " -> " + detail : "")); }
	}

	private static string Root()
	{
		string dir = AppContext.BaseDirectory;
		while (dir != null && !File.Exists(Path.Combine(dir, "YajesPlus.csproj")))
		{
			dir = Path.GetDirectoryName(dir);
		}
		return dir ?? Directory.GetCurrentDirectory();
	}

	private static int Main()
	{
		// ---- requests to stop: must match -----------------------------------------------------------------------
		var stops = new (string text, string keyword)[]
		{
			("STOP", "STOP"), ("stop", "STOP"), ("  Stop.  ", "STOP"), ("STOP!!!", "STOP"), ("🛑 STOP", "STOP"), ("Stop\n", "STOP"),
			("unsubscribe", "UNSUBSCRIBE"), ("Unsubscribe me", "UNSUBSCRIBE"), ("UNSUBSCRIBE me from this list please", "UNSUBSCRIBE"),
			("please stop", "STOP"), ("Stop sending me messages", "STOP"), ("stop it", "STOP"), ("STOP please, thanks", "STOP"),
			("إلغاء", "إلغاء"), ("الغاء", "إلغاء"), ("إلغاء الاشتراك", "إلغاء"), ("الغاء الإشتراك", "إلغاء"), ("إِلْغَاء", "إلغاء"), ("إلغـــاء", "إلغاء"),
			("\u200Fإلغاء\u200F", "إلغاء"), ("لو سمحت إلغاء", "إلغاء"), ("إلغاء لو سمحت", "إلغاء"), ("إلغاء الرسائل", "إلغاء"), ("إلغاء.", "إلغاء"),
			("ايقاف", "إيقاف"), ("إيقاف", "إيقاف"), ("إيقاف الرسائل", "إيقاف"), ("أيقاف", "إيقاف"), ("ايقاف من فضلك", "إيقاف"),
			("توقف", "توقف"), ("توقفوا", "توقف"), ("توقفوا عن الإرسال", "توقف"), ("توقف عن ارسال الرسائل لي", "توقف"),
			("لا ترسل", "لا ترسل"), ("لاترسل", "لا ترسل"), ("لا ترسل لي رسائل", "لا ترسل"), ("لا ترسلوا لي", "لا ترسل"), ("لا ترسلون لي شي", null),
			("خلاص لا ترسل", "لا ترسل"), ("لا تُرسل", "لا ترسل")
		};
		foreach (var (text, keyword) in stops)
		{
			string got = OptOutKeywords.Match(text);
			if (keyword == null)
			{
				Check("not a stop request: '" + text + "'", got == null, got ?? "");
				continue;
			}
			Check("stop request: '" + text.Replace("\n", "\\n") + "' -> " + keyword, got == keyword, got ?? "(no match)");
		}

		// ---- normal messages: must NOT match (false positives would silently stop messages to a customer) -------
		string[] normal =
		{
			"", " ", "hi", "ok", "Thanks", "Hello, what time do you open?", "I want to cancel my order", "cancel", "Don't stop", "don't stop!",
			"stop by our shop tomorrow", "Can you stop by at 5?", "Please don't stop sending me offers, I love them", "stopped", "STOPPED",
			"non-stop", "bus stop", "Stop 2", "the stop line looks good", "where is the nearest stop", "STOP" + new string('!', 90),
			"الغاء الطلب", "أبي إلغاء الطلب", "ابغى الغي الطلب", "إلغاء الحجز", "إلغاء الموعد بكرة", "توقف الموقع عندي", "الخدمة توقفت",
			"متى يتوقف العرض؟", "لا", "لا شكرا", "لا ترسل الطلب قبل ما اكلمك", "لا ترسل المندوب اليوم", "إيقاف مؤقت للطلب",
			"السلام عليكم، أبي أعرف سعر التوصيل", "تمام", "شكرا جزيلا", "ارسل لي الموقع", "STOP? what do you mean", "ممكن توقف عند الباب",
			"إلغاء ٢", "1 STOP", "Stop the order", "stop my order please", "Unsubscribe from what?"
		};
		foreach (string text in normal)
		{
			string got = OptOutKeywords.Match(text);
			Check("normal message is not a stop request: '" + text + "'", got == null, got ?? "");
		}
		Check("Mentions finds a keyword in a custom line", OptOutKeywords.Mentions("لإيقاف الرسائل أرسل كلمة إلغاء") && OptOutKeywords.Mentions("Text STOP to opt out") && OptOutKeywords.Mentions("أرسل: لا ترسل"));
		Check("Mentions is false without a keyword", !OptOutKeywords.Mentions("Thanks for being our customer"));

		// ---- one key per person ---------------------------------------------------------------------------------
		string[] same = { "0501234567", "501234567", "966501234567", "+966 50 123 4567", "00966501234567", "٠٥٠١٢٣٤٥٦٧", "966501234567@c.us", "966501234567:12@c.us", "966501234567@s.whatsapp.net", "+966-50-123-4567" };
		foreach (string value in same)
		{
			Check("key of '" + value + "' is 966501234567", OptOutKeys.Key(value) == "966501234567", OptOutKeys.Key(value));
		}
		Check("linked id key", OptOutKeys.Key("136322379415602@lid") == "lid:136322379415602" && OptOutKeys.Key("136322379415602:3@lid") == "lid:136322379415602" && OptOutKeys.Key("lid:136322379415602") == "lid:136322379415602");
		Check("a group is not a person", OptOutKeys.Key("120363025246125486@g.us") == "");
		Check("a channel / broadcast / status is not a person", OptOutKeys.Key("1203@newsletter") == "" && OptOutKeys.Key("status@broadcast") == "" && OptOutKeys.Key("1@broadcast") == "");
		Check("text is not a number", OptOutKeys.Key("hello") == "" && OptOutKeys.Key("") == "" && OptOutKeys.Key(null) == "");
		Check("foreign number with plus", OptOutKeys.Key("+44 7700 900123") == "447700900123", OptOutKeys.Key("+44 7700 900123"));
		Check("display adds a plus to numbers, keeps ids", OptOutKeys.Display("966501234567") == "+966501234567" && OptOutKeys.Display("lid:1363") == "lid:1363");

		// ---- the send paths' exclusions -------------------------------------------------------------------------
		SendExclusions ex = new SendExclusions(new[] { "966511111111", "0522222222" }, new[] { "966501234567", "lid:136322379415602" });
		Check("opted out: 05 form", ex.Reason("0501234567") == SendExclusions.OptOutReason);
		Check("opted out: digits as the campaign keeps them", ex.Reason("966501234567") == SendExclusions.OptOutReason);
		Check("opted out: +966 with spaces", ex.Reason("+966 50 123 4567") == SendExclusions.OptOutReason);
		Check("opted out: WhatsApp phone id", ex.Reason("966501234567@c.us") == SendExclusions.OptOutReason);
		Check("opted out: Arabic digits", ex.Reason("٠٥٠١٢٣٤٥٦٧") == SendExclusions.OptOutReason);
		Check("opted out: linked id as a campaign target", ex.Reason("136322379415602@lid") == SendExclusions.OptOutReason);
		Check("linked id digits are not the phone 136322379415602", ex.Reason("136322379415602") == "");
		Check("block list: exact digits still match", ex.Reason("966511111111") == SendExclusions.BlockListReason);
		Check("block list: 05 line now matches 9665", ex.Reason("966522222222") == SendExclusions.BlockListReason);
		Check("block list: 9665 line matches 05", ex.Reason("0511111111") == SendExclusions.BlockListReason);
		Check("someone else may be messaged", ex.Reason("966533333333") == "" && !ex.Excludes("0533333333"));
		SendExclusions both = new SendExclusions(new[] { "966501234567" }, new[] { "966501234567" });
		Check("opt-out wins over block list in the reason", both.Reason("0501234567") == SendExclusions.OptOutReason);
		Check("empty exclusions exclude nobody", !SendExclusions.Empty.Excludes("0501234567"));
		Check("null lists are allowed", !new SendExclusions(null, null).Excludes("0501234567"));

		// A campaign run in miniature: the same check RunSingle makes per recipient (item.number has +, spaces and - cut).
		List<string> campaign = new List<string> { "+966501234567", "966533333333", "0511111111", "136322379415602@lid", "966544444444", "966501234567" };
		List<string> sent = new List<string>();
		List<string> skipped = new List<string>();
		foreach (string number in campaign)
		{
			string item = number.Replace("+", "").Replace(" ", "").Replace("-", "");
			if (ex.Reason(item).Length > 0) skipped.Add(item); else sent.Add(item);
		}
		Check("send path: opted-out and blocked recipients are skipped", skipped.Count == 4, string.Join(",", skipped));
		Check("send path: everyone else is sent", sent.SequenceEqual(new[] { "966533333333", "966544444444" }), string.Join(",", sent));

		// Every send path asks the exclusions (source checks: a refactor that drops one fails here).
		string root = Root();
		string Read(string relative) => File.ReadAllText(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
		string runSingle = Read("YajesPlus/RunSingle.cs");
		Check("RunSingle: both send loops ask SendExclusionsCurrent().Reason(item.number)", Regex.Matches(runSingle, @"SendExclusionsCurrent\(\)\.Reason\(item\.number\)").Count == 2);
		Check("RunSingle: no send loop matches the block list by exact text any more", runSingle.IndexOf("blockList.Where", StringComparison.Ordinal) < 0);
		Check("RunSingle: an excluded recipient is marked BlockListed_Ignored (never sent, never retried)", Regex.IsMatch(runSingle, @"if \(isBlockListed\)\s*\{\s*item\.sendStatusModel\.isDone = true;\s*item\.sendStatusModel\.sendStatusEnum = SendStatusEnum\.BlockListed_Ignored;"));
		string review = Read("YajesPlus/YajesForm.Launch19.cs");
		Check("review before Start counts the opt-out list", review.Contains("SendExclusionsCurrent()") && review.Contains("blocked.Excludes(contact.number)"));
		string broadcast = Read("YajesPlus/YajesForm.Broadcast.cs");
		Check("Broadcast studio skips the opt-out list", broadcast.Contains("SendExclusionsCurrent().Reason(target)"));
		Check("Broadcast studio adds the stop line to messages to people", broadcast.Contains("text = ComplianceMessage(text);"));
		string campaignCs = Read("YajesPlus/YajesForm.Campaign.cs");
		Check("campaign messages get the stop line", campaignCs.Contains("message.longMessage = ComplianceMessage(message.longMessage);"));
		string inbox = Read("YajesPlus/YajesForm.Inbox.cs");
		int stopAt = inbox.IndexOf("ComplianceStopKeyword(body)", StringComparison.Ordinal);
		int ruleAt = inbox.IndexOf("AutoReplyMatchRule(AutoReplyRulesSnapshot(), body)", StringComparison.Ordinal);
		Check("inbox: a stop reply is caught before any auto / AI reply", stopAt > 0 && ruleAt > stopAt);
		Check("inbox: a stop reply is recorded and gets no reply", Regex.IsMatch(inbox, @"ComplianceRecordReplyOptOut\(number, chatId, stopKeyword\);\s*return;"));
		Check("inbox: only one-to-one chats (never a group)", Regex.IsMatch(inbox, @"if \(!isGroup\)\s*\{\s*string stopKeyword"));
		string compliance = Read("YajesPlus/YajesForm.Compliance.cs");
		Check("opt-outs from replies are logged with source and keyword", compliance.Contains("SetOptOut(key, true, \"reply\", keyword)"));
		Check("an unreadable opt-out list never means 'send to everyone' (keeps the last list)", compliance.Contains("Never send to someone because the list could not be read"));
		Check("contacts rows carry the opt-out state", Read("YajesPlus/YajesForm.SavedViews.cs").Contains("sent ? 1 : 0, source, category, stopped"));

		// ---- the stop line --------------------------------------------------------------------------------------
		Check("Arabic default line", OptOutLine.Arabic == "للإيقاف أرسل: إلغاء");
		Check("the default lines are themselves understood as stop instructions", OptOutLine.Has(OptOutLine.Arabic) && OptOutLine.Has(OptOutLine.English));
		Check("the Arabic line's keyword is a stop keyword", OptOutKeywords.Match("إلغاء") != null && OptOutKeywords.Match("STOP") != null);
		string ar = OptOutLine.Append("عرض خاص لك يا أحمد", true);
		Check("Arabic message gets the Arabic line on its own paragraph", ar == "عرض خاص لك يا أحمد\n\n" + OptOutLine.Arabic, ar);
		string en = OptOutLine.Append("Special offer for you, Ahmed  \n", true);
		Check("English message gets the English line", en == "Special offer for you, Ahmed\n\n" + OptOutLine.English, en);
		Check("never added twice", OptOutLine.Append(ar, true) == ar && OptOutLine.Append(en, true) == en);
		Check("switched off: unchanged", OptOutLine.Append("Hello", false) == "Hello");
		Check("attachment only (no text): unchanged", OptOutLine.Append("", true) == "" && OptOutLine.Append("  ", true) == "  " && OptOutLine.Append(null, true) == null);
		Check("custom line used", OptOutLine.Append("Hi", true, "Reply STOP to opt out") == "Hi\n\nReply STOP to opt out");
		Check("custom line not added twice", OptOutLine.Append("Hi\n\nReply STOP to opt out", true, "Reply STOP to opt out") == "Hi\n\nReply STOP to opt out");
		Check("a message with its own stop instruction is left alone", OptOutLine.Has("Offer!\nReply STOP to unsubscribe") && OptOutLine.Has("عرض\nلإيقاف الرسائل ارسل الغاء"));
		Check("a normal 'reply' line is not a stop instruction", !OptOutLine.Has("Reply YES to confirm") && !OptOutLine.Has("Reply YES to confirm\nWe never stop improving"));
		Check("mixed text with Arabic gets the Arabic line", OptOutLine.For("Hi أحمد") == OptOutLine.Arabic);
		Check("a long custom line is cut to 200", OptOutLine.For("x", "STOP " + new string('a', 300)).Length == 200);

		// ---- occasion templates ----------------------------------------------------------------------------------
		string[] wanted = { "occasion-ramadan", "occasion-eid-fitr", "occasion-eid-adha", "occasion-national-day", "occasion-founding-day", "occasion-new-offer", "occasion-appointment" };
		Check("all seven occasions are there", wanted.All(key => OccasionTemplates.All.Any(item => item.Key == key)), string.Join(",", OccasionTemplates.All.Select(item => item.Key)));
		Check("template keys are unique", OccasionTemplates.All.Select(item => item.Key).Distinct().Count() == OccasionTemplates.All.Count);
		string[] categories = { "greetings", "offers", "orders", "support", "reminders", "seasonal" };
		Regex banned = new Regex(@"\b(bulk|spam|mass|blast|unlimited)\b|جماعي|سبام|غير محدود", RegexOptions.IgnoreCase);
		foreach (OccasionTemplate item in OccasionTemplates.All)
		{
			Check(item.Key + ": English ends with the English stop line", item.TextEn.TrimEnd().EndsWith(OptOutLine.English, StringComparison.Ordinal));
			Check(item.Key + ": Arabic ends with the Arabic stop line", item.TextAr.TrimEnd().EndsWith(OptOutLine.Arabic, StringComparison.Ordinal));
			Check(item.Key + ": the stop line is not added again when sent", OptOutLine.Append(item.TextEn, true) == item.TextEn && OptOutLine.Append(item.TextAr, true) == item.TextAr);
			Check(item.Key + ": English uses the name variable", item.TextEn.Contains("[FIRST_NAME]"));
			Check(item.Key + ": Arabic uses the name variable", item.TextAr.Contains("[الاسم الأول]"));
			Check(item.Key + ": Arabic text is Arabic", OptOutLine.HasArabic(item.TextAr) && OptOutLine.HasArabic(item.NameAr));
			Check(item.Key + ": valid category", categories.Contains(item.Category), item.Category);
			Check(item.Key + ": no bulk / spam / mass / blast / unlimited wording", !banned.IsMatch(item.NameEn + item.NameAr + item.TextEn + item.TextAr));
			Check(item.Key + ": names fit (80)", item.NameEn.Length <= 80 && item.NameAr.Length <= 80);
		}
		string templatesCs = Read("YajesPlus/YajesForm.Templates.cs");
		Check("Templates list the occasions first", templatesCs.IndexOf("OccasionTemplates.All", StringComparison.Ordinal) > 0
			&& templatesCs.IndexOf("OccasionTemplates.All", StringComparison.Ordinal) < templatesCs.IndexOf("\"greeting\", \"Quick greeting\"", StringComparison.Ordinal));

		// ---- wording of what users see in 1.0.28 ---------------------------------------------------------------
		foreach (string file in new[] { "YajesPlus/WebUI/compliance.js", "docs/release-notes/1.0.28.md" })
		{
			string path = Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar));
			Check(file + ": no bulk / spam / mass / blast / unlimited wording", File.Exists(path) && !banned.IsMatch(File.ReadAllText(path)), File.Exists(path) ? "" : "missing");
		}

		Console.WriteLine(Report.ToString());
		Console.WriteLine(passed + " passed, " + failures.Count + " failed");
		string reportPath = Environment.GetEnvironmentVariable("OPT_OUT_TEST_REPORT");
		if (!string.IsNullOrEmpty(reportPath))
		{
			File.WriteAllText(reportPath, "### Opt-out, stop line and occasion templates\n\n" + passed + " passed, " + failures.Count + " failed\n\n" + Report, new UTF8Encoding(false));
		}
		return failures.Count == 0 ? 0 : 1;
	}
}
