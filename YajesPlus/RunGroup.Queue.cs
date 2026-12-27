using System;
using System.Collections.Generic;
using Models;
using Newtonsoft.Json;
using WASender.Models;

using WASender.enums;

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

	private volatile string whatsAppWait;

	private volatile string runProblem;

	string ICampaignRunEngine.WhatsAppWait => whatsAppWait;

	string ICampaignRunEngine.Problem => runProblem;

	private bool initTickBusy;

	private bool initPresented;

	private WaStage initLastStage = WaStage.Unknown;

	/// <summary>1.0.17: the init timer for the WhatsApp window, from one look at the page (WaJs / WaReadiness). The
	/// vendor check it replaces (WPPHelper.isWaInited) stopped for good after five page-loading errors.</summary>
	private async System.Threading.Tasks.Task InitTickWebView2Async()
	{
		if (initTickBusy)
		{
			return;
		}
		initTickBusy = true;
		try
		{
			Microsoft.Web.WebView2.WinForms.WebView2 view = GroupView();
			if (view == null || view.IsDisposed || view.CoreWebView2 == null)
			{
				return;
			}
			WaStage stage = await WaJs.StageAsync(view);
			if (stage != initLastStage)
			{
				SendDiagnostics.Write("connect", "group campaign, WhatsApp: " + stage);
				initLastStage = stage;
			}
			if (!WaReadiness.IsSignedIn(stage))
			{
				if (WaReadiness.NeedsUser(stage))
				{
					whatsAppWait = stage == WaStage.QrCode ? "qr" : "elsewhere";
#if STORE_EDITION
					runProblem = Strings.IsRTL() ? "اربط واتساب من هاتفك (أو اضغط \"استخدام هنا\") وستبدأ الحملة تلقائيًا." : "Link WhatsApp on your phone (or press \"Use here\"); the campaign starts by itself.";
#else
					runProblem = Strings.IsRTL() ? "امسح رمز QR بهاتفك (أو اضغط \"استخدام هنا\") وستبدأ الحملة تلقائيًا." : "Scan the QR code with your phone (or press \"Use here\"); the campaign starts by itself.";
#endif
					if (runBrowserPresenter != null && !initPresented)
					{
						initPresented = true;
						runBrowserPresenter?.Invoke(browser);
					}
				}
				return;
			}
			whatsAppWait = null;
			runProblem = null;
			ChangeInitStatus(InitStatusEnum.Initialised);
			timerInitChecker.Stop();
			initBackgroundWorker();
			Activate();
			startAutoRun();
		}
		catch (Exception ex)
		{
			SendDiagnostics.Write("connect", "group campaign check failed, trying again: " + ex.GetType().Name);
		}
		finally
		{
			initTickBusy = false;
		}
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

	private bool QueueBeforeSend(int index) => SendQueueFor.BeforeSend(index);

	private void QueueAfter(int index, GroupModel group)
	{
		if (group != null)
		{
			SendQueueFor.After(index, group, group.sendStatusModel);
		}
	}

	private void QueueFinish() => SendQueueFor.Finish(runReleased || dailyLimitStop);

	private void QueueRelease() => SendQueueFor.Release();

	private bool QueueInterrupted(GroupModel group) => SendQueueFor.WasInterrupted(group);
}
