using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using YajesPlus.Backup;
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

// 1.0.28: the opt-out list in contacts.db and backup / restore in one file. A temporary data folder per test.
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

	private static string TempDir(string what)
	{
		string dir = Path.Combine(Path.GetTempPath(), "yajes-" + what + "-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		return dir;
	}

	private static List<BackupItem> Items(string data)
	{
		// The same names and kinds as YajesForm.Compliance.cs BackupItems(), in a test folder.
		return new List<BackupItem>
		{
			new BackupItem("contacts.db", Path.Combine(data, "SysFiles", "contacts.db"), BackupKind.Sqlite),
			new BackupItem("contact-lists.json", Path.Combine(data, "SysFiles", "contact-lists.json"), BackupKind.Json),
			new BackupItem("templates.json", Path.Combine(data, "SysFiles", "templates.json"), BackupKind.Json),
			new BackupItem("auto-numbers.json", Path.Combine(data, "SysFiles", "auto-numbers.json"), BackupKind.Json),
			new BackupItem("compliance.json", Path.Combine(data, "SysFiles", "compliance.json"), BackupKind.Json),
			new BackupItem("safety.json", Path.Combine(data, "SysFiles", "safety.json"), BackupKind.Json),
			new BackupItem("inbox.json", Path.Combine(data, "SysFiles", "inbox.json"), BackupKind.Json),
			new BackupItem("saved-views.json", Path.Combine(data, "SysFiles", "saved-views.json"), BackupKind.Json),
			new BackupItem("auto-reply-rules.json", Path.Combine(data, "WaAutoreplyRules.json"), BackupKind.Json),
			new BackupItem("general-settings.json", Path.Combine(data, "GeneralSettings_original.txt"), BackupKind.Json),
			new BackupItem("block-list.txt", Path.Combine(data, "BlockList.txt"), BackupKind.Text)
		};
	}

	private static string Read(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

	private static string Expect(Action action)
	{
		try
		{
			action();
			return "";
		}
		catch (BackupException error)
		{
			return error.Code;
		}
		catch (Exception error)
		{
			return "other: " + error.GetType().Name + " " + error.Message;
		}
	}

	/// <summary>A backup file with exactly these entries and this manifest (for the refusal tests).</summary>
	private static void WriteZip(string path, BackupManifest manifest, params (string name, byte[] data)[] entries)
	{
		using FileStream stream = new FileStream(path, FileMode.Create);
		using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create);
		foreach (var (name, data) in entries)
		{
			using Stream output = zip.CreateEntry(name).Open();
			output.Write(data, 0, data.Length);
		}
		if (manifest != null)
		{
			byte[] json = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(manifest));
			using Stream output = zip.CreateEntry(BackupArchive.ManifestName).Open();
			output.Write(json, 0, json.Length);
		}
	}

	private static BackupManifest ManifestFor(params (string name, byte[] data)[] entries)
	{
		BackupManifest manifest = new BackupManifest { AppVersion = "1.0.28", CreatedUtc = "2026-12-25T00:00:00Z" };
		foreach (var (name, data) in entries)
		{
			manifest.Entries.Add(new BackupManifestEntry { Name = name, Size = data.Length, Sha256 = BackupArchive.Sha256(data) });
		}
		return manifest;
	}

	private static int Main()
	{
		try
		{
			using (SQLiteConnection probe = new SQLiteConnection("Data Source=:memory:"))
			{
				probe.Open();
			}
			Check("native SQLite loads", true);
		}
		catch (Exception ex)
		{
			Check("native SQLite loads", false, ex.Message);
			return Finish();
		}

		// ---- the opt-out list in contacts.db ---------------------------------------------------------------------
		{
			string data = TempDir("optout");
			string db = Path.Combine(data, "contacts.db");
			ContactStore store = new ContactStore(db);
			store.Seed(new[] { new KeyValuePair<string, string>("966501234567", "Ahmed"), new KeyValuePair<string, string>("966502222222", "Sara") }, "manual");
			Check("a number written as 05.. is opted out under its E.164 key", store.SetOptOut("0501234567", true, "reply", "إلغاء"));
			Check("OptedOut sees it in every form", store.OptedOut("966501234567") && store.OptedOut("0501234567") && store.OptedOut("+966 50 123 4567"));
			Check("the contact row is flagged too (smart lists skip it)", store.Records().Single(r => r.E164 == "966501234567").OptOut);
			Check("the other contact is not", !store.Records().Single(r => r.E164 == "966502222222").OptOut && !store.OptedOut("966502222222"));
			Check("opting out twice changes nothing", !store.SetOptOut("+966501234567", true, "reply", "STOP"));
			Check("someone who is not a contact can opt out", store.SetOptOut("966509999999", true, "reply", "توقف") && store.OptedOut("966509999999"));
			Check("a WhatsApp linked id can opt out", store.SetOptOut("136322379415602@lid", true, "reply", "STOP") && store.OptOutKeySet().Contains("lid:136322379415602"));
			Check("a group can't be opted out", !store.SetOptOut("120363025246125486@g.us", true, "manual", ""));
			List<OptOutEntry> entries = store.OptOutEntries();
			Check("the list has three people", entries.Count == 3, string.Join(",", entries.Select(e => e.Key)));
			OptOutEntry ahmed = entries.Single(e => e.Key == "966501234567");
			Check("the list keeps the source, keyword, time and saved name", ahmed.Source == "reply" && ahmed.Detail == "إلغاء" && ahmed.At.EndsWith("Z") && ahmed.Name == "Ahmed", ahmed.Source + "|" + ahmed.Detail + "|" + ahmed.At + "|" + ahmed.Name);
			List<OptOutLogEntry> log = store.OptOutLog();
			Check("every opt-out is logged, newest first (also the repeat)", log.Count == 4 && log[0].Key == "lid:136322379415602" && log.Any(e => e.Action == "out-again" && e.Detail == "STOP"), string.Join(",", log.Select(e => e.Action + ":" + e.Key)));
			Check("allow again: removed from the list, flag cleared, logged with its source", store.SetOptOut("0501234567", false, "contacts", "") && !store.OptedOut("966501234567")
				&& !store.Records().Single(r => r.E164 == "966501234567").OptOut && store.OptOutLog(1)[0].Action == "in" && store.OptOutLog(1)[0].Source == "contacts");
			Check("the old two-argument SetOptOut still works (logged as manual)", true);
			store.SetOptOut("966502222222", true);
			Check("... and is on the list", store.OptedOut("966502222222") && store.OptOutLog(1)[0].Source == "manual");
			Check("the list survives reopening the database", new ContactStore(db).OptOutKeySet().SetEquals(new[] { "966502222222", "966509999999", "lid:136322379415602" }), string.Join(",", new ContactStore(db).OptOutKeySet()));

			// What the send paths read: SendExclusions built from the store (RunSingle, review, Broadcast).
			SendExclusions exclusions = new SendExclusions(new[] { "966577777777" }, new ContactStore(db).OptOutKeySet());
			string[] campaign = { "0502222222", "966501234567", "+966509999999", "136322379415602@lid", "966577777777", "966588888888" };
			List<string> sent = campaign.Where(number => !exclusions.Excludes(number)).ToList();
			Check("send path: opted-out (05 / + / lid) and blocked numbers are skipped, the allowed-again one is sent", sent.SequenceEqual(new[] { "966501234567", "966588888888" }), string.Join(",", sent));
		}

		// ---- a contacts.db from before 1.0.28 (opt_out column only) ------------------------------------------------
		{
			string data = TempDir("optout-old");
			string db = Path.Combine(data, "contacts.db");
			using (SQLiteConnection connection = new SQLiteConnection("Data Source=" + db + ";Version=3;Pooling=False;"))
			{
				connection.Open();
				using SQLiteCommand create = new SQLiteCommand("CREATE TABLE contacts (e164 TEXT PRIMARY KEY, name TEXT NOT NULL DEFAULT '', category TEXT NOT NULL DEFAULT '', address TEXT NOT NULL DEFAULT '', city TEXT NOT NULL DEFAULT '', website TEXT NOT NULL DEFAULT '', email TEXT NOT NULL DEFAULT '', rating TEXT NOT NULL DEFAULT '', reviews TEXT NOT NULL DEFAULT '', place_id TEXT NOT NULL DEFAULT '', link TEXT NOT NULL DEFAULT '', latitude TEXT NOT NULL DEFAULT '', longitude TEXT NOT NULL DEFAULT '', source TEXT NOT NULL DEFAULT '', first_import INTEGER NOT NULL DEFAULT 0, last_import INTEGER NOT NULL DEFAULT 0, opt_out INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL DEFAULT '', updated_at TEXT NOT NULL DEFAULT ''); INSERT INTO contacts (e164, name, opt_out, updated_at) VALUES ('966503333333', 'Old opt-out', 1, '2026-12-01T10:00:00Z'), ('966504444444', 'Fine', 0, '')", connection);
				create.ExecuteNonQuery();
			}
			ContactStore store = new ContactStore(db);
			Check("an opt-out from before 1.0.28 is on the new list", store.OptOutKeySet().Contains("966503333333") && !store.OptOutKeySet().Contains("966504444444"));
			Check("... with its old time", store.OptOutEntries().Single().At == "2026-12-01T10:00:00Z");
		}

		// ---- backup round trip -------------------------------------------------------------------------------------
		{
			string data = TempDir("backup-data");
			string out1 = TempDir("backup-out");
			List<BackupItem> items = Items(data);
			string sys = Path.Combine(data, "SysFiles");
			Directory.CreateDirectory(sys);
			ContactStore store = new ContactStore(Path.Combine(sys, "contacts.db"));
			store.Seed(new[] { new KeyValuePair<string, string>("966501111111", "One"), new KeyValuePair<string, string>("966502222222", "Two") }, "manual");
			store.SetOptOut("966502222222", true, "reply", "STOP");
			File.WriteAllText(Path.Combine(sys, "contact-lists.json"), "{\"lists\":[{\"id\":\"a\",\"name\":\"VIP\"}]}");
			File.WriteAllText(Path.Combine(sys, "templates.json"), "[{\"id\":\"tpl-1\",\"name\":\"عرض\",\"text\":\"مرحبا [الاسم الأول]\"}]", new UTF8Encoding(true));
			File.WriteAllText(Path.Combine(sys, "auto-numbers.json"), "{\"numbers\":[{\"number\":\"+966501111111\"}]}");
			File.WriteAllText(Path.Combine(sys, "compliance.json"), "{\"AppendOptOutLine\":false}");
			File.WriteAllText(Path.Combine(data, "BlockList.txt"), "966577777777\r\n");
			File.WriteAllText(Path.Combine(data, "GeneralSettings_original.txt"), "{\"countryCode\":\"966\"}");
			// safety.json, inbox.json, saved-views.json and the rules file do not exist: left out, not an error.
			string file = Path.Combine(out1, "backup" + BackupArchive.Extension);
			BackupManifest manifest = BackupArchive.Create(file, items, "1.0.28");
			Check("backup written", File.Exists(file) && manifest.Entries.Count == 7, manifest.Entries.Count.ToString());
			Check("missing files are left out", !manifest.Entries.Any(e => e.Name == "safety.json" || e.Name == "auto-reply-rules.json"));
			Check("no partial file left", Directory.GetFiles(out1).Length == 1);
			Check("manifest has app, format, version and time", manifest.App == "Yajes Plus" && manifest.Format == 1 && manifest.AppVersion == "1.0.28" && manifest.CreatedUtc.EndsWith("Z"));
			BackupCheck check = BackupArchive.Inspect(file, items);
			Check("the backup checks out", check.Ok, check.Error + " " + check.Detail);
			using (ZipArchive zip = ZipFile.OpenRead(file))
			{
				Check("never a WhatsApp session, licence or Google sign-in in the file", zip.Entries.All(e => e.FullName == BackupArchive.ManifestName || items.Any(i => i.Name == e.FullName)));
			}

			// Change everything after the backup.
			store.Seed(new[] { new KeyValuePair<string, string>("966503333333", "Three") }, "manual");
			store.SetOptOut("966502222222", false, "contacts", "");
			store.SetOptOut("966501111111", true, "manual", "");
			File.WriteAllText(Path.Combine(sys, "templates.json"), "[]");
			File.WriteAllText(Path.Combine(data, "BlockList.txt"), "");
			File.Delete(Path.Combine(sys, "contact-lists.json"));
			File.WriteAllText(Path.Combine(sys, "safety.json"), "{\"paused\":false}");

			string safety = Path.Combine(out1, "before-restore" + BackupArchive.Extension);
			List<string> restored = BackupArchive.Restore(file, items, safety, "1.0.28");
			Check("restore puts back every file of the backup", restored.Count == 7, string.Join(",", restored));
			ContactStore after = new ContactStore(Path.Combine(sys, "contacts.db"));
			Check("contacts are back as they were", after.Count() == 2 && after.Names()["966501111111"] == "One" && !after.Names().ContainsKey("966503333333"), after.Count().ToString());
			Check("the opt-out list is back as it was", after.OptOutKeySet().SetEquals(new[] { "966502222222" }) && after.OptedOut("966502222222") && !after.OptedOut("966501111111"));
			Check("the opt-out log is back (time and source kept)", after.OptOutLog().Count == 1 && after.OptOutLog()[0].Source == "reply" && after.OptOutLog()[0].Detail == "STOP");
			Check("templates are back byte for byte (Arabic, BOM)", File.ReadAllBytes(Path.Combine(sys, "templates.json")).SequenceEqual(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes("[{\"id\":\"tpl-1\",\"name\":\"عرض\",\"text\":\"مرحبا [الاسم الأول]\"}]"))));
			Check("a deleted list file is back", Read(Path.Combine(sys, "contact-lists.json")) == "{\"lists\":[{\"id\":\"a\",\"name\":\"VIP\"}]}");
			Check("block list is back", Read(Path.Combine(data, "BlockList.txt")) == "966577777777\r\n");
			Check("settings are back", Read(Path.Combine(sys, "compliance.json")) == "{\"AppendOptOutLine\":false}" && Read(Path.Combine(data, "GeneralSettings_original.txt")) == "{\"countryCode\":\"966\"}");
			Check("a file the backup doesn't have is left as it is", Read(Path.Combine(sys, "safety.json")) == "{\"paused\":false}");
			Check("the restored database keeps working (write, read)", after.SetOptOut("966509999999", true, "manual", "") && new ContactStore(Path.Combine(sys, "contacts.db")).OptOutKeySet().Count == 2);

			// The backup made before the restore holds the data as it was just before.
			BackupCheck safetyCheck = BackupArchive.Inspect(safety, items);
			Check("a backup of the current data was made before the restore", File.Exists(safety) && safetyCheck.Ok, safetyCheck.Error);
			string undoData = TempDir("backup-undo");
			List<BackupItem> undoItems = Items(undoData);
			BackupArchive.Restore(safety, undoItems, null, "1.0.28");
			ContactStore undo = new ContactStore(Path.Combine(undoData, "SysFiles", "contacts.db"));
			Check("... and it holds the data from just before the restore", undo.Count() == 3 && undo.OptOutKeySet().SetEquals(new[] { "966501111111" }) && Read(Path.Combine(undoData, "SysFiles", "templates.json")) == "[]"
				&& !File.Exists(Path.Combine(undoData, "SysFiles", "contact-lists.json")), undo.Count() + " " + string.Join(",", undo.OptOutKeySet()));
			Check("restore into an empty folder (a new PC) creates the files", File.Exists(Path.Combine(undoData, "BlockList.txt")) && File.Exists(Path.Combine(undoData, "SysFiles", "safety.json")));
		}

		// ---- a bad file is refused before anything changes ------------------------------------------------------
		{
			string data = TempDir("backup-refuse");
			string dir = TempDir("backup-files");
			List<BackupItem> items = Items(data);
			string sys = Path.Combine(data, "SysFiles");
			Directory.CreateDirectory(sys);
			File.WriteAllText(Path.Combine(sys, "templates.json"), "[\"live\"]");
			new ContactStore(Path.Combine(sys, "contacts.db")).Seed(new[] { new KeyValuePair<string, string>("966501111111", "Live") }, "manual");
			byte[] goodJson = Encoding.UTF8.GetBytes("[\"from backup\"]");

			string Refused(string name, Action<string> make)
			{
				string path = Path.Combine(dir, name + BackupArchive.Extension);
				make(path);
				string safety = Path.Combine(dir, name + "-safety" + BackupArchive.Extension);
				string code = Expect(() => BackupArchive.Restore(path, items, safety, "1.0.28"));
				Check(name + ": no backup of the current data is made for a refused file", !File.Exists(safety));
				Check(name + ": nothing changed", Read(Path.Combine(sys, "templates.json")) == "[\"live\"]" && new ContactStore(Path.Combine(sys, "contacts.db")).Count() == 1);
				return code;
			}

			Check("missing file", BackupArchive.Inspect(Path.Combine(dir, "nope" + BackupArchive.Extension), items).Error == "missing");
			Check("not a zip", Refused("not-zip", path => File.WriteAllText(path, "hello")) == "not-a-backup");
			Check("zip without a manifest", Refused("no-manifest", path => WriteZip(path, null, ("templates.json", goodJson))) == "no-manifest");
			Check("manifest that is not JSON", Refused("bad-manifest", path => WriteZip(path, null, (BackupArchive.ManifestName, Encoding.UTF8.GetBytes("{nope")))) == "bad-manifest");
			Check("another app's file", Refused("other-app", path => { BackupManifest m = ManifestFor(("templates.json", goodJson)); m.App = "Other"; WriteZip(path, m, ("templates.json", goodJson)); }) == "other-app");
			Check("a newer format", Refused("newer", path => { BackupManifest m = ManifestFor(("templates.json", goodJson)); m.Format = 99; WriteZip(path, m, ("templates.json", goodJson)); }) == "newer-format");
			Check("an empty backup", Refused("empty", path => WriteZip(path, ManifestFor())) == "empty");
			Check("a file name the app doesn't restore", Refused("unknown", path => WriteZip(path, ManifestFor(("Profiles.txt", goodJson)), ("Profiles.txt", goodJson))) == "unknown-file");
			Check("a path outside the data folder (../)", Refused("traversal", path => WriteZip(path, ManifestFor(("../templates.json", goodJson)), ("../templates.json", goodJson))) == "unknown-file");
			Check("the same file twice", Refused("twice", path => { BackupManifest m = ManifestFor(("templates.json", goodJson)); m.Entries.Add(m.Entries[0]); WriteZip(path, m, ("templates.json", goodJson)); }) == "duplicate");
			Check("a listed file missing from the zip", Refused("missing-entry", path => WriteZip(path, ManifestFor(("templates.json", goodJson)))) == "missing-file");
			Check("a changed file (hash)", Refused("tampered", path => WriteZip(path, ManifestFor(("templates.json", goodJson)), ("templates.json", Encoding.UTF8.GetBytes("[\"changed!!!!!\"]")))) == "changed");
			Check("broken JSON (hash right)", Refused("bad-json", path => { byte[] bad = Encoding.UTF8.GetBytes("[\"open"); WriteZip(path, ManifestFor(("templates.json", bad)), ("templates.json", bad)); }) == "bad-json");
			Check("a broken database (hash right)", Refused("bad-db", path => { byte[] bad = Encoding.UTF8.GetBytes("SQLite format 3\0 but not really a database file at all......"); WriteZip(path, ManifestFor(("contacts.db", bad), ("templates.json", goodJson)), ("contacts.db", bad), ("templates.json", goodJson)); }) == "bad-database");
			// One good file after one bad one: nothing of it is restored either (all checks run before any write).
			Check("good files in a refused backup are not restored either", Read(Path.Combine(sys, "templates.json")) == "[\"live\"]");
		}

		return Finish();
	}

	private static int Finish()
	{
		Console.WriteLine(Report.ToString());
		Console.WriteLine(passed + " passed, " + failures.Count + " failed");
		string reportPath = Environment.GetEnvironmentVariable("BACKUP_TEST_REPORT");
		if (!string.IsNullOrEmpty(reportPath))
		{
			File.WriteAllText(reportPath, "### Opt-out list and backup / restore\n\n" + passed + " passed, " + failures.Count + " failed\n\n" + Report, new UTF8Encoding(false));
		}
		return failures.Count == 0 ? 0 : 1;
	}
}
