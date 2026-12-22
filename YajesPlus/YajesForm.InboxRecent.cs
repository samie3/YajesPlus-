using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
using Models;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;

namespace YajesPlus;

/// <summary>
/// UX 2.0 (AI Reply desk): the last replies the reply engine sent (who wrote, what they wrote, what was answered, by a
/// rule, the AI or a voice note, and how long it took), plus a typed follow-up from the desk. Kept in memory only, never
/// written to disk (message text stays out of the app's files); it is empty again after a restart.
/// </summary>
public partial class YajesForm
{
	private sealed class InboxRecentEntry
	{
		public string Id = "";
		public DateTime At;
		public string Key = "";
		public string Number = "";
		public bool Group;
		public string Name = "";
		public string Incoming = "";
		public string Reply = "";
		public string Source = "";
		public string Rule = "";
		public double Seconds;
	}

	private const int InboxRecentLimit = 30;

	private readonly List<InboxRecentEntry> inboxRecent = new List<InboxRecentEntry>();

	private long inboxRecentSequence;

	private bool inboxManualBusy;

	private static string InboxClip(string value, int max)
	{
		string text = (value ?? "").Trim();
		return text.Length > max ? text.Substring(0, max) + "…" : text;
	}

	/// <summary>Called after WhatsApp confirmed a reply. <paramref name="source"/> is rule, ai, voice or manual.</summary>
	private void InboxRecordRecent(string key, string number, bool isGroup, string incoming, string reply, string source, string rule, DateTime started)
	{
		try
		{
			string name = "";
			if (!isGroup && !string.IsNullOrEmpty(number))
			{
				name = InboxSavedName(number);
				if (name.Length == 0)
				{
					lock (inboxLock)
					{
						inboxNameCache.TryGetValue(number, out name);
					}
				}
			}
			DateTime now = DateTime.UtcNow;
			double seconds = started == DateTime.MinValue ? 0 : Math.Max(0, (now - started).TotalSeconds);
			lock (inboxLock)
			{
				inboxRecentSequence++;
				inboxRecent.Add(new InboxRecentEntry
				{
					Id = "r" + inboxRecentSequence.ToString(System.Globalization.CultureInfo.InvariantCulture),
					At = now,
					Key = key ?? "",
					Number = isGroup ? "" : (number ?? ""),
					Group = isGroup,
					Name = InboxClip(name, 120),
					Incoming = InboxClip(incoming, 600),
					Reply = InboxClip(reply, 1200),
					Source = source ?? "",
					Rule = InboxClip(rule, 80),
					Seconds = Math.Round(seconds, 1)
				});
				while (inboxRecent.Count > InboxRecentLimit)
				{
					inboxRecent.RemoveAt(0);
				}
			}
		}
		catch (Exception ex)
		{
			InboxLogError(ex);
		}
	}

	/// <summary>Newest first, for inbox.state.</summary>
	private List<object> InboxRecentSnapshot()
	{
		lock (inboxLock)
		{
			return inboxRecent.AsEnumerable().Reverse().Select(entry => (object)new
			{
				id = entry.Id,
				at = InboxStamp(entry.At),
				chat = entry.Group ? "g:" + entry.Id : entry.Number,
				number = entry.Number,
				group = entry.Group,
				name = entry.Name,
				incoming = entry.Incoming,
				reply = entry.Reply,
				source = entry.Source,
				rule = entry.Rule,
				seconds = entry.Seconds
			}).ToList();
		}
	}

	/// <summary>Replies sent today (local day), kept with the engine counters.</summary>
	private long InboxRepliesToday()
	{
		lock (inboxLock)
		{
			if (inboxState == null)
			{
				return 0;
			}
			string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
			return string.Equals(inboxState.RepliesDay, today, StringComparison.Ordinal) ? inboxState.RepliesToday : 0;
		}
	}

	/// <summary>Called inside inboxLock by InboxNoteReply.</summary>
	private void InboxCountTodayLocked()
	{
		string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
		if (!string.Equals(inboxState.RepliesDay, today, StringComparison.Ordinal))
		{
			inboxState.RepliesDay = today;
			inboxState.RepliesToday = 0;
		}
		inboxState.RepliesToday++;
	}

	/// <summary>inbox.send-manual {id, text}: a typed follow-up to the contact of one recent reply (contacts only).
	/// Respects the Safety Center pause and the block list; the reply cooldown does not apply because the user typed it.</summary>
	private WebCommandResult InboxSendManualCommand(JObject payload)
	{
		string id = payload?.Value<string>("id") ?? "";
		string text = (payload?.Value<string>("text") ?? "").Trim();
		return new WebCommandResult
		{
			Async = async delegate
			{
				await InboxSendManualAsync(id, text);
				return (object)InboxSnapshot();
			}
		};
	}

	private async Task InboxSendManualAsync(string id, string text)
	{
		if (text.Length == 0)
		{
			throw new InvalidOperationException(InboxText("Write the message first.", "اكتب الرسالة أولًا."));
		}
		if (text.Length > 4000)
		{
			throw new InvalidOperationException(InboxText("The message is too long.", "الرسالة طويلة جدًا."));
		}
		InboxRecentEntry target;
		lock (inboxLock)
		{
			target = inboxRecent.FirstOrDefault(entry => string.Equals(entry.Id, id, StringComparison.Ordinal));
		}
		if (target == null || target.Group || string.IsNullOrEmpty(target.Number))
		{
			throw new InvalidOperationException(InboxText("This conversation is no longer in the recent list.", "لم تعد هذه المحادثة في قائمة الردود الأخيرة."));
		}
		if (SendGuardIsPaused())
		{
			throw new InvalidOperationException(InboxText("Sending is paused in the Safety Center.", "الإرسال متوقف مؤقتًا من مركز الأمان."));
		}
		string digits = new string(target.Number.Where(char.IsDigit).ToArray());
		if (ReadBlockList().Contains(digits))
		{
			throw new InvalidOperationException(InboxText("This number is in your block list.", "هذا الرقم في قائمة الحظر."));
		}
		if (inboxManualBusy)
		{
			throw new InvalidOperationException(InboxText("A message is already being sent.", "يجري إرسال رسالة الآن."));
		}
		inboxManualBusy = true;
		try
		{
			WebView2 view = InboxResolveView();
			if (view == null)
			{
				throw new InvalidOperationException(InboxText("Connect WhatsApp first.", "اربط واتساب أولًا."));
			}
			WaJs.Readiness ready = await WaJs.EnsureDetailedAsync(view, 15000);
			if (!ready.Ready)
			{
				throw new InvalidOperationException(InboxText("WhatsApp is not ready yet. Try again in a moment.", "واتساب غير جاهز بعد. حاول بعد لحظات."));
			}
			GeneralSettingsModel general = Config.GetSettings();
			bool linkPreview = general == null || !general.disableLinkPreview;
			WaJsResult.Send result = await WaJs.SendTextAsync(view, target.Number, text, linkPreview);
			if (result.State != WaJsResult.SendState.Sent)
			{
				SendDiagnostics.Write("inbox", "manual follow-up -> " + result.State + (string.IsNullOrEmpty(result.Why) ? "" : " (" + result.Why + ")"));
				if (result.State == WaJsResult.SendState.FailedWhileSending)
				{
					throw new InvalidOperationException(InboxText("WhatsApp did not confirm the message. Check the chat before sending it again.", "لم يؤكد واتساب إرسال الرسالة. راجع المحادثة قبل الإرسال مرة أخرى."));
				}
				throw new InvalidOperationException(InboxText("The message could not be sent. Check the WhatsApp connection and try again.", "تعذر إرسال الرسالة. تحقق من اتصال واتساب وحاول مرة أخرى."));
			}
			SendGuardRecord(target.Number, InboxSavedName(target.Number));
			InboxRecordRecent(target.Key, target.Number, false, "", text, "manual", "", DateTime.MinValue);
		}
		finally
		{
			inboxManualBusy = false;
		}
	}
}
