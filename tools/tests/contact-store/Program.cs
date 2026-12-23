using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using YajesPlus.Contacts;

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

		string text = "### Contacts store and Maps import " + (failures.Count == 0 ? "PASSED (" + passed + ")" : "FAILED (" + failures.Count + " of " + (passed + failures.Count) + ")") + "\n\n" + Report;
		Console.WriteLine(text);
		string report = Environment.GetEnvironmentVariable("CONTACT_STORE_TEST_REPORT");
		if (!string.IsNullOrEmpty(report)) File.WriteAllText(report, text, Encoding.UTF8);
		return failures.Count == 0 ? 0 : 1;
	}
}
