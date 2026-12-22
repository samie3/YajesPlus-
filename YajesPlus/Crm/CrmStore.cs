using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace YajesPlus.Crm;

/// <summary>
/// CRM data (pipeline stage, tags, segments, follow-up reminders, score weights) in its own database, crm.db, next to maps.db.
/// Every table is prefixed crm_. Leads stay in maps.db and contacts in the contact list; they are only read here.
/// </summary>
internal sealed class CrmStore
{
	/// <summary>Schema migrations, applied in order; crm_schema remembers the last one applied. Append only.</summary>
	private static readonly string[][] Migrations =
	{
		new[]
		{
			@"CREATE TABLE IF NOT EXISTS crm_records (
				entity_key TEXT PRIMARY KEY,
				kind TEXT NOT NULL,
				name TEXT NOT NULL,
				phone TEXT NOT NULL,
				stage TEXT NOT NULL,
				lost_reason TEXT NOT NULL,
				source TEXT NOT NULL,
				last_contacted TEXT NOT NULL,
				stage_changed_at TEXT NOT NULL,
				created_at TEXT NOT NULL,
				updated_at TEXT NOT NULL
			)",
			@"CREATE TABLE IF NOT EXISTS crm_tags (
				entity_key TEXT NOT NULL,
				tag TEXT NOT NULL COLLATE NOCASE,
				PRIMARY KEY (entity_key, tag)
			)",
			"CREATE INDEX IF NOT EXISTS ix_crm_tags_tag ON crm_tags (tag)",
			@"CREATE TABLE IF NOT EXISTS crm_segments (
				id TEXT PRIMARY KEY,
				name TEXT NOT NULL,
				filter_json TEXT NOT NULL,
				created_at TEXT NOT NULL,
				modified_at TEXT NOT NULL
			)",
			@"CREATE TABLE IF NOT EXISTS crm_reminders (
				id INTEGER PRIMARY KEY AUTOINCREMENT,
				entity_key TEXT NOT NULL,
				name TEXT NOT NULL,
				phone TEXT NOT NULL,
				due_at TEXT NOT NULL,
				note TEXT NOT NULL,
				done INTEGER NOT NULL DEFAULT 0,
				created_at TEXT NOT NULL,
				done_at TEXT NOT NULL DEFAULT '',
				google_event_id TEXT NOT NULL DEFAULT '',
				google_link TEXT NOT NULL DEFAULT ''
			)",
			"CREATE INDEX IF NOT EXISTS ix_crm_reminders_due ON crm_reminders (done, due_at)",
			@"CREATE TABLE IF NOT EXISTS crm_settings (
				setting_key TEXT PRIMARY KEY,
				setting_value TEXT NOT NULL
			)"
		}
	};

	private readonly string connectionString;

	public CrmStore(string databasePath)
	{
		string folder = Path.GetDirectoryName(databasePath);
		if (!string.IsNullOrEmpty(folder))
		{
			Directory.CreateDirectory(folder);
		}
		connectionString = "Data Source=" + databasePath + ";Version=3;";
		using SQLiteConnection connection = Open();
		Execute(connection, null, "PRAGMA journal_mode=WAL;");
		Execute(connection, null, "CREATE TABLE IF NOT EXISTS crm_schema (version INTEGER NOT NULL)");
		object current = Scalar(connection, null, "SELECT MAX(version) FROM crm_schema");
		int version = current == null || current is DBNull ? 0 : Convert.ToInt32(current, CultureInfo.InvariantCulture);
		for (int i = version; i < Migrations.Length; i++)
		{
			using SQLiteTransaction transaction = connection.BeginTransaction();
			foreach (string sql in Migrations[i])
			{
				Execute(connection, transaction, sql);
			}
			Execute(connection, transaction, "INSERT INTO crm_schema (version) VALUES (@v)", ("@v", i + 1));
			transaction.Commit();
		}
	}

	public static string Now()
	{
		return CrmLogic.FormatLocal(DateTime.Now);
	}

	// ----- Records -----------------------------------------------------------------------------

	public Dictionary<string, CrmRecordState> ReadStates()
	{
		Dictionary<string, CrmRecordState> states = new Dictionary<string, CrmRecordState>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT * FROM crm_records", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			CrmRecordState state = ReadState(reader);
			states[state.Key] = state;
		}
		return states;
	}

	public CrmRecordState GetState(string key)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT * FROM crm_records WHERE entity_key = @k", connection);
		command.Parameters.AddWithValue("@k", key ?? "");
		using SQLiteDataReader reader = command.ExecuteReader();
		return reader.Read() ? ReadState(reader) : null;
	}

	public void SaveState(CrmRecordState state)
	{
		string now = Now();
		using SQLiteConnection connection = Open();
		Execute(connection, null, @"INSERT INTO crm_records (entity_key, kind, name, phone, stage, lost_reason, source, last_contacted, stage_changed_at, created_at, updated_at)
			VALUES (@k, @kind, @name, @phone, @stage, @lost, @source, @last, @changed, @now, @now)
			ON CONFLICT(entity_key) DO UPDATE SET kind = @kind, name = @name, phone = @phone, stage = @stage, lost_reason = @lost, source = @source,
				last_contacted = @last, stage_changed_at = @changed, updated_at = @now",
			("@k", state.Key ?? ""), ("@kind", state.Kind ?? ""), ("@name", state.Name ?? ""), ("@phone", state.Phone ?? ""), ("@stage", state.Stage ?? ""),
			("@lost", state.LostReason ?? ""), ("@source", state.Source ?? ""), ("@last", state.LastContacted ?? ""), ("@changed", state.StageChangedAt ?? ""), ("@now", now));
	}

	/// <summary>Moves every record in a removed stage to <paramref name="toStage"/>.</summary>
	public int MoveStage(IEnumerable<string> fromStages, string toStage)
	{
		int moved = 0;
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		foreach (string stage in fromStages ?? Enumerable.Empty<string>())
		{
			moved += Execute(connection, transaction, "UPDATE crm_records SET stage = @to, lost_reason = '', stage_changed_at = @now, updated_at = @now WHERE stage = @from",
				("@to", toStage ?? ""), ("@from", stage ?? ""), ("@now", Now()));
		}
		transaction.Commit();
		return moved;
	}

	// ----- Tags --------------------------------------------------------------------------------

	public Dictionary<string, List<string>> ReadTags()
	{
		Dictionary<string, List<string>> tags = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT entity_key, tag FROM crm_tags ORDER BY tag COLLATE NOCASE", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			string key = reader.GetString(0);
			if (!tags.TryGetValue(key, out List<string> list))
			{
				list = new List<string>();
				tags[key] = list;
			}
			list.Add(reader.GetString(1));
		}
		return tags;
	}

	public void SetTags(string key, IEnumerable<string> tags)
	{
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		Execute(connection, transaction, "DELETE FROM crm_tags WHERE entity_key = @k", ("@k", key ?? ""));
		foreach (string tag in CrmLogic.NormalizeTags(tags))
		{
			Execute(connection, transaction, "INSERT OR IGNORE INTO crm_tags (entity_key, tag) VALUES (@k, @t)", ("@k", key ?? ""), ("@t", tag));
		}
		transaction.Commit();
	}

	/// <summary>Adds (or removes) one tag on many records; returns how many changed.</summary>
	public int BulkTag(IEnumerable<string> keys, string tag, bool remove)
	{
		string clean = CrmLogic.NormalizeTag(tag);
		if (clean.Length == 0)
		{
			return 0;
		}
		int changed = 0;
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		foreach (string key in keys ?? Enumerable.Empty<string>())
		{
			changed += remove
				? Execute(connection, transaction, "DELETE FROM crm_tags WHERE entity_key = @k AND tag = @t", ("@k", key), ("@t", clean))
				: Execute(connection, transaction, "INSERT OR IGNORE INTO crm_tags (entity_key, tag) VALUES (@k, @t)", ("@k", key), ("@t", clean));
		}
		transaction.Commit();
		return changed;
	}

	// ----- Segments ----------------------------------------------------------------------------

	public List<CrmSegment> ListSegments()
	{
		List<CrmSegment> segments = new List<CrmSegment>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT * FROM crm_segments ORDER BY name COLLATE NOCASE", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			segments.Add(ReadSegment(reader));
		}
		return segments;
	}

	public CrmSegment GetSegment(string id)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT * FROM crm_segments WHERE id = @id", connection);
		command.Parameters.AddWithValue("@id", id ?? "");
		using SQLiteDataReader reader = command.ExecuteReader();
		return reader.Read() ? ReadSegment(reader) : null;
	}

	public CrmSegment SaveSegment(string id, string name, CrmFilter filter)
	{
		string now = Now();
		string segmentId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N").Substring(0, 12) : id.Trim();
		using SQLiteConnection connection = Open();
		Execute(connection, null, @"INSERT INTO crm_segments (id, name, filter_json, created_at, modified_at) VALUES (@id, @name, @filter, @now, @now)
			ON CONFLICT(id) DO UPDATE SET name = @name, filter_json = @filter, modified_at = @now",
			("@id", segmentId), ("@name", name ?? ""), ("@filter", JsonConvert.SerializeObject(filter ?? new CrmFilter())), ("@now", now));
		return GetSegment(segmentId);
	}

	public bool DeleteSegment(string id)
	{
		using SQLiteConnection connection = Open();
		return Execute(connection, null, "DELETE FROM crm_segments WHERE id = @id", ("@id", id ?? "")) > 0;
	}

	// ----- Reminders ---------------------------------------------------------------------------

	public CrmReminder AddReminder(CrmReminder reminder)
	{
		using SQLiteConnection connection = Open();
		Execute(connection, null, @"INSERT INTO crm_reminders (entity_key, name, phone, due_at, note, done, created_at) VALUES (@k, @name, @phone, @due, @note, 0, @now)",
			("@k", reminder.Key ?? ""), ("@name", reminder.Name ?? ""), ("@phone", reminder.Phone ?? ""), ("@due", reminder.DueAt ?? ""), ("@note", reminder.Note ?? ""), ("@now", Now()));
		long id = Convert.ToInt64(Scalar(connection, null, "SELECT last_insert_rowid()"), CultureInfo.InvariantCulture);
		return GetReminder(id);
	}

	public CrmReminder GetReminder(long id)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT * FROM crm_reminders WHERE id = @id", connection);
		command.Parameters.AddWithValue("@id", id);
		using SQLiteDataReader reader = command.ExecuteReader();
		return reader.Read() ? ReadReminder(reader) : null;
	}

	/// <summary>Open reminders first (earliest due first), then done ones (latest first).</summary>
	public List<CrmReminder> ListReminders(bool includeDone, int limit)
	{
		List<CrmReminder> list = new List<CrmReminder>();
		using SQLiteConnection connection = Open();
		string sql = includeDone
			? "SELECT * FROM crm_reminders ORDER BY done ASC, CASE WHEN done = 0 THEN due_at END ASC, due_at DESC LIMIT @limit"
			: "SELECT * FROM crm_reminders WHERE done = 0 ORDER BY due_at ASC LIMIT @limit";
		using SQLiteCommand command = new SQLiteCommand(sql, connection);
		command.Parameters.AddWithValue("@limit", Math.Max(1, limit));
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(ReadReminder(reader));
		}
		return list;
	}

	/// <summary>Earliest open reminder per record.</summary>
	public Dictionary<string, string> NextReminders()
	{
		Dictionary<string, string> next = new Dictionary<string, string>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT entity_key, MIN(due_at) FROM crm_reminders WHERE done = 0 GROUP BY entity_key", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			next[reader.GetString(0)] = reader.IsDBNull(1) ? "" : reader.GetString(1);
		}
		return next;
	}

	/// <summary>Open reminders due at or before <paramref name="now"/> (local time strings sort in time order).</summary>
	public int DueCount(DateTime now)
	{
		using SQLiteConnection connection = Open();
		object value = Scalar(connection, null, "SELECT COUNT(*) FROM crm_reminders WHERE done = 0 AND due_at <> '' AND due_at <= @now", ("@now", CrmLogic.FormatLocal(now)));
		return Convert.ToInt32(value, CultureInfo.InvariantCulture);
	}

	public bool SetReminderDone(long id, bool done)
	{
		using SQLiteConnection connection = Open();
		return Execute(connection, null, "UPDATE crm_reminders SET done = @done, done_at = @at WHERE id = @id", ("@done", done ? 1 : 0), ("@at", done ? Now() : ""), ("@id", id)) > 0;
	}

	public bool SetReminderDue(long id, string dueAt)
	{
		using SQLiteConnection connection = Open();
		return Execute(connection, null, "UPDATE crm_reminders SET due_at = @due, done = 0, done_at = '' WHERE id = @id", ("@due", dueAt ?? ""), ("@id", id)) > 0;
	}

	public void SetReminderGoogle(long id, string eventId, string link)
	{
		using SQLiteConnection connection = Open();
		Execute(connection, null, "UPDATE crm_reminders SET google_event_id = @e, google_link = @l WHERE id = @id", ("@e", eventId ?? ""), ("@l", link ?? ""), ("@id", id));
	}

	public bool DeleteReminder(long id)
	{
		using SQLiteConnection connection = Open();
		return Execute(connection, null, "DELETE FROM crm_reminders WHERE id = @id", ("@id", id)) > 0;
	}

	// ----- Settings ----------------------------------------------------------------------------

	public T GetSetting<T>(string key, T fallback) where T : class
	{
		try
		{
			using SQLiteConnection connection = Open();
			object value = Scalar(connection, null, "SELECT setting_value FROM crm_settings WHERE setting_key = @k", ("@k", key));
			if (value == null || value is DBNull)
			{
				return fallback;
			}
			return JsonConvert.DeserializeObject<T>(Convert.ToString(value, CultureInfo.InvariantCulture)) ?? fallback;
		}
		catch (JsonException)
		{
			return fallback;
		}
	}

	public void SetSetting(string key, object value)
	{
		using SQLiteConnection connection = Open();
		Execute(connection, null, "INSERT INTO crm_settings (setting_key, setting_value) VALUES (@k, @v) ON CONFLICT(setting_key) DO UPDATE SET setting_value = @v",
			("@k", key), ("@v", JsonConvert.SerializeObject(value)));
	}

	// ----- Leads (read only, from maps.db) -----------------------------------------------------

	/// <summary>Every Google Maps lead with the name of the search that found it. Never creates or changes maps.db.</summary>
	public static List<CrmRecord> ReadMapsLeads(string mapsDatabasePath)
	{
		List<CrmRecord> leads = new List<CrmRecord>();
		if (string.IsNullOrEmpty(mapsDatabasePath) || !File.Exists(mapsDatabasePath))
		{
			return leads;
		}
		using SQLiteConnection connection = new SQLiteConnection("Data Source=" + mapsDatabasePath + ";Version=3;FailIfMissing=True;");
		connection.Open();
		using SQLiteCommand command = new SQLiteCommand(@"SELECT p.place_key, p.title, p.category, p.address, p.phone, p.website, p.emails, p.rating, p.review_count, COALESCE(j.name, '') AS job_name
			FROM places p LEFT JOIN jobs j ON j.id = p.job_id", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			string address = Text(reader, "address");
			leads.Add(new CrmRecord
			{
				Key = "m:" + Text(reader, "place_key"),
				Kind = "lead",
				Origin = "maps",
				Name = Text(reader, "title"),
				Category = Text(reader, "category"),
				Address = address,
				City = CrmLogic.CityFromAddress(address),
				Phone = Text(reader, "phone"),
				Website = Text(reader, "website"),
				Email = Text(reader, "emails"),
				Rating = ParseDouble(Text(reader, "rating")),
				Reviews = ParseInt(Text(reader, "review_count")),
				Source = Text(reader, "job_name")
			});
		}
		return leads;
	}

	private static double ParseDouble(string value)
	{
		string text = (value ?? "").Trim().Replace(',', '.');
		return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && parsed > 0 ? parsed : 0;
	}

	private static int ParseInt(string value)
	{
		string digits = CrmLogic.Digits(value);
		if (digits.Length > 9)
		{
			digits = digits.Substring(0, 9);
		}
		return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
	}

	// ----- Helpers -----------------------------------------------------------------------------

	private SQLiteConnection Open()
	{
		SQLiteConnection connection = new SQLiteConnection(connectionString);
		connection.Open();
		using (SQLiteCommand timeout = new SQLiteCommand("PRAGMA busy_timeout=3000;", connection))
		{
			timeout.ExecuteNonQuery();
		}
		return connection;
	}

	private static int Execute(SQLiteConnection connection, SQLiteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
	{
		using SQLiteCommand command = new SQLiteCommand(sql, connection, transaction);
		foreach ((string name, object value) in parameters)
		{
			command.Parameters.AddWithValue(name, value ?? DBNull.Value);
		}
		return command.ExecuteNonQuery();
	}

	private static object Scalar(SQLiteConnection connection, SQLiteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
	{
		using SQLiteCommand command = new SQLiteCommand(sql, connection, transaction);
		foreach ((string name, object value) in parameters)
		{
			command.Parameters.AddWithValue(name, value ?? DBNull.Value);
		}
		return command.ExecuteScalar();
	}

	private static string Text(IDataRecord record, string column)
	{
		object value = record[column];
		return value == null || value is DBNull ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
	}

	private static CrmRecordState ReadState(IDataRecord record)
	{
		return new CrmRecordState
		{
			Key = Text(record, "entity_key"),
			Kind = Text(record, "kind"),
			Name = Text(record, "name"),
			Phone = Text(record, "phone"),
			Stage = Text(record, "stage"),
			LostReason = Text(record, "lost_reason"),
			Source = Text(record, "source"),
			LastContacted = Text(record, "last_contacted"),
			StageChangedAt = Text(record, "stage_changed_at")
		};
	}

	private static CrmSegment ReadSegment(IDataRecord record)
	{
		CrmFilter filter;
		try
		{
			filter = JsonConvert.DeserializeObject<CrmFilter>(Text(record, "filter_json")) ?? new CrmFilter();
		}
		catch (JsonException)
		{
			filter = new CrmFilter();
		}
		return new CrmSegment
		{
			Id = Text(record, "id"),
			Name = Text(record, "name"),
			Filter = filter,
			CreatedAt = Text(record, "created_at"),
			ModifiedAt = Text(record, "modified_at")
		};
	}

	private static CrmReminder ReadReminder(IDataRecord record)
	{
		return new CrmReminder
		{
			Id = Convert.ToInt64(record["id"], CultureInfo.InvariantCulture),
			Key = Text(record, "entity_key"),
			Name = Text(record, "name"),
			Phone = Text(record, "phone"),
			DueAt = Text(record, "due_at"),
			Note = Text(record, "note"),
			Done = Convert.ToInt32(record["done"], CultureInfo.InvariantCulture) != 0,
			CreatedAt = Text(record, "created_at"),
			GoogleEventId = Text(record, "google_event_id"),
			GoogleLink = Text(record, "google_link")
		};
	}
}
