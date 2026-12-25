using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YajesPlus.Backup;

// 1.0.28: backup and restore of the user's data in one file (Settings > Advanced). The file is a zip with a
// manifest.json (app, format, version, time, and the size + SHA-256 of every file) and the files themselves:
// contacts.db (contacts, opt-out list and its log; copied with SQLite's online backup so a busy database is still
// consistent), the lists, templates, saved numbers, opt-out settings, Safety Center, auto-reply and app settings, the
// block list. WhatsApp sessions, licence, Google sign-in and AI keys are never in it.
// Restore checks everything before it touches anything (allowed names only, sizes, hashes, JSON parses, SQLite
// integrity), then makes a backup of the current data, then puts the files back (atomic per file; contacts.db through
// SQLite's backup API so the live database and its WAL stay consistent). Unit tested in tools/tests/backup.

public enum BackupKind
{
	Text,
	Json,
	Sqlite
}

/// <summary>One file the backup can hold: its name in the backup and where it lives on this PC.</summary>
public sealed class BackupItem
{
	public BackupItem(string name, string path, BackupKind kind)
	{
		Name = name;
		Path = path;
		Kind = kind;
	}

	public string Name { get; }

	public string Path { get; }

	public BackupKind Kind { get; }
}

public sealed class BackupManifestEntry
{
	public string Name { get; set; } = "";

	public long Size { get; set; }

	public string Sha256 { get; set; } = "";
}

public sealed class BackupManifest
{
	public const string AppName = "Yajes Plus";

	public const int CurrentFormat = 1;

	public string App { get; set; } = AppName;

	public int Format { get; set; } = CurrentFormat;

	public string AppVersion { get; set; } = "";

	/// <summary>UTC, ISO 8601.</summary>
	public string CreatedUtc { get; set; } = "";

	public List<BackupManifestEntry> Entries { get; set; } = new List<BackupManifestEntry>();
}

/// <summary>What a backup file holds, or why it can't be restored (Error is a code: missing, too-big, not-a-backup,
/// no-manifest, bad-manifest, other-app, newer-format, empty, unknown-file, duplicate, missing-file, changed,
/// bad-json, bad-database).</summary>
public sealed class BackupCheck
{
	public bool Ok => Error.Length == 0;

	public string Error { get; set; } = "";

	/// <summary>The file the error is about, when there is one.</summary>
	public string Detail { get; set; } = "";

	public BackupManifest Manifest { get; set; }
}

public sealed class BackupException : Exception
{
	public BackupException(string code, string detail = "")
		: base(code + (string.IsNullOrEmpty(detail) ? "" : ": " + detail))
	{
		Code = code;
		Detail = detail ?? "";
	}

	public string Code { get; }

	public string Detail { get; }
}

public static class BackupArchive
{
	public const string Extension = ".yajesbackup";

	public const string ManifestName = "manifest.json";

	/// <summary>Largest backup file restore accepts (a 50k-contact contacts.db is a few MB).</summary>
	public const long MaxFileBytes = 1L << 31;

	/// <summary>Writes a backup of the items that exist to <paramref name="zipPath"/> (missing files are left out).
	/// The file appears only when complete.</summary>
	public static BackupManifest Create(string zipPath, IEnumerable<BackupItem> items, string appVersion)
	{
		string folder = Path.GetDirectoryName(Path.GetFullPath(zipPath));
		if (!string.IsNullOrEmpty(folder))
		{
			Directory.CreateDirectory(folder);
		}
		string partial = zipPath + ".partial-" + Guid.NewGuid().ToString("N").Substring(0, 8);
		BackupManifest manifest = new BackupManifest
		{
			AppVersion = appVersion ?? "",
			CreatedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)
		};
		try
		{
			using (FileStream stream = new FileStream(partial, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
			using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create))
			{
				foreach (BackupItem item in Distinct(items))
				{
					byte[] data = ReadItem(item);
					if (data == null)
					{
						continue;
					}
					ZipArchiveEntry entry = zip.CreateEntry(item.Name, CompressionLevel.Optimal);
					using (Stream output = entry.Open())
					{
						output.Write(data, 0, data.Length);
					}
					manifest.Entries.Add(new BackupManifestEntry { Name = item.Name, Size = data.LongLength, Sha256 = Sha256(data) });
				}
				ZipArchiveEntry manifestEntry = zip.CreateEntry(ManifestName, CompressionLevel.Optimal);
				using (StreamWriter writer = new StreamWriter(manifestEntry.Open(), new UTF8Encoding(false)))
				{
					writer.Write(JsonConvert.SerializeObject(manifest, Formatting.Indented));
				}
			}
			if (File.Exists(zipPath))
			{
				File.Delete(zipPath);
			}
			File.Move(partial, zipPath);
			return manifest;
		}
		finally
		{
			TryDelete(partial);
		}
	}

	/// <summary>Checks a backup file without changing anything.</summary>
	public static BackupCheck Inspect(string zipPath, IEnumerable<BackupItem> allowed)
	{
		try
		{
			return new BackupCheck { Manifest = ReadChecked(zipPath, allowed, null) };
		}
		catch (BackupException error)
		{
			return new BackupCheck { Error = error.Code, Detail = error.Detail };
		}
	}

	/// <summary>Restores a checked backup: first a backup of the current data to <paramref name="safetyBackupPath"/>,
	/// then every file of the backup. Files the backup does not have are left as they are. Returns the names restored.
	/// Throws <see cref="BackupException"/> before anything is changed when the file is not a good backup.</summary>
	public static List<string> Restore(string zipPath, IEnumerable<BackupItem> items, string safetyBackupPath, string appVersion)
	{
		List<BackupItem> list = Distinct(items).ToList();
		string work = Path.Combine(Path.GetTempPath(), "yajes-restore-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(work);
		try
		{
			Dictionary<string, string> extracted = new Dictionary<string, string>(StringComparer.Ordinal);
			BackupManifest manifest = ReadChecked(zipPath, list, work, extracted);
			if (!string.IsNullOrEmpty(safetyBackupPath))
			{
				Create(safetyBackupPath, list, appVersion);
			}
			List<string> restored = new List<string>();
			foreach (BackupManifestEntry entry in manifest.Entries)
			{
				BackupItem item = list.First(candidate => candidate.Name == entry.Name);
				string source = extracted[entry.Name];
				string target = item.Path;
				string folder = Path.GetDirectoryName(Path.GetFullPath(target));
				if (!string.IsNullOrEmpty(folder))
				{
					Directory.CreateDirectory(folder);
				}
				if (item.Kind == BackupKind.Sqlite)
				{
					CopyDatabase(source, target);
				}
				else
				{
					string temp = target + ".restore-" + Guid.NewGuid().ToString("N").Substring(0, 8);
					File.Copy(source, temp, true);
					if (File.Exists(target))
					{
						File.Replace(temp, target, null);
					}
					else
					{
						File.Move(temp, target);
					}
				}
				restored.Add(entry.Name);
			}
			return restored;
		}
		finally
		{
			try
			{
				Directory.Delete(work, true);
			}
			catch (Exception)
			{
			}
		}
	}

	private static BackupManifest ReadChecked(string zipPath, IEnumerable<BackupItem> allowed, string extractTo, Dictionary<string, string> extracted = null)
	{
		if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
		{
			throw new BackupException("missing");
		}
		if (new FileInfo(zipPath).Length > MaxFileBytes)
		{
			throw new BackupException("too-big");
		}
		Dictionary<string, BackupItem> byName = Distinct(allowed).ToDictionary(item => item.Name, StringComparer.Ordinal);
		string scratch = extractTo;
		bool ownScratch = false;
		if (scratch == null)
		{
			scratch = Path.Combine(Path.GetTempPath(), "yajes-check-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(scratch);
			ownScratch = true;
		}
		try
		{
			ZipArchive zip;
			FileStream stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read);
			try
			{
				zip = new ZipArchive(stream, ZipArchiveMode.Read);
			}
			catch (InvalidDataException)
			{
				stream.Dispose();
				throw new BackupException("not-a-backup");
			}
			using (stream)
			using (zip)
			{
				ZipArchiveEntry manifestEntry = zip.GetEntry(ManifestName);
				if (manifestEntry == null)
				{
					throw new BackupException("no-manifest");
				}
				BackupManifest manifest;
				try
				{
					using StreamReader reader = new StreamReader(manifestEntry.Open(), Encoding.UTF8);
					manifest = JsonConvert.DeserializeObject<BackupManifest>(reader.ReadToEnd());
				}
				catch (Exception)
				{
					throw new BackupException("bad-manifest");
				}
				if (manifest == null || manifest.Entries == null)
				{
					throw new BackupException("bad-manifest");
				}
				if (!string.Equals(manifest.App, BackupManifest.AppName, StringComparison.Ordinal))
				{
					throw new BackupException("other-app");
				}
				if (manifest.Format < 1 || manifest.Format > BackupManifest.CurrentFormat)
				{
					throw new BackupException("newer-format");
				}
				if (manifest.Entries.Count == 0)
				{
					throw new BackupException("empty");
				}
				HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
				foreach (BackupManifestEntry entry in manifest.Entries)
				{
					string name = entry?.Name ?? "";
					if (!byName.TryGetValue(name, out BackupItem item))
					{
						throw new BackupException("unknown-file", name);
					}
					if (!seen.Add(name))
					{
						throw new BackupException("duplicate", name);
					}
					ZipArchiveEntry zipEntry = zip.GetEntry(name);
					if (zipEntry == null)
					{
						throw new BackupException("missing-file", name);
					}
					if (zipEntry.Length != entry.Size || entry.Size > MaxFileBytes)
					{
						throw new BackupException("changed", name);
					}
					string local = Path.Combine(scratch, "f" + seen.Count.ToString(CultureInfo.InvariantCulture) + (item.Kind == BackupKind.Sqlite ? ".db" : ".dat"));
					using (Stream input = zipEntry.Open())
					using (FileStream output = new FileStream(local, FileMode.Create, FileAccess.Write, FileShare.None))
					{
						input.CopyTo(output);
					}
					byte[] data = File.ReadAllBytes(local);
					if (data.LongLength != entry.Size || !string.Equals(Sha256(data), entry.Sha256 ?? "", StringComparison.OrdinalIgnoreCase))
					{
						throw new BackupException("changed", name);
					}
					if (item.Kind == BackupKind.Json && !IsJson(data))
					{
						throw new BackupException("bad-json", name);
					}
					if (item.Kind == BackupKind.Sqlite && !IsGoodDatabase(local))
					{
						throw new BackupException("bad-database", name);
					}
					if (extracted != null)
					{
						extracted[name] = local;
					}
				}
				return manifest;
			}
		}
		finally
		{
			if (ownScratch)
			{
				try
				{
					Directory.Delete(scratch, true);
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private static IEnumerable<BackupItem> Distinct(IEnumerable<BackupItem> items)
	{
		HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
		foreach (BackupItem item in items ?? Enumerable.Empty<BackupItem>())
		{
			if (item == null || string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Path) || item.Name == ManifestName
				|| item.Name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || item.Name.Contains("..") || !names.Add(item.Name))
			{
				continue;
			}
			yield return item;
		}
	}

	private static byte[] ReadItem(BackupItem item)
	{
		if (!File.Exists(item.Path))
		{
			return null;
		}
		if (item.Kind != BackupKind.Sqlite)
		{
			using FileStream stream = new FileStream(item.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			using MemoryStream copy = new MemoryStream();
			stream.CopyTo(copy);
			return copy.ToArray();
		}
		string snapshot = Path.Combine(Path.GetTempPath(), "yajes-backup-" + Guid.NewGuid().ToString("N") + ".db");
		try
		{
			using (SQLiteConnection source = OpenDatabase(item.Path, readOnly: false))
			using (SQLiteConnection target = OpenDatabase(snapshot, readOnly: false))
			{
				source.BackupDatabase(target, "main", "main", -1, null, 100);
				using SQLiteCommand journal = new SQLiteCommand("PRAGMA journal_mode=DELETE", target);
				journal.ExecuteScalar();
			}
			return File.ReadAllBytes(snapshot);
		}
		finally
		{
			TryDelete(snapshot);
			TryDelete(snapshot + "-wal");
			TryDelete(snapshot + "-shm");
			TryDelete(snapshot + "-journal");
		}
	}

	/// <summary>Replaces the live database's content with the backup's in one step (SQLite online backup), so a WAL
	/// file or another open connection never sees half a database.</summary>
	private static void CopyDatabase(string source, string target)
	{
		using SQLiteConnection from = OpenDatabase(source, readOnly: true);
		using SQLiteConnection to = OpenDatabase(target, readOnly: false);
		using (SQLiteCommand busy = new SQLiteCommand("PRAGMA busy_timeout = 5000", to))
		{
			busy.ExecuteNonQuery();
		}
		from.BackupDatabase(to, "main", "main", -1, null, 100);
	}

	private static SQLiteConnection OpenDatabase(string path, bool readOnly)
	{
		SQLiteConnection connection = new SQLiteConnection("Data Source=" + path + ";Version=3;Pooling=False;" + (readOnly ? "Read Only=True;" : ""));
		connection.Open();
		return connection;
	}

	private static bool IsGoodDatabase(string path)
	{
		try
		{
			using SQLiteConnection connection = OpenDatabase(path, readOnly: true);
			using SQLiteCommand check = new SQLiteCommand("PRAGMA integrity_check", connection);
			if (!string.Equals(Convert.ToString(check.ExecuteScalar(), CultureInfo.InvariantCulture), "ok", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			using SQLiteCommand tables = new SQLiteCommand("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table'", connection);
			return Convert.ToInt32(tables.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool IsJson(byte[] data)
	{
		try
		{
			string text = new UTF8Encoding(false).GetString(data).TrimStart('\uFEFF');
			JToken.Parse(text);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static string Sha256(byte[] data)
	{
		using SHA256 sha = SHA256.Create();
		return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
	}

	private static void TryDelete(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception)
		{
		}
	}
}
