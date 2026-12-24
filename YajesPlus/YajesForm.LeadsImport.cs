using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Contacts;
using YajesPlus.GoogleMaps;

namespace YajesPlus;

/// <summary>
/// 1.0.24 (P1): Google Maps leads -> the central contacts store (Contacts/ContactStore.cs) -> the contacts list
/// campaigns send to -> an Audience list, in one flow with a preview.
///   leads-import.preview  { filter } (the Leads view filter) or { jobId } (one saved search): plans the import (E.164
///                         dedup, new / already there / conflict / not a phone / twice in the results); nothing is written.
///   leads-import.commit   { id, choices: { e164: "imported" | "saved" }, useImported: bool, list: "name" }: writes the
///                         planned import in one transaction, adds the new people to the contacts list, renames the
///                         conflicts the user chose, saves / extends the Audience list, records the import history.
///                         Progress: host event { type: "leads-import", done, total }.
///   leads-import.history  the import history, newest first.
/// The old maps-to-contacts / leads-view.to-contacts commands use the same planner (saved names are kept).
/// </summary>
public partial class YajesForm
{
	private static readonly bool leadsImportCommandsRegistered = RegisterToolCommands("leads-import.", (form, type, payload) => form.ExecuteLeadsImportCommand(type, payload));

	private sealed class LeadsImportPreview
	{
		public string Id = "";

		public ImportPlan Plan;

		public string Label = "";

		public string SourceRef = "";

		public DateTime At;
	}

	private ContactStore contactStore;

	private LeadsImportPreview leadsImportPreview;

	private bool leadsImportRunning;

	private ContactStore ContactsDb()
	{
		return contactStore ?? (contactStore = new ContactStore(Path.Combine(Config.GetSysFolderPath(), "contacts.db")));
	}

	private WebCommandResult ExecuteLeadsImportCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch (type)
		{
		case "leads-import.preview":
			return new WebCommandResult { Data = LeadsImportPreviewData(payload) };
		case "leads-import.commit":
			return LeadsImportCommit(payload);
		case "leads-import.history":
			return new WebCommandResult { Data = new { imports = ContactsDb().Imports(100).Select(ImportRecordForWeb).ToList(), contacts = ContactsDb().Count() } };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>Numbers in the contacts list (E.164) with their names, as the user sees them now.</summary>
	private Dictionary<string, string> GridContactsByE164(out Dictionary<string, DataGridViewRow> rows)
	{
		Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
		rows = new Dictionary<string, DataGridViewRow>(StringComparer.Ordinal);
		string country = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string e164 = PhoneNormalizer.Normalize(Convert.ToString(row.Cells[0].Value) ?? "", country, autoPrefix);
			if (e164.Length == 0 || names.ContainsKey(e164))
			{
				continue;
			}
			names[e164] = gridTargets.Columns.Count > 1 ? (Convert.ToString(row.Cells[1].Value) ?? "").Trim() : "";
			rows[e164] = row;
		}
		return names;
	}

	/// <summary>The contacts that exist: the store, seeded once from the contacts list (copied, never moved), with the
	/// names the list shows now.</summary>
	private Dictionary<string, string> ExistingContacts(out Dictionary<string, DataGridViewRow> gridRows)
	{
		Dictionary<string, string> grid = GridContactsByE164(out gridRows);
		ContactStore store = ContactsDb();
		store.Seed(grid, "contacts-list");
		Dictionary<string, string> names = store.Names();
		foreach (KeyValuePair<string, string> item in grid)
		{
			if (item.Value.Length > 0 || !names.ContainsKey(item.Key))
			{
				names[item.Key] = item.Value;
			}
		}
		return names;
	}

	private List<ImportCandidate> LeadsImportCandidates(JObject payload, out string label, out string sourceRef)
	{
		string jobId = (payload.Value<string>("jobId") ?? "").Trim();
		List<ImportCandidate> candidates = new List<ImportCandidate>();
		if (jobId.Length > 0)
		{
			MapsJob job = MapsDb.GetJob(jobId);
			label = job?.Name ?? jobId;
			sourceRef = "job:" + jobId;
			foreach (MapsPlaceRow row in MapsDb.QueryAllPlaces("", jobId).Where(row => !string.IsNullOrWhiteSpace(row.Phone)))
			{
				candidates.Add(LeadCandidate(row, ""));
			}
		}
		else
		{
			JObject filter = (payload["filter"] as JObject)?.DeepClone() as JObject ?? new JObject();
			string q = (filter.Value<string>("q") ?? payload.Value<string>("q") ?? "").Trim();
			filter["q"] = q;
			label = (payload.Value<string>("label") ?? "").Trim();
			if (label.Length == 0)
			{
				label = q.Length > 0 ? q : MapsJobRules.Text("Google Maps leads", "نتائج خرائط Google");
			}
			sourceRef = "view:" + q;
			foreach (LeadViewRow item in LeadViewFiltered(filter, out HashSet<string> _).Where(item => !string.IsNullOrWhiteSpace(item.Row.Phone)))
			{
				candidates.Add(LeadCandidate(item.Row, item.City));
			}
		}
		return candidates;
	}

	private static ImportCandidate LeadCandidate(MapsPlaceRow row, string city)
	{
		ImportCandidate candidate = ContactImportPlanner.FromMapsLead(row.Title, row.Phone, row.Category, row.Address, row.Website, row.Emails, row.Rating, row.ReviewCount, row.PlaceId, row.Link, row.Latitude, row.Longitude);
		if (!string.IsNullOrWhiteSpace(city))
		{
			candidate.Fields.City = city.Trim();
		}
		return candidate;
	}

	private object LeadsImportPreviewData(JObject payload)
	{
		if (leadsImportRunning)
		{
			throw new InvalidOperationException(MapsJobRules.Text("An import is still running. Wait for it to finish.", "ما زال استيراد سابق يعمل. انتظر حتى ينتهي."));
		}
		List<ImportCandidate> candidates = LeadsImportCandidates(payload, out string label, out string sourceRef);
		if (candidates.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("There are no leads with phone numbers to add.", "لا توجد نتائج تحتوي على أرقام هواتف لإضافتها."));
		}
		ImportPlan plan = ContactImportPlanner.Plan(candidates, ExistingContacts(out Dictionary<string, DataGridViewRow> _), PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		leadsImportPreview = new LeadsImportPreview { Id = Guid.NewGuid().ToString("N"), Plan = plan, Label = label, SourceRef = sourceRef, At = DateTime.UtcNow };
		return new
		{
			id = leadsImportPreview.Id,
			label,
			suggestedList = ContactLists.CleanName(label),
			total = plan.Rows.Count,
			added = plan.Count(ImportRowStatus.New),
			same = plan.Count(ImportRowStatus.Same),
			conflicts = plan.Count(ImportRowStatus.Conflict),
			invalid = plan.Count(ImportRowStatus.Invalid),
			duplicates = plan.Count(ImportRowStatus.DuplicateInBatch),
			landlines = plan.Landlines,
			conflictRows = plan.Rows.Where(row => row.Status == ImportRowStatus.Conflict).Take(500)
				.Select(row => new { e164 = row.E164, name = row.Name, existingName = row.ExistingName, category = row.Fields.Category, city = row.Fields.City }).ToList(),
			sample = plan.Rows.Where(row => row.Status == ImportRowStatus.New).Take(8)
				.Select(row => new { e164 = row.E164, name = row.Name, kind = row.Kind, category = row.Fields.Category, city = row.Fields.City }).ToList(),
			contacts = ContactsDb().Count(),
			lists = AudienceData().Lists.Select(list => new { id = list.Id, name = list.Name, count = list.Members.Count }).ToList()
		};
	}

	private WebCommandResult LeadsImportCommit(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		LeadsImportPreview preview = leadsImportPreview;
		if (preview == null || !string.Equals(preview.Id, id, StringComparison.Ordinal))
		{
			throw new InvalidOperationException(MapsJobRules.Text("This preview is out of date. Open the import again.", "هذه المعاينة قديمة. افتح الاستيراد مرة أخرى."));
		}
		if (leadsImportRunning)
		{
			throw new InvalidOperationException(MapsJobRules.Text("An import is still running. Wait for it to finish.", "ما زال استيراد سابق يعمل. انتظر حتى ينتهي."));
		}
		bool useImported = payload.Value<bool?>("useImported") ?? false;
		Dictionary<string, ConflictChoice> choices = new Dictionary<string, ConflictChoice>(StringComparer.Ordinal);
		foreach (ImportPlanRow row in preview.Plan.Rows.Where(row => row.Status == ImportRowStatus.Conflict))
		{
			choices[row.E164] = useImported ? ConflictChoice.UseImported : ConflictChoice.KeepExisting;
		}
		if (payload["choices"] is JObject picked)
		{
			foreach (JProperty item in picked.Properties())
			{
				if (choices.ContainsKey(item.Name))
				{
					choices[item.Name] = string.Equals(Convert.ToString(item.Value), "imported", StringComparison.OrdinalIgnoreCase) ? ConflictChoice.UseImported : ConflictChoice.KeepExisting;
				}
			}
		}
		string listName = ContactLists.CleanName(payload.Value<string>("list") ?? "");
		leadsImportRunning = true;
		leadsImportPreview = null;
		return new WebCommandResult
		{
			Async = async () =>
			{
				try
				{
					ContactStore store = ContactsDb();
					ContactImportResult result = await Task.Run(() => store.Commit(preview.Plan, choices, "maps", preview.Label, preview.SourceRef, listName,
						(done, total) => LeadsImportProgress(done, total), preview.Label));
					return LeadsImportApply(result, preview.Plan, listName);
				}
				finally
				{
					leadsImportRunning = false;
				}
			},
			After = PushWebState
		};
	}

	private void LeadsImportProgress(int done, int total)
	{
		try
		{
			BeginInvoke(new Action(delegate
			{
				if (webShell != null && webShell.IsReady)
				{
					webShell.PostObject(new { type = "leads-import", phase = "progress", done, total });
				}
			}));
		}
		catch (Exception)
		{
			// The window is closing; the import itself is already written.
		}
	}

	/// <summary>On the UI thread after the store committed: the contacts list and the Audience list follow the store.</summary>
	private object LeadsImportApply(ContactImportResult result, ImportPlan plan, string listName)
	{
		Dictionary<string, string> grid = GridContactsByE164(out Dictionary<string, DataGridViewRow> rows);
		int gridAdded = 0;
		SuspendMainRefresh();
		try
		{
			// Everyone usable in this import is in the contacts list afterwards (also numbers the store had but the list
			// lost), each exactly once.
			foreach (KeyValuePair<string, string> member in result.Members)
			{
				if (!grid.ContainsKey(member.Key))
				{
					gridTargets.Rows.Add(member.Key, member.Value);
					grid[member.Key] = member.Value;
					gridAdded++;
				}
			}
			foreach (KeyValuePair<string, string> renamed in result.Renamed)
			{
				if (rows.TryGetValue(renamed.Key, out DataGridViewRow row) && gridTargets.Columns.Count > 1)
				{
					row.Cells[1].Value = renamed.Value;
				}
			}
		}
		finally
		{
			ResumeMainRefresh();
		}
		string listId = "";
		int listAdded = 0;
		if (listName.Length > 0 && result.Members.Count > 0)
		{
			ContactListData data = AudienceData();
			DateTime now = DateTime.Now;
			List<ContactListMember> members = result.Members.Select(item => new ContactListMember { Phone = item.Key, Name = item.Value }).ToList();
			ContactList list = data.Lists.FirstOrDefault(item => string.Equals(ContactLists.CleanName(item.Name), listName, StringComparison.OrdinalIgnoreCase));
			if (list == null)
			{
				if (data.Lists.Count >= ContactLists.MaxLists)
				{
					throw new InvalidOperationException(MapsJobRules.Text("The contacts were added, but the list wasn't saved: you have the most lists allowed. Delete one first.", "أُضيفت جهات الاتصال، لكن لم تُحفظ القائمة: وصلت إلى الحد الأقصى للقوائم. احذف قائمة أولًا."));
				}
				list = ContactLists.Create(data, listName, members, now);
				listAdded = list.Members.Count;
			}
			else
			{
				listAdded = ContactLists.AddMembers(list, members, now);
			}
			listId = list.Id;
			SaveAudienceData();
		}
		RefreshMainScreens();
		// 1.0.26: rule lists see the new contacts at once; the list is written to the store a moment later.
		RefreshRuleLists(force: true);
		ContactImportRecord record = result.Record;
		return new
		{
			importId = record.Id,
			added = record.Added,
			updated = record.Updated,
			unchanged = record.Unchanged,
			conflictsKept = record.ConflictsKept,
			invalid = record.Invalid,
			duplicates = record.Duplicates,
			landlines = plan.Landlines,
			addedToList = gridAdded,
			listId,
			listName = listId.Length > 0 ? listName : "",
			listAdded,
			count = ContactRowCount(),
			contacts = ContactsDb().Count()
		};
	}

	/// <summary>The old one-click "Add to contacts" (Leads toolbar, saved search menu): same planner and store,
	/// saved names kept, no list.</summary>
	private WebCommandResult LeadsImportDirect(JObject payload)
	{
		LeadsImportPreviewData(payload);
		LeadsImportPreview planned = leadsImportPreview;
		ContactImportResult result = ContactsDb().Commit(planned.Plan, null, "maps", planned.Label, planned.SourceRef, "", null, planned.Label);
		leadsImportPreview = null;
		JObject data = JObject.FromObject(LeadsImportApply(result, planned.Plan, ""));
		// The Leads page reads "added" as the people added to the contacts list.
		data["added"] = data["addedToList"];
		return new WebCommandResult { Data = data, After = PushWebState };
	}

	private static object ImportRecordForWeb(ContactImportRecord record)
	{
		return new
		{
			id = record.Id,
			source = record.Source,
			label = record.Label,
			at = record.At,
			total = record.Total,
			added = record.Added,
			updated = record.Updated,
			unchanged = record.Unchanged,
			conflictsKept = record.ConflictsKept,
			invalid = record.Invalid,
			duplicates = record.Duplicates,
			list = record.ListName
		};
	}
}
