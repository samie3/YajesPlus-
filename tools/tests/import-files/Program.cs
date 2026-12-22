using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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

namespace ImportFilesTests
{
	internal static class Program
	{
		private static int passed;

		private static readonly List<string> failures = new List<string>();

		private static string samples = "samples";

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

		private static string Show(ContactFileImportResult result)
		{
			return result.Kind + ": " + string.Join(" | ", result.Contacts.Take(6).Select(c => c.Number + (c.Name.Length > 0 ? " (" + c.Name + ")" : "")))
				+ "  rows=" + result.Rows + " dup=" + result.Duplicates + " invalid=" + result.Invalid + " existing=" + result.Existing + " over=" + result.OverLimit;
		}

		/// <summary>Imports a sample file and checks its kind, contacts ("number" or "number=name", in order) and counts.</summary>
		private static ContactFileImportResult Expect(string file, string kind, string[] contacts, int duplicates = 0, int invalid = 0, int existing = 0, IEnumerable<string> already = null, int max = 50000)
		{
			ContactFileImportResult result;
			try
			{
				result = ContactFileImporter.Import(Path.Combine(samples, file), already, max);
			}
			catch (Exception exception)
			{
				Check(file, false, exception.GetType().Name + ": " + exception.Message);
				return null;
			}
			string shown = Show(result);
			Console.WriteLine("  " + file + " -> " + shown);
			Check(file + " kind", result.Kind == kind, shown);
			List<string> actual = result.Contacts.Select(c => c.Name.Length > 0 ? c.Number + "=" + c.Name : c.Number).ToList();
			Check(file + " contacts", actual.SequenceEqual(contacts), "got [" + string.Join(", ", actual) + "]");
			Check(file + " duplicates", result.Duplicates == duplicates, shown);
			Check(file + " invalid", result.Invalid == invalid, shown);
			Check(file + " existing", result.Existing == existing, shown);
			return result;
		}

		private static int Main(string[] args)
		{
			Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
			if (!Directory.Exists(samples))
			{
				samples = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "samples");
			}

			// Excel 2007+ with a header, numbers stored as numbers, an Arabic name, a repeated and an invalid number.
			ContactFileImportResult xlsx = Expect("contacts.xlsx", "xlsx",
				new[] { "966501234567=Ahmed Ali", "966551234567=سارة محمد", "966561112233=Omar" }, duplicates: 1, invalid: 1);
			if (xlsx != null)
			{
				Check("xlsx extra header", xlsx.ExtraHeaders.SequenceEqual(new[] { "City" }), string.Join(",", xlsx.ExtraHeaders));
				Check("xlsx extra value", xlsx.Contacts.Count > 1 && xlsx.Contacts[1].Extra.SequenceEqual(new[] { "جدة" }));
				Check("xlsx phone header", xlsx.PhoneHeader == "Mobile", xlsx.PhoneHeader);
			}
			// The real type comes from the bytes, not the name.
			Expect("excel-saved-as.csv", "xlsx",
				new[] { "966501234567=Ahmed Ali", "966551234567=سارة محمد", "966561112233=Omar" }, duplicates: 1, invalid: 1);
			// Numbers already in the list are counted, not added again. Since 1.0.19 (import wizard) a number repeated in the
			// file counts once as existing and the repeat as a duplicate, so every row is in exactly one count.
			Expect("contacts.xlsx", "xlsx", new[] { "966551234567=سارة محمد" }, duplicates: 1, invalid: 1, existing: 2,
				already: new[] { "+966 50 123 4567", "966501234567", "0561112233" });
			// Old Excel 97-2003 (BIFF8): Arabic header and names, a number cell, a text cell. (The formula cell has no cached
			// result because the sample was written by xlwt, so it is skipped; Excel itself always stores the result.)
			Expect("contacts.xls", "xls",
				new[] { "966501234567=خالد", "966551234567=Mona" }, invalid: 1);
			// Shared strings split over CONTINUE records.
			ContactFileImportResult big = Expect("big.xls", "xls",
				Enumerable.Range(1, 600).Select(i => "9665" + (10000000 + i).ToString("00000000") + "=اسم طويل للعميل رقم " + i).ToArray());
			// Windows-1256 Arabic CSV with semicolons and a quoted cell.
			Expect("arabic-1256.csv", "csv",
				new[] { "966501234567=أحمد", "966559876543=فهد", "966501112222=علي; الثاني" });
			// UTF-16 tab separated text with a UAE number.
			Expect("utf16-tab.txt", "csv", new[] { "966501112222=Lina", "971501234567=Sam" });
			// vCard: every phone of a card, folded lines, quoted-printable Arabic name.
			Expect("contacts.vcf", "vcf",
				new[] { "966502223333=Yousef Saad", "966114567890=Yousef Saad", "966554445555=Yousef Saad", "966566667777=نور" });
			// JSON objects (nested phone field) and a plain list of strings.
			Expect("contacts.json", "json", new[] { "966501010101=Ali", "966550202020=Huda" }, duplicates: 1);
			Expect("strings.json", "json", new[] { "966503030303", "966504040404" });
			// One number per line, no header.
			Expect("numbers.txt", "text", new[] { "966501234567", "966507654321", "966551231234" }, duplicates: 1);
			// Google Contacts CSV: two numbers in one cell, name from Given + Family when Name is empty.
			Expect("google.csv", "csv", new[] { "966501234567=Ahmed", "966559998888=Ahmed", "966567778888=Nora Saleh" });
			// An "Excel" export that is really an HTML table.
			Expect("web-export.xls", "html", new[] { "966502223333=Rami", "966503334444=Hala & Co" });
			// Free text: name and number in one cell.
			Expect("free-text.txt", "text", new[] { "966501234567=Ahmed", "966559876543=محمد" });
			// Row limit.
			Expect("numbers.txt", "text", new[] { "966501234567", "966507654321" }, duplicates: 1, max: 2);

			// Files written by Microsoft Excel itself (the app's own templates).
			string templates = Path.Combine(samples, "..", "..", "..", "..", "assets", "templets");
			foreach (string name in new[] { "SingleSenderTemplate.xls", "SingleSenderTemplate.xlsx" })
			{
				string file = Path.Combine(templates, name);
				if (!File.Exists(file))
				{
					Check(name + " present", false, file);
					continue;
				}
				ContactFileTable excel = ContactFileReader.Read(file);
				string first = excel.Rows.Count > 0 ? string.Join("|", excel.Rows[0]) : "";
				Console.WriteLine("  " + name + " -> " + excel.Kind + ": " + first.Replace("\n", " "));
				Check(name + " header", first.StartsWith("Mobile Number", StringComparison.Ordinal) && first.EndsWith("|Name", StringComparison.Ordinal), first);
			}

			// Separator detection.
			Check("sep comma", ContactFileReader.DetectSeparator("a,b\n1,2\n") == ',');
			Check("sep semicolon", ContactFileReader.DetectSeparator("a;b\n1,5;2\n") == ';');
			Check("sep tab", ContactFileReader.DetectSeparator("a\tb, c\n1\t2\n") == '\t');
			Check("sep none", ContactFileReader.DetectSeparator("0501234567\n0507654321\n") == '\0');
			// Unsupported binary file.
			bool threw = false;
			try
			{
				ContactFileReader.Read(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0, 0, 0, 0, 1, 2, 3 });
			}
			catch (ContactFileException exception)
			{
				threw = exception.Code == "unsupported";
			}
			Check("binary rejected", threw);
			Check("dialog filter all first", ContactFileReader.DialogFilter(false).StartsWith("All files (*.*)|*.*", StringComparison.Ordinal));
			Check("dialog filter ar all first", ContactFileReader.DialogFilter(true).StartsWith("كل الملفات (*.*)|*.*", StringComparison.Ordinal));

			// Template language from the text (Arabic letter share, [VARIABLES] ignored).
			Check("lang ar", YajesPlus.TextLanguage.Detect("{أهلًا|مرحبًا} [FIRST_NAME]، عرض خاص لك", "en") == "ar");
			Check("lang en", YajesPlus.TextLanguage.Detect("Hi [الاسم الأول], {20%|30%} off today", "ar") == "en");
			Check("lang mostly ar with brand", YajesPlus.TextLanguage.Detect("خصم 20% على منتجات Nike و Adidas اليوم فقط", "en") == "ar");
			Check("lang fallback", YajesPlus.TextLanguage.Detect("[NAME] 123 🎉", "ar") == "ar");
			// Built-in templates use {a|b} spintax only: no old [a|b] choices left.
			string templatesSource = File.ReadAllText(Path.Combine(samples, "..", "..", "..", "..", "YajesPlus", "YajesForm.Templates.cs"));
			int start = templatesSource.IndexOf("private static List<MessageTemplate> TemplateBuiltins()", StringComparison.Ordinal);
			int end = templatesSource.IndexOf("private static void TemplatesAddPair(", StringComparison.Ordinal);
			string builtins = start >= 0 && end > start ? templatesSource.Substring(start, end - start) : "";
			Check("builtins found", builtins.Length > 0);
			System.Text.RegularExpressions.Match oldChoice = System.Text.RegularExpressions.Regex.Match(builtins, "\\[[^\\]\\n\"]*\\|[^\\]\\n\"]*\\]");
			Check("builtins use {a|b}", !oldChoice.Success, oldChoice.Value);
			int pairs = System.Text.RegularExpressions.Regex.Matches(builtins, "TemplatesAddPair\\(list").Count;
			Check("builtins count", pairs >= 30, pairs.ToString());

			Console.WriteLine(passed + " passed, " + failures.Count + " failed");
			foreach (string failure in failures)
			{
				Console.WriteLine("FAIL " + failure);
			}
			return failures.Count == 0 ? 0 : 1;
		}
	}
}
