using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus;

/// <summary>One scheduled campaign as the app's own schedule table keeps it.</summary>
internal sealed class ScheduleEntry
{
	public const string Pending = "pending";

	/// <summary>Claimed by the scheduler (written before the campaign starts, so a restart never starts it twice).</summary>
	public const string Started = "started";

	/// <summary>Due while the app was closed; waiting for the user's answer in the catch-up prompt.</summary>
	public const string Missed = "missed";

	/// <summary>The user chose Skip in the catch-up prompt.</summary>
	public const string Skipped = "skipped";

	/// <summary>The vendor table says it completed.</summary>
	public const string Done = "done";

	[JsonProperty("id")]
	public string Id = "";

	[JsonProperty("name")]
	public string Name = "";

	[JsonProperty("type")]
	public string Type = "";

	/// <summary>When it is due, in UTC (the vendor table keeps the PC's local time; this one survives a time zone
	/// change of the PC).</summary>
	[JsonProperty("dueUtc")]
	public DateTime DueUtc;

	/// <summary>Windows time zone id the user picked the time in (the PC's zone by default).</summary>
	[JsonProperty("timeZone")]
	public string TimeZone = "";

	/// <summary>once / daily / weekly.</summary>
	[JsonProperty("repeat")]
	public string Repeat = ScheduleBook.Once;

	[JsonProperty("state")]
	public string State = Pending;

	[JsonProperty("startedUtc", NullValueHandling = NullValueHandling.Ignore)]
	public DateTime? StartedUtc;

	[JsonProperty("updatedUtc")]
	public DateTime UpdatedUtc;

	/// <summary>The local time last written to (or read from) the vendor row; a different vendor time means the row was
	/// edited elsewhere. A change of the PC's time zone alone does not move the schedule.</summary>
	[JsonProperty("vendorLocal")]
	public DateTime VendorLocal;
}

/// <summary>
/// 1.0.23 (P0.4): the app's own schedule table, SysFiles\schedule-book.json in the per-user data folder
/// (%LOCALAPPDATA%\YajesPlus\Data\SysFiles). The vendor table in db.db still holds each campaign's content (and is what
/// older versions read); this table decides WHEN a schedule starts and remembers that it started, so:
///
/// - a schedule is started at most once, also across a crash or restart (it is claimed and saved before it starts);
/// - a schedule that became due while Yajes Plus was closed is not silently marked missed: on the next start the app
///   asks "Send now / Skip" (catch-up);
/// - a schedule that became due while the app was open but busy with another campaign starts as soon as the app is
///   free (before 1.0.23 it was marked missed after 3 minutes);
/// - each schedule keeps its time zone and repeat (daily / weekly), and the next run of a repeat is computed in that
///   zone (same clock time across daylight saving changes).
///
/// Pure logic (no WinForms, no vendor types), unit tested in tools/tests/scheduler.
/// </summary>
internal sealed class ScheduleBook
{
	public const string Once = "once";

	public const string Daily = "daily";

	public const string Weekly = "weekly";

	public const string FileName = "schedule-book.json";

	/// <summary>Minutes after its time a schedule still counts as "on time" when the app was not running at that time
	/// (a start of the app right at the scheduled minute should not ask).</summary>
	public const double GraceMinutes = 3.0;

	private readonly string path;

	private readonly object gate = new object();

	public ScheduleBook(string path)
	{
		this.path = path;
	}

	public string FilePath => path;

	public static string NormalizeRepeat(string repeat)
	{
		string value = (repeat ?? "").Trim().ToLowerInvariant();
		return value == Daily || value == Weekly ? value : Once;
	}

	/// <summary>The zone for this id; the PC's zone when the id is empty or unknown on this PC.</summary>
	public static TimeZoneInfo Zone(string id)
	{
		if (!string.IsNullOrWhiteSpace(id))
		{
			try
			{
				return TimeZoneInfo.FindSystemTimeZoneById(id.Trim());
			}
			catch (Exception)
			{
			}
		}
		return TimeZoneInfo.Local;
	}

	/// <summary>A wall clock time in a zone to UTC. A time that does not exist (skipped by daylight saving) moves
	/// forward by the gap; an ambiguous time takes the first (daylight) occurrence.</summary>
	public static DateTime ToUtc(DateTime wall, TimeZoneInfo zone)
	{
		zone = zone ?? TimeZoneInfo.Local;
		DateTime unspecified = DateTime.SpecifyKind(new DateTime(wall.Year, wall.Month, wall.Day, wall.Hour, wall.Minute, 0), DateTimeKind.Unspecified);
		for (int step = 0; step < 4 && zone.IsInvalidTime(unspecified); step++)
		{
			unspecified = unspecified.AddMinutes(30);
		}
		if (zone.IsAmbiguousTime(unspecified))
		{
			TimeSpan[] offsets = zone.GetAmbiguousTimeOffsets(unspecified);
			TimeSpan largest = offsets.Length == 0 ? zone.BaseUtcOffset : offsets.Max();
			return DateTime.SpecifyKind(unspecified - largest, DateTimeKind.Utc);
		}
		return TimeZoneInfo.ConvertTimeToUtc(unspecified, zone);
	}

	public static DateTime ToWall(DateTime utc, TimeZoneInfo zone)
	{
		return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone ?? TimeZoneInfo.Local);
	}

	/// <summary>The next run of a repeating schedule after <paramref name="utcNow"/>: same clock time in the schedule's
	/// zone, one day or one week later (as many steps as needed to be in the future). For "once" the due time itself.</summary>
	public static DateTime NextOccurrenceUtc(DateTime dueUtc, string timeZone, string repeat, DateTime utcNow)
	{
		string normalized = NormalizeRepeat(repeat);
		if (normalized == Once)
		{
			return dueUtc;
		}
		TimeZoneInfo zone = Zone(timeZone);
		int days = normalized == Weekly ? 7 : 1;
		DateTime wall = ToWall(dueUtc, zone);
		DateTime next;
		int guard = 0;
		do
		{
			wall = wall.AddDays(days);
			next = ToUtc(wall, zone);
		}
		while (next <= utcNow.AddMinutes(1) && ++guard < 5000);
		return next;
	}

	// ----- storage ----------------------------------------------------------------------------------------------

	public List<ScheduleEntry> Load()
	{
		lock (gate)
		{
			return LoadUnlocked();
		}
	}

	private List<ScheduleEntry> LoadUnlocked()
	{
		try
		{
			if (!File.Exists(path))
			{
				return new List<ScheduleEntry>();
			}
			JObject root = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
			List<ScheduleEntry> list = (root["schedules"] as JArray)?.ToObject<List<ScheduleEntry>>() ?? new List<ScheduleEntry>();
			foreach (ScheduleEntry entry in list)
			{
				entry.DueUtc = DateTime.SpecifyKind(entry.DueUtc, DateTimeKind.Utc);
				entry.Repeat = NormalizeRepeat(entry.Repeat);
				entry.State = string.IsNullOrWhiteSpace(entry.State) ? ScheduleEntry.Pending : entry.State;
			}
			return list.Where(e => e != null && !string.IsNullOrWhiteSpace(e.Id)).GroupBy(e => e.Id, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
		}
		catch (Exception)
		{
			// A damaged file is kept aside, never thrown away, and the table starts again from the vendor table.
			try
			{
				File.Copy(path, path + ".damaged-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture), overwrite: true);
			}
			catch (Exception)
			{
			}
			return new List<ScheduleEntry>();
		}
	}

	private void SaveUnlocked(List<ScheduleEntry> entries)
	{
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrWhiteSpace(folder))
		{
			Directory.CreateDirectory(folder);
		}
		JObject root = new JObject
		{
			["version"] = 1,
			["schedules"] = JArray.FromObject(entries.OrderBy(e => e.DueUtc).ThenBy(e => e.Id, StringComparer.Ordinal).ToList())
		};
		string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		File.WriteAllText(temp, root.ToString(Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		try
		{
			if (File.Exists(path))
			{
				File.Replace(temp, path, null);
			}
			else
			{
				File.Move(temp, path);
			}
		}
		catch (Exception)
		{
			try
			{
				File.Delete(temp);
			}
			catch (Exception)
			{
			}
			throw;
		}
	}

	private T Change<T>(Func<List<ScheduleEntry>, T> change)
	{
		lock (gate)
		{
			List<ScheduleEntry> entries = LoadUnlocked();
			T result = change(entries);
			SaveUnlocked(entries);
			return result;
		}
	}

	public ScheduleEntry Find(string id)
	{
		return Load().FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
	}

	// ----- keeping step with the vendor table ---------------------------------------------------------------------

	/// <summary>One row of the vendor table (db.db): id, name, type, local due time, status PENDING / COMPLETED / MISSED.</summary>
	internal sealed class VendorRow
	{
		public string Id = "";

		public string Name = "";

		public string Type = "";

		public DateTime LocalDue;

		public string Status = "";
	}

	/// <summary>Brings the table in step with the vendor table: a vendor row it does not know yet is added (in the PC's
	/// zone, with its repeat rule), a row edited elsewhere is updated, a deleted row is removed, a completed row is done.
	/// Rows the vendor marked MISSED that this table never started stay pending here, so the catch-up prompt (or a free
	/// scheduler) can still start them. Returns the entries after the sync.</summary>
	public List<ScheduleEntry> Sync(IEnumerable<VendorRow> rows, IDictionary<string, string> repeats, TimeZoneInfo local, DateTime utcNow)
	{
		List<VendorRow> vendor = (rows ?? Enumerable.Empty<VendorRow>()).Where(r => r != null && !string.IsNullOrWhiteSpace(r.Id)).ToList();
		local = local ?? TimeZoneInfo.Local;
		return Change(entries =>
		{
			HashSet<string> ids = new HashSet<string>(vendor.Select(r => r.Id), StringComparer.OrdinalIgnoreCase);
			entries.RemoveAll(e => !ids.Contains(e.Id));
			foreach (VendorRow row in vendor)
			{
				ScheduleEntry entry = entries.FirstOrDefault(e => string.Equals(e.Id, row.Id, StringComparison.OrdinalIgnoreCase));
				string repeat = repeats != null && repeats.TryGetValue(row.Id, out string r) ? NormalizeRepeat(r) : Once;
				DateTime vendorUtc = ToUtc(row.LocalDue, local);
				if (entry == null)
				{
					entry = new ScheduleEntry
					{
						Id = row.Id,
						TimeZone = local.Id,
						DueUtc = vendorUtc,
						Repeat = repeat,
						State = ScheduleEntry.Pending,
						UpdatedUtc = utcNow,
						VendorLocal = Minute(row.LocalDue)
					};
					entries.Add(entry);
				}
				else if (Minute(row.LocalDue) != Minute(entry.VendorLocal) && entry.State == ScheduleEntry.Pending)
				{
					// Edited through the vendor table (an older window, or Send now): the vendor time wins.
					entry.DueUtc = vendorUtc;
					entry.VendorLocal = Minute(row.LocalDue);
					entry.UpdatedUtc = utcNow;
				}
				entry.Name = row.Name ?? "";
				entry.Type = row.Type ?? "";
				entry.Repeat = repeat;
				string status = (row.Status ?? "").Trim().ToUpperInvariant();
				if (status == "COMPLETED")
				{
					entry.State = ScheduleEntry.Done;
				}
				else if (status == "PENDING" && (entry.State == ScheduleEntry.Done || entry.State == ScheduleEntry.Skipped) && vendorUtc > (entry.StartedUtc ?? DateTime.MinValue))
				{
					// Put back to pending in the vendor table (Send now on a missed row): pending again here.
					entry.State = ScheduleEntry.Pending;
					entry.DueUtc = vendorUtc;
					entry.VendorLocal = Minute(row.LocalDue);
					entry.UpdatedUtc = utcNow;
				}
			}
			return entries.Select(Copy).ToList();
		});
	}

	private static DateTime Minute(DateTime value)
	{
		return new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified);
	}

	private static ScheduleEntry Copy(ScheduleEntry e)
	{
		return new ScheduleEntry
		{
			Id = e.Id,
			Name = e.Name,
			Type = e.Type,
			DueUtc = e.DueUtc,
			TimeZone = e.TimeZone,
			Repeat = e.Repeat,
			State = e.State,
			StartedUtc = e.StartedUtc,
			UpdatedUtc = e.UpdatedUtc,
			VendorLocal = e.VendorLocal
		};
	}

	/// <summary>Adds or replaces one entry (new schedule, edited time / zone / repeat). The state goes back to pending
	/// when <paramref name="resetState"/>.</summary>
	public void Upsert(string id, string name, string type, DateTime dueUtc, string timeZone, string repeat, DateTime vendorLocal, DateTime utcNow, bool resetState = true)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return;
		}
		Change(entries =>
		{
			ScheduleEntry entry = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
			if (entry == null)
			{
				entry = new ScheduleEntry { Id = id };
				entries.Add(entry);
				resetState = true;
			}
			entry.Name = name ?? entry.Name ?? "";
			entry.Type = type ?? entry.Type ?? "";
			entry.DueUtc = DateTime.SpecifyKind(dueUtc, DateTimeKind.Utc);
			entry.TimeZone = string.IsNullOrWhiteSpace(timeZone) ? TimeZoneInfo.Local.Id : timeZone.Trim();
			entry.Repeat = NormalizeRepeat(repeat);
			entry.VendorLocal = Minute(vendorLocal);
			if (resetState)
			{
				entry.State = ScheduleEntry.Pending;
				entry.StartedUtc = null;
			}
			entry.UpdatedUtc = utcNow;
			return true;
		});
	}

	public bool Remove(string id)
	{
		return Change(entries => entries.RemoveAll(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)) > 0);
	}

	// ----- deciding ----------------------------------------------------------------------------------------------

	/// <summary>The schedule to start now, or null. A pending schedule is due when its time has come; it starts while the
	/// app is free even long after its time, as long as the app was already running at that time (it was busy, not
	/// closed). One that was due before the app started (minus the grace) belongs to the catch-up prompt instead.</summary>
	public ScheduleEntry NextDue(DateTime utcNow, DateTime appStartedUtc)
	{
		return Load()
			.Where(e => e.State == ScheduleEntry.Pending && e.DueUtc <= utcNow)
			.Where(e => e.DueUtc >= appStartedUtc.AddMinutes(-GraceMinutes))
			.OrderBy(e => e.DueUtc)
			.Select(Copy)
			.FirstOrDefault();
	}

	/// <summary>Schedules that became due while the app was closed and never started: what the catch-up prompt lists
	/// (also the ones already marked missed and not answered yet).</summary>
	public List<ScheduleEntry> MissedWhileClosed(DateTime utcNow, DateTime appStartedUtc)
	{
		return Load()
			.Where(e => (e.State == ScheduleEntry.Pending && e.DueUtc < appStartedUtc.AddMinutes(-GraceMinutes) && e.DueUtc <= utcNow) || e.State == ScheduleEntry.Missed)
			.OrderBy(e => e.DueUtc)
			.Select(Copy)
			.ToList();
	}

	/// <summary>Marks the schedules of the catch-up list as missed (asked once per start, answered with Send now / Skip).</summary>
	public int MarkMissed(IEnumerable<string> ids, DateTime utcNow)
	{
		HashSet<string> set = new HashSet<string>(ids ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
		return Change(entries =>
		{
			int count = 0;
			foreach (ScheduleEntry entry in entries.Where(e => set.Contains(e.Id) && e.State == ScheduleEntry.Pending))
			{
				entry.State = ScheduleEntry.Missed;
				entry.UpdatedUtc = utcNow;
				count++;
			}
			return count;
		});
	}

	/// <summary>Claims a schedule for starting: true exactly once per due time (pending or missed -> started, saved before
	/// the caller starts the campaign). False when it was already started, skipped, done or removed.</summary>
	public bool TryClaim(string id, DateTime utcNow)
	{
		return Change(entries =>
		{
			ScheduleEntry entry = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
			if (entry == null || (entry.State != ScheduleEntry.Pending && entry.State != ScheduleEntry.Missed))
			{
				return false;
			}
			entry.State = ScheduleEntry.Started;
			entry.StartedUtc = utcNow;
			entry.UpdatedUtc = utcNow;
			return true;
		});
	}

	/// <summary>Send now from the catch-up prompt (or the list): due now, pending again, so the scheduler starts it when
	/// the app is free.</summary>
	public bool RunNow(string id, DateTime utcNow)
	{
		return Change(entries =>
		{
			ScheduleEntry entry = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
			if (entry == null || entry.State == ScheduleEntry.Started || entry.State == ScheduleEntry.Done)
			{
				return false;
			}
			entry.State = ScheduleEntry.Pending;
			entry.DueUtc = utcNow;
			entry.StartedUtc = null;
			entry.UpdatedUtc = utcNow;
			return true;
		});
	}

	public bool Skip(string id, DateTime utcNow)
	{
		return Change(entries =>
		{
			ScheduleEntry entry = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
			if (entry == null || entry.State == ScheduleEntry.Started || entry.State == ScheduleEntry.Done)
			{
				return false;
			}
			entry.State = ScheduleEntry.Skipped;
			entry.UpdatedUtc = utcNow;
			return true;
		});
	}
}
