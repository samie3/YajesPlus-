using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using YajesPlus.Mac.Scheduling;
using YajesPlus.Mac.Sending;

namespace YajesPlus.Mac.Bridge;

/// <summary>1.0.25: scheduled campaigns on the Mac (Windows YajesForm.Schedules.cs + the in-app scheduler). Due schedules
/// start while Yajes Plus is open (window or minimised to the Dock), one campaign at a time; one that came due while the
/// app was closed is offered by the catch-up prompt (schedules.missed / schedules.catchup) and never starts by surprise.</summary>
public sealed partial class Router
{
	private const int SchedulerIntervalMs = 15000;

	private Timer scheduler;

	private int schedulerBusy;

	private void StartScheduler()
	{
		lock (runSync)
		{
			scheduler ??= new Timer(_ => { _ = SchedulerTickAsync(); }, null, 3000, SchedulerIntervalMs);
		}
	}

	private void StopScheduler()
	{
		lock (runSync)
		{
			scheduler?.Dispose();
			scheduler = null;
		}
	}

	/// <summary>Starts the schedule that is due, when no campaign is running. Returns its id, or null.</summary>
	internal Task<string> SchedulerTickAsync()
	{
		if (Interlocked.Exchange(ref schedulerBusy, 1) == 1)
		{
			return Task.FromResult<string>(null);
		}
		try
		{
			lock (runSync)
			{
				if (runner != null && !runner.Run.Finished)
				{
					// One campaign at a time: the due schedule waits and starts when this one ends (Windows 1.0.23).
					return Task.FromResult<string>(null);
				}
			}
			DateTime utcNow = DateTime.UtcNow;
			ScheduleEntry due = Schedules.Book.NextDue(utcNow, StartedUtc);
			if (due == null)
			{
				return Task.FromResult<string>(null);
			}
			ScheduledCampaign campaign = Schedules.Load(due.Id);
			if (campaign == null)
			{
				Schedules.Book.Remove(due.Id);
				return Task.FromResult<string>(null);
			}
			// Claimed (saved) before it starts, so it never starts twice, also after a crash or a restart.
			if (!Schedules.Book.TryClaim(due.Id, utcNow))
			{
				return Task.FromResult<string>(null);
			}
			try
			{
				StartScheduled(due, campaign);
			}
			catch (Exception ex)
			{
				MacLog.Error("schedule.start", ex);
				campaign.Status = "MISSED";
				Schedules.Save(campaign);
				Schedules.Book.Skip(due.Id, utcNow);
				Post(new { type = "toast", kind = "error", message = T("A scheduled campaign could not start: ", "تعذّر بدء حملة مجدولة: ") + campaign.Name + ". " + (ex is InvalidOperationException ? ex.Message : T("Open Scheduled to send it again.", "افتح «المجدولة» لإرسالها من جديد.")) });
				return Task.FromResult<string>(null);
			}
			return Task.FromResult(due.Id);
		}
		catch (Exception ex)
		{
			MacLog.Error("schedule.tick", ex);
			return Task.FromResult<string>(null);
		}
		finally
		{
			Interlocked.Exchange(ref schedulerBusy, 0);
		}
	}

	private void StartScheduled(ScheduleEntry entry, ScheduledCampaign campaign)
	{
		List<RunSender> senders = SendersFor(campaign.Accounts, required: false);
		Router.Recipients recipients = new Router.Recipients();
		foreach (ScheduledTarget target in campaign.Targets)
		{
			recipients.Contacts.Add(new YajesPlus.Contacts.ParsedContact { Number = target.Number, Name = target.Name ?? "" });
		}
		Planned planned = Plan(recipients, DateTime.UtcNow);
		SendingPace pace = PaceOverride ?? SendingPace.FromPreset(campaign.Pace);
		lock (runSync)
		{
			CampaignRun run = new CampaignRun
			{
				Id = CampaignRun.NewId(DateTime.Now),
				Name = campaign.Name,
				Message = campaign.Messages.FirstOrDefault() ?? "",
				Messages = campaign.Messages,
				Accounts = senders.Select(s => s.Id).ToList(),
				SwitchEvery = campaign.SwitchEvery,
				Pace = pace.Preset,
				State = "waiting",
				ScheduleId = campaign.Id,
				Targets = planned.Targets
			};
			campaign.RunId = run.Id;
			campaign.Status = "COMPLETED";
			Schedules.Save(campaign);
			Launch(run, senders, pace);
			MacLog.Write("schedule", "schedule " + campaign.Id + " started run " + run.Id);
		}
		Schedules.QueueNext(entry, campaign, DateTime.UtcNow);
		Post(new { type = "toast", kind = "info", message = T("Scheduled campaign started: ", "بدأت حملة مجدولة: ") + campaign.Name });
	}

	private static string DateText(DateTime value) => value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

	private static string DateInput(DateTime value) => value.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);

	private static string ZoneLabel(TimeZoneInfo zone)
	{
		TimeSpan offset = zone.GetUtcOffset(DateTime.UtcNow);
		string sign = offset < TimeSpan.Zero ? "-" : "+";
		offset = offset.Duration();
		string name = zone.DisplayName ?? zone.Id;
		if (name.StartsWith("(", StringComparison.Ordinal) && name.IndexOf(')') > 0)
		{
			name = name.Substring(name.IndexOf(')') + 1).Trim();
		}
		return "UTC" + sign + offset.Hours.ToString("00", CultureInfo.InvariantCulture) + ":" + offset.Minutes.ToString("00", CultureInfo.InvariantCulture) + " " + name;
	}

	private static string ScheduleGone => T("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة.");

	private object ScheduleCommand(string type, JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		switch (type)
		{
		case "schedules.list":
			return SchedulesList();
		case "schedules.timezones":
			return new
			{
				local = TimeZoneInfo.Local.Id,
				localName = ZoneLabel(TimeZoneInfo.Local),
				zones = TimeZoneInfo.GetSystemTimeZones().OrderBy(z => z.GetUtcOffset(DateTime.UtcNow)).ThenBy(z => z.DisplayName, StringComparer.Ordinal).Select(z => new { id = z.Id, name = ZoneLabel(z) }).ToList()
			};
		case "schedules.missed":
		{
			DateTime utcNow = DateTime.UtcNow;
			List<ScheduleEntry> missed = Schedules.Book.MissedWhileClosed(utcNow, StartedUtc).Where(e => Schedules.Load(e.Id) != null).ToList();
			Schedules.Book.MarkMissed(missed.Select(e => e.Id), utcNow);
			return new
			{
				missed = missed.Select(e =>
				{
					TimeZoneInfo zone = ScheduleBook.Zone(e.TimeZone);
					DateTime wall = ScheduleBook.ToWall(e.DueUtc, zone);
					return new { id = e.Id, name = e.Name ?? "", type = e.Type ?? "", date = DateText(wall), dateValue = DateInput(wall), timeZoneName = ZoneLabel(zone), repeat = e.Repeat };
				}).ToList()
			};
		}
		case "schedules.catchup":
		{
			List<string> run = (payload["run"] as JArray)?.Select(item => Convert.ToString(item)).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList() ?? new List<string>();
			List<string> skip = (payload["skip"] as JArray)?.Select(item => Convert.ToString(item)).Where(x => !string.IsNullOrWhiteSpace(x) && !run.Contains(x)).Distinct().ToList() ?? new List<string>();
			DateTime utcNow = DateTime.UtcNow;
			int queued = 0, skipped = 0, gone = 0;
			foreach (string item in run)
			{
				if (Schedules.Load(item) == null || !Schedules.Book.RunNow(item, utcNow))
				{
					gone++;
					continue;
				}
				queued++;
			}
			foreach (string item in skip)
			{
				if (Schedules.Book.Skip(item, utcNow))
				{
					skipped++;
				}
			}
			_ = Task.Delay(200).ContinueWith(_ => SchedulerTickAsync());
			return new { queued, skipped, gone, checkerRunning = true };
		}
		case "schedules.startnow":
		{
			ScheduledCampaign campaign = Schedules.Load(id) ?? throw new InvalidOperationException(ScheduleGone);
			ScheduleEntry entry = Schedules.Book.Find(id) ?? throw new InvalidOperationException(ScheduleGone);
			if (MacSchedules.StatusOf(entry, campaign) != "MISSED")
			{
				throw new InvalidOperationException(T("Only missed schedules can be sent now.", "يمكن إرسال الجداول الفائتة فقط الآن."));
			}
			DateTime utcNow = DateTime.UtcNow;
			Schedules.Book.RunNow(id, utcNow);
			campaign.Status = "PENDING";
			Schedules.Save(campaign);
			_ = Task.Delay(200).ContinueWith(_ => SchedulerTickAsync());
			return new { id, queued = true, checkerRunning = true };
		}
		case "schedules.delete":
		{
			if (Schedules.Load(id) == null)
			{
				throw new InvalidOperationException(ScheduleGone);
			}
			ScheduleEntry entry = Schedules.Book.Find(id);
			if (entry != null && entry.State == ScheduleEntry.Started && runner != null && runner.Run.ScheduleId == id && !runner.Run.Finished)
			{
				throw new InvalidOperationException(T("This schedule is sending now. Stop the campaign first.", "هذا الجدول يرسل الآن. أوقف الحملة أولًا."));
			}
			Schedules.Remove(id);
			return new { id, deleted = 1 };
		}
		case "schedules.save":
		case "schedules.clone":
			return SaveSchedule(type == "schedules.clone", id, payload);
		case "schedules.report":
		{
			ScheduledCampaign campaign = Schedules.Load(id) ?? throw new InvalidOperationException(ScheduleGone);
			CampaignRun run = string.IsNullOrEmpty(campaign.RunId) ? null : CampaignRun.List(300).FirstOrDefault(r => r.Id == campaign.RunId);
			if (run == null)
			{
				throw new InvalidOperationException(T("Only completed schedules have a report.", "التقرير متاح فقط للجداول المكتملة."));
			}
			return new { id, name = campaign.Name, hasReport = true, result = ReportHtml(run), reportId = run.Id };
		}
		case "schedules.savereport":
		case "schedules.deletereport":
			throw new InvalidOperationException(T("On the Mac the report of a scheduled campaign is under Campaigns > Results. Open it there to see or save it.", "على الماك تقرير الحملة المجدولة في «الحملات» > «النتائج». افتحه هناك لعرضه أو حفظه."));
		case "schedules.settings":
			return new { keepReports = true };
		case "schedules.savesettings":
			return new { keepReports = true, cleared = 0 };
		case "background.state":
			return new { tray = false, startWithWindows = false, notify = false, startRegistered = true, mac = true };
		case "background.save":
			throw new InvalidOperationException(T("On the Mac, scheduled campaigns run while Yajes Plus is open. Keep it open (you can minimise it to the Dock).", "على الماك تعمل الحملات المجدولة ما دام ياجس بلس مفتوحًا. اتركه مفتوحًا (يمكنك تصغيره إلى شريط Dock)."));
		default:
			return null;
		}
	}

	private object SchedulesList()
	{
		List<object> list = new List<object>();
		foreach (KeyValuePair<ScheduleEntry, ScheduledCampaign> item in Schedules.All())
		{
			ScheduleEntry entry = item.Key;
			TimeZoneInfo zone = ScheduleBook.Zone(entry.TimeZone);
			DateTime wall = ScheduleBook.ToWall(entry.DueUtc, zone);
			DateTime local = ScheduleBook.ToWall(entry.DueUtc, TimeZoneInfo.Local);
			list.Add(new
			{
				id = entry.Id,
				name = item.Value.Name ?? "",
				type = entry.Type ?? "SINGLE",
				status = MacSchedules.StatusOf(entry, item.Value),
				date = DateText(wall),
				dateValue = DateInput(wall),
				localDate = DateText(local),
				timeZone = zone.Id,
				timeZoneName = ZoneLabel(zone),
				otherZone = zone.Id != TimeZoneInfo.Local.Id,
				repeat = entry.Repeat ?? ScheduleBook.Once,
				bookState = entry.State ?? "",
				hasResult = !string.IsNullOrEmpty(item.Value.RunId),
				recipients = item.Value.Targets.Count
			});
		}
		return new
		{
			checkerRunning = scheduler != null,
			keepReports = true,
			tray = false,
			startWithWindows = false,
			localZone = TimeZoneInfo.Local.Id,
			localZoneName = ZoneLabel(TimeZoneInfo.Local),
			schedules = list
		};
	}

	private object SaveSchedule(bool clone, string id, JObject payload)
	{
		ScheduledCampaign source = Schedules.Load(id) ?? throw new InvalidOperationException(ScheduleGone);
		ScheduleEntry entry = Schedules.Book.Find(id);
		if (!clone && (entry == null || MacSchedules.StatusOf(entry, source) != "PENDING" || entry.State == ScheduleEntry.Started))
		{
			throw new InvalidOperationException(T("Only pending schedules can be edited.", "يمكن تعديل الجداول المعلّقة فقط."));
		}
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (clone && name.Length == 0)
		{
			name = ((source.Name ?? "") + T(" (copy)", " (نسخة)")).Trim();
		}
		if (name.Length == 0)
		{
			throw new InvalidOperationException(T("Enter a schedule name.", "أدخل اسم الجدول."));
		}
		TimeZoneInfo zone = ScheduleBook.Zone(payload.Value<string>("timeZone") ?? entry?.TimeZone);
		DateTime fallback = clone || entry == null ? ScheduleBook.ToWall(DateTime.UtcNow.AddMinutes(10), zone) : ScheduleBook.ToWall(entry.DueUtc, zone);
		string text = (payload.Value<string>("date") ?? "").Trim();
		DateTime wall;
		if (text.Length == 0)
		{
			wall = fallback;
		}
		else if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out wall))
		{
			throw new InvalidOperationException(T("Enter a valid date and time.", "أدخل تاريخًا ووقتًا صالحين."));
		}
		wall = new DateTime(wall.Year, wall.Month, wall.Day, wall.Hour, wall.Minute, 0);
		DateTime utc = ScheduleBook.ToUtc(wall, zone);
		if (utc < DateTime.UtcNow.AddMinutes(-1))
		{
			throw new InvalidOperationException(T("Choose a date and time in the future.", "اختر تاريخًا ووقتًا في المستقبل."));
		}
		string repeat = ScheduleBook.NormalizeRepeat(payload.Value<string>("repeat") ?? (clone ? ScheduleBook.Once : entry?.Repeat));
		DateTime local = ScheduleBook.ToWall(utc, TimeZoneInfo.Local);
		if (clone)
		{
			ScheduledCampaign copy = Newtonsoft.Json.JsonConvert.DeserializeObject<ScheduledCampaign>(Newtonsoft.Json.JsonConvert.SerializeObject(source));
			copy.Id = "";
			copy.RunId = "";
			copy.Name = name;
			Schedules.Add(copy, utc, zone.Id, repeat, local);
			id = copy.Id;
		}
		else
		{
			source.Name = name;
			Schedules.Save(source);
			Schedules.Book.Upsert(id, name, entry.Type, utc, zone.Id, repeat, local, DateTime.UtcNow);
		}
		return new { id, name, date = DateText(wall), dateValue = DateInput(wall), localDate = DateText(local), timeZone = zone.Id, repeat };
	}

	/// <summary>The scheduled campaign's results as a small HTML table (Windows keeps the run report as HTML).</summary>
	private static string ReportHtml(CampaignRun run)
	{
		string Esc(string value) => System.Net.WebUtility.HtmlEncode(value ?? "");
		System.Text.StringBuilder html = new System.Text.StringBuilder();
		html.Append("<table><thead><tr><th>#</th><th>").Append(Esc(T("Number", "الرقم"))).Append("</th><th>").Append(Esc(T("Name", "الاسم"))).Append("</th><th>").Append(Esc(T("Result", "النتيجة"))).Append("</th><th>").Append(Esc(T("Account", "الحساب"))).Append("</th></tr></thead><tbody>");
		foreach (RunTarget target in run.Targets)
		{
			html.Append("<tr><td>").Append(target.Index + 1).Append("</td><td dir=\"ltr\">+").Append(Esc(target.Target)).Append("</td><td dir=\"auto\">").Append(Esc(target.Name)).Append("</td><td>").Append(Esc(target.Outcome + (target.Reason.Length > 0 && target.Reason != "Success" ? " (" + target.Reason + ")" : ""))).Append("</td><td dir=\"auto\">").Append(Esc(target.SenderName)).Append("</td></tr>");
		}
		html.Append("</tbody></table>");
		return html.ToString();
	}
}
