using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus.GoogleMaps;

internal sealed class MapsStore
{
	private const string Schema = @"
CREATE TABLE IF NOT EXISTS jobs (
	id TEXT PRIMARY KEY,
	name TEXT NOT NULL,
	queries TEXT NOT NULL,
	depth INTEGER NOT NULL,
	lang TEXT NOT NULL,
	email INTEGER NOT NULL,
	daily INTEGER NOT NULL,
	status TEXT NOT NULL,
	created_at TEXT NOT NULL,
	modified_at TEXT NOT NULL,
	last_run_at TEXT NOT NULL,
	last_error TEXT NOT NULL,
	results_file TEXT NOT NULL,
	last_found INTEGER NOT NULL,
	last_new INTEGER NOT NULL,
	last_updated INTEGER NOT NULL,
	last_unchanged INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS places (
	place_key TEXT PRIMARY KEY,
	place_id TEXT NOT NULL,
	cid TEXT NOT NULL,
	link TEXT NOT NULL,
	title TEXT NOT NULL,
	category TEXT NOT NULL,
	address TEXT NOT NULL,
	phone TEXT NOT NULL,
	website TEXT NOT NULL,
	emails TEXT NOT NULL,
	rating TEXT NOT NULL,
	review_count TEXT NOT NULL,
	latitude TEXT NOT NULL,
	longitude TEXT NOT NULL,
	open_hours TEXT NOT NULL,
	content_hash TEXT NOT NULL,
	first_seen TEXT NOT NULL,
	last_seen TEXT NOT NULL,
	seen_runs INTEGER NOT NULL,
	last_run_id TEXT NOT NULL,
	job_id TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_places_last_seen ON places (last_seen);
CREATE TABLE IF NOT EXISTS runs (
	id INTEGER PRIMARY KEY AUTOINCREMENT,
	job_id TEXT NOT NULL,
	source TEXT NOT NULL,
	started_at TEXT NOT NULL,
	finished_at TEXT,
	status TEXT NOT NULL,
	exit_code INTEGER,
	found INTEGER NOT NULL DEFAULT 0,
	inserted INTEGER NOT NULL DEFAULT 0,
	updated INTEGER NOT NULL DEFAULT 0,
	unchanged INTEGER NOT NULL DEFAULT 0,
	error TEXT,
	results_file TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS settings (
	setting_key TEXT PRIMARY KEY,
	setting_value TEXT NOT NULL
);";

	private const string SearchClause = " WHERE (@q = '' OR title LIKE @like ESCAPE '\\' OR category LIKE @like ESCAPE '\\' OR address LIKE @like ESCAPE '\\' OR phone LIKE @like ESCAPE '\\' OR website LIKE @like ESCAPE '\\' OR emails LIKE @like ESCAPE '\\') AND (@job = '' OR job_id = @job)";

	private readonly string connectionString;

	public MapsStore()
		: this(Path.Combine(Config.GetSysFolderPath(), "maps.db"))
	{
	}

	public MapsStore(string databasePath)
	{
		string folder = Path.GetDirectoryName(databasePath);
		if (!string.IsNullOrEmpty(folder))
		{
			Directory.CreateDirectory(folder);
		}
		connectionString = "Data Source=" + databasePath + ";Version=3;";
		using (SQLiteConnection connection = OpenConnection())
		{
			using (SQLiteCommand journal = new SQLiteCommand("PRAGMA journal_mode=WAL;", connection))
			{
				journal.ExecuteScalar();
			}
			foreach (string statement in Schema.Split(';'))
			{
				string sql = statement.Trim();
				if (sql.Length == 0)
				{
					continue;
				}
				using (SQLiteCommand command = new SQLiteCommand(sql, connection))
				{
					command.ExecuteNonQuery();
				}
			}
		}
	}

	public static string Timestamp()
	{
		return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
	}

	public List<MapsJob> ListJobs()
	{
		List<MapsJob> jobs = new List<MapsJob>();
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM jobs ORDER BY created_at ASC", connection))
		using (SQLiteDataReader reader = command.ExecuteReader())
		{
			while (reader.Read())
			{
				jobs.Add(ReadJob(reader));
			}
		}
		return jobs;
	}

	public MapsJob GetJob(string id)
	{
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM jobs WHERE id = @id", connection))
		{
			command.Parameters.AddWithValue("@id", id ?? "");
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				return reader.Read() ? ReadJob(reader) : null;
			}
		}
	}

	public void SaveJob(MapsJob job)
	{
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand(
			"INSERT OR REPLACE INTO jobs (id, name, queries, depth, lang, email, daily, status, created_at, modified_at, last_run_at, last_error, results_file, last_found, last_new, last_updated, last_unchanged) " +
			"VALUES (@id, @name, @queries, @depth, @lang, @email, @daily, @status, @created, @modified, @lastRun, @lastError, @resultsFile, @found, @new, @updated, @unchanged)",
			connection))
		{
			command.Parameters.AddWithValue("@id", job.Id);
			command.Parameters.AddWithValue("@name", job.Name);
			command.Parameters.AddWithValue("@queries", JsonConvert.SerializeObject(job.Queries));
			command.Parameters.AddWithValue("@depth", job.Depth);
			command.Parameters.AddWithValue("@lang", job.Lang);
			command.Parameters.AddWithValue("@email", job.Email ? 1 : 0);
			command.Parameters.AddWithValue("@daily", job.Daily ? 1 : 0);
			command.Parameters.AddWithValue("@status", job.Status);
			command.Parameters.AddWithValue("@created", job.CreatedAt ?? "");
			command.Parameters.AddWithValue("@modified", job.ModifiedAt ?? "");
			command.Parameters.AddWithValue("@lastRun", job.LastRunAt ?? "");
			command.Parameters.AddWithValue("@lastError", job.LastError ?? "");
			command.Parameters.AddWithValue("@resultsFile", job.ResultsFile ?? "");
			command.Parameters.AddWithValue("@found", job.LastFound);
			command.Parameters.AddWithValue("@new", job.LastNew);
			command.Parameters.AddWithValue("@updated", job.LastUpdated);
			command.Parameters.AddWithValue("@unchanged", job.LastUnchanged);
			command.ExecuteNonQuery();
		}
	}

	public void DeleteJob(string id)
	{
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("DELETE FROM jobs WHERE id = @id", connection))
		{
			command.Parameters.AddWithValue("@id", id ?? "");
			command.ExecuteNonQuery();
		}
	}

	public long StartRun(string jobId, string source, string resultsFile)
	{
		using (SQLiteConnection connection = OpenConnection())
		{
			using (SQLiteCommand insert = new SQLiteCommand(
				"INSERT INTO runs (job_id, source, started_at, status, results_file) VALUES (@job, @source, @started, 'running', @file)",
				connection))
			{
				insert.Parameters.AddWithValue("@job", jobId);
				insert.Parameters.AddWithValue("@source", source);
				insert.Parameters.AddWithValue("@started", Timestamp());
				insert.Parameters.AddWithValue("@file", resultsFile ?? "");
				insert.ExecuteNonQuery();
			}
			using (SQLiteCommand last = new SQLiteCommand("SELECT last_insert_rowid()", connection))
			{
				return Convert.ToInt64(last.ExecuteScalar(), CultureInfo.InvariantCulture);
			}
		}
	}

	public void FinishRun(long runId, MapsRunOutcome outcome)
	{
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand(
			"UPDATE runs SET finished_at = @finished, status = @status, exit_code = @exit, found = @found, inserted = @inserted, updated = @updated, unchanged = @unchanged, error = @error WHERE id = @id",
			connection))
		{
			command.Parameters.AddWithValue("@finished", Timestamp());
			command.Parameters.AddWithValue("@status", outcome.Status);
			command.Parameters.AddWithValue("@exit", outcome.ExitCode);
			command.Parameters.AddWithValue("@found", outcome.Found);
			command.Parameters.AddWithValue("@inserted", outcome.Inserted);
			command.Parameters.AddWithValue("@updated", outcome.Updated);
			command.Parameters.AddWithValue("@unchanged", outcome.Unchanged);
			command.Parameters.AddWithValue("@error", outcome.Error ?? "");
			command.Parameters.AddWithValue("@id", runId);
			command.ExecuteNonQuery();
		}
	}

	public string GetSetting(string key)
	{
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("SELECT setting_value FROM settings WHERE setting_key = @key", connection))
		{
			command.Parameters.AddWithValue("@key", key);
			object value = command.ExecuteScalar();
			return value == null || value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
		}
	}

	public void SetSetting(string key, string value)
	{
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("INSERT OR REPLACE INTO settings (setting_key, setting_value) VALUES (@key, @value)", connection))
		{
			command.Parameters.AddWithValue("@key", key);
			command.Parameters.AddWithValue("@value", value ?? "");
			command.ExecuteNonQuery();
		}
	}

	public MapsUpsertCounts UpsertPlaces(string jobId, string runId, IEnumerable<JObject> records)
	{
		MapsUpsertCounts counts = new MapsUpsertCounts();
		string now = Timestamp();
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteTransaction transaction = connection.BeginTransaction())
		{
			foreach (JObject record in records)
			{
				MapsPlace place = MapsPlace.FromRecord(record);
				if (place == null)
				{
					continue;
				}
				string existingHash = FindPlaceHash(connection, transaction, place.Key);
				if (existingHash == null)
				{
					WritePlace(connection, transaction, place, jobId, runId, now, insert: true);
					counts.Inserted++;
					continue;
				}
				WritePlace(connection, transaction, place, jobId, runId, now, insert: false);
				if (string.Equals(existingHash, place.Hash, StringComparison.Ordinal))
				{
					counts.Unchanged++;
				}
				else
				{
					counts.Updated++;
				}
			}
			transaction.Commit();
		}
		return counts;
	}

	public List<MapsPlaceRow> QueryPlaces(string search, int offset, int limit, out int total, string jobId = "")
	{
		string term = (search ?? "").Trim();
		string like = "%" + EscapeLike(term) + "%";
		List<MapsPlaceRow> rows = new List<MapsPlaceRow>();
		using (SQLiteConnection connection = OpenConnection())
		{
			using (SQLiteCommand count = new SQLiteCommand("SELECT COUNT(*) FROM places" + SearchClause, connection))
			{
				count.Parameters.AddWithValue("@q", term);
				count.Parameters.AddWithValue("@like", like);
				count.Parameters.AddWithValue("@job", jobId ?? "");
				total = Convert.ToInt32(count.ExecuteScalar(), CultureInfo.InvariantCulture);
			}
			using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM places" + SearchClause + " ORDER BY last_seen DESC, title COLLATE NOCASE LIMIT @limit OFFSET @offset", connection))
			{
				command.Parameters.AddWithValue("@q", term);
				command.Parameters.AddWithValue("@like", like);
				command.Parameters.AddWithValue("@job", jobId ?? "");
				command.Parameters.AddWithValue("@limit", limit);
				command.Parameters.AddWithValue("@offset", offset);
				using (SQLiteDataReader reader = command.ExecuteReader())
				{
					while (reader.Read())
					{
						rows.Add(ReadPlaceRow(reader));
					}
				}
			}
		}
		return rows;
	}

	public List<MapsPlaceRow> QueryAllPlaces(string search, string jobId = "")
	{
		string term = (search ?? "").Trim();
		List<MapsPlaceRow> rows = new List<MapsPlaceRow>();
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM places" + SearchClause + " ORDER BY title COLLATE NOCASE", connection))
		{
			command.Parameters.AddWithValue("@q", term);
			command.Parameters.AddWithValue("@like", "%" + EscapeLike(term) + "%");
			command.Parameters.AddWithValue("@job", jobId ?? "");
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					rows.Add(ReadPlaceRow(reader));
				}
			}
		}
		return rows;
	}

	/// <summary>Places with coordinates for the map, newest first (at most <paramref name="max"/>).</summary>
	public List<MapsLivePoint> QueryPoints(string search, string jobId, int max)
	{
		string term = (search ?? "").Trim();
		List<MapsLivePoint> points = new List<MapsLivePoint>();
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("SELECT place_key, title, category, phone, latitude, longitude FROM places" + SearchClause + " AND latitude <> '' AND longitude <> '' ORDER BY last_seen DESC LIMIT @limit", connection))
		{
			command.Parameters.AddWithValue("@q", term);
			command.Parameters.AddWithValue("@like", "%" + EscapeLike(term) + "%");
			command.Parameters.AddWithValue("@job", jobId ?? "");
			command.Parameters.AddWithValue("@limit", max);
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					double lat;
					double lng;
					if (!ParseCoordinate(ReadText(reader, "latitude"), out lat) || !ParseCoordinate(ReadText(reader, "longitude"), out lng)
						|| Math.Abs(lat) > 90 || Math.Abs(lng) > 180 || (lat == 0 && lng == 0))
					{
						continue;
					}
					points.Add(new MapsLivePoint
					{
						Key = ReadText(reader, "place_key"),
						Title = ReadText(reader, "title"),
						Category = ReadText(reader, "category"),
						Phone = ReadText(reader, "phone"),
						Lat = lat,
						Lng = lng
					});
				}
			}
		}
		return points;
	}

	/// <summary>How many of the places in the list each search found last, most places first (used to name exports).</summary>
	public List<KeyValuePair<string, int>> CountPlacesByJob(string search)
	{
		string term = (search ?? "").Trim();
		List<KeyValuePair<string, int>> counts = new List<KeyValuePair<string, int>>();
		using (SQLiteConnection connection = OpenConnection())
		using (SQLiteCommand command = new SQLiteCommand("SELECT job_id, COUNT(*) AS n FROM places" + SearchClause + " GROUP BY job_id ORDER BY n DESC", connection))
		{
			command.Parameters.AddWithValue("@q", term);
			command.Parameters.AddWithValue("@like", "%" + EscapeLike(term) + "%");
			command.Parameters.AddWithValue("@job", "");
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					counts.Add(new KeyValuePair<string, int>(ReadText(reader, "job_id"), ReadInt(reader, "n", 0)));
				}
			}
		}
		return counts;
	}

	/// <summary>Reads a stored coordinate whatever number format the PC used when it was saved (1.5, 1,5 or Arabic digits).</summary>
	internal static bool ParseCoordinate(string text, out double value)
	{
		value = 0;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		StringBuilder builder = new StringBuilder(text.Length);
		foreach (char c in text.Trim())
		{
			if (c >= '\u0660' && c <= '\u0669')
			{
				builder.Append((char)('0' + (c - '\u0660')));
			}
			else if (c >= '\u06F0' && c <= '\u06F9')
			{
				builder.Append((char)('0' + (c - '\u06F0')));
			}
			else if (c == ',' || c == '\u066B')
			{
				builder.Append('.');
			}
			else if (c == '\u2212')
			{
				builder.Append('-');
			}
			else
			{
				builder.Append(c);
			}
		}
		return double.TryParse(builder.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	public MapsStats GetStats()
	{
		using (SQLiteConnection connection = OpenConnection())
		{
			return new MapsStats
			{
				Places = ScalarInt(connection, "SELECT COUNT(*) FROM places"),
				Jobs = ScalarInt(connection, "SELECT COUNT(*) FROM jobs"),
				Runs = ScalarInt(connection, "SELECT COUNT(*) FROM runs"),
				LogicalDuplicates = ScalarInt(connection, "SELECT COUNT(*) FROM (SELECT 1 FROM places GROUP BY lower(title), lower(address) HAVING COUNT(*) > 1)"),
				LastSeen = ScalarText(connection, "SELECT COALESCE(MAX(last_seen), '') FROM places")
			};
		}
	}

	private SQLiteConnection OpenConnection()
	{
		SQLiteConnection connection = new SQLiteConnection(connectionString);
		connection.Open();
		using (SQLiteCommand busyTimeout = new SQLiteCommand("PRAGMA busy_timeout = 15000;", connection))
		{
			busyTimeout.ExecuteNonQuery();
		}
		return connection;
	}

	private static string FindPlaceHash(SQLiteConnection connection, SQLiteTransaction transaction, string key)
	{
		using (SQLiteCommand command = new SQLiteCommand("SELECT content_hash FROM places WHERE place_key = @key", connection, transaction))
		{
			command.Parameters.AddWithValue("@key", key);
			object value = command.ExecuteScalar();
			return value == null || value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
		}
	}

	private static void WritePlace(SQLiteConnection connection, SQLiteTransaction transaction, MapsPlace place, string jobId, string runId, string now, bool insert)
	{
		string sql = insert
			? "INSERT INTO places (place_key, place_id, cid, link, title, category, address, phone, website, emails, rating, review_count, latitude, longitude, open_hours, content_hash, first_seen, last_seen, seen_runs, last_run_id, job_id) " +
				"VALUES (@key, @placeId, @cid, @link, @title, @category, @address, @phone, @website, @emails, @rating, @reviews, @latitude, @longitude, @hours, @hash, @now, @now, 1, @run, @job)"
			: "UPDATE places SET place_id = @placeId, cid = @cid, link = @link, title = @title, category = @category, address = @address, " +
				// feat/maps (1.1.0): a run that returns no phone, website or emails (e.g. email search off) keeps the known ones.
				"phone = CASE WHEN @phone = '' THEN phone ELSE @phone END, website = CASE WHEN @website = '' THEN website ELSE @website END, emails = CASE WHEN @emails = '' THEN emails ELSE @emails END, " +
				"rating = @rating, review_count = @reviews, latitude = @latitude, longitude = @longitude, open_hours = @hours, content_hash = @hash, last_seen = @now, " +
				"seen_runs = seen_runs + CASE WHEN last_run_id = @run THEN 0 ELSE 1 END, last_run_id = @run, job_id = @job WHERE place_key = @key";
		using (SQLiteCommand command = new SQLiteCommand(sql, connection, transaction))
		{
			command.Parameters.AddWithValue("@key", place.Key);
			command.Parameters.AddWithValue("@placeId", place.PlaceId);
			command.Parameters.AddWithValue("@cid", place.Cid);
			command.Parameters.AddWithValue("@link", place.Link);
			command.Parameters.AddWithValue("@title", place.Title);
			command.Parameters.AddWithValue("@category", place.Category);
			command.Parameters.AddWithValue("@address", place.Address);
			command.Parameters.AddWithValue("@phone", place.Phone);
			command.Parameters.AddWithValue("@website", place.Website);
			command.Parameters.AddWithValue("@emails", place.Emails);
			command.Parameters.AddWithValue("@rating", place.Rating);
			command.Parameters.AddWithValue("@reviews", place.ReviewCount);
			command.Parameters.AddWithValue("@latitude", place.Latitude);
			command.Parameters.AddWithValue("@longitude", place.Longitude);
			command.Parameters.AddWithValue("@hours", place.OpenHours);
			command.Parameters.AddWithValue("@hash", place.Hash);
			command.Parameters.AddWithValue("@now", now);
			command.Parameters.AddWithValue("@run", runId ?? "");
			command.Parameters.AddWithValue("@job", jobId ?? "");
			command.ExecuteNonQuery();
		}
	}

	private static MapsJob ReadJob(IDataRecord record)
	{
		List<string> queries = JsonConvert.DeserializeObject<List<string>>(ReadText(record, "queries")) ?? new List<string>();
		return new MapsJob
		{
			Id = ReadText(record, "id"),
			Name = ReadText(record, "name"),
			Queries = queries,
			Depth = ReadInt(record, "depth", 10),
			Lang = ReadText(record, "lang"),
			Email = ReadInt(record, "email", 0) == 1,
			Daily = ReadInt(record, "daily", 0) == 1,
			Status = ReadText(record, "status"),
			CreatedAt = ReadText(record, "created_at"),
			ModifiedAt = ReadText(record, "modified_at"),
			LastRunAt = ReadText(record, "last_run_at"),
			LastError = ReadText(record, "last_error"),
			ResultsFile = ReadText(record, "results_file"),
			LastFound = ReadInt(record, "last_found", 0),
			LastNew = ReadInt(record, "last_new", 0),
			LastUpdated = ReadInt(record, "last_updated", 0),
			LastUnchanged = ReadInt(record, "last_unchanged", 0)
		};
	}

	private static MapsPlaceRow ReadPlaceRow(IDataRecord record)
	{
		return new MapsPlaceRow
		{
			Key = ReadText(record, "place_key"),
			Title = ReadText(record, "title"),
			Category = ReadText(record, "category"),
			Address = ReadText(record, "address"),
			Phone = ReadText(record, "phone"),
			Website = ReadText(record, "website"),
			Emails = ReadText(record, "emails"),
			Rating = ReadText(record, "rating"),
			ReviewCount = ReadText(record, "review_count"),
			Latitude = ReadText(record, "latitude"),
			Longitude = ReadText(record, "longitude"),
			Link = ReadText(record, "link"),
			PlaceId = ReadText(record, "place_id"),
			FirstSeen = ReadText(record, "first_seen"),
			LastSeen = ReadText(record, "last_seen"),
			SeenRuns = ReadInt(record, "seen_runs", 0)
		};
	}

	private static string ReadText(IDataRecord record, string column)
	{
		object value = record[column];
		return value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture);
	}

	private static int ReadInt(IDataRecord record, string column, int fallback)
	{
		object value = record[column];
		return value == null || value == DBNull.Value ? fallback : Convert.ToInt32(value, CultureInfo.InvariantCulture);
	}

	private static int ScalarInt(SQLiteConnection connection, string sql)
	{
		using (SQLiteCommand command = new SQLiteCommand(sql, connection))
		{
			return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
		}
	}

	private static string ScalarText(SQLiteConnection connection, string sql)
	{
		using (SQLiteCommand command = new SQLiteCommand(sql, connection))
		{
			return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture) ?? "";
		}
	}

	private static string EscapeLike(string value)
	{
		return value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
	}
}

internal sealed class MapsPlace
{
	public string Key { get; private set; } = "";

	public string PlaceId { get; private set; } = "";

	public string Cid { get; private set; } = "";

	public string Link { get; private set; } = "";

	public string Title { get; private set; } = "";

	public string Category { get; private set; } = "";

	public string Address { get; private set; } = "";

	public string Phone { get; private set; } = "";

	public string Website { get; private set; } = "";

	public string Emails { get; private set; } = "";

	public string Rating { get; private set; } = "";

	public string ReviewCount { get; private set; } = "";

	public string Latitude { get; private set; } = "";

	public string Longitude { get; private set; } = "";

	public string OpenHours { get; private set; } = "";

	public string Hash { get; private set; } = "";

	public static MapsPlace FromRecord(JObject record)
	{
		if (record == null)
		{
			return null;
		}
		string title = Text(record, "title");
		if (title.Length == 0)
		{
			return null;
		}
		MapsPlace place = new MapsPlace
		{
			PlaceId = Text(record, "place_id"),
			Cid = Text(record, "cid"),
			Link = Text(record, "link"),
			Title = title,
			Category = Text(record, "category"),
			Address = Text(record, "address"),
			Phone = Text(record, "phone"),
			Website = FirstNonEmpty(Text(record, "web_site"), Text(record, "website")),
			Emails = JoinEmails(record["emails"]),
			Rating = Text(record, "review_rating"),
			ReviewCount = Text(record, "review_count"),
			Latitude = Text(record, "latitude"),
			Longitude = FirstNonEmpty(Text(record, "longitude"), Text(record, "longtitude")),
			OpenHours = Text(record, "open_hours")
		};
		place.Key = place.PlaceId.Length > 0 ? "pid:" + place.PlaceId
			: place.Cid.Length > 0 ? "cid:" + place.Cid
			: place.Link.Length > 0 ? "url:" + place.Link
			: "na:" + Sha256(title + "|" + place.Address);
		place.Hash = Sha256(string.Join("|", new[]
		{
			place.Title,
			place.Category,
			place.Address,
			place.Phone,
			place.Website,
			place.Emails,
			place.Rating,
			place.ReviewCount,
			place.Latitude,
			place.Longitude
		}));
		return place;
	}

	private static string Text(JObject record, string name)
	{
		JToken token = record[name];
		if (token == null || token.Type == JTokenType.Null)
		{
			return "";
		}
		if (token.Type == JTokenType.String)
		{
			return ((string)token ?? "").Trim();
		}
		if (token.Type == JTokenType.Array || token.Type == JTokenType.Object)
		{
			return token.ToString(Formatting.None);
		}
		return token.ToString().Trim();
	}

	private static string JoinEmails(JToken token)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return "";
		}
		if (token.Type == JTokenType.Array)
		{
			return string.Join(", ", ((JArray)token).Select(item => item.ToString().Trim()).Where(item => item.Length > 0));
		}
		return token.Type == JTokenType.String ? ((string)token ?? "").Trim() : "";
	}

	private static string FirstNonEmpty(string first, string second)
	{
		return first.Length > 0 ? first : second;
	}

	private static string Sha256(string value)
	{
		using (SHA256 sha = SHA256.Create())
		{
			byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? ""));
			StringBuilder builder = new StringBuilder(hash.Length * 2);
			foreach (byte item in hash)
			{
				builder.Append(item.ToString("x2", CultureInfo.InvariantCulture));
			}
			return builder.ToString();
		}
	}
}
