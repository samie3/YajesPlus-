using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus.GoogleMaps;

internal static class MapsCommandLine
{
	public static bool Handles(string[] args)
	{
		return args != null && args.Length > 0 && args[0].StartsWith("--maps-", StringComparison.OrdinalIgnoreCase);
	}

	public static int Run(string[] args)
	{
		try
		{
			if (string.Equals(args[0], "--maps-engine-install", StringComparison.OrdinalIgnoreCase))
			{
				// Downloading the engine needs no license: it is the same public file for everyone and runs nothing.
				return InstallEngine(args.Length > 1 ? args[1] : string.Empty);
			}
			if (!IsActivated())
			{
				MapsLog.Write("cli", "The application is not activated. Google Maps automation did not start.");
				return 2;
			}
			string argument = args.Length > 1 ? args[1] : string.Empty;
			switch (args[0].ToLowerInvariant())
			{
			case "--maps-daily":
				return MapsDailyRunner.RunScheduled();
			case "--maps-stats":
				return WriteStats(argument);
			case "--maps-job-file":
				return ImportJobs(argument);
			case "--maps-job-delete":
				return DeleteJob(argument);
			case "--maps-schedule":
				return SetSchedule(argument);
			default:
				return 64;
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("cli", ex.ToString());
			return 1;
		}
	}

	private static bool IsActivated()
	{
		try
		{
			if (TrialClock.Active)
			{
				// 1.0.30: the free 3-day trial has every feature (the app starts this helper during the trial too).
				return true;
			}
			Task<Dictionary<object, object>> check = Task.Run(() => LicenseControl.CheckLicenseFile());
			return check.Wait(TimeSpan.FromSeconds(20)) && LicenseGate.IsValid(check.Result);
		}
		catch (Exception)
		{
			return false;
		}
	}

	/// <summary>
	/// Prepares the Google Maps engine without the UI (CI and support). Writes { ok, source, folder, executable,
	/// browsers, driver, error } as JSON to resultPath when given. Exit code 0 when the engine is ready.
	/// </summary>
	private static int InstallEngine(string resultPath)
	{
		int lastPercent = -10;
		MapsEngineResult result = MapsEngineSetup.EnsureReady(step =>
		{
			if (step.Phase != "download" || step.Percent >= lastPercent + 10 || step.Percent == 100)
			{
				if (step.Phase == "download")
				{
					lastPercent = step.Percent;
				}
				MapsLog.Write("engine-install", step.Phase + " " + step.Percent.ToString(CultureInfo.InvariantCulture) + "%");
			}
		}, null);
		MapsLog.Write("engine-install", result.Ok ? "ready (" + result.Source + "): " + MapsEngine.EngineFolder : "failed: " + result.Error);
		if (!string.IsNullOrWhiteSpace(resultPath))
		{
			object report = new
			{
				ok = result.Ok,
				source = result.Source,
				id = MapsEngineInfo.Id,
				folder = MapsEngine.EngineFolder,
				executable = MapsEngine.ExecutablePath,
				browsers = MapsEngine.BrowsersPath,
				driver = MapsEngine.DriverPath,
				error = result.Error
			};
			File.WriteAllText(resultPath, JsonConvert.SerializeObject(report, Formatting.Indented), new UTF8Encoding(false));
		}
		return result.Ok ? 0 : 1;
	}

	private static int WriteStats(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return 64;
		}
		MapsStore store = new MapsStore();
		MapsStats stats = store.GetStats();
		object report = new
		{
			places = stats.Places,
			jobs = stats.Jobs,
			runs = stats.Runs,
			logicalDuplicates = stats.LogicalDuplicates,
			lastSeen = stats.LastSeen,
			jobList = store.ListJobs().Select(job => new
			{
				job.Id,
				job.Name,
				job.Status,
				job.Daily,
				job.LastFound,
				job.LastNew,
				job.LastUpdated,
				job.LastUnchanged,
				job.LastError
			}).ToList()
		};
		File.WriteAllText(path, JsonConvert.SerializeObject(report, Formatting.Indented), new UTF8Encoding(false));
		return 0;
	}

	private static int ImportJobs(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			return 64;
		}
		JToken root = JToken.Parse(File.ReadAllText(path, Encoding.UTF8));
		List<JObject> items = root is JArray array
			? array.OfType<JObject>().ToList()
			: new List<JObject> { (JObject)root };
		MapsStore store = new MapsStore();
		foreach (JObject item in items)
		{
			string id = item.Value<string>("id") ?? "";
			MapsJob existing = id.Length > 0 ? store.GetJob(id) : null;
			store.SaveJob(MapsJobRules.FromPayload(item, existing));
		}
		return 0;
	}

	private static int DeleteJob(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return 64;
		}
		new MapsStore().DeleteJob(id);
		return 0;
	}

	private static int SetSchedule(string value)
	{
		MapsStore store = new MapsStore();
		if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
		{
			MapsSchedule.Apply(store, false, TimeSpan.Zero);
			return 0;
		}
		TimeSpan time;
		if (!TimeSpan.TryParseExact(value, @"hh\:mm", CultureInfo.InvariantCulture, out time))
		{
			return 64;
		}
		MapsSchedule.Apply(store, true, time);
		return 0;
	}
}

internal static class MapsDailyRunner
{
	private const string LockFileName = "maps-daily.lock";

	public static bool IsRunning()
	{
		try
		{
			using (new FileStream(LockPath(), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
			{
			}
			return false;
		}
		catch (IOException)
		{
			return true;
		}
	}

	public static int RunScheduled()
	{
		FileStream guard;
		try
		{
			guard = new FileStream(LockPath(), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
		}
		catch (IOException)
		{
			MapsLog.Write("daily", "Skipped: a daily run is already in progress.");
			return 3;
		}

		using (guard)
		{
			List<MapsJob> jobs = new MapsStore().ListJobs().Where(job => job.Daily).ToList();
			if (jobs.Count == 0)
			{
				MapsLog.Write("daily", "No daily jobs are configured.");
				return 0;
			}
			if (!MapsEngine.IsInstalled)
			{
				MapsLog.Write("daily", "Preparing the Google Maps engine (first use).");
				MapsEngineResult engine = MapsEngineSetup.EnsureReady(null, null);
				if (!engine.Ok)
				{
					MapsLog.Write("daily", "Skipped: the Google Maps engine is not ready. " + engine.Error);
					return 4;
				}
			}
			MapsLog.Write("daily", "Started " + jobs.Count.ToString(CultureInfo.InvariantCulture) + " daily job(s).");
			int failures = 0;
			foreach (MapsJob job in jobs)
			{
				try
				{
					MapsRunOutcome outcome = MapsJobRunner.Execute(job, "daily", false, new MapsRunControl(), null);
					if (outcome.Status != "done")
					{
						failures++;
					}
					else
					{
						// 1.0.26: a search with "Add new leads automatically" puts its new leads into the contacts store.
						try
						{
							MapsAutoSync.AfterRun(job);
						}
						catch (Exception ex)
						{
							MapsLog.Write("daily", job.Name + " auto-add failed: " + ex.Message);
						}
					}
				}
				catch (Exception ex)
				{
					failures++;
					MapsLog.Write("daily", job.Name + " failed: " + ex.Message);
				}
			}
			MapsLog.Write("daily", "Finished with " + failures.ToString(CultureInfo.InvariantCulture) + " failure(s).");
			return failures == 0 ? 0 : 1;
		}
	}

	private static string LockPath()
	{
		return Path.Combine(Config.GetSysFolderPath(), LockFileName);
	}
}
