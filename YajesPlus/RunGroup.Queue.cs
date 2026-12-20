using System.Collections.Generic;
using Models;
using Newtonsoft.Json;
using WASender.Models;

namespace YajesPlus;

/// <summary>The crash-safe sending queue (SendQueue) for group campaigns; see CampaignRunQueue.</summary>
public partial class RunGroup
{
	private CampaignRunQueue sendQueue;

	private CampaignRunQueue SendQueueFor => sendQueue ??= new CampaignRunQueue(runMonitor);

	/// <summary>Continue a campaign from the sending queue (after a crash or restart) instead of starting a new one.</summary>
	internal void ResumeFrom(string campaignId)
	{
		SendQueueFor.ResumeId = campaignId;
	}

	internal string QueueId => SendQueueFor.Id;

	string ICampaignRunEngine.QueueId => QueueId;

	// Group campaigns have no number check before sending.
	bool ICampaignRunEngine.Checking => false;

	int ICampaignRunEngine.CheckedCount => 0;

	int ICampaignRunEngine.CheckTotal => 0;

	void ICampaignRunEngine.SkipCheck()
	{
	}

	private void OpenSendJournal()
	{
		List<CampaignRunQueue.Recipient> recipients = new List<CampaignRunQueue.Recipient>();
		foreach (GroupModel group in wASenderGroupTransModel.groupList ?? new List<GroupModel>())
		{
			if (group != null)
			{
				group.sendStatusModel ??= new SendStatusModel();
			}
			recipients.Add(new CampaignRunQueue.Recipient { Key = group, Target = group?.GroupId, Name = group?.Name, Status = group?.sendStatusModel });
		}
		SendQueueFor.Open("groups", wASenderGroupTransModel.CampaignName, () => JsonConvert.SerializeObject(wASenderGroupTransModel), recipients);
	}

	private bool QueueSettled(int index) => SendQueueFor.Settled(index);

	private void QueueBeforeSend(int index) => SendQueueFor.BeforeSend(index);

	private void QueueAfter(int index, GroupModel group)
	{
		if (group != null)
		{
			SendQueueFor.After(index, group, group.sendStatusModel);
		}
	}

	private void QueueFinish() => SendQueueFor.Finish(runReleased);

	private void QueueRelease() => SendQueueFor.Release();

	private bool QueueInterrupted(GroupModel group) => SendQueueFor.WasInterrupted(group);

	/// <summary>THE status of a group (run page, results and queue all read this one).</summary>
	private string QueueStatus(GroupModel group) => SendQueueFor.StatusOf(group, group?.sendStatusModel);

	/// <summary>True while the group sending loop runs.</summary>
	bool ICampaignRunEngine.Sending => worker != null && worker.IsBusy;
}
