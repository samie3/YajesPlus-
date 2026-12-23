using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace YajesPlus;

/// <summary>
/// One-time copy of the user's data from the old shared folder (%ProgramData%\YajesPlus, used up to 1.0.21) to the
/// per-user folder (%LocalAppData%\YajesPlus\Data, 1.0.22 and later). Pure file logic with no WinForms or vendor
/// dependency so it can be tested on its own (tools/tests/data-migration). <see cref="AppPaths"/> decides when it may run.
///
/// Rules:
/// - COPY, never move: the old folder is left exactly as it was (backup, and what an older version would read).
/// - Atomic: everything is copied into a temporary sibling folder, checked file by file, the marker is written into it,
///   and only then is it renamed to the final name. A half-copied folder is never used.
/// - Any failure (locked file, disk full, no access) deletes the temporary folder and keeps using the old folder; the
///   next start tries again (at most <see cref="MaxAttempts"/> times, then it stays on the old folder and logs it).
/// - Never runs while something else may write to the data (another Yajes Plus process, an unfinished campaign):
///   the caller passes the reason, and the old folder is used for this start.
/// </summary>
internal static class DataMigration
{
	/// <summary>Written into the new data folder: present = this folder is complete and is the one to use.</summary>
	public const string MarkerName = "yajes-data.txt";

	public const string TempPrefix = ".migrating-";

	public const string FailuresSuffix = ".migration-failures";

	public const int MaxAttempts = 3;

	/// <summary>Tests only (tools/tests/data-migration): called at "copied" and "verified"; throwing simulates a failure there.</summary>
	internal static Action<string> TestHook;

	/// <summary>
	/// Browser cache folders inside WebView2 / Chrome profiles. Chromium rebuilds them by itself; skipping them keeps the
	/// copy small and avoids very long paths. Sign-in data (Cookies, Local Storage, IndexedDB, Session Storage,
	/// Service Worker registrations) is always copied, so WhatsApp stays signed in.
	/// </summary>
	public static readonly string[] CacheFolders = { "Cache", "Code Cache", "GPUCache", "DawnCache", "DawnGraphiteCache", "DawnWebGPUCache", "GrShaderCache", "ShaderCache", "GraphiteDawnCache", "Crashpad" };

	public static DataMigrationResult Resolve(string newRoot, IList<string> legacyRoots, IList<KeyValuePair<string, string>> extraFiles, Func<string> blockReason, string appVersion, Action<string> log)
	{
		log ??= delegate { };
		newRoot = Path.GetFullPath(newRoot);
		string marker = Path.Combine(newRoot, MarkerName);
		if (File.Exists(marker))
		{
			return new DataMigrationResult { Root = newRoot, State = "ready" };
		}
		string legacy = (legacyRoots ?? new string[0]).Where(r => !string.IsNullOrWhiteSpace(r)).Select(Path.GetFullPath).FirstOrDefault(HasContent);
		if (legacy == null)
		{
			// Nothing from an older version: start in the new folder. A loose old file (the auto-reply rules lived
			// directly in %ProgramData%) is still copied in.
			Directory.CreateDirectory(newRoot);
			foreach (KeyValuePair<string, string> extra in extraFiles ?? new KeyValuePair<string, string>[0])
			{
				try
				{
					string target = Path.Combine(newRoot, extra.Value);
					if (File.Exists(extra.Key) && !File.Exists(target))
					{
						File.Copy(extra.Key, target, overwrite: false);
						log("Copied " + extra.Key + " to " + target);
					}
				}
				catch (Exception ex)
				{
					log("Could not copy " + extra.Key + ": " + ex.Message);
				}
			}
			WriteMarker(marker, "fresh", "", 0, 0, appVersion);
			log("No data folder from an older version; using " + newRoot);
			return new DataMigrationResult { Root = newRoot, State = "fresh" };
		}
		string reason = blockReason?.Invoke();
		if (!string.IsNullOrEmpty(reason))
		{
			log("Copy deferred (" + reason + "); this start keeps using " + legacy);
			return new DataMigrationResult { Root = legacy, UsingLegacy = true, State = "deferred", Source = legacy, Error = reason };
		}
		string failures = newRoot.TrimEnd(Path.DirectorySeparatorChar) + FailuresSuffix;
		int attempts = ReadAttempts(failures);
		if (attempts >= MaxAttempts)
		{
			log("Copy failed " + attempts + " times before; not trying again automatically. Using " + legacy);
			return new DataMigrationResult { Root = legacy, UsingLegacy = true, State = "gave-up", Source = legacy, Error = "failed " + attempts + " times" };
		}
		string temp = newRoot.TrimEnd(Path.DirectorySeparatorChar) + TempPrefix + Guid.NewGuid().ToString("N").Substring(0, 8);
		DateTime started = DateTime.UtcNow;
		try
		{
			RemoveLeftoverTemps(newRoot, log);
			CopyStats stats = new CopyStats();
			Directory.CreateDirectory(Long(temp));
			CopyTree(legacy, temp, stats);
			foreach (KeyValuePair<string, string> extra in extraFiles ?? new KeyValuePair<string, string>[0])
			{
				string target = Path.Combine(temp, extra.Value);
				if (File.Exists(extra.Key) && !File.Exists(Long(target)))
				{
					File.Copy(Long(extra.Key), Long(target), overwrite: false);
					stats.Files++;
					stats.Bytes += new FileInfo(Long(target)).Length;
					stats.Checks.Add(new KeyValuePair<string, string>(extra.Key, target));
				}
			}
			TestHook?.Invoke("copied");
			Verify(stats);
			TestHook?.Invoke("verified");
			WriteMarker(Path.Combine(temp, MarkerName), "migrated", legacy, stats.Files, stats.Bytes, appVersion);
			if (Directory.Exists(newRoot))
			{
				// A folder without the marker is not ours to trust or to delete: keep it beside, untouched.
				string aside = newRoot.TrimEnd(Path.DirectorySeparatorChar) + ".before-migration-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
				Directory.Move(newRoot, aside);
				log("A data folder without a marker was moved aside to " + aside);
			}
			Directory.Move(temp, newRoot);
			TryDelete(failures);
			log(string.Format(CultureInfo.InvariantCulture, "Copied {0} files ({1:N1} MiB, {2} cache folders skipped) from {3} to {4} in {5:N1} s; the old folder is kept as it was",
				stats.Files, stats.Bytes / 1048576.0, stats.SkippedFolders, legacy, newRoot, (DateTime.UtcNow - started).TotalSeconds));
			return new DataMigrationResult { Root = newRoot, State = "migrated", Source = legacy, Files = stats.Files, Bytes = stats.Bytes };
		}
		catch (Exception ex)
		{
			DeleteTree(temp);
			WriteAttempts(failures, attempts + 1);
			log("Copy failed (attempt " + (attempts + 1) + " of " + MaxAttempts + "), keeping " + legacy + ": " + ex.GetType().Name + ": " + ex.Message);
			return new DataMigrationResult { Root = legacy, UsingLegacy = true, State = "failed", Source = legacy, Error = ex.Message };
		}
	}

	/// <summary>True when the folder exists and holds at least one file somewhere below it.</summary>
	public static bool HasContent(string folder)
	{
		try
		{
			return Directory.Exists(folder) && Directory.EnumerateFiles(Long(folder), "*", SearchOption.AllDirectories).Any();
		}
		catch (Exception)
		{
			// Unreadable (for example locked to another Windows user): treat it as there, so the copy is tried and,
			// if it fails, the app falls back to it exactly as before.
			return Directory.Exists(folder);
		}
	}

	public static bool IsCacheFolder(string name)
	{
		return CacheFolders.Any(c => string.Equals(c, name, StringComparison.OrdinalIgnoreCase));
	}

	internal sealed class CopyStats
	{
		public int Files;

		public long Bytes;

		public int SkippedFolders;

		public readonly List<KeyValuePair<string, string>> Checks = new List<KeyValuePair<string, string>>();
	}

	private static void CopyTree(string source, string target, CopyStats stats)
	{
		Stack<KeyValuePair<string, string>> pending = new Stack<KeyValuePair<string, string>>();
		pending.Push(new KeyValuePair<string, string>(source, target));
		while (pending.Count > 0)
		{
			KeyValuePair<string, string> pair = pending.Pop();
			Directory.CreateDirectory(Long(pair.Value));
			foreach (string file in Directory.GetFiles(Long(pair.Key)))
			{
				string name = Path.GetFileName(file);
				string to = Path.Combine(pair.Value, name);
				File.Copy(file, Long(to), overwrite: false);
				stats.Files++;
				stats.Bytes += new FileInfo(file).Length;
				stats.Checks.Add(new KeyValuePair<string, string>(Path.Combine(pair.Key, name), to));
			}
			foreach (string dir in Directory.GetDirectories(Long(pair.Key)))
			{
				string name = Path.GetFileName(dir);
				FileAttributes attributes = File.GetAttributes(dir);
				if ((attributes & FileAttributes.ReparsePoint) != 0 || IsCacheFolder(name))
				{
					stats.SkippedFolders++;
					continue;
				}
				pending.Push(new KeyValuePair<string, string>(Path.Combine(pair.Key, name), Path.Combine(pair.Value, name)));
			}
		}
	}

	/// <summary>Every copied file must exist with the same size; databases, settings and text files must match byte for byte.</summary>
	private static void Verify(CopyStats stats)
	{
		foreach (KeyValuePair<string, string> check in stats.Checks)
		{
			FileInfo from = new FileInfo(Long(check.Key));
			FileInfo to = new FileInfo(Long(check.Value));
			if (!to.Exists || to.Length != from.Length)
			{
				throw new IOException("Copy check failed for " + check.Key);
			}
			if (NeedsHash(from.Name) && from.Length <= 64L * 1024 * 1024 && !SameHash(from.FullName, to.FullName))
			{
				throw new IOException("Copy check (SHA-256) failed for " + check.Key);
			}
		}
	}

	private static bool NeedsHash(string name)
	{
		string ext = Path.GetExtension(name).ToLowerInvariant();
		return ext == ".db" || ext == ".json" || ext == ".txt" || ext == ".dat" || ext == ".csv" || name.EndsWith("-wal", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-journal", StringComparison.OrdinalIgnoreCase);
	}

	public static bool SameHash(string a, string b)
	{
		using SHA256 sha = SHA256.Create();
		byte[] ha;
		using (FileStream s = new FileStream(a, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		{
			ha = sha.ComputeHash(s);
		}
		byte[] hb;
		using (FileStream s = new FileStream(b, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		{
			hb = sha.ComputeHash(s);
		}
		return ha.SequenceEqual(hb);
	}

	private static void WriteMarker(string path, string state, string source, int files, long bytes, string version)
	{
		StringBuilder text = new StringBuilder();
		text.Append("state=").Append(state).Append("\r\n");
		text.Append("source=").Append(source).Append("\r\n");
		text.Append("files=").Append(files.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		text.Append("bytes=").Append(bytes.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		text.Append("version=").Append(version ?? "").Append("\r\n");
		text.Append("utc=").Append(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)).Append("\r\n");
		text.Append("note=Yajes Plus keeps its data here (per Windows user) since 1.0.22. The old folder, if any, was copied, not moved.\r\n");
		File.WriteAllText(Long(path), text.ToString(), new UTF8Encoding(false));
	}

	/// <summary>Reads one key from the marker file of a data folder (state, source, version ...); empty when missing.</summary>
	public static string ReadMarker(string root, string key)
	{
		try
		{
			string path = Path.Combine(root, MarkerName);
			if (!File.Exists(path))
			{
				return "";
			}
			foreach (string line in File.ReadAllLines(path))
			{
				if (line.StartsWith(key + "=", StringComparison.Ordinal))
				{
					return line.Substring(key.Length + 1);
				}
			}
		}
		catch (Exception)
		{
		}
		return "";
	}

	private static int ReadAttempts(string path)
	{
		try
		{
			return File.Exists(path) && int.TryParse(File.ReadAllText(path).Trim(), out int n) ? n : 0;
		}
		catch (Exception)
		{
			return 0;
		}
	}

	private static void WriteAttempts(string path, int count)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(path, count.ToString(CultureInfo.InvariantCulture));
		}
		catch (Exception)
		{
		}
	}

	private static void RemoveLeftoverTemps(string newRoot, Action<string> log)
	{
		string parent = Path.GetDirectoryName(newRoot.TrimEnd(Path.DirectorySeparatorChar));
		if (parent == null || !Directory.Exists(parent))
		{
			return;
		}
		foreach (string dir in Directory.GetDirectories(parent, Path.GetFileName(newRoot.TrimEnd(Path.DirectorySeparatorChar)) + TempPrefix + "*"))
		{
			DeleteTree(dir);
			log("Removed an unfinished copy " + dir);
		}
	}

	private static void DeleteTree(string folder)
	{
		try
		{
			if (Directory.Exists(Long(folder)))
			{
				foreach (string file in Directory.GetFiles(Long(folder), "*", SearchOption.AllDirectories))
				{
					File.SetAttributes(file, FileAttributes.Normal);
				}
				Directory.Delete(Long(folder), recursive: true);
			}
		}
		catch (Exception)
		{
		}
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

	/// <summary>Windows: the \\?\ form, so profile folders deeper than 260 characters copy too. Elsewhere unchanged.</summary>
	internal static string Long(string path)
	{
		if (Path.DirectorySeparatorChar != '\\' || string.IsNullOrEmpty(path) || path.StartsWith(@"\\?\", StringComparison.Ordinal))
		{
			return path;
		}
		if (path.StartsWith(@"\\", StringComparison.Ordinal))
		{
			return @"\\?\UNC\" + path.Substring(2);
		}
		return path.Length >= 2 && path[1] == ':' ? @"\\?\" + path : path;
	}
}

internal sealed class DataMigrationResult
{
	/// <summary>The folder to use for this start.</summary>
	public string Root;

	/// <summary>True when <see cref="Root"/> is the old shared folder (copy deferred or failed).</summary>
	public bool UsingLegacy;

	/// <summary>ready (copied before), fresh (no old data), migrated (copied now), deferred, failed, gave-up.</summary>
	public string State;

	public string Source;

	public int Files;

	public long Bytes;

	public string Error;
}
