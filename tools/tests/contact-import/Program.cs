using System;
using System.Collections.Generic;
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

namespace ContactImportTests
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
				return;
			}
			failures.Add(name + (detail.Length > 0 ? ": " + detail : ""));
		}

		private static ContactFileTable Csv(string text)
		{
			return ContactFileReader.Read(Encoding.UTF8.GetBytes(text));
		}

		private static string Show(ContactFileImportResult r)
		{
			return "valid=" + r.Contacts.Count + " existing=" + r.Existing + " invalid=" + r.Invalid + " dup=" + r.Duplicates + " optout=" + r.OptedOut + " all=" + r.All.Count + " rows=" + r.Rows;
		}

		// 1.0.21: saved group lists for group campaigns (ContactLists.cs).
		private static void GroupListTests()
		{
			DateTime now = new DateTime(2026, 12, 22, 21, 0, 0);
			ContactListData data = new ContactListData();
			const string a = "120363000000000001@g.us", b = "120363000000000002@g.us", c = "120363000000000003@g.us";
			GroupList vip = ContactLists.CreateGroupList(data, "  VIP   groups ", new[]
			{
				new GroupListItem { Id = a, Name = "Family" },
				new GroupListItem { Id = " " + a + " ", Name = "Family again" },
				new GroupListItem { Id = "", Name = "no id" },
				null,
				new GroupListItem { Id = b, Name = " Work " }
			}, now);
			Check("group list: name cleaned", vip.Name == "VIP groups", vip.Name);
			Check("group list: each group once, empty ids dropped, order kept", vip.Groups.Count == 2 && vip.Groups[0].Id == a && vip.Groups[1].Id == b && vip.Groups[1].Name == "Work", string.Join(",", vip.Groups.Select(g => g.Id)));
			Check("group list: id is its own (not a contact list id)", vip.Id.StartsWith("g") && vip.Id.Length == 13, vip.Id);
			Check("group list: name taken (case and spacing ignored)", ContactLists.GroupListNameTaken(data, "vip  GROUPS", null) && !ContactLists.GroupListNameTaken(data, "vip groups", vip.Id));
			ContactLists.Create(data, "Customers", new ContactListMember[0], now);
			Check("group list names are separate from contact list names", !ContactLists.GroupListNameTaken(data, "Customers", null) && !ContactLists.NameTaken(data, "VIP groups", null));
			bool threw = false;
			try { ContactLists.CreateGroupList(data, "   ", new GroupListItem[0], now); } catch (ArgumentException) { threw = true; }
			Check("group list: empty name refused", threw);

			AudienceSelection pick = new AudienceSelection { Mode = "pick", Groups = new List<string> { c, a, " " }, GroupLists = new List<string> { vip.Id, "gdeleted" } };
			AudienceSelection clean = ContactLists.Clean(pick, data);
			Check("clean: deleted group list dropped, picked groups kept", clean.GroupLists.Count == 1 && clean.GroupLists[0] == vip.Id && clean.Groups.Count == 2, string.Join(",", clean.GroupLists) + " / " + string.Join(",", clean.Groups));
			List<string> ids = ContactLists.ResolveGroups(clean, data);
			Check("resolve: picked groups first, then the list's, each once", ids.Count == 3 && ids[0] == c && ids[1] == a && ids[2] == b, string.Join(",", ids));
			Check("resolve: all groups -> null (every group)", ContactLists.ResolveGroups(new AudienceSelection { Mode = "all" }, data) == null);
			Check("resolve: nothing chosen -> empty", ContactLists.ResolveGroups(new AudienceSelection { Mode = "pick" }, data).Count == 0 && ContactLists.ResolveGroups(null, data).Count == 0);
			data.GroupLists.Remove(vip);
			Check("resolve: a remembered choice of a deleted list resolves to the picked groups only", ContactLists.ResolveGroups(ContactLists.Clean(pick, data), data).Count == 2);
			Check("old file without group lists reads as none", ContactLists.FindGroupList(new ContactListData { GroupLists = null }, "g1") == null);
		}

		private static int Main()
		{
			ContactFileTable table = Csv("Name,Mobile,City,Tags,Order\nAli,0501234567,Riyadh,vip,1\nSara,+966 55 111 2222,Jeddah,,2\nOmar,abc,Riyadh,new,3\nAli again,0501234567,Riyadh,vip,4\nNo number,,Dammam,,5\nBlocked,0559998888,Riyadh,,6\nKnown,0533334444,Riyadh,,7\n");
			ContactImportGuess guess = ContactFileImporter.Guess(table, "966", true);
			Check("guess header", guess.Mapping.HasHeader);
			Check("guess phone column", guess.Mapping.Phone == 1, guess.Mapping.Phone.ToString());
			Check("guess name column", guess.Mapping.Name == 0, guess.Mapping.Name.ToString());
			Check("guess city column", guess.Mapping.City == 2, guess.Mapping.City.ToString());
			Check("guess tags column", guess.Mapping.Tags == 3, guess.Mapping.Tags.ToString());
			Check("headers", guess.Headers.Length == 5 && guess.Headers[4] == "Order", string.Join("|", guess.Headers));
			Check("sample rows", guess.Sample.Count == 5 && guess.Sample[0][0] == "Ali", guess.Sample.Count.ToString());

			ContactFileImportResult r = ContactFileImporter.Import(table, new[] { "966533334444" }, 1000, "966", true, guess.Mapping, new[] { "0559998888" });
			Check("valid", r.Contacts.Count == 2, Show(r));
			Check("existing", r.Existing == 1, Show(r));
			Check("invalid (bad + empty)", r.Invalid == 2, Show(r));
			Check("duplicate", r.Duplicates == 1, Show(r));
			Check("opted out", r.OptedOut == 1, Show(r));
			Check("list has new + existing", r.All.Count == 3, Show(r));
			Check("counts add up", r.Contacts.Count + r.Existing + r.Invalid + r.Duplicates + r.OptedOut == r.Rows, Show(r));
			Check("city header renamed", r.ExtraHeaders.Contains(ContactFileImporter.CityHeader) && r.ExtraHeaders.Contains(ContactFileImporter.TagsHeader) && r.ExtraHeaders.Contains("Order"), string.Join("|", r.ExtraHeaders));
			int cityIndex = Array.IndexOf(r.ExtraHeaders, ContactFileImporter.CityHeader);
			Check("city value kept", r.Contacts[0].Extra[cityIndex] == "Riyadh");
			Check("number normalised", r.Contacts[0].Number == "966501234567", r.Contacts[0].Number);

			// User fixes the mapping: name column off, city mapped to "Order" column just to prove the override.
			ContactImportMapping fixedMap = new ContactImportMapping { HasHeader = true, Phone = 1, Name = -1, City = 4, Tags = -1 };
			ContactFileImportResult f = ContactFileImporter.Import(table, null, 1000, "966", true, fixedMap, null);
			Check("override: no name", f.Contacts.All(c => c.Name.Length == 0 || c.Name == f.Contacts[0].Name) && f.Contacts[0].Name.Length == 0, f.Contacts[0].Name);
			Check("override: Order becomes City", f.ExtraHeaders.Contains("City") && !f.ExtraHeaders.Contains("Order"), string.Join("|", f.ExtraHeaders));

			// Automatic import (old path, no mapping) behaves as before: empty rows are not counted as invalid.
			ContactFileImportResult auto = ContactFileImporter.Import(table, null, 1000, "966", true);
			Check("auto: same valid count", auto.Contacts.Count == 4 && auto.Duplicates == 1, Show(auto));
			Check("auto: rows without digits not invalid", auto.Invalid == 0, Show(auto));
			Check("auto: extra headers kept as in file", auto.ExtraHeaders.Contains("City") && auto.ExtraHeaders.Contains("Tags"), string.Join("|", auto.ExtraHeaders));

			// No header: columns are guessed from content; Arabic header words.
			ContactFileTable plain = Csv("0501234567,Ali\n0551112222,Sara\n");
			ContactImportGuess pg = ContactFileImporter.Guess(plain, "966", true);
			Check("no header", !pg.Mapping.HasHeader && pg.Mapping.Phone == 0 && pg.Mapping.Name == 1, pg.Mapping.HasHeader + " " + pg.Mapping.Phone + " " + pg.Mapping.Name);
			Check("no header sample includes first row", pg.Sample.Count == 2 && pg.Sample[0][0] == "0501234567");
			ContactFileTable arabic = Csv("الاسم,الجوال,المدينة,التصنيف\nعلي,0501234567,الرياض,مطاعم\n");
			ContactImportGuess ag = ContactFileImporter.Guess(arabic, "966", true);
			Check("arabic headers", ag.Mapping.HasHeader && ag.Mapping.Phone == 1 && ag.Mapping.Name == 0 && ag.Mapping.City == 2 && ag.Mapping.Tags == 3, ag.Mapping.Phone + " " + ag.Mapping.Name + " " + ag.Mapping.City + " " + ag.Mapping.Tags);

			// 1.0.19: Yaajes Data lead export: "Business Name" fills {NAME}; the WhatsApp link column is not a phone column.
			ContactFileTable yd = Csv("Business Name,Phone,WhatsApp,City,Sector,Google Maps Link\nMat3am Al Noor,+966 50 123 4567,https://wa.me/966501234567,Riyadh,Restaurant,https://maps.google.com/?cid=1\nCafe Two,0551112222,https://wa.me/966551112222,Jeddah,Cafe,https://maps.google.com/?cid=2\n");
			ContactImportGuess ydg = ContactFileImporter.Guess(yd, "966", true);
			Check("yaajes data: phone column", ydg.Mapping.Phone == 1, ydg.Mapping.Phone.ToString());
			Check("yaajes data: business name column", ydg.Mapping.Name == 0, ydg.Mapping.Name.ToString());
			ContactFileImportResult ydr = ContactFileImporter.Import(yd, null, 1000, "966", true, ydg.Mapping, null);
			Check("yaajes data: names filled", ydr.Contacts.Count == 2 && ydr.Contacts[0].Name == "Mat3am Al Noor" && ydr.Contacts[1].Name == "Cafe Two", Show(ydr));
			ContactFileImportResult yda = ContactFileImporter.Import(yd, null, 1000, "966", true, null, null);
			Check("yaajes data auto: names filled, links not read as phones", yda.Contacts.Count == 2 && yda.Contacts[0].Name == "Mat3am Al Noor" && yda.Duplicates == 0 && yda.ExtraHeaders.Contains("WhatsApp"), Show(yda) + " " + string.Join("|", yda.ExtraHeaders));
			ContactFileTable yda2 = Csv("#,اسم النشاط,رقم الجوال,واتساب,المدينة\n1,مطعم النور,0501234567,https://wa.me/966501234567,الرياض\n");
			ContactImportGuess ydg2 = ContactFileImporter.Guess(yda2, "966", true);
			Check("yaajes data arabic: phone and name", ydg2.Mapping.Phone == 2 && ydg2.Mapping.Name == 1 && ydg2.Mapping.City == 4, ydg2.Mapping.Phone + " " + ydg2.Mapping.Name + " " + ydg2.Mapping.City);
			ContactFileTable onlyLinks = Csv("Business Name,WhatsApp\nShop,https://wa.me/966501234567\n");
			ContactImportGuess olg = ContactFileImporter.Guess(onlyLinks, "966", true);
			Check("only a link column: still used for the number", olg.Mapping.Phone == 1, olg.Mapping.Phone.ToString());
			ContactFileImportResult olr = ContactFileImporter.Import(onlyLinks, null, 1000, "966", true, olg.Mapping, null);
			Check("only a link column: number read from the link", olr.Contacts.Count == 1 && olr.Contacts[0].Number == "966501234567" && olr.Contacts[0].Name == "Shop", Show(olr) + (olr.Contacts.Count > 0 ? " " + olr.Contacts[0].Number : ""));
			ContactFileTable outlook = Csv("First Name,Last Name,Company,Mobile Phone\nAli,Saleh,Acme,0501234567\n");
			ContactFileImportResult outr = ContactFileImporter.Import(outlook, null, 1000, "966", true, null, null);
			Check("person name wins over company", outr.Contacts.Count == 1 && outr.Contacts[0].Name.StartsWith("Ali"), outr.Contacts.Count > 0 ? outr.Contacts[0].Name : Show(outr));

			// 50k rows: preview stays quick.
			StringBuilder big = new StringBuilder("Name,Phone,City\n");
			for (int i = 0; i < 50000; i++)
			{
				big.Append("Person ").Append(i).Append(",05").Append((10000000 + i).ToString()).Append(",Riyadh\n");
			}
			ContactFileTable bigTable = Csv(big.ToString());
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			ContactImportGuess bg = ContactFileImporter.Guess(bigTable, "966", true);
			ContactFileImportResult br = ContactFileImporter.Import(bigTable, null, 100000, "966", true, bg.Mapping, null);
			watch.Stop();
			Check("50k rows imported", br.Contacts.Count == 50000, Show(br));
			Check("50k rows under 5 s", watch.ElapsedMilliseconds < 5000, watch.ElapsedMilliseconds + " ms");

			GroupListTests();
			Console.WriteLine("contact import tests: " + passed + " passed, " + failures.Count + " failed (50k rows: " + watch.ElapsedMilliseconds + " ms)");
			foreach (string failure in failures)
			{
				Console.WriteLine("FAIL " + failure);
			}
			return failures.Count == 0 ? 0 : 1;
		}
	}
}
