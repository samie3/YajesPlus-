using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// Campaigns that were still sending when the app stopped (crash, power loss, Windows restart, the app closed in the
/// middle), read from the crash-safe sending queue (SendQueue). The Web UI shows them on Home and on the campaign page
/// with "Resume campaign" and "Discard" (state field "interrupted", commands "send-queue.*").
/// </summary>
public partial class YajesForm
{
	private List<SendQueueCampaign> interruptedCampaigns = new List<SendQueueCampaign>();

	private bool sendQueuePruned;

	/// <summary>Reads the list again (off the UI thread) and pushes it to the page. Safe to call from any thread.</summary>
	internal void RefreshInterruptedCampaigns()
	{
		if (IsDisposed)
		{
			return;
		}
		string runningId = null;
		try
		{
			runningId = activeRun?.QueueId;
		}
		catch (Exception)
		{
		}
		Task.Run(delegate
		{
			List<SendQueueCampaign> list;
			try
			{
				if (!sendQueuePruned)
				{
					sendQueuePruned = true;
					SendQueue.Shared.Prune(TimeSpan.FromDays(30));
				}
				list = SendQueue.Shared.ListInterrupted(runningId);
			}
			catch (Exception ex)
			{
				Utils.LogError("SendQueue.List", ex);
				list = new List<SendQueueCampaign>();
			}
			try
			{
				if (!IsDisposed && IsHandleCreated)
				{
					BeginInvoke(new Action(delegate
					{
						interruptedCampaigns = list;
						PushWebState();
					}));
				}
			}
			catch (Exception)
			{
			}
		});
	}

	private object InterruptedForWeb()
	{
		string runningId = activeRun?.QueueId;
		return interruptedCampaigns.Where(c => c.Id != runningId).Select(c => new
		{
			id = c.Id,
			kind = c.Kind,
			name = c.Name,
			total = c.Total,
			sent = c.Sent,
			left = c.Pending,
			interrupted = c.Interrupted,
			other = c.Other,
			// 1.0.23: the user had paused it (or it stopped at the daily limit with recipients left).
			paused = c.Paused,
			at = c.UpdatedAt
		}).ToList();
	}

	private WebCommandResult ExecuteSendQueueCommand(string type, JObject payload)
	{
		string id = payload?.Value<string>("id") ?? "";
		switch (type)
		{
		case "send-queue.list":
			return new WebCommandResult { Data = new { campaigns = InterruptedForWeb() } };
		case "send-queue.discard":
			SendQueue.Shared.SetCampaignState(id, SendQueue.CampaignDiscarded);
			interruptedCampaigns = interruptedCampaigns.Where(c => c.Id != id).ToList();
			return new WebCommandResult { Data = new { ok = true }, After = PushWebState };
		case "send-queue.resume":
			return ResumeQueuedCampaign(id);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult ResumeQueuedCampaign(string id)
	{
		if (ActiveRunningCampaign() != null)
		{
			throw new InvalidOperationException(CampaignText("A campaign is sending now. Wait for it to finish or stop it first.", "توجد حملة قيد الإرسال الآن. انتظر انتهاءها أو أوقفها أولًا."));
		}
#if !STORE_EDITION
		FullThrowIfOfficialOpen();
#endif
		string kind = SendQueue.Shared.ReadKind(id);
		string json = SendQueue.Shared.ReadModel(id);
		if (string.IsNullOrEmpty(kind) || string.IsNullOrEmpty(json))
		{
			throw new InvalidOperationException(CampaignText("This campaign can no longer be resumed.", "لم يعد بالإمكان استئناف هذه الحملة."));
		}
		if (kind == "groups")
		{
			WASenderGroupTransModel model = JsonConvert.DeserializeObject<WASenderGroupTransModel>(json);
			return new WebCommandResult
			{
				Data = new { started = true },
				After = delegate
				{
					HookWhatsAppSession();
					WhatsAppSession.Find();
					RunGroup run = new RunGroup(model, this);
					run.ResumeFrom(id);
					StartRunInApp(run);
					RefreshInterruptedCampaigns();
				}
			};
		}
		WASenderSingleTransModel contacts = JsonConvert.DeserializeObject<WASenderSingleTransModel>(json);
		GeneralSettingsModel general = Config.GetSettings();
		return new WebCommandResult
		{
			Data = new { started = true },
			After = delegate
			{
				HookWhatsAppSession();
				PrepareWhatsAppFor(general != null && general.browserType == 2 ? contacts.selectedAccounts : null);
				RunSingle run = new RunSingle(contacts, this);
				run.ResumeFrom(id);
				StartRunInApp(run);
				RefreshInterruptedCampaigns();
			}
		};
	}
}
