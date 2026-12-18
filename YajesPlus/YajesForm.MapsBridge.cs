using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus.GoogleMaps;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

public partial class YajesForm
{
	private static readonly string[] MapsExportHeaders =
	{
		"Business",
		"Category",
		"Phone",
		"Website",
		"Emails",
		"Address",
		"Rating",
		"Reviews",
		"Latitude",
		"Longitude",
		"Google Maps link",
		"Place ID",
		"First seen",
		"Last seen",
		"Times seen"
	};

	private readonly Dictionary<string, MapsRunControl> mapsRuns = new Dictionary<string, MapsRunControl>();

	private MapsStore mapsStore;

	private bool mapsEngineEventsHooked;

	private string mapsEngineLastEvent = "";

	private MapsStore MapsDb
	{
		get
		{
			if (mapsStore == null)
			{
				mapsStore = new MapsStore();
			}
			return mapsStore;
		}
	}

	private WebCommandResult ExecuteMapsCommand(string type, JObject payload)
	{
		HookMapsEngineEvents();
		switch (type)
		{
		case "maps-engine-prepare":
			return PrepareMapsEngine();
		case "maps-state":
			return new WebCommandResult { Data = new { state = BuildMapsState() } };
		case "maps-save-job":
			return SaveMapsJob(payload);
		case "maps-delete-job":
			return DeleteMapsJob(payload);
		case "maps-start":
			return StartMapsJob(payload);
		case "maps-pause":
			return StopMapsJob(payload, "pause");
		case "maps-cancel":
			return StopMapsJob(payload, "cancel");
		case "maps-results":
			return new WebCommandResult { Data = MapsResultsPage(payload) };
		case "maps-export":
			return ExportMapsResults(payload);
		case "maps-to-contacts":
			return AddMapsLeadsToContacts(payload);
		case "maps-schedule-set":
			return SetMapsSchedule(payload);
		default:
			// feat/maps (1.1.0): duplicates, enrichment, whole-city grid and filtered export (YajesForm.MapsPlus.cs).
			if (type.StartsWith("maps-plus-", StringComparison.Ordinal))
			{
				return ExecuteMapsPlusCommand(type, payload);
			}
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object BuildMapsState()
	{
		MapsStore store = MapsDb;
		bool dailyRunning = MapsDailyRunner.IsRunning();
		List<MapsJob> jobs = store.ListJobs();
		foreach (MapsJob job in jobs)
		{
			if (job.Status == "running" && !dailyRunning && !IsMapsJobActive(job.Id))
			{
				job.Status = string.IsNullOrEmpty(job.ResultsFile) || !File.Exists(job.ResultsFile) ? "failed" : "paused";
				job.LastError = MapsJobRules.Text("The run stopped unexpectedly. Resume to continue from the saved progress.", "توقف التشغيل بشكل غير متوقع. استأنف للمتابعة من التقدم المحفوظ.");
				job.ModifiedAt = MapsStore.Timestamp();
				store.SaveJob(job);
			}
		}
		MapsScheduleState schedule = MapsSchedule.Read(store);
		MapsStats stats = store.GetStats();
		return new
		{
			engine = BuildMapsEngineState(),
			schedule = new { enabled = schedule.Enabled, time = schedule.Time },
			stats = new { places = stats.Places, jobs = stats.Jobs, runs = stats.Runs, lastSeen = stats.LastSeen },
			dailyRunning = dailyRunning,
			jobs = jobs.Select(job => MapsJobToWeb(job)).ToList()
		};
	}

	private WebCommandResult SaveMapsJob(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		MapsJob existing = id.Length > 0 ? MapsDb.GetJob(id) : null;
		if (existing != null && IsMapsJobActive(existing.Id))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Pause or cancel this search before changing it.", "أوقف هذا البحث مؤقتًا أو ألغه قبل تعديله."));
		}
		string scopeBefore = existing == null ? "" : MapsScope(existing);
		MapsJob job = MapsJobRules.FromPayload(payload, existing);
		if (existing != null && scopeBefore != MapsScope(job))
		{
			job.ResultsFile = "";
			job.Status = "idle";
		}
		MapsDb.SaveJob(job);
		return new WebCommandResult { Data = new { id = job.Id, state = BuildMapsState() } };
	}

	private WebCommandResult DeleteMapsJob(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		if (IsMapsJobActive(id))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Pause or cancel this search before deleting it.", "أوقف هذا البحث مؤقتًا أو ألغه قبل حذفه."));
		}
		MapsDb.DeleteJob(id);
		MapsPlusForgetJob(id); // feat/maps (1.1.0)
		return new WebCommandResult { Data = new { state = BuildMapsState() } };
	}

	private WebCommandResult StartMapsJob(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		MapsJob job = MapsDb.GetJob(id);
		if (job == null)
		{
			throw new InvalidOperationException(MapsJobRules.Text("This search no longer exists.", "لم يعد هذا البحث موجودًا."));
		}
		if (!MapsEngineSetup.IsAvailable)
		{
			throw new InvalidOperationException(MapsEngineSetup.MissingText());
		}
		bool resume = (job.Status == "paused" || job.Status == "failed" || job.Status == "cancelled")
			&& !string.IsNullOrEmpty(job.ResultsFile)
			&& File.Exists(job.ResultsFile);
		MapsRunControl control = new MapsRunControl();
		lock (mapsRuns)
		{
			if (mapsRuns.ContainsKey(job.Id))
			{
				throw new InvalidOperationException(MapsJobRules.Text("This search is already running.", "هذا البحث قيد التشغيل بالفعل."));
			}
			mapsRuns[job.Id] = control;
		}
		job.Status = "running";
		job.LastError = string.Empty;
		job.ModifiedAt = MapsStore.Timestamp();
		try
		{
			MapsDb.SaveJob(job);
		}
		catch (Exception)
		{
			lock (mapsRuns)
			{
				mapsRuns.Remove(job.Id);
			}
			throw;
		}
		Task.Run(() => RunMapsJobInBackground(job, control, resume));
		return new WebCommandResult { Data = new { ok = true, resumed = resume, state = BuildMapsState() } };
	}

	private WebCommandResult StopMapsJob(JObject payload, string reason)
	{
		string id = payload.Value<string>("id") ?? "";
		MapsRunControl control;
		bool active;
		lock (mapsRuns)
		{
			active = mapsRuns.TryGetValue(id, out control);
		}
		if (!active)
		{
			throw new InvalidOperationException(MapsJobRules.Text("This search is not running.", "هذا البحث لا يعمل حاليًا."));
		}
		control.Stop(reason);
		return new WebCommandResult { Data = new { ok = true } };
	}

	private void RunMapsJobInBackground(MapsJob job, MapsRunControl control, bool resume)
	{
		MapsRunOutcome outcome;
		try
		{
			outcome = MapsJobRunner.Execute(job, "manual", resume, control, PostMapsSnapshot);
		}
		catch (Exception ex)
		{
			Utils.LogError("GoogleMaps", ex);
			outcome = new MapsRunOutcome { Status = "failed", Error = Strings.IsRTL() ? "تعذر إكمال المهمة. يرجى المحاولة مرة أخرى." : "The job could not be completed. Please try again." };
		}
		finally
		{
			lock (mapsRuns)
			{
				mapsRuns.Remove(job.Id);
			}
		}
		PostMapsFinished(job.Id, outcome);
	}

	private object MapsResultsPage(JObject payload)
	{
		string search = payload.Value<string>("q") ?? "";
		int offset = Math.Max(0, payload.Value<int?>("offset") ?? 0);
		int limit = Math.Min(200, Math.Max(1, payload.Value<int?>("limit") ?? 50));
		int total;
		List<MapsPlaceRow> rows = MapsDb.QueryPlaces(search, offset, limit, out total);
		return new
		{
			total = total,
			offset = offset,
			limit = limit,
			rows = rows.Select(row => MapsRowToWeb(row)).ToList()
		};
	}

	private WebCommandResult ExportMapsResults(JObject payload)
	{
		List<MapsPlaceRow> rows = MapsDb.QueryAllPlaces(payload.Value<string>("q") ?? "");
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("There are no leads to export yet.", "لا توجد نتائج للتصدير بعد."));
		}
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = "Export Google Maps leads",
			Filter = "CSV file (*.csv)|*.csv",
			FileName = "yajes-maps-leads-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv",
			OverwritePrompt = true
		}))
		{
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", count = 0 } };
			}
			using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
			{
				writer.WriteLine(string.Join(",", MapsExportHeaders.Select(CsvEscape)));
				foreach (MapsPlaceRow row in rows)
				{
					writer.WriteLine(string.Join(",", MapsExportCells(row).Select(MapsCsvCell).Select(CsvEscape)));
				}
			}
			return new WebCommandResult { Data = new { cancelled = false, path = dialog.FileName, count = rows.Count } };
		}
	}

	private WebCommandResult AddMapsLeadsToContacts(JObject payload)
	{
		List<MapsPlaceRow> rows = MapsDb.QueryAllPlaces(payload.Value<string>("q") ?? "")
			.Where(row => !string.IsNullOrWhiteSpace(row.Phone))
			.ToList();
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("There are no leads with phone numbers to add.", "لا توجد نتائج تحتوي على أرقام هواتف لإضافتها."));
		}
		HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (!row.IsNewRow)
			{
				existing.Add(MapsDigits(Convert.ToString(row.Cells[0].Value)));
			}
		}
		int added = 0;
		foreach (MapsPlaceRow lead in rows)
		{
			string digits = MapsDigits(lead.Phone);
			if (digits.Length == 0 || !existing.Add(digits))
			{
				continue;
			}
			gridTargets.Rows.Add(lead.Phone.Replace("+", "").Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", ""), lead.Title);
			added++;
		}
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult { Data = new { added = added, count = ContactRowCount() } };
	}

	private static string MapsDigits(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		return new string(value.Where(char.IsDigit).ToArray());
	}

	private WebCommandResult SetMapsSchedule(JObject payload)
	{
		bool enabled = payload.Value<bool?>("enabled") ?? false;
		string text = payload.Value<string>("time") ?? "09:00";
		TimeSpan time = TimeSpan.Zero;
		if (enabled && !TimeSpan.TryParseExact(text, @"hh\:mm", CultureInfo.InvariantCulture, out time))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Enter the daily time as HH:mm.", "أدخل وقت التشغيل اليومي بصيغة HH:mm."));
		}
		MapsSchedule.Apply(MapsDb, enabled, time);
		return new WebCommandResult { Data = new { state = BuildMapsState() } };
	}

	/// <summary>The engine part of maps-state (names documented for the WebUI in ENGINE-API.md).</summary>
	private static object BuildMapsEngineState()
	{
		bool ready = MapsEngineSetup.IsReady;
		bool preparing = !ready && MapsEngineSetup.IsPreparing;
		MapsEngineProgress step = MapsEngineSetup.LastProgress;
		long total = MapsEngineInfo.DownloadBytes;
		long received = preparing && step.Phase.Length > 0 ? step.Received : MapsEngineSetup.PartialBytes;
		string phase = ready ? "ready" : preparing ? (step.Phase.Length > 0 && step.Phase != "failed" && step.Phase != "stopped" ? step.Phase : "download") : (MapsEngineSetup.LastError.Length > 0 ? "failed" : "");
		int percent = ready ? 100 : preparing && step.Phase.Length > 0 ? step.Percent : (total > 0 ? (int)Math.Min(100, received * 100 / total) : 0);
		return new
		{
			installed = ready,
			ready = ready,
			available = MapsEngineSetup.IsAvailable,
			preparing = preparing,
			phase = phase,
			percent = percent,
			received = ready ? total : received,
			total = total,
			downloadMb = MapsEngineSetup.DownloadMegabytes,
			installMb = MapsEngineSetup.InstalledMegabytes,
			version = MapsEngine.Version,
			error = ready || preparing ? "" : MapsEngineSetup.LastError
		};
	}

	private WebCommandResult PrepareMapsEngine()
	{
		if (!MapsEngineSetup.IsAvailable)
		{
			throw new InvalidOperationException(MapsEngineSetup.MissingText());
		}
		bool start = !MapsEngineSetup.IsReady && !MapsEngineSetup.IsPreparing;
		if (start)
		{
			Task.Run(() =>
			{
				try
				{
					MapsEngineSetup.EnsureReady(null, null);
				}
				catch (Exception ex)
				{
					Utils.LogError("GoogleMaps", ex);
				}
			});
		}
		return new WebCommandResult { Data = new { started = start, state = BuildMapsState() } };
	}

	private void HookMapsEngineEvents()
	{
		if (mapsEngineEventsHooked)
		{
			return;
		}
		mapsEngineEventsHooked = true;
		MapsEngineSetup.Changed += PostMapsEngineProgress;
	}

	private void PostMapsEngineProgress(MapsEngineProgress step)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		bool final = step.Phase == "ready" || step.Phase == "failed" || step.Phase == "stopped";
		string key = step.Phase + "|" + step.Percent.ToString(CultureInfo.InvariantCulture);
		lock (mapsRuns)
		{
			if (!final && step.Message.Length == 0 && key == mapsEngineLastEvent)
			{
				return;
			}
			mapsEngineLastEvent = key;
		}
		try
		{
			BeginInvoke(new Action(() => PostMapsEvent(new
			{
				type = "maps",
				kind = "engine",
				phase = step.Phase,
				percent = step.Percent,
				received = step.Received,
				total = step.Total,
				ready = step.Phase == "ready",
				preparing = !final,
				message = step.Message,
				error = step.Error
			})));
		}
		catch (InvalidOperationException)
		{
		}
	}

	private void PostMapsSnapshot(MapsRunSnapshot snapshot)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		BeginInvoke(new Action(() => PostMapsEvent(new
		{
			type = "maps",
			kind = "progress",
			jobId = snapshot.JobId,
			status = snapshot.Status,
			phase = snapshot.Phase,
			percent = snapshot.Percent,
			message = snapshot.Message,
			found = snapshot.Found,
			inserted = snapshot.Inserted,
			updated = snapshot.Updated,
			unchanged = snapshot.Unchanged,
			tile = snapshot.Tile, // feat/maps (1.1.0)
			tiles = snapshot.TileCount,
			merged = snapshot.Merged
		})));
	}

	private void PostMapsFinished(string jobId, MapsRunOutcome outcome)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		BeginInvoke(new Action(() => PostMapsEvent(new
		{
			type = "maps",
			kind = "finished",
			jobId = jobId,
			status = outcome.Status,
			found = outcome.Found,
			inserted = outcome.Inserted,
			updated = outcome.Updated,
			unchanged = outcome.Unchanged,
			merged = outcome.Merged, // feat/maps (1.1.0)
			enriched = outcome.Enriched,
			error = outcome.Error
		})));
	}

	private void PostMapsEvent(object payload)
	{
		if (webShell != null && webShell.IsReady)
		{
			webShell.PostObject(payload);
		}
	}

	private bool IsMapsJobActive(string id)
	{
		lock (mapsRuns)
		{
			return mapsRuns.ContainsKey(id);
		}
	}

	private static string MapsScope(MapsJob job)
	{
		return string.Join("\n", job.Queries) + "|" + job.Depth.ToString(CultureInfo.InvariantCulture) + "|" + job.Lang + "|" + job.Email.ToString();
	}

	private static object MapsJobToWeb(MapsJob job)
	{
		return new
		{
			id = job.Id,
			name = job.Name,
			queries = string.Join("\n", job.Queries),
			depth = job.Depth,
			lang = job.Lang,
			email = job.Email,
			daily = job.Daily,
			status = job.Status,
			createdAt = job.CreatedAt,
			lastRunAt = job.LastRunAt,
			lastError = job.LastError,
			found = job.LastFound,
			inserted = job.LastNew,
			updated = job.LastUpdated,
			unchanged = job.LastUnchanged
		};
	}

	private static object MapsRowToWeb(MapsPlaceRow row)
	{
		return new
		{
			key = row.Key,
			title = row.Title,
			category = row.Category,
			address = row.Address,
			phone = row.Phone,
			website = row.Website,
			emails = row.Emails,
			rating = row.Rating,
			reviews = row.ReviewCount,
			latitude = row.Latitude,
			longitude = row.Longitude,
			link = row.Link,
			placeId = row.PlaceId,
			firstSeen = row.FirstSeen,
			lastSeen = row.LastSeen,
			seenRuns = row.SeenRuns
		};
	}

	private static string[] MapsExportCells(MapsPlaceRow row)
	{
		return new[]
		{
			row.Title,
			row.Category,
			row.Phone,
			row.Website,
			row.Emails,
			row.Address,
			row.Rating,
			row.ReviewCount,
			row.Latitude,
			row.Longitude,
			row.Link,
			row.PlaceId,
			row.FirstSeen,
			row.LastSeen,
			row.SeenRuns.ToString(CultureInfo.InvariantCulture)
		};
	}

	private static string MapsCsvCell(string value)
	{
		string text = value ?? "";
		return text.Length > 0 && (text[0] == '=' || text[0] == '@') ? "'" + text : text;
	}
}
