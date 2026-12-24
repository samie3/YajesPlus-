using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using YajesPlus.Contacts;

namespace YajesPlus
{
	// ContactTextParser (linked for ContactLists.Key) reads these from the user's settings; the tests use the defaults.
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

// 1.0.24 (P1): central contacts store + Maps import. No app, no WhatsApp: a temporary contacts.db per test.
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

	private static ImportCandidate Lead(string title, string phone, string address = "King Fahd Rd, Al Olaya, Riyadh 12211, Saudi Arabia", string place = "")
	{
		return ContactImportPlanner.FromMapsLead(title, phone, "Dentist", address, "https://clinic.example", "info@clinic.example; x@y.example", "4.6", "120", place, "https://maps.google.com/?cid=1", "24.7", "46.6");
	}

	private static string TempDb()
	{
		string dir = Path.Combine(Path.GetTempPath(), "yajes-contact-store-" + Guid.NewGuid().ToString("N"));
		return Path.Combine(dir, "contacts.db");
	}

	private static int Main()
	{
		// ---- E.164 normalization of Saudi numbers -------------------------------------------------------------
		string[] forms = { "0501234567", "501234567", "966501234567", "+966 50 123 4567", "00966501234567", "+966 (0)50-123-4567", "٠٥٠١٢٣٤٥٦٧", "9660501234567" };
		foreach (string form in forms)
		{
			string e = PhoneNormalizer.Normalize(form, "966", true);
			Check("E.164 of '" + form + "' is 966501234567", e == "966501234567", e);
		}
		// ---- 1.0.26: one message per person across manual + smart lists -----------------------------------------
		{
			ContactListData lists = new ContactListData();
			lists.Lists.Add(new ContactList { Id = "manual", Name = "Manual", Members = new List<ContactListMember> { new ContactListMember { Phone = "0501234567", Name = "A" }, new ContactListMember { Phone = "0502222222", Name = "B" } } });
			lists.Lists.Add(new ContactList { Id = "smart", Name = "Smart", Members = new List<ContactListMember> { new ContactListMember { Phone = "966501234567", Name = "A" }, new ContactListMember { Phone = "+966 50 222 2222", Name = "B" } } });
			AudienceSelection both = new AudienceSelection { Lists = new List<string> { "manual", "smart" }, Add = new List<string> { "00966501234567" } };
			List<ContactListMember> sent = ContactLists.Resolve(both, new List<ContactListMember>(), lists);
			Check("dedupe: same Saudi number in manual + smart list + typed is sent once", sent.Count == 2, string.Join(",", sent.Select(m => m.Phone)));
			Check("dedupe: DistinctBySend folds 05.., 9665.., +966 5..", ContactLists.DistinctBySend(new[] { "0501234567", "966501234567", "+966 50 123 4567", "0503333333" }, x => x).Count == 2);
		}
		Check("toll-free 800 is not a phone", PhoneNormalizer.Normalize("8001234567", "966", true) == "");
		Check("unified 920012345 is not a phone", PhoneNormalizer.Normalize("920012345", "966", true) == "");
		Check("Riyadh landline 011 is kept", PhoneNormalizer.Normalize("0114567890", "966", true) == "966114567890");

		// ---- field mapping ---------------------------------------------------------------------------------------
		ImportCandidate lead = Lead("  Smile   Dental ", "+966 50 123 4567", place: "ChIJ123");
		Check("name is the trimmed title", lead.Name == "Smile Dental", lead.Name);
		Check("category mapped", lead.Fields.Category == "Dentist");
		Check("address mapped", lead.Fields.Address.StartsWith("King Fahd Rd"));
		Check("city from an English address", lead.Fields.City == "Riyadh", lead.Fields.City);
		Check("city from an Arabic address", ContactImportPlanner.CityFromAddress("طريق الملك فهد، العليا، الرياض 12211، السعودية") == "الرياض", ContactImportPlanner.CityFromAddress("طريق الملك فهد، العليا، الرياض 12211، السعودية"));
		Check("no city from a one-part address", ContactImportPlanner.CityFromAddress("Riyadh") == "");
		Check("first email only", lead.Fields.Email == "info@clinic.example", lead.Fields.Email);
		Check("website, rating, reviews, place id, link, coordinates mapped", lead.Fields.Website == "https://clinic.example" && lead.Fields.Rating == "4.6" && lead.Fields.Reviews == "120" && lead.Fields.PlaceId == "ChIJ123" && lead.Fields.Link.Length > 0 && lead.Fields.Latitude == "24.7" && lead.Fields.Longitude == "46.6");

		// ---- planning --------------------------------------------------------------------------------------------
		Dictionary<string, string> existing = new Dictionary<string, string> { ["966501234567"] = "Smile Dental", ["966551112222"] = "Dr. Ahmed", ["966561113333"] = "" };
		List<ImportCandidate> batch = new List<ImportCandidate>
		{
			Lead("smile  dental", "0501234567"),           // same person, same name (case / spaces)
			Lead("Bright Teeth Clinic", "+966551112222"),  // same number, other name -> conflict
			Lead("New Clinic", "0567778888"),              // new
			Lead("New Clinic copy", "966567778888"),       // the same new number again in the results
			Lead("Toll free", "800 123 4567"),             // not a phone
			Lead("Named now", "0561113333"),               // saved without a name -> same (takes the name)
			Lead("مركز الأسنان", "٠٥٤٢٢٢٣٣٣٣")             // Arabic digits, new
		};
		ImportPlan plan = ContactImportPlanner.Plan(batch, existing, "966");
		Check("plan: 2 new", plan.Count(ImportRowStatus.New) == 2, plan.Count(ImportRowStatus.New).ToString());
		Check("plan: 2 already there", plan.Count(ImportRowStatus.Same) == 2, plan.Count(ImportRowStatus.Same).ToString());
		Check("plan: 1 conflict", plan.Count(ImportRowStatus.Conflict) == 1);
		Check("plan: 1 not a phone", plan.Count(ImportRowStatus.Invalid) == 1);
		Check("plan: 1 twice in the results", plan.Count(ImportRowStatus.DuplicateInBatch) == 1);
		ImportPlanRow conflict = plan.Rows.First(r => r.Status == ImportRowStatus.Conflict);
		Check("conflict shows both names", conflict.ExistingName == "Dr. Ahmed" && conflict.Name == "Bright Teeth Clinic");
		Check("conflict keeps the saved name by default", ContactImportPlanner.FinalName(conflict, null) == "Dr. Ahmed");
		Check("conflict takes the Maps name when chosen", ContactImportPlanner.FinalName(conflict, new Dictionary<string, ConflictChoice> { [conflict.E164] = ConflictChoice.UseImported }) == "Bright Teeth Clinic");
		Check("Arabic name folding (alef / taa marbuta / yaa)", ContactImportPlanner.SameName("مؤسسة أحمد العلي", "مؤسسه احمد العلى"));

		// ---- 1.0.26 rule lists (pure) -----------------------------------------------------------------------------
		DateTime utc = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);
		List<ContactRecord> people = new List<ContactRecord>
		{
			new ContactRecord { E164 = "966501111111", Name = "Smile Dental", City = "Riyadh", Category = "Dentist", Source = "maps", Tags = "dentists in Riyadh", CreatedAt = "2026-12-23T08:00:00Z" },
			new ContactRecord { E164 = "966502222222", Name = "مركز الأسنان", City = "الرياض", Category = "طبيب أسنان", Source = "maps", Tags = "عيادات,VIP", CreatedAt = "2026-11-01T08:00:00Z" },
			new ContactRecord { E164 = "966503333333", Name = "Ahmed", City = "jeddah ", Category = "", Source = "contacts-list", Tags = "", CreatedAt = "2026-12-20T08:00:00Z" },
			new ContactRecord { E164 = "966504444444", Name = "Opted out", City = "Riyadh", Category = "Dentist", Source = "maps", Tags = "", CreatedAt = "2026-12-23T08:00:00Z", OptOut = true }
		};
		Check("rule: city matches case and spaces", ContactRules.Members(people, new ContactListRule { City = "JEDDAH" }, utc).Select(m => m.Phone).SequenceEqual(new[] { "966503333333" }));
		Check("rule: Arabic city folds (ال / spaces)", ContactRules.Members(people, new ContactListRule { City = "الرياض " }, utc).Count == 1);
		Check("rule: opted-out contacts never match", ContactRules.Members(people, new ContactListRule { Category = "dentist" }, utc).Count == 1);
		Check("rule: source", ContactRules.Members(people, new ContactListRule { Source = "maps" }, utc).Count == 2);
		Check("rule: tag in a comma list", ContactRules.Members(people, new ContactListRule { Tag = "vip" }, utc).Select(m => m.Phone).SequenceEqual(new[] { "966502222222" }));
		Check("rule: added in the last 7 days", ContactRules.Members(people, new ContactListRule { AddedDays = 7 }, utc).Count == 2);
		Check("rule: conditions combine (AND)", ContactRules.Members(people, new ContactListRule { Source = "maps", AddedDays = 7 }, utc).Select(m => m.Phone).SequenceEqual(new[] { "966501111111" }));
		Check("rule: words in name / category / city", ContactRules.Members(people, new ContactListRule { Text = "smile riyadh" }, utc).Count == 1);
		Check("rule: an empty rule matches nobody", ContactRules.Members(people, new ContactListRule(), utc).Count == 0);
		bool refused = false;
		try { ContactRules.Clean(new ContactListRule { City = "  " }, (en, ar) => en); } catch (InvalidOperationException ex) { refused = ex.Message.StartsWith("Choose at least one condition"); }
		Check("rule: saving an empty rule gives a plain message", refused);
		Check("rule: days are capped", ContactRules.Clean(new ContactListRule { AddedDays = 99999 }, (en, ar) => en).AddedDays == ContactRules.MaxAddedDays);
		List<ContactFacet> cities = ContactRules.Facet(people, r => new[] { r.City });
		Check("facets: one entry per folded value, opted-out left out", cities.Count == 3 && cities.First(f => f.Value == "Riyadh").Count == 1, string.Join("|", cities.Select(f => f.Value + "=" + f.Count)));
		Check("facets: tags split", ContactRules.Facet(people, r => ContactRules.SplitTags(r.Tags)).Count == 3);
		Check("list key: phone -> E.164, other text kept as typed", ContactStore.ListKey("0501234567", "966", true) == "966501234567" && ContactStore.ListKey("call me", "966", true) == "raw:call me" && ContactStore.ListKey("  ", "966", true) == "");
		Check("tags cleaned (no commas)", ContactStore.CleanTag(" a, b ") == "a b");

		// ---- store: seed, commit, re-import, history, opt-out ----------------------------------------------------
		string db = TempDb();
		try
		{
			ContactStore store = new ContactStore(db);
			int seeded = store.Seed(existing.Select(p => new KeyValuePair<string, string>(p.Key, p.Value)), "manual");
			Check("seed copies the old contacts", seeded == 3 && store.Count() == 3, seeded + "/" + store.Count());
			Check("seed twice adds nobody", store.Seed(existing.Select(p => new KeyValuePair<string, string>(p.Key, p.Value)), "manual") == 0 && store.Count() == 3);
			store.SetOptOut("966551112222", true);

			ImportPlan first = ContactImportPlanner.Plan(batch, store.Names(), "966");
			int calls = 0;
			ContactImportResult r1 = store.Commit(first, new Dictionary<string, ConflictChoice> { ["966551112222"] = ConflictChoice.UseImported }, "maps", "dentists in Riyadh", "job-1", "Maps: dentists", (done, total) => calls++);
			Check("commit adds the 2 new people", r1.Record.Added == 2 && store.Count() == 5, r1.Record.Added + " / " + store.Count());
			Check("commit renames the conflict the user chose + the unnamed contact", r1.Record.Updated == 2, r1.Record.Updated.ToString());
			Check("commit counts the unchanged", r1.Record.Unchanged == 1, r1.Record.Unchanged.ToString());
			Check("commit counts not-a-phone and duplicates", r1.Record.Invalid == 1 && r1.Record.Duplicates == 1);
			Check("members for the Audience list = every usable number once", r1.Members.Count == 5 && r1.Members.Select(m => m.Key).Distinct().Count() == 5);
			Check("progress reported", calls >= 1);
			Check("new contact keeps its source", store.Source("966567778888") == "maps");
			Check("old contact keeps its source", store.Source("966501234567") == "manual");
			ContactFields fields = store.Fields("966567778888");
			Check("new contact has every Maps field", fields != null && fields.City == "Riyadh" && fields.Category == "Dentist" && fields.Email == "info@clinic.example" && fields.Website.Length > 0 && fields.Link.Length > 0);
			Check("existing contact gets empty fields filled", store.Fields("966501234567").Website == "https://clinic.example");
			Check("conflict renamed as chosen", store.Names()["966551112222"] == "Bright Teeth Clinic");
			Check("opt-out kept through an import", store.OptedOut("966551112222"));

			ImportPlan again = ContactImportPlanner.Plan(batch, store.Names(), "966");
			Check("re-running the same search: nothing new in the preview", again.Count(ImportRowStatus.New) == 0, again.Count(ImportRowStatus.New).ToString());
			ContactImportResult r2 = store.Commit(again, null, "maps", "dentists in Riyadh", "job-1");
			Check("re-running the same import adds no copies", r2.Record.Added == 0 && store.Count() == 5, r2.Record.Added + " / " + store.Count());
			Check("re-running with the saved name kept changes no name", r2.Record.Updated == 0);

			// A stale preview: the number was added by another import after the preview was made.
			ImportPlan stale = ContactImportPlanner.Plan(new[] { Lead("Late Clinic", "0599990000") }, new Dictionary<string, string>(), "966");
			store.Commit(ContactImportPlanner.Plan(new[] { Lead("Someone Else", "0599990000") }, store.Names(), "966"), null, "maps", "other", "job-2");
			ContactImportResult r3 = store.Commit(stale, null, "maps", "late", "job-3");
			Check("a stale preview never duplicates and keeps the saved name", r3.Record.Added == 0 && store.Names()["966599990000"] == "Someone Else" && r3.Record.ConflictsKept == 1, r3.Record.Added + "/" + r3.Record.ConflictsKept);

			List<ContactImportRecord> history = store.Imports();
			Check("import history lists every import, newest first", history.Count == 4 && history[0].Label == "late" && history[3].Label == "dentists in Riyadh", history.Count.ToString());
			Check("history keeps source, search, list and counts", history[3].Source == "maps" && history[3].SourceRef == "job-1" && history[3].ListName == "Maps: dentists" && history[3].Added == 2 && history[3].Total == batch.Count);
			Check("history survives reopening the database", new ContactStore(db).Imports().Count == 4);

			// ---- 1.0.26: the Contacts list kept in the store -----------------------------------------------------
			Check("rows of the older store start in the list", store.ListRows().Count == store.Count(), store.ListRows().Count + "/" + store.Count());
			ContactImportResult tagged = store.Commit(ContactImportPlanner.Plan(new[] { Lead("Tagged", "0588880000"), Lead("Smile Dental", "0501234567") }, store.Names(), "966"), null, "maps", "tag run", "job-4", "", null, "Riyadh dentists");
			ContactImportResult tagged2 = store.Commit(ContactImportPlanner.Plan(new[] { Lead("Smile Dental", "0501234567") }, store.Names(), "966"), null, "maps", "tag run", "job-4", "", null, "Riyadh dentists");
			string smileTags = store.Records().First(r => r.E164 == "966501234567").Tags;
			Check("tag added once to new and existing contacts", smileTags == "Riyadh dentists" && store.Records().First(r => r.E164 == "966588880000").Tags == "Riyadh dentists", smileTags);
			long rev = store.ListRevision();
			Check("an import that adds people moves the list revision", rev >= 1, rev.ToString());

			List<ContactListRow> list = new List<ContactListRow>
			{
				new ContactListRow { Key = ContactStore.ListKey("+966 50 123 4567", "966", true), Phone = "+966 50 123 4567", Name = "Smile", City = "Riyadh", Extra = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("City", "Riyadh"), new KeyValuePair<string, string>("Offer", "20%") } },
				new ContactListRow { Key = ContactStore.ListKey("0577770000", "966", true), Phone = "0577770000", Name = "Walk-in" },
				new ContactListRow { Key = ContactStore.ListKey("ext. 12", "966", true), Phone = "ext. 12", Name = "Typed text" },
				new ContactListRow { Key = ContactStore.ListKey("966577770000", "966", true), Phone = "966577770000", Name = "same number again" }
			};
			HashSet<string> keys = store.SyncList(list, store.ListRows().Select(r => r.Key).ToList(), new List<string> { "City", "Offer" });
			List<ContactListRow> back = store.ListRows();
			Check("sync: the list is exactly the rows given, in order, each number once", back.Select(r => r.Key).SequenceEqual(new[] { "966501234567", "966577770000", "raw:ext. 12" }), string.Join(",", back.Select(r => r.Key)));
			Check("sync: number kept as shown, name and extra columns kept", back[0].Phone == "+966 50 123 4567" && back[0].Name == "Smile" && back[0].Extra.Count == 2 && back[0].Extra[1].Value == "20%");
			Check("sync: extra column headers kept", store.ListColumns().SequenceEqual(new[] { "City", "Offer" }));
			Check("sync: removed contacts are kept (not deleted) and counted", store.RemovedCount() == store.Records().Count(r => !r.InList) && store.RemovedCount() > 0 && store.Names().ContainsKey("966567778888"), store.RemovedCount().ToString());
			Check("sync: a typed text row is not a contact", store.Count() == store.Names().Count && !store.Names().ContainsKey("raw:ext. 12"));
			Check("sync: opt-out survives the list sync", store.OptedOut("966551112222"));
			// Another process (the daily Maps refresh) adds someone; the app's next sync must not drop them.
			store.Commit(ContactImportPlanner.Plan(new[] { Lead("Background add", "0566660000") }, store.Names(), "966"), null, "maps", "daily", "auto:job:j1", "", null, "daily");
			store.SyncList(list.Take(2).ToList(), keys, new List<string>());
			List<string> after = store.ListRows().Select(r => r.Key).ToList();
			Check("sync: rows another writer added stay in the list", after.Contains("966566660000"), string.Join(",", after));
			Check("sync: a row the app removed leaves the list", !after.Contains("raw:ext. 12"));
			int removed = store.RemovedCount();
			Check("restore puts every removed contact back", store.RestoreRemoved() == removed && store.RemovedCount() == 0 && store.ListRows().Count == store.Records().Count + 1);

			int queued = store.EnqueueListAdds("Riyadh dentists", new[] { new KeyValuePair<string, string>("966501234567", "Smile"), new KeyValuePair<string, string>("966588880000", "Tagged") });
			var pending = store.PendingListAdds();
			Check("list queue keeps additions until applied", queued == 2 && pending.Count == 2 && pending[0].Item2 == "Riyadh dentists");
			store.MarkListAddsApplied(pending.Max(p => p.Item1));
			Check("applied additions are not given again", store.PendingListAdds().Count == 0);
			Check("outside-list seed: in the store, not in the list", store.SeedOutsideList(new[] { new KeyValuePair<string, string>("966599991111", "List only") }, "list") == 1 && !store.ListRows().Any(r => r.Key == "966599991111") && store.Names().ContainsKey("966599991111"));
			Check("rule list over the store", ContactRules.Members(store.Records(), new ContactListRule { Tag = "Riyadh dentists" }, DateTime.UtcNow).Count == 2);
		}
		catch (DllNotFoundException ex)
		{
			// Only off Windows / x64 (no native SQLite for this machine); CI runs on Windows where it loads.
			Check("native SQLite loads", false, ex.Message.Split('\n')[0]);
		}
		finally
		{
			try { System.Data.SQLite.SQLiteConnection.ClearAllPools(); Directory.Delete(Path.GetDirectoryName(db), true); } catch (Exception) { }
		}

		// ---- 1.0.26: a contacts.db written by 1.0.24 / 1.0.25 opens with every row kept and in the list ------------
		string oldDb = TempDb();
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(oldDb));
			using (var c = new System.Data.SQLite.SQLiteConnection("Data Source=" + oldDb + ";Version=3;Pooling=False;"))
			{
				c.Open();
				foreach (string sql in new[] {
					"CREATE TABLE contacts (e164 TEXT PRIMARY KEY, name TEXT NOT NULL DEFAULT '', category TEXT NOT NULL DEFAULT '', address TEXT NOT NULL DEFAULT '', city TEXT NOT NULL DEFAULT '', website TEXT NOT NULL DEFAULT '', email TEXT NOT NULL DEFAULT '', rating TEXT NOT NULL DEFAULT '', reviews TEXT NOT NULL DEFAULT '', place_id TEXT NOT NULL DEFAULT '', link TEXT NOT NULL DEFAULT '', latitude TEXT NOT NULL DEFAULT '', longitude TEXT NOT NULL DEFAULT '', source TEXT NOT NULL DEFAULT '', first_import INTEGER NOT NULL DEFAULT 0, last_import INTEGER NOT NULL DEFAULT 0, opt_out INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL DEFAULT '', updated_at TEXT NOT NULL DEFAULT '')",
					"INSERT INTO contacts (e164, name, city, source, opt_out) VALUES ('966501234567', 'Old one', 'Riyadh', 'maps', 0), ('966551112222', 'Old two', '', 'contacts-list', 1)" })
				{
					using var cmd = new System.Data.SQLite.SQLiteCommand(sql, c);
					cmd.ExecuteNonQuery();
				}
			}
			ContactStore upgraded = new ContactStore(oldDb);
			List<ContactListRow> rows = upgraded.ListRows();
			Check("upgrade: every old row kept and shown in the list", upgraded.Count() == 2 && rows.Count == 2 && rows[0].Name == "Old one" && rows[0].Phone == "966501234567", rows.Count.ToString());
			Check("upgrade: opt-out and fields kept", upgraded.OptedOut("966551112222") && upgraded.Fields("966501234567").City == "Riyadh");
			Check("upgrade: opening again changes nothing", new ContactStore(oldDb).ListRows().Count == 2);
		}
		catch (DllNotFoundException ex)
		{
			Check("native SQLite loads (upgrade test)", false, ex.Message.Split('\n')[0]);
		}
		finally
		{
			try { System.Data.SQLite.SQLiteConnection.ClearAllPools(); Directory.Delete(Path.GetDirectoryName(oldDb), true); } catch (Exception) { }
		}

		string text = "### Contacts store and Maps import " + (failures.Count == 0 ? "PASSED (" + passed + ")" : "FAILED (" + failures.Count + " of " + (passed + failures.Count) + ")") + "\n\n" + Report;
		Console.WriteLine(text);
		string report = Environment.GetEnvironmentVariable("CONTACT_STORE_TEST_REPORT");
		if (!string.IsNullOrEmpty(report)) File.WriteAllText(report, text, Encoding.UTF8);
		return failures.Count == 0 ? 0 : 1;
	}
}
