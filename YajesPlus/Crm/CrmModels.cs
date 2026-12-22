using System.Collections.Generic;
using Newtonsoft.Json;

namespace YajesPlus.Crm;

/// <summary>One pipeline stage. Name is what the user typed; empty means the built-in name in the app language.</summary>
internal sealed class CrmStage
{
	[JsonProperty("id")]
	public string Id { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";
}

/// <summary>Points for the lead score. A lead earns each weight in full (website, email, replied) or in part (rating out of 5, reviews up to ReviewTarget).</summary>
internal sealed class CrmWeights
{
	[JsonProperty("website")]
	public int Website { get; set; } = 15;

	[JsonProperty("email")]
	public int Email { get; set; } = 15;

	[JsonProperty("rating")]
	public int Rating { get; set; } = 20;

	[JsonProperty("reviews")]
	public int Reviews { get; set; } = 20;

	[JsonProperty("replied")]
	public int Replied { get; set; } = 30;

	/// <summary>Review count that earns the full review points.</summary>
	[JsonProperty("reviewTarget")]
	public int ReviewTarget { get; set; } = 100;
}

/// <summary>Everything the CRM knows about one lead (Google Maps place) or contact (contact list row).</summary>
internal sealed class CrmRecord
{
	/// <summary>"m:" + Maps place key for leads, "c:" + phone digits for contacts.</summary>
	[JsonProperty("key")]
	public string Key { get; set; } = "";

	/// <summary>lead or contact.</summary>
	[JsonProperty("kind")]
	public string Kind { get; set; } = "contact";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("phone")]
	public string Phone { get; set; } = "";

	[JsonProperty("category")]
	public string Category { get; set; } = "";

	[JsonProperty("address")]
	public string Address { get; set; } = "";

	[JsonProperty("city")]
	public string City { get; set; } = "";

	[JsonProperty("website")]
	public string Website { get; set; } = "";

	[JsonProperty("email")]
	public string Email { get; set; } = "";

	[JsonProperty("rating")]
	public double Rating { get; set; }

	[JsonProperty("reviews")]
	public int Reviews { get; set; }

	/// <summary>Where the record came from: the Google Maps search name, or a source the user typed.</summary>
	[JsonProperty("source")]
	public string Source { get; set; } = "";

	/// <summary>maps, contacts or crm (kept only in the CRM).</summary>
	[JsonProperty("origin")]
	public string Origin { get; set; } = "";

	[JsonProperty("stage")]
	public string Stage { get; set; } = "";

	[JsonProperty("lostReason")]
	public string LostReason { get; set; } = "";

	[JsonProperty("tags")]
	public List<string> Tags { get; set; } = new List<string>();

	/// <summary>Local time, yyyy-MM-dd HH:mm, or empty when never contacted.</summary>
	[JsonProperty("lastContacted")]
	public string LastContacted { get; set; } = "";

	[JsonProperty("replied")]
	public bool Replied { get; set; }

	[JsonProperty("score")]
	public int Score { get; set; }

	/// <summary>Due time of the next open follow-up reminder (local yyyy-MM-dd HH:mm), or empty.</summary>
	[JsonProperty("nextReminder")]
	public string NextReminder { get; set; } = "";

	[JsonProperty("stageChangedAt")]
	public string StageChangedAt { get; set; } = "";
}

/// <summary>Filter builder state; also the body of a saved segment. Empty fields do not filter.</summary>
internal sealed class CrmFilter
{
	[JsonProperty("q")]
	public string Query { get; set; } = "";

	/// <summary>all, lead or contact.</summary>
	[JsonProperty("kind")]
	public string Kind { get; set; } = "all";

	[JsonProperty("city")]
	public string City { get; set; } = "";

	[JsonProperty("category")]
	public string Category { get; set; } = "";

	[JsonProperty("ratingMin")]
	public double? RatingMin { get; set; }

	[JsonProperty("reviewsMin")]
	public int? ReviewsMin { get; set; }

	/// <summary>any, yes or no.</summary>
	[JsonProperty("hasWebsite")]
	public string HasWebsite { get; set; } = "any";

	/// <summary>any, yes or no.</summary>
	[JsonProperty("hasEmail")]
	public string HasEmail { get; set; } = "any";

	/// <summary>any, yes or no.</summary>
	[JsonProperty("hasPhone")]
	public string HasPhone { get; set; } = "any";

	/// <summary>Records with at least one of these tags (or all of them when TagMode is all).</summary>
	[JsonProperty("tags")]
	public List<string> Tags { get; set; } = new List<string>();

	/// <summary>any or all.</summary>
	[JsonProperty("tagMode")]
	public string TagMode { get; set; } = "any";

	[JsonProperty("stages")]
	public List<string> Stages { get; set; } = new List<string>();

	/// <summary>any, within (contacted in the last Days), older (not contacted in the last Days, including never) or never.</summary>
	[JsonProperty("contacted")]
	public string Contacted { get; set; } = "any";

	[JsonProperty("contactedDays")]
	public int ContactedDays { get; set; } = 7;

	[JsonProperty("scoreMin")]
	public int? ScoreMin { get; set; }

	[JsonProperty("scoreMax")]
	public int? ScoreMax { get; set; }
}

internal sealed class CrmSegment
{
	[JsonProperty("id")]
	public string Id { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("filter")]
	public CrmFilter Filter { get; set; } = new CrmFilter();

	[JsonProperty("createdAt")]
	public string CreatedAt { get; set; } = "";

	[JsonProperty("modifiedAt")]
	public string ModifiedAt { get; set; } = "";
}

internal sealed class CrmReminder
{
	[JsonProperty("id")]
	public long Id { get; set; }

	[JsonProperty("key")]
	public string Key { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("phone")]
	public string Phone { get; set; } = "";

	/// <summary>Local time, yyyy-MM-dd HH:mm.</summary>
	[JsonProperty("dueAt")]
	public string DueAt { get; set; } = "";

	[JsonProperty("note")]
	public string Note { get; set; } = "";

	[JsonProperty("done")]
	public bool Done { get; set; }

	[JsonProperty("createdAt")]
	public string CreatedAt { get; set; } = "";

	[JsonProperty("googleEventId")]
	public string GoogleEventId { get; set; } = "";

	[JsonProperty("googleLink")]
	public string GoogleLink { get; set; } = "";
}

/// <summary>What the CRM stores for a record (stage, tags, contact history); the lead or contact data itself stays where it is.</summary>
internal sealed class CrmRecordState
{
	public string Key { get; set; } = "";

	public string Kind { get; set; } = "";

	public string Name { get; set; } = "";

	public string Phone { get; set; } = "";

	public string Stage { get; set; } = "";

	public string LostReason { get; set; } = "";

	public string Source { get; set; } = "";

	public string LastContacted { get; set; } = "";

	public string StageChangedAt { get; set; } = "";
}
