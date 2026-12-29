using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

public partial class YajesForm
{
	private static readonly bool schedulesCommandsRegistered = RegisterToolCommands("schedules.", (form, type, payload) => form.ExecuteSchedulesCommand(type, payload));

	private static string SchedulesText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static List<SchedulesModel> LoadSchedules()
	{
		return PCUtils.checkSchedule() ?? new List<SchedulesModel>();
	}

	private static SchedulesModel FindSchedule(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return null;
		}
		return LoadSchedules().FirstOrDefault(schedule => schedule != null && string.Equals(schedule.Id, id, StringComparison.OrdinalIgnoreCase));
	}

	private static string ScheduleDateText(DateTime value)
	{
		return value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
	}

	private static string ScheduleDateInput(DateTime value)
	{
		return value.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
	}

	// ----- In-app scheduler ------------------------------------------------------------------------------------
	// Due schedules are started by the app itself while it is open (window or minimized). The old helper
	// ScheduleChecker.exe is never started any more; it stays installed only so upgrades and uninstall of older
	// versions keep working.

	private const string LegacyCheckerRunValue = "RUnONStartUpScheduleChecker";

	private const int SchedulerIntervalMs = 15000;

	private Timer inAppScheduler;

	private readonly HashSet<string> schedulesStarted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private bool schedulerBusy;

	private bool IsScheduleCheckerRunning()
	{
		return inAppScheduler != null && inAppScheduler.Enabled;
	}

	private void StartInAppScheduler()
	{
		if (inAppScheduler == null)
		{
			inAppScheduler = new Timer { Interval = SchedulerIntervalMs };
			inAppScheduler.Tick += delegate { SchedulerTick(); };
		}
		if (!inAppScheduler.Enabled)
		{
			inAppScheduler.Start();
		}
	}

	private void KickInAppScheduler()
	{
		try
		{
			if (IsHandleCreated && !IsDisposed)
			{
				BeginInvoke((Action)SchedulerTick);
			}
		}
		catch (Exception)
		{
		}
	}

	/// <summary>Remembers a schedule that was started (also by the command line) so it never starts twice.</summary>
	internal void MarkScheduleStarted(string id)
	{
		if (!string.IsNullOrWhiteSpace(id))
		{
			schedulesStarted.Add(id);
			try
			{
				// 1.0.23: also in the schedule table, so a restart never starts it again.
				SyncScheduleBook();
				Book.TryClaim(id, DateTime.UtcNow);
			}
			catch (Exception ex)
			{
				Utils.LogError("Schedules.Claim", ex);
			}
		}
	}

	// ----- 1.0.23 (P0.4): the app's own schedule table (ScheduleBook) ----------------------------------------------

	private static ScheduleBook scheduleBook;

	/// <summary>SysFiles\schedule-book.json: when each schedule starts (UTC + its time zone + repeat) and whether it
	/// already started (claimed before it starts, so never twice, also across a restart).</summary>
	internal static ScheduleBook Book
	{
		get
		{
			if (scheduleBook == null)
			{
				scheduleBook = new ScheduleBook(Path.Combine(Config.GetSysFolderPath(), ScheduleBook.FileName));
			}
			return scheduleBook;
		}
	}

	/// <summary>Brings the schedule table in step with the vendor table (new, edited, deleted, completed rows).</summary>
	private static List<ScheduleEntry> SyncScheduleBook(List<SchedulesModel> schedules = null)
	{
		schedules = schedules ?? LoadSchedules();
		Dictionary<string, string> repeats = CampaignRepeat.Load(CampaignDataPath(CampaignRepeat.FileName));
		return Book.Sync(schedules.Where(item => item != null).Select(item => new ScheduleBook.VendorRow
		{
			Id = item.Id ?? "",
			Name = item.ScheduleName ?? "",
			Type = item.Type ?? "",
			LocalDue = item.scheduleDatetime,
			Status = item.status ?? ""
		}), repeats, TimeZoneInfo.Local, DateTime.UtcNow);
	}

	private void SchedulerTick()
	{
		if (schedulerBusy || IsDisposed)
		{
			return;
		}
		schedulerBusy = true;
		try
		{
			if (FindRunningCampaign() != null
#if !STORE_EDITION
				// 1.0.36: a due schedule also waits while an assisted / Cloud API send is open.
				|| FullOfficialSendOpen()
#endif
				)
			{
				// One campaign at a time. 1.0.23: the due schedule waits in the schedule table and starts as soon as this
				// one ends (before 1.0.23 it was marked missed after 3 minutes).
				return;
			}
			List<SchedulesModel> schedules = LoadSchedules();
			SyncScheduleBook(schedules);
			DateTime utcNow = DateTime.UtcNow;
			ScheduleEntry due = Book.NextDue(utcNow, Program.StartedUtc);
			if (due == null)
			{
				return;
			}
			SchedulesModel row = schedules.FirstOrDefault(item => item != null && string.Equals(item.Id, due.Id, StringComparison.OrdinalIgnoreCase));
			if (row == null)
			{
				Book.Remove(due.Id);
				return;
			}
			if (schedulesStarted.Contains(due.Id))
			{
				// Started already in this session (command line, Send now from an older path): only record it.
				Book.TryClaim(due.Id, utcNow);
				return;
			}
			if (!Book.TryClaim(due.Id, utcNow))
			{
				return;
			}
			if (!string.Equals(row.status, "PENDING", StringComparison.OrdinalIgnoreCase))
			{
				// The vendor check marks a row missed 3 minutes after its time; the run itself wants it pending.
				new SqLiteBaseRepository().updatescheduleStatus(row.Id, "PENDING");
			}
			schedulesStarted.Add(due.Id);
			Notify(SchedulesText("Scheduled campaign started", "بدأت حملة مجدولة"), row.ScheduleName ?? "");
			runSceduleById(due.Id);
		}
		catch (Exception ex)
		{
			Utils.LogError("Schedules", ex);
			Notify(SchedulesText("A scheduled campaign could not start", "تعذّر بدء حملة مجدولة"), SchedulesText("Open Scheduled sends to see it and send it again.", "افتح الإرسال المجدول لعرضها وإرسالها من جديد."), warning: true);
		}
		finally
		{
			schedulerBusy = false;
		}
	}

	/// <summary>Stops a ScheduleChecker.exe left running by an earlier version (it showed an old-style window) and
	/// removes its Windows startup entry so it does not come back at sign-in.</summary>
	private static void StopLegacyScheduleChecker()
	{
		Task.Run(delegate
		{
			try
			{
				foreach (Process process in Process.GetProcessesByName("ScheduleChecker"))
				{
					using (process)
					{
						try
						{
							process.Kill();
						}
						catch (Exception)
						{
						}
					}
				}
			}
			catch (Exception)
			{
			}
			try
			{
				using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true))
				{
					if (key != null && key.GetValue(LegacyCheckerRunValue) != null)
					{
						key.DeleteValue(LegacyCheckerRunValue, throwOnMissingValue: false);
					}
				}
			}
			catch (Exception)
			{
			}
		});
	}

	private WebCommandResult ExecuteSchedulesCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "schedules.list":
			return SchedulesList();
		case "schedules.report":
			return SchedulesReport(payload ?? new JObject());
		case "schedules.savereport":
			return SchedulesSaveReport(payload ?? new JObject());
		case "schedules.deletereport":
			return SchedulesDeleteReport(payload ?? new JObject());
		case "schedules.settings":
			return SchedulesSettings();
		case "schedules.savesettings":
			return SchedulesSaveSettings(payload ?? new JObject());
		case "schedules.delete":
			return SchedulesDelete(payload ?? new JObject());
		case "schedules.startnow":
			return SchedulesStartNow(payload ?? new JObject());
		case "schedules.save":
			return SchedulesSave(payload ?? new JObject());
		case "schedules.clone":
			return SchedulesClone(payload ?? new JObject());
		case "schedules.timezones":
			return SchedulesTimeZones();
		case "schedules.missed":
			return SchedulesMissed();
		case "schedules.catchup":
			return SchedulesCatchUp(payload ?? new JObject());
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult SchedulesList()
	{
		List<SchedulesModel> schedules = LoadSchedules();
		Dictionary<string, ScheduleEntry> book = new Dictionary<string, ScheduleEntry>(StringComparer.OrdinalIgnoreCase);
		try
		{
			foreach (ScheduleEntry entry in SyncScheduleBook(schedules))
			{
				book[entry.Id] = entry;
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Schedules.Book", ex);
		}
		BackgroundOptions background = LoadBackgroundOptions();
		return new WebCommandResult
		{
			Data = new
			{
				checkerRunning = IsScheduleCheckerRunning(),
				keepReports = KeepScheduleReportHistory(),
				// 1.0.23: where schedules run when the window is closed, and the PC's own zone.
				tray = background.Tray,
				startWithWindows = background.StartWithWindows,
				localZone = TimeZoneInfo.Local.Id,
				localZoneName = ZoneLabel(TimeZoneInfo.Local),
				schedules = schedules.Where(schedule => schedule != null).Select(schedule =>
				{
					book.TryGetValue(schedule.Id ?? "", out ScheduleEntry entry);
					TimeZoneInfo zone = ScheduleBook.Zone(entry?.TimeZone);
					DateTime wall = entry != null ? ScheduleBook.ToWall(entry.DueUtc, zone) : schedule.scheduleDatetime;
					return new
					{
						id = schedule.Id,
						name = schedule.ScheduleName ?? "",
						type = schedule.Type ?? "",
						status = schedule.status ?? "",
						// The time in the schedule's own zone (what the user picked); localDate is the same moment on this PC.
						date = ScheduleDateText(wall),
						dateValue = ScheduleDateInput(wall),
						localDate = ScheduleDateText(schedule.scheduleDatetime),
						timeZone = zone.Id,
						timeZoneName = ZoneLabel(zone),
						otherZone = zone.Id != TimeZoneInfo.Local.Id,
						repeat = entry?.Repeat ?? ScheduleBook.Once,
						// pending / started / missed / skipped / done, from the app's own table.
						bookState = entry?.State ?? "",
						hasResult = !string.IsNullOrWhiteSpace(schedule.result)
					};
				}).ToList()
			}
		};
	}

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

	private WebCommandResult SchedulesTimeZones()
	{
		List<object> zones = new List<object>();
		foreach (TimeZoneInfo zone in TimeZoneInfo.GetSystemTimeZones().OrderBy(z => z.GetUtcOffset(DateTime.UtcNow)).ThenBy(z => z.DisplayName, StringComparer.Ordinal))
		{
			zones.Add(new { id = zone.Id, name = zone.DisplayName });
		}
		return new WebCommandResult { Data = new { local = TimeZoneInfo.Local.Id, localName = ZoneLabel(TimeZoneInfo.Local), zones } };
	}

	/// <summary>1.0.23 catch-up: schedules that became due while Yajes Plus was closed and never started. Asked once
	/// per start of the app (the page calls this after it loads); the answer is "schedules.catchup".</summary>
	private WebCommandResult SchedulesMissed()
	{
		List<SchedulesModel> schedules = LoadSchedules();
		SyncScheduleBook(schedules);
		DateTime utcNow = DateTime.UtcNow;
		List<ScheduleEntry> missed = Book.MissedWhileClosed(utcNow, Program.StartedUtc)
			.Where(entry => schedules.Any(row => row != null && string.Equals(row.Id, entry.Id, StringComparison.OrdinalIgnoreCase) && !string.Equals(row.status, "COMPLETED", StringComparison.OrdinalIgnoreCase)))
			.ToList();
		Book.MarkMissed(missed.Select(entry => entry.Id), utcNow);
		if (missed.Count > 0)
		{
			// Started hidden at sign-in: the prompt is in the hidden window, so say it on the desktop as well.
			Notify(SchedulesText("Scheduled campaigns were missed", "فاتت حملات مجدولة"),
				SchedulesText("Open Yajes Plus to send them now or skip them.", "افتح ياجس بلس لإرسالها الآن أو تخطيها."),
				force: Program.StartedInBackground, warning: true);
		}
		return new WebCommandResult
		{
			Data = new
			{
				missed = missed.Select(entry =>
				{
					TimeZoneInfo zone = ScheduleBook.Zone(entry.TimeZone);
					return new
					{
						id = entry.Id,
						name = entry.Name ?? "",
						type = entry.Type ?? "",
						date = ScheduleDateText(ScheduleBook.ToWall(entry.DueUtc, zone)),
						dateValue = ScheduleDateInput(ScheduleBook.ToWall(entry.DueUtc, zone)),
						timeZoneName = ZoneLabel(zone),
						repeat = entry.Repeat
					};
				}).ToList()
			}
		};
	}

	/// <summary>1.0.23 catch-up answer: {run: [ids], skip: [ids]}. Run = due now (started one after the other when the
	/// app is free); skip = not sent (stays in the list as missed, with Send now).</summary>
	private WebCommandResult SchedulesCatchUp(JObject payload)
	{
		List<string> run = (payload["run"] as JArray)?.Select(item => Convert.ToString(item)).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? new List<string>();
		List<string> skip = (payload["skip"] as JArray)?.Select(item => Convert.ToString(item)).Where(id => !string.IsNullOrWhiteSpace(id) && !run.Contains(id, StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? new List<string>();
		DateTime utcNow = DateTime.UtcNow;
		SqLiteBaseRepository repository = new SqLiteBaseRepository();
		int queued = 0;
		List<string> gone = new List<string>();
		foreach (string id in run)
		{
			SchedulesModel schedule = FindSchedule(id);
			if (schedule == null || string.Equals(schedule.status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
			{
				gone.Add(id);
				continue;
			}
			DateTime local = DateTime.Now;
			repository.UpdateSchedule(schedule.Id, schedule.ScheduleName, local, schedule.JsonString, schedule.Type);
			repository.updatescheduleStatus(schedule.Id, "PENDING");
			ScheduleEntry entry = Book.Find(schedule.Id);
			Book.Upsert(schedule.Id, schedule.ScheduleName, schedule.Type, utcNow, entry?.TimeZone, entry?.Repeat, local, utcNow);
			queued++;
		}
		int skipped = 0;
		foreach (string id in skip)
		{
			if (Book.Skip(id, utcNow))
			{
				skipped++;
			}
		}
		if (queued > 0 && gone.Count == 0 && !IsScheduleCheckerRunning())
		{
			StartInAppScheduler();
		}
		return new WebCommandResult
		{
			Data = new { queued, skipped, gone = gone.Count, checkerRunning = IsScheduleCheckerRunning() },
			After = KickInAppScheduler
		};
	}

	private WebCommandResult SchedulesReport(JObject payload)
	{
		SchedulesModel schedule = FindSchedule(payload.Value<string>("id") ?? "");
		if (schedule == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		if (!string.Equals(schedule.status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(SchedulesText("Only completed schedules have a report.", "التقرير متاح فقط للجداول المكتملة."));
		}
		string result = NormalizeScheduleReportHtml(schedule.result ?? "");
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				name = schedule.ScheduleName ?? "",
				hasReport = !string.IsNullOrWhiteSpace(result),
				result
			}
		};
	}

	private WebCommandResult SchedulesSaveReport(JObject payload)
	{
		SchedulesModel schedule = FindSchedule(payload.Value<string>("id") ?? "");
		if (schedule == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		string html = NormalizeScheduleReportHtml(schedule.result ?? "");
		if (string.IsNullOrWhiteSpace(html))
		{
			throw new InvalidOperationException(SchedulesText("No report was saved for this schedule.", "لم يتم حفظ تقرير لهذا الجدول."));
		}
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog()))
		{
			dialog.Title = SchedulesText("Save schedule report", "حفظ تقرير الجدول");
			dialog.Filter = SchedulesText("HTML report (*.html)|*.html", "تقرير HTML (*.html)|*.html");
			dialog.DefaultExt = "html";
			dialog.AddExtension = true;
			dialog.OverwritePrompt = true;
			dialog.RestoreDirectory = true;
			dialog.FileName = ScheduleReportFileName(schedule);
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { saved = false } };
			}
			byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(html);
			using (FileStream stream = File.Create(dialog.FileName))
			{
				stream.Write(bytes, 0, bytes.Length);
			}
			return new WebCommandResult { Data = new { saved = true, path = dialog.FileName } };
		}
	}

	private WebCommandResult SchedulesDeleteReport(JObject payload)
	{
		SchedulesModel schedule = FindSchedule(payload.Value<string>("id") ?? "");
		if (schedule == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		if (!string.Equals(schedule.status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(SchedulesText("Only completed schedules have a report.", "التقرير متاح فقط للجداول المكتملة."));
		}
		new SqLiteBaseRepository().UpdateScheduleCompleted(schedule.Id, schedule.JsonString ?? "", "");
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				deleted = true
			}
		};
	}

	private WebCommandResult SchedulesSettings()
	{
		return new WebCommandResult
		{
			Data = new
			{
				keepReports = KeepScheduleReportHistory()
			}
		};
	}

	private WebCommandResult SchedulesSaveSettings(JObject payload)
	{
		bool keep = payload.Value<bool?>("keepReports") ?? true;
		int cleared = 0;
		if (!keep && (payload.Value<bool?>("deleteExisting") ?? false))
		{
			SqLiteBaseRepository repository = new SqLiteBaseRepository();
			foreach (SchedulesModel schedule in LoadSchedules())
			{
				if (schedule == null || string.IsNullOrEmpty(schedule.result) || !string.Equals(schedule.status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				repository.UpdateScheduleCompleted(schedule.Id, schedule.JsonString ?? "", "");
				cleared++;
			}
		}
		JObject settings = LoadSchedulesSettings();
		settings["keepReports"] = keep;
		SaveSchedulesSettings(settings);
		return new WebCommandResult
		{
			Data = new
			{
				keepReports = keep,
				cleared
			}
		};
	}

	private WebCommandResult SchedulesDelete(JObject payload)
	{
		SchedulesModel schedule = FindSchedule(payload.Value<string>("id") ?? "");
		if (schedule == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		int deleted = new SqLiteBaseRepository().DeleteSchedule(schedule.Id);
		try
		{
			Book.Remove(schedule.Id);
			string rulesPath = CampaignDataPath(CampaignRepeat.FileName);
			Dictionary<string, string> rules = CampaignRepeat.Load(rulesPath);
			if (rules.Remove(schedule.Id))
			{
				CampaignRepeat.Save(rulesPath, rules);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("Schedules.Delete", ex);
		}
		if (deleted <= 0 && FindSchedule(schedule.Id) != null)
		{
			throw new InvalidOperationException(SchedulesText("The schedule could not be deleted. Close other Yajes Plus windows and try again.", "تعذّر حذف الجدول. أغلق نوافذ ياجس بلس الأخرى ثم أعد المحاولة."));
		}
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				deleted
			}
		};
	}

	private WebCommandResult SchedulesStartNow(JObject payload)
	{
		SchedulesModel schedule = FindSchedule(payload.Value<string>("id") ?? "");
		if (schedule == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		ScheduleEntry entry = Book.Find(schedule.Id);
		bool bookMissed = entry != null && (entry.State == ScheduleEntry.Missed || entry.State == ScheduleEntry.Skipped);
		if (!string.Equals(schedule.status, "MISSED", StringComparison.OrdinalIgnoreCase) && !bookMissed)
		{
			throw new InvalidOperationException(SchedulesText("Only missed schedules can be sent now.", "يمكن إرسال الجداول الفائتة فقط الآن."));
		}
		if (!IsScheduleCheckerRunning())
		{
			StartInAppScheduler();
		}
		bool checkerRunning = IsScheduleCheckerRunning();
		SqLiteBaseRepository repository = new SqLiteBaseRepository();
		DateTime local = DateTime.Now;
		repository.UpdateSchedule(schedule.Id, schedule.ScheduleName, local, schedule.JsonString, schedule.Type);
		repository.updatescheduleStatus(schedule.Id, "PENDING");
		Book.Upsert(schedule.Id, schedule.ScheduleName, schedule.Type, DateTime.UtcNow, entry?.TimeZone, entry?.Repeat, local, DateTime.UtcNow);
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				queued = true,
				checkerRunning
			},
			After = KickInAppScheduler
		};
	}

	private WebCommandResult SchedulesSave(JObject payload)
	{
		SchedulesModel schedule = FindSchedule(payload.Value<string>("id") ?? "");
		if (schedule == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		if (!string.Equals(schedule.status, "PENDING", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(SchedulesText("Only pending schedules can be edited.", "يمكن تعديل الجداول المعلّقة فقط."));
		}
		string name = (payload.Value<string>("name") ?? "").Trim();
		SyncScheduleBook();
		ScheduleEntry entry = Book.Find(schedule.Id);
		if (entry != null && entry.State == ScheduleEntry.Started)
		{
			throw new InvalidOperationException(SchedulesText("This schedule has already started. Edit it from the campaign page.", "بدأ هذا الجدول بالفعل. عدّله من صفحة الحملة."));
		}
		TimeZoneInfo zone = ScheduleBook.Zone(payload.Value<string>("timeZone") ?? entry?.TimeZone);
		DateTime fallbackWall = entry != null ? ScheduleBook.ToWall(entry.DueUtc, zone) : schedule.scheduleDatetime;
		DateTime wall = ReadScheduleDate(payload, fallbackWall, zone);
		DateTime utc = ScheduleBook.ToUtc(wall, zone);
		DateTime date = LocalFromUtc(utc);
		string repeat = ScheduleBook.NormalizeRepeat(payload.Value<string>("repeat") ?? entry?.Repeat);
		ValidateScheduleSlot(schedule.Id, name, date);
		new SqLiteBaseRepository().UpdateSchedule(schedule.Id, name, date, schedule.JsonString, schedule.Type);
		SaveRepeatRule(schedule.Id, repeat);
		Book.Upsert(schedule.Id, name, schedule.Type, utc, zone.Id, repeat, date, DateTime.UtcNow);
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				name,
				date = ScheduleDateText(wall),
				dateValue = ScheduleDateInput(wall),
				localDate = ScheduleDateText(date),
				timeZone = zone.Id,
				repeat
			},
			After = KickInAppScheduler
		};
	}

	private WebCommandResult SchedulesClone(JObject payload)
	{
		SchedulesModel source = FindSchedule(payload.Value<string>("id") ?? "");
		if (source == null)
		{
			throw new InvalidOperationException(SchedulesText("That schedule no longer exists. Refresh the list.", "لم يعد هذا الجدول موجودًا. حدّث القائمة."));
		}
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (string.IsNullOrWhiteSpace(name))
		{
			name = ((source.ScheduleName ?? "") + " " + Strings.Clone).Trim();
		}
		ScheduleEntry sourceEntry = Book.Find(source.Id);
		TimeZoneInfo zone = ScheduleBook.Zone(payload.Value<string>("timeZone") ?? sourceEntry?.TimeZone);
		DateTime wall = ReadScheduleDate(payload, ScheduleBook.ToWall(DateTime.UtcNow.AddMinutes(10), zone), zone);
		DateTime utc = ScheduleBook.ToUtc(wall, zone);
		DateTime date = LocalFromUtc(utc);
		string repeat = ScheduleBook.NormalizeRepeat(payload.Value<string>("repeat"));
		ValidateScheduleSlot(null, name, date);
		HashSet<string> before = new HashSet<string>(LoadSchedules().Where(item => item != null).Select(item => item.Id), StringComparer.OrdinalIgnoreCase);
		new SqLiteBaseRepository().InsertSchedule(name, date, source.JsonString, source.Type);
		SchedulesModel created = LoadSchedules().FirstOrDefault(item => item != null && !before.Contains(item.Id));
		if (created == null)
		{
			throw new InvalidOperationException(SchedulesText("The copy could not be saved. Try again.", "تعذّر حفظ النسخة. أعد المحاولة."));
		}
		SaveRepeatRule(created.Id, repeat);
		Book.Upsert(created.Id, name, source.Type, utc, zone.Id, repeat, date, DateTime.UtcNow);
		return new WebCommandResult
		{
			Data = new
			{
				id = created.Id,
				name,
				date = ScheduleDateText(wall),
				dateValue = ScheduleDateInput(wall),
				timeZone = zone.Id,
				repeat
			},
			After = KickInAppScheduler
		};
	}

	/// <summary>Reads the wall clock time the user typed in <paramref name="zone"/> and checks it is in the future.</summary>
	private static DateTime ReadScheduleDate(JObject payload, DateTime fallbackWall, TimeZoneInfo zone)
	{
		string text = (payload.Value<string>("date") ?? "").Trim();
		DateTime date;
		if (string.IsNullOrEmpty(text))
		{
			date = fallbackWall;
		}
		else if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out date) && !DateTime.TryParse(text, out date))
		{
			throw new InvalidOperationException(SchedulesText("Enter a valid date and time.", "أدخل تاريخًا ووقتًا صالحين."));
		}
		if (ScheduleBook.ToUtc(date, zone) < DateTime.UtcNow.AddMinutes(-1))
		{
			throw new InvalidOperationException(SchedulesText("Choose a date and time in the future.", "اختر تاريخًا ووقتًا في المستقبل."));
		}
		return new DateTime(date.Year, date.Month, date.Day, date.Hour, date.Minute, 0);
	}

	/// <summary>The PC's local time of a moment (what the vendor table keeps).</summary>
	private static DateTime LocalFromUtc(DateTime utc)
	{
		DateTime local = ScheduleBook.ToWall(utc, TimeZoneInfo.Local);
		return new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);
	}

	private static void SaveRepeatRule(string id, string repeat)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return;
		}
		string path = CampaignDataPath(CampaignRepeat.FileName);
		Dictionary<string, string> rules = CampaignRepeat.Load(path);
		string normalized = CampaignRepeat.Normalize(repeat);
		bool changed;
		if (normalized == CampaignRepeat.Once)
		{
			changed = rules.Remove(id);
		}
		else
		{
			changed = !rules.TryGetValue(id, out string current) || current != normalized;
			rules[id] = normalized;
		}
		if (changed)
		{
			CampaignRepeat.Save(path, rules);
		}
	}

	private static void ValidateScheduleSlot(string id, string name, DateTime date)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new InvalidOperationException(SchedulesText("Enter a schedule name.", "أدخل اسم الجدول."));
		}
		foreach (SchedulesModel other in LoadSchedules())
		{
			if (other == null || string.Equals(other.Id, id, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			TimeSpan gap = date - other.scheduleDatetime;
			if (gap.TotalMinutes > 0 && gap.TotalMinutes < 10)
			{
				throw new InvalidOperationException(SchedulesText("Keep at least 10 minutes between schedules. ", "احتفظ بفاصل 10 دقائق على الأقل بين الجداول. ") + (other.ScheduleName ?? "") + " - " + ScheduleDateText(other.scheduleDatetime));
			}
		}
	}

	private const string SchedulesSettingsFileName = "schedules-settings.json";

	private static string ScheduleSettingsFilePath()
	{
		string folder = null;
		try
		{
			folder = Path.GetDirectoryName(Config.GetGeneralSettingsFilePath());
		}
		catch (Exception)
		{
		}
		if (string.IsNullOrWhiteSpace(folder))
		{
			try
			{
				folder = Config.GetSysFolderPath();
			}
			catch (Exception)
			{
			}
		}
		if (string.IsNullOrWhiteSpace(folder))
		{
			folder = Config.GetTempFolderPath();
		}
		return Path.Combine(folder, SchedulesSettingsFileName);
	}

	private static JObject LoadSchedulesSettings()
	{
		try
		{
			string path = ScheduleSettingsFilePath();
			if (File.Exists(path))
			{
				return JObject.Parse(File.ReadAllText(path));
			}
		}
		catch (Exception)
		{
		}
		return new JObject();
	}

	private static void SaveSchedulesSettings(JObject settings)
	{
		string path = ScheduleSettingsFilePath();
		string folder = Path.GetDirectoryName(path);
		if (!string.IsNullOrWhiteSpace(folder) && !Directory.Exists(folder))
		{
			Directory.CreateDirectory(folder);
		}
		Utils.WriteAllTextAtomic(path, (settings ?? new JObject()).ToString(Formatting.Indented), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}

	internal static bool KeepScheduleReportHistory()
	{
		bool? keep = LoadSchedulesSettings().Value<bool?>("keepReports");
		return !keep.HasValue || keep.Value;
	}

	private static string ScheduleReportFileName(SchedulesModel schedule)
	{
		string name = (schedule.ScheduleName ?? "").Trim();
		foreach (char invalid in Path.GetInvalidFileNameChars())
		{
			name = name.Replace(invalid, '-');
		}
		name = name.Trim('-', '.', ' ');
		if (string.IsNullOrWhiteSpace(name))
		{
			name = "schedule-report";
		}
		if (name.Length > 60)
		{
			name = name.Substring(0, 60).Trim();
		}
		string date = schedule.scheduleDatetime.ToString("yyyy-MM-dd HH-mm", CultureInfo.InvariantCulture);
		return name + " - " + date + ".html";
	}

	private static bool ScheduleReportIsArabic(string html)
	{
		foreach (char value in html)
		{
			if ((value >= '\u0600' && value <= '\u06FF') || (value >= '\u0750' && value <= '\u077F') || (value >= '\u08A0' && value <= '\u08FF') || (value >= '\uFB50' && value <= '\uFDFF') || (value >= '\uFE70' && value <= '\uFEFF'))
			{
				return true;
			}
		}
		return false;
	}

	private static bool ScheduleReportHasCharset(string html)
	{
		int index = 0;
		while ((index = html.IndexOf("<meta", index, StringComparison.OrdinalIgnoreCase)) >= 0)
		{
			int end = html.IndexOf('>', index);
			if (end < 0)
			{
				return false;
			}
			if (html.IndexOf("charset", index, end - index, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
			index = end + 1;
		}
		return false;
	}

	private static string NormalizeScheduleReportHtml(string html)
	{
		string result = (html ?? "").TrimStart('\uFEFF');
		if (result.Length == 0)
		{
			return "";
		}
		bool rtl = ScheduleReportIsArabic(result);
		bool hasCharset = ScheduleReportHasCharset(result);
		int htmlIndex = result.IndexOf("<html", StringComparison.OrdinalIgnoreCase);
		if (htmlIndex < 0)
		{
			return "<!DOCTYPE html><html" + (rtl ? " dir=\"rtl\" lang=\"ar\"" : "") + ">" + (hasCharset ? "" : "<meta charset=\"utf-8\">") + result;
		}
		if (!hasCharset)
		{
			int headIndex = result.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
			if (headIndex >= 0)
			{
				int headEnd = result.IndexOf('>', headIndex);
				if (headEnd >= 0)
				{
					result = result.Insert(headEnd + 1, "<meta charset=\"utf-8\">");
				}
			}
			else
			{
				int htmlEnd = result.IndexOf('>', htmlIndex);
				if (htmlEnd >= 0)
				{
					result = result.Insert(htmlEnd + 1, "<head><meta charset=\"utf-8\"></head>");
				}
			}
		}
		if (rtl)
		{
			int htmlEnd = result.IndexOf('>', htmlIndex);
			if (htmlEnd >= 0)
			{
				string tag = result.Substring(htmlIndex, htmlEnd - htmlIndex + 1);
				string updated = tag;
				if (updated.IndexOf("dir=", StringComparison.OrdinalIgnoreCase) < 0)
				{
					updated = updated.Insert(updated.Length - 1, " dir=\"rtl\"");
				}
				if (updated.IndexOf("lang=", StringComparison.OrdinalIgnoreCase) < 0)
				{
					updated = updated.Insert(updated.Length - 1, " lang=\"ar\"");
				}
				result = result.Substring(0, htmlIndex) + updated + result.Substring(htmlEnd + 1);
			}
		}
		return result;
	}
}
