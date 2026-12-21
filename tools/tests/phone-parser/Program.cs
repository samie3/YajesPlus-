using System;
using System.Collections.Generic;
using System.Linq;
using YajesPlus.Contacts;

namespace YajesPlus
{
	// The app reads these from the user's settings; the tests use the defaults (Saudi Arabia, auto prefix on).
	public static class PhoneRules
	{
		public static string CountryCode = "966";

		public static bool AutoPrefix = true;

		public static string NormalizeNumber(string value)
		{
			string digits = PhoneNormalizer.Normalize(value, CountryCode, AutoPrefix);
			return digits.Length > 0 && PhoneNormalizer.StartsWithPlus(value) ? "+" + digits : digits;
		}
	}
}

namespace PhoneParserTests
{
	internal static class Program
	{
		private static int passed;

		private static readonly List<string> failures = new List<string>();

		private static void Check(string name, bool ok, string detail = "")
		{
			if (ok)
			{
				passed++;
			}
			else
			{
				failures.Add(name + (detail.Length > 0 ? " -> " + detail : ""));
			}
		}

		private static void Number(string input, string expected, string country = "966", bool autoPrefix = true)
		{
			string actual = PhoneNormalizer.Normalize(input, country, autoPrefix);
			Check("normalize [" + input + "]", actual == expected, "got '" + actual + "', want '" + expected + "'");
		}

		private static void Kind(string digits, PhoneKind expected)
		{
			PhoneKind actual = PhoneNormalizer.Classify(digits);
			Check("kind [" + digits + "]", actual == expected, "got " + actual + ", want " + expected);
		}

		private static ContactParseResult Parse(string text, IEnumerable<string> existing = null, int max = 50000, string country = "966")
		{
			return ContactTextParser.Parse(text, existing, max, country, true);
		}

		private static string Show(ContactParseResult result)
		{
			return string.Join(" | ", result.Contacts.Select(c => c.Number + (c.Name.Length > 0 ? " (" + c.Name + ")" : "")))
				+ "  dup=" + result.Duplicates + " existing=" + result.Existing + " invalid=" + result.Invalid + " over=" + result.OverLimit;
		}

		/// <summary>Expected contacts as "number" or "number=name", in order.</summary>
		private static void Text(string label, string text, string[] expected, int duplicates = -1, int invalid = -1, int existing = -1, IEnumerable<string> list = null)
		{
			ContactParseResult result = Parse(text, list);
			string[] actual = result.Contacts.Select(c => c.Name.Length > 0 ? c.Number + "=" + c.Name : c.Number).ToArray();
			bool ok = actual.SequenceEqual(expected)
				&& (duplicates < 0 || result.Duplicates == duplicates)
				&& (invalid < 0 || result.Invalid == invalid)
				&& (existing < 0 || result.Existing == existing);
			Check("text " + label, ok, Show(result) + "   want: " + string.Join(" | ", expected)
				+ (duplicates >= 0 ? " dup=" + duplicates : "") + (invalid >= 0 ? " invalid=" + invalid : "") + (existing >= 0 ? " existing=" + existing : ""));
		}

		private static int Main(string[] args)
		{
			if (args.Length > 0 && args[0] == "--parse")
			{
				// Used by the WebUI screenshot harness: the same preview numbers.parse returns in the app.
				ContactParseResult preview = Parse(Console.In.ReadToEnd(), args.Skip(1));
				Console.Out.Write("{\"count\":" + preview.Contacts.Count + ",\"duplicates\":" + preview.Duplicates + ",\"existing\":" + preview.Existing
					+ ",\"invalid\":" + preview.Invalid + ",\"named\":" + preview.Contacts.Count(c => c.Name.Length > 0) + ",\"numbers\":["
					+ string.Join(",", preview.Contacts.Take(60).Select(c => "{\"number\":\"" + c.Number + "\",\"name\":\"" + c.Name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}")) + "]}");
				return 0;
			}
			// ---- Single numbers: Saudi formats ----
			Number("0501234567", "966501234567");
			Number("501234567", "966501234567");
			Number("966501234567", "966501234567");
			Number("+966501234567", "966501234567");
			Number("00966501234567", "966501234567");
			Number("+966 50 123 4567", "966501234567");
			Number("+966 (0) 50 123 4567", "966501234567");
			Number("+9660501234567", "966501234567");
			Number("9660501234567", "966501234567");
			Number("009660501234567", "966501234567");
			Number("050-123-4567", "966501234567");
			Number("050.123.4567", "966501234567");
			Number("(050) 123 4567", "966501234567");
			Number("٠٥٠١٢٣٤٥٦٧", "966501234567");
			Number("٩٦٦٥٠١٢٣٤٥٦٧", "966501234567");
			Number("+٩٦٦ ٥٠ ١٢٣ ٤٥٦٧", "966501234567");
			Number("۰۵۰۱۲۳۴۵۶۷", "966501234567");
			Number("０５０１２３４５６７", "966501234567");
			Number("\u200E+966 50 123 4567\u200E", "966501234567");
			Number("\u202A0501234567\u202C", "966501234567");
			Number("012 534 4444", "966125344444");
			Number("0125344444", "966125344444");
			Number("+966 12 534 2222", "966125342222");
			// Not personal lines or not complete.
			Number("800 244 4999", "");
			Number("9200 00456", "");
			Number("920000456", "");
			Number("+966 800 244 4999", "");
			Number("05012345", "");
			Number("050123456789", "");
			Number("96650123456", "");
			Number("9665012345678", "");
			Number("12345", "");
			Number("", "");
			Number("abc", "");
			Number("+", "");
			// Other countries.
			Number("+971 50 123 4567", "971501234567");
			Number("00971501234567", "971501234567");
			Number("+20 100 123 4567", "201001234567");
			Number("201001234567", "201001234567");
			Number("+965 9988 7766", "96599887766");
			Number("+1 (415) 555-2671", "14155552671");
			Number("14155552671", "14155552671");
			Number("+44 20 7946 0958", "442079460958");
			Number("+44 (0)20 7946 0958", "442079460958");
			Number("+49 30 901820", "4930901820");
			Number("+9665012345", "");
			// Another home country (UAE): local numbers take 971.
			Number("0501234567", "971501234567", "971");
			Number("501234567", "971501234567", "971");
			// Auto prefix off: local numbers stay as written.
			Number("0501234567", "0501234567", "966", false);
			Number("+966501234567", "966501234567", "966", false);

			// ---- Kind of line (1.0.19, libphonenumber ranges): mobile, landline, service, wrong length ----
			Kind("966512345678", PhoneKind.Mobile);
			Kind("966579012345", PhoneKind.Mobile);
			Kind("966112345678", PhoneKind.Landline);
			Kind("966125344444", PhoneKind.Landline);
			Kind("9668001234567", PhoneKind.Service);
			Kind("966920012345", PhoneKind.Service);
			Kind("966925012345", PhoneKind.Service);
			Kind("96651234567", PhoneKind.Invalid);
			Kind("9665123456789", PhoneKind.Invalid);
			Kind("971501234567", PhoneKind.Mobile);
			Kind("97122345678", PhoneKind.Landline);
			Kind("971800123456", PhoneKind.Service);
			Kind("971600212345", PhoneKind.Service);
			Kind("96550012345", PhoneKind.Mobile);
			Kind("96599887766", PhoneKind.Mobile);
			Kind("96522345678", PhoneKind.Landline);
			Kind("9651801234", PhoneKind.Service);
			Kind("97433123456", PhoneKind.Mobile);
			Kind("97444123456", PhoneKind.Landline);
			Kind("9748001234", PhoneKind.Service);
			Kind("97336001234", PhoneKind.Mobile);
			Kind("97317001234", PhoneKind.Landline);
			Kind("97380123456", PhoneKind.Service);
			Kind("96892123456", PhoneKind.Mobile);
			Kind("96823123456", PhoneKind.Landline);
			Kind("96880071234", PhoneKind.Service);
			Kind("201001234567", PhoneKind.Mobile);
			Kind("20234567890", PhoneKind.Landline);
			Kind("208001234567", PhoneKind.Service);
			Kind("2010012345678", PhoneKind.Invalid);
			Kind("962790123456", PhoneKind.Mobile);
			Kind("96262001234", PhoneKind.Landline);
			Kind("96280012345", PhoneKind.Service);
			Kind("96288101234", PhoneKind.Service);
			Kind("14155552671", PhoneKind.Unknown);
			Kind("", PhoneKind.Unknown);
			Kind("12345", PhoneKind.Invalid);
			// The normaliser and the kind agree: a Saudi local landline written 012... is kept and labelled landline.
			Kind(PhoneNormalizer.Normalize("012 534 4444"), PhoneKind.Landline);
			Kind(PhoneNormalizer.Normalize("+971 4 234 5678"), PhoneKind.Landline);
			// As written in Google Maps (local numbers read in the user's country).
			Check("written 9200", PhoneNormalizer.ClassifyWritten("9200 12345") == PhoneKind.Service, PhoneNormalizer.ClassifyWritten("9200 12345").ToString());
			Check("written 800", PhoneNormalizer.ClassifyWritten("800 124 4444") == PhoneKind.Service, PhoneNormalizer.ClassifyWritten("800 124 4444").ToString());
			Check("written landline", PhoneNormalizer.ClassifyWritten("011 234 5678") == PhoneKind.Landline, PhoneNormalizer.ClassifyWritten("011 234 5678").ToString());
			Check("written mobile", PhoneNormalizer.ClassifyWritten("+966 55 957 7588") == PhoneKind.Mobile, PhoneNormalizer.ClassifyWritten("+966 55 957 7588").ToString());
			Check("written UAE landline", PhoneNormalizer.ClassifyWritten("04 234 5678", "971") == PhoneKind.Landline, PhoneNormalizer.ClassifyWritten("04 234 5678", "971").ToString());
			Check("written UAE 600", PhoneNormalizer.ClassifyWritten("600 52 2222", "971") == PhoneKind.Service, PhoneNormalizer.ClassifyWritten("600 52 2222", "971").ToString());
			Check("written short", PhoneNormalizer.ClassifyWritten("0501234") == PhoneKind.Invalid, PhoneNormalizer.ClassifyWritten("0501234").ToString());
			Check("written US", PhoneNormalizer.ClassifyWritten("+1 415 555 2671") == PhoneKind.Unknown, PhoneNormalizer.ClassifyWritten("+1 415 555 2671").ToString());
			Check("kind names", PhoneNormalizer.KindName(PhoneKind.Landline) == "landline" && PhoneNormalizer.KindName(PhoneKind.Unknown) == "");

			// ---- Pasted text ----
			Text("one per line", "0501234567\n0559876543\n0544444444", new[] { "966501234567", "966559876543", "966544444444" });
			Text("windows newlines and blanks", "0501234567\r\n\r\n  0559876543  \r\n", new[] { "966501234567", "966559876543" });
			Text("commas on one line", "0501234567,0559876543,0544444444", new[] { "966501234567", "966559876543", "966544444444" });
			Text("semicolons and spaces", "0501234567; 0559876543 ;0544444444", new[] { "966501234567", "966559876543", "966544444444" });
			Text("arabic comma", "0501234567، 0559876543، ٠٥٤٤٤٤٤٤٤٤", new[] { "966501234567", "966559876543", "966544444444" });
			Text("spaces between whole numbers", "0501234567 0559876543 0544444444", new[] { "966501234567", "966559876543", "966544444444" });
			Text("pipes and slashes", "0501234567|0559876543/0544444444", new[] { "966501234567", "966559876543", "966544444444" });
			Text("grouped numbers side by side", "050 123 4567 055 987 6543", new[] { "966501234567", "966559876543" });
			Text("mixed saudi formats", "0501234567\n966559876543\n+966544444444\n00966533333333\n522222222", new[] { "966501234567", "966559876543", "966544444444", "966533333333", "966522222222" });
			Text("name before", "Ahmed Ali 0501234567", new[] { "966501234567=Ahmed Ali" });
			Text("name after", "0501234567 Ahmed Ali", new[] { "966501234567=Ahmed Ali" });
			Text("name with colon", "سارة: ٠٥٥٩٨٧٦٥٤٣", new[] { "966559876543=سارة" });
			Text("arabic name after with dash", "0559876543 - محمد العتيبي", new[] { "966559876543=محمد العتيبي" });
			Text("tab separated from excel", "0501234567\tAhmed\n0559876543\tSara Ali", new[] { "966501234567=Ahmed", "966559876543=Sara Ali" });
			Text("excel name first", "Ahmed\t0501234567\nSara Ali\t+966 55 987 6543", new[] { "966501234567=Ahmed", "966559876543=Sara Ali" });
			Text("csv with header and extra columns", "Name,Phone,City\nAhmed,0501234567,Riyadh\n\"Sara Ali\",\"+966 55 987 6543\",Jeddah",
				new[] { "966501234567=Ahmed", "966559876543=Sara Ali" });
			Text("labels removed", "Name: Ahmed  Mobile: 0501234567\nجوال: 0559876543", new[] { "966501234567=Ahmed", "966559876543" });
			Text("several named per line", "Ahmed 0501234567, Sara 0559876543, Omar 0544444444",
				new[] { "966501234567=Ahmed", "966559876543=Sara", "966544444444=Omar" });
			Text("several named after", "0501234567 Ahmed, 0559876543 Sara", new[] { "966501234567=Ahmed", "966559876543=Sara" });
			Text("whatsapp group copy", "+966 50 123 4567, +966 55 987 6543, +971 50 111 2222, You",
				new[] { "966501234567", "966559876543", "971501112222" });
			Text("whatsapp chat export", "[17/12/2026, 10:15] Ahmed: call me on 0501234567\n17/12/2026, 10:16 - Sara: ok",
				new[] { "966501234567=Ahmed call me on" }, invalid: 0);
			Text("wa.me links", "https://wa.me/966501234567\nwa.me/+966559876543?text=hi", new[] { "966501234567", "966559876543" });
			Text("tel links", "tel:+966501234567", new[] { "966501234567" });
			Text("duplicates in paste", "0501234567\n966501234567\n+966 50 123 4567\n0559876543", new[] { "966501234567", "966559876543" }, duplicates: 2);
			Text("duplicate keeps the later name", "0501234567\n0501234567 Ahmed", new[] { "966501234567=Ahmed" }, duplicates: 1);
			Text("already in list", "0501234567\n0559876543", new[] { "966559876543" }, existing: 1, list: new[] { "+966501234567" });
			Text("already in list written locally", "966501234567", new string[0], existing: 1, list: new[] { "0501234567" });
			Text("invalid pieces", "0501234567\n12345678\n0501\nhello\n9200 00456", new[] { "966501234567" }, invalid: 2);
			Text("dates and times are ignored", "Meeting 17/12/2026 at 10:30\nRoom 12", new string[0], invalid: 0);
			Text("order numbers are not phones", "Order #1234567 for 0501234567", new[] { "966501234567=Order for" }, invalid: 1);
			Text("arabic-indic with spaces", "٠٥٠ ١٢٣ ٤٥٦٧", new[] { "966501234567" });
			Text("direction marks from whatsapp", "\u200E+966 50 123 4567\u200E \u200Fأحمد\u200F", new[] { "966501234567=أحمد" });
			Text("non-breaking spaces", "+966\u00A050\u00A0123\u00A04567", new[] { "966501234567" });
			Text("toll free is skipped", "800 244 4999\n0501234567", new[] { "966501234567" });
			Text("international list", "+1 (415) 555-2671\n+44 20 7946 0958\n+20 100 123 4567", new[] { "14155552671", "442079460958", "201001234567" });
			Text("bullets and numbering", "1. Ahmed - 0501234567\n2. Sara - 0559876543\n• Omar 0544444444",
				new[] { "966501234567=Ahmed", "966559876543=Sara", "966544444444=Omar" });
			Text("emoji around", "📞 0501234567 ✅", new[] { "966501234567" });
			Text("empty", "   \n\n", new string[0], 0, 0, 0);

			// Limit.
			ContactParseResult limited = Parse("0501234567\n0559876543\n0544444444", null, 2);
			Check("limit keeps the first rows", limited.Contacts.Count == 2 && limited.OverLimit == 1, Show(limited));

			// Volume: 20,000 mixed numbers in well under a second.
			System.Text.StringBuilder big = new System.Text.StringBuilder();
			for (int index = 0; index < 20000; index++)
			{
				big.Append(index % 3 == 0 ? "Client " + index + " 05" : index % 3 == 1 ? "+966 5" : "9665").Append((10000000 + index).ToString()).Append(index % 2 == 0 ? "\n" : ", ");
			}
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			ContactParseResult many = Parse(big.ToString());
			watch.Stop();
			Check("20000 numbers parsed", many.Contacts.Count + many.Duplicates == 20000, Show(new ContactParseResult()) + " count=" + many.Contacts.Count + " dup=" + many.Duplicates + " invalid=" + many.Invalid);
			Check("20000 numbers fast", watch.ElapsedMilliseconds < 1500, watch.ElapsedMilliseconds + " ms");

			// Key helper used by Google sync and group members.
			Check("key strips 00", ContactTextParser.NormalizeKey("00966501234567") == "966501234567");
			Check("key converts arabic digits", ContactTextParser.NormalizeKey("٩٦٦٥٠١٢٣٤٥٦٧") == "966501234567");

			// 1.0.18: never twice in one campaign run (RunOnce), whatever "Skip numbers already sent" says.
			YajesPlus.RunOnce once = new YajesPlus.RunOnce();
			Check("run once: first number is new", !once.Seen("966501234567") && once.Add("966501234567"));
			Check("run once: same number again is seen", once.Seen("966501234567") && !once.Add("966501234567"));
			Check("run once: + and spaces match", once.Seen("+966 50 123 4567"));
			Check("run once: 00 prefix matches", once.Seen("00966501234567"));
			Check("run once: arabic digits match", once.Seen("٩٦٦٥٠١٢٣٤٥٦٧"));
			Check("run once: other number is new", !once.Seen("966501234568"));
			Check("run once: group id kept", once.Add("12036304@g.us") && once.Seen("12036304@G.US") && !once.Seen("12036305@g.us"));
			Check("run once: empty never blocks", once.Add("") && once.Add("") && !once.Seen(""));
			Check("run once: count", once.Count == 2, once.Count.ToString());

			Console.WriteLine("passed " + passed + ", failed " + failures.Count + " (" + many.Contacts.Count + " of 20000 in " + watch.ElapsedMilliseconds + " ms)");
			foreach (string failure in failures)
			{
				Console.WriteLine("FAIL " + failure);
			}
			return failures.Count == 0 ? 0 : 1;
		}
	}
}
