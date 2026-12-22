using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using WASender;
using YajesPlus.Crm;
using YajesPlus.Google;

namespace YajesPlus;

/// <summary>CRM: lead pipeline, tags, saved segments, lead score and follow-up reminders, driven from the Web UI ("crm." commands).</summary>
public partial class YajesForm
{
	private static readonly bool crmCommandsRegistered = RegisterToolCommands("crm.", (form, type, payload) => form.ExecuteCrmCommand(type, payload));

	private const string CrmStagesSetting = "stages";

	private const string CrmLostReasonsSetting = "lost_reasons";

	private const string CrmWeightsSetting = "score_weights";

	private CrmStore crmStore;

	private CrmStore CrmDb
	{
		get
		{
			if (crmStore == null)
			{
				crmStore = new CrmStore(Path.Combine(Config.GetSysFolderPath(), "crm.db"));
			}
			return crmStore;
		}
	}

	private static string CrmText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private WebCommandResult ExecuteCrmCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "crm.state":
			return new WebCommandResult { Data = CrmStateForWeb() };
		case "crm.query":
			return new WebCommandResult { Data = CrmQuery(payload) };
		case "crm.set-stage":
			return new WebCommandResult { Data = CrmSetStage(payload) };
		case "crm.touch":
			return new WebCommandResult { Data = CrmTouch(payload) };
		case "crm.record-save":
			return new WebCommandResult { Data = CrmRecordSave(payload) };
		case "crm.tags-bulk":
			return new WebCommandResult { Data = CrmTagsBulk(payload) };
		case "crm.segment-save":
			return new WebCommandResult { Data = CrmSegmentSave(payload) };
		case "crm.segment-delete":
			CrmDb.DeleteSegment(payload.Value<string>("id") ?? "");
			return new WebCommandResult { Data = new { ok = true, segments = CrmSegmentsForWeb() } };
		case "crm.segments":
			return new WebCommandResult { Data = new { segments = CrmSegmentsForWeb() } };
		case "crm.segment-numbers":
			return new WebCommandResult { Data = CrmSegmentNumbers(payload) };
		case "crm.segment-to-contacts":
			return CrmSegmentToContacts(payload);
		case "crm.settings-save":
			return new WebCommandResult { Data = CrmSettingsSave(payload) };
		case "crm.reminder-add":
			return CrmReminderAdd(payload);
		case "crm.reminders":
			return new WebCommandResult { Data = CrmReminders(payload) };
		case "crm.reminder-done":
			CrmDb.SetReminderDone(payload.Value<long?>("id") ?? 0, payload.Value<bool?>("done") ?? true);
			return new WebCommandResult { Data = CrmReminders(payload) };
		case "crm.reminder-snooze":
			return new WebCommandResult { Data = CrmReminderSnooze(payload) };
		case "crm.reminder-delete":
			return new WebCommandResult { Data = CrmReminderDelete(payload) };
		case "crm.due":
			return new WebCommandResult { Data = CrmDue() };
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	// ----- Settings ----------------------------------------------------------------------------

	private List<CrmStage> CrmStages()
	{
		return CrmLogic.NormalizeStages(CrmDb.GetSetting(CrmStagesSetting, CrmLogic.DefaultStages()));
	}

	private List<CrmStage> CrmLostReasons()
	{
		return CrmLogic.NormalizeLostReasons(CrmDb.GetSetting(CrmLostReasonsSetting, CrmLogic.DefaultLostReasons()));
	}

	private CrmWeights CrmWeights()
	{
		return CrmLogic.NormalizeWeights(CrmDb.GetSetting(CrmWeightsSetting, new CrmWeights()));
	}

	private object CrmSettingsSave(JObject payload)
	{
		List<CrmStage> before = CrmStages();
		if (payload["stages"] is JArray stagesJson)
		{
			List<CrmStage> stages = CrmLogic.NormalizeStages(stagesJson.ToObject<List<CrmStage>>() ?? new List<CrmStage>());
			List<string> removed = before.Select(stage => stage.Id).Where(id => !stages.Any(stage => stage.Id == id)).ToList();
			CrmDb.SetSetting(CrmStagesSetting, stages);
			if (removed.Count > 0)
			{
				CrmDb.MoveStage(removed, CrmLogic.StageNew);
			}
		}
		if (payload["lostReasons"] is JArray reasonsJson)
		{
			CrmDb.SetSetting(CrmLostReasonsSetting, CrmLogic.NormalizeLostReasons(reasonsJson.ToObject<List<CrmStage>>() ?? new List<CrmStage>()));
		}
		if (payload["weights"] is JObject weightsJson)
		{
			CrmDb.SetSetting(CrmWeightsSetting, CrmLogic.NormalizeWeights(weightsJson.ToObject<CrmWeights>()));
		}
		return CrmStateForWeb();
	}

	private object CrmStateForWeb()
	{
		CrmWeights weights = CrmWeights();
		Dictionary<string, List<string>> tags = CrmDb.ReadTags();
		var tagCounts = tags.SelectMany(entry => entry.Value)
			.GroupBy(tag => tag, StringComparer.OrdinalIgnoreCase)
			.Select(group => new { tag = group.First(), count = group.Count() })
			.OrderBy(item => item.tag, StringComparer.CurrentCultureIgnoreCase)
			.ToList();
		GoogleTokens tokens = GoogleConfig.Available ? Google.Current : null;
		return new
		{
			stages = CrmStages(),
			lostReasons = CrmLostReasons(),
			weights = weights,
			maxScore = CrmLogic.MaxScore(weights),
			segments = CrmSegmentsForWeb(),
			tags = tagCounts,
			dueCount = CrmDb.DueCount(DateTime.Now),
			google = new
			{
				connected = tokens != null && !tokens.NeedsReconnect,
				calendar = tokens != null && !tokens.NeedsReconnect && tokens.HasScope(GoogleConfig.ScopeCalendar)
			}
		};
	}

	// ----- Records -----------------------------------------------------------------------------

	/// <summary>Leads (maps.db) + contacts (contact list) + records kept only in the CRM, merged by phone, with stage, tags, score and reminders.</summary>
	private List<CrmRecord> BuildCrmRecords(out List<CrmStage> stages, out CrmWeights weights)
	{
		stages = CrmStages();
		weights = CrmWeights();
		HashSet<string> stageIds = new HashSet<string>(stages.Select(stage => stage.Id), StringComparer.Ordinal);
		List<CrmRecord> records = new List<CrmRecord>();
		Dictionary<string, CrmRecord> byKey = new Dictionary<string, CrmRecord>(StringComparer.Ordinal);
		Dictionary<string, CrmRecord> byPhone = new Dictionary<string, CrmRecord>(StringComparer.Ordinal);
		void Add(CrmRecord record)
		{
			if (string.IsNullOrEmpty(record.Key) || byKey.ContainsKey(record.Key))
			{
				return;
			}
			records.Add(record);
			byKey[record.Key] = record;
			string phoneKey = CrmLogic.PhoneKey(record.Phone);
			if (phoneKey.Length >= 6 && !byPhone.ContainsKey(phoneKey))
			{
				byPhone[phoneKey] = record;
			}
		}
		try
		{
			foreach (CrmRecord lead in CrmStore.ReadMapsLeads(Path.Combine(Config.GetSysFolderPath(), "maps.db")))
			{
				Add(lead);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("CRM leads", ex);
		}
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (row.IsNewRow)
			{
				continue;
			}
			string phone = Convert.ToString(row.Cells[0].Value) ?? "";
			string name = gridTargets.Columns.Count > 1 ? Convert.ToString(row.Cells[1].Value) ?? "" : "";
			string digits = CrmLogic.Digits(phone);
			if (digits.Length < 6)
			{
				continue;
			}
			string phoneKey = CrmLogic.PhoneKey(phone);
			if (byPhone.ContainsKey(phoneKey))
			{
				continue;
			}
			Add(new CrmRecord { Key = "c:" + digits, Kind = "contact", Origin = "contacts", Name = name.Trim(), Phone = phone.Trim() });
		}
		Dictionary<string, CrmRecordState> states = CrmDb.ReadStates();
		foreach (CrmRecordState state in states.Values)
		{
			if (byKey.ContainsKey(state.Key))
			{
				continue;
			}
			string phoneKey = CrmLogic.PhoneKey(state.Phone);
			if (state.Key.StartsWith("c:", StringComparison.Ordinal) && phoneKey.Length >= 6 && byPhone.ContainsKey(phoneKey))
			{
				continue;
			}
			Add(new CrmRecord
			{
				Key = state.Key,
				Kind = state.Kind == "lead" ? "lead" : "contact",
				Origin = "crm",
				Name = state.Name,
				Phone = state.Phone
			});
		}
		Dictionary<string, (bool Replied, string LastOut)> activity = CrmWhatsAppActivity();
		Dictionary<string, List<string>> tags = CrmDb.ReadTags();
		Dictionary<string, string> reminders = CrmDb.NextReminders();
		foreach (CrmRecord record in records)
		{
			string stage = CrmLogic.StageNew;
			if (states.TryGetValue(record.Key, out CrmRecordState state))
			{
				if (stageIds.Contains(state.Stage))
				{
					stage = state.Stage;
				}
				record.LostReason = stage == CrmLogic.StageLost ? state.LostReason : "";
				record.LastContacted = state.LastContacted;
				record.StageChangedAt = state.StageChangedAt;
				if (!string.IsNullOrWhiteSpace(state.Source))
				{
					record.Source = state.Source;
				}
			}
			record.Stage = stage;
			string phoneKey = CrmLogic.PhoneKey(record.Phone);
			if (phoneKey.Length >= 6 && activity.TryGetValue(phoneKey, out var seen))
			{
				record.Replied = seen.Replied;
				record.LastContacted = CrmLogic.Latest(record.LastContacted, seen.LastOut);
			}
			record.Tags = tags.TryGetValue(record.Key, out List<string> list) ? list : new List<string>();
			record.NextReminder = reminders.TryGetValue(record.Key, out string due) ? due : "";
			record.Score = CrmLogic.Score(record, weights);
		}
		return records;
	}

	/// <summary>From the saved numbers log: did the number ever write to us, and when did we last write to it.</summary>
	private Dictionary<string, (bool Replied, string LastOut)> CrmWhatsAppActivity()
	{
		Dictionary<string, (bool, string)> result = new Dictionary<string, (bool, string)>(StringComparer.Ordinal);
		try
		{
			lock (inboxNumbersLock)
			{
				InboxEnsureNumbersLoadedLocked();
				foreach (InboxSavedNumber item in inboxSavedNumbers ?? new List<InboxSavedNumber>())
				{
					string key = CrmLogic.PhoneKey(item.Number);
					if (key.Length < 6)
					{
						continue;
					}
					bool replied = item.InCount > 0 || (item.Direction == "in" && item.OutCount == 0);
					DateTime? last = item.OutCount > 0 ? CrmLogic.ParseLocal(item.LastSeen) : null;
					string lastOut = last == null ? "" : CrmLogic.FormatLocal(last.Value);
					if (result.TryGetValue(key, out (bool Replied, string LastOut) existing))
					{
						result[key] = (existing.Replied || replied, CrmLogic.Latest(existing.LastOut, lastOut));
					}
					else
					{
						result[key] = (replied, lastOut);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("CRM activity", ex);
		}
		return result;
	}

	private static CrmFilter CrmReadFilter(JToken token)
	{
		if (token is JObject json)
		{
			try
			{
				return json.ToObject<CrmFilter>() ?? new CrmFilter();
			}
			catch (Exception)
			{
				throw new InvalidOperationException(CrmText("The filter could not be read. Clear it and try again.", "تعذرت قراءة الفلتر. امسحه وحاول مرة أخرى."));
			}
		}
		return new CrmFilter();
	}

	private object CrmQuery(JObject payload)
	{
		List<CrmRecord> all = BuildCrmRecords(out List<CrmStage> stages, out CrmWeights weights);
		CrmFilter filter = CrmReadFilter(payload["filter"]);
		DateTime now = DateTime.Now;
		List<CrmRecord> matched = all.Where(record => CrmLogic.Matches(record, filter, now)).ToList();
		string sort = payload.Value<string>("sort") ?? "score";
		int direction = payload.Value<int?>("dir") ?? -1;
		List<CrmRecord> sorted = CrmLogic.Sort(matched, sort, direction, stages);
		string view = payload.Value<string>("view") ?? "list";
		if (view == "board")
		{
			int perStage = CrmLogic.Clamp(payload.Value<int?>("perStage") ?? 60, 1, 500);
			Dictionary<string, int> counts = stages.ToDictionary(stage => stage.Id, stage => 0, StringComparer.Ordinal);
			Dictionary<string, List<CrmRecord>> columns = stages.ToDictionary(stage => stage.Id, stage => new List<CrmRecord>(), StringComparer.Ordinal);
			foreach (CrmRecord record in sorted)
			{
				if (!counts.ContainsKey(record.Stage))
				{
					continue;
				}
				counts[record.Stage]++;
				if (columns[record.Stage].Count < perStage)
				{
					columns[record.Stage].Add(record);
				}
			}
			return new { total = matched.Count, all = all.Count, counts, columns, maxScore = CrmLogic.MaxScore(weights) };
		}
		int offset = Math.Max(0, payload.Value<int?>("offset") ?? 0);
		int limit = CrmLogic.Clamp(payload.Value<int?>("limit") ?? 100, 1, 500);
		Dictionary<string, int> stageCounts = stages.ToDictionary(stage => stage.Id, stage => matched.Count(record => record.Stage == stage.Id), StringComparer.Ordinal);
		return new
		{
			total = matched.Count,
			all = all.Count,
			counts = stageCounts,
			rows = sorted.Skip(offset).Take(limit).ToList(),
			offset,
			limit,
			maxScore = CrmLogic.MaxScore(weights)
		};
	}

	private CrmRecord CrmFind(string key, out List<CrmStage> stages)
	{
		List<CrmRecord> all = BuildCrmRecords(out stages, out _);
		CrmRecord record = all.FirstOrDefault(item => item.Key == key);
		if (record == null)
		{
			throw new InvalidOperationException(CrmText("That lead or contact is no longer available.", "هذا العميل المحتمل أو جهة الاتصال لم يعد متاحًا."));
		}
		return record;
	}

	private CrmRecordState CrmStateFor(CrmRecord record)
	{
		CrmRecordState state = CrmDb.GetState(record.Key) ?? new CrmRecordState
		{
			Key = record.Key,
			Stage = record.Stage,
			StageChangedAt = CrmStore.Now()
		};
		state.Kind = record.Kind;
		state.Name = CrmLogic.Clip(record.Name ?? "", 200);
		state.Phone = CrmLogic.Clip(record.Phone ?? "", 60);
		return state;
	}

	private object CrmSetStage(JObject payload)
	{
		string key = payload.Value<string>("key") ?? "";
		string stage = payload.Value<string>("stage") ?? "";
		string lostReason = (payload.Value<string>("lostReason") ?? "").Trim();
		CrmRecord record = CrmFind(key, out List<CrmStage> stages);
		if (!stages.Any(item => item.Id == stage))
		{
			throw new InvalidOperationException(CrmText("That stage no longer exists.", "هذه المرحلة لم تعد موجودة."));
		}
		if (stage == CrmLogic.StageLost && lostReason.Length == 0)
		{
			throw new InvalidOperationException(CrmText("Pick a reason for losing this lead.", "اختر سبب خسارة هذا العميل."));
		}
		CrmRecordState state = CrmStateFor(record);
		if (state.Stage != stage)
		{
			state.StageChangedAt = CrmStore.Now();
		}
		state.Stage = stage;
		state.LostReason = stage == CrmLogic.StageLost ? CrmLogic.Clip(lostReason, 120) : "";
		if (stage == "contacted")
		{
			state.LastContacted = CrmLogic.Latest(state.LastContacted, CrmStore.Now());
		}
		CrmDb.SaveState(state);
		return new { ok = true, key, stage, lostReason = state.LostReason };
	}

	private object CrmTouch(JObject payload)
	{
		CrmRecord record = CrmFind(payload.Value<string>("key") ?? "", out _);
		CrmRecordState state = CrmStateFor(record);
		state.LastContacted = CrmStore.Now();
		CrmDb.SaveState(state);
		return new { ok = true, lastContacted = state.LastContacted };
	}

	private object CrmRecordSave(JObject payload)
	{
		CrmRecord record = CrmFind(payload.Value<string>("key") ?? "", out _);
		if (payload["source"] != null)
		{
			CrmRecordState state = CrmStateFor(record);
			state.Source = CrmLogic.Clip((payload.Value<string>("source") ?? "").Trim(), 80);
			CrmDb.SaveState(state);
		}
		if (payload["tags"] is JArray tags)
		{
			CrmDb.SetTags(record.Key, tags.Select(tag => Convert.ToString(tag, CultureInfo.InvariantCulture)));
			if (CrmDb.GetState(record.Key) == null)
			{
				// Keep name and phone so a tagged contact stays in the CRM after the contact list is cleared.
				CrmDb.SaveState(CrmStateFor(record));
			}
		}
		return new { ok = true };
	}

	private object CrmTagsBulk(JObject payload)
	{
		string tag = CrmLogic.NormalizeTag(payload.Value<string>("tag") ?? "");
		if (tag.Length == 0)
		{
			throw new InvalidOperationException(CrmText("Type a tag first.", "اكتب الوسم أولًا."));
		}
		bool remove = payload.Value<bool?>("remove") ?? false;
		List<CrmRecord> all = BuildCrmRecords(out _, out _);
		CrmFilter filter = CrmReadFilter(payload["filter"]);
		DateTime now = DateTime.Now;
		List<CrmRecord> matched = all.Where(record => CrmLogic.Matches(record, filter, now)).ToList();
		if (!remove)
		{
			Dictionary<string, CrmRecordState> states = CrmDb.ReadStates();
			foreach (CrmRecord record in matched.Where(item => item.Kind == "contact" && !states.ContainsKey(item.Key)))
			{
				CrmDb.SaveState(CrmStateFor(record));
			}
		}
		int changed = CrmDb.BulkTag(matched.Select(record => record.Key), tag, remove);
		return new { ok = true, changed, matched = matched.Count };
	}

	// ----- Segments ----------------------------------------------------------------------------

	private List<object> CrmSegmentsForWeb()
	{
		return CrmDb.ListSegments().Select(segment => (object)new
		{
			id = segment.Id,
			name = segment.Name,
			filter = segment.Filter,
			modifiedAt = segment.ModifiedAt
		}).ToList();
	}

	private object CrmSegmentSave(JObject payload)
	{
		string name = CrmLogic.Clip((payload.Value<string>("name") ?? "").Trim(), 80);
		if (name.Length == 0)
		{
			throw new InvalidOperationException(CrmText("Give the segment a name.", "اكتب اسمًا للشريحة."));
		}
		string id = payload.Value<string>("id") ?? "";
		if (id.Length == 0 && CrmDb.ListSegments().Any(segment => string.Equals(segment.Name, name, StringComparison.CurrentCultureIgnoreCase)))
		{
			throw new InvalidOperationException(CrmText("A segment with that name already exists.", "توجد شريحة بهذا الاسم بالفعل."));
		}
		CrmSegment saved = CrmDb.SaveSegment(id, name, CrmReadFilter(payload["filter"]));
		return new { ok = true, id = saved.Id, segments = CrmSegmentsForWeb() };
	}

	/// <summary>Members of a saved segment that have a phone number, evaluated now.</summary>
	private List<CrmRecord> CrmSegmentMembers(string id, out CrmSegment segment)
	{
		segment = CrmDb.GetSegment(id ?? "");
		if (segment == null)
		{
			throw new InvalidOperationException(CrmText("That segment no longer exists.", "هذه الشريحة لم تعد موجودة."));
		}
		List<CrmRecord> all = BuildCrmRecords(out _, out _);
		DateTime now = DateTime.Now;
		CrmFilter filter = segment.Filter;
		return all.Where(record => CrmLogic.Matches(record, filter, now)).ToList();
	}

	private object CrmSegmentNumbers(JObject payload)
	{
		List<CrmRecord> members = CrmSegmentMembers(payload.Value<string>("id"), out CrmSegment segment);
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		List<string> numbers = new List<string>();
		List<string> names = new List<string>();
		int skipped = 0;
		foreach (CrmRecord record in members)
		{
			string key = CrmLogic.PhoneKey(record.Phone);
			if (key.Length < 6)
			{
				skipped++;
				continue;
			}
			if (!seen.Add(key))
			{
				continue;
			}
			numbers.Add(record.Phone.Trim());
			names.Add(record.Name ?? "");
		}
		return new { id = segment.Id, name = segment.Name, numbers, names, count = numbers.Count, matched = members.Count, skipped };
	}

	private WebCommandResult CrmSegmentToContacts(JObject payload)
	{
		List<CrmRecord> members = CrmSegmentMembers(payload.Value<string>("id"), out CrmSegment segment);
		bool replace = string.Equals(payload.Value<string>("mode"), "replace", StringComparison.OrdinalIgnoreCase);
		List<CrmRecord> withPhone = members.Where(record => CrmLogic.PhoneKey(record.Phone).Length >= 6).ToList();
		if (withPhone.Count == 0)
		{
			throw new InvalidOperationException(CrmText("Nobody in this segment has a phone number.", "لا يوجد أحد في هذه الشريحة لديه رقم هاتف."));
		}
		if (replace)
		{
			gridTargets.Rows.Clear();
		}
		HashSet<string> existing = new HashSet<string>(StringComparer.Ordinal);
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (!row.IsNewRow)
			{
				existing.Add(CrmLogic.PhoneKey(Convert.ToString(row.Cells[0].Value)));
			}
		}
		int added = 0;
		foreach (CrmRecord record in withPhone)
		{
			if (!existing.Add(CrmLogic.PhoneKey(record.Phone)))
			{
				continue;
			}
			string phone = record.Phone.Replace("+", "").Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
			gridTargets.Rows.Add(phone, record.Name ?? "");
			added++;
		}
		RefreshMainScreens();
		webRunningState = false;
		return new WebCommandResult
		{
			Data = new { ok = true, name = segment.Name, added, matched = members.Count, count = ContactRowCount() },
			After = PushWebState
		};
	}

	// ----- Follow-up reminders -----------------------------------------------------------------

	private WebCommandResult CrmReminderAdd(JObject payload)
	{
		CrmRecord record = CrmFind(payload.Value<string>("key") ?? "", out _);
		int days = payload.Value<int?>("days") ?? 1;
		if (days < 0 || days > 3650)
		{
			throw new InvalidOperationException(CrmText("Enter a number of days from 0 to 3650.", "أدخل عدد أيام من 0 إلى 3650."));
		}
		string note = CrmLogic.Clip((payload.Value<string>("note") ?? "").Trim(), 500);
		DateTime due = CrmLogic.FollowUpDue(DateTime.Now, days, payload.Value<string>("time") ?? "");
		if (CrmDb.GetState(record.Key) == null)
		{
			CrmDb.SaveState(CrmStateFor(record));
		}
		CrmReminder reminder = CrmDb.AddReminder(new CrmReminder
		{
			Key = record.Key,
			Name = CrmLogic.Clip(record.Name ?? "", 200),
			Phone = CrmLogic.Clip(record.Phone ?? "", 60),
			DueAt = CrmLogic.FormatLocal(due),
			Note = note
		});
		bool wantCalendar = payload.Value<bool?>("calendar") ?? true;
		GoogleTokens tokens = GoogleConfig.Available ? Google.Current : null;
		bool canCalendar = tokens != null && !tokens.NeedsReconnect && tokens.HasScope(GoogleConfig.ScopeCalendar);
		if (!wantCalendar || !canCalendar)
		{
			return new WebCommandResult { Data = new { ok = true, reminder, google = "off", googleMessage = "" } };
		}
		// Reuse Connect Google's follow-up event (google.followup) instead of a second calendar path.
		JObject followUp = new JObject
		{
			["name"] = record.Name ?? "",
			["phone"] = record.Phone ?? "",
			["note"] = note,
			["date"] = due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
			["time"] = due.ToString("HH:mm", CultureInfo.InvariantCulture)
		};
		WebCommandResult calendar;
		try
		{
			calendar = GoogleFollowUp(followUp);
		}
		catch (Exception ex)
		{
			return new WebCommandResult { Data = new { ok = true, reminder, google = "failed", googleMessage = WebFriendlyError(ex) } };
		}
		long reminderId = reminder.Id;
		return new WebCommandResult
		{
			Async = async () =>
			{
				string status = "added";
				string message = "";
				try
				{
					object created = calendar.Async != null ? await calendar.Async() : calendar.Data;
					JObject result = created == null ? new JObject() : JObject.FromObject(created);
					CrmDb.SetReminderGoogle(reminderId, result.Value<string>("id") ?? "", result.Value<string>("link") ?? "");
				}
				catch (Exception ex)
				{
					Utils.LogError("CRM calendar", ex);
					status = "failed";
					message = ex is InvalidOperationException ? ex.Message : WebFriendlyError(ex);
				}
				return new { ok = true, reminder = CrmDb.GetReminder(reminderId), google = status, googleMessage = message };
			}
		};
	}

	private object CrmReminders(JObject payload)
	{
		bool includeDone = string.Equals(payload.Value<string>("show"), "all", StringComparison.OrdinalIgnoreCase);
		DateTime now = DateTime.Now;
		string nowText = CrmLogic.FormatLocal(now);
		string today = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
		var rows = CrmDb.ListReminders(includeDone, 500).Select(item => new
		{
			id = item.Id,
			key = item.Key,
			name = item.Name,
			phone = item.Phone,
			dueAt = item.DueAt,
			note = item.Note,
			done = item.Done,
			due = !item.Done && string.CompareOrdinal(item.DueAt, nowText) <= 0,
			today = !item.Done && item.DueAt.StartsWith(today, StringComparison.Ordinal),
			googleLink = item.GoogleLink,
			inGoogle = item.GoogleEventId.Length > 0
		}).ToList();
		return new { rows, dueCount = CrmDb.DueCount(now) };
	}

	private object CrmReminderSnooze(JObject payload)
	{
		long id = payload.Value<long?>("id") ?? 0;
		CrmReminder reminder = CrmDb.GetReminder(id);
		if (reminder == null)
		{
			throw new InvalidOperationException(CrmText("That reminder no longer exists.", "هذا التذكير لم يعد موجودًا."));
		}
		int days = CrmLogic.Clamp(payload.Value<int?>("days") ?? 1, 0, 3650);
		DateTime? current = CrmLogic.ParseLocal(reminder.DueAt);
		string time = current == null ? "" : current.Value.ToString("HH:mm", CultureInfo.InvariantCulture);
		CrmDb.SetReminderDue(id, CrmLogic.FormatLocal(CrmLogic.FollowUpDue(DateTime.Now, days, time)));
		return CrmReminders(payload);
	}

	private object CrmReminderDelete(JObject payload)
	{
		long id = payload.Value<long?>("id") ?? 0;
		CrmReminder reminder = CrmDb.GetReminder(id);
		CrmDb.DeleteReminder(id);
		if (reminder != null && reminder.GoogleEventId.Length > 0 && GoogleConfig.Available && Google.Connected)
		{
			string eventId = reminder.GoogleEventId;
			_ = Task.Run(async () =>
			{
				try
				{
					await GoogleApi.DeleteEventAsync(eventId).ConfigureAwait(false);
				}
				catch (Exception ex)
				{
					Utils.LogError("CRM calendar", ex);
				}
			});
		}
		return CrmReminders(payload);
	}

	private object CrmDue()
	{
		DateTime now = DateTime.Now;
		string nowText = CrmLogic.FormatLocal(now);
		var due = CrmDb.ListReminders(includeDone: false, 50)
			.Where(item => string.CompareOrdinal(item.DueAt, nowText) <= 0)
			.Select(item => new { id = item.Id, key = item.Key, name = item.Name, phone = item.Phone, dueAt = item.DueAt })
			.ToList();
		return new { dueCount = CrmDb.DueCount(now), due };
	}
}
