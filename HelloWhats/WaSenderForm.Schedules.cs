using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Models;
using Newtonsoft.Json.Linq;
using WASender;

namespace HelloWhats;

public partial class WaSenderForm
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

	private static bool IsScheduleCheckerRunning()
	{
		Process[] processes = Process.GetProcessesByName("ScheduleChecker");
		try
		{
			return processes.Length > 0;
		}
		finally
		{
			foreach (Process process in processes)
			{
				process.Dispose();
			}
		}
	}

	private WebCommandResult ExecuteSchedulesCommand(string type, JObject payload)
	{
		switch ((type ?? "").ToLowerInvariant())
		{
		case "schedules.list":
			return SchedulesList();
		case "schedules.report":
			return SchedulesReport(payload ?? new JObject());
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
				schedules = schedules.Where(schedule => schedule != null).Select(schedule => new
				{
					id = schedule.Id,
					name = schedule.ScheduleName ?? "",
					type = schedule.Type ?? "",
					status = schedule.status ?? "",
					date = ScheduleDateText(schedule.scheduleDatetime),
					dateValue = ScheduleDateInput(schedule.scheduleDatetime),
					hasResult = !string.IsNullOrEmpty(schedule.result)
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
		return new WebCommandResult
		{
			Data = new
			{
				id = schedule.Id,
				name = schedule.ScheduleName ?? "",
				result = schedule.result ?? ""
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
}
