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

	/// <summary>Minutes after its time a pending schedule still starts; later ones are marked missed (same rule as
	/// PCUtils.checkSchedule).</summary>
	private const double ScheduleGraceMinutes = 3.0;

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
		}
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
			if (FindRunningCampaign() != null)
			{
				// One campaign at a time; the due schedule starts on a later tick (or is marked missed after 3 minutes,
				// as before).
				return;
			}
			DateTime now = DateTime.Now;
			SchedulesModel due = LoadSchedules()
				.Where(item => item != null && !string.IsNullOrWhiteSpace(item.Id) && !schedulesStarted.Contains(item.Id))
				.Where(item => string.Equals(item.status, "PENDING", StringComparison.OrdinalIgnoreCase))
				.Where(item => item.scheduleDatetime <= now && (now - item.scheduleDatetime).TotalMinutes <= ScheduleGraceMinutes)
				.OrderBy(item => item.scheduleDatetime)
				.FirstOrDefault();
			if (due == null)
			{
				return;
			}
			schedulesStarted.Add(due.Id);
			runSceduleById(due.Id);
		}
		catch (Exception ex)
		{
			Utils.LogError("Schedules", ex);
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
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private WebCommandResult SchedulesList()
	{
		List<SchedulesModel> schedules = LoadSchedules();
		return new WebCommandResult
		{
			Data = new
			{
				checkerRunning = IsScheduleCheckerRunning(),
				keepReports = KeepScheduleReportHistory(),
				schedules = schedules.Where(schedule => schedule != null).Select(schedule => new
				{
					id = schedule.Id,
					name = schedule.ScheduleName ?? "",
					type = schedule.Type ?? "",
					status = schedule.status ?? "",
					date = ScheduleDateText(schedule.scheduleDatetime),
					dateValue = ScheduleDateInput(schedule.scheduleDatetime),
					hasResult = !string.IsNullOrWhiteSpace(schedule.result)
				}).ToList()
			}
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
		if (!string.Equals(schedule.status, "MISSED", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(SchedulesText("Only missed schedules can be sent now.", "يمكن إرسال الجداول الفائتة فقط الآن."));
		}
		bool checkerRunning = IsScheduleCheckerRunning();
		SqLiteBaseRepository repository = new SqLiteBaseRepository();
		repository.UpdateSchedule(schedule.Id, schedule.ScheduleName, DateTime.Now, schedule.JsonString, schedule.Type);
		repository.updatescheduleStatus(schedule.Id, "PENDING");
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				queued = true,
				checkerRunning
			}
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
		DateTime date = ReadScheduleDate(payload, schedule.scheduleDatetime);
		ValidateScheduleSlot(schedule.Id, name, date);
		new SqLiteBaseRepository().UpdateSchedule(schedule.Id, name, date, schedule.JsonString, schedule.Type);
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				name,
				date = ScheduleDateText(date),
				dateValue = ScheduleDateInput(date)
			}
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
		DateTime date = ReadScheduleDate(payload, DateTime.Now.AddMinutes(10));
		ValidateScheduleSlot(null, name, date);
		new SqLiteBaseRepository().InsertSchedule(name, date, source.JsonString, source.Type);
		return new WebCommandResult
		{
			Data = new
			{
				name,
				date = ScheduleDateText(date),
				dateValue = ScheduleDateInput(date)
			}
		};
	}

	private static DateTime ReadScheduleDate(JObject payload, DateTime fallback)
	{
		string text = (payload.Value<string>("date") ?? "").Trim();
		if (string.IsNullOrEmpty(text))
		{
			return fallback;
		}
		DateTime date;
		if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out date) && !DateTime.TryParse(text, out date))
		{
			throw new InvalidOperationException(SchedulesText("Enter a valid date and time.", "أدخل تاريخًا ووقتًا صالحين."));
		}
		if (date < DateTime.Now.AddMinutes(-1))
		{
			throw new InvalidOperationException(SchedulesText("Choose a date and time in the future.", "اختر تاريخًا ووقتًا في المستقبل."));
		}
		return date;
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
