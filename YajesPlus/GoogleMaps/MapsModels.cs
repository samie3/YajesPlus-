using System.Collections.Generic;

namespace YajesPlus.GoogleMaps;

internal sealed class MapsJob
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public List<string> Queries { get; set; } = new List<string>();

	public int Depth { get; set; } = 10;

	public string Lang { get; set; } = "en";

	public bool Email { get; set; }

	public bool Daily { get; set; }

	public string Status { get; set; } = "idle";

	public string CreatedAt { get; set; } = "";

	public string ModifiedAt { get; set; } = "";

	public string LastRunAt { get; set; } = "";

	public string LastError { get; set; } = "";

	public string ResultsFile { get; set; } = "";

	public int LastFound { get; set; }

	public int LastNew { get; set; }

	public int LastUpdated { get; set; }

	public int LastUnchanged { get; set; }

	// feat/maps (1.1.0): set for one engine call by a whole-city grid run (MapsPlus), never stored.
	public string GeoCoordinates { get; set; } = "";

	public int Zoom { get; set; }
}

internal sealed class MapsUpsertCounts
{
	public int Inserted { get; set; }

	public int Updated { get; set; }

	public int Unchanged { get; set; }
}

internal sealed class MapsRunOutcome
{
	public string Status { get; set; } = "failed";

	public int ExitCode { get; set; } = -1;

	public int Found { get; set; }

	public int Inserted { get; set; }

	public int Updated { get; set; }

	public int Unchanged { get; set; }

	public string Error { get; set; } = "";

	public string ResultsFile { get; set; } = "";

	// feat/maps (1.1.0): duplicates merged and places enriched after the run (MapsPlus).
	public int Merged { get; set; }

	public int Enriched { get; set; }

	public void Add(MapsUpsertCounts counts)
	{
		Inserted += counts.Inserted;
		Updated += counts.Updated;
		Unchanged += counts.Unchanged;
		Found = Inserted + Updated + Unchanged;
	}
}

internal sealed class MapsRunSnapshot
{
	public string JobId { get; set; } = "";

	public string Status { get; set; } = "";

	/// <summary>engine (waiting for the one-time engine download) or search.</summary>
	public string Phase { get; set; } = "search";

	/// <summary>Download percent while Phase is engine; -1 (unknown) while searching.</summary>
	public int Percent { get; set; } = -1;

	/// <summary>A status line in the app language, empty when nothing new.</summary>
	public string Message { get; set; } = "";

	public int Found { get; set; }

	public int Inserted { get; set; }

	public int Updated { get; set; }

	public int Unchanged { get; set; }

	// feat/maps (1.1.0): grid tile position (0 when the job is not a grid run) and duplicates merged.
	public int Tile { get; set; }

	public int TileCount { get; set; }

	public int Merged { get; set; }

	/// <summary>Places read since the previous snapshot, for the live map and list (only those with coordinates).</summary>
	public List<MapsLivePoint> Points { get; set; } = new List<MapsLivePoint>();
}

/// <summary>One place as the live map shows it while a search runs.</summary>
internal sealed class MapsLivePoint
{
	public string Key { get; set; } = "";

	public string Title { get; set; } = "";

	public string Category { get; set; } = "";

	public string Phone { get; set; } = "";

	public double Lat { get; set; }

	public double Lng { get; set; }
}

internal sealed class MapsPlaceRow
{
	public string Key { get; set; } = "";

	public string Title { get; set; } = "";

	public string Category { get; set; } = "";

	public string Address { get; set; } = "";

	public string Phone { get; set; } = "";

	public string Website { get; set; } = "";

	public string Emails { get; set; } = "";

	public string Rating { get; set; } = "";

	public string ReviewCount { get; set; } = "";

	public string Latitude { get; set; } = "";

	public string Longitude { get; set; } = "";

	public string Link { get; set; } = "";

	public string PlaceId { get; set; } = "";

	public string FirstSeen { get; set; } = "";

	public string LastSeen { get; set; } = "";

	public int SeenRuns { get; set; }
}

internal sealed class MapsStats
{
	public int Places { get; set; }

	public int Jobs { get; set; }

	public int Runs { get; set; }

	public int LogicalDuplicates { get; set; }

	public string LastSeen { get; set; } = "";
}

internal sealed class MapsScheduleState
{
	public bool Enabled { get; set; }

	public string Time { get; set; } = "09:00";
}
