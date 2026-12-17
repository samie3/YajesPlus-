using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus
{

	public partial class YajesForm
	{
		private const string BroadcastIdle = "idle";

		private const string BroadcastRunning = "running";

		private const string BroadcastDone = "done";

		private const string BroadcastPaused = "paused";

		private const string BroadcastError = "error";

		private const int BroadcastMaxTargets = 5000;

		private const int BroadcastMaxLogLines = 200;

		private const int BroadcastPauseEvery = 20;

		private const int BroadcastCooldownSeconds = 300;

		private const long BroadcastMaxAttachmentBytes = 16L * 1024L * 1024L;

		private static readonly object broadcastStoreLock = new object();

		private static readonly Random broadcastRandom = new Random();

		private static readonly Regex broadcastPhoneRegex = new Regex("\\+?\\d[\\d\\s\\-()]{5,}\\d", RegexOptions.Compiled);

		private static readonly bool broadcastCommandsRegistered = RegisterToolCommands("broadcast.", (form, type, payload) => form.ExecuteBroadcastCommand(type, payload));

		private BroadcastStore broadcastStore;

		private Timer broadcastTimer;

		private bool broadcastTimerBusy;

		private bool broadcastEngineBusy;

		private bool broadcastStopRequested;

		private string broadcastRequestedRunId = "";

		private string broadcastRunningCampaignId = "";

		private sealed class BroadcastStore
		{
			[JsonProperty("campaigns")]
			public List<BroadcastCampaign> Campaigns { get; set; } = new List<BroadcastCampaign>();

			[JsonProperty("settings")]
			public BroadcastSettings Settings { get; set; } = new BroadcastSettings();

			[JsonProperty("daily")]
			public BroadcastDaily Daily { get; set; } = new BroadcastDaily();
		}

		private sealed class BroadcastSettings
		{
			[JsonProperty("dailyCap")]
			public int DailyCap { get; set; } = 80;

			[JsonProperty("minDelay")]
			public int MinDelay { get; set; } = 20;

			[JsonProperty("maxDelay")]
			public int MaxDelay { get; set; } = 45;

			[JsonProperty("validateNumbers")]
			public bool ValidateNumbers { get; set; } = true;

			[JsonProperty("pauseOnDisconnect")]
			public bool PauseOnDisconnect { get; set; } = true;
		}

		private sealed class BroadcastDaily
		{
			[JsonProperty("date")]
			public string Date { get; set; } = "";

			[JsonProperty("sent")]
			public int Sent { get; set; }
		}

		private sealed class BroadcastCampaign
		{
			[JsonProperty("id")]
			public string Id { get; set; } = "";

			[JsonProperty("name")]
			public string Name { get; set; } = "";

			[JsonProperty("kind")]
			public string Kind { get; set; } = "broadcast";

			[JsonProperty("message")]
			public string Message { get; set; } = "";

			[JsonProperty("targets")]
			public List<string> Targets { get; set; } = new List<string>();

			[JsonProperty("enabled")]
			public bool Enabled { get; set; } = true;

			[JsonProperty("schedule")]
			public BroadcastSchedule Schedule { get; set; } = new BroadcastSchedule();

			[JsonProperty("lastRun")]
			public string LastRun { get; set; } = "";

			[JsonProperty("nextRun")]
			public string NextRun { get; set; } = "";

			[JsonProperty("status")]
			public string Status { get; set; } = BroadcastIdle;

			[JsonProperty("sent")]
			public int Sent { get; set; }

			[JsonProperty("failed")]
			public int Failed { get; set; }

			[JsonProperty("skipped")]
			public int Skipped { get; set; }

			[JsonProperty("cursor")]
			public int Cursor { get; set; }

			[JsonProperty("log")]
			public List<string> Log { get; set; } = new List<string>();

			[JsonProperty("attach")]
			public BroadcastAttachment Attach { get; set; }

			[JsonProperty("createdAt")]
			public string CreatedAt { get; set; } = "";

			[JsonProperty("calendar")]
			public bool Calendar { get; set; }

			[JsonProperty("calendarEventId")]
			public string CalendarEventId { get; set; } = "";
		}

		private sealed class BroadcastSchedule
		{
			[JsonProperty("mode")]
			public string Mode { get; set; } = "once";

			[JsonProperty("date")]
			public string Date { get; set; } = "";

			[JsonProperty("time")]
			public string Time { get; set; } = "10:00";

			[JsonProperty("days")]
			public List<int> Days { get; set; } = new List<int>();
		}

		private sealed class BroadcastAttachment
		{
			[JsonProperty("base64")]
			public string Base64 { get; set; } = "";

			[JsonProperty("fileName")]
			public string FileName { get; set; } = "";

			[JsonProperty("mime")]
			public string Mime { get; set; } = "";
		}

		private sealed class BroadcastImportResult
		{
			public List<string> Numbers = new List<string>();

			public int Duplicates;

			public int Invalid;
		}

		private static string BroadcastText(string en, string ar)
		{
			return Strings.IsRTL() ? ar : en;
		}

		private static string BroadcastStorePath()
		{
			return Path.Combine(Config.GetSysFolderPath(), "broadcast.json");
		}

		private static string BroadcastNowText()
		{
			return DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
		}

		private BroadcastStore BroadcastGetStore()
		{
			if (broadcastStore != null)
			{
				return broadcastStore;
			}
			lock (broadcastStoreLock)
			{
				if (broadcastStore == null)
				{
					broadcastStore = BroadcastLoadStore();
					BroadcastNormalizeStore(broadcastStore);
				}
				return broadcastStore;
			}
		}

		private static BroadcastStore BroadcastLoadStore()
		{
			try
			{
				string path = BroadcastStorePath();
				if (File.Exists(path))
				{
					string json = File.ReadAllText(path, Encoding.UTF8);
					if (!string.IsNullOrWhiteSpace(json))
					{
						BroadcastStore store = JsonConvert.DeserializeObject<BroadcastStore>(json);
						if (store != null)
						{
							return store;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Utils.LogError("Broadcast.Load", ex);
			}
			return new BroadcastStore();
		}

		private static void BroadcastNormalizeStore(BroadcastStore store)
		{
			if (store.Campaigns == null)
			{
				store.Campaigns = new List<BroadcastCampaign>();
			}
			if (store.Settings == null)
			{
				store.Settings = new BroadcastSettings();
			}
			if (store.Daily == null)
			{
				store.Daily = new BroadcastDaily();
			}
			BroadcastNormalizeSettings(store.Settings);
			List<BroadcastCampaign> campaigns = new List<BroadcastCampaign>();
			foreach (BroadcastCampaign campaign in store.Campaigns)
			{
				if (campaign == null)
				{
					continue;
				}
				if (campaign.Targets == null)
				{
					campaign.Targets = new List<string>();
				}
				if (campaign.Log == null)
				{
					campaign.Log = new List<string>();
				}
				if (campaign.Log.Count > BroadcastMaxLogLines)
				{
					campaign.Log.RemoveRange(0, campaign.Log.Count - BroadcastMaxLogLines);
				}
				if (campaign.Schedule == null)
				{
					campaign.Schedule = new BroadcastSchedule();
				}
				campaign.Kind = BroadcastNormalizeKind(campaign.Kind);
				campaign.Status = BroadcastNormalizeStatus(campaign.Status);
				campaign.Name = campaign.Name ?? "";
				campaign.Message = campaign.Message ?? "";
				campaign.LastRun = campaign.LastRun ?? "";
				campaign.NextRun = campaign.NextRun ?? "";
				campaign.Schedule.Mode = BroadcastNormalizeMode(campaign.Schedule.Mode);
				campaign.Schedule.Date = campaign.Schedule.Date ?? "";
				if (string.IsNullOrWhiteSpace(campaign.Schedule.Time))
				{
					campaign.Schedule.Time = "10:00";
				}
				if (campaign.Schedule.Days == null)
				{
					campaign.Schedule.Days = new List<int>();
				}
				campaign.Schedule.Days = campaign.Schedule.Days.Where(day => day >= 0 && day <= 6).Distinct().OrderBy(day => day).ToList();
				if (string.IsNullOrWhiteSpace(campaign.Id))
				{
					campaign.Id = "bc-" + Guid.NewGuid().ToString("N").Substring(0, 10);
				}
				if (string.IsNullOrWhiteSpace(campaign.CreatedAt))
				{
					campaign.CreatedAt = BroadcastNowText();
				}
				if (!campaign.Enabled && string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal))
				{
					campaign.Status = BroadcastPaused;
				}
				if (campaign.Cursor < 0)
				{
					campaign.Cursor = 0;
				}
				if (campaign.Attach != null)
				{
					campaign.Attach.Base64 = campaign.Attach.Base64 ?? "";
					campaign.Attach.FileName = campaign.Attach.FileName ?? "";
					campaign.Attach.Mime = campaign.Attach.Mime ?? "";
				}
				if (!campaigns.Any(item => string.Equals(item.Id, campaign.Id, StringComparison.OrdinalIgnoreCase)))
				{
					campaigns.Add(campaign);
				}
			}
			store.Campaigns = campaigns;
		}

		private static void BroadcastNormalizeSettings(BroadcastSettings settings)
		{
			if (settings.DailyCap <= 0)
			{
				settings.DailyCap = 80;
			}
			settings.DailyCap = BroadcastClamp(settings.DailyCap, 1, 1000);
			if (settings.MinDelay <= 0)
			{
				settings.MinDelay = 20;
			}
			if (settings.MaxDelay <= 0)
			{
				settings.MaxDelay = 45;
			}
			settings.MinDelay = BroadcastClamp(settings.MinDelay, 5, 600);
			settings.MaxDelay = BroadcastClamp(settings.MaxDelay, settings.MinDelay, 600);
		}

		private static string BroadcastNormalizeKind(string kind)
		{
			string value = (kind ?? "").Trim().ToLowerInvariant();
			if (value == "group" || value == "status")
			{
				return value;
			}
			return "broadcast";
		}

		private static string BroadcastNormalizeStatus(string status)
		{
			string value = (status ?? "").Trim().ToLowerInvariant();
			if (value == BroadcastRunning || value == BroadcastDone || value == BroadcastPaused || value == BroadcastError)
			{
				return value;
			}
			return BroadcastIdle;
		}

		private static string BroadcastNormalizeMode(string mode)
		{
			string value = (mode ?? "").Trim().ToLowerInvariant();
			if (value == "daily" || value == "weekly")
			{
				return value;
			}
			return "once";
		}

		private static int BroadcastClamp(int value, int min, int max)
		{
			if (value < min)
			{
				return min;
			}
			if (value > max)
			{
				return max;
			}
			return value;
		}

		private void BroadcastPersist()
		{
			BroadcastStore store = broadcastStore;
			if (store == null)
			{
				return;
			}
			lock (broadcastStoreLock)
			{
				string path = BroadcastStorePath();
				string folder = Path.GetDirectoryName(path);
				if (!string.IsNullOrWhiteSpace(folder) && !Directory.Exists(folder))
				{
					Directory.CreateDirectory(folder);
				}
				string json = JsonConvert.SerializeObject(store, Formatting.Indented);
				Utils.WriteAllTextAtomic(path, json, new UTF8Encoding(false));
			}
		}

		private static bool BroadcastEnsureDaily(BroadcastStore store)
		{
			string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
			if (store.Daily == null)
			{
				store.Daily = new BroadcastDaily { Date = today, Sent = 0 };
				return true;
			}
			if (!string.Equals(store.Daily.Date, today, StringComparison.Ordinal))
			{
				store.Daily.Date = today;
				store.Daily.Sent = 0;
				return true;
			}
			return false;
		}

		private static BroadcastCampaign BroadcastFindCampaign(BroadcastStore store, string id)
		{
			if (store == null || string.IsNullOrWhiteSpace(id))
			{
				return null;
			}
			return store.Campaigns.FirstOrDefault(campaign => campaign != null && string.Equals(campaign.Id, id, StringComparison.OrdinalIgnoreCase));
		}

		private static bool BroadcastAnyRunning(BroadcastStore store)
		{
			return store != null && store.Campaigns.Any(campaign => campaign != null && string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal));
		}

		internal void BroadcastEnsureStarted()
		{
			if (IsDisposed || Disposing)
			{
				return;
			}
			if (broadcastTimer != null)
			{
				if (!broadcastTimer.Enabled)
				{
					broadcastTimer.Start();
				}
				return;
			}
			broadcastTimer = new Timer
			{
				Interval = 30000
			};
			broadcastTimer.Tick += BroadcastTimerTick;
			Disposed += BroadcastFormDisposed;
			broadcastTimer.Start();
		}

		private void BroadcastFormDisposed(object sender, EventArgs e)
		{
			if (broadcastTimer != null)
			{
				broadcastTimer.Stop();
				broadcastTimer.Dispose();
				broadcastTimer = null;
			}
		}

		private async void BroadcastTimerTick(object sender, EventArgs e)
		{
			if (broadcastTimerBusy)
			{
				return;
			}
			broadcastTimerBusy = true;
			try
			{
				await BroadcastProcessDue();
			}
			catch (Exception ex)
			{
				Utils.LogError("Broadcast.Timer", ex);
			}
			finally
			{
				broadcastTimerBusy = false;
			}
		}

		private WebCommandResult ExecuteBroadcastCommand(string type, JObject payload)
		{
			switch ((type ?? "").ToLowerInvariant())
			{
			case "broadcast.state":
				return new WebCommandResult { Data = BroadcastStateSnapshot() };
			case "broadcast.save":
				return BroadcastSave(payload ?? new JObject());
			case "broadcast.delete":
				return BroadcastDelete(payload ?? new JObject());
			case "broadcast.toggle":
				return BroadcastToggle(payload ?? new JObject());
			case "broadcast.run":
				return BroadcastRun(payload ?? new JObject());
			case "broadcast.stop":
				return BroadcastStop(payload ?? new JObject());
			case "broadcast.import-numbers":
				return BroadcastImportNumbers(payload ?? new JObject());
			case "broadcast.pick-file":
				return BroadcastPickFile(payload ?? new JObject());
			case "broadcast.export-report":
				return BroadcastExportReport(payload ?? new JObject());
			case "broadcast.preview":
				return BroadcastPreview(payload ?? new JObject());
			case "broadcast.templates":
				return new WebCommandResult { Data = new { templates = BroadcastTemplates() } };
			default:
				throw new InvalidOperationException("Unknown command: " + type);
			}
		}

		private object BroadcastSettingsView(BroadcastSettings settings)
		{
			return new
			{
				dailyCap = settings.DailyCap,
				minDelay = settings.MinDelay,
				maxDelay = settings.MaxDelay,
				validateNumbers = settings.ValidateNumbers,
				pauseOnDisconnect = settings.PauseOnDisconnect
			};
		}

		private object BroadcastCampaignView(BroadcastCampaign campaign)
		{
			int total = string.Equals(campaign.Kind, "status", StringComparison.Ordinal) ? 1 : campaign.Targets.Count;
			int cursor = campaign.Cursor < 0 ? 0 : campaign.Cursor;
			if (total > 0 && cursor > total)
			{
				cursor = total;
			}
			int progress = total <= 0 ? 0 : (int)Math.Round(cursor * 100.0 / total);
			return new
			{
				id = campaign.Id,
				name = campaign.Name,
				kind = campaign.Kind,
				message = campaign.Message,
				targets = campaign.Targets.ToList(),
				enabled = campaign.Enabled,
				schedule = new
				{
					mode = campaign.Schedule.Mode,
					date = campaign.Schedule.Date,
					time = campaign.Schedule.Time,
					days = campaign.Schedule.Days.ToList()
				},
				lastRun = campaign.LastRun,
				nextRun = campaign.NextRun,
				status = campaign.Status,
				sent = campaign.Sent,
				failed = campaign.Failed,
				skipped = campaign.Skipped,
				cursor,
				total,
				progress,
				log = campaign.Log.ToList(),
				attach = campaign.Attach == null ? (object)null : new
				{
					fileName = campaign.Attach.FileName,
					mime = campaign.Attach.Mime,
					kind = BroadcastAttachmentKind(campaign.Attach),
					size = (long)((campaign.Attach.Base64 ?? "").Length * 3L / 4L)
				},
				createdAt = campaign.CreatedAt,
				calendar = campaign.Calendar,
				calendarLinked = !string.IsNullOrEmpty(campaign.CalendarEventId)
			};
		}

		private object BroadcastStateSnapshot()
		{
			BroadcastStore store = BroadcastGetStore();
			if (BroadcastEnsureDaily(store))
			{
				BroadcastPersist();
			}
			BroadcastCampaign running = store.Campaigns.FirstOrDefault(campaign => campaign != null && string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal));
			string safetyPath = Path.Combine(Config.GetSysFolderPath(), "safety.json");
			bool centerPaused = SendGuardIsPaused();
			return new
			{
				campaigns = store.Campaigns.OrderByDescending(campaign => campaign.CreatedAt ?? "").Select(campaign => BroadcastCampaignView(campaign)).ToList(),
				settings = BroadcastSettingsView(store.Settings),
				daily = new
				{
					date = store.Daily.Date,
					sent = store.Daily.Sent,
					capReached = store.Daily.Sent >= store.Settings.DailyCap
				},
				safety = new
				{
					paused = centerPaused,
					filePaused = centerPaused,
					centerPaused,
					file = safetyPath
				},
				engine = new
				{
					running = broadcastEngineBusy || running != null,
					busy = broadcastEngineBusy,
					campaignId = string.IsNullOrWhiteSpace(broadcastRunningCampaignId) ? (running == null ? "" : running.Id) : broadcastRunningCampaignId,
					stopRequested = broadcastStopRequested
				},
				connected = string.Equals(webConnection, "connected", StringComparison.Ordinal),
				connection = webConnection,
				path = BroadcastStorePath(),
				now = BroadcastNowText()
			};
		}

		private WebCommandResult BroadcastSave(JObject payload)
		{
			JObject settingsJson = payload["settings"] as JObject;
			JObject campaignJson = payload["campaign"] as JObject;
			BroadcastStore store = BroadcastGetStore();
			if (campaignJson == null)
			{
				if (settingsJson == null)
				{
					throw new InvalidOperationException(BroadcastText("No campaign data was received.", "لم تُستلم بيانات الحملة."));
				}
				BroadcastApplySettings(settingsJson, store.Settings);
				BroadcastPersist();
				return new WebCommandResult
				{
					Data = new { saved = true, settings = BroadcastSettingsView(store.Settings) }
				};
			}
			string id = (campaignJson.Value<string>("id") ?? "").Trim();
			BroadcastCampaign campaign = string.IsNullOrWhiteSpace(id) ? null : BroadcastFindCampaign(store, id);
			if (!string.IsNullOrWhiteSpace(id) && campaign == null)
			{
				throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
			}
			if (campaign != null && (string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal) || string.Equals(broadcastRunningCampaignId, campaign.Id, StringComparison.OrdinalIgnoreCase)))
			{
				throw new InvalidOperationException(BroadcastText("Stop the campaign before editing it.", "أوقف الحملة قبل تعديلها."));
			}
			bool isNew = campaign == null;
			bool wasPaused = campaign != null && string.Equals(campaign.Status, BroadcastPaused, StringComparison.Ordinal);
			if (campaign == null)
			{
				campaign = new BroadcastCampaign
				{
					Id = "bc-" + Guid.NewGuid().ToString("N").Substring(0, 10),
					CreatedAt = BroadcastNowText(),
					Status = BroadcastIdle
				};
			}
			string name = (campaignJson.Value<string>("name") ?? "").Trim();
			if (name.Length == 0)
			{
				throw new InvalidOperationException(BroadcastText("Enter a campaign name.", "أدخل اسم الحملة."));
			}
			if (name.Length > 120)
			{
				name = name.Substring(0, 120).Trim();
			}
			string kind = BroadcastNormalizeKind(campaignJson.Value<string>("kind") ?? campaign.Kind);
			string message = campaignJson.Value<string>("message") ?? campaign.Message ?? "";
			BroadcastSchedule schedule = BroadcastReadSchedule(campaignJson["schedule"] as JObject, campaign.Schedule, isNew);
			List<string> targets = BroadcastReadTargets(campaignJson["targets"], kind);
			BroadcastAttachment attach = BroadcastReadAttachment(campaignJson, campaign.Attach, kind);
			if (string.Equals(kind, "status", StringComparison.Ordinal))
			{
				if (attach == null || !string.Equals(BroadcastAttachmentKind(attach), "image", StringComparison.Ordinal))
				{
					throw new InvalidOperationException(BroadcastText("Choose an image for the status.", "اختر صورة للحالة."));
				}
			}
			else if (targets.Count == 0)
			{
				throw new InvalidOperationException(BroadcastText("Add at least one target.", "أضف هدفًا واحدًا على الأقل."));
			}
			if (string.IsNullOrWhiteSpace(message) && attach == null)
			{
				throw new InvalidOperationException(BroadcastText("Write a message or attach a file.", "اكتب رسالة أو أرفق ملفًا."));
			}
			if (attach != null)
			{
				string attachKind = BroadcastAttachmentKind(attach);
				if (attachKind != "image" && attachKind != "audio" && attachKind != "file")
				{
					throw new InvalidOperationException(BroadcastText("Choose an image, audio or document file.", "اختر صورة أو ملف صوت أو مستند."));
				}
			}
			campaign.Name = name;
			campaign.Kind = kind;
			campaign.Message = message;
			campaign.Targets = targets;
			campaign.Schedule = schedule;
			campaign.Attach = attach;
			campaign.Enabled = campaignJson.Value<bool?>("enabled") ?? campaign.Enabled;
			bool calendarBefore = campaign.Calendar || !string.IsNullOrEmpty(campaign.CalendarEventId);
			campaign.Calendar = campaignJson.Value<bool?>("calendar") ?? campaign.Calendar;
			if (isNew || wasPaused || string.Equals(campaign.Status, BroadcastError, StringComparison.Ordinal) || string.Equals(campaign.Status, BroadcastDone, StringComparison.Ordinal))
			{
				campaign.Status = BroadcastIdle;
				campaign.Cursor = 0;
			}
			if (wasPaused)
			{
				campaign.Sent = 0;
				campaign.Failed = 0;
				campaign.Skipped = 0;
			}
			campaign.NextRun = BroadcastComputeNextRun(campaign.Schedule, DateTime.Now);
			if (string.Equals(campaign.Schedule.Mode, "once", StringComparison.Ordinal) && BroadcastOnceDateTime(campaign.Schedule) <= DateTime.Now)
			{
				campaign.NextRun = "";
			}
			if (isNew)
			{
				store.Campaigns.Add(campaign);
				BroadcastLog(campaign, BroadcastText("Campaign created.", "تم إنشاء الحملة."));
			}
			else
			{
				BroadcastLog(campaign, BroadcastText("Campaign updated.", "تم تحديث الحملة."));
			}
			if (settingsJson != null)
			{
				BroadcastApplySettings(settingsJson, store.Settings);
			}
			BroadcastPersist();
			if (campaign.Calendar || calendarBefore)
			{
				string calendarId = campaign.Id;
				BeginInvoke(new Action(() => GoogleSyncCampaignEvent(calendarId)));
			}
			return new WebCommandResult
			{
				Data = new
				{
					saved = true,
					campaign = BroadcastCampaignView(campaign),
					settings = BroadcastSettingsView(store.Settings)
				}
			};
		}

		private static void BroadcastApplySettings(JObject json, BroadcastSettings settings)
		{
			settings.DailyCap = BroadcastClamp(json.Value<int?>("dailyCap") ?? settings.DailyCap, 1, 1000);
			settings.MinDelay = BroadcastClamp(json.Value<int?>("minDelay") ?? settings.MinDelay, 5, 600);
			settings.MaxDelay = BroadcastClamp(json.Value<int?>("maxDelay") ?? settings.MaxDelay, settings.MinDelay, 600);
			settings.ValidateNumbers = json.Value<bool?>("validateNumbers") ?? settings.ValidateNumbers;
			settings.PauseOnDisconnect = json.Value<bool?>("pauseOnDisconnect") ?? settings.PauseOnDisconnect;
		}

		private static BroadcastSchedule BroadcastReadSchedule(JObject json, BroadcastSchedule fallback, bool requireFuture)
		{
			BroadcastSchedule source = fallback ?? new BroadcastSchedule();
			BroadcastSchedule schedule = new BroadcastSchedule
			{
				Mode = BroadcastNormalizeMode(json == null ? source.Mode : (json.Value<string>("mode") ?? source.Mode)),
				Date = (json == null ? source.Date : (json.Value<string>("date") ?? source.Date)) ?? "",
				Time = (json == null ? source.Time : (json.Value<string>("time") ?? source.Time)) ?? "",
				Days = new List<int>()
			};
			schedule.Date = schedule.Date.Trim();
			schedule.Time = schedule.Time.Trim();
			if (string.IsNullOrWhiteSpace(schedule.Time))
			{
				schedule.Time = "10:00";
			}
			BroadcastParseTime(schedule.Time);
			DateTime dateValue;
			if (string.Equals(schedule.Mode, "once", StringComparison.Ordinal))
			{
				if (string.IsNullOrWhiteSpace(schedule.Date) || !DateTime.TryParseExact(schedule.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateValue))
				{
					throw new InvalidOperationException(BroadcastText("Choose a valid date.", "اختر تاريخًا صالحًا."));
				}
				DateTime once = BroadcastCombine(schedule, dateValue);
				if (requireFuture && once <= DateTime.Now.AddMinutes(-1))
				{
					throw new InvalidOperationException(BroadcastText("Choose a date and time in the future.", "اختر تاريخًا ووقتًا في المستقبل."));
				}
			}
			else if (!string.IsNullOrWhiteSpace(schedule.Date) && !DateTime.TryParseExact(schedule.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateValue))
			{
				schedule.Date = "";
			}
			JArray days = json == null ? null : json["days"] as JArray;
			if (days != null)
			{
				foreach (JToken token in days)
				{
					int day;
					if (int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out day) && day >= 0 && day <= 6)
					{
						schedule.Days.Add(day);
					}
				}
			}
			else
			{
				schedule.Days.AddRange(source.Days ?? new List<int>());
			}
			schedule.Days = schedule.Days.Distinct().OrderBy(day => day).ToList();
			if (string.Equals(schedule.Mode, "weekly", StringComparison.Ordinal) && schedule.Days.Count == 0)
			{
				throw new InvalidOperationException(BroadcastText("Choose at least one day for a weekly campaign.", "اختر يومًا واحدًا على الأقل للحملة الأسبوعية."));
			}
			return schedule;
		}

		private static TimeSpan BroadcastParseTime(string value)
		{
			TimeSpan time;
			if (DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime ignored))
			{
				return new TimeSpan(ignored.Hour, ignored.Minute, 0);
			}
			if (TimeSpan.TryParseExact(value, "hh\\:mm", CultureInfo.InvariantCulture, out time)
				|| TimeSpan.TryParseExact(value, "h\\:mm", CultureInfo.InvariantCulture, out time))
			{
				return time;
			}
			throw new InvalidOperationException(BroadcastText("Choose a valid time.", "اختر وقتًا صالحًا."));
		}

		private static DateTime BroadcastCombine(BroadcastSchedule schedule, DateTime date)
		{
			TimeSpan time = BroadcastParseTime(schedule.Time);
			return date.Date.Add(time);
		}

		private static DateTime BroadcastOnceDateTime(BroadcastSchedule schedule)
		{
			DateTime date;
			if (schedule == null || !DateTime.TryParseExact(schedule.Date ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
			{
				return DateTime.MinValue;
			}
			return BroadcastCombine(schedule, date);
		}

		private static string BroadcastComputeNextRun(BroadcastSchedule schedule, DateTime now)
		{
			if (schedule == null)
			{
				return "";
			}
			string mode = BroadcastNormalizeMode(schedule.Mode);
			TimeSpan time;
			try
			{
				time = BroadcastParseTime(schedule.Time);
			}
			catch (Exception)
			{
				return "";
			}
			if (mode == "once")
			{
				DateTime once = BroadcastOnceDateTime(schedule);
				return once == DateTime.MinValue ? "" : once.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
			}
			if (mode == "daily")
			{
				DateTime next = now.Date.Add(time);
				if (next <= now)
				{
					next = next.AddDays(1);
				}
				return next.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
			}
			List<int> days = schedule.Days ?? new List<int>();
			if (days.Count == 0)
			{
				return "";
			}
			for (int offset = 0; offset <= 7; offset++)
			{
				DateTime candidate = now.Date.AddDays(offset).Add(time);
				if (candidate > now && days.Contains((int)candidate.DayOfWeek))
				{
					return candidate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
				}
			}
			return "";
		}

		private static bool BroadcastIsDue(BroadcastCampaign campaign)
		{
			if (campaign == null || string.IsNullOrWhiteSpace(campaign.NextRun))
			{
				return false;
			}
			DateTime next;
			return DateTime.TryParseExact(campaign.NextRun, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out next) && next <= DateTime.Now;
		}

		private static List<string> BroadcastReadTargets(JToken token, string kind)
		{
			if (string.Equals(kind, "status", StringComparison.Ordinal))
			{
				return new List<string>();
			}
			List<string> raw = new List<string>();
			JArray array = token as JArray;
			if (array != null)
			{
				foreach (JToken item in array)
				{
					raw.Add(item == null ? "" : item.ToString());
				}
			}
			else if (token != null)
			{
				raw.AddRange((token.ToString() ?? "").Split(new string[] { "\r\n", "\n", "\r" }, StringSplitOptions.None));
			}
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			List<string> result = new List<string>();
			foreach (string line in raw)
			{
				if (result.Count >= BroadcastMaxTargets)
				{
					break;
				}
				if (string.IsNullOrWhiteSpace(line))
				{
					continue;
				}
				if (string.Equals(kind, "broadcast", StringComparison.Ordinal))
				{
					List<string> numbers = BroadcastNumbersInLine(line);
					foreach (string number in numbers)
					{
						string key = number.Replace("+", "");
						if (seen.Add(key))
						{
							result.Add(number);
						}
						if (result.Count >= BroadcastMaxTargets)
						{
							break;
						}
					}
					continue;
				}
				string group = line.Trim();
				int comma = group.LastIndexOf(',');
				if (comma >= 0)
				{
					group = group.Substring(comma + 1).Trim();
				}
				if (group.Length == 0)
				{
					continue;
				}
				if (group.IndexOf("chat.whatsapp.com", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					throw new InvalidOperationException(BroadcastText("Use group IDs, not invite links. Open the group to copy its ID.", "استخدم معرّفات المجموعات وليس روابط الدعوة. افتح المجموعة لنسخ معرّفها."));
				}
				if (seen.Add(group))
				{
					result.Add(group);
				}
			}
			if (result.Count >= BroadcastMaxTargets && array != null && array.Count > BroadcastMaxTargets)
			{
				throw new InvalidOperationException(BroadcastText("This campaign has too many targets. Keep it under 5000.", "تحتوي الحملة على أهداف كثيرة. اجعلها أقل من 5000."));
			}
			return result;
		}

		private static BroadcastAttachment BroadcastReadAttachment(JObject campaignJson, BroadcastAttachment existing, string kind)
		{
			bool remove = campaignJson.Value<bool?>("removeAttachment") ?? false;
			if (remove)
			{
				return null;
			}
			JToken token = campaignJson["attach"];
			if (token == null || token.Type == JTokenType.Null)
			{
				return existing;
			}
			JObject attachJson = token as JObject;
			if (attachJson == null)
			{
				return existing;
			}
			string base64 = (attachJson.Value<string>("base64") ?? "").Trim();
			if (base64.Length == 0)
			{
				return existing;
			}
			string fileName = Path.GetFileName(attachJson.Value<string>("fileName") ?? "attachment");
			if (string.IsNullOrWhiteSpace(fileName))
			{
				fileName = "attachment";
			}
			string mime = (attachJson.Value<string>("mime") ?? "").Trim();
			if (mime.Length == 0)
			{
				mime = BroadcastMimeFromName(fileName);
			}
			BroadcastAttachment attach = new BroadcastAttachment
			{
				Base64 = base64,
				FileName = fileName,
				Mime = mime
			};
			string attachKind = BroadcastAttachmentKind(attach);
			if (string.Equals(kind, "status", StringComparison.Ordinal) && attachKind != "image")
			{
				throw new InvalidOperationException(BroadcastText("Status campaigns need an image.", "حملات الحالة تحتاج صورة."));
			}
			return attach;
		}

		private static string BroadcastAttachmentKind(BroadcastAttachment attach)
		{
			if (attach == null || string.IsNullOrWhiteSpace(attach.Base64))
			{
				return "";
			}
			string mime = (attach.Mime ?? "").Trim().ToLowerInvariant();
			if (mime.StartsWith("image/", StringComparison.Ordinal))
			{
				return "image";
			}
			if (mime.StartsWith("audio/", StringComparison.Ordinal))
			{
				return "audio";
			}
			string name = (attach.FileName ?? "").ToLowerInvariant();
			if (name.EndsWith(".png") || name.EndsWith(".jpg") || name.EndsWith(".jpeg") || name.EndsWith(".webp") || name.EndsWith(".gif"))
			{
				return "image";
			}
			if (name.EndsWith(".mp3") || name.EndsWith(".ogg") || name.EndsWith(".opus") || name.EndsWith(".m4a") || name.EndsWith(".wav"))
			{
				return "audio";
			}
			return "file";
		}

		private static string BroadcastMimeFromName(string name)
		{
			string value = (name ?? "").ToLowerInvariant();
			if (value.EndsWith(".png"))
			{
				return "image/png";
			}
			if (value.EndsWith(".jpg") || value.EndsWith(".jpeg"))
			{
				return "image/jpeg";
			}
			if (value.EndsWith(".webp"))
			{
				return "image/webp";
			}
			if (value.EndsWith(".gif"))
			{
				return "image/gif";
			}
			if (value.EndsWith(".mp3"))
			{
				return "audio/mpeg";
			}
			if (value.EndsWith(".ogg") || value.EndsWith(".opus"))
			{
				return "audio/ogg";
			}
			if (value.EndsWith(".m4a"))
			{
				return "audio/mp4";
			}
			if (value.EndsWith(".wav"))
			{
				return "audio/wav";
			}
			return "application/octet-stream";
		}

		private static string BroadcastNormalizePhone(string value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return "";
			}
			string digits = new string(value.Where(char.IsDigit).ToArray());
			if (digits.Length == 0)
			{
				return "";
			}
			if (digits.StartsWith("00", StringComparison.Ordinal))
			{
				digits = digits.Substring(2);
			}
			if (PhoneRules.AutoPrefix)
			{
				string country = PhoneRules.CountryCode;
				if (digits.StartsWith(country, StringComparison.Ordinal))
				{
					string local = digits.Substring(country.Length);
					if (local.Length >= 8 && local.Length <= 10)
					{
						return "+" + digits;
					}
				}
				if (digits.StartsWith("0", StringComparison.Ordinal) && digits.Length >= 9)
				{
					return "+" + country + digits.Substring(1);
				}
				if (digits.Length == 9 && digits.StartsWith("5", StringComparison.Ordinal))
				{
					return "+" + country + digits;
				}
			}
			if (digits.Length >= 10 && digits.Length <= 15)
			{
				return "+" + digits;
			}
			return "";
		}

		private static List<string> BroadcastNumbersInLine(string line)
		{
			List<string> result = new List<string>();
			string[] cells = (line ?? "").Split(new char[] { ',', ';', '\t', '|' }, StringSplitOptions.None);
			foreach (string cell in cells)
			{
				string[] tokens = cell.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
				foreach (string token in tokens)
				{
					string value = BroadcastNormalizePhone(token);
					if (value.Length > 0 && !result.Contains(value))
					{
						result.Add(value);
					}
				}
			}
			if (result.Count > 0)
			{
				return result;
			}
			foreach (Match match in broadcastPhoneRegex.Matches(line ?? ""))
			{
				string value = BroadcastNormalizePhone(match.Value);
				if (value.Length > 0 && !result.Contains(value))
				{
					result.Add(value);
				}
			}
			if (result.Count > 0)
			{
				return result;
			}
			string normalized = BroadcastNormalizePhone(line);
			if (normalized.Length > 0)
			{
				result.Add(normalized);
			}
			return result;
		}

		private static BroadcastImportResult BroadcastParseNumbers(string text)
		{
			BroadcastImportResult result = new BroadcastImportResult();
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			string[] lines = (text ?? "").Split(new string[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
			foreach (string line in lines)
			{
				if (result.Numbers.Count >= BroadcastMaxTargets)
				{
					break;
				}
				if (string.IsNullOrWhiteSpace(line))
				{
					continue;
				}
				if (!line.Any(char.IsDigit))
				{
					continue;
				}
				List<string> numbers = BroadcastNumbersInLine(line);
				if (numbers.Count == 0)
				{
					result.Invalid++;
					continue;
				}
				foreach (string number in numbers)
				{
					string key = number.Replace("+", "");
					if (!seen.Add(key))
					{
						result.Duplicates++;
						continue;
					}
					result.Numbers.Add(number);
					if (result.Numbers.Count >= BroadcastMaxTargets)
					{
						break;
					}
				}
			}
			return result;
		}

		private WebCommandResult BroadcastImportNumbers(JObject payload)
		{
			BroadcastImportResult result = BroadcastParseNumbers(payload.Value<string>("text") ?? "");
			return new WebCommandResult
			{
				Data = new
				{
					numbers = result.Numbers,
					count = result.Numbers.Count,
					duplicates = result.Duplicates,
					invalid = result.Invalid
				}
			};
		}

		private WebCommandResult BroadcastDelete(JObject payload)
		{
			BroadcastStore store = BroadcastGetStore();
			BroadcastCampaign campaign = BroadcastFindCampaign(store, payload.Value<string>("id") ?? "");
			if (campaign == null)
			{
				throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
			}
			if (string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal) || string.Equals(broadcastRunningCampaignId, campaign.Id, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException(BroadcastText("Stop the campaign before deleting it.", "أوقف الحملة قبل حذفها."));
			}
			store.Campaigns.Remove(campaign);
			GoogleDeleteCampaignEvent(campaign.CalendarEventId);
			if (string.Equals(broadcastRequestedRunId, campaign.Id, StringComparison.OrdinalIgnoreCase))
			{
				broadcastRequestedRunId = "";
			}
			BroadcastPersist();
			return new WebCommandResult
			{
				Data = new { deleted = true, id = campaign.Id }
			};
		}

		private WebCommandResult BroadcastToggle(JObject payload)
		{
			BroadcastStore store = BroadcastGetStore();
			BroadcastCampaign campaign = BroadcastFindCampaign(store, payload.Value<string>("id") ?? "");
			if (campaign == null)
			{
				throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
			}
			bool enabled = payload.Value<bool?>("enabled") ?? !campaign.Enabled;
			campaign.Enabled = enabled;
			if (!enabled)
			{
				campaign.NextRun = "";
				if (string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal))
				{
					if (broadcastEngineBusy)
					{
						broadcastStopRequested = true;
					}
					else
					{
						campaign.Status = BroadcastPaused;
						BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
					}
				}
			}
			else if (!string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal) && !string.Equals(campaign.Status, BroadcastPaused, StringComparison.Ordinal))
			{
				DateTime next = BroadcastOnceDateTime(campaign.Schedule);
				if (!string.Equals(campaign.Schedule.Mode, "once", StringComparison.Ordinal) || next > DateTime.Now)
				{
					campaign.NextRun = BroadcastComputeNextRun(campaign.Schedule, DateTime.Now);
				}
				else
				{
					campaign.NextRun = "";
				}
			}
			BroadcastPersist();
			return new WebCommandResult
			{
				Data = new { campaign = BroadcastCampaignView(campaign) }
			};
		}

		private WebCommandResult BroadcastRun(JObject payload)
		{
			if (SendGuardIsPaused())
			{
				throw new InvalidOperationException(BroadcastText("Sending is paused in the Safety Center. Resume it there first.", "الإرسال متوقف في مركز الأمان. أعد تفعيله أولًا."));
			}
			BroadcastStore store = BroadcastGetStore();
			BroadcastCampaign campaign = BroadcastFindCampaign(store, payload.Value<string>("id") ?? "");
			if (campaign == null)
			{
				throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
			}
			if (broadcastEngineBusy || (BroadcastAnyRunning(store) && !string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal)))
			{
				throw new InvalidOperationException(BroadcastText("Another campaign is already running. Stop it first.", "هناك حملة أخرى قيد التشغيل. أوقفها أولًا."));
			}
			if (string.Equals(campaign.Kind, "status", StringComparison.Ordinal))
			{
				if (campaign.Attach == null || !string.Equals(BroadcastAttachmentKind(campaign.Attach), "image", StringComparison.Ordinal))
				{
					throw new InvalidOperationException(BroadcastText("Choose an image for the status.", "اختر صورة للحالة."));
				}
			}
			else if (campaign.Targets.Count == 0)
			{
				throw new InvalidOperationException(BroadcastText("This campaign has no targets.", "لا تحتوي هذه الحملة على أهداف."));
			}
			broadcastStopRequested = false;
			broadcastRequestedRunId = campaign.Id;
			BroadcastEnsureStarted();
			_ = BroadcastProcessDueSafely();
			return new WebCommandResult
			{
				Data = new { started = true, id = campaign.Id }
			};
		}

		private WebCommandResult BroadcastStop(JObject payload)
		{
			BroadcastStore store = BroadcastGetStore();
			string id = (payload.Value<string>("id") ?? "").Trim();
			BroadcastCampaign campaign = string.IsNullOrWhiteSpace(id)
				? store.Campaigns.FirstOrDefault(item => item != null && string.Equals(item.Status, BroadcastRunning, StringComparison.Ordinal))
				: BroadcastFindCampaign(store, id);
			if (campaign == null)
			{
				return new WebCommandResult { Data = new { stopped = false } };
			}
			if (broadcastEngineBusy && (string.IsNullOrWhiteSpace(broadcastRunningCampaignId) || string.Equals(broadcastRunningCampaignId, campaign.Id, StringComparison.OrdinalIgnoreCase)))
			{
				broadcastStopRequested = true;
				return new WebCommandResult
				{
					Data = new { stopping = true, id = campaign.Id }
				};
			}
			bool retryCancelled = false;
			if (string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal))
			{
				campaign.Status = BroadcastPaused;
				BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
				BroadcastPersist();
			}
			else if (string.Equals(campaign.Status, BroadcastPaused, StringComparison.Ordinal))
			{
				retryCancelled = !string.IsNullOrWhiteSpace(campaign.NextRun);
				campaign.NextRun = "";
				BroadcastLog(campaign, BroadcastText("Automatic retry cancelled.", "تم إلغاء الإعادة التلقائية."));
				BroadcastPersist();
			}
			if (string.Equals(broadcastRequestedRunId, campaign.Id, StringComparison.OrdinalIgnoreCase))
			{
				broadcastRequestedRunId = "";
			}
			return new WebCommandResult
			{
				Data = new { stopped = true, id = campaign.Id, retryCancelled }
			};
		}

		private WebCommandResult BroadcastPickFile(JObject payload)
		{
			string purpose = (payload.Value<string>("purpose") ?? "attach").Trim().ToLowerInvariant();
			string filter;
			string title;
			if (purpose == "csv")
			{
				title = BroadcastText("Import numbers from a file", "استيراد الأرقام من ملف");
				filter = BroadcastText("CSV or text file (*.csv;*.txt)|*.csv;*.txt|All files (*.*)|*.*", "ملف CSV أو نص (*.csv;*.txt)|*.csv;*.txt|كل الملفات (*.*)|*.*");
			}
			else if (purpose == "status")
			{
				title = BroadcastText("Choose a status image", "اختر صورة الحالة");
				filter = BroadcastText("Images (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp", "صور (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp");
			}
			else
			{
				title = BroadcastText("Choose an attachment", "اختر مرفقًا");
				filter = BroadcastText("Images and audio (*.png;*.jpg;*.jpeg;*.webp;*.gif;*.mp3;*.ogg;*.opus;*.m4a;*.wav)|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.mp3;*.ogg;*.opus;*.m4a;*.wav|All files (*.*)|*.*", "صور وصوت (*.png;*.jpg;*.jpeg;*.webp;*.gif;*.mp3;*.ogg;*.opus;*.m4a;*.wav)|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.mp3;*.ogg;*.opus;*.m4a;*.wav|كل الملفات (*.*)|*.*");
			}
			using (OpenFileDialog dialog = DialogHelper.Prepare(new OpenFileDialog
			{
				Title = title,
				Filter = filter,
				CheckFileExists = true,
				RestoreDirectory = true,
				Multiselect = false
			}))
			{
				if (dialog.ShowDialog(this) != DialogResult.OK)
				{
					return new WebCommandResult { Data = new { cancelled = true } };
				}
				string path = dialog.FileName;
				long size = 0;
				try
				{
					size = new FileInfo(path).Length;
				}
				catch (Exception)
				{
				}
				if (purpose == "csv")
				{
					if (size > 10L * 1024L * 1024L)
					{
						throw new InvalidOperationException(BroadcastText("That file is too large. Choose a CSV under 10 MB.", "الملف كبير جدًا. اختر ملف CSV أقل من 10 ميغابايت."));
					}
					string text = File.ReadAllText(path, Encoding.UTF8).TrimStart('\uFEFF');
					return new WebCommandResult
					{
						Data = new
						{
							cancelled = false,
							kind = "csv",
							fileName = Path.GetFileName(path),
							text,
							size,
							path
						}
					};
				}
				if (size > BroadcastMaxAttachmentBytes)
				{
					throw new InvalidOperationException(BroadcastText("That file is too large. Choose a file under 16 MB.", "الملف كبير جدًا. اختر ملفًا أقل من 16 ميغابايت."));
				}
				string mime = BroadcastMimeFromName(path);
				BroadcastAttachment attach = new BroadcastAttachment
				{
					Base64 = Convert.ToBase64String(File.ReadAllBytes(path)),
					FileName = Path.GetFileName(path),
					Mime = mime
				};
				string kind = BroadcastAttachmentKind(attach);
				if (purpose == "status" && kind != "image")
				{
					throw new InvalidOperationException(BroadcastText("Choose a JPG, PNG, or WebP image for the status.", "اختر صورة JPG أو PNG أو WebP للحالة."));
				}
				if (kind != "image" && kind != "audio")
				{
					throw new InvalidOperationException(BroadcastText("Choose an image or audio file.", "اختر صورة أو ملف صوت."));
				}
				return new WebCommandResult
				{
					Data = new
					{
						cancelled = false,
						kind,
						base64 = attach.Base64,
						fileName = attach.FileName,
						mime = attach.Mime,
						size,
						path
					}
				};
			}
		}

		private WebCommandResult BroadcastExportReport(JObject payload)
		{
			BroadcastStore store = BroadcastGetStore();
			string id = (payload.Value<string>("id") ?? "").Trim();
			List<BroadcastCampaign> campaigns;
			if (string.IsNullOrWhiteSpace(id))
			{
				campaigns = store.Campaigns.Where(campaign => campaign != null).ToList();
			}
			else
			{
				BroadcastCampaign campaign = BroadcastFindCampaign(store, id);
				if (campaign == null)
				{
					throw new InvalidOperationException(BroadcastText("That campaign no longer exists. Refresh the list.", "لم تعد هذه الحملة موجودة. حدّث القائمة."));
				}
				campaigns = new List<BroadcastCampaign> { campaign };
			}
			if (campaigns.Count == 0)
			{
				throw new InvalidOperationException(BroadcastText("There are no campaigns to export.", "لا توجد حملات للتصدير."));
			}
			using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
			{
				Title = BroadcastText("Export broadcast report", "تصدير تقرير الحملات"),
				Filter = BroadcastText("CSV report (*.csv)|*.csv", "تقرير CSV (*.csv)|*.csv"),
				DefaultExt = "csv",
				AddExtension = true,
				OverwritePrompt = true,
				RestoreDirectory = true,
				FileName = "broadcast-report-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv"
			}))
			{
				if (dialog.ShowDialog(this) != DialogResult.OK)
				{
					return new WebCommandResult { Data = new { saved = false } };
				}
				StringBuilder builder = new StringBuilder();
				builder.AppendLine(BroadcastCsv(BroadcastText("Broadcast report", "تقرير الحملات")));
				builder.AppendLine(BroadcastCsv(BroadcastText("Generated", "تاريخ الإنشاء")) + "," + BroadcastCsv(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
				builder.AppendLine();
				builder.AppendLine(string.Join(",", new string[]
				{
					BroadcastCsv(BroadcastText("Campaign", "الحملة")),
					BroadcastCsv(BroadcastText("Kind", "النوع")),
					BroadcastCsv(BroadcastText("Status", "الحالة")),
					BroadcastCsv(BroadcastText("Enabled", "مفعّلة")),
					BroadcastCsv(BroadcastText("Sent", "أُرسل")),
					BroadcastCsv(BroadcastText("Failed", "فشل")),
					BroadcastCsv(BroadcastText("Skipped", "تم تجاوزه")),
					BroadcastCsv(BroadcastText("Targets", "الأهداف")),
					BroadcastCsv(BroadcastText("Last run", "آخر تشغيل")),
					BroadcastCsv(BroadcastText("Next run", "التشغيل القادم")),
					BroadcastCsv(BroadcastText("Message", "الرسالة"))
				}));
				foreach (BroadcastCampaign campaign in campaigns)
				{
					builder.AppendLine(string.Join(",", new string[]
					{
						BroadcastCsv(campaign.Name),
						BroadcastCsv(BroadcastKindLabel(campaign.Kind)),
						BroadcastCsv(BroadcastStatusLabel(campaign.Status)),
						BroadcastCsv(campaign.Enabled ? BroadcastText("Yes", "نعم") : BroadcastText("No", "لا")),
						BroadcastCsv(campaign.Sent.ToString(CultureInfo.InvariantCulture)),
						BroadcastCsv(campaign.Failed.ToString(CultureInfo.InvariantCulture)),
						BroadcastCsv(campaign.Skipped.ToString(CultureInfo.InvariantCulture)),
						BroadcastCsv(campaign.Targets.Count.ToString(CultureInfo.InvariantCulture)),
						BroadcastCsv(campaign.LastRun),
						BroadcastCsv(campaign.NextRun),
						BroadcastCsv(campaign.Message)
					}));
				}
				builder.AppendLine();
				builder.AppendLine(string.Join(",", new string[]
				{
					BroadcastCsv(BroadcastText("Log", "السجل")),
					BroadcastCsv(BroadcastText("Campaign", "الحملة")),
					BroadcastCsv(BroadcastText("Entry", "الحدث"))
				}));
				foreach (BroadcastCampaign campaign in campaigns)
				{
					foreach (string entry in campaign.Log)
					{
						builder.AppendLine(string.Join(",", new string[]
						{
							BroadcastCsv(BroadcastText("Activity", "نشاط")),
							BroadcastCsv(campaign.Name),
							BroadcastCsv(entry)
						}));
					}
				}
				File.WriteAllText(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
				return new WebCommandResult
				{
					Data = new
					{
						saved = true,
						path = dialog.FileName,
						campaigns = campaigns.Count
					}
				};
			}
		}

		private static string BroadcastStatusLabel(string status)
		{
			switch (BroadcastNormalizeStatus(status))
			{
			case BroadcastRunning:
				return BroadcastText("Running", "قيد التشغيل");
			case BroadcastDone:
				return BroadcastText("Done", "مكتملة");
			case BroadcastPaused:
				return BroadcastText("Paused", "متوقفة");
			case BroadcastError:
				return BroadcastText("Needs attention", "تحتاج مراجعة");
			default:
				return BroadcastText("Idle", "خاملة");
			}
		}

		private static string BroadcastKindLabel(string kind)
		{
			switch (BroadcastNormalizeKind(kind))
			{
			case "group":
				return BroadcastText("Groups", "مجموعات");
			case "status":
				return BroadcastText("Status", "حالة");
			default:
				return BroadcastText("Numbers", "أرقام");
			}
		}

		private static string BroadcastCsv(string value)
		{
			string text = value ?? "";
			if (text.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
			{
				return "\"" + text.Replace("\"", "\"\"") + "\"";
			}
			return text;
		}

		private WebCommandResult BroadcastPreview(JObject payload)
		{
			string message = payload.Value<string>("message") ?? "";
			if (string.IsNullOrWhiteSpace(message))
			{
				string id = (payload.Value<string>("campaignId") ?? payload.Value<string>("id") ?? "").Trim();
				BroadcastCampaign campaign = BroadcastFindCampaign(BroadcastGetStore(), id);
				if (campaign != null)
				{
					message = campaign.Message;
				}
			}
			if (string.IsNullOrWhiteSpace(message))
			{
				throw new InvalidOperationException(BroadcastText("Write a message to preview it.", "اكتب رسالة لمعاينتها."));
			}
			string name = (payload.Value<string>("name") ?? "").Trim();
			string number = (payload.Value<string>("number") ?? "").Trim();
			if (name.Length == 0)
			{
				name = BroadcastText("Ahmed", "أحمد");
			}
			if (number.Length == 0)
			{
				number = "+966500000000";
			}
			return new WebCommandResult
			{
				Data = new
				{
					text = BroadcastRender(message, name, number),
					name,
					number
				}
			};
		}

		private static List<object> BroadcastTemplates()
		{
			List<object> templates = new List<object>();
			templates.Add(new
			{
				id = "friday",
				nameEn = "Friday blessing",
				nameAr = "جمعة مباركة",
				textEn = "Friday blessings to you and your family. May your day be filled with peace and joy. 🌿",
				textAr = "جمعة مباركة لك ولعائلتك، وكل عام وأنتم بخير. 🌿",
				group = "occasion"
			});
			templates.Add(new
			{
				id = "weekend",
				nameEn = "Weekend offer",
				nameAr = "عروض الويكند",
				textEn = "Weekend offer! Enjoy [a|20%|30%] off selected items until [DATE]. Reply ORDER to reserve yours.",
				textAr = "عروض الويكند! خصم [a|20%|30%] على مجموعة مختارة حتى [DATE]. أرسل «طلب» لحجز طلبك.",
				group = "offer"
			});
			templates.Add(new
			{
				id = "eid",
				nameEn = "Eid greeting",
				nameAr = "تهنئة العيد",
				textEn = "Eid Mubarak! May your home be full of joy. [a|Our Eid offer is live|Enjoy our Eid collection] — reply for details.",
				textAr = "عيد مبارك! أسعد الله أيامكم. [a|عرض العيد متاح الآن|تشكيلة العيد وصلت] — راسلنا للتفاصيل.",
				group = "occasion"
			});
			templates.Add(new
			{
				id = "ramadan",
				nameEn = "Ramadan offer",
				nameAr = "عرض رمضان",
				textEn = "Ramadan Kareem! [a|Our Ramadan offers are here|Browse our Ramadan collection]. Delivery is available until [TIME].",
				textAr = "رمضان كريم! [a|عروض رمضان وصلت|تصفح تشكيلة رمضان]. التوصيل متاح حتى [TIME].",
				group = "occasion"
			});
			templates.Add(new
			{
				id = "national",
				nameEn = "National Day",
				nameAr = "اليوم الوطني",
				textEn = "Happy National Day! Celebrate with [a|20% off|special prices] on all orders this week. 🇸🇦",
				textAr = "اليوم الوطني! احتفل معنا [a|بخصم 20%|بأسعار خاصة] على جميع الطلبات هذا الأسبوع. 🇸🇦",
				group = "occasion"
			});
			templates.Add(new
			{
				id = "price",
				nameEn = "Price inquiry",
				nameAr = "استفسار عن السعر",
				textEn = "Hello [NAME], the price of [a|your requested item|this item] is [a|SAR 99|SAR 149]. Would you like to order?",
				textAr = "مرحبًا [NAME]، سعر [a|المنتج المطلوب|هذا المنتج] هو [a|99 ريال|149 ريال]. هل ترغب بالطلب؟",
				group = "service"
			});
			templates.Add(new
			{
				id = "delivery",
				nameEn = "Delivery details",
				nameAr = "تفاصيل التوصيل",
				textEn = "Hello [NAME], we deliver to your area. Orders before [TIME] arrive the same day. Delivery fee is [a|free|SAR 15].",
				textAr = "مرحبًا [NAME]، نوصل إلى منطقتك. الطلبات قبل [TIME] تصل في نفس اليوم. رسوم التوصيل [a|مجانية|15 ريال].",
				group = "service"
			});
			templates.Add(new
			{
				id = "order",
				nameEn = "Order confirmed",
				nameAr = "تأكيد الطلب",
				textEn = "Hello [NAME], your order is confirmed. We will contact you on [PHONE] when it is ready. Thank you!",
				textAr = "مرحبًا [NAME]، تم تأكيد طلبك. سنتواصل معك على [PHONE] عند جاهزيته. شكرًا لك!",
				group = "service"
			});
			templates.Add(new
			{
				id = "reminder",
				nameEn = "Appointment reminder",
				nameAr = "تذكير بالموعد",
				textEn = "Hello [NAME], a friendly reminder about your [a|appointment|order] on [DATE] at [TIME]. Reply YES to confirm.",
				textAr = "مرحبًا [NAME]، تذكير ودّي بموعد [a|الموعد|الطلب] يوم [DATE] الساعة [TIME]. أرسل «نعم» للتأكيد.",
				group = "service"
			});
			templates.Add(new
			{
				id = "thanks",
				nameEn = "Thank you",
				nameAr = "شكر وتقدير",
				textEn = "Thank you [NAME]! We appreciate your order. If you are happy with us, a review helps a lot. 🌟",
				textAr = "شكرًا [NAME]! نقدّر طلبك. إذا أعجبتك خدمتنا، تقييمك يساعدنا كثيرًا. 🌟",
				group = "service"
			});
			return templates;
		}

		private static string BroadcastRender(string template, string name, string number)
		{
			return ProjectCommon.ReplaceKeyMarker(template ?? "", null, name ?? "", number ?? "");
		}

		private static void BroadcastLog(BroadcastCampaign campaign, string message)
		{
			if (campaign == null)
			{
				return;
			}
			if (campaign.Log == null)
			{
				campaign.Log = new List<string>();
			}
			campaign.Log.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + (message ?? ""));
			if (campaign.Log.Count > BroadcastMaxLogLines)
			{
				campaign.Log.RemoveRange(0, campaign.Log.Count - BroadcastMaxLogLines);
			}
		}

		private int BroadcastRandomDelay(BroadcastSettings settings)
		{
			int min = settings == null ? 20 : settings.MinDelay;
			int max = settings == null ? 45 : settings.MaxDelay;
			min = BroadcastClamp(min, 5, 600);
			max = BroadcastClamp(max, min, 600);
			lock (broadcastRandom)
			{
				return broadcastRandom.Next(min, max + 1);
			}
		}

		private async Task BroadcastProcessDueSafely()
		{
			try
			{
				await BroadcastProcessDue();
			}
			catch (Exception ex)
			{
				broadcastRequestedRunId = "";
				Utils.LogError("Broadcast.Start", ex);
			}
		}

		private async Task BroadcastProcessDue()
		{
			if (broadcastEngineBusy || IsDisposed || Disposing)
			{
				return;
			}
			if (SendGuardIsPaused())
			{
				broadcastRequestedRunId = "";
				return;
			}
			BroadcastStore store = BroadcastGetStore();
			if (BroadcastEnsureDaily(store))
			{
				BroadcastPersist();
			}
			BroadcastCampaign campaign = null;
			string requested = broadcastRequestedRunId;
			broadcastRequestedRunId = "";
			if (!string.IsNullOrWhiteSpace(requested))
			{
				campaign = BroadcastFindCampaign(store, requested);
				if (campaign == null)
				{
					return;
				}
				broadcastStopRequested = false;
			}
			if (campaign == null)
			{
				campaign = store.Campaigns.FirstOrDefault(item => item != null && string.Equals(item.Status, BroadcastRunning, StringComparison.Ordinal));
			}
			if (campaign == null)
			{
				if (!BroadcastAnyRunning(store))
				{
					broadcastStopRequested = false;
				}
				campaign = store.Campaigns
					.Where(item => item != null && item.Enabled
						&& (string.Equals(item.Status, BroadcastIdle, StringComparison.Ordinal)
							|| string.Equals(item.Status, BroadcastError, StringComparison.Ordinal)
							|| string.Equals(item.Status, BroadcastPaused, StringComparison.Ordinal))
						&& BroadcastIsDue(item))
					.OrderBy(item => item.NextRun ?? "")
					.FirstOrDefault();
			}
			if (campaign == null)
			{
				return;
			}
			broadcastEngineBusy = true;
			broadcastRunningCampaignId = campaign.Id;
			try
			{
				await BroadcastRunCampaign(campaign);
			}
			finally
			{
				broadcastEngineBusy = false;
				broadcastRunningCampaignId = "";
				broadcastStopRequested = false;
			}
		}

		private async Task BroadcastRunCampaign(BroadcastCampaign campaign)
		{
			BroadcastStore store = BroadcastGetStore();
			try
			{
				if (string.Equals(campaign.Kind, "status", StringComparison.Ordinal) && broadcastStopRequested)
				{
					campaign.Status = BroadcastPaused;
					BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
					BroadcastPersist();
					return;
				}
				bool resume = string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal)
					|| string.Equals(campaign.Status, BroadcastPaused, StringComparison.Ordinal);
				if (!resume)
				{
					campaign.Sent = 0;
					campaign.Failed = 0;
					campaign.Skipped = 0;
					campaign.Cursor = 0;
				}
				campaign.Status = BroadcastRunning;
				campaign.LastRun = BroadcastNowText();
				campaign.NextRun = "";
				BroadcastLog(campaign, resume
					? BroadcastText("Campaign resumed.", "تم استئناف الحملة.")
					: BroadcastText("Campaign started.", "بدأت الحملة."));
				BroadcastPersist();

				if (BroadcastEnsureDaily(store))
				{
					BroadcastPersist();
				}
				BroadcastSettings settings = store.Settings;
				if (store.Daily.Sent >= settings.DailyCap)
				{
					campaign.Status = BroadcastPaused;
					BroadcastLog(campaign, BroadcastText("Daily cap reached. Campaign paused until tomorrow.", "تم بلوغ الحد اليومي. تم إيقاف الحملة حتى الغد."));
					BroadcastPersist();
					return;
				}
				if (SendGuardIsPaused())
				{
					campaign.Status = BroadcastPaused;
					BroadcastLog(campaign, BroadcastText("Sending is paused in the Safety Center. Campaign paused.", "الإرسال متوقف في مركز الأمان. تم إيقاف الحملة."));
					BroadcastPersist();
					return;
				}
				if (!string.Equals(webConnection, "connected", StringComparison.Ordinal))
				{
					BroadcastStopForConnection(campaign, BroadcastText("WhatsApp is not connected. Open WhatsApp, then run the campaign again.", "واتساب غير متصل. افتح واتساب ثم شغّل الحملة مجددًا."));
					return;
				}
				YajesBrowser browser = Utils.waSenderBrowser;
				if (browser == null || browser.IsDisposed)
				{
					BroadcastStopForConnection(campaign, BroadcastText("WhatsApp is not open. Open it, then run the campaign again.", "واتساب غير مفتوح. افتحه ثم شغّل الحملة مجددًا."));
					return;
				}
				WebView2 view = Utils.GetActiveWebView(browser);
				if (view == null || view.IsDisposed || view.CoreWebView2 == null)
				{
					BroadcastStopForConnection(campaign, BroadcastText("WhatsApp is still starting. Try again in a moment.", "واتساب ما زال يبدأ. أعد المحاولة بعد لحظات."));
					return;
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
					campaign.Status = BroadcastPaused;
					BroadcastLog(campaign, BroadcastText("WhatsApp is not ready: ", "واتساب غير جاهز: ") + ex.Message);
					BroadcastPersist();
					return;
				}
				if (string.Equals(campaign.Kind, "status", StringComparison.Ordinal))
				{
					await BroadcastRunStatus(campaign, view, store);
					return;
				}
				string attachKind = BroadcastAttachmentKind(campaign.Attach);
				if (attachKind == "file")
				{
					campaign.Status = BroadcastError;
					BroadcastLog(campaign, BroadcastText("The attachment must be an image or audio file.", "يجب أن يكون المرفق صورة أو ملف صوت."));
					BroadcastPersist();
					return;
				}
				int total = campaign.Targets.Count;
				if (total == 0)
				{
					campaign.Status = BroadcastError;
					BroadcastLog(campaign, BroadcastText("This campaign has no targets.", "لا تحتوي هذه الحملة على أهداف."));
					BroadcastPersist();
					return;
				}
				if (campaign.Cursor < 0 || campaign.Cursor > total)
				{
					campaign.Cursor = 0;
				}
				int attempts = 0;
				for (int index = campaign.Cursor; index < total; index++)
				{
					if (IsDisposed || Disposing)
					{
						campaign.Status = BroadcastPaused;
						BroadcastPersist();
						break;
					}
					if (broadcastStopRequested)
					{
						campaign.Status = BroadcastPaused;
						BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
						BroadcastPersist();
						break;
					}
					if (SendGuardIsPaused())
					{
						campaign.Status = BroadcastPaused;
						BroadcastLog(campaign, BroadcastText("Sending is paused in the Safety Center. Campaign paused.", "الإرسال متوقف في مركز الأمان. تم إيقاف الحملة."));
						BroadcastPersist();
						break;
					}
					if (!string.Equals(webConnection, "connected", StringComparison.Ordinal))
					{
						BroadcastStopForConnection(campaign, BroadcastText("WhatsApp disconnected. Sending stopped.", "انقطع اتصال واتساب. تم إيقاف الإرسال."));
						break;
					}
					if (view.IsDisposed || view.CoreWebView2 == null)
					{
						BroadcastStopForConnection(campaign, BroadcastText("WhatsApp disconnected. Sending stopped.", "انقطع اتصال واتساب. تم إيقاف الإرسال."));
						break;
					}
					if (BroadcastEnsureDaily(store))
					{
						BroadcastPersist();
					}
					if (store.Daily.Sent >= settings.DailyCap)
					{
						campaign.Status = BroadcastPaused;
						BroadcastLog(campaign, BroadcastText("Daily cap reached. Campaign paused until tomorrow.", "تم بلوغ الحد اليومي. تم إيقاف الحملة حتى الغد."));
						BroadcastPersist();
						break;
					}
					if (SendGuardDailyCapReached())
					{
						campaign.Status = BroadcastPaused;
						BroadcastLog(campaign, BroadcastText("Safety Center daily cap reached. Campaign paused until tomorrow.", "تم بلوغ الحد اليومي في مركز الأمان. تم إيقاف الحملة حتى الغد."));
						BroadcastPersist();
						break;
					}
					string target = (campaign.Targets[index] ?? "").Trim();
					if (target.Length == 0)
					{
						campaign.Skipped++;
						campaign.Cursor = index + 1;
						BroadcastLog(campaign, BroadcastText("Skipped an empty target.", "تم تجاوز هدف فارغ."));
						BroadcastPersist();
						if (!await BroadcastBetween(campaign, settings, attempts, index, total))
						{
							BroadcastPersist();
							break;
						}
						continue;
					}
					if (string.Equals(campaign.Kind, "broadcast", StringComparison.Ordinal) && SendGuardIsBlocked(target))
					{
						campaign.Skipped++;
						campaign.Cursor = index + 1;
						BroadcastLog(campaign, BroadcastText("Skipped ", "تم تجاوز ") + target + ": " + SendGuardReason(target));
						BroadcastPersist();
						if (!await BroadcastBetween(campaign, settings, attempts, index, total))
						{
							BroadcastPersist();
							break;
						}
						continue;
					}
					if (settings.ValidateNumbers && string.Equals(campaign.Kind, "broadcast", StringComparison.Ordinal))
					{
						int valid = 0;
						string validationTarget = target.StartsWith("+", StringComparison.Ordinal) ? target.Substring(1) : target;
						try
						{
							bool exists = await WPPHelper.getChatSync(view, validationTarget);
							if (!exists)
							{
								await Task.Delay(1500);
								exists = await WPPHelper.getChatSync(view, validationTarget);
							}
							valid = exists ? 1 : 0;
						}
						catch (Exception ex)
						{
							valid = 0;
							BroadcastLog(campaign, BroadcastText("Could not validate ", "تعذر التحقق من ") + target + ": " + ex.Message);
						}
						if (valid != 1)
						{
							campaign.Skipped++;
							campaign.Cursor = index + 1;
							BroadcastLog(campaign, BroadcastText("Skipped invalid number ", "تم تجاوز رقم غير صالح ") + target);
							BroadcastPersist();
							if (!await BroadcastBetween(campaign, settings, attempts, index, total))
							{
								BroadcastPersist();
								break;
							}
							continue;
						}
					}
					if (broadcastStopRequested)
					{
						campaign.Status = BroadcastPaused;
						BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
						BroadcastPersist();
						break;
					}
					string name = string.Equals(campaign.Kind, "broadcast", StringComparison.Ordinal) ? target : campaign.Name;
					bool sent = false;
					try
					{
						sent = await BroadcastDeliver(view, campaign, target, attachKind, name, target);
					}
					catch (Exception ex)
					{
						sent = false;
						BroadcastLog(campaign, BroadcastText("Send error: ", "خطأ في الإرسال: ") + ex.Message);
					}
					if (sent)
					{
						campaign.Sent++;
						if (store.Daily.Sent < store.Settings.DailyCap)
						{
							store.Daily.Sent++;
						}
						SendGuardRecord(target, name);
						if (string.Equals(campaign.Kind, "broadcast", StringComparison.Ordinal))
						{
							InboxRecordOutgoing(target, name);
						}
					}
					else
					{
						campaign.Failed++;
					}
					attempts++;
					campaign.Cursor = index + 1;
					BroadcastLog(campaign, sent
						? BroadcastText("Sent to ", "تم الإرسال إلى ") + target
						: BroadcastText("Failed to send to ", "تعذر الإرسال إلى ") + target);
					BroadcastPersist();
					if (!await BroadcastBetween(campaign, settings, attempts, index, total))
					{
						BroadcastPersist();
						break;
					}
				}
				if (string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal) && campaign.Cursor >= total)
				{
					BroadcastCompleteCampaign(campaign);
				}
				else if (string.Equals(campaign.Status, BroadcastRunning, StringComparison.Ordinal))
				{
					campaign.Status = BroadcastPaused;
					BroadcastPersist();
				}
			}
			catch (Exception ex)
			{
				campaign.Status = BroadcastError;
				BroadcastLog(campaign, BroadcastText("Campaign error: ", "خطأ في الحملة: ") + ex.Message);
				BroadcastPersist();
				Utils.LogError("Broadcast.Engine", ex);
			}
		}

		private void BroadcastStopForConnection(BroadcastCampaign campaign, string message)
		{
			BroadcastLog(campaign, message);
			BroadcastSettings settings = BroadcastGetStore().Settings;
			campaign.Status = BroadcastPaused;
			if (settings != null && !settings.PauseOnDisconnect && campaign.Enabled)
			{
				campaign.NextRun = DateTime.Now.AddMinutes(5).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
				BroadcastLog(campaign, BroadcastText("It will retry in 5 minutes.", "ستُعاد المحاولة بعد 5 دقائق."));
			}
			BroadcastPersist();
		}

		private async Task<bool> BroadcastBetween(BroadcastCampaign campaign, BroadcastSettings settings, int attempts, int index, int total)
		{
			if (index >= total - 1)
			{
				return true;
			}
			if (attempts > 0 && attempts % BroadcastPauseEvery == 0)
			{
				BroadcastLog(campaign, BroadcastText("Cooling down for 5 minutes after 20 messages.", "استراحة 5 دقائق بعد 20 رسالة."));
				BroadcastPersist();
				return await BroadcastWait(BroadcastCooldownSeconds, campaign);
			}
			return await BroadcastWait(BroadcastRandomDelay(settings), campaign);
		}

		private async Task<bool> BroadcastWait(int seconds, BroadcastCampaign campaign)
		{
			DateTime deadline = DateTime.UtcNow.AddSeconds(Math.Max(1, seconds));
			while (DateTime.UtcNow < deadline)
			{
				if (IsDisposed || Disposing)
				{
					campaign.Status = BroadcastPaused;
					return false;
				}
				if (broadcastStopRequested)
				{
					campaign.Status = BroadcastPaused;
					BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
					BroadcastPersist();
					return false;
				}
				if (SendGuardIsPaused())
				{
					campaign.Status = BroadcastPaused;
					BroadcastLog(campaign, BroadcastText("Sending is paused in the Safety Center. Campaign paused.", "الإرسال متوقف في مركز الأمان. تم إيقاف الحملة."));
					BroadcastPersist();
					return false;
				}
				if (!string.Equals(webConnection, "connected", StringComparison.Ordinal))
				{
					BroadcastStopForConnection(campaign, BroadcastText("WhatsApp disconnected. Sending stopped.", "انقطع اتصال واتساب. تم إيقاف الإرسال."));
					return false;
				}
				double remaining = (deadline - DateTime.UtcNow).TotalMilliseconds;
				await Task.Delay((int)Math.Max(100, Math.Min(500, remaining)));
			}
			return true;
		}

		private async Task BroadcastRunStatus(BroadcastCampaign campaign, WebView2 view, BroadcastStore store)
		{
			if (broadcastStopRequested)
			{
				campaign.Status = BroadcastPaused;
				BroadcastLog(campaign, BroadcastText("Stopped by the user.", "تم الإيقاف بواسطة المستخدم."));
				BroadcastPersist();
				return;
			}
			if (SendGuardIsPaused())
			{
				campaign.Status = BroadcastPaused;
				BroadcastLog(campaign, BroadcastText("Sending is paused in the Safety Center. Campaign paused.", "الإرسال متوقف في مركز الأمان. تم إيقاف الحملة."));
				BroadcastPersist();
				return;
			}
			if (!string.Equals(webConnection, "connected", StringComparison.Ordinal))
			{
				BroadcastStopForConnection(campaign, BroadcastText("WhatsApp disconnected. Sending stopped.", "انقطع اتصال واتساب. تم إيقاف الإرسال."));
				return;
			}
			if (campaign.Attach == null || !string.Equals(BroadcastAttachmentKind(campaign.Attach), "image", StringComparison.Ordinal))
			{
				campaign.Status = BroadcastError;
				BroadcastLog(campaign, BroadcastText("Choose an image for the status.", "اختر صورة للحالة."));
				BroadcastPersist();
				return;
			}
			if (store.Daily.Sent >= store.Settings.DailyCap)
			{
				campaign.Status = BroadcastPaused;
				BroadcastLog(campaign, BroadcastText("Daily cap reached. Campaign paused until tomorrow.", "تم بلوغ الحد اليومي. تم إيقاف الحملة حتى الغد."));
				BroadcastPersist();
				return;
			}
			if (SendGuardDailyCapReached())
			{
				campaign.Status = BroadcastPaused;
				BroadcastLog(campaign, BroadcastText("Safety Center daily cap reached. Campaign paused until tomorrow.", "تم بلوغ الحد اليومي في مركز الأمان. تم إيقاف الحملة حتى الغد."));
				BroadcastPersist();
				return;
			}
			string caption = BroadcastRender(campaign.Message, campaign.Name, "");
			bool sent;
			try
			{
				sent = await WPPHelper.SendAttachmentsync(view, "status@broadcast", campaign.Attach.Base64, campaign.Attach.FileName, caption, null);
			}
			catch (Exception ex)
			{
				sent = false;
				BroadcastLog(campaign, BroadcastText("Status upload failed: ", "فشل نشر الحالة: ") + ex.Message);
			}
			if (!sent)
			{
				campaign.Status = BroadcastError;
				campaign.Cursor = 0;
				campaign.Failed = 1;
				campaign.NextRun = "";
				BroadcastLog(campaign, BroadcastText("Status posting is not supported by this installed WhatsApp Web build (SendAttachmentsync returned false). Campaign stopped without sending.", "نشر الحالة غير مدعوم في إصدار واتساب ويب المثبت (أعاد SendAttachmentsync القيمة false). تم إيقاف الحملة دون إرسال."));
				BroadcastPersist();
				return;
			}
			campaign.Sent = 1;
			campaign.Failed = 0;
			campaign.Skipped = 0;
			campaign.Cursor = 1;
			if (store.Daily.Sent < store.Settings.DailyCap)
			{
				store.Daily.Sent++;
			}
			BroadcastLog(campaign, BroadcastText("Status posted.", "تم نشر الحالة."));
			BroadcastCompleteCampaign(campaign);
		}

		private void BroadcastCompleteCampaign(BroadcastCampaign campaign)
		{
			bool failedOnly = campaign.Failed > 0 && campaign.Sent == 0;
			if (string.Equals(campaign.Schedule.Mode, "once", StringComparison.Ordinal))
			{
				campaign.Status = failedOnly ? BroadcastError : BroadcastDone;
				campaign.NextRun = "";
			}
			else
			{
				campaign.Status = failedOnly ? BroadcastError : BroadcastIdle;
				campaign.Cursor = 0;
				campaign.NextRun = BroadcastComputeNextRun(campaign.Schedule, DateTime.Now);
			}
			BroadcastLog(campaign, BroadcastText("Campaign finished. Sent: ", "اكتملت الحملة. أُرسل: ") + campaign.Sent.ToString(CultureInfo.InvariantCulture)
				+ BroadcastText(", failed: ", "، فشل: ") + campaign.Failed.ToString(CultureInfo.InvariantCulture)
				+ BroadcastText(", skipped: ", "، تم تجاوزه: ") + campaign.Skipped.ToString(CultureInfo.InvariantCulture));
			BroadcastPersist();
		}

		private async Task<bool> BroadcastDeliver(WebView2 view, BroadcastCampaign campaign, string target, string attachKind, string name, string number)
		{
			string text = BroadcastRender(campaign.Message, name, number);
			bool isGroup = string.Equals(campaign.Kind, "group", StringComparison.Ordinal);
			string sendTarget = !isGroup && target.StartsWith("+", StringComparison.Ordinal) ? target.Substring(1) : target;
			if (attachKind == "image" || attachKind == "file")
			{
				return await WPPHelper.SendAttachmentsync(view, sendTarget, campaign.Attach.Base64, campaign.Attach.FileName, text, null);
			}
			if (attachKind == "audio")
			{
				string mime = string.IsNullOrWhiteSpace(campaign.Attach.Mime) ? "audio/ogg" : campaign.Attach.Mime;
				string data = "data:" + mime + ";base64," + campaign.Attach.Base64;
				return WPPHelper.sendAudioFileSync(view, sendTarget, data);
			}
			return await WPPHelper.SendMessageSync(view, sendTarget, text, isGroup, false, null);
		}
	}
}
