using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Models;
using WASender.enums;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// What a campaign run (RunSingle for contacts, RunGroup for groups) needs from the crash-safe SendQueue: write the
/// campaign before the first message, skip recipients already handled before a restart, write "sending" before each
/// message and the result after it, and close the campaign when the user stopped it or it finished.
/// The queue is a safety net: when it cannot be written (disk full, no access) it switches itself off and the campaign
/// is sent as before.
/// </summary>
internal sealed class CampaignRunQueue
{
	internal sealed class Recipient
	{
		public object Key;

		public string Target;

		public string Name;

		public SendStatusModel Status;
	}

	private sealed class ByReference : IEqualityComparer<object>
	{
		public new bool Equals(object x, object y) => ReferenceEquals(x, y);

		public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
	}

	internal const string TextSeparator = "\u001e";

	private readonly CampaignRunMonitor monitor;

	private readonly HashSet<object> interrupted = new HashSet<object>(new ByReference());

	private SendJournal journal;

	private bool opened;

	public CampaignRunQueue(CampaignRunMonitor monitor)
	{
		this.monitor = monitor;
	}

	/// <summary>Set before the run starts to continue a campaign from the queue instead of starting a new one.</summary>
	public string ResumeId { get; set; }

	public string Id => ResumeId ?? monitor.Id;

	public bool IsResume => ResumeId != null;

	/// <summary>Writes the campaign and all recipients (or, on a resume, gives already handled recipients their result
	/// back). Safe to call more than once; only the first call does anything.</summary>
	public void Open(string kind, string name, Func<string> modelJson, IList<Recipient> recipients)
	{
		if (opened)
		{
			return;
		}
		opened = true;
		try
		{
			journal = SendQueue.Shared.Begin(Id, kind, name ?? "", IsResume ? "" : modelJson(), recipients.Select(r => new SendTarget(r.Target ?? "", r.Name ?? "")).ToList());
			for (int i = 0; i < recipients.Count; i++)
			{
				SendItem item = journal.Item(i);
				Recipient recipient = recipients[i];
				if (item == null || recipient?.Status == null || item.State == SendQueue.Pending)
				{
					continue;
				}
				recipient.Status.isDone = true;
				if (item.State == SendQueue.Sent)
				{
					recipient.Status.sendStatusEnum = SendStatusEnum.Success;
				}
				else if (item.State == SendQueue.Interrupted)
				{
					recipient.Status.sendStatusEnum = SendStatusEnum.Failed;
					interrupted.Add(recipient.Key);
				}
				else
				{
					recipient.Status.sendStatusEnum = Enum.TryParse(item.Reason, out SendStatusEnum reason) ? reason : SendStatusEnum.Failed;
				}
				foreach (string text in (item.Texts ?? "").Split(new[] { TextSeparator }, StringSplitOptions.RemoveEmptyEntries))
				{
					monitor.RecordText(recipient.Key, text);
				}
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("SendQueue.Open", ex);
			journal = null;
		}
		YajesForm.Current?.RefreshInterruptedCampaigns();
	}

	/// <summary>True when this recipient was sent, failed, skipped or interrupted before: never send to it again.</summary>
	public bool Settled(int index)
	{
		return journal != null && journal.IsSettled(index);
	}

	/// <summary>Claims the recipient right before its message goes out. False only when the queue says it was already
	/// claimed (never send then). Without a working queue the old behaviour stays (send).</summary>
	public bool BeforeSend(int index, string account = "")
	{
		if (journal == null)
		{
			return true;
		}
		try
		{
			return journal.BeforeSend(index, account);
		}
		catch (Exception ex)
		{
			Utils.LogError("SendQueue.BeforeSend", ex);
			journal = null;
			return true;
		}
	}

	/// <summary>1.0.23: Pause survives a restart (the "Campaign not finished" card says it was paused).</summary>
	public void SetPaused(bool paused)
	{
		if (journal == null)
		{
			return;
		}
		try
		{
			SendQueue.Shared.SetPaused(journal.CampaignId, paused);
		}
		catch (Exception ex)
		{
			Utils.LogError("SendQueue.Paused", ex);
		}
	}

	public void After(int index, object key, SendStatusModel status)
	{
		if (journal == null || status == null || !status.isDone)
		{
			return;
		}
		try
		{
			string reason = status.sendStatusEnum.ToString();
			List<string> texts = monitor.TextsFor(key);
			string outcome = CampaignRunMonitor.Outcome(reason);
			if (outcome == "sent" && texts.Count == 0)
			{
				outcome = "failed";
				reason = "NotSent";
			}
			journal.After(index, outcome == "sent" ? SendQueue.Sent : outcome == "skipped" ? SendQueue.Skipped : SendQueue.Failed, reason, string.Join(TextSeparator, texts));
		}
		catch (Exception ex)
		{
			Utils.LogError("SendQueue.After", ex);
			journal = null;
		}
	}

	/// <summary>The sending loop ended. Stopped by the user: closed as "stopped". Ended because the app is closing in the
	/// middle (released without a stop): left open, so it is offered for resume next time. Otherwise "finished".</summary>
	public void Finish(bool released)
	{
		if (journal == null || released && !monitor.StopRequested)
		{
			return;
		}
		Close(monitor.StopRequested);
	}

	/// <summary>The run was released: a campaign the user cancelled or stopped is closed in the queue.</summary>
	public void Release()
	{
		if (journal != null && monitor.StopRequested)
		{
			Close(stopped: true);
		}
	}

	private void Close(bool stopped)
	{
		try
		{
			journal.Finish(stopped);
		}
		catch (Exception ex)
		{
			Utils.LogError("SendQueue.Finish", ex);
		}
		journal = null;
		YajesForm.Current?.RefreshInterruptedCampaigns();
	}

	public bool WasInterrupted(object key)
	{
		return key != null && interrupted.Count > 0 && interrupted.Contains(key);
	}
}
