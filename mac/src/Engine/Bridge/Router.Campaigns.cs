using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using YajesPlus.Contacts;
using YajesPlus.Mac.Scheduling;
using YajesPlus.Mac.Sending;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Bridge;

/// <summary>Review and start of a campaign from the Send page or the Campaigns page (Windows YajesForm.Campaign.cs,
/// YajesForm.Launch19.cs): who gets it (numbers box, saved lists, picked contacts, all contacts), which message versions,
/// which accounts, now or later.</summary>
public sealed partial class Router
{
	private static readonly JsonSerializerSettings SelectionJson = new JsonSerializerSettings { ContractResolver = new CamelCasePropertyNamesContractResolver() };

	internal sealed class Recipients
	{
		public List<ParsedContact> Contacts = new List<ParsedContact>();

		public int Invalid;

		public int Duplicates;
	}

	/// <summary>Who the campaign goes to: the Send page's numbers box (recipients.text), or the audience picker's choice
	/// (recipients.mode / lists / add / remove, Windows AudienceSelection) resolved against the saved contacts and lists.</summary>
	internal Recipients ReadRecipients(JObject payload)
	{
		JObject recipients = payload["recipients"] as JObject;
		string text = recipients?.Value<string>("text") ?? "";
		if (text.Trim().Length > 0)
		{
			return ParseRecipientText(text);
		}
		AudienceSelection selection = null;
		if (recipients != null && (recipients["mode"] != null || recipients["lists"] != null || recipients["add"] != null))
		{
			try
			{
				selection = recipients.ToObject<AudienceSelection>(JsonSerializer.Create(SelectionJson));
			}
			catch (Exception)
			{
				selection = null;
			}
		}
		if (selection == null)
		{
			throw new InvalidOperationException(T("Paste or import the numbers first, or choose who gets it.", "الصق الأرقام أو استوردها أولًا، أو اختر من يستلم الرسالة."));
		}
		// 1.0.28 (Windows 1.0.26): smart lists are worked out from the contacts as they are now, right before the send.
		ContactBook.RefreshRuleLists(force: true);
		List<ContactListMember> members = ContactLists.Resolve(selection, ContactBook.Members(), ContactBook.Lists());
		if (members.Count == 0)
		{
			throw new InvalidOperationException(T("Nobody is chosen yet. Choose a list, some contacts or All contacts.", "لم تختر أحدًا بعد. اختر قائمة أو بعض جهات الاتصال أو كل جهات الاتصال."));
		}
		Recipients result = new Recipients();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (ContactListMember member in members.Take(MaxNumbers))
		{
			string number = PhoneNormalizer.Normalize(member.Phone ?? "", PhoneRules.CountryCode, PhoneRules.AutoPrefix);
			if (number.Length == 0)
			{
				result.Invalid++;
				continue;
			}
			if (!seen.Add(number))
			{
				result.Duplicates++;
				continue;
			}
			result.Contacts.Add(new ParsedContact { Number = number, Name = member.Name ?? "" });
		}
		result.Invalid += Math.Max(0, members.Count - MaxNumbers);
		return result;
	}

	internal static Recipients ParseRecipientText(string text)
	{
		// WhatsApp ids pasted by mistake are not phone numbers here; they are counted as invalid.
		int ids = WhatsAppIdPattern.Matches(text).Count;
		text = WhatsAppIdPattern.Replace(text, " ");
		ContactParseResult parsed = ContactTextParser.Parse(text, null, MaxNumbers, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		return new Recipients { Contacts = parsed.Contacts, Invalid = parsed.Invalid + ids + parsed.OverLimit, Duplicates = parsed.Duplicates };
	}

	/// <summary>The message versions a campaign sends: the first one only (Send page "first message only", or rotation
	/// off), else every version that has text, in turn (Windows IsRotateMessages).</summary>
	internal static List<string> MessagesFor(JObject payload, bool firstOnly = false)
	{
		string[] saved = MacSettings.Current.Messages ?? new string[0];
		List<string> versions = saved.Where(m => !string.IsNullOrWhiteSpace(m)).ToList();
		bool rotate = !firstOnly && !(payload.Value<bool?>("firstMessageOnly") ?? false) && (payload.Value<bool?>("rotate") ?? true);
		if (versions.Count == 0)
		{
			return versions;
		}
		if (!rotate || versions.Count == 1)
		{
			// The first version with text (the Send page has only the first box).
			return new List<string> { string.IsNullOrWhiteSpace(saved.FirstOrDefault()) ? versions[0] : saved[0] };
		}
		return versions;
	}

	private sealed class Planned
	{
		public List<RunTarget> Targets = new List<RunTarget>();

		public int Recent;

		public int Duplicate;

		public int OptedOut;

		public int Sendable;
	}

	/// <summary>The number a message actually goes to, as one key: 0501234567, 501234567, 966501234567, +966 50 123 4567
	/// and 00966501234567 are one person (Windows 1.0.26 ContactLists.DistinctBySend, with this Mac's country code).</summary>
	internal static string SendKey(string number)
	{
		string sent = PhoneNormalizer.Normalize(number ?? "", PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		return sent.Length > 0 ? sent : RunOnce.Key(number);
	}

	/// <summary>Who is sent to and who is skipped (and why). Same order and rules as the run. 1.0.28: one message per
	/// person, whichever way (lists, smart lists, picked, typed, a schedule) the number came in and however it is written.</summary>
	private Planned Plan(Recipients recipients, DateTime utcNow)
	{
		MacSettings s = MacSettings.Current;
		HashSet<string> blocked = ContactBook.DoNotSend();
		HashSet<string> once = new HashSet<string>(StringComparer.Ordinal);
		Planned planned = new Planned { Duplicate = recipients.Duplicates };
		foreach (ParsedContact contact in recipients.Contacts)
		{
			string key = SendKey(contact.Number);
			if (key.Length > 0 && !once.Add(key))
			{
				planned.Duplicate++;
				continue;
			}
			RunTarget target = new RunTarget { Index = planned.Targets.Count, Target = contact.Number, Name = contact.Name ?? "" };
			string digits = PhoneNormalizer.Digits(contact.Number);
			if (blocked.Contains(digits))
			{
				target.State = RunTarget.Done;
				target.Outcome = "skipped";
				target.Reason = "BlockListed_Ignored";
				target.At = utcNow;
				planned.OptedOut++;
			}
			else if (s.SkipSent && SentHistory.Shared.SentWithin(contact.Number, s.SkipSentDays, utcNow))
			{
				target.State = RunTarget.Done;
				target.Outcome = "skipped";
				target.Reason = "SafeMode_Ignored";
				target.At = utcNow;
				planned.Recent++;
			}
			else
			{
				planned.Sendable++;
			}
			planned.Targets.Add(target);
		}
		return planned;
	}

	private object Review(JObject payload)
	{
		Recipients recipients = ReadRecipients(payload);
		List<string> messages = MessagesFor(payload);
		SendingPace pace = PaceOverride ?? CurrentPace();
		Planned planned = Plan(recipients, DateTime.UtcNow);
		RunTarget sample = planned.Targets.FirstOrDefault(t => t.State == RunTarget.Pending);
		object preview = null;
		if (messages.Count > 0)
		{
			preview = new
			{
				text = sample != null ? MessageVariables.Fill(messages[0], string.IsNullOrWhiteSpace(sample.Name) ? null : sample.Name, sample.Target, null, 1) : MessageVariables.Fill(messages[0], null, "", null, 1),
				to = sample != null ? (string.IsNullOrWhiteSpace(sample.Name) ? sample.Target : sample.Name) : "",
				files = new object[0],
				polls = 0
			};
		}
		List<string> chosen = (payload["accounts"] as JArray)?.Select(item => Convert.ToString(item)).ToList() ?? new List<string>();
		List<RunSender> senders = SendersFor(chosen, required: false);
		return new
		{
			audience = "contacts",
			total = recipients.Contacts.Count + recipients.Duplicates + recipients.Invalid,
			sendable = messages.Count > 0 ? planned.Sendable : 0,
			skipped = new { optedOut = planned.OptedOut, duplicate = planned.Duplicate, invalid = recipients.Invalid, recent = planned.Recent },
			paused = false,
			messages = messages.Count,
			perRecipient = 1,
			estimateSeconds = pace.EstimateSeconds(planned.Sendable),
			pace = pace.View(),
			accounts = senders.Select(sender => sender.Name).ToList(),
			preview
		};
	}

	private object StartRun(JObject payload)
	{
		CampaignLaunchRequest request = CampaignLaunchRequest.Parse(payload, DateTime.Now, Arabic);
		if (request.IsGroups)
		{
			throw new InvalidOperationException(T("Sending to WhatsApp groups is not in the Mac version yet. Send to contacts for now.", "الإرسال إلى مجموعات واتساب غير متاح في نسخة الماك بعد. أرسل إلى جهات الاتصال حاليًا."));
		}
		List<string> messages = MessagesFor(payload);
		if (messages.Count == 0)
		{
			throw new InvalidOperationException(T("Write the message first.", "اكتب الرسالة أولًا."));
		}
		Recipients recipients = ReadRecipients(payload);
		List<RunSender> senders = SendersFor(request.Accounts, required: request.Accounts.Count > 0);
		DateTime utcNow = DateTime.UtcNow;
		Planned planned = Plan(recipients, utcNow);
		if (planned.Sendable == 0)
		{
			throw new InvalidOperationException(T("Nobody to send to: every number was skipped.", "لا يوجد من يُرسل إليه: تم تخطي كل الأرقام."));
		}
		if (request.Later)
		{
			return Schedule(request, messages, recipients, senders);
		}
		lock (runSync)
		{
			if (runner != null && !runner.Run.Finished)
			{
				throw new InvalidOperationException(T("A send is already running. Stop it or wait until it ends.", "هناك إرسال قيد التشغيل. أوقفه أو انتظر حتى ينتهي."));
			}
			CampaignRun run = new CampaignRun
			{
				Id = CampaignRun.NewId(DateTime.Now),
				Name = request.Name,
				Message = messages[0],
				Messages = messages,
				Accounts = senders.Select(sender => sender.Id).ToList(),
				SwitchEvery = request.SwitchEvery,
				Pace = (PaceOverride ?? CurrentPace()).Preset,
				State = "waiting",
				Targets = planned.Targets
			};
			Launch(run, senders, PaceOverride ?? CurrentPace());
		}
		return new { ok = true, started = true, scheduled = false };
	}

	/// <summary>Starts a run (lock runSync held).</summary>
	private void Launch(CampaignRun run, List<RunSender> senders, SendingPace pace)
	{
		rowsLog.Clear();
		rowsPushed = 0;
		foreach (RunTarget skipped in run.Targets.Where(t => t.State == RunTarget.Done))
		{
			rowsLog.Add(skipped);
		}
		finishedRun = null;
		runner = new CampaignRunner(run, senders, pace, MacSettings.Current.LinkPreview);
		runner.SentFrom = CountSend;
		runner.Changed += SchedulePush;
		runner.Start();
		SchedulePush();
		_ = Task.Delay(100).ContinueWith(_ => PushState());
	}

	private object Schedule(CampaignLaunchRequest request, List<string> messages, Recipients recipients, List<RunSender> senders)
	{
		ScheduledCampaign campaign = new ScheduledCampaign
		{
			Name = request.Name,
			Messages = messages,
			Targets = recipients.Contacts.Select(c => new ScheduledTarget { Number = c.Number, Name = c.Name ?? "" }).ToList(),
			Accounts = senders.Select(sender => sender.Id).ToList(),
			SwitchEvery = request.SwitchEvery,
			Pace = (PaceOverride ?? CurrentPace()).Preset
		};
		Schedules.Add(campaign, request.AtUtc, request.TimeZone, request.Repeat, request.At);
		MacLog.Write("schedule", "campaign " + campaign.Id + " scheduled for " + request.AtUtc.ToString("o", CultureInfo.InvariantCulture) + " (" + request.Repeat + ")");
		return new
		{
			id = campaign.Id,
			started = false,
			scheduled = true,
			at = request.At.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
			repeat = request.Repeat,
			timeZone = request.TimeZone
		};
	}
}
