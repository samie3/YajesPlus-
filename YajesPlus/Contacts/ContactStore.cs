using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;

namespace YajesPlus.Contacts;

// 1.0.24 (P1): the central contacts database. One row per person keyed by the E.164 number (digits, no plus, from
// PhoneNormalizer), so "0501234567", "+966 50 123 4567" and "966501234567" are one contact. Every import (Google Maps
// leads first) is planned (new / already there / conflict / not a phone), previewed, committed in one transaction and
// written to the import history. The legacy contacts grid stays the list campaigns send to; YajesForm.LeadsImport.cs
// keeps it in step. Pure planning (ContactImportPlanner) and the store (ContactStore) are both tested in CI
// (tools/tests/contact-store).

/// <summary>One record an import brings in: the number as written, the name, and the mapped fields.</summary>
public sealed class ImportCandidate
{
	public string Phone { get; set; } = "";

	public string Name { get; set; } = "";

	public ContactFields Fields { get; set; } = new ContactFields();
}

/// <summary>The extra fields a contact keeps. Maps leads fill every one; other sources leave some empty.</summary>
public sealed class ContactFields
{
	public string Category { get; set; } = "";

	public string Address { get; set; } = "";

	public string City { get; set; } = "";

	public string Website { get; set; } = "";

	public string Email { get; set; } = "";

	public string Rating { get; set; } = "";

	public string Reviews { get; set; } = "";

	public string PlaceId { get; set; } = "";

	public string Link { get; set; } = "";

	public string Latitude { get; set; } = "";

	public string Longitude { get; set; } = "";
}

public enum ImportRowStatus
{
	New,
	Same,
	Conflict,
	Invalid,
	DuplicateInBatch
}

public sealed class ImportPlanRow
{
	public string E164 { get; set; } = "";

	public string Phone { get; set; } = "";

	public string Name { get; set; } = "";

	public string ExistingName { get; set; } = "";

	public string Kind { get; set; } = "";

	public ImportRowStatus Status { get; set; }

	public ContactFields Fields { get; set; } = new ContactFields();
}

public sealed class ImportPlan
{
	public List<ImportPlanRow> Rows { get; } = new List<ImportPlanRow>();

	public int Count(ImportRowStatus status) => Rows.Count(row => row.Status == status);

	/// <summary>Numbers that are landlines or service numbers (kept, but most have no WhatsApp).</summary>
	public int Landlines => Rows.Count(row => row.Status != ImportRowStatus.Invalid && (row.Kind == "landline" || row.Kind == "service"));
}

/// <summary>What the user chose for a number whose saved name differs from the imported one.</summary>
public enum ConflictChoice
{
	KeepExisting,
	UseImported
}

public static class ContactImportPlanner
{
	/// <summary>Maps one Google Maps lead to an import record: title is the name, every other field is kept.</summary>
	public static ImportCandidate FromMapsLead(string title, string phone, string category, string address, string website, string emails,
		string rating, string reviews, string placeId, string link, string latitude, string longitude)
	{
		return new ImportCandidate
		{
			Phone = phone ?? "",
			Name = CleanName(title),
			Fields = new ContactFields
			{
				Category = Clean(category),
				Address = Clean(address),
				City = CityFromAddress(address),
				Website = Clean(website),
				Email = FirstEmail(emails),
				Rating = Clean(rating),
				Reviews = Clean(reviews),
				PlaceId = Clean(placeId),
				Link = Clean(link),
				Latitude = Clean(latitude),
				Longitude = Clean(longitude)
			}
		};
	}

	/// <summary>Plans an import against the contacts that exist (E.164 -> saved name). Nothing is written.</summary>
	public static ImportPlan Plan(IEnumerable<ImportCandidate> candidates, IReadOnlyDictionary<string, string> existing, string countryCode, bool autoPrefix = true)
	{
		ImportPlan plan = new ImportPlan();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (ImportCandidate item in candidates ?? Enumerable.Empty<ImportCandidate>())
		{
			if (item == null)
			{
				continue;
			}
			string e164 = PhoneNormalizer.Normalize(item.Phone ?? "", countryCode, autoPrefix);
			ImportPlanRow row = new ImportPlanRow
			{
				E164 = e164,
				Phone = item.Phone ?? "",
				Name = CleanName(item.Name),
				Fields = item.Fields ?? new ContactFields(),
				Kind = e164.Length == 0 ? "" : PhoneNormalizer.KindName(PhoneNormalizer.Classify(e164))
			};
			if (e164.Length == 0)
			{
				row.Status = ImportRowStatus.Invalid;
			}
			else if (!seen.Add(e164))
			{
				row.Status = ImportRowStatus.DuplicateInBatch;
			}
			else if (existing != null && existing.TryGetValue(e164, out string saved))
			{
				row.ExistingName = saved ?? "";
				row.Status = row.ExistingName.Length == 0 || row.Name.Length == 0 || SameName(row.ExistingName, row.Name) ? ImportRowStatus.Same : ImportRowStatus.Conflict;
			}
			else
			{
				row.Status = ImportRowStatus.New;
			}
			plan.Rows.Add(row);
		}
		return plan;
	}

	/// <summary>The name a row ends up with: a conflict keeps the saved name unless the user chose the imported one;
	/// a saved contact without a name takes the imported one.</summary>
	public static string FinalName(ImportPlanRow row, IReadOnlyDictionary<string, ConflictChoice> choices)
	{
		if (row.Status == ImportRowStatus.Conflict)
		{
			ConflictChoice choice;
			if (choices != null && choices.TryGetValue(row.E164, out choice) && choice == ConflictChoice.UseImported)
			{
				return row.Name;
			}
			return row.ExistingName.Length > 0 ? row.ExistingName : row.Name;
		}
		if (row.Status == ImportRowStatus.Same)
		{
			return row.ExistingName.Length > 0 ? row.ExistingName : row.Name;
		}
		return row.Name;
	}

	public static bool SameName(string a, string b)
	{
		return string.Equals(Fold(a), Fold(b), StringComparison.Ordinal);
	}

	/// <summary>Compares names the way a person would: case, spaces, tatweel and the common Arabic letter variants
	/// (alef forms, taa marbuta / haa, alef maqsura / yaa) don't make two names different.</summary>
	public static string Fold(string value)
	{
		string clean = CleanName(value).ToLowerInvariant();
		char[] chars = clean.Where(ch => ch != '\u0640' && !(ch >= '\u064B' && ch <= '\u0652')).Select(ch =>
		{
			switch (ch)
			{
			case '\u0623':
			case '\u0625':
			case '\u0622':
				return '\u0627';
			case '\u0629':
				return '\u0647';
			case '\u0649':
				return '\u064A';
			default:
				return ch;
			}
		}).ToArray();
		return new string(chars);
	}

	public static string CleanName(string value)
	{
		string clean = string.Join(" ", (value ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
		return clean.Length > 120 ? clean.Substring(0, 120) : clean;
	}

	private static string Clean(string value)
	{
		string clean = (value ?? "").Trim();
		return clean.Length > 500 ? clean.Substring(0, 500) : clean;
	}

	private static string FirstEmail(string emails)
	{
		return (emails ?? "").Split(new[] { ',', ';', ' ', '\n', '|' }, StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim()).FirstOrDefault(item => item.IndexOf('@') > 0) ?? "";
	}

	/// <summary>The city of a Maps address: the part before the postal code / country at the end
	/// ("King Fahd Rd, Al Olaya, Riyadh 12211, Saudi Arabia" -> "Riyadh"; "طريق الملك فهد، العليا، الرياض 12211" -> "الرياض").</summary>
	public static string CityFromAddress(string address)
	{
		List<string> parts = (address ?? "").Split(new[] { ',', '،' }, StringSplitOptions.RemoveEmptyEntries)
			.Select(part => new string(part.Where(ch => !char.IsDigit(ch)).ToArray()).Trim())
			.Where(part => part.Length > 0).ToList();
		while (parts.Count > 0 && IsCountry(parts[parts.Count - 1]))
		{
			parts.RemoveAt(parts.Count - 1);
		}
		// The street comes first; an address of one part has no city in it.
		return parts.Count >= 2 ? parts[parts.Count - 1] : "";
	}

	private static bool IsCountry(string part)
	{
		string folded = Fold(part);
		return folded == "saudi arabia" || folded == "السعوديه" || folded == "المملكه العربيه السعوديه" || folded == "ksa"
			|| folded == "united arab emirates" || folded == "الامارات العربيه المتحده" || folded == "kuwait" || folded == "الكويت"
			|| folded == "qatar" || folded == "قطر" || folded == "bahrain" || folded == "البحرين" || folded == "oman" || folded == "عمان"
			|| folded == "egypt" || folded == "مصر" || folded == "jordan" || folded == "الاردن";
	}
}

public sealed class ContactImportRecord
{
	public long Id { get; set; }

	public string Source { get; set; } = "";

	public string Label { get; set; } = "";

	public string SourceRef { get; set; } = "";

	public string At { get; set; } = "";

	public int Total { get; set; }

	public int Added { get; set; }

	public int Updated { get; set; }

	public int Unchanged { get; set; }

	public int ConflictsKept { get; set; }

	public int Invalid { get; set; }

	public int Duplicates { get; set; }

	public string ListName { get; set; } = "";
}

public sealed class ContactImportResult
{
	public ContactImportRecord Record { get; set; }

	/// <summary>Numbers added to the store by this import (new people), with their final names.</summary>
	public List<KeyValuePair<string, string>> AddedContacts { get; } = new List<KeyValuePair<string, string>>();

	/// <summary>Existing numbers whose name this import changed (conflicts resolved with the imported name).</summary>
	public List<KeyValuePair<string, string>> Renamed { get; } = new List<KeyValuePair<string, string>>();

	/// <summary>Every usable number of the import with its final name (for an Audience list of this import).</summary>
	public List<KeyValuePair<string, string>> Members { get; } = new List<KeyValuePair<string, string>>();
}

/// <summary>One row of the Contacts list as the store keeps it: the key (E.164, or raw text), the number as shown, the
/// name, the City / Tags columns and the other columns of the list (variables from an Excel import), in order.</summary>
public sealed class ContactListRow
{
	public string Key { get; set; } = "";

	public string Phone { get; set; } = "";

	public string Name { get; set; } = "";

	public string City { get; set; } = "";

	public string Tags { get; set; } = "";

	public List<KeyValuePair<string, string>> Extra { get; set; } = new List<KeyValuePair<string, string>>();
}

/// <summary>1.0.28: one person on the opt-out list.</summary>
public sealed class OptOutEntry
{
	public string Key { get; set; } = "";

	/// <summary>UTC, yyyy-MM-ddTHH:mm:ssZ.</summary>
	public string At { get; set; } = "";

	public string Source { get; set; } = "";

	public string Detail { get; set; } = "";

	public string Name { get; set; } = "";
}

/// <summary>1.0.28: one opt-out / opt-in event (action "out", "in", "out-again", "in-again").</summary>
public sealed class OptOutLogEntry
{
	public long Id { get; set; }

	public string Key { get; set; } = "";

	public string Action { get; set; } = "";

	public string At { get; set; } = "";

	public string Source { get; set; } = "";

	public string Detail { get; set; } = "";
}

/// <summary>SQLite store at %LOCALAPPDATA%\YajesPlus\Data\SysFiles\contacts.db.</summary>
public sealed class ContactStore
{
	private static readonly string[] Schema =
	{
		"CREATE TABLE IF NOT EXISTS contacts (e164 TEXT PRIMARY KEY, name TEXT NOT NULL DEFAULT '', category TEXT NOT NULL DEFAULT '', address TEXT NOT NULL DEFAULT '', city TEXT NOT NULL DEFAULT '', website TEXT NOT NULL DEFAULT '', email TEXT NOT NULL DEFAULT '', rating TEXT NOT NULL DEFAULT '', reviews TEXT NOT NULL DEFAULT '', place_id TEXT NOT NULL DEFAULT '', link TEXT NOT NULL DEFAULT '', latitude TEXT NOT NULL DEFAULT '', longitude TEXT NOT NULL DEFAULT '', source TEXT NOT NULL DEFAULT '', first_import INTEGER NOT NULL DEFAULT 0, last_import INTEGER NOT NULL DEFAULT 0, opt_out INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL DEFAULT '', updated_at TEXT NOT NULL DEFAULT '')",
		"CREATE INDEX IF NOT EXISTS contacts_place ON contacts (place_id)",
		"CREATE TABLE IF NOT EXISTS imports (id INTEGER PRIMARY KEY AUTOINCREMENT, source TEXT NOT NULL, label TEXT NOT NULL DEFAULT '', source_ref TEXT NOT NULL DEFAULT '', at TEXT NOT NULL, total INTEGER NOT NULL DEFAULT 0, added INTEGER NOT NULL DEFAULT 0, updated INTEGER NOT NULL DEFAULT 0, unchanged INTEGER NOT NULL DEFAULT 0, conflicts_kept INTEGER NOT NULL DEFAULT 0, invalid INTEGER NOT NULL DEFAULT 0, duplicates INTEGER NOT NULL DEFAULT 0, list_name TEXT NOT NULL DEFAULT '')",
		// 1.0.26: small key/value settings (list revision, contacts list columns) and the Audience list additions that a
		// background run (the daily Maps refresh) leaves for the app to apply to contact-lists.json.
		"CREATE TABLE IF NOT EXISTS meta (key TEXT PRIMARY KEY, value TEXT NOT NULL DEFAULT '')",
		"CREATE TABLE IF NOT EXISTS list_queue (id INTEGER PRIMARY KEY AUTOINCREMENT, list_name TEXT NOT NULL, e164 TEXT NOT NULL, name TEXT NOT NULL DEFAULT '', at TEXT NOT NULL, applied INTEGER NOT NULL DEFAULT 0)",
		// 1.0.28 (compliance): everyone who asked to stop, keyed by OptOutKeys.Key (E.164 digits, or "lid:<digits>" for a
		// WhatsApp linked id), whether or not they are a saved contact, and a log of every opt-out / opt-in with its time
		// and source (a keyword reply, the contacts list, Settings, the Store edition, an import).
		"CREATE TABLE IF NOT EXISTS opt_outs (key TEXT PRIMARY KEY, at TEXT NOT NULL, source TEXT NOT NULL DEFAULT '', detail TEXT NOT NULL DEFAULT '')",
		"CREATE TABLE IF NOT EXISTS opt_out_log (id INTEGER PRIMARY KEY AUTOINCREMENT, key TEXT NOT NULL, action TEXT NOT NULL, at TEXT NOT NULL, source TEXT NOT NULL DEFAULT '', detail TEXT NOT NULL DEFAULT '')"
	};

	// 1.0.26 (B1 finish): columns added to a 1.0.24 / 1.0.25 contacts.db in place (ALTER TABLE ADD COLUMN keeps every row).
	// in_list = the contact is in the Contacts list (the list campaigns send to); a removed contact keeps its row with
	// in_list = 0, so nothing is ever lost and "Restore removed" brings it back. Rows of an older store were all in the
	// list when they were written, so they start with 1.
	private static readonly string[][] AddedColumns =
	{
		new[] { "phone", "TEXT NOT NULL DEFAULT ''" },
		new[] { "in_list", "INTEGER NOT NULL DEFAULT 1" },
		new[] { "list_order", "INTEGER NOT NULL DEFAULT 0" },
		new[] { "tags", "TEXT NOT NULL DEFAULT ''" },
		new[] { "extra", "TEXT NOT NULL DEFAULT ''" }
	};

	/// <summary>Key of a contacts-list row the normalizer can't read as a phone number (kept as typed, never lost).</summary>
	public const string RawPrefix = "raw:";

	private const char FieldSeparator = '\u001f';

	private const char RecordSeparator = '\u001e';

	private readonly string connectionString;

	public ContactStore(string path)
	{
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(folder))
		{
			Directory.CreateDirectory(folder);
		}
		connectionString = "Data Source=" + path + ";Version=3;Pooling=False;";
		using SQLiteConnection connection = Open();
		// 1.0.27: write-ahead log, like maps.db and send-queue.db: a reader (the Contacts page, the 30 s check) no longer
		// waits up to busy_timeout while the app or the daily Maps refresh writes the list.
		try
		{
			using SQLiteCommand wal = new SQLiteCommand("PRAGMA journal_mode=WAL", connection);
			wal.ExecuteScalar();
		}
		catch (SQLiteException)
		{
			// A store on a drive without shared memory support keeps its rollback journal.
		}
		foreach (string sql in Schema)
		{
			using SQLiteCommand command = new SQLiteCommand(sql, connection);
			command.ExecuteNonQuery();
		}
		HashSet<string> columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		using (SQLiteCommand info = new SQLiteCommand("PRAGMA table_info(contacts)", connection))
		using (SQLiteDataReader reader = info.ExecuteReader())
		{
			while (reader.Read())
			{
				columns.Add(Convert.ToString(reader["name"], CultureInfo.InvariantCulture));
			}
		}
		foreach (string[] column in AddedColumns)
		{
			if (!columns.Contains(column[0]))
			{
				using SQLiteCommand alter = new SQLiteCommand("ALTER TABLE contacts ADD COLUMN " + column[0] + " " + column[1], connection);
				alter.ExecuteNonQuery();
			}
		}
		using (SQLiteCommand index = new SQLiteCommand("CREATE INDEX IF NOT EXISTS contacts_in_list ON contacts (in_list, list_order)", connection))
		{
			index.ExecuteNonQuery();
		}
		// 1.0.28: a contact marked opted out before 1.0.28 (the contacts.opt_out column) is on the opt-out list too.
		using (SQLiteCommand carry = new SQLiteCommand("INSERT OR IGNORE INTO opt_outs (key, at, source, detail) SELECT e164, CASE WHEN updated_at = '' THEN @now ELSE updated_at END, 'contacts', '' FROM contacts WHERE opt_out <> 0 AND e164 NOT LIKE 'raw:%'", connection))
		{
			carry.Parameters.AddWithValue("@now", Now());
			carry.ExecuteNonQuery();
		}
	}

	private SQLiteConnection Open()
	{
		SQLiteConnection connection = new SQLiteConnection(connectionString);
		connection.Open();
		using (SQLiteCommand pragma = new SQLiteCommand("PRAGMA busy_timeout = 5000", connection))
		{
			pragma.ExecuteNonQuery();
		}
		return connection;
	}

	public int Count()
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT COUNT(*) FROM contacts WHERE e164 NOT LIKE 'raw:%'", connection);
		return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
	}

	/// <summary>Every saved number with its name (E.164 -> name).</summary>
	public Dictionary<string, string> Names()
	{
		Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT e164, name FROM contacts WHERE e164 NOT LIKE 'raw:%'", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			names[reader.GetString(0)] = reader.GetString(1);
		}
		return names;
	}

	public string Source(string e164)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT source FROM contacts WHERE e164 = @e", connection);
		command.Parameters.AddWithValue("@e", e164 ?? "");
		return command.ExecuteScalar() as string;
	}

	public ContactFields Fields(string e164)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT category, address, city, website, email, rating, reviews, place_id, link, latitude, longitude FROM contacts WHERE e164 = @e", connection);
		command.Parameters.AddWithValue("@e", e164 ?? "");
		using SQLiteDataReader reader = command.ExecuteReader();
		if (!reader.Read())
		{
			return null;
		}
		return new ContactFields
		{
			Category = reader.GetString(0), Address = reader.GetString(1), City = reader.GetString(2), Website = reader.GetString(3), Email = reader.GetString(4),
			Rating = reader.GetString(5), Reviews = reader.GetString(6), PlaceId = reader.GetString(7), Link = reader.GetString(8), Latitude = reader.GetString(9), Longitude = reader.GetString(10)
		};
	}

	public bool OptedOut(string e164)
	{
		string key = OptOutKey(e164);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT (SELECT COUNT(*) FROM opt_outs WHERE key = @k) + (SELECT COUNT(*) FROM contacts WHERE e164 = @e AND opt_out <> 0)", connection);
		command.Parameters.AddWithValue("@k", key);
		command.Parameters.AddWithValue("@e", e164 ?? "");
		return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
	}

	/// <summary>Marks a number opted out (or back in). Kept for the callers before 1.0.28; logged with source "manual".</summary>
	public void SetOptOut(string e164, bool optOut)
	{
		SetOptOut(e164, optOut, "manual", "");
	}

	/// <summary>Marks a number (or a "lid:" id) opted out or back in, logs it with the time and the source, and keeps the
	/// contact row's opt_out flag in step. Returns true when the state changed.</summary>
	public bool SetOptOut(string number, bool optOut, string source, string detail)
	{
		string key = OptOutKey(number);
		if (key.Length == 0)
		{
			return false;
		}
		string now = Now();
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		int changed;
		if (optOut)
		{
			using SQLiteCommand insert = new SQLiteCommand("INSERT OR IGNORE INTO opt_outs (key, at, source, detail) VALUES (@k, @now, @s, @d)", connection, transaction);
			insert.Parameters.AddWithValue("@k", key);
			insert.Parameters.AddWithValue("@now", now);
			insert.Parameters.AddWithValue("@s", Clip(source, 60));
			insert.Parameters.AddWithValue("@d", Clip(detail, 200));
			changed = insert.ExecuteNonQuery();
		}
		else
		{
			using SQLiteCommand delete = new SQLiteCommand("DELETE FROM opt_outs WHERE key = @k", connection, transaction);
			delete.Parameters.AddWithValue("@k", key);
			changed = delete.ExecuteNonQuery();
		}
		using (SQLiteCommand flag = new SQLiteCommand("UPDATE contacts SET opt_out = @o, updated_at = @now WHERE e164 = @k AND opt_out <> @o", connection, transaction))
		{
			flag.Parameters.AddWithValue("@o", optOut ? 1 : 0);
			flag.Parameters.AddWithValue("@now", now);
			flag.Parameters.AddWithValue("@k", key);
			changed += flag.ExecuteNonQuery();
		}
		using (SQLiteCommand log = new SQLiteCommand("INSERT INTO opt_out_log (key, action, at, source, detail) VALUES (@k, @a, @now, @s, @d)", connection, transaction))
		{
			log.Parameters.AddWithValue("@k", key);
			log.Parameters.AddWithValue("@a", optOut ? (changed > 0 ? "out" : "out-again") : (changed > 0 ? "in" : "in-again"));
			log.Parameters.AddWithValue("@now", now);
			log.Parameters.AddWithValue("@s", Clip(source, 60));
			log.Parameters.AddWithValue("@d", Clip(detail, 200));
			log.ExecuteNonQuery();
		}
		using (SQLiteCommand trim = new SQLiteCommand("DELETE FROM opt_out_log WHERE id <= (SELECT MAX(id) FROM opt_out_log) - 5000", connection, transaction))
		{
			trim.ExecuteNonQuery();
		}
		transaction.Commit();
		return changed > 0;
	}

	/// <summary>Every opted-out key (the send paths build their SendExclusions from it).</summary>
	public HashSet<string> OptOutKeySet()
	{
		HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT key FROM opt_outs UNION SELECT e164 FROM contacts WHERE opt_out <> 0 AND e164 NOT LIKE 'raw:%'", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			keys.Add(reader.GetString(0));
		}
		return keys;
	}

	/// <summary>The opt-out list, newest first, with the saved name when the person is a contact.</summary>
	public List<OptOutEntry> OptOutEntries()
	{
		List<OptOutEntry> list = new List<OptOutEntry>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT o.key, o.at, o.source, o.detail, COALESCE(c.name, '') FROM opt_outs o LEFT JOIN contacts c ON c.e164 = o.key ORDER BY o.at DESC, o.key", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new OptOutEntry { Key = reader.GetString(0), At = reader.GetString(1), Source = reader.GetString(2), Detail = reader.GetString(3), Name = reader.GetString(4) });
		}
		return list;
	}

	/// <summary>The newest opt-out / opt-in events (at most <paramref name="limit"/>).</summary>
	public List<OptOutLogEntry> OptOutLog(int limit = 200)
	{
		List<OptOutLogEntry> list = new List<OptOutLogEntry>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT id, key, action, at, source, detail FROM opt_out_log ORDER BY id DESC LIMIT @n", connection);
		command.Parameters.AddWithValue("@n", Math.Max(1, Math.Min(5000, limit)));
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new OptOutLogEntry
			{
				Id = Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture), Key = reader.GetString(1), Action = reader.GetString(2),
				At = reader.GetString(3), Source = reader.GetString(4), Detail = reader.GetString(5)
			});
		}
		return list;
	}

	private static string OptOutKey(string number)
	{
		string text = (number ?? "").Trim();
		string key = OptOutKeys.Key(text);
		return key.Length > 0 ? key : (PhoneNormalizer.Digits(text).Length >= 6 && text.IndexOf('@') < 0 ? PhoneNormalizer.Digits(text) : "");
	}

	private static string Clip(string value, int max)
	{
		string text = (value ?? "").Trim();
		return text.Length > max ? text.Substring(0, max) : text;
	}

	/// <summary>Copies contacts that exist elsewhere (the legacy grid) into the store once, without changing any
	/// saved row (INSERT OR IGNORE). Returns how many were new to the store.</summary>
	public int Seed(IEnumerable<KeyValuePair<string, string>> numbersAndNames, string source)
	{
		int added = 0;
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		using SQLiteCommand insert = new SQLiteCommand("INSERT OR IGNORE INTO contacts (e164, name, source, created_at, updated_at) VALUES (@e, @n, @s, @now, @now)", connection, transaction);
		string now = Now();
		foreach (KeyValuePair<string, string> item in numbersAndNames ?? Enumerable.Empty<KeyValuePair<string, string>>())
		{
			if (string.IsNullOrEmpty(item.Key))
			{
				continue;
			}
			insert.Parameters.Clear();
			insert.Parameters.AddWithValue("@e", item.Key);
			insert.Parameters.AddWithValue("@n", ContactImportPlanner.CleanName(item.Value));
			insert.Parameters.AddWithValue("@s", source ?? "manual");
			insert.Parameters.AddWithValue("@now", now);
			added += insert.ExecuteNonQuery();
		}
		transaction.Commit();
		return added;
	}

	/// <summary>Writes a planned import in one transaction and records it in the history. Re-running the same import
	/// adds nobody (every number is already there) and never duplicates a row (E.164 is the key).
	/// <paramref name="progress"/> is called with (done, total) every few hundred rows.</summary>
	public ContactImportResult Commit(ImportPlan plan, IReadOnlyDictionary<string, ConflictChoice> choices, string source, string label, string sourceRef, string listName = "", Action<int, int> progress = null, string tag = "")
	{
		tag = CleanTag(tag);
		ContactImportResult result = new ContactImportResult();
		ContactImportRecord record = new ContactImportRecord
		{
			Source = source ?? "", Label = label ?? "", SourceRef = sourceRef ?? "", At = Now(), Total = plan.Rows.Count,
			Invalid = plan.Count(ImportRowStatus.Invalid), Duplicates = plan.Count(ImportRowStatus.DuplicateInBatch), ListName = listName ?? ""
		};
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		using (SQLiteCommand log = new SQLiteCommand("INSERT INTO imports (source, label, source_ref, at, total, invalid, duplicates, list_name) VALUES (@s, @l, @r, @at, @t, @i, @d, @list); SELECT last_insert_rowid();", connection, transaction))
		{
			log.Parameters.AddWithValue("@s", record.Source);
			log.Parameters.AddWithValue("@l", record.Label);
			log.Parameters.AddWithValue("@r", record.SourceRef);
			log.Parameters.AddWithValue("@at", record.At);
			log.Parameters.AddWithValue("@t", record.Total);
			log.Parameters.AddWithValue("@i", record.Invalid);
			log.Parameters.AddWithValue("@d", record.Duplicates);
			log.Parameters.AddWithValue("@list", record.ListName);
			record.Id = Convert.ToInt64(log.ExecuteScalar(), CultureInfo.InvariantCulture);
		}
		using SQLiteCommand find = new SQLiteCommand("SELECT name FROM contacts WHERE e164 = @e", connection, transaction);
		using SQLiteCommand insert = new SQLiteCommand("INSERT INTO contacts (e164, name, category, address, city, website, email, rating, reviews, place_id, link, latitude, longitude, source, first_import, last_import, created_at, updated_at, phone, tags, in_list) VALUES (@e, @n, @category, @address, @city, @website, @email, @rating, @reviews, @place, @link, @lat, @lng, @s, @id, @id, @now, @now, @e, @tag, 1)", connection, transaction);
		// Fields fill in what is empty and refresh what Maps owns (rating, reviews, link); a name changes only by choice.
		using SQLiteCommand update = new SQLiteCommand("UPDATE contacts SET name = @n, category = CASE WHEN @category <> '' THEN @category ELSE category END, address = CASE WHEN @address <> '' THEN @address ELSE address END, city = CASE WHEN city = '' THEN @city ELSE city END, website = CASE WHEN website = '' THEN @website ELSE website END, email = CASE WHEN email = '' THEN @email ELSE email END, rating = CASE WHEN @rating <> '' THEN @rating ELSE rating END, reviews = CASE WHEN @reviews <> '' THEN @reviews ELSE reviews END, place_id = CASE WHEN place_id = '' THEN @place ELSE place_id END, link = CASE WHEN @link <> '' THEN @link ELSE link END, latitude = CASE WHEN latitude = '' THEN @lat ELSE latitude END, longitude = CASE WHEN longitude = '' THEN @lng ELSE longitude END, tags = " + TagMergeSql + ", last_import = @id, updated_at = @now WHERE e164 = @e", connection, transaction);
		string now = record.At;
		int done = 0;
		foreach (ImportPlanRow row in plan.Rows)
		{
			done++;
			if (progress != null && (done % 250 == 0 || done == plan.Rows.Count))
			{
				progress(done, plan.Rows.Count);
			}
			if (row.Status == ImportRowStatus.Invalid || row.Status == ImportRowStatus.DuplicateInBatch)
			{
				continue;
			}
			find.Parameters.Clear();
			find.Parameters.AddWithValue("@e", row.E164);
			string saved = find.ExecuteScalar() as string;
			// The plan may be older than the store (a second import ran in between): re-plan this row against the row as it is now.
			ImportPlanRow current = row;
			if (saved == null && row.Status != ImportRowStatus.New)
			{
				current = Copy(row, ImportRowStatus.New, "");
			}
			else if (saved != null && row.Status == ImportRowStatus.New)
			{
				current = Copy(row, saved.Length == 0 || row.Name.Length == 0 || ContactImportPlanner.SameName(saved, row.Name) ? ImportRowStatus.Same : ImportRowStatus.Conflict, saved);
			}
			string name = ContactImportPlanner.FinalName(current, choices);
			SQLiteCommand command = saved == null ? insert : update;
			command.Parameters.Clear();
			command.Parameters.AddWithValue("@e", row.E164);
			command.Parameters.AddWithValue("@n", name);
			ContactFields f = row.Fields ?? new ContactFields();
			command.Parameters.AddWithValue("@category", f.Category ?? "");
			command.Parameters.AddWithValue("@address", f.Address ?? "");
			command.Parameters.AddWithValue("@city", f.City ?? "");
			command.Parameters.AddWithValue("@website", f.Website ?? "");
			command.Parameters.AddWithValue("@email", f.Email ?? "");
			command.Parameters.AddWithValue("@rating", f.Rating ?? "");
			command.Parameters.AddWithValue("@reviews", f.Reviews ?? "");
			command.Parameters.AddWithValue("@place", f.PlaceId ?? "");
			command.Parameters.AddWithValue("@link", f.Link ?? "");
			command.Parameters.AddWithValue("@lat", f.Latitude ?? "");
			command.Parameters.AddWithValue("@lng", f.Longitude ?? "");
			command.Parameters.AddWithValue("@id", record.Id);
			command.Parameters.AddWithValue("@now", now);
			command.Parameters.AddWithValue("@tag", tag);
			if (saved == null)
			{
				command.Parameters.AddWithValue("@s", source ?? "");
			}
			command.ExecuteNonQuery();
			result.Members.Add(new KeyValuePair<string, string>(row.E164, name));
			if (saved == null)
			{
				record.Added++;
				result.AddedContacts.Add(new KeyValuePair<string, string>(row.E164, name));
			}
			else if (!string.Equals(saved, name, StringComparison.Ordinal))
			{
				record.Updated++;
				result.Renamed.Add(new KeyValuePair<string, string>(row.E164, name));
			}
			else if (current.Status == ImportRowStatus.Conflict)
			{
				record.ConflictsKept++;
			}
			else
			{
				record.Unchanged++;
			}
		}
		using (SQLiteCommand finish = new SQLiteCommand("UPDATE imports SET added = @a, updated = @u, unchanged = @n, conflicts_kept = @k WHERE id = @id", connection, transaction))
		{
			finish.Parameters.AddWithValue("@a", record.Added);
			finish.Parameters.AddWithValue("@u", record.Updated);
			finish.Parameters.AddWithValue("@n", record.Unchanged);
			finish.Parameters.AddWithValue("@k", record.ConflictsKept);
			finish.Parameters.AddWithValue("@id", record.Id);
			finish.ExecuteNonQuery();
		}
		if (record.Added > 0)
		{
			BumpListRevision(connection, transaction);
		}
		transaction.Commit();
		result.Record = record;
		return result;
	}

	/// <summary>The import history, newest first.</summary>
	public List<ContactImportRecord> Imports(int limit = 100)
	{
		List<ContactImportRecord> list = new List<ContactImportRecord>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT id, source, label, source_ref, at, total, added, updated, unchanged, conflicts_kept, invalid, duplicates, list_name FROM imports ORDER BY id DESC LIMIT @limit", connection);
		command.Parameters.AddWithValue("@limit", Math.Max(1, Math.Min(1000, limit)));
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new ContactImportRecord
			{
				Id = reader.GetInt64(0), Source = reader.GetString(1), Label = reader.GetString(2), SourceRef = reader.GetString(3), At = reader.GetString(4),
				Total = reader.GetInt32(5), Added = reader.GetInt32(6), Updated = reader.GetInt32(7), Unchanged = reader.GetInt32(8), ConflictsKept = reader.GetInt32(9),
				Invalid = reader.GetInt32(10), Duplicates = reader.GetInt32(11), ListName = reader.GetString(12)
			});
		}
		return list;
	}

	// ---- 1.0.26 (B1 finish): the Contacts list is kept in the store ---------------------------------------------------

	/// <summary>SQL that adds @tag to a comma separated tags column once (no change for an empty tag).</summary>
	private const string TagMergeSql = "CASE WHEN @tag = '' OR instr(',' || tags || ',', ',' || @tag || ',') > 0 THEN tags WHEN tags = '' THEN @tag ELSE tags || ',' || @tag END";

	/// <summary>A tag as stored: trimmed, no commas, at most 60 characters.</summary>
	public static string CleanTag(string tag)
	{
		string clean = string.Join(" ", (tag ?? "").Replace(',', ' ').Replace('،', ' ').Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
		return clean.Length > 60 ? clean.Substring(0, 60) : clean;
	}

	/// <summary>The store key of a contacts-list row: its E.164 number, or the text as typed when it isn't a phone number
	/// the normalizer can read (kept so nothing the user typed is lost). Empty for an empty cell.</summary>
	public static string ListKey(string phone, string countryCode, bool autoPrefix)
	{
		string e164 = PhoneNormalizer.Normalize(phone ?? "", countryCode, autoPrefix);
		if (e164.Length > 0)
		{
			return e164;
		}
		string text = (phone ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		return RawPrefix + (text.Length > 80 ? text.Substring(0, 80) : text);
	}

	/// <summary>Rows of the Contacts list (in_list = 1) in list order: what the list shows after the app starts.</summary>
	public List<ContactListRow> ListRows()
	{
		List<ContactListRow> rows = new List<ContactListRow>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT e164, phone, name, city, tags, extra FROM contacts WHERE in_list = 1 ORDER BY list_order, rowid", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			string key = reader.GetString(0);
			string phone = reader.GetString(1);
			if (phone.Length == 0)
			{
				phone = key.StartsWith(RawPrefix, StringComparison.Ordinal) ? key.Substring(RawPrefix.Length) : key;
			}
			rows.Add(new ContactListRow { Key = key, Phone = phone, Name = reader.GetString(2), City = reader.GetString(3), Tags = reader.GetString(4), Extra = DecodeExtra(reader.GetString(5)) });
		}
		return rows;
	}

	/// <summary>Writes the Contacts list as it is now: every row is in the store with in_list = 1 and its order; rows the
	/// app wrote before (<paramref name="previous"/>) that are no longer in the list get in_list = 0 (kept, restorable).
	/// Rows another process added meanwhile (the daily Maps refresh) are not touched. One transaction. Returns the keys
	/// now in the list.</summary>
	public HashSet<string> SyncList(IList<ContactListRow> rows, ICollection<string> previous, IList<string> extraHeaders)
	{
		HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
		string now = Now();
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		using SQLiteCommand insert = new SQLiteCommand("INSERT OR IGNORE INTO contacts (e164, phone, name, city, tags, extra, source, in_list, list_order, created_at, updated_at) VALUES (@e, @p, @n, @c, @t, @x, 'contacts-list', 1, @i, @now, @now)", connection, transaction);
		using SQLiteCommand update = new SQLiteCommand("UPDATE contacts SET phone = @p, name = CASE WHEN @n <> '' THEN @n ELSE name END, city = CASE WHEN @c <> '' THEN @c ELSE city END, tags = CASE WHEN @t <> '' THEN @t ELSE tags END, extra = @x, in_list = 1, list_order = @i, updated_at = @now WHERE e164 = @e AND (in_list <> 1 OR list_order <> @i OR phone <> @p OR extra <> @x OR (@n <> '' AND name <> @n) OR (@c <> '' AND city <> @c) OR (@t <> '' AND tags <> @t))", connection, transaction);
		int order = 0;
		foreach (ContactListRow row in rows ?? new List<ContactListRow>())
		{
			if (row == null || string.IsNullOrEmpty(row.Key) || !keys.Add(row.Key))
			{
				continue;
			}
			order++;
			foreach (SQLiteCommand command in new[] { insert, update })
			{
				command.Parameters.Clear();
				command.Parameters.AddWithValue("@e", row.Key);
				command.Parameters.AddWithValue("@p", (row.Phone ?? "").Trim());
				command.Parameters.AddWithValue("@n", ContactImportPlanner.CleanName(row.Name));
				command.Parameters.AddWithValue("@c", (row.City ?? "").Trim());
				command.Parameters.AddWithValue("@t", (row.Tags ?? "").Trim());
				command.Parameters.AddWithValue("@x", EncodeExtra(row.Extra));
				command.Parameters.AddWithValue("@i", order);
				command.Parameters.AddWithValue("@now", now);
				if (command.ExecuteNonQuery() > 0)
				{
					break;
				}
			}
		}
		using (SQLiteCommand remove = new SQLiteCommand("UPDATE contacts SET in_list = 0, updated_at = @now WHERE e164 = @e AND in_list = 1", connection, transaction))
		{
			foreach (string key in previous ?? (ICollection<string>)new string[0])
			{
				if (keys.Contains(key))
				{
					continue;
				}
				remove.Parameters.Clear();
				remove.Parameters.AddWithValue("@e", key);
				remove.Parameters.AddWithValue("@now", now);
				remove.ExecuteNonQuery();
			}
		}
		SetMeta(connection, transaction, "list_columns", string.Join(FieldSeparator.ToString(), (extraHeaders ?? new List<string>()).Select(header => (header ?? "").Replace(FieldSeparator, ' ').Replace(RecordSeparator, ' '))));
		transaction.Commit();
		return keys;
	}

	/// <summary>The extra column headers of the Contacts list as last saved (variables from an Excel import).</summary>
	public List<string> ListColumns()
	{
		using SQLiteConnection connection = Open();
		string value = GetMeta(connection, "list_columns");
		return value.Length == 0 ? new List<string>() : value.Split(FieldSeparator).ToList();
	}

	/// <summary>Contacts that are kept in the store but were removed from the Contacts list.</summary>
	public int RemovedCount()
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT COUNT(*) FROM contacts WHERE in_list = 0", connection);
		return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
	}

	/// <summary>Puts every removed contact back in the Contacts list (after the ones there). Returns how many.</summary>
	public int RestoreRemoved()
	{
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		int restored;
		using (SQLiteCommand command = new SQLiteCommand("UPDATE contacts SET in_list = 1, list_order = 1000000000 + rowid, updated_at = @now WHERE in_list = 0", connection, transaction))
		{
			command.Parameters.AddWithValue("@now", Now());
			restored = command.ExecuteNonQuery();
		}
		if (restored > 0)
		{
			BumpListRevision(connection, transaction);
		}
		transaction.Commit();
		return restored;
	}

	/// <summary>Copies people that exist only elsewhere (members of saved lists) into the store without putting them in
	/// the Contacts list (in_list = 0) and without changing a saved row. Returns how many were new.</summary>
	public int SeedOutsideList(IEnumerable<KeyValuePair<string, string>> numbersAndNames, string source)
	{
		int added = 0;
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		using SQLiteCommand insert = new SQLiteCommand("INSERT OR IGNORE INTO contacts (e164, phone, name, source, in_list, created_at, updated_at) VALUES (@e, @e, @n, @s, 0, @now, @now)", connection, transaction);
		string now = Now();
		foreach (KeyValuePair<string, string> item in numbersAndNames ?? Enumerable.Empty<KeyValuePair<string, string>>())
		{
			if (string.IsNullOrEmpty(item.Key) || item.Key.StartsWith(RawPrefix, StringComparison.Ordinal))
			{
				continue;
			}
			insert.Parameters.Clear();
			insert.Parameters.AddWithValue("@e", item.Key);
			insert.Parameters.AddWithValue("@n", ContactImportPlanner.CleanName(item.Value));
			insert.Parameters.AddWithValue("@s", source ?? "list");
			insert.Parameters.AddWithValue("@now", now);
			added += insert.ExecuteNonQuery();
		}
		transaction.Commit();
		return added;
	}

	/// <summary>Changes whenever another writer (an import, the daily Maps refresh, a restore) added people to the
	/// Contacts list; the app compares it to pull them into the list it shows.</summary>
	public long ListRevision()
	{
		using SQLiteConnection connection = Open();
		long value;
		return long.TryParse(GetMeta(connection, "list_rev"), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
	}

	public string Meta(string key)
	{
		using SQLiteConnection connection = Open();
		return GetMeta(connection, key);
	}

	public void SetMeta(string key, string value)
	{
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		SetMeta(connection, transaction, key, value);
		transaction.Commit();
	}

	/// <summary>Every contact with the fields a rule list filters on (rule lists, filter suggestions).</summary>
	public List<ContactRecord> Records()
	{
		List<ContactRecord> list = new List<ContactRecord>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT e164, name, city, category, source, tags, created_at, CASE WHEN opt_out <> 0 OR e164 IN (SELECT key FROM opt_outs) THEN 1 ELSE 0 END, in_list FROM contacts WHERE e164 NOT LIKE 'raw:%' ORDER BY in_list DESC, list_order, rowid", connection);
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new ContactRecord
			{
				E164 = reader.GetString(0), Name = reader.GetString(1), City = reader.GetString(2), Category = reader.GetString(3), Source = reader.GetString(4),
				Tags = reader.GetString(5), CreatedAt = reader.GetString(6), OptOut = Convert.ToInt32(reader.GetValue(7), CultureInfo.InvariantCulture) != 0,
				InList = Convert.ToInt32(reader.GetValue(8), CultureInfo.InvariantCulture) != 0
			});
		}
		return list;
	}

	/// <summary>Queues people for an Audience list (by name) that the app adds to contact-lists.json when it next runs.</summary>
	public int EnqueueListAdds(string listName, IEnumerable<KeyValuePair<string, string>> members)
	{
		if (string.IsNullOrWhiteSpace(listName))
		{
			return 0;
		}
		int queued = 0;
		using SQLiteConnection connection = Open();
		using SQLiteTransaction transaction = connection.BeginTransaction();
		using SQLiteCommand insert = new SQLiteCommand("INSERT INTO list_queue (list_name, e164, name, at) VALUES (@l, @e, @n, @now)", connection, transaction);
		string now = Now();
		foreach (KeyValuePair<string, string> member in members ?? Enumerable.Empty<KeyValuePair<string, string>>())
		{
			if (string.IsNullOrEmpty(member.Key))
			{
				continue;
			}
			insert.Parameters.Clear();
			insert.Parameters.AddWithValue("@l", listName.Trim());
			insert.Parameters.AddWithValue("@e", member.Key);
			insert.Parameters.AddWithValue("@n", member.Value ?? "");
			insert.Parameters.AddWithValue("@now", now);
			queued += insert.ExecuteNonQuery();
		}
		transaction.Commit();
		return queued;
	}

	/// <summary>Queued list additions not applied yet, oldest first: (queue id, list name, E.164, name).</summary>
	public List<Tuple<long, string, string, string>> PendingListAdds(int limit = 100000)
	{
		List<Tuple<long, string, string, string>> list = new List<Tuple<long, string, string, string>>();
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT id, list_name, e164, name FROM list_queue WHERE applied = 0 ORDER BY id LIMIT @limit", connection);
		command.Parameters.AddWithValue("@limit", Math.Max(1, limit));
		using SQLiteDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			list.Add(Tuple.Create(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
		}
		return list;
	}

	/// <summary>Marks queued list additions up to and including <paramref name="lastId"/> as applied.</summary>
	public void MarkListAddsApplied(long lastId)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("UPDATE list_queue SET applied = 1 WHERE applied = 0 AND id <= @id", connection);
		command.Parameters.AddWithValue("@id", lastId);
		command.ExecuteNonQuery();
	}

	private static string GetMeta(SQLiteConnection connection, string key)
	{
		using SQLiteCommand command = new SQLiteCommand("SELECT value FROM meta WHERE key = @k", connection);
		command.Parameters.AddWithValue("@k", key);
		return command.ExecuteScalar() as string ?? "";
	}

	private static void SetMeta(SQLiteConnection connection, SQLiteTransaction transaction, string key, string value)
	{
		using SQLiteCommand command = new SQLiteCommand("INSERT INTO meta (key, value) VALUES (@k, @v) ON CONFLICT(key) DO UPDATE SET value = excluded.value", connection, transaction);
		command.Parameters.AddWithValue("@k", key);
		command.Parameters.AddWithValue("@v", value ?? "");
		command.ExecuteNonQuery();
	}

	private static void BumpListRevision(SQLiteConnection connection, SQLiteTransaction transaction)
	{
		using SQLiteCommand command = new SQLiteCommand("INSERT INTO meta (key, value) VALUES ('list_rev', '1') ON CONFLICT(key) DO UPDATE SET value = CAST(CAST(value AS INTEGER) + 1 AS TEXT)", connection, transaction);
		command.ExecuteNonQuery();
	}

	private static string EncodeExtra(IList<KeyValuePair<string, string>> extra)
	{
		if (extra == null || extra.Count == 0)
		{
			return "";
		}
		return string.Join(RecordSeparator.ToString(), extra.Select(item => Strip(item.Key) + FieldSeparator + Strip(item.Value)));
	}

	private static List<KeyValuePair<string, string>> DecodeExtra(string value)
	{
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		foreach (string part in (value ?? "").Split(new[] { RecordSeparator }, StringSplitOptions.RemoveEmptyEntries))
		{
			int split = part.IndexOf(FieldSeparator);
			list.Add(split < 0 ? new KeyValuePair<string, string>(part, "") : new KeyValuePair<string, string>(part.Substring(0, split), part.Substring(split + 1)));
		}
		return list;
	}

	private static string Strip(string value)
	{
		return (value ?? "").Replace(FieldSeparator, ' ').Replace(RecordSeparator, ' ');
	}

	private static ImportPlanRow Copy(ImportPlanRow row, ImportRowStatus status, string existingName)
	{
		return new ImportPlanRow { E164 = row.E164, Phone = row.Phone, Name = row.Name, Kind = row.Kind, Fields = row.Fields, Status = status, ExistingName = existingName ?? "" };
	}

	private static string Now()
	{
		return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
	}
}
