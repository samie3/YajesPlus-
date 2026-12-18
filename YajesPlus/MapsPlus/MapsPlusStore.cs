using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using YajesPlus.GoogleMaps;

// Yajes Plus 1.1.0 (feat/maps): the maps team's own tables in maps.db, all prefixed mapsplus_. The Google Maps
// tables (jobs, places, runs, settings) keep their schema; this store only reads them and merges duplicate places.
namespace YajesPlus.MapsPlus;

internal sealed class MapsPlusJobOptions
{
	public string JobId = "";
	public bool Enrich;
	public bool Grid;
	public string City = "";
	public double Latitude;
	public double Longitude;
	public double RadiusKm = 10;
	public double TileKm = 3;
	/// <summary>0 = automatic from the tile size.</summary>
	public int Zoom;
	public int LastMerged;
	public int LastEnriched;

	public int EffectiveZoom
	{
		get { return Zoom >= 10 && Zoom <= 18 ? Zoom : MapsGrid.AutoZoom(TileKm); }
	}

	public string PlanSignature()
	{
		return string.Join("|", new[]
		{
			Grid ? "1" : "0",
			Latitude.ToString("0.######", CultureInfo.InvariantCulture),
			Longitude.ToString("0.######", CultureInfo.InvariantCulture),
			RadiusKm.ToString("0.###", CultureInfo.InvariantCulture),
			TileKm.ToString("0.###", CultureInfo.InvariantCulture),
			EffectiveZoom.ToString(CultureInfo.InvariantCulture)
		});
	}
}

internal sealed class MapsPlusTileRow
{
	public int Index;
	public double Latitude;
	public double Longitude;
	/// <summary>pending, running, done or failed.</summary>
	public string Status = "pending";
	public int Found;
	public string ResultsFile = "";
}

internal sealed class MapsPlusExtra
{
	public string Key = "";
	public string PhoneRaw = "";
	public Dictionary<string, string> Socials = new Dictionary<string, string>(StringComparer.Ordinal);
	public Dictionary<string, string> EmailChecks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
	public string EmailStatus = "";
	public string SiteCheckedAt = "";
}

internal sealed class MapsMergeResult
{
	public int Groups;
	public int Merged;
	/// <summary>Rows new in this run that were a place already known under another key (not a new duplicate).</summary>
	public int KnownAgain;
	/// <summary>Of the merged rows, how many were inserted by the run being finished.</summary>
	public int NewThisRun;
}

internal sealed class MapsPlusStore
{
	private const int SchemaVersion = 1;

	private const string Schema = @"
CREATE TABLE IF NOT EXISTS mapsplus_settings (
	setting_key TEXT PRIMARY KEY,
	setting_value TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS mapsplus_place_extra (
	place_key TEXT PRIMARY KEY,
	phone_raw TEXT NOT NULL DEFAULT '',
	socials TEXT NOT NULL DEFAULT '',
	email_checks TEXT NOT NULL DEFAULT '',
	email_status TEXT NOT NULL DEFAULT '',
	site_checked_at TEXT NOT NULL DEFAULT ''
);
CREATE TABLE IF NOT EXISTS mapsplus_key_alias (
	alias_key TEXT PRIMARY KEY,
	canonical_key TEXT NOT NULL,
	created_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS mapsplus_job_options (
	job_id TEXT PRIMARY KEY,
	enrich INTEGER NOT NULL DEFAULT 0,
	grid INTEGER NOT NULL DEFAULT 0,
	city TEXT NOT NULL DEFAULT '',
	latitude REAL NOT NULL DEFAULT 0,
	longitude REAL NOT NULL DEFAULT 0,
	radius_km REAL NOT NULL DEFAULT 10,
	tile_km REAL NOT NULL DEFAULT 3,
	zoom INTEGER NOT NULL DEFAULT 0,
	plan_signature TEXT NOT NULL DEFAULT '',
	last_merged INTEGER NOT NULL DEFAULT 0,
	last_enriched INTEGER NOT NULL DEFAULT 0,
	modified_at TEXT NOT NULL DEFAULT ''
);
CREATE TABLE IF NOT EXISTS mapsplus_grid_tiles (
	job_id TEXT NOT NULL,
	tile_index INTEGER NOT NULL,
	latitude REAL NOT NULL,
	longitude REAL NOT NULL,
	status TEXT NOT NULL,
	found INTEGER NOT NULL DEFAULT 0,
	results_file TEXT NOT NULL DEFAULT '',
	finished_at TEXT NOT NULL DEFAULT '',
	PRIMARY KEY (job_id, tile_index)
);
CREATE TABLE IF NOT EXISTS mapsplus_dns_cache (
	domain TEXT PRIMARY KEY,
	status TEXT NOT NULL,
	checked_at TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_mapsplus_alias_canonical ON mapsplus_key_alias (canonical_key)";

	private readonly string connectionString;

	public MapsPlusStore()
		: this(Path.Combine(WASender.Config.GetSysFolderPath(), "maps.db"))
	{
	}

	public MapsPlusStore(string databasePath)
	{
		// MapsStore creates the Google Maps tables (and the folder) first, so places always exists here.
		new MapsStore(databasePath);
		connectionString = "Data Source=" + databasePath + ";Version=3;";
		using (SQLiteConnection connection = Open())
		{
			foreach (string statement in Schema.Split(';'))
			{
				string sql = statement.Trim();
				if (sql.Length > 0)
				{
					Execute(connection, null, sql);
				}
			}
			SetSetting(connection, "schema_version", SchemaVersion.ToString(CultureInfo.InvariantCulture));
		}
	}

	// ----- Settings --------------------------------------------------------------------------

	public string GetSetting(string key, string fallback)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT setting_value FROM mapsplus_settings WHERE setting_key = @key", connection))
		{
			command.Parameters.AddWithValue("@key", key);
			object value = command.ExecuteScalar();
			return value == null || value == DBNull.Value ? fallback : Convert.ToString(value, CultureInfo.InvariantCulture);
		}
	}

	public void SetSetting(string key, string value)
	{
		using (SQLiteConnection connection = Open())
		{
			SetSetting(connection, key, value);
		}
	}

	public bool MergeByPhone
	{
		get { return GetSetting("merge_by_phone", "1") == "1"; }
		set { SetSetting("merge_by_phone", value ? "1" : "0"); }
	}

	private static void SetSetting(SQLiteConnection connection, string key, string value)
	{
		using (SQLiteCommand command = new SQLiteCommand("INSERT OR REPLACE INTO mapsplus_settings (setting_key, setting_value) VALUES (@key, @value)", connection))
		{
			command.Parameters.AddWithValue("@key", key);
			command.Parameters.AddWithValue("@value", value ?? "");
			command.ExecuteNonQuery();
		}
	}

	// ----- Job options and grid tiles -------------------------------------------------------

	public MapsPlusJobOptions GetJobOptions(string jobId)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM mapsplus_job_options WHERE job_id = @id", connection))
		{
			command.Parameters.AddWithValue("@id", jobId ?? "");
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					return new MapsPlusJobOptions { JobId = jobId ?? "" };
				}
				return ReadOptions(reader);
			}
		}
	}

	public Dictionary<string, MapsPlusJobOptions> AllJobOptions()
	{
		Dictionary<string, MapsPlusJobOptions> result = new Dictionary<string, MapsPlusJobOptions>(StringComparer.Ordinal);
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM mapsplus_job_options", connection))
		using (SQLiteDataReader reader = command.ExecuteReader())
		{
			while (reader.Read())
			{
				MapsPlusJobOptions options = ReadOptions(reader);
				result[options.JobId] = options;
			}
		}
		return result;
	}

	/// <summary>Saves the options; a changed grid plan starts the tiles again. Returns true when the plan changed.</summary>
	public bool SaveJobOptions(MapsPlusJobOptions options)
	{
		string signature = options.PlanSignature();
		using (SQLiteConnection connection = Open())
		using (SQLiteTransaction transaction = connection.BeginTransaction())
		{
			string previous = "";
			using (SQLiteCommand read = new SQLiteCommand("SELECT plan_signature FROM mapsplus_job_options WHERE job_id = @id", connection, transaction))
			{
				read.Parameters.AddWithValue("@id", options.JobId);
				object value = read.ExecuteScalar();
				previous = value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture);
			}
			using (SQLiteCommand command = new SQLiteCommand(
				"INSERT OR IGNORE INTO mapsplus_job_options (job_id) VALUES (@id); " +
				"UPDATE mapsplus_job_options SET enrich = @enrich, grid = @grid, city = @city, latitude = @lat, longitude = @lng, radius_km = @radius, tile_km = @tile, zoom = @zoom, plan_signature = @signature, modified_at = @now WHERE job_id = @id",
				connection, transaction))
			{
				command.Parameters.AddWithValue("@id", options.JobId);
				command.Parameters.AddWithValue("@enrich", options.Enrich ? 1 : 0);
				command.Parameters.AddWithValue("@grid", options.Grid ? 1 : 0);
				command.Parameters.AddWithValue("@city", options.City ?? "");
				command.Parameters.AddWithValue("@lat", options.Latitude);
				command.Parameters.AddWithValue("@lng", options.Longitude);
				command.Parameters.AddWithValue("@radius", options.RadiusKm);
				command.Parameters.AddWithValue("@tile", options.TileKm);
				command.Parameters.AddWithValue("@zoom", options.Zoom);
				command.Parameters.AddWithValue("@signature", signature);
				command.Parameters.AddWithValue("@now", MapsStore.Timestamp());
				command.ExecuteNonQuery();
			}
			bool changed = previous != signature;
			if (changed)
			{
				DeleteTiles(connection, transaction, options.JobId);
			}
			transaction.Commit();
			return changed;
		}
	}

	public void SetJobCounters(string jobId, int merged, int enriched)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand(
			"INSERT OR IGNORE INTO mapsplus_job_options (job_id, modified_at) VALUES (@id, @now); " +
			"UPDATE mapsplus_job_options SET last_merged = @merged, last_enriched = @enriched WHERE job_id = @id", connection))
		{
			command.Parameters.AddWithValue("@id", jobId ?? "");
			command.Parameters.AddWithValue("@merged", merged);
			command.Parameters.AddWithValue("@enriched", enriched);
			command.Parameters.AddWithValue("@now", MapsStore.Timestamp());
			command.ExecuteNonQuery();
		}
	}

	public void DeleteJobData(string jobId)
	{
		using (SQLiteConnection connection = Open())
		{
			Execute(connection, null, "DELETE FROM mapsplus_job_options WHERE job_id = @id", "@id", jobId ?? "");
			DeleteTiles(connection, null, jobId ?? "");
		}
	}

	public List<MapsPlusTileRow> GetTiles(string jobId)
	{
		List<MapsPlusTileRow> tiles = new List<MapsPlusTileRow>();
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM mapsplus_grid_tiles WHERE job_id = @id ORDER BY tile_index", connection))
		{
			command.Parameters.AddWithValue("@id", jobId ?? "");
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					tiles.Add(new MapsPlusTileRow
					{
						Index = Convert.ToInt32(reader["tile_index"], CultureInfo.InvariantCulture),
						Latitude = Convert.ToDouble(reader["latitude"], CultureInfo.InvariantCulture),
						Longitude = Convert.ToDouble(reader["longitude"], CultureInfo.InvariantCulture),
						Status = Convert.ToString(reader["status"], CultureInfo.InvariantCulture),
						Found = Convert.ToInt32(reader["found"], CultureInfo.InvariantCulture),
						ResultsFile = Convert.ToString(reader["results_file"], CultureInfo.InvariantCulture)
					});
				}
			}
		}
		return tiles;
	}

	public void ReplaceTiles(string jobId, IEnumerable<MapsGridTile> tiles)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteTransaction transaction = connection.BeginTransaction())
		{
			DeleteTiles(connection, transaction, jobId);
			foreach (MapsGridTile tile in tiles)
			{
				using (SQLiteCommand command = new SQLiteCommand(
					"INSERT INTO mapsplus_grid_tiles (job_id, tile_index, latitude, longitude, status) VALUES (@id, @index, @lat, @lng, 'pending')", connection, transaction))
				{
					command.Parameters.AddWithValue("@id", jobId);
					command.Parameters.AddWithValue("@index", tile.Index);
					command.Parameters.AddWithValue("@lat", tile.Latitude);
					command.Parameters.AddWithValue("@lng", tile.Longitude);
					command.ExecuteNonQuery();
				}
			}
			transaction.Commit();
		}
	}

	public void ResetTiles(string jobId)
	{
		using (SQLiteConnection connection = Open())
		{
			Execute(connection, null, "UPDATE mapsplus_grid_tiles SET status = 'pending', found = 0, results_file = '', finished_at = '' WHERE job_id = @id", "@id", jobId ?? "");
		}
	}

	public void UpdateTile(string jobId, int index, string status, int found, string resultsFile)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand(
			"UPDATE mapsplus_grid_tiles SET status = @status, found = @found, results_file = @file, finished_at = @finished WHERE job_id = @id AND tile_index = @index", connection))
		{
			command.Parameters.AddWithValue("@status", status);
			command.Parameters.AddWithValue("@found", found);
			command.Parameters.AddWithValue("@file", resultsFile ?? "");
			command.Parameters.AddWithValue("@finished", status == "done" ? MapsStore.Timestamp() : "");
			command.Parameters.AddWithValue("@id", jobId);
			command.Parameters.AddWithValue("@index", index);
			command.ExecuteNonQuery();
		}
	}

	private static void DeleteTiles(SQLiteConnection connection, SQLiteTransaction transaction, string jobId)
	{
		Execute(connection, transaction, "DELETE FROM mapsplus_grid_tiles WHERE job_id = @id", "@id", jobId);
	}

	// ----- Phones and duplicates -------------------------------------------------------------

	/// <summary>Writes E.164 phone numbers into places (the number as Google showed it is kept in mapsplus_place_extra).</summary>
	public int NormalizePhones(string runId, string defaultCountryCode)
	{
		int changed = 0;
		using (SQLiteConnection connection = Open())
		using (SQLiteTransaction transaction = connection.BeginTransaction())
		{
			List<KeyValuePair<string, string>> rows = new List<KeyValuePair<string, string>>();
			string sql = "SELECT place_key, phone FROM places WHERE phone <> '' AND phone NOT LIKE '+%'" + (runId == null ? "" : " AND last_run_id = @run");
			using (SQLiteCommand command = new SQLiteCommand(sql, connection, transaction))
			{
				command.Parameters.AddWithValue("@run", runId ?? "");
				using (SQLiteDataReader reader = command.ExecuteReader())
				{
					while (reader.Read())
					{
						rows.Add(new KeyValuePair<string, string>(Convert.ToString(reader[0], CultureInfo.InvariantCulture), Convert.ToString(reader[1], CultureInfo.InvariantCulture)));
					}
				}
			}
			// Numbers already starting with + can still carry spaces or Arabic digits.
			string spaced = "SELECT place_key, phone FROM places WHERE phone LIKE '+%' AND phone GLOB '*[^+0-9]*'" + (runId == null ? "" : " AND last_run_id = @run");
			using (SQLiteCommand command = new SQLiteCommand(spaced, connection, transaction))
			{
				command.Parameters.AddWithValue("@run", runId ?? "");
				using (SQLiteDataReader reader = command.ExecuteReader())
				{
					while (reader.Read())
					{
						rows.Add(new KeyValuePair<string, string>(Convert.ToString(reader[0], CultureInfo.InvariantCulture), Convert.ToString(reader[1], CultureInfo.InvariantCulture)));
					}
				}
			}
			foreach (KeyValuePair<string, string> row in rows)
			{
				string e164 = MapsPhone.ToE164(row.Value, defaultCountryCode);
				if (e164.Length == 0 || e164 == row.Value)
				{
					continue;
				}
				Execute(connection, transaction, "UPDATE places SET phone = @phone WHERE place_key = @key", "@phone", e164, "@key", row.Key);
				Execute(connection, transaction, "INSERT OR IGNORE INTO mapsplus_place_extra (place_key) VALUES (@key)", "@key", row.Key);
				Execute(connection, transaction, "UPDATE mapsplus_place_extra SET phone_raw = @raw WHERE place_key = @key AND phone_raw = ''", "@key", row.Key, "@raw", row.Value);
				changed++;
			}
			transaction.Commit();
		}
		return changed;
	}

	/// <summary>Counts what <see cref="MergeDuplicates"/> would merge, without changing anything.</summary>
	public int CountDuplicates(string defaultCountryCode)
	{
		List<MapsMergeRow> rows = LoadMergeRows();
		return MapsMerge.FindGroups(rows, defaultCountryCode, MergeByPhone).Sum(group => group.Removed.Count);
	}

	/// <summary>
	/// Merges every group of rows that are the same place (same Place ID, CID / Maps link, or E.164 phone) into its
	/// richest row and remembers the removed keys, so a later run that finds the place under the old key again is
	/// recognised. runStartedAt marks rows inserted by the run being finished ("" for a manual clean-up).
	/// </summary>
	public MapsMergeResult MergeDuplicates(string defaultCountryCode, string runStartedAt)
	{
		MapsMergeResult result = new MapsMergeResult();
		List<MapsMergeRow> rows = LoadMergeRows();
		List<MapsMergeGroup> groups = MapsMerge.FindGroups(rows, defaultCountryCode, MergeByPhone);
		if (groups.Count == 0)
		{
			return result;
		}
		string now = MapsStore.Timestamp();
		using (SQLiteConnection connection = Open())
		using (SQLiteTransaction transaction = connection.BeginTransaction())
		{
			foreach (MapsMergeGroup group in groups)
			{
				MapsMergeRow merged = MapsMerge.Merge(group);
				WriteMerged(connection, transaction, merged);
				MapsPlusExtra keptExtra = ReadExtra(connection, transaction, group.Kept.Key) ?? new MapsPlusExtra { Key = group.Kept.Key };
				foreach (MapsMergeRow removed in group.Removed)
				{
					bool knownAlias = AliasTarget(connection, transaction, removed.Key) == group.Kept.Key;
					bool newThisRun = !string.IsNullOrEmpty(runStartedAt) && string.CompareOrdinal(removed.FirstSeen, runStartedAt) >= 0;
					if (knownAlias && newThisRun)
					{
						result.KnownAgain++;
					}
					else
					{
						result.Merged++;
						if (newThisRun)
						{
							result.NewThisRun++;
						}
					}
					MapsPlusExtra other = ReadExtra(connection, transaction, removed.Key);
					if (other != null)
					{
						foreach (KeyValuePair<string, string> social in other.Socials)
						{
							if (!keptExtra.Socials.ContainsKey(social.Key))
							{
								keptExtra.Socials[social.Key] = social.Value;
							}
						}
						foreach (KeyValuePair<string, string> check in other.EmailChecks)
						{
							if (!keptExtra.EmailChecks.ContainsKey(check.Key))
							{
								keptExtra.EmailChecks[check.Key] = check.Value;
							}
						}
						if (keptExtra.PhoneRaw.Length == 0)
						{
							keptExtra.PhoneRaw = other.PhoneRaw;
						}
						if (string.CompareOrdinal(other.SiteCheckedAt, keptExtra.SiteCheckedAt) > 0)
						{
							keptExtra.SiteCheckedAt = other.SiteCheckedAt;
						}
					}
					Execute(connection, transaction, "DELETE FROM places WHERE place_key = @key", "@key", removed.Key);
					Execute(connection, transaction, "DELETE FROM mapsplus_place_extra WHERE place_key = @key", "@key", removed.Key);
					Execute(connection, transaction, "INSERT OR REPLACE INTO mapsplus_key_alias (alias_key, canonical_key, created_at) VALUES (@alias, @key, @now)",
						"@alias", removed.Key, "@key", group.Kept.Key, "@now", now);
					Execute(connection, transaction, "UPDATE mapsplus_key_alias SET canonical_key = @key WHERE canonical_key = @alias", "@key", group.Kept.Key, "@alias", removed.Key);
				}
				keptExtra.EmailStatus = MapsEmailStatus.Best(MapsMerge.JoinEmails(new[] { merged.Emails }).Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries)
					.Select(email => keptExtra.EmailChecks.TryGetValue(email, out string status) ? status : ""));
				WriteExtra(connection, transaction, keptExtra);
				result.Groups++;
			}
			transaction.Commit();
		}
		return result;
	}

	private List<MapsMergeRow> LoadMergeRows()
	{
		List<MapsMergeRow> rows = new List<MapsMergeRow>();
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM places", connection))
		using (SQLiteDataReader reader = command.ExecuteReader())
		{
			while (reader.Read())
			{
				rows.Add(new MapsMergeRow
				{
					Key = Text(reader, "place_key"),
					PlaceId = Text(reader, "place_id"),
					Cid = Text(reader, "cid"),
					Link = Text(reader, "link"),
					Title = Text(reader, "title"),
					Category = Text(reader, "category"),
					Address = Text(reader, "address"),
					Phone = Text(reader, "phone"),
					Website = Text(reader, "website"),
					Emails = Text(reader, "emails"),
					Rating = Text(reader, "rating"),
					ReviewCount = Text(reader, "review_count"),
					Latitude = Text(reader, "latitude"),
					Longitude = Text(reader, "longitude"),
					OpenHours = Text(reader, "open_hours"),
					FirstSeen = Text(reader, "first_seen"),
					LastSeen = Text(reader, "last_seen"),
					SeenRuns = reader["seen_runs"] == DBNull.Value ? 0 : Convert.ToInt32(reader["seen_runs"], CultureInfo.InvariantCulture)
				});
			}
		}
		return rows;
	}

	private static void WriteMerged(SQLiteConnection connection, SQLiteTransaction transaction, MapsMergeRow row)
	{
		using (SQLiteCommand command = new SQLiteCommand(
			"UPDATE places SET place_id = @pid, cid = @cid, link = @link, title = @title, category = @category, address = @address, phone = @phone, website = @website, emails = @emails, " +
			"rating = @rating, review_count = @reviews, latitude = @lat, longitude = @lng, open_hours = @hours, first_seen = @first, last_seen = @last, seen_runs = @runs WHERE place_key = @key",
			connection, transaction))
		{
			command.Parameters.AddWithValue("@pid", row.PlaceId);
			command.Parameters.AddWithValue("@cid", row.Cid);
			command.Parameters.AddWithValue("@link", row.Link);
			command.Parameters.AddWithValue("@title", row.Title);
			command.Parameters.AddWithValue("@category", row.Category);
			command.Parameters.AddWithValue("@address", row.Address);
			command.Parameters.AddWithValue("@phone", row.Phone);
			command.Parameters.AddWithValue("@website", row.Website);
			command.Parameters.AddWithValue("@emails", row.Emails);
			command.Parameters.AddWithValue("@rating", row.Rating);
			command.Parameters.AddWithValue("@reviews", row.ReviewCount);
			command.Parameters.AddWithValue("@lat", row.Latitude);
			command.Parameters.AddWithValue("@lng", row.Longitude);
			command.Parameters.AddWithValue("@hours", row.OpenHours);
			command.Parameters.AddWithValue("@first", row.FirstSeen);
			command.Parameters.AddWithValue("@last", row.LastSeen);
			command.Parameters.AddWithValue("@runs", row.SeenRuns);
			command.Parameters.AddWithValue("@key", row.Key);
			command.ExecuteNonQuery();
		}
	}

	private static string AliasTarget(SQLiteConnection connection, SQLiteTransaction transaction, string key)
	{
		using (SQLiteCommand command = new SQLiteCommand("SELECT canonical_key FROM mapsplus_key_alias WHERE alias_key = @key", connection, transaction))
		{
			command.Parameters.AddWithValue("@key", key);
			object value = command.ExecuteScalar();
			return value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture);
		}
	}

	// ----- Enrichment data -------------------------------------------------------------------

	internal sealed class EnrichCandidate
	{
		public string Key = "";
		public string Website = "";
		public string Emails = "";
		public bool SiteChecked;
	}

	/// <summary>Places to enrich: those seen in a run (runId) or all places (runId null); onlyMissing skips checked sites.</summary>
	public List<EnrichCandidate> EnrichCandidates(string runId, bool onlyMissing)
	{
		List<EnrichCandidate> list = new List<EnrichCandidate>();
		string sql = "SELECT p.place_key, p.website, p.emails, COALESCE(x.site_checked_at, '') AS checked, COALESCE(x.email_checks, '') AS checks FROM places p " +
			"LEFT JOIN mapsplus_place_extra x ON x.place_key = p.place_key WHERE (p.website <> '' OR p.emails <> '')" + (runId == null ? "" : " AND p.last_run_id = @run");
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand(sql, connection))
		{
			command.Parameters.AddWithValue("@run", runId ?? "");
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					EnrichCandidate candidate = new EnrichCandidate
					{
						Key = Text(reader, "place_key"),
						Website = Text(reader, "website"),
						Emails = Text(reader, "emails"),
						SiteChecked = Text(reader, "checked").Length > 0
					};
					if (onlyMissing && (candidate.SiteChecked || candidate.Website.Length == 0))
					{
						// Still re-check emails that were never checked.
						Dictionary<string, string> checks = ParseMap(Text(reader, "checks"));
						bool emailsPending = MapsMerge.JoinEmails(new[] { candidate.Emails }).Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries).Any(email => !checks.ContainsKey(email));
						if (!emailsPending)
						{
							continue;
						}
					}
					list.Add(candidate);
				}
			}
		}
		return list;
	}

	/// <summary>Saves what the website gave (socials, extra emails) and the email checks for one place.</summary>
	public void SaveEnrichment(string key, MapsSiteFindings findings, bool siteChecked, Dictionary<string, string> emailChecks)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteTransaction transaction = connection.BeginTransaction())
		{
			MapsPlusExtra extra = ReadExtra(connection, transaction, key) ?? new MapsPlusExtra { Key = key };
			string emails = "";
			using (SQLiteCommand read = new SQLiteCommand("SELECT emails FROM places WHERE place_key = @key", connection, transaction))
			{
				read.Parameters.AddWithValue("@key", key);
				object value = read.ExecuteScalar();
				if (value == null || value == DBNull.Value)
				{
					return; // merged away meanwhile
				}
				emails = Convert.ToString(value, CultureInfo.InvariantCulture);
			}
			if (findings != null)
			{
				foreach (KeyValuePair<string, string> social in findings.Socials)
				{
					extra.Socials[social.Key] = social.Value;
				}
				string combined = MapsMerge.JoinEmails(new[] { emails }.Concat(findings.Emails));
				if (combined != emails)
				{
					Execute(connection, transaction, "UPDATE places SET emails = @emails WHERE place_key = @key", "@emails", combined, "@key", key);
					emails = combined;
				}
			}
			if (siteChecked)
			{
				extra.SiteCheckedAt = MapsStore.Timestamp();
			}
			if (emailChecks != null)
			{
				foreach (KeyValuePair<string, string> check in emailChecks)
				{
					extra.EmailChecks[check.Key] = check.Value;
				}
			}
			extra.EmailStatus = MapsEmailStatus.Best(emails.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries)
				.Select(email => extra.EmailChecks.TryGetValue(email.Trim(), out string status) ? status : ""));
			WriteExtra(connection, transaction, extra);
			transaction.Commit();
		}
	}

	public Dictionary<string, MapsPlusExtra> AllExtras()
	{
		Dictionary<string, MapsPlusExtra> result = new Dictionary<string, MapsPlusExtra>(StringComparer.Ordinal);
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM mapsplus_place_extra", connection))
		using (SQLiteDataReader reader = command.ExecuteReader())
		{
			while (reader.Read())
			{
				MapsPlusExtra extra = ReadExtra(reader);
				result[extra.Key] = extra;
			}
		}
		return result;
	}

	public string CachedDomainStatus(string domain, TimeSpan maxAge)
	{
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT status, checked_at FROM mapsplus_dns_cache WHERE domain = @domain", connection))
		{
			command.Parameters.AddWithValue("@domain", domain);
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					return null;
				}
				DateTime checkedAt;
				if (!DateTime.TryParse(Text(reader, "checked_at"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out checkedAt) || DateTime.UtcNow - checkedAt.ToUniversalTime() > maxAge)
				{
					return null;
				}
				return Text(reader, "status");
			}
		}
	}

	public void CacheDomainStatus(string domain, string status)
	{
		using (SQLiteConnection connection = Open())
		{
			Execute(connection, null, "INSERT OR REPLACE INTO mapsplus_dns_cache (domain, status, checked_at) VALUES (@domain, @status, @now)",
				"@domain", domain, "@status", status, "@now", MapsStore.Timestamp());
		}
	}

	public List<KeyValuePair<string, int>> Categories()
	{
		List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
		using (SQLiteConnection connection = Open())
		using (SQLiteCommand command = new SQLiteCommand("SELECT category, COUNT(*) AS n FROM places WHERE category <> '' GROUP BY category COLLATE NOCASE ORDER BY n DESC, category LIMIT 300", connection))
		using (SQLiteDataReader reader = command.ExecuteReader())
		{
			while (reader.Read())
			{
				list.Add(new KeyValuePair<string, int>(Text(reader, "category"), Convert.ToInt32(reader["n"], CultureInfo.InvariantCulture)));
			}
		}
		return list;
	}

	// ----- Helpers ---------------------------------------------------------------------------

	private static MapsPlusExtra ReadExtra(SQLiteConnection connection, SQLiteTransaction transaction, string key)
	{
		using (SQLiteCommand command = new SQLiteCommand("SELECT * FROM mapsplus_place_extra WHERE place_key = @key", connection, transaction))
		{
			command.Parameters.AddWithValue("@key", key);
			using (SQLiteDataReader reader = command.ExecuteReader())
			{
				return reader.Read() ? ReadExtra(reader) : null;
			}
		}
	}

	private static MapsPlusExtra ReadExtra(IDataRecord reader)
	{
		return new MapsPlusExtra
		{
			Key = Text(reader, "place_key"),
			PhoneRaw = Text(reader, "phone_raw"),
			Socials = ParseMap(Text(reader, "socials")),
			EmailChecks = ParseMap(Text(reader, "email_checks")),
			EmailStatus = Text(reader, "email_status"),
			SiteCheckedAt = Text(reader, "site_checked_at")
		};
	}

	private static void WriteExtra(SQLiteConnection connection, SQLiteTransaction transaction, MapsPlusExtra extra)
	{
		using (SQLiteCommand command = new SQLiteCommand(
			"INSERT OR REPLACE INTO mapsplus_place_extra (place_key, phone_raw, socials, email_checks, email_status, site_checked_at) VALUES (@key, @raw, @socials, @checks, @status, @checked)",
			connection, transaction))
		{
			command.Parameters.AddWithValue("@key", extra.Key);
			command.Parameters.AddWithValue("@raw", extra.PhoneRaw ?? "");
			command.Parameters.AddWithValue("@socials", extra.Socials.Count == 0 ? "" : JsonConvert.SerializeObject(extra.Socials));
			command.Parameters.AddWithValue("@checks", extra.EmailChecks.Count == 0 ? "" : JsonConvert.SerializeObject(extra.EmailChecks));
			command.Parameters.AddWithValue("@status", extra.EmailStatus ?? "");
			command.Parameters.AddWithValue("@checked", extra.SiteCheckedAt ?? "");
			command.ExecuteNonQuery();
		}
	}

	private static Dictionary<string, string> ParseMap(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		}
		try
		{
			Dictionary<string, string> map = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
			return map == null ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) : new Dictionary<string, string>(map, StringComparer.OrdinalIgnoreCase);
		}
		catch (JsonException)
		{
			return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		}
	}

	private static MapsPlusJobOptions ReadOptions(IDataRecord reader)
	{
		return new MapsPlusJobOptions
		{
			JobId = Text(reader, "job_id"),
			Enrich = Convert.ToInt32(reader["enrich"], CultureInfo.InvariantCulture) == 1,
			Grid = Convert.ToInt32(reader["grid"], CultureInfo.InvariantCulture) == 1,
			City = Text(reader, "city"),
			Latitude = Convert.ToDouble(reader["latitude"], CultureInfo.InvariantCulture),
			Longitude = Convert.ToDouble(reader["longitude"], CultureInfo.InvariantCulture),
			RadiusKm = Convert.ToDouble(reader["radius_km"], CultureInfo.InvariantCulture),
			TileKm = Convert.ToDouble(reader["tile_km"], CultureInfo.InvariantCulture),
			Zoom = Convert.ToInt32(reader["zoom"], CultureInfo.InvariantCulture),
			LastMerged = Convert.ToInt32(reader["last_merged"], CultureInfo.InvariantCulture),
			LastEnriched = Convert.ToInt32(reader["last_enriched"], CultureInfo.InvariantCulture)
		};
	}

	private SQLiteConnection Open()
	{
		SQLiteConnection connection = new SQLiteConnection(connectionString);
		connection.Open();
		Execute(connection, null, "PRAGMA busy_timeout = 15000");
		return connection;
	}

	private static void Execute(SQLiteConnection connection, SQLiteTransaction transaction, string sql, params object[] parameters)
	{
		using (SQLiteCommand command = new SQLiteCommand(sql, connection, transaction))
		{
			for (int index = 0; index + 1 < parameters.Length; index += 2)
			{
				command.Parameters.AddWithValue((string)parameters[index], parameters[index + 1] ?? "");
			}
			command.ExecuteNonQuery();
		}
	}

	private static string Text(IDataRecord record, string column)
	{
		object value = record[column];
		return value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture);
	}
}
