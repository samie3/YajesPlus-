using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;
using YajesPlus.GoogleMaps;

namespace YajesPlus;

/// <summary>
/// 1.0.26 (P1, B1 finish): the Contacts list is kept in the contacts store (SysFiles\contacts.db) instead of only in
/// memory, so it is there after the app restarts, and the store feeds rule lists and the daily Maps auto-add.
///   * On start the list is filled from the store (rows with in_list = 1, in order, with their extra columns). The first
///     start of 1.0.26 also copies the members of saved lists into the store (in_list = 0: available to rule lists, not
///     added to the Contacts list, so a "send to all contacts" campaign goes to the same people as before).
///   * Every change of the list (add, edit, delete, clear, import) is written back a moment later in one transaction.
///     A removed contact keeps its row (in_list = 0): nothing is lost, and Contacts > Restore removed brings it back.
///   * Every 30 s the app checks whether another writer added people (the daily Maps refresh runs as its own process):
///     they are added to the list, queued Audience list additions are applied, and rule lists are worked out again.
/// Commands: contacts-store.state, contacts-store.restore; audience.rule-facets, audience.rule-preview, audience.rule-save.
/// </summary>
public partial class YajesForm
{
	private static readonly bool contactsStoreCommandsRegistered = RegisterToolCommands("contacts-store.", (form, type, payload) => form.ExecuteContactsStoreCommand(type, payload));

	private const string ContactsMigratedKey = "migrated-1.0.26";

	private bool contactsPersistReady;

	private bool contactsSyncRunning;

	private bool contactsSyncDirty;

	private HashSet<string> contactsSyncedKeys = new HashSet<string>(StringComparer.Ordinal);

	private string contactsSyncSignature = "";

	private string contactsSyncError = "";

	private DateTime contactsSavedAt = DateTime.MinValue;

	private long contactsListRevision = -1;

	private Timer contactsSyncTimer;

	private Timer contactsPollTimer;

	private bool contactsPollRunning;

	private DateTime ruleListsRefreshedAt = DateTime.MinValue;

	private DateTime mapsCatchUpCheckedAt = DateTime.MinValue;

	private static string ContactsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	/// <summary>Called at the end of Form1_Load: fills the list from the store and starts keeping it there.</summary>
	private void InitContactsPersistence()
	{
		using UiWatchdog.Scope watch = UiWatchdog.Track("contacts-store:load");
		StartupTrace.Mark("Contacts store load start");
		ContactStore store;
		try
		{
			store = ContactsDb();
			if (store.Meta(ContactsMigratedKey).Length == 0)
			{
				// First start of 1.0.26: people that are only in saved lists become known to the store (not to the list).
				string country = PhoneRules.CountryCode;
				bool autoPrefix = PhoneRules.AutoPrefix;
				List<KeyValuePair<string, string>> members = AudienceData().Lists.SelectMany(list => list.Members)
					.Select(member => new KeyValuePair<string, string>(PhoneNormalizer.Normalize(member.Phone ?? "", country, autoPrefix), member.Name ?? ""))
					.Where(item => item.Key.Length > 0).ToList();
				int seeded = store.SeedOutsideList(members, "list");
				store.SetMeta(ContactsMigratedKey, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
				Utils.LogError("ContactsStore", new InvalidOperationException("1.0.26 first start: " + seeded.ToString(CultureInfo.InvariantCulture) + " list member(s) copied into the contacts store (not into the Contacts list)."));
			}
			LoadStoreRowsIntoGrid(store, store.ListRows(), store.ListColumns());
			contactsListRevision = store.ListRevision();
		}
		catch (Exception ex)
		{
			// The list still works for this session (in memory, as before 1.0.26); the page says it isn't being saved.
			Utils.LogError("ContactsStore.Load", ex);
			contactsSyncError = ContactsText("Your contacts couldn't be loaded from the contacts file, so changes in this session are not saved. Restart Yajes Plus; if it happens again, send the log from Settings > Help.",
				"تعذر تحميل جهات الاتصال من ملف جهات الاتصال، لذلك لن تُحفظ التغييرات في هذه الجلسة. أعد تشغيل يجيس بلس، وإذا تكرر ذلك أرسل السجل من الإعدادات > المساعدة.");
			return;
		}
		gridTargets.RowsAdded += (sender, e) => ScheduleContactsSync();
		gridTargets.RowsRemoved += (sender, e) => ScheduleContactsSync();
		gridTargets.CellValueChanged += (sender, e) => ScheduleContactsSync();
		gridTargets.ColumnAdded += (sender, e) => ScheduleContactsSync();
		gridTargets.ColumnRemoved += (sender, e) => ScheduleContactsSync();
		base.FormClosing += (sender, e) =>
		{
			if (!e.Cancel)
			{
				SyncContactsBlocking();
			}
		};
		contactsSyncTimer = new Timer { Interval = 2000 };
		contactsSyncTimer.Tick += (sender, e) =>
		{
			contactsSyncTimer.Stop();
			using (UiWatchdog.Track("contacts-store:save"))
			{
				SyncContactsNow();
			}
		};
		contactsPollTimer = new Timer { Interval = 30000 };
		contactsPollTimer.Tick += (sender, e) => PollContactsStore();
		contactsPollTimer.Start();
		contactsPersistReady = true;
		// Rows that were already in the list (added before the load) are written now.
		SyncContactsNow();
		ApplyListQueue(store);
		StartupTrace.Mark("Contacts store load end");
	}

	private void ScheduleContactsSync()
	{
		if (!contactsPersistReady || contactsSyncTimer == null)
		{
			return;
		}
		contactsSyncTimer.Stop();
		contactsSyncTimer.Start();
	}

	/// <summary>1.0.27: the cell values of the list, read on the window thread (cheap: text only).</summary>
	private sealed class RawContactCells
	{
		public List<string[]> Rows = new List<string[]>();

		public List<string> Headers = new List<string>();

		public int CityColumn = -1;

		public int TagsColumn = -1;

		public int ColumnCount;
	}

	private RawContactCells SnapshotRawContactCells()
	{
		RawContactCells raw = new RawContactCells { ColumnCount = gridTargets.Columns.Count };
		for (int column = 2; column < gridTargets.Columns.Count; column++)
		{
			string header = gridTargets.Columns[column].HeaderText ?? "";
			raw.Headers.Add(header);
			if (raw.CityColumn < 0 && ContactFileImporter.IsCityHeader(header))
			{
				raw.CityColumn = column;
			}
			else if (raw.TagsColumn < 0 && ContactFileImporter.IsTagsHeader(header))
			{
				raw.TagsColumn = column;
			}
		}
		int count = gridTargets.Rows.Count;
		for (int index = 0; index < count; index++)
		{
			DataGridViewRow row = gridTargets.Rows[index];
			if (row.IsNewRow)
			{
				continue;
			}
			string[] values = new string[raw.ColumnCount];
			for (int column = 0; column < raw.ColumnCount; column++)
			{
				values[column] = Convert.ToString(row.Cells[column].Value) ?? "";
			}
			raw.Rows.Add(values);
		}
		return raw;
	}

	/// <summary>1.0.27: the list rows with their store keys, from the cell values; runs on any thread (number
	/// normalisation of every row used to run on the window thread two seconds after every change).</summary>
	private static List<ContactListRow> BuildContactRows(RawContactCells raw, string country, bool autoPrefix)
	{
		List<ContactListRow> rows = new List<ContactListRow>(raw.Rows.Count);
		foreach (string[] values in raw.Rows)
		{
			string phone = (values.Length > 0 ? values[0] : "").Trim();
			string key = ContactStore.ListKey(phone, country, autoPrefix);
			if (key.Length == 0)
			{
				continue;
			}
			ContactListRow item = new ContactListRow
			{
				Key = key,
				Phone = phone,
				Name = raw.ColumnCount > 1 ? values[1].Trim() : "",
				City = raw.CityColumn >= 0 ? values[raw.CityColumn].Trim() : "",
				Tags = raw.TagsColumn >= 0 ? values[raw.TagsColumn].Trim() : ""
			};
			for (int column = 2; column < raw.ColumnCount; column++)
			{
				string value = values[column];
				if (value.Length > 0)
				{
					item.Extra.Add(new KeyValuePair<string, string>(raw.Headers[column - 2], value));
				}
			}
			rows.Add(item);
		}
		return rows;
	}

	/// <summary>Reads the list on the UI thread: every row with its key, name, City / Tags and the other columns.</summary>
	private List<ContactListRow> SnapshotContactRows(out List<string> extraHeaders)
	{
		RawContactCells raw = SnapshotRawContactCells();
		extraHeaders = raw.Headers;
		return BuildContactRows(raw, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
	}

	private static string ContactRowsSignature(List<ContactListRow> rows, List<string> headers)
	{
		unchecked
		{
			long hash = 17;
			foreach (string header in headers)
			{
				hash = hash * 31 + StringComparer.Ordinal.GetHashCode(header ?? "");
			}
			foreach (ContactListRow row in rows)
			{
				hash = hash * 31 + StringComparer.Ordinal.GetHashCode(row.Key);
				hash = hash * 31 + StringComparer.Ordinal.GetHashCode(row.Phone ?? "");
				hash = hash * 31 + StringComparer.Ordinal.GetHashCode(row.Name ?? "");
				foreach (KeyValuePair<string, string> extra in row.Extra)
				{
					hash = hash * 31 + StringComparer.Ordinal.GetHashCode(extra.Value ?? "");
				}
			}
			return rows.Count.ToString(CultureInfo.InvariantCulture) + ":" + hash.ToString(CultureInfo.InvariantCulture);
		}
	}

	/// <summary>Writes the list to the store in the background (one at a time; a change during a write runs again after it).
	/// 1.0.27: only the cell values are read on the window thread; keys, the change check and the write run on a worker.</summary>
	private void SyncContactsNow()
	{
		if (!contactsPersistReady)
		{
			return;
		}
		if (contactsSyncRunning)
		{
			contactsSyncDirty = true;
			return;
		}
		RawContactCells raw = SnapshotRawContactCells();
		string previousSignature = contactsSyncSignature;
		HashSet<string> previous = new HashSet<string>(contactsSyncedKeys, StringComparer.Ordinal);
		string country = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		contactsSyncRunning = true;
		ContactStore store = ContactsDb();
		Task.Run(() =>
		{
			List<ContactListRow> rows = BuildContactRows(raw, country, autoPrefix);
			string signature = ContactRowsSignature(rows, raw.Headers);
			if (signature == previousSignature)
			{
				return Tuple.Create((HashSet<string>)null, signature);
			}
			return Tuple.Create(store.SyncList(rows, previous, raw.Headers), signature);
		}).ContinueWith(task =>
		{
			BeginInvokeSafe(delegate
			{
				contactsSyncRunning = false;
				if (task.IsFaulted)
				{
					Utils.LogError("ContactsStore.Save", task.Exception?.GetBaseException());
					contactsSyncError = ContactsText("The last change to your contacts couldn't be saved (the contacts file is busy or can't be written). It will be tried again with your next change; keep Yajes Plus open until then.",
						"تعذر حفظ آخر تغيير على جهات الاتصال (ملف جهات الاتصال مشغول أو لا يمكن الكتابة فيه). ستُعاد المحاولة مع التغيير التالي؛ أبقِ يجيس بلس مفتوحًا حتى ذلك الحين.");
				}
				else if (task.Result.Item1 != null)
				{
					contactsSyncedKeys = task.Result.Item1;
					contactsSyncSignature = task.Result.Item2;
					contactsSyncError = "";
					contactsSavedAt = DateTime.Now;
				}
				if (contactsSyncDirty)
				{
					contactsSyncDirty = false;
					SyncContactsNow();
				}
			});
		});
	}

	/// <summary>On close: the last change is written before the app exits.</summary>
	private void SyncContactsBlocking()
	{
		if (!contactsPersistReady)
		{
			return;
		}
		try
		{
			contactsSyncTimer?.Stop();
			List<ContactListRow> rows = SnapshotContactRows(out List<string> headers);
			string signature = ContactRowsSignature(rows, headers);
			if (signature != contactsSyncSignature && !contactsSyncRunning)
			{
				contactsSyncedKeys = ContactsDb().SyncList(rows, contactsSyncedKeys, headers);
				contactsSyncSignature = signature;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("ContactsStore.SaveOnClose", ex);
		}
	}

	private void BeginInvokeSafe(Action action)
	{
		try
		{
			if (IsDisposed || !IsHandleCreated)
			{
				return;
			}
			BeginInvoke(action);
		}
		catch (Exception)
		{
			// The window is closing.
		}
	}

	/// <summary>Adds store rows that are not in the list yet (start, restore, rows another process added).</summary>
	private int LoadStoreRowsIntoGrid(ContactStore store, List<ContactListRow> rows, List<string> headers)
	{
		string country = PhoneRules.CountryCode;
		bool autoPrefix = PhoneRules.AutoPrefix;
		HashSet<string> inGrid = new HashSet<string>(StringComparer.Ordinal);
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (!row.IsNewRow)
			{
				string key = ContactStore.ListKey(Convert.ToString(row.Cells[0].Value) ?? "", country, autoPrefix);
				if (key.Length > 0)
				{
					inGrid.Add(key);
				}
			}
		}
		// A row the user removed a moment ago (not written yet) is not put back.
		List<ContactListRow> missing = rows.Where(row => !inGrid.Contains(row.Key) && !(contactsPersistReady && contactsSyncedKeys.Contains(row.Key))).ToList();
		if (missing.Count == 0)
		{
			foreach (string key in inGrid)
			{
				contactsSyncedKeys.Add(key);
			}
			return 0;
		}
		Dictionary<string, int> columnOf = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int column = 2; column < gridTargets.Columns.Count; column++)
		{
			string header = gridTargets.Columns[column].HeaderText ?? "";
			if (!columnOf.ContainsKey(header))
			{
				columnOf[header] = column;
			}
		}
		IEnumerable<string> wanted = (headers ?? new List<string>()).Concat(missing.SelectMany(row => row.Extra.Select(extra => extra.Key)));
		foreach (string header in wanted)
		{
			if (header.Length > 0 && !columnOf.ContainsKey(header) && gridTargets.Columns.Count < 60)
			{
				int index = gridTargets.Columns.Add("NewColumn" + gridTargets.Columns.Count.ToString(CultureInfo.InvariantCulture), header);
				columnOf[header] = index;
			}
		}
		SuspendMainRefresh();
		try
		{
			List<DataGridViewRow> created = new List<DataGridViewRow>(missing.Count);
			foreach (ContactListRow item in missing)
			{
				object[] values = new object[gridTargets.Columns.Count];
				values[0] = item.Phone;
				if (values.Length > 1)
				{
					values[1] = item.Name;
				}
				foreach (KeyValuePair<string, string> extra in item.Extra)
				{
					if (columnOf.TryGetValue(extra.Key, out int column) && column < values.Length)
					{
						values[column] = extra.Value;
					}
				}
				DataGridViewRow row = new DataGridViewRow();
				row.CreateCells(gridTargets, values);
				created.Add(row);
				contactsSyncedKeys.Add(item.Key);
			}
			gridTargets.Rows.AddRange(created.ToArray());
		}
		finally
		{
			ResumeMainRefresh();
		}
		foreach (string key in inGrid)
		{
			contactsSyncedKeys.Add(key);
		}
		return missing.Count;
	}

	/// <summary>Every 30 s: people another writer added, queued list additions, rule lists, the in-app daily Maps catch-up.</summary>
	private void PollContactsStore()
	{
		if (contactsPollRunning || !contactsPersistReady)
		{
			return;
		}
		contactsPollRunning = true;
		ContactStore store = ContactsDb();
		long seen = contactsListRevision;
		// 1.0.27: everything that reads the store runs here, on a worker thread (queued list additions and the people
		// rule lists are worked out from were read on the window thread before).
		bool ruleListsDue = DateTime.Now - ruleListsRefreshedAt > TimeSpan.FromMinutes(5) && HasRuleLists();
		Task.Run(() =>
		{
			long revision = store.ListRevision();
			List<Tuple<long, string, string, string>> pending = store.PendingListAdds();
			List<ContactListRow> rows = revision != seen ? store.ListRows() : null;
			List<string> headers = rows != null ? store.ListColumns() : null;
			List<ContactRecord> records = ruleListsDue || rows != null || pending.Count > 0 ? store.Records() : null;
			return Tuple.Create(revision, pending, rows, headers, records);
		}).ContinueWith(task =>
		{
			BeginInvokeSafe(delegate
			{
				using UiWatchdog.Scope watch = UiWatchdog.Track("contacts-store:poll");
				contactsPollRunning = false;
				if (task.IsFaulted)
				{
					Utils.LogError("ContactsStore.Poll", task.Exception?.GetBaseException());
					return;
				}
				bool changed = false;
				try
				{
					if (task.Result.Item3 != null)
					{
						changed |= LoadStoreRowsIntoGrid(store, task.Result.Item3, task.Result.Item4) > 0;
						contactsListRevision = task.Result.Item1;
					}
					if (task.Result.Item2.Count > 0)
					{
						changed |= ApplyListQueue(store, task.Result.Item2);
					}
					if (changed || DateTime.Now - ruleListsRefreshedAt > TimeSpan.FromMinutes(5))
					{
						changed |= RefreshRuleLists(force: true, task.Result.Item5);
					}
				}
				catch (Exception ex)
				{
					Utils.LogError("ContactsStore.Poll", ex);
				}
				if (changed)
				{
					RefreshMainScreens();
					PushWebState();
				}
				MapsDailyCatchUp();
			});
		});
	}

	/// <summary>Called after an import or a Maps run in this app: pull in what the store has now, right away.</summary>
	private void ContactsStoreChanged()
	{
		if (!contactsPersistReady)
		{
			return;
		}
		contactsListRevision = -1;
		PollContactsStore();
	}

	/// <summary>Applies Audience list additions queued by the daily Maps refresh. Returns true when a list changed.</summary>
	private bool ApplyListQueue(ContactStore store, List<Tuple<long, string, string, string>> pending = null)
	{
		pending = pending ?? store.PendingListAdds();
		if (pending.Count == 0)
		{
			return false;
		}
		ContactListData data = AudienceData();
		DateTime now = DateTime.Now;
		bool changed = false;
		foreach (IGrouping<string, Tuple<long, string, string, string>> group in pending.GroupBy(item => ContactLists.CleanName(item.Item2), StringComparer.OrdinalIgnoreCase))
		{
			if (group.Key.Length == 0)
			{
				continue;
			}
			List<ContactListMember> members = group.Select(item => new ContactListMember { Phone = item.Item3, Name = item.Item4 }).ToList();
			ContactList list = data.Lists.FirstOrDefault(item => string.Equals(ContactLists.CleanName(item.Name), group.Key, StringComparison.OrdinalIgnoreCase));
			if (list == null)
			{
				if (data.Lists.Count >= ContactLists.MaxLists)
				{
					MapsAutoSync.NoteListProblem(group.Key, "The list could not be created: you have the most lists allowed. Delete one, then run the search again.", "تعذر إنشاء القائمة: وصلت إلى الحد الأقصى للقوائم. احذف قائمة ثم شغّل البحث مرة أخرى.");
					continue;
				}
				ContactLists.Create(data, group.Key, members, now);
				changed = true;
			}
			else if (list.Rule == null)
			{
				changed |= ContactLists.AddMembers(list, members, now) > 0;
			}
		}
		if (changed)
		{
			SaveAudienceData();
		}
		store.MarkListAddsApplied(pending.Max(item => item.Item1));
		return changed;
	}

	/// <summary>Works rule lists out again from the store. Cheap to call: unless forced it runs at most every 20 s.</summary>
	private bool HasRuleLists()
	{
		return AudienceData().Lists.Any(list => list.Rule != null && !list.Rule.IsEmpty);
	}

	private bool RefreshRuleLists(bool force, List<ContactRecord> preloaded = null)
	{
		ContactListData data = AudienceData();
		List<ContactList> rules = data.Lists.Where(list => list.Rule != null && !list.Rule.IsEmpty).ToList();
		if (rules.Count == 0 || (!force && DateTime.Now - ruleListsRefreshedAt < TimeSpan.FromSeconds(20)))
		{
			return false;
		}
		ruleListsRefreshedAt = DateTime.Now;
		List<ContactRecord> records;
		try
		{
			records = preloaded ?? ContactsDb().Records();
		}
		catch (Exception ex)
		{
			Utils.LogError("RuleLists", ex);
			return false;
		}
		DateTime utcNow = DateTime.UtcNow;
		bool changed = false;
		foreach (ContactList list in rules)
		{
			List<ContactListMember> members = ContactRules.Members(records, list.Rule, utcNow);
			if (members.Count != list.Members.Count || !members.Select(member => member.Phone).SequenceEqual(list.Members.Select(member => member.Phone), StringComparer.Ordinal))
			{
				list.Members = members;
				list.Updated = DateTime.Now;
				changed = true;
			}
		}
		if (changed)
		{
			SaveAudienceData();
		}
		return changed;
	}

	private WebCommandResult ExecuteContactsStoreCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "contacts-store.state":
			return ContactsStoreState();
		case "contacts-store.restore":
			return ContactsStoreRestore();
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	/// <summary>1.0.27: the two store counts are read on a worker thread (they waited on the window thread before, up
	/// to the 5 s busy timeout while the list was being written).</summary>
	private WebCommandResult ContactsStoreState()
	{
		bool saving = contactsPersistReady;
		int inList = ContactRowCount();
		string savedAt = contactsSavedAt == DateTime.MinValue ? "" : contactsSavedAt.ToString("o", CultureInfo.InvariantCulture);
		string error = contactsSyncError;
		return new WebCommandResult
		{
			Async = async delegate
			{
				ContactStore store = ContactsDb();
				Tuple<int, int> counts = await Task.Run(() => Tuple.Create(store.Count(), store.RemovedCount()));
				return (object)new { saving, contacts = counts.Item1, inList, removed = counts.Item2, savedAt, error };
			}
		};
	}

	private WebCommandResult ContactsStoreRestore()
	{
		if (!contactsPersistReady)
		{
			throw new InvalidOperationException(contactsSyncError.Length > 0 ? contactsSyncError : ContactsText("Your contacts are still loading. Try again in a moment.", "ما زالت جهات الاتصال قيد التحميل. حاول بعد لحظة."));
		}
		ContactStore store = ContactsDb();
		// Removals not written yet are written first, so they are restored too.
		SyncContactsBlocking();
		int restored = store.RestoreRemoved();
		int added = 0;
		if (restored > 0)
		{
			// Restored rows are not "removed a moment ago": forget them so the load puts them back.
			List<ContactListRow> rows = store.ListRows();
			HashSet<string> inGrid = new HashSet<string>(SnapshotContactRows(out List<string> _).Select(row => row.Key), StringComparer.Ordinal);
			contactsSyncedKeys.RemoveWhere(key => !inGrid.Contains(key));
			added = LoadStoreRowsIntoGrid(store, rows, store.ListColumns());
			contactsListRevision = store.ListRevision();
			RefreshMainScreens();
		}
		return new WebCommandResult { Data = new { restored, added, count = ContactRowCount() }, After = PushWebState };
	}

	// ---- Rule lists (audience.rule-*) ----------------------------------------------------------------------------------

	private static ContactListRule ParseRule(JObject value)
	{
		value = value ?? new JObject();
		return new ContactListRule
		{
			City = value.Value<string>("city") ?? "",
			Category = value.Value<string>("category") ?? "",
			Source = value.Value<string>("source") ?? "",
			Tag = value.Value<string>("tag") ?? "",
			AddedDays = value.Value<int?>("addedDays") ?? 0,
			Text = value.Value<string>("text") ?? ""
		};
	}

	private static object RuleToWeb(ContactListRule rule)
	{
		return rule == null ? null : new { city = rule.City, category = rule.Category, source = rule.Source, tag = rule.Tag, addedDays = rule.AddedDays, text = rule.Text };
	}

	private object RuleFacets()
	{
		List<ContactRecord> records = ContactsDb().Records();
		Func<List<ContactFacet>, object> web = list => list.Select(item => new { value = item.Value, count = item.Count }).ToList();
		return new
		{
			total = records.Count(record => !record.OptOut),
			cities = web(ContactRules.Facet(records, record => new[] { record.City })),
			categories = web(ContactRules.Facet(records, record => new[] { record.Category })),
			sources = web(ContactRules.Facet(records, record => new[] { record.Source })),
			tags = web(ContactRules.Facet(records, record => ContactRules.SplitTags(record.Tags)))
		};
	}

	private object RulePreview(JObject payload)
	{
		ContactListRule rule = ContactRules.Clean(ParseRule(payload["rule"] as JObject), ContactsText);
		List<ContactListMember> members = ContactRules.Members(ContactsDb().Records(), rule, DateTime.UtcNow);
		return new { count = members.Count, sample = members.Take(6).Select(member => new { phone = member.Phone, name = member.Name }).ToList() };
	}

	private WebCommandResult RuleSave(ContactListData data, JObject payload, DateTime now)
	{
		ContactListRule rule = ContactRules.Clean(ParseRule(payload["rule"] as JObject), ContactsText);
		string id = payload.Value<string>("id") ?? "";
		ContactList list = id.Length > 0 ? RequireList(data, id) : null;
		string name = RequireListName(data, payload.Value<string>("name"), list?.Id);
		List<ContactListMember> members = ContactRules.Members(ContactsDb().Records(), rule, DateTime.UtcNow);
		if (list == null)
		{
			if (data.Lists.Count >= ContactLists.MaxLists)
			{
				throw new InvalidOperationException(AudienceText("You have the most lists allowed. Delete one first.", "وصلت إلى الحد الأقصى للقوائم. احذف قائمة أولًا."));
			}
			list = ContactLists.Create(data, name, new List<ContactListMember>(), now);
		}
		list.Name = name;
		list.Rule = rule;
		list.Members = members;
		list.Updated = now;
		SaveAudienceData();
		return new WebCommandResult { Data = new { id = list.Id, count = members.Count, state = AudienceState() }, After = PushWebState };
	}

	/// <summary>Store fields by E.164 for the Contacts views (city, tags, category, source of contacts the list doesn't show).</summary>
	private Dictionary<string, ContactRecord> StoreRecordsByKey()
	{
		Dictionary<string, ContactRecord> map = new Dictionary<string, ContactRecord>(StringComparer.Ordinal);
		try
		{
			foreach (ContactRecord record in ContactsDb().Records())
			{
				map[record.E164] = record;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("ContactsStore.Records", ex);
		}
		return map;
	}

	// ---- Maps: saved searches that add new leads automatically --------------------------------------------------------

	/// <summary>Runs the auto-add of a saved search after a run in this app finished, then pulls the result into the list.</summary>
	private int MapsAfterRunInApp(MapsJob job, MapsRunOutcome outcome)
	{
		if (outcome == null || outcome.Status != "done")
		{
			return -1;
		}
		try
		{
			MapsAutoSyncResult result = MapsAutoSync.AfterRun(job);
			if (result != null)
			{
				BeginInvokeSafe(ContactsStoreChanged);
				return result.Added;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("MapsAutoSync", ex);
		}
		return -1;
	}

	/// <summary>While the app is open: a saved search marked for the daily refresh that hasn't run for 26 hours (the
	/// Windows task is off, failed, or the PC was off) runs now, one at a time, never next to another Maps run.</summary>
	private void MapsDailyCatchUp()
	{
		if (DateTime.Now - mapsCatchUpCheckedAt < TimeSpan.FromMinutes(10))
		{
			return;
		}
		mapsCatchUpCheckedAt = DateTime.Now;
		try
		{
			if (!MapsEngineSetup.IsReady || MapsDailyRunner.IsRunning())
			{
				return;
			}
			lock (mapsRuns)
			{
				if (mapsRuns.Count > 0)
				{
					return;
				}
			}
			DateTime cutoff = DateTime.UtcNow.AddHours(-26);
			MapsJob due = MapsDb.ListJobs().FirstOrDefault(job => job.Daily && job.Status != "running" && !(DateTime.TryParse(job.LastRunAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime last) && last > cutoff));
			if (due == null)
			{
				return;
			}
			MapsLog.Write("daily", "In-app daily refresh: " + due.Name + " (last run " + (due.LastRunAt.Length > 0 ? due.LastRunAt : "never") + ").");
			StartMapsJob(new JObject { ["id"] = due.Id });
		}
		catch (Exception ex)
		{
			Utils.LogError("MapsDailyCatchUp", ex);
		}
	}

	/// <summary>Reads "add new leads automatically" from a saved-search form and keeps the daily refresh on for it.
	/// Returns a plain note for the page when the Windows schedule could not be turned on (the app then refreshes
	/// while it is open).</summary>
	private string ApplyMapsAutoSync(MapsJob job, JObject payload)
	{
		if (payload["autoAdd"] == null)
		{
			return "";
		}
		bool on = payload.Value<bool?>("autoAdd") ?? false;
		string list = ContactLists.CleanName(payload.Value<string>("autoList") ?? "");
		MapsAutoSync.Set(job.Id, on, list);
		if (!on)
		{
			return "";
		}
		try
		{
			MapsScheduleState schedule = MapsSchedule.Read(MapsDb);
			if (!schedule.Enabled)
			{
				MapsSchedule.Apply(MapsDb, true, TimeSpan.ParseExact(string.IsNullOrEmpty(schedule.Time) ? "09:00" : schedule.Time, @"hh\:mm", CultureInfo.InvariantCulture));
			}
			return "";
		}
		catch (Exception ex)
		{
			Utils.LogError("MapsAutoSync.Schedule", ex);
			return ContactsText("Windows didn't allow the daily schedule, so this search refreshes once a day while Yajes Plus is open.",
				"لم يسمح Windows بالجدولة اليومية، لذلك يتحدث هذا البحث مرة يوميًا ما دام يجيس بلس مفتوحًا.");
		}
	}
}
