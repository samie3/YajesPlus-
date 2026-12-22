using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus.GoogleMaps;

internal sealed class MapsRunControl
{
	private readonly object gate = new object();
	private Process process;
	private string stopReason;

	public string StopReason
	{
		get
		{
			lock (gate)
			{
				return stopReason;
			}
		}
	}

	public void Attach(Process value)
	{
		lock (gate)
		{
			process = value;
		}
	}

	public void Stop(string reason)
	{
		Process current;
		lock (gate)
		{
			if (stopReason == null)
			{
				stopReason = reason;
			}
			current = process;
		}
		MapsEngine.KillProcessTree(current);
	}
}

internal static class MapsEngine
{
	private static readonly TimeSpan RunTimeout = TimeSpan.FromHours(3);
	private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

	public static string Version
	{
		get { return MapsEngineSetup.Version; }
	}

	public static string EngineFolder
	{
		get { return MapsEngineSetup.InstallFolder; }
	}

	public static string ExecutablePath
	{
		get { return Path.Combine(EngineFolder, "google-maps-scraper.exe"); }
	}

	public static string BrowsersPath
	{
		get { return Path.Combine(EngineFolder, "ms-playwright"); }
	}

	public static string DriverPath
	{
		get { return Path.Combine(EngineFolder, "ms-playwright-go"); }
	}

	/// <summary>The engine is on this PC and can run now (see <see cref="MapsEngineSetup"/> for the one-time download).</summary>
	public static bool IsInstalled
	{
		get { return MapsEngineSetup.IsReady; }
	}

	public static MapsRunOutcome Run(MapsJob job, string workFolder, string resultsPath, bool resume, string runId, MapsStore store, MapsRunControl control, Action<MapsRunSnapshot> progress)
	{
		MapsRunOutcome outcome = new MapsRunOutcome { ResultsFile = resultsPath };
		if (!IsInstalled)
		{
			outcome.Status = "failed";
			outcome.Error = MapsEngineSetup.MissingText();
			return outcome;
		}

		Directory.CreateDirectory(workFolder);
		string queriesPath = Path.Combine(workFolder, "queries-" + job.Id + ".txt");
		File.WriteAllLines(queriesPath, job.Queries, new UTF8Encoding(false));
		bool canResume = resume && File.Exists(resultsPath);
		if (canResume)
		{
			TrimIncompleteTail(resultsPath);
		}

		ProcessStartInfo startInfo = new ProcessStartInfo
		{
			FileName = ExecutablePath,
			Arguments = BuildArguments(job, queriesPath, resultsPath, canResume),
			WorkingDirectory = workFolder,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};
		startInfo.EnvironmentVariables["PLAYWRIGHT_BROWSERS_PATH"] = BrowsersPath;
		startInfo.EnvironmentVariables["SCRAPEMATE_SKIP_PLAYWRIGHT_BROWSER_INSTALL"] = "1";
		startInfo.EnvironmentVariables["PLAYWRIGHT_DRIVER_PATH"] = DriverPath;

		ResultsTail tail = new ResultsTail(resultsPath, canResume);
		using (Process process = new Process { StartInfo = startInfo })
		{
			process.OutputDataReceived += (sender, args) => MapsLog.Write("engine", args.Data);
			process.ErrorDataReceived += (sender, args) => MapsLog.Write("engine", args.Data);
			try
			{
				process.Start();
			}
			catch (Exception ex)
			{
				outcome.Status = "failed";
				outcome.Error = MapsJobRules.Text("Google Maps search could not start: ", "تعذر بدء بحث Google Maps: ") + ex.Message;
				return outcome;
			}
			control.Attach(process);
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();

			DateTime deadline = DateTime.UtcNow.Add(RunTimeout);
			bool killed = false;
			try
			{
				while (!process.WaitForExit((int)PollInterval.TotalMilliseconds))
				{
					if (control.StopReason == null && DateTime.UtcNow > deadline)
					{
						control.Stop("timeout");
					}
					if (!killed && control.StopReason != null)
					{
						KillProcessTree(process);
						killed = true;
					}
					IngestNew(tail, store, job, runId, outcome, progress);
				}
			}
			finally
			{
				if (!process.HasExited)
				{
					KillProcessTree(process);
				}
			}
			process.WaitForExit();
			IngestNew(tail, store, job, runId, outcome, progress);
			outcome.ExitCode = process.ExitCode;
		}

		string reason = control.StopReason;
		if (reason == "pause")
		{
			outcome.Status = "paused";
		}
		else if (reason == "cancel")
		{
			outcome.Status = "cancelled";
		}
		else if (reason == "timeout")
		{
			outcome.Status = "failed";
			outcome.Error = MapsJobRules.Text("The run stopped after " + RunTimeout.TotalHours.ToString("0", CultureInfo.InvariantCulture) + " hours.", "توقف التشغيل بعد " + RunTimeout.TotalHours.ToString("0", CultureInfo.InvariantCulture) + " ساعات.");
		}
		else if (outcome.ExitCode == 0)
		{
			outcome.Status = "done";
		}
		else
		{
			outcome.Status = "failed";
			outcome.Error = MapsJobRules.Text("The search stopped unexpectedly (code " + outcome.ExitCode.ToString(CultureInfo.InvariantCulture) + "). Resume to continue from the saved progress.", "توقف البحث بشكل غير متوقع (الرمز " + outcome.ExitCode.ToString(CultureInfo.InvariantCulture) + "). استأنف للمتابعة من التقدم المحفوظ.");
		}
		return outcome;
	}

	internal static void KillProcessTree(Process process)
	{
		if (process == null)
		{
			return;
		}
		try
		{
			if (process.HasExited)
			{
				return;
			}
			ProcessStartInfo info = new ProcessStartInfo("taskkill.exe", "/PID " + process.Id.ToString(CultureInfo.InvariantCulture) + " /T /F")
			{
				UseShellExecute = false,
				CreateNoWindow = true
			};
			using (Process killer = Process.Start(info))
			{
				if (killer != null)
				{
					killer.WaitForExit(20000);
				}
			}
		}
		catch (Exception ex)
		{
			MapsLog.Write("engine", "Could not stop the engine process: " + ex.Message);
		}
	}

	private static string BuildArguments(MapsJob job, string queriesPath, string resultsPath, bool resume)
	{
		StringBuilder builder = new StringBuilder();
		builder.Append("-input ").Append(Quote(queriesPath));
		builder.Append(" -results ").Append(Quote(resultsPath));
		builder.Append(" -json");
		builder.Append(" -depth ").Append(job.Depth.ToString(CultureInfo.InvariantCulture));
		builder.Append(" -lang ").Append(job.Lang == "ar" ? "ar" : "en");
		builder.Append(" -c 1");
		if (job.Email)
		{
			builder.Append(" -email");
		}
		// feat/maps (1.1.0): a whole-city grid run searches from one tile centre at a time.
		if (!string.IsNullOrEmpty(job.GeoCoordinates) && job.Zoom >= 1 && job.Zoom <= 21)
		{
			builder.Append(" -geo ").Append(Quote(job.GeoCoordinates));
			builder.Append(" -zoom ").Append(job.Zoom.ToString(CultureInfo.InvariantCulture));
		}
		if (resume)
		{
			builder.Append(" -resume");
		}
		return builder.ToString();
	}

	private static string Quote(string value)
	{
		return "\"" + value.Replace("\"", string.Empty) + "\"";
	}

	private static void TrimIncompleteTail(string path)
	{
		using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			long length = stream.Length;
			if (length == 0)
			{
				return;
			}
			long position = length - 1;
			byte[] single = new byte[1];
			while (position >= 0)
			{
				stream.Seek(position, SeekOrigin.Begin);
				stream.Read(single, 0, 1);
				if (single[0] == (byte)'\n')
				{
					break;
				}
				position--;
			}
			long keep = position + 1;
			if (keep < length)
			{
				stream.SetLength(keep);
			}
		}
	}

	private static void IngestNew(ResultsTail tail, MapsStore store, MapsJob job, string runId, MapsRunOutcome outcome, Action<MapsRunSnapshot> progress)
	{
		List<JObject> records = tail.ReadNew();
		if (records.Count == 0)
		{
			return;
		}
		outcome.Add(store.UpsertPlaces(job.Id, runId, records));
		if (progress != null)
		{
			progress(new MapsRunSnapshot
			{
				JobId = job.Id,
				Status = "running",
				Phase = "search",
				Percent = -1,
				Found = outcome.Found,
				Inserted = outcome.Inserted,
				Updated = outcome.Updated,
				Unchanged = outcome.Unchanged,
				Points = LivePoints(records)
			});
		}
	}

	/// <summary>The places just read, with coordinates, for the live map (at most 300 per snapshot).</summary>
	internal static List<MapsLivePoint> LivePoints(List<JObject> records)
	{
		List<MapsLivePoint> points = new List<MapsLivePoint>();
		foreach (JObject record in records)
		{
			if (points.Count >= 300)
			{
				break;
			}
			MapsPlace place = MapsPlace.FromRecord(record);
			double lat;
			double lng;
			if (place == null || !Coordinate(record["latitude"], out lat) || !Coordinate(record["longitude"] ?? record["longtitude"], out lng))
			{
				continue;
			}
			if (Math.Abs(lat) > 90 || Math.Abs(lng) > 180 || (lat == 0 && lng == 0))
			{
				continue;
			}
			points.Add(new MapsLivePoint { Key = place.Key, Title = place.Title, Category = place.Category, Phone = place.Phone, Lat = lat, Lng = lng });
		}
		return points;
	}

	private static bool Coordinate(JToken token, out double value)
	{
		value = 0;
		if (token == null || token.Type == JTokenType.Null)
		{
			return false;
		}
		if (token.Type == JTokenType.Float || token.Type == JTokenType.Integer)
		{
			value = token.Value<double>();
			return true;
		}
		string text = ((string)token ?? "").Trim().Replace(',', '.');
		return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}
}

internal sealed class ResultsTail
{
	private readonly string path;
	private long offset;

	public ResultsTail(string path, bool startAtEnd = false)
	{
		this.path = path;
		if (startAtEnd && File.Exists(path))
		{
			offset = new FileInfo(path).Length;
		}
	}

	public List<JObject> ReadNew()
	{
		List<JObject> records = new List<JObject>();
		if (!File.Exists(path))
		{
			return records;
		}
		using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		{
			if (stream.Length <= offset)
			{
				return records;
			}
			stream.Seek(offset, SeekOrigin.Begin);
			byte[] buffer = new byte[stream.Length - offset];
			int filled = 0;
			while (filled < buffer.Length)
			{
				int read = stream.Read(buffer, filled, buffer.Length - filled);
				if (read <= 0)
				{
					break;
				}
				filled += read;
			}
			int lastNewline = -1;
			for (int index = filled - 1; index >= 0; index--)
			{
				if (buffer[index] == (byte)'\n')
				{
					lastNewline = index;
					break;
				}
			}
			if (lastNewline < 0)
			{
				return records;
			}
			string text = Encoding.UTF8.GetString(buffer, 0, lastNewline + 1);
			offset += lastNewline + 1;
			foreach (string rawLine in text.Split('\n'))
			{
				string line = rawLine.Trim().TrimStart('\uFEFF');
				if (line.Length == 0 || line[0] != '{')
				{
					continue;
				}
				try
				{
					records.Add(JObject.Parse(line));
				}
				catch (Exception ex)
				{
					MapsLog.Write("results", "Skipped a malformed line: " + ex.Message);
				}
			}
		}
		return records;
	}
}

internal static class MapsJobRunner
{
	private const int MaxAttempts = 3;

	public static MapsRunOutcome Execute(MapsJob job, string trigger, bool resume, MapsRunControl control, Action<MapsRunSnapshot> progress)
	{
		MapsStore store = new MapsStore();
		MapsRunOutcome prepared = PrepareEngine(job, store, control, progress);
		if (prepared != null)
		{
			return prepared;
		}
		string runId = Guid.NewGuid().ToString("N");
		string workFolder = Path.Combine(Config.GetSysFolderPath(), "maps-jobs", job.Id);
		string resultsPath = resume && !string.IsNullOrEmpty(job.ResultsFile)
			? job.ResultsFile
			: Path.Combine(workFolder, "results-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".jsonl");
		long runRow = store.StartRun(job.Id, trigger, resultsPath);
		job.Status = "running";
		job.ResultsFile = resultsPath;
		job.LastRunAt = MapsStore.Timestamp();
		job.LastError = string.Empty;
		job.ModifiedAt = job.LastRunAt;
		store.SaveJob(job);
		MapsLog.Write("job", trigger + " run started: " + job.Name);
		if (progress != null)
		{
			progress(new MapsRunSnapshot { JobId = job.Id, Status = "running", Phase = "search", Percent = -1 });
		}

		MapsRunOutcome outcome = null;
		// feat/maps (1.1.0): whole-city grid jobs run tile by tile; every run ends with phone/duplicate clean-up.
		string runStartedAt = MapsStore.Timestamp();
		YajesPlus.MapsPlus.MapsPlusJobOptions grid = YajesPlus.MapsPlus.MapsPlusPipeline.GridOptions(job);
		if (grid != null)
		{
			if (!File.Exists(resultsPath))
			{
				Directory.CreateDirectory(workFolder);
				File.WriteAllText(resultsPath, string.Empty);
			}
			outcome = YajesPlus.MapsPlus.MapsPlusPipeline.RunGrid(job, grid, workFolder, resume, runId, store, control, progress);
		}
		for (int attempt = 1; grid == null && attempt <= MaxAttempts; attempt++)
		{
			outcome = MapsEngine.Run(job, workFolder, resultsPath, resume || attempt > 1, runId, store, control, progress);
			if (outcome.Status != "failed" || control.StopReason != null)
			{
				break;
			}
			MapsLog.Write("job", "Attempt " + attempt.ToString(CultureInfo.InvariantCulture) + " failed for " + job.Name + ": " + outcome.Error);
			if (attempt < MaxAttempts)
			{
				Thread.Sleep(TimeSpan.FromSeconds(15 * attempt));
				if (control.StopReason != null)
				{
					break;
				}
			}
		}

		if (control.StopReason == "pause")
		{
			outcome.Status = "paused";
		}
		else if (control.StopReason == "cancel")
		{
			outcome.Status = "cancelled";
		}
		outcome.ResultsFile = resultsPath;
		YajesPlus.MapsPlus.MapsPlusPipeline.AfterRun(job, runId, runStartedAt, outcome, control, progress);
		job.Status = outcome.Status;
		job.LastError = outcome.Error ?? string.Empty;
		job.LastFound = outcome.Found;
		job.LastNew = outcome.Inserted;
		job.LastUpdated = outcome.Updated;
		job.LastUnchanged = outcome.Unchanged;
		job.ModifiedAt = MapsStore.Timestamp();
		store.SaveJob(job);
		store.FinishRun(runRow, outcome);
		MapsLog.Write("job", job.Name + " finished: " + outcome.Status + " found=" + outcome.Found.ToString(CultureInfo.InvariantCulture)
			+ " new=" + outcome.Inserted.ToString(CultureInfo.InvariantCulture)
			+ " updated=" + outcome.Updated.ToString(CultureInfo.InvariantCulture)
			+ " unchanged=" + outcome.Unchanged.ToString(CultureInfo.InvariantCulture)
			+ " merged=" + outcome.Merged.ToString(CultureInfo.InvariantCulture)
			+ (outcome.Error.Length > 0 ? " error=" + outcome.Error : string.Empty));
		return outcome;
	}

	/// <summary>
	/// Downloads the engine first when this is its first use (the job shows it as phase "engine"). Returns null when the
	/// engine is ready, otherwise the outcome of the job (failed with the reason, or paused/cancelled by the user).
	/// </summary>
	private static MapsRunOutcome PrepareEngine(MapsJob job, MapsStore store, MapsRunControl control, Action<MapsRunSnapshot> progress)
	{
		if (MapsEngineSetup.IsReady)
		{
			return null;
		}
		MapsLog.Write("job", "Preparing the Google Maps engine before " + job.Name);
		MapsEngineResult result = MapsEngineSetup.EnsureReady(step =>
		{
			if (progress == null)
			{
				return;
			}
			progress(new MapsRunSnapshot
			{
				JobId = job.Id,
				Status = "running",
				Phase = step.Phase == "ready" ? "search" : "engine",
				Percent = step.Percent,
				Message = step.Message
			});
		}, () => control.StopReason != null);
		if (result.Ok)
		{
			return null;
		}
		MapsRunOutcome outcome = new MapsRunOutcome { ResultsFile = job.ResultsFile };
		if (control.StopReason == "pause" || control.StopReason == "cancel")
		{
			outcome.Status = control.StopReason == "pause" ? "paused" : "cancelled";
		}
		else
		{
			outcome.Status = "failed";
			outcome.Error = result.Cancelled ? MapsJobRules.Text("The run stopped.", "توقف التشغيل.") : result.Error;
		}
		job.Status = outcome.Status;
		job.LastError = outcome.Error ?? string.Empty;
		job.ModifiedAt = MapsStore.Timestamp();
		store.SaveJob(job);
		MapsLog.Write("job", job.Name + " did not start: " + outcome.Status + (outcome.Error.Length > 0 ? " " + outcome.Error : string.Empty));
		return outcome;
	}
}
