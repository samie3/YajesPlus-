using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using YajesPlus;

// 1.0.23 (P0.4): the schedule table decides when a schedule starts and remembers that it started. The "app" in these
// tests is a ScheduleBook on a temp file; a "restart" is a new ScheduleBook on the same file with a later start time.
internal static class Program
{
	private static int passed;

	private static readonly List<string> failures = new List<string>();

	private static readonly StringBuilder Report = new StringBuilder();

	private static void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			passed++;
			Report.AppendLine("- ok: " + name);
		}
		else
		{
			failures.Add(name + (detail.Length > 0 ? " -> " + detail : ""));
			Report.AppendLine("- FAILED: " + name + (detail.Length > 0 ? " -> " + detail : ""));
		}
	}

	private static string root;

	private static ScheduleBook NewBook(string name)
	{
		return new ScheduleBook(Path.Combine(root, name, ScheduleBook.FileName));
	}

	private static ScheduleBook.VendorRow Row(string id, DateTime local, string status = "PENDING", string name = null)
	{
		return new ScheduleBook.VendorRow { Id = id, Name = name ?? ("Campaign " + id), Type = "SINGLE", LocalDue = local, Status = status };
	}

	private static TimeZoneInfo Zone(string windowsId, string ianaId)
	{
		try { return TimeZoneInfo.FindSystemTimeZoneById(windowsId); } catch (Exception) { }
		return TimeZoneInfo.FindSystemTimeZoneById(ianaId);
	}

	private static int Main()
	{
		root = Path.Combine(Path.GetTempPath(), "yajes-scheduler-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(root);
		try
		{
			StartsOnceAcrossRestart();
			CatchUpAfterClosed();
			BusyAppStartsLater();
			EditDeleteCompleted();
			TimeZones();
			Repeats();
			DamagedFileKeptAside();
			Background();
		}
		catch (Exception ex)
		{
			Check("no unexpected exception", false, ex.ToString());
		}
		string summary = (failures.Count == 0 ? "### Scheduler tests PASSED (" + passed + ")" : "### Scheduler tests FAILED (" + failures.Count + " of " + (passed + failures.Count) + ")") + "\n" + Report;
		Console.WriteLine(summary);
		string outFile = Environment.GetEnvironmentVariable("SCHEDULER_TEST_REPORT");
		if (!string.IsNullOrEmpty(outFile))
		{
			File.WriteAllText(outFile, summary);
		}
		try { Directory.Delete(root, true); } catch { }
		return failures.Count == 0 ? 0 : 1;
	}

	private static readonly TimeZoneInfo Riyadh = Zone("Arab Standard Time", "Asia/Riyadh");

	private static void StartsOnceAcrossRestart()
	{
		ScheduleBook book = NewBook("once");
		DateTime appStart = new DateTime(2026, 12, 23, 8, 0, 0, DateTimeKind.Utc);
		DateTime dueLocal = ScheduleBook.ToWall(appStart.AddMinutes(30), Riyadh);
		book.Sync(new[] { Row("a", dueLocal) }, null, Riyadh, appStart);
		Check("not due before its time", book.NextDue(appStart.AddMinutes(29), appStart) == null);
		ScheduleEntry due = book.NextDue(appStart.AddMinutes(30), appStart);
		Check("due at its time", due != null && due.Id == "a");
		Check("first claim wins", book.TryClaim("a", appStart.AddMinutes(30)));
		Check("second claim refused (never twice)", !book.TryClaim("a", appStart.AddMinutes(31)));
		Check("not offered again after the claim", book.NextDue(appStart.AddMinutes(31), appStart) == null);
		// The app crashes in the middle of the campaign and starts again: the vendor row is still PENDING.
		ScheduleBook restarted = NewBook("once");
		DateTime secondStart = appStart.AddMinutes(40);
		restarted.Sync(new[] { Row("a", dueLocal) }, null, Riyadh, secondStart);
		Check("after a restart: not started again", restarted.NextDue(secondStart.AddMinutes(1), secondStart) == null);
		Check("after a restart: not in the catch-up list", restarted.MissedWhileClosed(secondStart.AddMinutes(1), secondStart).Count == 0);
		Check("state persisted as started", restarted.Find("a")?.State == ScheduleEntry.Started);
		restarted.Sync(new[] { Row("a", dueLocal, "COMPLETED") }, null, Riyadh, secondStart.AddMinutes(5));
		Check("completed in the vendor table -> done", restarted.Find("a")?.State == ScheduleEntry.Done);
	}

	private static void CatchUpAfterClosed()
	{
		ScheduleBook book = NewBook("catchup");
		DateTime created = new DateTime(2026, 12, 23, 6, 0, 0, DateTimeKind.Utc);
		DateTime due = created.AddHours(2);
		book.Sync(new[] { Row("m", ScheduleBook.ToWall(due, Riyadh)), Row("f", ScheduleBook.ToWall(due.AddDays(1), Riyadh)) }, null, Riyadh, created);
		// Closed at 7:00, opened again at 9:00: "m" was due at 8:00.
		DateTime reopened = due.AddHours(1);
		Check("missed one is not started by itself", book.NextDue(reopened.AddMinutes(1), reopened) == null);
		List<ScheduleEntry> missed = book.MissedWhileClosed(reopened.AddMinutes(1), reopened);
		Check("catch-up lists the missed one only", missed.Count == 1 && missed[0].Id == "m", string.Join(",", missed.Select(m => m.Id)));
		book.MarkMissed(missed.Select(m => m.Id), reopened);
		// Vendor marks the row MISSED (its own 3-minute rule): still listed.
		book.Sync(new[] { Row("m", ScheduleBook.ToWall(due, Riyadh), "MISSED"), Row("f", ScheduleBook.ToWall(due.AddDays(1), Riyadh)) }, null, Riyadh, reopened.AddMinutes(2));
		Check("vendor MISSED keeps it in the catch-up list", book.MissedWhileClosed(reopened.AddMinutes(2), reopened).Any(m => m.Id == "m"));
		Check("a start right at the minute is on time (grace)", NewBookWith("grace", due).NextDue(due.AddMinutes(2), due.AddMinutes(1)) != null);
		// Send now
		Check("Send now puts it back as due now", book.RunNow("m", reopened.AddMinutes(3)));
		ScheduleEntry now = book.NextDue(reopened.AddMinutes(3), reopened);
		Check("Send now: the scheduler starts it", now != null && now.Id == "m");
		Check("Send now: claimed once", book.TryClaim("m", reopened.AddMinutes(3)) && !book.TryClaim("m", reopened.AddMinutes(4)));
		// Skip
		ScheduleBook other = NewBook("skip");
		other.Sync(new[] { Row("s", ScheduleBook.ToWall(due, Riyadh)) }, null, Riyadh, created);
		other.MarkMissed(new[] { "s" }, reopened);
		Check("Skip", other.Skip("s", reopened));
		Check("skipped: never started", other.NextDue(reopened.AddHours(5), reopened) == null && other.MissedWhileClosed(reopened.AddHours(5), reopened).Count == 0);
		Check("skipped: a started schedule cannot be skipped", !book.Skip("m", reopened.AddMinutes(5)));
	}

	private static ScheduleBook NewBookWith(string name, DateTime dueUtc)
	{
		ScheduleBook book = NewBook(name);
		book.Sync(new[] { Row("g", ScheduleBook.ToWall(dueUtc, Riyadh)) }, null, Riyadh, dueUtc.AddHours(-1));
		return book;
	}

	private static void BusyAppStartsLater()
	{
		ScheduleBook book = NewBook("busy");
		DateTime appStart = new DateTime(2026, 12, 23, 6, 0, 0, DateTimeKind.Utc);
		DateTime due = appStart.AddHours(1);
		book.Sync(new[] { Row("b", ScheduleBook.ToWall(due, Riyadh)), Row("c", ScheduleBook.ToWall(due.AddMinutes(10), Riyadh)) }, null, Riyadh, appStart);
		// Another campaign ran from 6:50 to 8:30; the vendor marked both rows MISSED meanwhile.
		DateTime free = due.AddMinutes(90);
		book.Sync(new[] { Row("b", ScheduleBook.ToWall(due, Riyadh), "MISSED"), Row("c", ScheduleBook.ToWall(due.AddMinutes(10), Riyadh), "MISSED") }, null, Riyadh, free);
		ScheduleEntry first = book.NextDue(free, appStart);
		Check("busy app: the earliest due one starts when free", first != null && first.Id == "b");
		book.TryClaim("b", free);
		ScheduleEntry second = book.NextDue(free.AddMinutes(1), appStart);
		Check("busy app: then the next one (one at a time)", second != null && second.Id == "c");
		Check("busy app: not in the catch-up list", book.MissedWhileClosed(free, appStart).Count == 0);
	}

	private static void EditDeleteCompleted()
	{
		ScheduleBook book = NewBook("edit");
		DateTime now = new DateTime(2026, 12, 23, 6, 0, 0, DateTimeKind.Utc);
		DateTime local = ScheduleBook.ToWall(now.AddHours(3), Riyadh);
		book.Sync(new[] { Row("e", local), Row("d", local.AddMinutes(20)) }, null, Riyadh, now);
		// Edited in an older window (vendor time changes): the vendor time wins.
		book.Sync(new[] { Row("e", local.AddHours(1)), Row("d", local.AddMinutes(20)) }, null, Riyadh, now.AddMinutes(1));
		Check("edit through the vendor table moves it", book.Find("e").DueUtc == now.AddHours(4));
		// Deleted in the vendor table: removed here.
		book.Sync(new[] { Row("e", local.AddHours(1)) }, null, Riyadh, now.AddMinutes(2));
		Check("deleted row removed", book.Find("d") == null);
		// The PC's time zone changes (Riyadh -> UTC): the schedule keeps its moment.
		TimeZoneInfo utc = TimeZoneInfo.Utc;
		book.Sync(new[] { Row("e", local.AddHours(1)) }, null, utc, now.AddMinutes(3));
		Check("a PC time zone change does not move the schedule", book.Find("e").DueUtc == now.AddHours(4), book.Find("e").DueUtc.ToString("o"));
		// Upsert in another zone (picked in the dialog).
		TimeZoneInfo london = Zone("GMT Standard Time", "Europe/London");
		DateTime wall = new DateTime(2027, 7, 1, 9, 0, 0);
		DateTime dueUtc = ScheduleBook.ToUtc(wall, london);
		book.Upsert("e", "Edited", "SINGLE", dueUtc, london.Id, "weekly", ScheduleBook.ToWall(dueUtc, Riyadh), now);
		ScheduleEntry edited = book.Find("e");
		Check("upsert keeps zone and repeat", edited.TimeZone == london.Id && edited.Repeat == "weekly" && edited.State == ScheduleEntry.Pending);
		Check("09:00 London in July is 08:00 UTC", edited.DueUtc == new DateTime(2027, 7, 1, 8, 0, 0, DateTimeKind.Utc), edited.DueUtc.ToString("o"));
	}

	private static void TimeZones()
	{
		TimeZoneInfo ny = Zone("Eastern Standard Time", "America/New_York");
		// 2027-03-14 02:30 does not exist in New York (clocks jump to 03:00): moves forward.
		DateTime gap = ScheduleBook.ToUtc(new DateTime(2027, 3, 14, 2, 30, 0), ny);
		Check("a time skipped by daylight saving moves forward", gap == new DateTime(2027, 3, 14, 7, 0, 0, DateTimeKind.Utc), gap.ToString("o"));
		// 2027-11-07 01:30 happens twice: the first (daylight) one.
		DateTime twice = ScheduleBook.ToUtc(new DateTime(2027, 11, 7, 1, 30, 0), ny);
		Check("an ambiguous time takes the first occurrence", twice == new DateTime(2027, 11, 7, 5, 30, 0, DateTimeKind.Utc), twice.ToString("o"));
		Check("unknown zone id falls back to the PC's zone", ScheduleBook.Zone("No/Such_Zone").Id == TimeZoneInfo.Local.Id);
		Check("empty zone id = the PC's zone", ScheduleBook.Zone("").Id == TimeZoneInfo.Local.Id);
		DateTime riyadhNine = ScheduleBook.ToUtc(new DateTime(2026, 12, 24, 9, 0, 0), Riyadh);
		Check("09:00 Riyadh is 06:00 UTC", riyadhNine == new DateTime(2026, 12, 24, 6, 0, 0, DateTimeKind.Utc));
	}

	private static void Repeats()
	{
		TimeZoneInfo ny = Zone("Eastern Standard Time", "America/New_York");
		DateTime due = ScheduleBook.ToUtc(new DateTime(2027, 3, 13, 9, 0, 0), ny);
		DateTime next = ScheduleBook.NextOccurrenceUtc(due, ny.Id, "daily", due);
		Check("daily across the spring change keeps 09:00 local", ScheduleBook.ToWall(next, ny) == new DateTime(2027, 3, 14, 9, 0, 0) && (next - due) == TimeSpan.FromHours(23), next.ToString("o"));
		DateTime weekly = ScheduleBook.NextOccurrenceUtc(due, ny.Id, "weekly", due);
		Check("weekly is 7 days later at the same clock time", ScheduleBook.ToWall(weekly, ny) == new DateTime(2027, 3, 20, 9, 0, 0));
		DateTime late = ScheduleBook.NextOccurrenceUtc(due, ny.Id, "daily", due.AddDays(3).AddHours(1));
		Check("a repeat after a long pause skips to the next future day", ScheduleBook.ToWall(late, ny) == new DateTime(2027, 3, 17, 9, 0, 0), ScheduleBook.ToWall(late, ny).ToString("s"));
		Check("once has no next run", ScheduleBook.NextOccurrenceUtc(due, ny.Id, "once", due) == due);
		Check("unknown repeat is once", ScheduleBook.NormalizeRepeat("monthly") == "once" && ScheduleBook.NormalizeRepeat(" Daily ") == "daily");
		ScheduleBook book = NewBook("repeat");
		book.Sync(new[] { Row("r", new DateTime(2027, 1, 1, 9, 0, 0)) }, new Dictionary<string, string> { ["r"] = "weekly" }, Riyadh, new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));
		Check("repeat rule read from campaign-repeat.json", book.Find("r").Repeat == "weekly");
	}

	private static void DamagedFileKeptAside()
	{
		ScheduleBook book = NewBook("damaged");
		Directory.CreateDirectory(Path.GetDirectoryName(book.FilePath));
		File.WriteAllText(book.FilePath, "{ not json");
		List<ScheduleEntry> list = book.Load();
		Check("damaged file: empty table, no crash", list.Count == 0);
		Check("damaged file: kept aside", Directory.GetFiles(Path.GetDirectoryName(book.FilePath), "*.damaged-*").Length == 1);
		book.Sync(new[] { Row("x", new DateTime(2030, 1, 1, 9, 0, 0)) }, null, Riyadh, DateTime.UtcNow);
		Check("damaged file: rebuilt from the vendor table", book.Find("x") != null);
		Check("no temp files left", Directory.GetFiles(Path.GetDirectoryName(book.FilePath), "*.tmp").Length == 0);
	}

	private static void Background()
	{
		string path = Path.Combine(root, "bg", BackgroundOptions.FileName);
		BackgroundOptions fresh = BackgroundOptions.Load(path);
		Check("background: everything off by default", !fresh.Tray && !fresh.StartWithWindows && !fresh.Notify);
		BackgroundOptions options = new BackgroundOptions { Tray = false, StartWithWindows = true, Notify = true };
		options.Save(path);
		BackgroundOptions read = BackgroundOptions.Load(path);
		Check("start with Windows needs the tray", !read.StartWithWindows && read.Notify);
		new BackgroundOptions { Tray = true, StartWithWindows = true }.Save(path);
		read = BackgroundOptions.Load(path);
		Check("tray + start with Windows saved", read.Tray && read.StartWithWindows && !read.Notify);
		string exe = OperatingSystem.IsWindows() ? @"C:\Program Files (x86)\Yajes Plus\YajesPlus.exe" : "/opt/Yajes Plus/YajesPlus.exe";
		string command = BackgroundOptions.RunCommand(exe);
		Check("run command is quoted with the switch", command == "\"" + exe + "\" --background", command);
		Check("run command recognised", BackgroundOptions.RunCommandIsFor(command, exe));
		Check("other exe not recognised", !BackgroundOptions.RunCommandIsFor("\"" + exe.Replace("YajesPlus.exe", "Other.exe") + "\" --background", exe));
		string[] args = { "--background", "sched-1" };
		Check("background switch taken out, schedule id kept", BackgroundOptions.TakeBackgroundSwitch(ref args) && args.Length == 1 && args[0] == "sched-1");
		string[] none = { "sched-2" };
		Check("no switch: arguments unchanged", !BackgroundOptions.TakeBackgroundSwitch(ref none) && none.Length == 1);
		File.WriteAllText(path, "garbage");
		Check("damaged background.json: defaults", !BackgroundOptions.Load(path).Tray);
	}
}
