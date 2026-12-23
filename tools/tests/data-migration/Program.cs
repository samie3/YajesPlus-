using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using YajesPlus;

// Tests for the one-time copy of the user's data from %ProgramData%\YajesPlus to %LocalAppData%\YajesPlus\Data (1.0.22).
// Each case builds an "old" folder with the files 1.0.21 keeps (accounts db, WhatsApp session in a WebView2 profile,
// settings, Google Maps leads, a SQLite WAL file, browser caches) in a temp folder and runs DataMigration.Resolve.
internal static class Program
{
	private static int failures;

	private static int passed;

	private static readonly StringBuilder Report = new StringBuilder();

	private static readonly bool Windows = Path.DirectorySeparatorChar == '\\';

	private static int Main()
	{
		string root = Path.Combine(Path.GetTempPath(), "yajes-data-migration-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(root);
		try
		{
			Run(root, "fresh profile (no old data)", FreshProfile);
			Run(root, "fresh profile with only the old auto-reply rules file", FreshWithRulesFile);
			Run(root, "copy: same content, caches skipped, old folder untouched, marker", CopiesEverything);
			Run(root, "second start uses the new folder and copies nothing again", SecondStartIsReady);
			Run(root, "deferred while a campaign is unfinished (old folder used, nothing created)", DeferredWhenBlocked);
			Run(root, "failure during the copy: old folder used, no half copy left, retried next start", FailureFallsBack);
			Run(root, "gives up after 3 failed attempts, keeps the old folder", GivesUpAfterThree);
			Run(root, "failure in the check step leaves no new folder", VerifyFailureLeavesNothing);
			Run(root, "leftover unfinished copy from a crash is removed", LeftoverTempRemoved);
			Run(root, "a new folder without marker is kept aside, not overwritten", UnmarkedFolderKeptAside);
			Run(root, "sending queue: same file, same content, active campaign blocks the copy", SendQueueUntouched);
			Run(root, "vendor redirect: Path.Combine(ProgramData, full path) is the full path", VendorRedirect);
			if (Windows)
			{
				Run(root, "Windows: a session file deeper than 260 characters is copied", LongPathCopied);
			}
		}
		catch (Exception ex)
		{
			Fail("unexpected: " + ex);
		}
		string summary = (failures == 0 ? "PASSED" : "FAILED (" + failures + ")") + " data migration tests, " + passed + " checks passed\n" + Report;
		Console.WriteLine(summary);
		string outFile = Environment.GetEnvironmentVariable("DATA_MIGRATION_TEST_REPORT");
		if (!string.IsNullOrEmpty(outFile))
		{
			File.WriteAllText(outFile, summary);
		}
		DataMigration.TestHook = null;
		try { Directory.Delete(root, true); } catch { }
		return failures == 0 ? 0 : 1;
	}

	private sealed class Case
	{
		public string Old;
		public string Local;
		public string New;
		public string Rules;
		public List<string> Log = new List<string>();

		public DataMigrationResult Resolve(Func<string> block = null)
		{
			return DataMigration.Resolve(New, new[] { Path.Combine(Path.GetDirectoryName(Old), "missing-first"), Old },
				new[] { new KeyValuePair<string, string>(Rules, "WaAutoreplyRules.json") }, block ?? (() => null), "1.0.22", Log.Add);
		}
	}

	private static void Run(string root, string name, Action<Case> test)
	{
		string dir = Path.Combine(root, "c" + Guid.NewGuid().ToString("N").Substring(0, 6));
		Case c = new Case
		{
			Old = Path.Combine(dir, "ProgramData", "YajesPlus"),
			Local = Path.Combine(dir, "Local", "YajesPlus"),
			Rules = Path.Combine(dir, "ProgramData", "WaAutoreplyRules.json"),
		};
		c.New = Path.Combine(c.Local, "Data");
		Directory.CreateDirectory(Path.Combine(dir, "ProgramData"));
		Directory.CreateDirectory(c.Local);
		int before = failures;
		DataMigration.TestHook = null;
		try
		{
			test(c);
		}
		catch (Exception ex)
		{
			Fail(name + ": " + ex);
		}
		DataMigration.TestHook = null;
		Report.AppendLine((failures == before ? "PASS  " : "FAIL  ") + name);
		if (failures != before)
		{
			foreach (string line in c.Log)
			{
				Report.AppendLine("      log: " + line);
			}
		}
	}

	// ----- old data as 1.0.21 leaves it -----

	private static void SeedOld(Case c)
	{
		Write(c.Old, "GeneralSettings_original.txt", "{\"selectedLanguage\":\"Arabic\",\"browserType\":2}");
		Write(c.Old, "BlockList.txt", "966500000001\r\n966500000002");
		Write(c.Old, "SysFiles/db.db", Random(40000, 1));
		Write(c.Old, "SysFiles/maps.db", Random(70000, 2));
		Write(c.Old, "SysFiles/maps.db-wal", Random(9000, 3));
		Write(c.Old, "SysFiles/templates.json", "[{\"name\":\"Hello\",\"text\":\"مرحبا [NAME]\"}]");
		Write(c.Old, "SysFiles/maps-jobs/job1/queries.txt", "coffee in Riyadh");
		Write(c.Old, "Profiles/acc1/EBWebView/Local State", "{\"os_crypt\":{\"encrypted_key\":\"abc\"}}");
		Write(c.Old, "Profiles/acc1/EBWebView/Default/Local Storage/leveldb/000003.log", Random(120000, 4));
		Write(c.Old, "Profiles/acc1/EBWebView/Default/IndexedDB/https_web.whatsapp.com_0.indexeddb.leveldb/000005.ldb", Random(300000, 5));
		Write(c.Old, "Profiles/acc1/EBWebView/Default/Network/Cookies", Random(20000, 6));
		Write(c.Old, "Profiles/acc1/EBWebView/Default/Cache/Cache_Data/data_1", Random(500000, 7));
		Write(c.Old, "Profiles/acc1/EBWebView/Default/Code Cache/js/index", Random(10000, 8));
		Write(c.Old, "Profiles/acc1/EBWebView/GrShaderCache/data_0", Random(10000, 9));
		Write(c.Old, "ErrorLogger/2026-12-20.txt", "old log line");
		Directory.CreateDirectory(Path.Combine(c.Old, "temp"));
		File.WriteAllText(c.Rules, "[{\"IsActive\":true,\"UserInput\":\"price\"}]");
	}

	private static readonly string[] Skipped = { "Profiles/acc1/EBWebView/Default/Cache/Cache_Data/data_1", "Profiles/acc1/EBWebView/Default/Code Cache/js/index", "Profiles/acc1/EBWebView/GrShaderCache/data_0" };

	// ----- cases -----

	private static void FreshProfile(Case c)
	{
		DataMigrationResult r = c.Resolve();
		Check(r.State == "fresh" && !r.UsingLegacy && r.Root == c.New, "state fresh, new folder: " + r.State + " " + r.Root);
		Check(File.Exists(Path.Combine(c.New, DataMigration.MarkerName)), "marker written");
		Check(DataMigration.ReadMarker(c.New, "state") == "fresh", "marker says fresh");
		Check(!Directory.Exists(c.Old), "nothing created in ProgramData");
	}

	private static void FreshWithRulesFile(Case c)
	{
		File.WriteAllText(c.Rules, "[{\"IsActive\":true}]");
		DataMigrationResult r = c.Resolve();
		Check(r.State == "fresh", "state fresh: " + r.State);
		Check(SameFile(c.Rules, Path.Combine(c.New, "WaAutoreplyRules.json")), "rules copied into the new folder");
		Check(File.Exists(c.Rules), "old rules file kept");
	}

	private static void CopiesEverything(Case c)
	{
		SeedOld(c);
		Dictionary<string, string> oldBefore = Snapshot(c.Old);
		string rulesBefore = Hash(c.Rules);
		DataMigrationResult r = c.Resolve();
		Check(r.State == "migrated" && !r.UsingLegacy && r.Root == c.New, "state migrated, new folder used: " + r.State + " " + r.Error);
		Check(r.Source == Path.GetFullPath(c.Old), "source is the first old folder that exists: " + r.Source);
		Dictionary<string, string> copied = Snapshot(c.New);
		foreach (KeyValuePair<string, string> file in oldBefore)
		{
			if (Skipped.Contains(file.Key))
			{
				Check(!copied.ContainsKey(file.Key), "cache not copied: " + file.Key);
			}
			else
			{
				Check(copied.TryGetValue(file.Key, out string h) && h == file.Value, "same content: " + file.Key);
			}
		}
		Check(Directory.Exists(Path.Combine(c.New, "temp")), "empty folders copied too (temp)");
		Check(SameFile(c.Rules, Path.Combine(c.New, "WaAutoreplyRules.json")), "auto-reply rules copied into Data");
		Dictionary<string, string> oldAfter = Snapshot(c.Old);
		Check(oldAfter.Count == oldBefore.Count && oldBefore.All(kv => oldAfter.TryGetValue(kv.Key, out string h) && h == kv.Value), "old folder untouched (same files, same content)");
		Check(Hash(c.Rules) == rulesBefore, "old rules file untouched");
		Check(DataMigration.ReadMarker(c.New, "state") == "migrated" && DataMigration.ReadMarker(c.New, "source") == Path.GetFullPath(c.Old), "marker: migrated from the old folder");
		Check(DataMigration.ReadMarker(c.New, "version") == "1.0.22", "marker: version");
		Check(!Directory.GetDirectories(c.Local, "Data" + DataMigration.TempPrefix + "*").Any(), "no temporary folder left");
		Check(r.Files == oldBefore.Count - Skipped.Length + 1, "file count " + r.Files);
	}

	private static void SecondStartIsReady(Case c)
	{
		SeedOld(c);
		c.Resolve();
		File.WriteAllText(Path.Combine(c.New, "BlockList.txt"), "changed in the new folder");
		File.WriteAllText(Path.Combine(c.Old, "BlockList.txt"), "changed in the old folder later");
		DataMigrationResult r = c.Resolve();
		Check(r.State == "ready" && r.Root == c.New && !r.UsingLegacy, "state ready: " + r.State);
		Check(File.ReadAllText(Path.Combine(c.New, "BlockList.txt")) == "changed in the new folder", "work done in the new folder is kept (no second copy)");
	}

	private static void DeferredWhenBlocked(Case c)
	{
		SeedOld(c);
		Dictionary<string, string> before = Snapshot(c.Old);
		DataMigrationResult r = c.Resolve(() => "a campaign is not finished");
		Check(r.State == "deferred" && r.UsingLegacy && r.Root == Path.GetFullPath(c.Old), "deferred, old folder used: " + r.State + " " + r.Root);
		Check(!Directory.Exists(c.New), "new folder not created");
		Check(!Directory.GetDirectories(c.Local).Any(), "nothing created next to it");
		Check(SameSnapshot(before, Snapshot(c.Old)), "old folder untouched");
		r = c.Resolve();
		Check(r.State == "migrated", "next start (not blocked) copies: " + r.State);
	}

	private static void FailureFallsBack(Case c)
	{
		SeedOld(c);
		Dictionary<string, string> before = Snapshot(c.Old);
		DataMigration.TestHook = stage => { if (stage == "copied") throw new IOException("simulated: disk full"); };
		DataMigrationResult r = c.Resolve();
		Check(r.State == "failed" && r.UsingLegacy && r.Root == Path.GetFullPath(c.Old), "failed, old folder used: " + r.State + " " + r.Root);
		Check(r.Error.Contains("disk full"), "error kept for the log: " + r.Error);
		Check(!Directory.Exists(c.New), "no new folder");
		Check(!Directory.GetDirectories(c.Local, "Data" + DataMigration.TempPrefix + "*").Any(), "half copy deleted");
		Check(SameSnapshot(before, Snapshot(c.Old)), "old folder untouched");
		Check(c.Log.Any(l => l.Contains("Copy failed (attempt 1 of 3)")), "failure logged");
		DataMigration.TestHook = null;
		r = c.Resolve();
		Check(r.State == "migrated" && r.Root == c.New, "next start copies: " + r.State);
		Check(!File.Exists(c.New + DataMigration.FailuresSuffix), "failure counter cleared after success");
	}

	private static void GivesUpAfterThree(Case c)
	{
		SeedOld(c);
		DataMigration.TestHook = stage => throw new UnauthorizedAccessException("simulated: access denied");
		for (int i = 1; i <= 3; i++)
		{
			DataMigrationResult f = c.Resolve();
			Check(f.State == "failed" && f.UsingLegacy, "attempt " + i + " failed and fell back: " + f.State);
		}
		DataMigration.TestHook = null;
		DataMigrationResult r = c.Resolve();
		Check(r.State == "gave-up" && r.UsingLegacy && r.Root == Path.GetFullPath(c.Old), "4th start does not try again: " + r.State);
		Check(!Directory.Exists(c.New), "no new folder");
		File.Delete(c.New + DataMigration.FailuresSuffix);
		r = c.Resolve();
		Check(r.State == "migrated", "after the counter is cleared it copies: " + r.State);
	}

	private static void VerifyFailureLeavesNothing(Case c)
	{
		SeedOld(c);
		// Change a copied database after the copy, before the check: the SHA-256 check must catch it.
		DataMigration.TestHook = stage =>
		{
			if (stage == "copied")
			{
				string copy = Directory.GetDirectories(c.Local, "Data" + DataMigration.TempPrefix + "*").Single();
				byte[] bytes = File.ReadAllBytes(Path.Combine(copy, "SysFiles", "db.db"));
				bytes[100] ^= 0xFF;
				File.WriteAllBytes(Path.Combine(copy, "SysFiles", "db.db"), bytes);
			}
		};
		DataMigrationResult r = c.Resolve();
		Check(r.State == "failed" && r.UsingLegacy && r.Error.Contains("SHA-256"), "byte difference caught: " + r.State + " " + r.Error);
		Check(!Directory.Exists(c.New), "no new folder");
		Check(!Directory.GetDirectories(c.Local, "Data" + DataMigration.TempPrefix + "*").Any(), "half copy deleted");
	}

	private static void LeftoverTempRemoved(Case c)
	{
		SeedOld(c);
		string leftover = c.New + DataMigration.TempPrefix + "deadbeef";
		Write(leftover, "SysFiles/db.db", "half");
		DataMigrationResult r = c.Resolve();
		Check(r.State == "migrated", "migrated: " + r.State);
		Check(!Directory.Exists(leftover), "leftover removed");
		Check(SameFile(Path.Combine(c.Old, "SysFiles", "db.db"), Path.Combine(c.New, "SysFiles", "db.db")), "db.db is the old one, not the leftover");
	}

	private static void UnmarkedFolderKeptAside(Case c)
	{
		SeedOld(c);
		Write(c.New, "something.txt", "made by hand");
		DataMigrationResult r = c.Resolve();
		Check(r.State == "migrated", "migrated: " + r.State);
		string aside = Directory.GetDirectories(c.Local, "Data.before-migration-*").SingleOrDefault();
		Check(aside != null && File.ReadAllText(Path.Combine(aside, "something.txt")) == "made by hand", "unmarked folder kept aside: " + aside);
	}

	private static void SendQueueUntouched(Case c)
	{
		SeedOld(c);
		string queueFile = Path.Combine(c.Local, "send-queue.db");
		Check(!AppPaths.HasActiveCampaign(queueFile), "no queue file: nothing active");
		SendQueue queue = new SendQueue(queueFile);
		SendJournal journal = queue.Begin("c1", "contacts", "Test", "{}", new List<SendTarget> { new SendTarget("966500000001", "A"), new SendTarget("966500000002", "B") });
		Check(AppPaths.HasActiveCampaign(queueFile), "unfinished campaign is seen as active");
		Check(c.Resolve(() => AppPaths.HasActiveCampaign(queueFile) ? "a campaign is not finished" : null).State == "deferred", "copy deferred while it is active");
		queue.SetCampaignState("c1", SendQueue.CampaignFinished);
		Check(!AppPaths.HasActiveCampaign(queueFile), "finished campaign is not active");
		string before = Hash(queueFile);
		DataMigrationResult r = c.Resolve(() => AppPaths.HasActiveCampaign(queueFile) ? "a campaign is not finished" : null);
		Check(r.State == "migrated", "copied once the campaign is finished: " + r.State);
		Check(Hash(queueFile) == before, "send-queue.db is the same file with the same content");
		Check(!File.Exists(Path.Combine(c.New, "send-queue.db")), "no second queue in Data");
		Check(new SendQueue(queueFile).ListInterrupted("").Count == 0, "queue still readable, nothing to resume");
		string other = Path.Combine(c.Local, "other.db");
		System.Data.SQLite.SQLiteConnection.CreateFile(other);
		Check(!AppPaths.HasActiveCampaign(other), "a database without the campaigns table is not active");
		File.WriteAllText(Path.Combine(c.Local, "broken.db"), "not a database");
		Check(AppPaths.HasActiveCampaign(Path.Combine(c.Local, "broken.db")), "an unreadable queue counts as active (copy waits)");
	}

	private static void VendorRedirect(Case c)
	{
		string programData = Windows ? @"C:\ProgramData" : "/var/programdata";
		string full = Windows ? @"C:\Users\سارة\AppData\Local\YajesPlus\Data" : "/home/sara/.local/share/YajesPlus/Data";
		Check(Path.Combine(programData, full) == full, "Path.Combine keeps the full path (ProjectCommon.dll builds its folders this way)");
		Check(Path.Combine(Path.Combine(programData, full), "SysFiles") == Path.Combine(full, "SysFiles"), "SysFiles under the new folder");
		Check(Path.Combine(programData, "YajesPlus") == Path.Combine(programData, "YajesPlus"), "a plain name still means %ProgramData%\\<name> (older versions)");
	}

	private static void LongPathCopied(Case c)
	{
		SeedOld(c);
		string deep = Path.Combine(c.Old, "Profiles", "acc1", "EBWebView", "Default", "Service Worker", "Database");
		while (deep.Length < 300)
		{
			deep = Path.Combine(deep, "level-" + new string('x', 20));
		}
		Directory.CreateDirectory(@"\\?\" + deep);
		File.WriteAllText(@"\\?\" + Path.Combine(deep, "000001.log"), "session");
		DataMigrationResult r = c.Resolve();
		Check(r.State == "migrated", "migrated with a deep path: " + r.State + " " + r.Error);
		string copied = Path.Combine(c.New, Path.GetRelativePath(c.Old, deep), "000001.log");
		Check(File.Exists(@"\\?\" + copied) && File.ReadAllText(@"\\?\" + copied) == "session", "deep file copied");
	}

	// ----- helpers -----

	private static void Write(string root, string relative, string text)
	{
		string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		File.WriteAllText(path, text, new UTF8Encoding(false));
	}

	private static void Write(string root, string relative, byte[] bytes)
	{
		string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		File.WriteAllBytes(path, bytes);
	}

	private static byte[] Random(int size, int seed)
	{
		byte[] bytes = new byte[size];
		new Random(seed).NextBytes(bytes);
		return bytes;
	}

	private static Dictionary<string, string> Snapshot(string root)
	{
		return Directory.GetFiles(root, "*", SearchOption.AllDirectories)
			.ToDictionary(f => Path.GetRelativePath(root, f).Replace('\\', '/'), Hash);
	}

	private static bool SameSnapshot(Dictionary<string, string> a, Dictionary<string, string> b)
	{
		return a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out string h) && h == kv.Value);
	}

	private static string Hash(string path)
	{
		using SHA256 sha = SHA256.Create();
		using FileStream s = File.OpenRead(path);
		return Convert.ToHexString(sha.ComputeHash(s));
	}

	private static bool SameFile(string a, string b)
	{
		return File.Exists(a) && File.Exists(b) && Hash(a) == Hash(b);
	}

	private static void Check(bool ok, string what)
	{
		if (ok)
		{
			passed++;
		}
		else
		{
			Fail(what);
		}
	}

	private static void Fail(string what)
	{
		failures++;
		Report.AppendLine("  FAIL: " + what);
		Console.WriteLine("FAIL: " + what);
	}
}
