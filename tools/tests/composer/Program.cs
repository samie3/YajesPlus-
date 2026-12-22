using System;
using System.Collections.Generic;
using System.Linq;
using WASender.Models;
using YajesPlus;

namespace ComposerTests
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

		private static void Equal(string name, string expected, string actual)
		{
			Check(name, expected == actual, "expected [" + expected + "] got [" + actual + "]");
		}

		private static HashSet<string> All(string text, int runs = 400)
		{
			HashSet<string> seen = new HashSet<string>();
			Random rng = new Random(5);
			for (int i = 0; i < runs; i++)
			{
				seen.Add(MessageSpin.Spin(text, rng));
			}
			return seen;
		}

		private static int Main()
		{
			// Spintax
			HashSet<string> greet = All("{مساء الخير|مساء النور|أهلاً|أهلاً وسهلاً} يا صديقي");
			Check("arabic options all used", greet.SetEquals(new[] { "مساء الخير يا صديقي", "مساء النور يا صديقي", "أهلاً يا صديقي", "أهلاً وسهلاً يا صديقي" }), string.Join(" / ", greet));
			HashSet<string> nested = All("{Hi|Hello} {there|{dear|my} friend}");
			Check("nested gives 6", nested.Count == 6, string.Join(" / ", nested));
			Check("nested has 'Hello my friend'", nested.Contains("Hello my friend"));
			Check("count nested", MessageSpin.CountVariations("{Hi|Hello} {there|{dear|my} friend}") == 6, MessageSpin.CountVariations("{Hi|Hello} {there|{dear|my} friend}").ToString());
			Check("empty option", All("Hi{!|}").SetEquals(new[] { "Hi!", "Hi" }));
			Equal("braces without | stay", "{{column}} and {x}", MessageSpin.Spin("{{column}} and {x}", new Random(1)));
			Equal("unclosed brace stays", "price {a|b", MessageSpin.Spin("price {a|b", new Random(1)));
			Equal("no spintax untouched", "Hello [NAME]", MessageSpin.Spin("Hello [NAME]", new Random(1)));
			Check("token kept whole inside a group", All("{Hi [NAME|friend]|Hello}").SetEquals(new[] { "Hi [NAME|friend]", "Hello" }), string.Join(" / ", All("{Hi [NAME|friend]|Hello}")));
			Check("has spintax", MessageSpin.HasSpintax("{a|b}") && !MessageSpin.HasSpintax("{a}") && !MessageSpin.HasSpintax("[a|b]"));
			Check("multi-line option", All("{line one\nline two|short}").Count == 2);
			Equal("same seed same text", MessageSpin.Spin("{a|b|c|d|e|f} {1|2|3|4}", new Random(42)), MessageSpin.Spin("{a|b|c|d|e|f} {1|2|3|4}", new Random(42)));

			// Fill = markers + spintax + variables (what is sent and what the report shows)
			DateTime morning = new DateTime(2026, 12, 19, 9, 5, 0);
			DateTime evening = new DateTime(2026, 12, 19, 20, 0, 0);
			Equal("fill arabic name", "صباح الخير محمد", MessageVariables.Fill("[التحية] [الاسم الأول]", "محمد علي", "966551234567", null, 1, morning));
			Equal("fill evening greeting", "مساء الخير", MessageVariables.Fill("[التحية]", "", "", null, 1, evening));
			Equal("name fallback when empty", "Hello friend!", MessageVariables.Fill("Hello [NAME|friend]!", "", "", null, 1, morning));
			Equal("name fallback when present", "Hello Sara!", MessageVariables.Fill("Hello [NAME|friend]!", "Sara", "", null, 1, morning));
			Equal("arabic fallback", "أهلاً عميلنا العزيز", MessageVariables.Fill("أهلاً [الاسم|عميلنا العزيز]", null, null, null, 1, morning));
			Equal("no raw placeholder left", "Hi, see you", MessageVariables.Fill("Hi [NAME], see you", "", "", null, 1, morning));
			List<ParameterModel> columns = new List<ParameterModel> { new ParameterModel { ParameterName = "city", ParameterValue = "جدة" }, new ParameterModel { ParameterName = "offer", ParameterValue = "20%" } };
			Equal("columns and city", "خصم 20% في جدة", MessageVariables.Fill("خصم {{offer}} في [المدينة]", "", "", columns, 1, morning));
			string seeded = MessageVariables.Fill("{Hi|Hello|Hey} [NAME|there] {:)|!} [RANDOM]", "Ali", "1", null, 77, morning);
			Equal("same seed reproduces the sent text", seeded, MessageVariables.Fill("{Hi|Hello|Hey} [NAME|there] {:)|!} [RANDOM]", "Ali", "1", null, 77, morning));
			Check("spun and filled", !seeded.Contains("{") && !seeded.Contains("[") && seeded.Contains("Ali"), seeded);
			Equal("legacy KEY marker", "x", MessageVariables.Fill("{{ KEY :x}}", "", "", null, 1, morning));
			Check("seed differs per recipient", MessageSpin.SeedFor("c1", "966500000001") != MessageSpin.SeedFor("c1", "966500000002"));
			Check("uses name with fallback", MessageVariables.UsesName("Hi [NAME|friend]"));

			// Call button numbers
			string error;
			Equal("phone spaces and dashes", "+966551234567", MessageSpin.CleanButtonPhone("+966 55-123 4567", out error));
			Equal("phone arabic digits", "0551234567", MessageSpin.CleanButtonPhone("٠٥٥١٢٣٤٥٦٧", out error));
			Equal("phone 00 prefix", "+966551234567", MessageSpin.CleanButtonPhone("00966551234567", out error));
			Equal("phone tel:", "+15551234567", MessageSpin.CleanButtonPhone("tel:+1 (555) 123-4567", out error));
			Equal("phone letters rejected", "", MessageSpin.CleanButtonPhone("تن6666", out error));
			Equal("phone letters error", "chars", error);
			MessageSpin.CleanButtonPhone("12345", out error);
			Equal("phone short", "short", error);
			MessageSpin.CleanButtonPhone("+1234567890123456", out error);
			Equal("phone long", "long", error);
			MessageSpin.CleanButtonPhone("+96655+1234567", out error);
			Equal("plus only at start", "chars", error);
			MessageSpin.CleanButtonPhone("  ", out error);
			Equal("phone empty", "empty", error);

			// Link button addresses
			Equal("url bare domain", "https://example.com/offer", MessageSpin.CleanButtonUrl("example.com/offer", out error));
			Equal("url full", "http://shop.example.sa/a?b=1", MessageSpin.CleanButtonUrl("http://shop.example.sa/a?b=1", out error));
			Equal("url with space", "", MessageSpin.CleanButtonUrl("my site.com", out error));
			Equal("url javascript", "", MessageSpin.CleanButtonUrl("javascript:alert(1)", out error));
			Equal("url ftp", "", MessageSpin.CleanButtonUrl("ftp://example.com", out error));
			Equal("url no host dot", "", MessageSpin.CleanButtonUrl("localhost", out error));
			Equal("url arabic text", "", MessageSpin.CleanButtonUrl("اتصل", out error));

			Console.WriteLine(passed + " passed, " + failures.Count + " failed");
			foreach (string failure in failures)
			{
				Console.WriteLine("FAIL " + failure);
			}
			return failures.Count == 0 ? 0 : 1;
		}
	}
}
