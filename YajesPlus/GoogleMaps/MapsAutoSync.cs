using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Contacts;

namespace YajesPlus.GoogleMaps;

internal sealed class MapsAutoSyncResult
{
	public int Added { get; set; }

	public int Total { get; set; }

	public string List { get; set; } = "";
}

/// <summary>
/// 1.0.26 (P1): "Add new leads automatically" on a saved Google Maps search. This wraps the existing engine and does
/// not change it: after a run of the search finished (the daily refresh of MapsDailyRunner, or a run started in the app),
/// its leads with a phone number go through the same planner and store as the manual import (E.164 dedup, saved names
/// kept, history recorded, tagged with the search name), and the people are queued for the chosen Audience list.
/// Settings live in SysFiles\maps-autosync.json ({ jobs: { id: { on, list, lastAt, lastAdded, lastTotal, lastError } } }).
/// The daily refresh runs as its own process without the window, so the app applies the list additions and shows the
/// new contacts at its next check (YajesForm.ContactsSync.cs).
/// </summary>
internal static class MapsAutoSync
{
	private static readonly object sync = new object();

	private static string Path_()
	{
		return Path.Combine(Config.GetSysFolderPath(), "maps-autosync.json");
	}

	private static JObject Load()
	{
		try
		{
			string path = Path_();
			if (File.Exists(path))
			{
				JObject data = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
				if (!(data["jobs"] is JObject))
				{
					data["jobs"] = new JObject();
				}
				return data;
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("autosync", "Settings could not be read, starting empty: " + ex.Message);
		}
		return new JObject { ["jobs"] = new JObject() };
	}

	private static void Save(JObject data)
	{
		Utils.WriteAllTextAtomic(Path_(), data.ToString(Formatting.Indented), new UTF8Encoding(false));
	}

	private static string Text(string en, string ar)
	{
		return MapsJobRules.Text(en, ar);
	}

	/// <summary>Every search's auto-add setting and last result, for maps-state.</summary>
	public static JObject All()
	{
		lock (sync)
		{
			return (JObject)Load()["jobs"];
		}
	}

	public static void Set(string jobId, bool on, string list)
	{
		if (string.IsNullOrEmpty(jobId))
		{
			return;
		}
		lock (sync)
		{
			JObject data = Load();
			JObject jobs = (JObject)data["jobs"];
			JObject entry = jobs[jobId] as JObject ?? new JObject();
			entry["on"] = on;
			entry["list"] = list ?? "";
			jobs[jobId] = entry;
			Save(data);
		}
	}

	public static void Remove(string jobId)
	{
		lock (sync)
		{
			JObject data = Load();
			if (((JObject)data["jobs"]).Remove(jobId ?? ""))
			{
				Save(data);
			}
		}
	}

	public static void NoteListProblem(string listName, string en, string ar)
	{
		lock (sync)
		{
			JObject data = Load();
			foreach (JProperty item in ((JObject)data["jobs"]).Properties())
			{
				if (item.Value is JObject entry && string.Equals(ContactLists.CleanName(entry.Value<string>("list") ?? ""), listName, StringComparison.OrdinalIgnoreCase))
				{
					entry["lastError"] = Text(en, ar);
				}
			}
			Save(data);
		}
	}

	/// <summary>After a finished run of <paramref name="job"/>: adds its leads to the contacts store when the search has
	/// auto-add on. Returns null when it is off. Throws only on a store failure (the caller logs it).</summary>
	public static MapsAutoSyncResult AfterRun(MapsJob job)
	{
		if (job == null)
		{
			return null;
		}
		bool on;
		string listName;
		lock (sync)
		{
			JObject entry = ((JObject)Load()["jobs"])[job.Id] as JObject;
			on = entry != null && (entry.Value<bool?>("on") ?? false);
			listName = ContactLists.CleanName(entry?.Value<string>("list") ?? "");
		}
		if (!on)
		{
			return null;
		}
		MapsAutoSyncResult result = new MapsAutoSyncResult { List = listName };
		string error = "";
		try
		{
			List<ImportCandidate> candidates = new MapsStore().QueryAllPlaces("", job.Id).Where(row => !string.IsNullOrWhiteSpace(row.Phone))
				.Select(row => ContactImportPlanner.FromMapsLead(row.Title, row.Phone, row.Category, row.Address, row.Website, row.Emails, row.Rating, row.ReviewCount, row.PlaceId, row.Link, row.Latitude, row.Longitude))
				.ToList();
			result.Total = candidates.Count;
			if (candidates.Count > 0)
			{
				ContactStore store = new ContactStore(Path.Combine(Config.GetSysFolderPath(), "contacts.db"));
				ImportPlan plan = ContactImportPlanner.Plan(candidates, store.Names(), PhoneRules.CountryCode, PhoneRules.AutoPrefix);
				// Saved names are kept (no conflict choices): an automatic run never renames anyone.
				ContactImportResult committed = store.Commit(plan, null, "maps", job.Name, "auto:job:" + job.Id, listName, null, job.Name);
				result.Added = committed.Record.Added;
				if (listName.Length > 0 && committed.Members.Count > 0)
				{
					store.EnqueueListAdds(listName, committed.Members);
				}
			}
			MapsLog.Write("autosync", job.Name + ": " + result.Added.ToString(CultureInfo.InvariantCulture) + " new contact(s) of " + result.Total.ToString(CultureInfo.InvariantCulture) + " lead(s) with a phone" + (listName.Length > 0 ? ", list " + listName : "") + ".");
		}
		catch (Exception ex)
		{
			error = Text("New leads couldn't be added to your contacts: ", "تعذر إضافة النتائج الجديدة إلى جهات الاتصال: ") + ex.Message;
			MapsLog.Write("autosync", job.Name + " failed: " + ex.Message);
			throw;
		}
		finally
		{
			lock (sync)
			{
				JObject data = Load();
				JObject entry = ((JObject)data["jobs"])[job.Id] as JObject;
				if (entry != null)
				{
					entry["lastAt"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
					entry["lastAdded"] = result.Added;
					entry["lastTotal"] = result.Total;
					entry["lastError"] = error;
					Save(data);
				}
			}
		}
		return result;
	}
}
