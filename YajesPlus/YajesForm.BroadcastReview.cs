using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus
{

	/// <summary>
	/// 1.0.21: the review before a Broadcast campaign starts (broadcast.review, the same screen as Campaigns and Send)
	/// and "Send a test to me" for a Broadcast campaign or the editor (broadcast.test-send). The counts follow
	/// BroadcastRunCampaign: it resumes at the pause point, an empty target is skipped, a number in the Safety Center
	/// cooldown or on the opt-out list is skipped, and a Status campaign is one post that needs an image.
	/// </summary>
	public partial class YajesForm
	{
		private static bool BroadcastIsKind(BroadcastCampaign campaign, string kind)
		{
			return string.Equals(campaign?.Kind, kind, StringComparison.Ordinal);
		}

		private static bool BroadcastIsResume(BroadcastCampaign campaign)
		{
			return string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal)
				|| string.Equals(campaign.Status, BroadcastPaused, StringComparison.Ordinal);
		}

		/// <summary>The opt-out list (block list) as digit keys, the way RunSingle and the Campaigns review read it.</summary>
		private static HashSet<string> BroadcastOptOuts()
		{
			try
			{
				return new HashSet<string>((Config.getAllBlockListes() ?? new List<string>()).Select(DigitsKey), StringComparer.Ordinal);
			}
			catch (Exception ex)
			{
				Utils.LogError("Broadcast.OptOuts", ex);
				return new HashSet<string>(StringComparer.Ordinal);
			}
		}

		private static bool BroadcastIsOptedOut(HashSet<string> optOuts, string target)
		{
			return optOuts.Count > 0 && optOuts.Contains(DigitsKey(target));
		}

		// ----- Review ------------------------------------------------------------------------------------

		private object BroadcastReview(JObject payload)
		{
			BroadcastStore store = BroadcastGetStore();
			BroadcastCampaign campaign = BroadcastFindCampaign(store, payload.Value<string>("id") ?? "");
			if (campaign == null)
			{
				throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
			}
			bool paused = SendGuardIsPaused();
			bool status = BroadcastIsKind(campaign, "status");
			bool numbers = BroadcastIsKind(campaign, "broadcast");
			bool resume = BroadcastIsResume(campaign);
			int total = 0;
			int sendable = 0;
			int optedOut = 0;
			int invalid = 0;
			int recent = 0;
			int start = 0;
			string sample = "";
			string attachKind = BroadcastAttachmentKind(campaign.Attach);
			if (status)
			{
				total = 1;
				sendable = attachKind == "image" ? 1 : 0;
			}
			else
			{
				List<string> targets = campaign.Targets ?? new List<string>();
				start = resume && campaign.Cursor > 0 && campaign.Cursor <= targets.Count ? campaign.Cursor : 0;
				HashSet<string> optOuts = numbers ? BroadcastOptOuts() : new HashSet<string>(StringComparer.Ordinal);
				for (int index = start; index < targets.Count; index++)
				{
					string target = (targets[index] ?? "").Trim();
					total++;
					if (target.Length == 0 || (numbers && !UsableTarget(target)))
					{
						invalid++;
					}
					else if (numbers && BroadcastIsOptedOut(optOuts, target))
					{
						optedOut++;
					}
					else if (numbers && !paused && SendGuardIsBlocked(target))
					{
						recent++;
					}
					else
					{
						sendable++;
						if (sample.Length == 0)
						{
							sample = target;
						}
					}
				}
			}
			if (attachKind == "file" && !status)
			{
				// The run stops at once on an attachment that is neither an image nor audio.
				sendable = 0;
			}

			// Broadcast daily cap: what is left today. The run pauses there until tomorrow.
			string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
			int sentToday = store.Daily != null && string.Equals(store.Daily.Date, today, StringComparison.Ordinal) ? store.Daily.Sent : 0;
			int cap = store.Settings.DailyCap;
			int capLeft = Math.Max(0, cap - sentToday);
			int todaySends = Math.Min(sendable, capLeft);

			// The same estimate as Campaigns (ReviewCampaign): the pace's average wait plus about 4 s per send, and its breaks.
			SendingPace pace = CurrentSendingPace();
			double wait = (pace.WaitFrom + pace.WaitTo) / 2.0 + 4.0;
			double pause = (pace.PauseFrom + pace.PauseTo) / 2.0;
			int pauses = pace.PauseEvery > 0 && todaySends > 0 ? (todaySends - 1) / pace.PauseEvery : 0;
			long estimate = (long)Math.Round(todaySends * wait + pauses * pause);

			List<string> notes = new List<string>();
			if (resume && start > 0 && !status)
			{
				notes.Add(BroadcastText(
					"Paused campaign: it resumes at number " + BroadcastNum(start + 1) + " of " + BroadcastNum(campaign.Targets.Count) + ". The first " + BroadcastNum(start) + " are done and not sent again.",
					"حملة متوقفة: تُستأنف من الرقم " + BroadcastNum(start + 1) + " من " + BroadcastNum(campaign.Targets.Count) + ". أول " + BroadcastNum(start) + " انتهت ولن يُرسل إليها مجددًا."));
			}
			if (capLeft <= 0)
			{
				notes.Add(BroadcastText(
					"Broadcast daily cap reached (" + BroadcastNum(cap) + "). Nothing is sent before tomorrow.",
					"بلغ البث حده اليومي (" + BroadcastNum(cap) + "). لن يُرسل شيء قبل الغد."));
			}
			else if (sendable > capLeft)
			{
				notes.Add(BroadcastText(
					"Broadcast cap left today: " + BroadcastNum(capLeft) + " of " + BroadcastNum(cap) + ". The campaign pauses after " + BroadcastNum(capLeft) + "; the time shown is for those.",
					"المتبقي من حد البث اليوم: " + BroadcastNum(capLeft) + " من " + BroadcastNum(cap) + ". تتوقف الحملة بعد " + BroadcastNum(capLeft) + "، والوقت المعروض لها."));
			}
			else
			{
				notes.Add(BroadcastText(
					"Broadcast cap left today: " + BroadcastNum(capLeft) + " of " + BroadcastNum(cap) + ".",
					"المتبقي من حد البث اليوم: " + BroadcastNum(capLeft) + " من " + BroadcastNum(cap) + "."));
			}
			if (!paused && SendGuardDailyCapReached())
			{
				notes.Add(BroadcastText(
					"The Safety Center daily cap is reached. The campaign pauses until tomorrow.",
					"بلغ الحد اليومي في مركز الأمان. تتوقف الحملة حتى الغد."));
			}
			if (numbers && store.Settings.ValidateNumbers && sendable > 0)
			{
				notes.Add(BroadcastText(
					"Each number is checked on WhatsApp while sending. Numbers without WhatsApp are skipped then.",
					"يُتحقق من كل رقم في واتساب أثناء الإرسال، ويُتجاوز الرقم غير المسجل في واتساب."));
			}
			if (attachKind == "file" && !status)
			{
				notes.Add(BroadcastText("The attachment must be an image or audio file.", "يجب أن يكون المرفق صورة أو ملف صوت."));
			}
			if (status && attachKind != "image")
			{
				notes.Add(BroadcastText("Choose an image for the status.", "اختر صورة للحالة."));
			}

			object preview = null;
			try
			{
				string text;
				string to;
				if (status)
				{
					text = BroadcastRender(campaign.Message, campaign.Name, "");
					to = "";
				}
				else
				{
					string name = numbers ? sample : campaign.Name;
					text = BroadcastRender(campaign.Message, name, sample);
					to = sample;
				}
				List<object> files = new List<object>();
				if (campaign.Attach != null && attachKind.Length > 0)
				{
					files.Add(new { name = campaign.Attach.FileName ?? "", kind = attachKind == "file" ? "document" : attachKind });
				}
				// Audio goes out alone in a run (no text), so the preview shows only the file then.
				preview = new { text = attachKind == "audio" ? "" : text, to, files, polls = 0 };
			}
			catch (Exception ex)
			{
				Utils.LogError("Broadcast.ReviewPreview", ex);
			}

			return new
			{
				audience = status ? "status" : (numbers ? "contacts" : "groups"),
				total,
				sendable,
				skipped = new { optedOut, duplicate = 0, invalid, recent },
				paused,
				messages = 1,
				perRecipient = 1,
				estimateSeconds = estimate,
				pace = PaceView(pace),
				accounts = ReviewAccountNames(new JObject()),
				notes,
				preview
			};
		}

		private static string BroadcastNum(int value)
		{
			return value.ToString(CultureInfo.InvariantCulture);
		}

		// ----- Send a test to me -------------------------------------------------------------------------

		/// <summary>The campaign the test is for: the saved one, or what is typed in the editor (not saved).</summary>
		private BroadcastCampaign BroadcastTestCampaign(JObject payload)
		{
			BroadcastCampaign saved = BroadcastFindCampaign(BroadcastGetStore(), payload.Value<string>("id") ?? "");
			bool fromEditor = payload["message"] != null || payload["kind"] != null;
			if (!fromEditor)
			{
				if (saved == null)
				{
					throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
				}
				return saved;
			}
			string kind = BroadcastNormalizeKind(payload.Value<string>("kind") ?? saved?.Kind ?? "broadcast");
			return new BroadcastCampaign
			{
				Id = saved?.Id ?? "",
				Name = (payload.Value<string>("name") ?? saved?.Name ?? "").Trim(),
				Kind = kind,
				Message = payload.Value<string>("message") ?? saved?.Message ?? "",
				Targets = saved?.Targets ?? new List<string>(),
				Attach = BroadcastReadAttachment(payload, saved?.Attach, kind)
			};
		}

		private async Task<object> BroadcastTestSendAsync(JObject payload)
		{
			if (testSendBusy)
			{
				throw new InvalidOperationException(BroadcastText("A test is already being sent.", "يجري إرسال تجربة الآن."));
			}
			testSendBusy = true;
			try
			{
				BroadcastCampaign campaign = BroadcastTestCampaign(payload);
				bool status = BroadcastIsKind(campaign, "status");
				bool numbers = BroadcastIsKind(campaign, "broadcast");
				string attachKind = BroadcastAttachmentKind(campaign.Attach);
				if (status && attachKind != "image")
				{
					throw new InvalidOperationException(BroadcastText("Choose an image for the status.", "اختر صورة للحالة."));
				}
				if (attachKind == "file")
				{
					throw new InvalidOperationException(BroadcastText("The attachment must be an image or audio file.", "يجب أن يكون المرفق صورة أو ملف صوت."));
				}
				if (string.IsNullOrWhiteSpace(campaign.Message) && campaign.Attach == null)
				{
					throw new InvalidOperationException(BroadcastText("Write your message or add an attachment first.", "اكتب رسالتك أو أضف مرفقًا أولًا."));
				}
				if (!string.Equals(webConnection, "connected", StringComparison.Ordinal))
				{
					throw new InvalidOperationException(BroadcastText("Connect WhatsApp first.", "اربط واتساب أولًا."));
				}
				WebView2 view = InboxResolveView();
				if (view == null)
				{
					throw new InvalidOperationException(BroadcastText("WhatsApp is not open. Open it, then try again.", "واتساب غير مفتوح. افتحه ثم حاول مجددًا."));
				}
				try
				{
					if (!await WPPHelper.isWPPinjected(view))
					{
						await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
						await Task.Delay(500);
					}
				}
				catch (Exception ex)
				{
					throw new InvalidOperationException(BroadcastText("WhatsApp is not ready: ", "واتساب غير جاهز: ") + ex.Message);
				}
				string own = "";
				try
				{
					own = InboxNormalizeNumber(await WPPHelper.getMyUserId(view));
				}
				catch (Exception ex)
				{
					Utils.LogError("Broadcast.TestOwn", ex);
				}
				if (string.IsNullOrEmpty(own))
				{
					throw new InvalidOperationException(BroadcastText("Your WhatsApp number could not be read. Check that WhatsApp is connected.", "تعذرت قراءة رقم واتساب الخاص بك. تأكد من أن واتساب متصل."));
				}

				// Filled in the way the run fills it: a number campaign uses the target as name and number, a group
				// campaign the campaign name. In the editor the sample name and number of the preview are used.
				string firstTarget = (campaign.Targets ?? new List<string>()).Select(item => (item ?? "").Trim()).FirstOrDefault(item => item.Length > 0 && (!numbers || UsableTarget(item))) ?? "";
				string sampleName = (payload.Value<string>("sampleName") ?? "").Trim();
				string sampleNumber = (payload.Value<string>("sampleNumber") ?? "").Trim();
				string number = sampleNumber.Length > 0 ? sampleNumber : (firstTarget.Length > 0 ? firstTarget : "+" + own);
				string name = sampleName.Length > 0 ? sampleName : (numbers ? number : campaign.Name);

				bool sent;
				try
				{
					if (status)
					{
						string caption = BroadcastRender(campaign.Message, campaign.Name, "");
						sent = await WPPHelper.SendAttachmentsync(view, EscapeJsSingleQuote(own), campaign.Attach.Base64, AuditRules.JsAnyQuote(campaign.Attach.FileName), EscapeJsTemplate(caption), null);
					}
					else
					{
						// The run's send step (BroadcastDeliver) as a number campaign, to your own number.
						BroadcastCampaign mirror = new BroadcastCampaign
						{
							Name = campaign.Name,
							Kind = "broadcast",
							Message = campaign.Message,
							Attach = campaign.Attach
						};
						sent = await BroadcastDeliver(view, mirror, own, attachKind, name, number);
					}
				}
				catch (Exception ex)
				{
					Utils.LogError("Broadcast.TestSend", ex);
					sent = false;
				}
				if (!sent)
				{
					throw new InvalidOperationException(BroadcastText("The test could not be sent. Check the WhatsApp connection and try again.", "تعذر إرسال التجربة. تحقق من اتصال واتساب وحاول مرة أخرى."));
				}
				GetStartedSave(state => state["testSentAt"] = DateTime.Now.ToString("o"));
				return new
				{
					sent = 1,
					skippedParts = 0,
					to = own.Length > 4 ? "…" + own.Substring(own.Length - 4) : own,
					sample = status ? "" : name
				};
			}
			finally
			{
				testSendBusy = false;
			}
		}
	}
}
