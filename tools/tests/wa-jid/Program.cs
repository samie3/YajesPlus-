using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YajesPlus.Contacts;

namespace WaJidTests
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

		private static void Same(string name, string actual, string expected)
		{
			Check(name, actual == expected, "got '" + actual + "', expected '" + expected + "'");
		}

		private static int Main()
		{
			// Kinds.
			Check("c.us is a phone", WaJid.Kind("966571251400@c.us") == WaJidKind.Phone);
			Check("s.whatsapp.net is a phone", WaJid.Kind("966571251400@s.whatsapp.net") == WaJidKind.Phone);
			Check("device suffix is a phone", WaJid.Kind("966571251400:12@c.us") == WaJidKind.Phone);
			Check("@lid is a linked id", WaJid.Kind("136322379415602@lid") == WaJidKind.Lid);
			Check("lid with device suffix", WaJid.Kind("136322379415602:3@lid") == WaJidKind.Lid);
			Check("app lid key", WaJid.Kind("lid:136322379415602") == WaJidKind.Lid);
			Check("group (new id)", WaJid.Kind("120363041234567890@g.us") == WaJidKind.Group);
			Check("group (old id)", WaJid.Kind("966500000000-1600000000@g.us") == WaJidKind.Group);
			Check("status", WaJid.Kind("status@broadcast") == WaJidKind.Status);
			Check("broadcast list", WaJid.Kind("1600000000@broadcast") == WaJidKind.Broadcast);
			Check("channel", WaJid.Kind("120363000000000000@newsletter") == WaJidKind.Newsletter);
			Check("bare number typed by the user", WaJid.Kind("+966 55 326 5524") == WaJidKind.Phone);
			Check("empty", WaJid.Kind("  ") == WaJidKind.Empty && WaJid.Kind(null) == WaJidKind.Empty);
			Check("text", WaJid.Kind("hello") == WaJidKind.Other);
			Check("unknown server", WaJid.Kind("123@x.us") == WaJidKind.Other);

			// Phone numbers: only from phone ids.
			Same("phone of c.us", WaJid.Phone("966571251400@c.us"), "+966571251400");
			Same("phone of device id", WaJid.Phone("966571251400:12@c.us"), "+966571251400");
			Same("phone of s.whatsapp.net", WaJid.Phone("12052495785@s.whatsapp.net"), "+12052495785");
			Same("phone of a lid is empty (the 1.0.26 bug)", WaJid.Phone("136322379415602@lid"), "");
			Same("phone of a lid key is empty", WaJid.Phone("lid:136322379415602"), "");
			Same("phone of a group is empty", WaJid.Phone("120363041234567890@g.us"), "");
			Same("phone of a channel is empty", WaJid.Phone("120363000000000000@newsletter"), "");
			Same("phone of status is empty", WaJid.Phone("status@broadcast"), "");
			Same("00 prefix", WaJid.Phone("00966571251400"), "+966571251400");
			Same("Arabic digits", WaJid.Phone("+٩٦٦٥٧١٢٥١٤٠٠"), "+966571251400");

			// Linked id keys.
			Same("lid key", WaJid.LidKey("136322379415602@lid"), "lid:136322379415602");
			Same("lid key drops the device", WaJid.LidKey("136322379415602:7@lid"), "lid:136322379415602");
			Same("lid key of a key", WaJid.LidKey("lid:136322379415602"), "lid:136322379415602");
			Same("lid key of a phone is empty", WaJid.LidKey("966571251400@c.us"), "");
			Same("lid jid", WaJid.LidJid("lid:62547659120775"), "62547659120775@lid");

			// The owner's rows (24 Dec 2026): every one of these "numbers" is a linked id, +966571251400 is a number.
			foreach (string lid in new[] { "+136322379415602", "+152093432217803", "+62547659120775", "+252793252249852", "+22853638463708", "+18524345000130", "+242666424025108", "+168216722694345" })
			{
				Check("owner's row " + lid + " is a linked id", WaJid.LooksLikeLidDigits(lid));
			}
			Check("Saudi mobile is a number", !WaJid.LooksLikeLidDigits("+966571251400"));
			Check("Saudi mobile 05 is a number", !WaJid.LooksLikeLidDigits("0553265524"));
			Check("US number is a number", !WaJid.LooksLikeLidDigits("+12052495785"));
			Check("UAE number is a number", !WaJid.LooksLikeLidDigits("+971501234567"));
			Check("Egypt mobile is a number", !WaJid.LooksLikeLidDigits("+201001234567"));
			Check("Indonesian mobile (14 digits) is a number", !WaJid.LooksLikeLidDigits("+62812345678901"));
			Check("German long number is a number", !WaJid.LooksLikeLidDigits("+4915112345678"));
			Check("16 digits is never a number", WaJid.LooksLikeLidDigits("1234567890123456"));
			Check("@lid text is a linked id", WaJid.LooksLikeLidDigits("123@lid"));

			// PhoneNormalizer never accepts a linked id as a phone number (contacts store, campaigns).
			Same("normalizer rejects a lid's digits", PhoneNormalizer.Normalize("+136322379415602", "966", true), "");
			Same("normalizer rejects another lid", PhoneNormalizer.Normalize("+252793252249852", "966", true), "");
			Same("normalizer keeps a Saudi number", PhoneNormalizer.Normalize("+966571251400", "966", true), "966571251400");
			Same("normalizer keeps 05 numbers", PhoneNormalizer.Normalize("0553265524", "966", true), "966553265524");
			Same("normalizer keeps a US number", PhoneNormalizer.Normalize("+1 (205) 249-5785", "966", true), "12052495785");

			// A number written in a label (what 1.0.26 saved as the label of a linked id).
			Same("phone in label (Saudi, spaced)", WaJid.PhoneInText("+966 55 326 5524"), "+966553265524");
			Same("phone in label (US, brackets)", WaJid.PhoneInText("+1 (205) 249-5785"), "+12052495785");
			Same("phone in label with direction marks", WaJid.PhoneInText("\u2066+966 55 326 5524\u2069"), "+966553265524");
			Same("a name is not a phone", WaJid.PhoneInText("أنس النجار"), "");
			Same("a lid in a label is not a phone", WaJid.PhoneInText("+136322379415602"), "");
			Same("too short", WaJid.PhoneInText("12345"), "");

			// Labels and names.
			Same("[in] placeholder", WaJid.CleanName("[in]"), "");
			Same("[out] placeholder", WaJid.CleanName("[out]"), "");
			Same("group -in suffix", WaJid.CleanName("مجتمع رف الثقا-in"), "مجتمع رف الثقا");
			Same("-out suffix", WaJid.CleanName("Client-out"), "Client");
			Same("repeated WhatsApp name (owner's row)", WaJid.CleanName("أنس النجار TM (أنتيك) TM (أنتيك) TM (أنت"), "أنس النجار TM (أنتيك)");
			Same("repeated two words", WaJid.CleanName("Sara Shop Sara Shop"), "Sara Shop");
			Same("one word three times", WaJid.CleanName("TM TM TM"), "TM");
			Same("a real double name is kept", WaJid.CleanName("Ali Ali"), "Ali Ali");
			Same("a short last word is kept", WaJid.CleanName("Mohammed Mo"), "Mohammed Mo");
			Same("a phone as label is dropped", WaJid.CleanName("+966 55 326 5524"), "");
			Same("spaces and marks", WaJid.CleanName("  \u200fسارة \u00a0 "), "سارة");
			Same("user label kept", WaJid.CleanName("[in-client1]"), "[in-client1]");
			Same("plain name kept", WaJid.CleanName("Sara"), "Sara");

			// One rule for names: saved name, then verified business name, then profile name; never a phone number.
			Same("saved name first", WaJid.BestName("Saved", "Shop LLC", "push"), "Saved");
			Same("business name next", WaJid.BestName("", "Shop LLC", "push"), "Shop LLC");
			Same("profile name last", WaJid.BestName(null, "", "push"), "push");
			Same("formatted phone is never a name", WaJid.BestName("+966 55 326 5524", "", "Anas"), "Anas");
			Same("nothing", WaJid.BestName("", null, " "), "");

			// 1.0.28: messages from a WhatsApp view are accepted only from WhatsApp Web itself.
			Check("origin: WhatsApp Web", WaJid.IsWhatsAppWebOrigin("https://web.whatsapp.com/"));
			Check("origin: WhatsApp Web send link", WaJid.IsWhatsAppWebOrigin("https://WEB.whatsapp.com/send?phone=966500000000"));
			Check("origin: plain http refused", !WaJid.IsWhatsAppWebOrigin("http://web.whatsapp.com/"));
			Check("origin: look-alike host refused", !WaJid.IsWhatsAppWebOrigin("https://web.whatsapp.com.evil.example/"));
			Check("origin: other site refused", !WaJid.IsWhatsAppWebOrigin("https://example.com/web.whatsapp.com"));
			Check("origin: user info refused", !WaJid.IsWhatsAppWebOrigin("https://x@web.whatsapp.com/"));
			Check("origin: other port refused", !WaJid.IsWhatsAppWebOrigin("https://web.whatsapp.com:8443/"));
			Check("origin: empty refused", !WaJid.IsWhatsAppWebOrigin(null) && !WaJid.IsWhatsAppWebOrigin("") && !WaJid.IsWhatsAppWebOrigin("about:blank"));

			string report = "## WhatsApp id and name tests (1.0.27)\n\n" + passed + " of " + (passed + failures.Count) + " passed\n" + string.Join("", failures.Select(f => "\n- FAIL: " + f)) + "\n";
			Console.Write(report);
			string summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
			if (!string.IsNullOrEmpty(summary))
			{
				File.AppendAllText(summary, report);
			}
			return failures.Count == 0 ? 0 : 1;
		}
	}
}
