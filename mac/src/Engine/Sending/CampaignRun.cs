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

	/// <summary>1.0.25: the account (id) that sent it, and its name at the time.</summary>
	[JsonProperty("sender")]
	public string Sender { get; set; } = "";

	[JsonProperty("senderName")]
	public string SenderName { get; set; } = "";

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

	/// <summary>1.0.25: the message versions sent in turn (recipient 1 gets the first, 2 the second...); empty = Message.</summary>
	[JsonProperty("messages")]
	public List<string> Messages { get; set; } = new List<string>();

	/// <summary>1.0.25: the accounts (ids) it sends from, in order; empty = the default account.</summary>
	[JsonProperty("accounts")]
	public List<string> Accounts { get; set; } = new List<string>();

	/// <summary>Recipients per account before the next account takes over (Windows "switch every").</summary>
	[JsonProperty("switchEvery")]
	public int SwitchEvery { get; set; } = 10;

	/// <summary>The schedule that started it ("" = started by hand).</summary>
	[JsonProperty("scheduleId")]
	public string ScheduleId { get; set; } = "";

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

	/// <summary>The text for one recipient: the message versions in turn.</summary>
	public string MessageFor(RunTarget target)
	{
		List<string> versions = (Messages ?? new List<string>()).Where(m => !string.IsNullOrWhiteSpace(m)).ToList();
		if (versions.Count == 0)
		{
			return Message ?? "";
		}
		return versions[Math.Abs(target.Index) % versions.Count];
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
			scheduled = ScheduleId.Length > 0,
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
			templates = ((Messages ?? new List<string>()).Count > 0 ? Messages : new List<string> { Message }).Select((text, index) => new { index, text, files = new string[0] }).ToList(),
			accounts = PerAccount(),
			rows = withRows ? Targets.Select(Row).ToList() : null
		};
	}

	/// <summary>Sent, failed, delivered and read per sending account (1.0.23 Windows report fields).</summary>
	public List<AccountTally> PerAccount()
	{
		return Targets.Where(t => t.State == RunTarget.Done && !string.IsNullOrEmpty(t.Sender)).GroupBy(t => t.Sender).Select(g =>
		{
			bool tracked = g.Any(t => t.Ack.HasValue);
			return new AccountTally
			{
				Id = g.Key,
				Name = g.Select(t => t.SenderName).FirstOrDefault(n => !string.IsNullOrEmpty(n)) ?? g.Key,
				Sent = g.Count(t => t.Outcome == "sent"),
				Failed = g.Count(t => t.Outcome == "failed"),
				Delivered = tracked ? g.Count(t => t.Ack >= 2) : -1,
				Read = tracked ? g.Count(t => t.Ack >= 3) : -1
			};
		}).ToList();
	}

	public static object Row(RunTarget target)
	{
		bool done = target.State == RunTarget.Done;
		return new
		{
			target = target.Target,
			name = target.Name,
			sender = target.SenderName ?? "",
			outcome = done ? target.Outcome : (target.State == RunTarget.Sending ? "skipped" : "notSent"),
			reason = done ? target.Reason : (target.State == RunTarget.Sending ? "Interrupted" : "NotReached"),
			at = target.At.HasValue ? target.At.Value.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) : "",
			text = target.Text ?? "",
			texts = string.IsNullOrEmpty(target.Text) ? new string[0] : new[] { target.Text },
			ack = target.Ack
		};
	}
}

public sealed class AccountTally
{
	[JsonProperty("id")]
	public string Id { get; set; } = "";

	[JsonProperty("name")]
	public string Name { get; set; } = "";

	[JsonProperty("sent")]
	public int Sent { get; set; }

	[JsonProperty("failed")]
	public int Failed { get; set; }

	/// <summary>-1 when WhatsApp's ticks were not followed for this account.</summary>
	[JsonProperty("delivered")]
	public int Delivered { get; set; } = -1;

	[JsonProperty("read")]
	public int Read { get; set; } = -1;
}
