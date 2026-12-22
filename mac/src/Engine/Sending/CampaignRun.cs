using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace YajesPlus.Mac.Sending;

/// <summary>One recipient of a run. Written to the run file before and after its message, so a crash in the middle
/// never leads to a second message (a recipient left "sending" is reported Interrupted and not sent again).</summary>
public sealed class RunTarget
{
	public const string Pending = "pending";
	public const string Sending = "sending";
	public const string Done = "done";

	[JsonProperty("i")]
	public int Index { get; set; }

	[JsonProperty("target")]
	public string Target { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("state")]
	public string State { get; set; } = Pending;

	/// <summary>sent, failed, skipped or notSent (the Windows run's outcome names).</summary>
	[JsonProperty("outcome")]
	public string Outcome { get; set; } = "";

	/// <summary>Success, ContactNotFound, NotSent, Failed, Interrupted, Stopped, NotReached (Windows reason names).</summary>
	[JsonProperty("reason")]
	public string Reason { get; set; } = "";

	[JsonProperty("text")]
	public string Text { get; set; } = "";

	[JsonProperty("key")]
	public string MessageKey { get; set; } = "";

	[JsonProperty("ack")]
	public int? Ack { get; set; }

	[JsonProperty("at")]
	public DateTime? At { get; set; }

	/// <summary>Not sent and safe to send again: failed before anything reached WhatsApp, or never reached.</summary>
	[JsonIgnore]
	public bool CanSendAgain => State != Sending && (Outcome == "notSent" || (Outcome == "failed" && (Reason == "NotSent" || Reason == "NotReached" || Reason == "LoggedOut" || Reason == "Stopped")));
}

/// <summary>A bulk send: who, what, how fast and where it stands. Saved as runs/&lt;id&gt;.json.</summary>
public sealed class CampaignRun
{
	[JsonProperty("id")]
	public string Id { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("message")]
	public string Message { get; set; } = "";

	[JsonProperty("pace")]
	public string Pace { get; set; } = SendingPace.Safe;

	/// <summary>waiting, running, paused, stopping, finished, stopped, cancelled.</summary>
	[JsonProperty("state")]
	public string State { get; set; } = "waiting";

	[JsonProperty("startedAt")]
	public DateTime? StartedAt { get; set; }

	[JsonProperty("finishedAt")]
	public DateTime? FinishedAt { get; set; }

	[JsonProperty("activeSeconds")]
	public double ActiveSeconds { get; set; }

	[JsonProperty("interrupted")]
	public bool Interrupted { get; set; }

	[JsonProperty("targets")]
	public List<RunTarget> Targets { get; set; } = new List<RunTarget>();

	[JsonIgnore]
	public bool Finished => State == "finished" || State == "stopped" || State == "cancelled";

	public static string NewId(DateTime now)
	{
		return "mac-" + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
	}

	public string FilePath => Path.Combine(MacPaths.RunsFolder, Id + ".json");

	public void Save()
	{
		MacPaths.WriteAtomic(FilePath, JsonConvert.SerializeObject(this, Formatting.None));
	}

	public static CampaignRun Load(string path)
	{
		try
		{
			return JsonConvert.DeserializeObject<CampaignRun>(File.ReadAllText(path));
		}
		catch (Exception ex)
		{
			MacLog.Error("run.load", ex);
			return null;
		}
	}

	/// <summary>Runs saved on this Mac, newest first.</summary>
	public static List<CampaignRun> List(int max)
	{
		List<CampaignRun> runs = new List<CampaignRun>();
		try
		{
			foreach (string file in Directory.GetFiles(MacPaths.RunsFolder, "mac-*.json").OrderByDescending(f => f, StringComparer.Ordinal).Take(max))
			{
				CampaignRun run = Load(file);
				if (run != null)
				{
					runs.Add(run);
				}
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("run.list", ex);
		}
		return runs;
	}

	public int Count(string outcome)
	{
		return Targets.Count(t => t.State == RunTarget.Done && t.Outcome == outcome);
	}

	/// <summary>The report the "Full results" page shows (the Windows CampaignRunReport fields).</summary>
	public object Report(bool withRows)
	{
		int sent = Count("sent");
		int tracked = Targets.Count(t => t.Ack.HasValue);
		return new
		{
			id = Id,
			name = Name,
			kind = "contacts",
			scheduled = false,
			stopped = State == "stopped",
			startedAt = StartedAt,
			finishedAt = FinishedAt,
			activeSeconds = (int)ActiveSeconds,
			total = Targets.Count,
			sent,
			failed = Count("failed"),
			skipped = Count("skipped"),
			notSent = Targets.Count(t => t.State != RunTarget.Done || t.Outcome == "notSent"),
			tracked = tracked > 0 ? tracked : (int?)null,
			delivered = tracked > 0 ? Targets.Count(t => t.Ack >= 2) : (int?)null,
			read = tracked > 0 ? Targets.Count(t => t.Ack >= 3) : (int?)null,
			templates = new[] { new { index = 0, text = Message, files = new string[0] } },
			rows = withRows ? Targets.Select(Row).ToList() : null
		};
	}

	public static object Row(RunTarget target)
	{
		bool done = target.State == RunTarget.Done;
		return new
		{
			target = target.Target,
			name = target.Name,
			sender = "",
			outcome = done ? target.Outcome : (target.State == RunTarget.Sending ? "skipped" : "notSent"),
			reason = done ? target.Reason : (target.State == RunTarget.Sending ? "Interrupted" : "NotReached"),
			at = target.At.HasValue ? target.At.Value.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) : "",
			text = target.Text ?? "",
			texts = string.IsNullOrEmpty(target.Text) ? new string[0] : new[] { target.Text },
			ack = target.Ack
		};
	}
}
