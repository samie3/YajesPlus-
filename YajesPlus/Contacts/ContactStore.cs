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

/// <summary>SQLite store at %LOCALAPPDATA%\YajesPlus\Data\SysFiles\contacts.db.</summary>
public sealed class ContactStore
{
	private static readonly string[] Schema =
	{
		"CREATE TABLE IF NOT EXISTS contacts (e164 TEXT PRIMARY KEY, name TEXT NOT NULL DEFAULT '', category TEXT NOT NULL DEFAULT '', address TEXT NOT NULL DEFAULT '', city TEXT NOT NULL DEFAULT '', website TEXT NOT NULL DEFAULT '', email TEXT NOT NULL DEFAULT '', rating TEXT NOT NULL DEFAULT '', reviews TEXT NOT NULL DEFAULT '', place_id TEXT NOT NULL DEFAULT '', link TEXT NOT NULL DEFAULT '', latitude TEXT NOT NULL DEFAULT '', longitude TEXT NOT NULL DEFAULT '', source TEXT NOT NULL DEFAULT '', first_import INTEGER NOT NULL DEFAULT 0, last_import INTEGER NOT NULL DEFAULT 0, opt_out INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL DEFAULT '', updated_at TEXT NOT NULL DEFAULT '')",
		"CREATE INDEX IF NOT EXISTS contacts_place ON contacts (place_id)",
		"CREATE TABLE IF NOT EXISTS imports (id INTEGER PRIMARY KEY AUTOINCREMENT, source TEXT NOT NULL, label TEXT NOT NULL DEFAULT '', source_ref TEXT NOT NULL DEFAULT '', at TEXT NOT NULL, total INTEGER NOT NULL DEFAULT 0, added INTEGER NOT NULL DEFAULT 0, updated INTEGER NOT NULL DEFAULT 0, unchanged INTEGER NOT NULL DEFAULT 0, conflicts_kept INTEGER NOT NULL DEFAULT 0, invalid INTEGER NOT NULL DEFAULT 0, duplicates INTEGER NOT NULL DEFAULT 0, list_name TEXT NOT NULL DEFAULT '')"
	};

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
		foreach (string sql in Schema)
		{
			using SQLiteCommand command = new SQLiteCommand(sql, connection);
			command.ExecuteNonQuery();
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
		using SQLiteCommand command = new SQLiteCommand("SELECT COUNT(*) FROM contacts", connection);
		return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
	}

	/// <summary>Every saved number with its name (E.164 -> name).</summary>
	public Dictionary<string, string> Names()
	{
		Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT e164, name FROM contacts", connection);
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
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("SELECT opt_out FROM contacts WHERE e164 = @e", connection);
		command.Parameters.AddWithValue("@e", e164 ?? "");
		object value = command.ExecuteScalar();
		return value != null && value != DBNull.Value && Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0;
	}

	public void SetOptOut(string e164, bool optOut)
	{
		using SQLiteConnection connection = Open();
		using SQLiteCommand command = new SQLiteCommand("UPDATE contacts SET opt_out = @o, updated_at = @now WHERE e164 = @e", connection);
		command.Parameters.AddWithValue("@o", optOut ? 1 : 0);
		command.Parameters.AddWithValue("@now", Now());
		command.Parameters.AddWithValue("@e", e164 ?? "");
		command.ExecuteNonQuery();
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
	public ContactImportResult Commit(ImportPlan plan, IReadOnlyDictionary<string, ConflictChoice> choices, string source, string label, string sourceRef, string listName = "", Action<int, int> progress = null)
	{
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
		using SQLiteCommand insert = new SQLiteCommand("INSERT INTO contacts (e164, name, category, address, city, website, email, rating, reviews, place_id, link, latitude, longitude, source, first_import, last_import, created_at, updated_at) VALUES (@e, @n, @category, @address, @city, @website, @email, @rating, @reviews, @place, @link, @lat, @lng, @s, @id, @id, @now, @now)", connection, transaction);
		// Fields fill in what is empty and refresh what Maps owns (rating, reviews, link); a name changes only by choice.
		using SQLiteCommand update = new SQLiteCommand("UPDATE contacts SET name = @n, category = CASE WHEN @category <> '' THEN @category ELSE category END, address = CASE WHEN @address <> '' THEN @address ELSE address END, city = CASE WHEN city = '' THEN @city ELSE city END, website = CASE WHEN website = '' THEN @website ELSE website END, email = CASE WHEN email = '' THEN @email ELSE email END, rating = CASE WHEN @rating <> '' THEN @rating ELSE rating END, reviews = CASE WHEN @reviews <> '' THEN @reviews ELSE reviews END, place_id = CASE WHEN place_id = '' THEN @place ELSE place_id END, link = CASE WHEN @link <> '' THEN @link ELSE link END, latitude = CASE WHEN latitude = '' THEN @lat ELSE latitude END, longitude = CASE WHEN longitude = '' THEN @lng ELSE longitude END, last_import = @id, updated_at = @now WHERE e164 = @e", connection, transaction);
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

	private static ImportPlanRow Copy(ImportPlanRow row, ImportRowStatus status, string existingName)
	{
		return new ImportPlanRow { E164 = row.E164, Phone = row.Phone, Name = row.Name, Kind = row.Kind, Fields = row.Fields, Status = status, ExistingName = existingName ?? "" };
	}

	private static string Now()
	{
		return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
	}
}
