using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Models;
using Newtonsoft.Json;
using WASender.Models;
using WASender.enums;

namespace YajesPlus;

/// <summary>
/// A campaign run (RunSingle or RunGroup) driven from the main window's run page. The run windows keep the sending
/// logic (WhatsApp Web engine) but are never shown: the page reads their state through this interface.
/// </summary>
internal interface ICampaignRunEngine
{
	CampaignRunMonitor Monitor { get; }

	bool IsGroups { get; }

	bool IsScheduled { get; }

	string CampaignName { get; }

	InitStatusEnum Connection { get; }

	CampaignStatusEnum Status { get; }

	YajesBrowser Browser { get; }

	SingleSettingModel PaceSettings { get; }

	List<MesageModel> Templates { get; }

	/// <summary>Prepares the hidden window (what its Load did) and remembers how to show WhatsApp in the main window.</summary>
	void AttachInApp(Action<YajesBrowser> presenter);

	void Connect();

	void StartSending();

	void Pause();

	void Resume();

	void Stop();

	/// <summary>Ends the run and frees the hidden window, keeping WhatsApp open and connected.</summary>
	void Release();

	List<CampaignRunTarget> Targets();

	/// <summary>The campaign's id in the crash-safe sending queue (SendQueue).</summary>
	string QueueId { get; }

	/// <summary>True while the numbers are being checked on WhatsApp before sending ("Skip numbers not on WhatsApp").</summary>
	bool Checking { get; }

	int CheckedCount { get; }

	int CheckTotal { get; }

	/// <summary>Skips the number check and sends to everyone.</summary>
	void SkipCheck();

	/// <summary>1.0.17: "qr" (signed out, scan the QR code), "elsewhere" (open in another window) or "offline" while
	/// the run waits for WhatsApp, before the start or in the middle; null otherwise. The run continues by itself.</summary>
	string WhatsAppWait { get; }

	/// <summary>1.0.17: one line (interface language) for the run page when something needs attention; null when all is well.</summary>
	string Problem { get; }

	/// <summary>1.0.23: paused by the user, in any state (also while connecting or checking the numbers).</summary>
	bool PauseHeld { get; }

	/// <summary>1.0.23: why the run holds or stopped early: "paused", "safety" (Safety Center pause), "daily-limit";
	/// null otherwise.</summary>
	string Hold { get; }

	/// <summary>1.0.23: per sending account (empty for group campaigns, which send from one account).</summary>
	List<CampaignRunAccount> Accounts();
}

/// <summary>1.0.23: one sending account of a running campaign, for the run page.</summary>
internal sealed class CampaignRunAccount
{
	public string Id;

	public string Name;

	public string Number;

	public string Status;

	public int Sent;

	public int RemainingToday;

	/// <summary>Failed from this account in this campaign (queue).</summary>
	public int Failed;

	/// <summary>Delivered / read ticks of what this account sent; -1 when ticks are not followed for it.</summary>
	public int Delivered = -1;

	public int Read = -1;

	/// <summary>1.0.28: recipients of this campaign still waiting to be sent from this account (its planned share; the
	/// run may still move one to another account at send time).</summary>
	public int Pending;
}

internal sealed class CampaignRunTarget
{
	public object Key;

	public string Target;

	public string Name;

	public string Sender;

	public bool Done;

	public string Status;
}

/// <summary>Live bookkeeping of one run: who is being sent to now, the time spent paused, and every message text as
/// it was really sent (variables filled for that recipient).</summary>
internal sealed class CampaignRunMonitor
{
	private sealed class ByReference : IEqualityComparer<object>
	{
		public new bool Equals(object x, object y) => ReferenceEquals(x, y);

		public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
	}

	private readonly object gate = new object();

	private readonly Dictionary<object, List<string>> texts = new Dictionary<object, List<string>>(new ByReference());

	private DateTime? pausedSince;

	private TimeSpan pausedTotal = TimeSpan.Zero;

	public string Id { get; } = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);

	public DateTime CreatedAt { get; } = DateTime.Now;

	public DateTime? StartedAt { get; private set; }

	public DateTime? FinishedAt { get; private set; }

	public string CurrentTarget { get; private set; } = "";

	public string CurrentName { get; private set; } = "";

	public bool StopRequested { get; set; }

	public string ReportId { get; set; }

	public void Begin(string target, string name)
	{
		lock (gate)
		{
			if (!StartedAt.HasValue)
			{
				StartedAt = DateTime.Now;
			}
			CurrentTarget = target ?? "";
			CurrentName = name ?? "";
		}
	}

	public void RecordText(object item, string text)
	{
		if (item == null || text == null)
		{
			return;
		}
		lock (gate)
		{
			if (!texts.TryGetValue(item, out List<string> list))
			{
				list = new List<string>();
				texts[item] = list;
			}
			list.Add(text);
		}
	}

	public List<string> TextsFor(object item)
	{
		lock (gate)
		{
			return item != null && texts.TryGetValue(item, out List<string> list) ? list.ToList() : new List<string>();
		}
	}

	public void SetPaused(bool paused)
	{
		lock (gate)
		{
			if (paused && !pausedSince.HasValue)
			{
				pausedSince = DateTime.Now;
			}
			else if (!paused && pausedSince.HasValue)
			{
				pausedTotal += DateTime.Now - pausedSince.Value;
				pausedSince = null;
			}
		}
	}

	public void Finish()
	{
		lock (gate)
		{
			SetPaused(false);
			if (!FinishedAt.HasValue)
			{
				FinishedAt = DateTime.Now;
			}
			CurrentTarget = "";
			CurrentName = "";
		}
	}

	/// <summary>Time spent sending, without the time spent paused.</summary>
	public TimeSpan ActiveTime()
	{
		lock (gate)
		{
			if (!StartedAt.HasValue)
			{
				return TimeSpan.Zero;
			}
			DateTime end = FinishedAt ?? DateTime.Now;
			TimeSpan paused = pausedTotal + (pausedSince.HasValue ? end - pausedSince.Value : TimeSpan.Zero);
			TimeSpan active = end - StartedAt.Value - paused;
			return active < TimeSpan.Zero ? TimeSpan.Zero : active;
		}
	}

	/// <summary>Sent, failed or skipped, from the engine's own result names.</summary>
	public static string Outcome(string status)
	{
		switch (status ?? "")
		{
		case "Success":
			return "sent";
		case "BlockListed_Ignored":
		case "SafeMode_Ignored":
		// The app stopped in the middle of this one send (crash, power loss): it may have gone out, so it is not sent again.
		case "Interrupted":
			return "skipped";
		default:
			return "failed";
		}
	}
}

/// <summary>A finished (or stopped) campaign, saved as JSON in the app data folder and shown in the app.</summary>
internal sealed class CampaignRunReport
{
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("kind")]
	public string Kind { get; set; }

	[JsonProperty("scheduled")]
	public bool Scheduled { get; set; }

	[JsonProperty("stopped")]
	public bool Stopped { get; set; }

	[JsonProperty("startedAt")]
	public DateTime? StartedAt { get; set; }

	[JsonProperty("finishedAt")]
	public DateTime? FinishedAt { get; set; }

	[JsonProperty("activeSeconds")]
	public int ActiveSeconds { get; set; }

	[JsonProperty("total")]
	public int Total { get; set; }

	[JsonProperty("sent")]
	public int Sent { get; set; }

	[JsonProperty("failed")]
	public int Failed { get; set; }

	[JsonProperty("skipped")]
	public int Skipped { get; set; }

	[JsonProperty("notSent")]
	public int NotSent { get; set; }

	// 1.0.19: delivered / read ticks, filled from the send queue database each time the report is read (never saved in
	// the report file, so they keep growing after the campaign). Null: no tick information for this campaign.
	[JsonProperty("tracked", NullValueHandling = NullValueHandling.Ignore)]
	public int? Tracked { get; set; }

	[JsonProperty("delivered", NullValueHandling = NullValueHandling.Ignore)]
	public int? Delivered { get; set; }

	[JsonProperty("read", NullValueHandling = NullValueHandling.Ignore)]
	public int? Read { get; set; }

	[JsonProperty("templates")]
	public List<CampaignRunTemplate> Templates { get; set; } = new List<CampaignRunTemplate>();

	[JsonProperty("rows")]
	public List<CampaignRunRow> Rows { get; set; } = new List<CampaignRunRow>();
}

internal sealed class CampaignRunTemplate
{
	[JsonProperty("index")]
	public int Index { get; set; }

	[JsonProperty("text")]
	public string Text { get; set; }

	[JsonProperty("files")]
	public List<string> Files { get; set; } = new List<string>();
}

internal sealed class CampaignRunRow
{
	[JsonIgnore]
	public object Key;

	[JsonProperty("target")]
	public string Target { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("sender")]
	public string Sender { get; set; }

	[JsonProperty("outcome")]
	public string Outcome { get; set; }

	[JsonProperty("reason")]
	public string Reason { get; set; }

	[JsonProperty("at")]
	public DateTime? At { get; set; }

	[JsonProperty("texts")]
	public List<string> Texts { get; set; } = new List<string>();

	/// <summary>1.0.19: highest tick for this recipient (1 sent, 2 delivered, 3 read); filled when read, never saved.</summary>
	[JsonProperty("ack", NullValueHandling = NullValueHandling.Ignore)]
	public int? Ack { get; set; }
}

internal static class CampaignRunReportStore
{
	public const string FolderName = "campaign-reports";

	public static string Folder(string dataFolder)
	{
		string folder = Path.Combine(dataFolder ?? "", FolderName);
		Directory.CreateDirectory(folder);
		return folder;
	}

	public static bool ValidId(string id)
	{
		return !string.IsNullOrWhiteSpace(id) && id.Length <= 80 && id.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');
	}

	public static void Save(string dataFolder, CampaignRunReport report)
	{
		report.Tracked = null;
		report.Delivered = null;
		report.Read = null;
		foreach (CampaignRunRow row in report.Rows ?? new List<CampaignRunRow>())
		{
			row.Ack = null;
		}
		string path = Path.Combine(Folder(dataFolder), report.Id + ".json");
		string temp = path + ".tmp";
		File.WriteAllText(temp, JsonConvert.SerializeObject(report, Formatting.None), new System.Text.UTF8Encoding(false));
		if (File.Exists(path))
		{
			File.Delete(path);
		}
		File.Move(temp, path);
	}

	public static CampaignRunReport Load(string dataFolder, string id)
	{
		if (!ValidId(id))
		{
			return null;
		}
		string path = Path.Combine(Folder(dataFolder), id + ".json");
		if (!File.Exists(path))
		{
			return null;
		}
		return JsonConvert.DeserializeObject<CampaignRunReport>(File.ReadAllText(path));
	}

	public static bool Delete(string dataFolder, string id)
	{
		if (!ValidId(id))
		{
			return false;
		}
		string path = Path.Combine(Folder(dataFolder), id + ".json");
		if (!File.Exists(path))
		{
			return false;
		}
		File.Delete(path);
		return true;
	}

	/// <summary>Adds the delivered / read ticks the send queue has for these reports (never throws).</summary>
	public static void AddTicks(IEnumerable<CampaignRunReport> reports, bool withRows)
	{
		try
		{
			Dictionary<string, AckCounts> all = SendQueue.Shared.CountAcksFor(null);
			foreach (CampaignRunReport report in reports)
			{
				if (report == null || report.Id == null || !all.TryGetValue(report.Id, out AckCounts counts) || counts.Tracked == 0)
				{
					continue;
				}
				report.Tracked = counts.Tracked;
				report.Delivered = counts.Delivered;
				report.Read = counts.Read;
				if (withRows && report.Rows != null)
				{
					Dictionary<string, int> byTarget = SendQueue.Shared.AcksByTarget(report.Id);
					foreach (CampaignRunRow row in report.Rows)
					{
						if (row != null && byTarget.TryGetValue(SendQueue.AckTarget(row.Target), out int ack))
						{
							row.Ack = ack;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun.Ticks", ex);
		}
	}

	/// <summary>Newest first, without the per-number rows.</summary>
	public static List<CampaignRunReport> List(string dataFolder, int max)
	{
		List<CampaignRunReport> list = new List<CampaignRunReport>();
		foreach (FileInfo file in new DirectoryInfo(Folder(dataFolder)).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).Take(Math.Max(1, max)))
		{
			try
			{
				CampaignRunReport report = JsonConvert.DeserializeObject<CampaignRunReport>(File.ReadAllText(file.FullName));
				if (report != null && ValidId(report.Id))
				{
					report.Rows = null;
					list.Add(report);
				}
			}
			catch (Exception)
			{
			}
		}
		return list;
	}
}
