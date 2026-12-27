using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json;
using WASender;
using WASender.enums;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// The crash-safe sending queue (SendQueue) and the number check before sending, for contact campaigns.
/// The check used to open the old "Quick filter" window; it now runs inside the campaign run page, which shows its
/// progress and a "Skip the check and send" button.
/// </summary>
public partial class RunSingle
{
	private CampaignRunQueue sendQueue;

	private CampaignRunQueue SendQueueFor => sendQueue ??= new CampaignRunQueue(runMonitor);

	private bool precheckActive;

	private bool precheckSkip;

	private int precheckDone;

	private int precheckTotal;

	/// <summary>Continue a campaign from the sending queue (after a crash or restart) instead of starting a new one.</summary>
	internal void ResumeFrom(string campaignId)
	{
		SendQueueFor.ResumeId = campaignId;
	}

	internal string QueueId => SendQueueFor.Id;

	/// <summary>Writes the campaign and every recipient to the queue before anything is sent. On a resume, recipients
	/// that were already handled get their result back and are never sent to again.</summary>
	private void OpenSendJournal()
	{
		List<ContactModel> contacts = wASenderSingleTransModel.contactList ?? new List<ContactModel>();
		List<CampaignRunQueue.Recipient> recipients = new List<CampaignRunQueue.Recipient>();
		foreach (ContactModel contact in contacts)
		{
			if (contact != null)
			{
				contact.sendStatusModel ??= new SendStatusModel();
			}
			recipients.Add(new CampaignRunQueue.Recipient { Key = contact, Target = contact?.number, Name = contact?.name, Status = contact?.sendStatusModel });
		}
		SendQueueFor.Open("contacts", wASenderSingleTransModel.CampaignName, () => JsonConvert.SerializeObject(wASenderSingleTransModel), recipients);
	}

	private bool QueueSettled(int index) => SendQueueFor.Settled(index);

	private bool QueueBeforeSend(int index, string account = "") => SendQueueFor.BeforeSend(index, account);

	private void QueuePaused(bool paused) => SendQueueFor.SetPaused(paused);

	private void QueueAfter(int index, ContactModel contact) => SendQueueFor.After(index, contact, contact?.sendStatusModel);

	// 1.0.23: a run that stopped at the daily limit stays open in the queue (offered for resume), like a release.
	private void QueueFinish() => SendQueueFor.Finish(runReleased || dailyLimitStop);

	private void QueueRelease() => SendQueueFor.Release();

	private bool QueueInterrupted(ContactModel contact) => SendQueueFor.WasInterrupted(contact);

	// ----- Number check before sending ("Skip numbers not on WhatsApp") -----

	string ICampaignRunEngine.QueueId => QueueId;

	bool ICampaignRunEngine.Checking => precheckActive;

	int ICampaignRunEngine.CheckedCount => precheckDone;

	int ICampaignRunEngine.CheckTotal => precheckTotal;

	void ICampaignRunEngine.SkipCheck()
	{
		precheckSkip = true;
	}

	private async void StartPrecheck()
	{
		if (precheckActive)
		{
			return;
		}
		List<ContactModel> contacts = (wASenderSingleTransModel.contactList ?? new List<ContactModel>())
			.Where(c => c != null && (c.sendStatusModel == null || !c.sendStatusModel.isDone)).ToList();
		WireControl();
		precheckActive = true;
		precheckSkip = false;
		precheckDone = 0;
		precheckTotal = contacts.Count;
		bool skipped = false;
		try
		{
			skipped = !await CheckNumbersAsync(contacts);
		}
		catch (Exception ex)
		{
			Utils.LogError("RunSingle.Precheck", ex);
			skipped = true;
		}
		precheckActive = false;
		if (runReleased || runMonitor.StopRequested)
		{
			return;
		}
		if (skipped)
		{
			foreach (ContactModel contact in contacts)
			{
				contact.sendStatusModel.sendStatusEnum = SendStatusEnum.NotStarted;
			}
		}
		isSkippedNumberCHecking = skipped;
		btnStartClick();
	}

	/// <summary>Checks which numbers are on WhatsApp, in batches with the campaign's pause between them (as the old
	/// Quick filter did). Returns false when the user skipped the check, or when the check cannot run (then the campaign
	/// sends without it, and a number without WhatsApp is still found when its message is sent).</summary>
	private async Task<bool> CheckNumbersAsync(List<ContactModel> contacts)
	{
		WebView2 wv = null;
		if (generalSettingsModel.browserType == 1)
		{
			if (!WAPIHelper.IsWAPIInjected(driver))
			{
				_ = ProjectCommon.injectWapi(driver);
			}
			await Task.Delay(1000);
		}
		else if (generalSettingsModel.browserType == 2)
		{
			// The account that sends (the old code asked whichever tab was selected).
			wv = SendingViews().Select(view => view.webView21).FirstOrDefault(view => view != null && !view.IsDisposed)
				?? Utils.GetActiveWebView(browser ?? Utils.waSenderBrowser);
			if (!await WaJs.EnsureAsync(wv))
			{
				// Before 1.0.15 this used the vendor check, which answers "not on WhatsApp" for every number when it
				// fails. Better to send without the check than to drop every recipient.
#if STORE_EDITION
				logger.WriteLog("Number check not available; sending without it.");
#else
				logger.WriteLog("Number check not available (WhatsApp Web helper did not load); sending without it.");
#endif
				return false;
			}
		}
		foreach (ContactModel contact in contacts)
		{
			contact.sendStatusModel ??= new SendStatusModel();
			if (contact.number.Contains("@uid"))
			{
				contact.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
				contact.isBusiness = false;
				precheckDone++;
			}
			else
			{
				contact.number = Utils.sanitizeNumber(contact.number);
			}
		}
		int batch = Math.Max(1, Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessages));
		int from = Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesFrom);
		int to = Convert.ToInt32(wASenderSingleTransModel.settings.delayAfterMessagesTo);
		List<List<ContactModel>> batches = contacts.Where(c => !c.number.Contains("@uid")).Chunk(batch).Select(b => b.ToList()).ToList();
		for (int b = 0; b < batches.Count; b++)
		{
			if (precheckSkip)
			{
				return false;
			}
			if (runReleased || runMonitor.StopRequested)
			{
				return true;
			}
			List<ContactModel> part = batches[b];
			if (generalSettingsModel.browserType == 2)
			{
				foreach (ContactModel contact in part)
				{
					if (precheckSkip)
					{
						return false;
					}
					// 1.0.23: Pause holds the check too (before 1.0.23 Pause did nothing until sending began).
					if (!await control.HoldWhilePausedAsync() || runReleased || runMonitor.StopRequested)
					{
						return true;
					}
					if (precheckSkip)
					{
						return false;
					}
					WaJsResult.Check check = await WaJs.CheckAsync(wv, contact.number);
					ApplyCheck(contact, check);
					if (check.State == WaJsResult.NumberState.Unknown)
					{
						logger.WriteLog("Number check: no answer for " + contact.number + " (" + check.Why + "); it will be sent to.");
					}
					precheckDone++;
					await Task.Delay(Utils.getRandom(200, 500));
				}
			}
			else
			{
				List<NumberFilterFReturnModel> results = await WAPIHelper.validateNumber3(driver, part, from, to);
				for (int i = 0; i < part.Count; i++)
				{
					ContactModel contact = part[i];
					NumberFilterFReturnModel result = results != null && i < results.Count ? results[i] : null;
					if (result == null || result.status == 999 || (!string.IsNullOrEmpty(result.id) && result.id.EndsWith("@g.us")))
					{
						contact.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
						contact.isBusiness = false;
					}
					else if (result.numberExists)
					{
						contact.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
						contact.isBusiness = result.isBusiness;
					}
					else
					{
						contact.sendStatusModel.sendStatusEnum = SendStatusEnum.NotAvailable;
						contact.isBusiness = false;
					}
					precheckDone++;
				}
			}
			if (b < batches.Count - 1)
			{
				int wait = Utils.getRandom(from, to);
				for (int s = 0; s < wait * 4 && !precheckSkip && !runMonitor.StopRequested; s++)
				{
					await control.HoldWhilePausedAsync();
					await Task.Delay(250);
				}
			}
		}
		return !precheckSkip;
	}

	/// <summary>Only a clear "no account" from WhatsApp makes a number "Not on WhatsApp"; a number that could not be
	/// checked is sent to (its send then checks again).</summary>
	internal static void ApplyCheck(ContactModel contact, WaJsResult.Check check)
	{
		contact.sendStatusModel ??= new SendStatusModel();
		if (check.State == WaJsResult.NumberState.NotOnWhatsApp)
		{
			contact.sendStatusModel.sendStatusEnum = SendStatusEnum.NotAvailable;
			contact.isBusiness = false;
		}
		else
		{
			contact.sendStatusModel.sendStatusEnum = SendStatusEnum.Available;
			contact.isBusiness = check.State == WaJsResult.NumberState.OnWhatsApp && check.IsBusiness;
		}
	}
}
