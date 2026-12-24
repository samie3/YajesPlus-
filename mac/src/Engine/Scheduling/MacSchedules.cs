using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace YajesPlus.Mac.Scheduling;

/// <summary>What a scheduled campaign sends: everything the run needs, fixed when it was scheduled.</summary>
public sealed class ScheduledCampaign
{
	[JsonProperty("id")]
	public string Id { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("messages")]
	public List<string> Messages { get; set; } = new List<string>();

	[JsonProperty("targets")]
	public List<ScheduledTarget> Targets { get; set; } = new List<ScheduledTarget>();

	[JsonProperty("accounts")]
	public List<string> Accounts { get; set; } = new List<string>();

	[JsonProperty("switchEvery")]
	public int SwitchEvery { get; set; } = 10;

	[JsonProperty("pace")]
	public string Pace { get; set; } = SendingPace.Safe;

	/// <summary>The run it started (runs/&lt;id&gt;.json), for the report.</summary>
	[JsonProperty("runId")]
	public string RunId { get; set; } = "";

	/// <summary>PENDING, COMPLETED or MISSED (the Windows schedule table's status names).</summary>
	[JsonProperty("status")]
	public string Status { get; set; } = "PENDING";
}

public sealed class ScheduledTarget
{
	[JsonProperty("n")]
	public string Number { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	/// <summary>Skipped when the run starts (sent recently, at the time of scheduling).</summary>
	[JsonProperty("skip")]
	public string Skip { get; set; } = "";
}

/// <summary>
/// 1.0.25: scheduled campaigns on the Mac. When each one starts (UTC, its time zone, repeat) and whether it already
/// started is the Windows schedule table (ScheduleBook.cs, linked): claimed before it starts, so a schedule never starts
/// twice, also across a restart; one that came due while the app was closed is offered by the catch-up prompt
/// (MissedWhileClosed) instead of starting by surprise. The campaign itself is schedules/&lt;id&gt;.json.
/// </summary>
internal sealed class MacSchedules
{
	public ScheduleBook Book { get; }

	public static string Folder => MacPaths.Sub("schedules");

	public MacSchedules()
	{
		Book = new ScheduleBook(Path.Combine(MacPaths.DataFolder, ScheduleBook.FileName));
	}

	private static string FileOf(string id)
	{
		if (string.IsNullOrEmpty(id) || !id.All(ch => char.IsLetterOrDigit(ch) || ch == '-'))
		{
			return null;
		}
		return Path.Combine(Folder, id + ".json");
	}

	public ScheduledCampaign Load(string id)
	{
		string path = FileOf(id);
		if (path == null || !File.Exists(path))
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<ScheduledCampaign>(File.ReadAllText(path));
		}
		catch (Exception ex)
		{
			MacLog.Error("schedule.load", ex);
			return null;
		}
	}

	public void Save(ScheduledCampaign campaign)
	{
		MacPaths.WriteAtomic(FileOf(campaign.Id), JsonConvert.SerializeObject(campaign, Formatting.None));
	}

	public static string NewId(DateTime now)
	{
		return "s" + now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
	}

	/// <summary>Saves a new schedule. Throws (and saves nothing) when it could not be saved.</summary>
	public ScheduledCampaign Add(ScheduledCampaign campaign, DateTime dueUtc, string timeZone, string repeat, DateTime local)
	{
		campaign.Id = string.IsNullOrEmpty(campaign.Id) ? NewId(DateTime.Now) : campaign.Id;
		campaign.Status = "PENDING";
		Save(campaign);
		Book.Upsert(campaign.Id, campaign.Name, "SINGLE", dueUtc, timeZone, repeat, local, DateTime.UtcNow);
		if (Book.Find(campaign.Id) == null || Load(campaign.Id) == null)
		{
			throw new InvalidOperationException(MacSettings.Current.Arabic ? "تعذّر حفظ الجدول. أعد المحاولة." : "The schedule could not be saved. Try again.");
		}
		return campaign;
	}

	public bool Remove(string id)
	{
		bool removed = Book.Remove(id);
		string path = FileOf(id);
		if (path != null && File.Exists(path))
		{
			File.Delete(path);
			removed = true;
		}
		return removed;
	}

	/// <summary>Every schedule with its table entry, soonest first.</summary>
	public List<KeyValuePair<ScheduleEntry, ScheduledCampaign>> All()
	{
		List<KeyValuePair<ScheduleEntry, ScheduledCampaign>> list = new List<KeyValuePair<ScheduleEntry, ScheduledCampaign>>();
		foreach (ScheduleEntry entry in Book.Load().OrderBy(e => e.DueUtc))
		{
			ScheduledCampaign campaign = Load(entry.Id);
			if (campaign == null)
			{
				Book.Remove(entry.Id);
				continue;
			}
			list.Add(new KeyValuePair<ScheduleEntry, ScheduledCampaign>(entry, campaign));
		}
		return list;
	}

	/// <summary>The status the Windows list shows: PENDING, COMPLETED or MISSED.</summary>
	public static string StatusOf(ScheduleEntry entry, ScheduledCampaign campaign)
	{
		if (entry.State == ScheduleEntry.Done || campaign.Status == "COMPLETED")
		{
			return "COMPLETED";
		}
		if (entry.State == ScheduleEntry.Missed || entry.State == ScheduleEntry.Skipped)
		{
			return "MISSED";
		}
		return "PENDING";
	}

	/// <summary>A daily or weekly schedule that just started gets its next one at once (same clock time in its zone).</summary>
	public ScheduledCampaign QueueNext(ScheduleEntry entry, ScheduledCampaign campaign, DateTime utcNow)
	{
		if (entry == null || ScheduleBook.NormalizeRepeat(entry.Repeat) == ScheduleBook.Once)
		{
			return null;
		}
		DateTime nextUtc = ScheduleBook.NextOccurrenceUtc(entry.DueUtc, entry.TimeZone, entry.Repeat, utcNow);
		ScheduledCampaign next = JsonConvert.DeserializeObject<ScheduledCampaign>(JsonConvert.SerializeObject(campaign));
		next.Id = NewId(DateTime.Now);
		next.RunId = "";
		next.Status = "PENDING";
		Save(next);
		DateTime local = ScheduleBook.ToWall(nextUtc, TimeZoneInfo.Local);
		Book.Upsert(next.Id, next.Name, entry.Type, nextUtc, entry.TimeZone, entry.Repeat, local, utcNow);
		// The repeat now lives on the new one; the started one is a single run.
		Book.Upsert(entry.Id, entry.Name, entry.Type, entry.DueUtc, entry.TimeZone, ScheduleBook.Once, entry.VendorLocal, utcNow, resetState: false);
		return next;
	}
}
