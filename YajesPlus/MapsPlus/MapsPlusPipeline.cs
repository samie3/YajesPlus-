using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using YajesPlus.GoogleMaps;

// Yajes Plus 1.1.0 (feat/maps): what happens around a Google Maps run - whole-city grid runs tile by tile, and after
// every run the phone numbers are normalised, duplicates merged and (when the job asks for it) leads enriched.
namespace YajesPlus.MapsPlus;

internal static class MapsPlusPipeline
{
	public static string DefaultCountryCode()
	{
		try
		{
			return PhoneRules.CountryCode;
		}
		catch (Exception)
		{
			return "966";
		}
	}

	/// <summary>The grid plan for a job, or null when the job searches the normal way.</summary>
	public static MapsPlusJobOptions GridOptions(MapsJob job)
	{
		try
		{
			MapsPlusJobOptions options = new MapsPlusStore().GetJobOptions(job.Id);
			return options.Grid ? options : null;
		}
		catch (Exception ex)
		{
			MapsLog.Write("grid", "Could not read the grid settings: " + ex.Message);
			return null;
		}
	}

	/// <summary>
	/// Runs every pending tile of a grid job: the job's searches are sent to the engine once per tile with -geo and
	/// -zoom, each tile keeps its own results file so a paused or failed tile resumes where it stopped.
	/// </summary>
	public static MapsRunOutcome RunGrid(MapsJob job, MapsPlusJobOptions options, string workFolder, bool resume, string runId, MapsStore store, MapsRunControl control, Action<MapsRunSnapshot> progress)
	{
		MapsPlusStore plus = new MapsPlusStore();
		List<MapsPlusTileRow> tiles = plus.GetTiles(job.Id);
		if (tiles.Count == 0)
		{
			List<MapsGridTile> plan = MapsGrid.Plan(options.Latitude, options.Longitude, options.RadiusKm, options.TileKm);
			plus.ReplaceTiles(job.Id, plan);
			tiles = plus.GetTiles(job.Id);
		}
		else if (!resume || tiles.All(tile => tile.Status == "done"))
		{
			plus.ResetTiles(job.Id);
			tiles = plus.GetTiles(job.Id);
		}
		string tileFolder = Path.Combine(workFolder, "grid");
		Directory.CreateDirectory(tileFolder);
		MapsRunOutcome total = new MapsRunOutcome { Status = "done", ExitCode = 0 };
		int count = tiles.Count;
		int finished = tiles.Count(tile => tile.Status == "done");
		int failedTiles = 0;
		string lastError = "";
		foreach (MapsPlusTileRow tile in tiles.Where(item => item.Status != "done"))
		{
			if (control.StopReason != null)
			{
				break;
			}
			string tileResults = tile.ResultsFile.Length > 0 ? tile.ResultsFile : Path.Combine(tileFolder, "tile-" + tile.Index.ToString("0000", CultureInfo.InvariantCulture) + ".jsonl");
			bool tileResume = (tile.Status == "running" || tile.Status == "failed") && File.Exists(tileResults);
			if (!tileResume && File.Exists(tileResults))
			{
				File.Delete(tileResults);
			}
			plus.UpdateTile(job.Id, tile.Index, "running", tile.Found, tileResults);
			int position = finished + failedTiles + 1;
			ReportTile(job, progress, position, count, total);
			job.GeoCoordinates = new MapsGridTile { Latitude = tile.Latitude, Longitude = tile.Longitude }.Geo;
			job.Zoom = options.EffectiveZoom;
			MapsRunOutcome outcome = null;
			try
			{
				for (int attempt = 1; attempt <= 2; attempt++)
				{
					outcome = MapsEngine.Run(job, workFolder, tileResults, tileResume || attempt > 1, runId, store, control, snapshot =>
					{
						if (progress != null)
						{
							snapshot.Found += total.Found;
							snapshot.Inserted += total.Inserted;
							snapshot.Updated += total.Updated;
							snapshot.Unchanged += total.Unchanged;
							snapshot.Tile = position;
							snapshot.TileCount = count;
							progress(snapshot);
						}
					});
					if (outcome.Status != "failed" || control.StopReason != null)
					{
						break;
					}
					MapsLog.Write("grid", job.Name + " tile " + tile.Index.ToString(CultureInfo.InvariantCulture) + " attempt " + attempt.ToString(CultureInfo.InvariantCulture) + " failed: " + outcome.Error);
				}
			}
			finally
			{
				job.GeoCoordinates = "";
				job.Zoom = 0;
			}
			total.Inserted += outcome.Inserted;
			total.Updated += outcome.Updated;
			total.Unchanged += outcome.Unchanged;
			total.Found = total.Inserted + total.Updated + total.Unchanged;
			if (control.StopReason != null)
			{
				plus.UpdateTile(job.Id, tile.Index, "running", tile.Found + outcome.Found, tileResults);
				break;
			}
			if (outcome.Status == "done")
			{
				finished++;
				plus.UpdateTile(job.Id, tile.Index, "done", tile.Found + outcome.Found, tileResults);
			}
			else
			{
				failedTiles++;
				lastError = outcome.Error;
				plus.UpdateTile(job.Id, tile.Index, "failed", tile.Found + outcome.Found, tileResults);
			}
		}
		if (control.StopReason == "pause")
		{
			total.Status = "paused";
		}
		else if (control.StopReason == "cancel")
		{
			total.Status = "cancelled";
		}
		else if (control.StopReason == "timeout" || failedTiles > 0)
		{
			total.Status = "failed";
			total.Error = MapsJobRules.Text(
				failedTiles.ToString(CultureInfo.InvariantCulture) + " of " + count.ToString(CultureInfo.InvariantCulture) + " map tiles did not finish. Resume to retry them. " + lastError,
				"لم يكتمل " + failedTiles.ToString(CultureInfo.InvariantCulture) + " من " + count.ToString(CultureInfo.InvariantCulture) + " مربعات الخريطة. استأنف لإعادة المحاولة. " + lastError).Trim();
		}
		return total;
	}

	private static void ReportTile(MapsJob job, Action<MapsRunSnapshot> progress, int position, int count, MapsRunOutcome total)
	{
		if (progress == null)
		{
			return;
		}
		progress(new MapsRunSnapshot
		{
			JobId = job.Id,
			Status = "running",
			Phase = "search",
			Percent = count == 0 ? -1 : (position - 1) * 100 / count,
			Message = MapsJobRules.Text("Map tile " + position.ToString(CultureInfo.InvariantCulture) + " of " + count.ToString(CultureInfo.InvariantCulture),
				"مربع الخريطة " + position.ToString(CultureInfo.InvariantCulture) + " من " + count.ToString(CultureInfo.InvariantCulture)),
			Found = total.Found,
			Inserted = total.Inserted,
			Updated = total.Updated,
			Unchanged = total.Unchanged,
			Tile = position,
			TileCount = count
		});
	}

	/// <summary>
	/// After a run: E.164 phones, duplicate merge (the outcome's new count drops by the rows that were merged into a
	/// known place, and Merged says how many duplicates went), then the optional enrichment of this run's places.
	/// Never throws: a failure here must not lose the run's results.
	/// </summary>
	public static void AfterRun(MapsJob job, string runId, string runStartedAt, MapsRunOutcome outcome, MapsRunControl control, Action<MapsRunSnapshot> progress)
	{
		int enriched = 0;
		try
		{
			MapsPlusStore plus = new MapsPlusStore();
			string country = DefaultCountryCode();
			plus.NormalizePhones(runId, country);
			MapsMergeResult merge = plus.MergeDuplicates(country, runStartedAt);
			outcome.Merged = merge.Merged;
			int fromThisRun = merge.NewThisRun + merge.KnownAgain;
			int moved = Math.Min(fromThisRun, outcome.Inserted);
			outcome.Inserted -= moved;
			outcome.Unchanged += Math.Min(merge.KnownAgain, moved);
			outcome.Updated += moved - Math.Min(merge.KnownAgain, moved);
			if (merge.Merged > 0)
			{
				MapsLog.Write("dedupe", job.Name + ": merged " + merge.Merged.ToString(CultureInfo.InvariantCulture) + " duplicate(s) in " + merge.Groups.ToString(CultureInfo.InvariantCulture) + " group(s).");
			}
			MapsPlusJobOptions options = plus.GetJobOptions(job.Id);
			if (options.Enrich && control.StopReason == null && outcome.Status != "cancelled")
			{
				List<MapsPlusStore.EnrichCandidate> candidates = plus.EnrichCandidates(runId, true);
				int lastPercent = -1;
				enriched = MapsEnricher.Run(plus, candidates, () => control.StopReason != null, (done, count) =>
				{
					int percent = done * 100 / Math.Max(1, count);
					if (progress == null || percent == lastPercent)
					{
						return;
					}
					lastPercent = percent;
					progress(new MapsRunSnapshot
					{
						JobId = job.Id,
						Status = "running",
						Phase = "enrich",
						Percent = percent,
						Message = MapsJobRules.Text("Checking websites and emails " + done.ToString(CultureInfo.InvariantCulture) + " of " + count.ToString(CultureInfo.InvariantCulture),
							"فحص المواقع والبريد " + done.ToString(CultureInfo.InvariantCulture) + " من " + count.ToString(CultureInfo.InvariantCulture)),
						Found = outcome.Found,
						Inserted = outcome.Inserted,
						Updated = outcome.Updated,
						Unchanged = outcome.Unchanged,
						Merged = outcome.Merged
					});
				});
			}
			outcome.Enriched = enriched;
			plus.SetJobCounters(job.Id, outcome.Merged, enriched);
		}
		catch (Exception ex)
		{
			MapsLog.Write("dedupe", "After-run clean-up failed for " + job.Name + ": " + ex);
		}
	}
}

/// <summary>One manual enrichment run at a time (the "Enrich now" button); the UI polls or listens for its progress.</summary>
internal static class MapsPlusEnrichJob
{
	private static readonly object Gate = new object();
	private static bool running;
	private static bool stop;

	public static int Done { get; private set; }

	public static int Total { get; private set; }

	public static bool Running
	{
		get
		{
			lock (Gate)
			{
				return running;
			}
		}
	}

	public static bool TryStart()
	{
		lock (Gate)
		{
			if (running)
			{
				return false;
			}
			running = true;
			stop = false;
			Done = 0;
			Total = 0;
			return true;
		}
	}

	public static void RequestStop()
	{
		lock (Gate)
		{
			stop = true;
		}
	}

	public static bool StopRequested()
	{
		lock (Gate)
		{
			return stop;
		}
	}

	public static void Report(int done, int total)
	{
		Done = done;
		Total = total;
	}

	public static void Finish()
	{
		lock (Gate)
		{
			running = false;
		}
	}
}
