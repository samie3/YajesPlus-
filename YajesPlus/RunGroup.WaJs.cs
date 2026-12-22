using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Models;
using WASender;
using WASender.enums;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// 1.0.21: group campaigns send through wa-js like contacts do (RunSingle.Ready.cs SendWholeWithWaJsAsync): the bridge
/// checks the group first (no such group, left or removed, only admins send), then every part (text, files, polls)
/// waits for WhatsApp's confirmation and is remembered for the delivered / read ticks under the group id. A group is
/// marked Sent only when its message went out; otherwise Failed, GroupNotFound or CantSend_Group_Admin_Only_Or_Removed.
/// The old vendor path (SendMessagetoGroup) is kept for: wa-js not ready, the first part could not start, buttons the
/// bridge cannot send, and "tag everyone" (mentions are only in the vendor helpers).
/// </summary>
public partial class RunGroup
{
	/// <summary>Why the last group message was not sent (a SendStatusEnum name), or null when it was.</summary>
	private string groupFailure;

	private static string Say(string english, string arabic)
	{
		return Strings.IsRTL() ? arabic : english;
	}

	/// <summary>The message text for this group: variables filled ([name] = the group's name), buttons as text on
	/// WhatsApp Web (round 3, ButtonFallback).</summary>
	private string GroupText(MesageModel message, GroupModel item, out bool buttonsLeft)
	{
		string nameForVariables = null;
		if ((MessageVariables.UsesName(message.longMessage) || (message.files != null && message.files.Any((FilesModel f) => f != null && MessageVariables.UsesName(f.Caption)))) && !string.IsNullOrEmpty(item.Name))
		{
			nameForVariables = item.Name;
		}
		string text = ProjectCommon.ReplaceKeyMarker(message.longMessage, null, nameForVariables) ?? "";
		buttonsLeft = message.buttons != null && message.buttons.Count() > 0;
		if (buttonsLeft && generalSettingsModel.browserType == 2)
		{
			text = ButtonFallback.Compose(text, message.buttons[0]);
			buttonsLeft = false;
		}
		return text;
	}

	/// <summary>
	/// Sends one message to one group. Returns null when it went out, otherwise the status the group gets
	/// (SendStatusEnum name). wa-js first when it can; the old path only when nothing went out through wa-js.
	/// </summary>
	private async Task<string> SendToGroupAsync(MesageModel message, GroupModel item, WebView2 wv, bool isFirstMessage)
	{
		groupFailure = null;
		bool recorded = false;
		if (UseWaJs())
		{
			string text = GroupText(message, item, out bool buttonsLeft);
			if (!buttonsLeft && RunSingle.WaJsCanSendWhole(message, ignoreButtons: true))
			{
				bool? whole = await SendGroupWithWaJsAsync(message, item, wv, text, () => recorded = true);
				if (whole == true)
				{
					return null;
				}
				if (whole == false)
				{
					return groupFailure ?? "Failed";
				}
			}
			// Nothing went out through wa-js: the old path sends the whole message, after its own "can send" look.
			if (!item.CanSend.HasValue && !WPPHelper.GetGroup__x_canSend(wv, item.GroupId))
			{
				return "CantSend_Group_Admin_Only_Or_Removed";
			}
		}
		try
		{
			SendMessagetoGroup(message, item, wv, isFirstMessage, recordText: !recorded);
			return null;
		}
		catch (Exception ex)
		{
			logger.WriteLog("Group send failed (" + item.Name + "): " + ex.Message);
			return "Failed";
		}
	}

	/// <summary>wa-js sends only in the WhatsApp window (browser type 2) and without "tag everyone".</summary>
	private bool UseWaJs()
	{
		return generalSettingsModel != null && generalSettingsModel.browserType == 2 && !wASenderGroupTransModel.tagAll;
	}

	/// <summary>
	/// Text, files and polls of one message to a group through wa-js, each confirmed by WhatsApp. True: everything
	/// went out. Null: nothing went out and the old path may send the whole message (wa-js not ready, or the first part
	/// could not start). False: the group gets <see cref="groupFailure"/> (the group check said no, or a part that may
	/// have gone out was not confirmed; nothing is ever sent twice).
	/// </summary>
	private async Task<bool?> SendGroupWithWaJsAsync(MesageModel message, GroupModel item, WebView2 wv, string text, Action onFirstSent)
	{
		string groupId = item.GroupId ?? "";
		if (groupId.IndexOf("@g.us", StringComparison.OrdinalIgnoreCase) < 0)
		{
			// A row typed by hand with a name only: the old path looks it up.
			return null;
		}
		WaJs.Readiness ready = await WaJs.EnsureDetailedAsync(wv, 15000);
		if (!ready.Ready)
		{
			logger.WriteLog("WhatsApp Web helper not ready (" + ready.Stage + "); old sending path for group " + item.Name);
			SendDiagnostics.Write("send", "wa-js not ready for a group (" + ready.Stage + ", " + ready.Detail + "): old path");
			return null;
		}
		int sentParts = 0;
		bool textInCaption = false;
		// True: sent. False: stop (groupFailure says why) or fall back (sentParts == 0 and groupFailure null).
		async Task<bool> Handle(Task<WaJsResult.Send> sending, string what)
		{
			WaJsResult.Send result = await sending;
			switch (result.State)
			{
			case WaJsResult.SendState.Sent:
				if (sentParts == 0)
				{
					runMonitor.RecordText(item, text ?? "");
					onFirstSent?.Invoke();
				}
				// Delivered / read ticks of group messages, kept under the group id (SendQueue.AckTarget keeps "@g.us").
				WaJs.RecordSent(runMonitor?.Id, groupId, result);
				sentParts++;
				return true;
			case WaJsResult.SendState.NotOnWhatsApp:
				groupFailure = sentParts == 0 ? WaJsResult.GroupStatus(result.Why) : "Failed";
				logger.WriteLog("Group " + item.Name + " cannot be sent to: " + (result.Why ?? "no"));
				SendDiagnostics.Write("send", "group check said no (" + (result.Why ?? "") + ")");
				return false;
			case WaJsResult.SendState.FailedBeforeSend:
				if (sentParts == 0)
				{
					logger.WriteLog("Group check failed for " + item.Name + " (" + result.Why + "); old sending path.");
					return false;
				}
				groupFailure = "Failed";
				runProblem = Say("A message part could not be sent to a group (" + what + "). The group is marked Failed and will not be sent to again.", "تعذر إرسال جزء من الرسالة إلى مجموعة (" + what + "). سُجّلت المجموعة كفاشلة ولن يُرسل إليها مرة أخرى.");
				return false;
			default:
				groupFailure = "Failed";
				runProblem = Say("WhatsApp did not confirm a message to a group. That group is marked Failed and will not be sent to again.", "لم يؤكد واتساب إرسال رسالة إلى مجموعة. سُجّلت المجموعة كفاشلة ولن يُرسل إليها مرة أخرى.");
				logger.WriteLog("Group send not confirmed for " + item.Name + ": " + result.Why);
				return false;
			}
		}
		bool? Stopped()
		{
			return groupFailure != null || sentParts > 0 ? false : (bool?)null;
		}
		foreach (FilesModel source in MessageVariables.CloneFiles(message.files))
		{
			if (source == null || string.IsNullOrWhiteSpace(source.filePath))
			{
				continue;
			}
			if (!File.Exists(source.filePath))
			{
				SendDiagnostics.Write("send", "attachment missing on disk: " + Path.GetFileName(source.filePath));
				logger.WriteLog("Attachment not found: " + source.filePath);
				continue;
			}
			string caption = source.attachWithMainMessage ? text : (source.Caption != null ? ProjectCommon.ReplaceKeyMarker(source.Caption, null, string.IsNullOrEmpty(item.Name) ? null : item.Name) : "");
			if (source.attachWithMainMessage)
			{
				textInCaption = true;
			}
			RunSingle.FilePart part = RunSingle.BuildFilePart(source, caption);
			if (!await Handle(WaJs.SendFileAsync(wv, groupId, part.DataUrl, part.Type, part.Ptt ? "" : part.Caption, part.FileName, part.Mime, part.Ptt, SendTyping.ForText(part.Ptt ? "" : part.Caption)), part.Type))
			{
				return Stopped();
			}
			if (part.Ptt && !string.IsNullOrEmpty(part.Caption) && !source.attachWithMainMessage)
			{
				if (!await Handle(WaJs.SendTextAsync(wv, groupId, part.Caption, !generalSettingsModel.disableLinkPreview, SendTyping.ForText(part.Caption)), "text"))
				{
					return Stopped();
				}
			}
			if (source.attachWithMainMessage && part.Ptt && !string.IsNullOrEmpty(text))
			{
				textInCaption = false;
			}
			await Task.Delay(Utils.getRandom(1200, 2500));
		}
		if (!textInCaption && !string.IsNullOrEmpty(text))
		{
			if (!await Handle(WaJs.SendTextAsync(wv, groupId, text, !generalSettingsModel.disableLinkPreview, SendTyping.ForText(text)), "text"))
			{
				return Stopped();
			}
		}
		foreach (PollModel poll in message.polls ?? new List<PollModel>())
		{
			if (poll == null)
			{
				continue;
			}
			await Task.Delay(Utils.getRandom(600, 1200));
			if (!await Handle(WaJs.SendPollAsync(wv, groupId, poll.PollName, (poll.Options ?? new List<string>()).ToArray(), poll.selectableCount, SendTyping.ForText(poll.PollName)), "poll"))
			{
				return Stopped();
			}
		}
		return sentParts > 0 ? true : (bool?)null;
	}

	/// <summary>The status a group gets for a message that was not sent (a SendStatusEnum name).</summary>
	private static SendStatusEnum GroupStatusOf(string failure)
	{
		return Enum.TryParse(failure ?? "", out SendStatusEnum status) ? status : SendStatusEnum.Failed;
	}
}
