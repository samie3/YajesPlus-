using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Models;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using WASender;
using WASender.Models;
using WASender.enums;

namespace YajesPlus;

/// <summary>
/// The campaign run page and the campaign results inside the main window (WebUI routes "campaign-run" and
/// "campaign-results"). RunSingle and RunGroup still send the messages; their windows stay hidden and this part
/// starts them, reads their progress every second and pushes it to the page as "campaign-run" messages.
/// </summary>
public partial class YajesForm
{
	private ICampaignRunEngine activeRun;

	private Timer runTicker;

	private bool runAutoStarted;

	private bool runBrowserShown;

	private bool runWaitShown;

	private bool runNeedsNavigate;

	// 1.0.20: the page a run shows its progress on: "campaign-run", or "quick-send" for a run started from the Send page
	// (progress, pause / stop and "send again to the ones not sent" stay on that page).
	private string runHomeRoute = "campaign-run";

	private bool runCancelled;

	private readonly List<CampaignRunRow> runRows = new List<CampaignRunRow>();

	private readonly HashSet<object> runLogged = new HashSet<object>();

	private string runLastPush = "";

	private string runLastReportId = "";

	private const int RunRowTextPreview = 400;

	// ----- Starting a run --------------------------------------------------------------------------------

	/// <summary>Starts a campaign in the main window's run page. Replaces OpenTool(run window).</summary>
	internal void StartRunInApp(Form engineForm, string homeRoute = null)
	{
		runHomeRoute = homeRoute == "quick-send" ? "quick-send" : "campaign-run";
		if (!(engineForm is ICampaignRunEngine engine))
		{
			OpenTool(engineForm, engineForm.Text);
			return;
		}
		ReleaseActiveRun();
		activeRun = engine;
		runAutoStarted = false;
		runBrowserShown = false;
		runCancelled = false;
		runRows.Clear();
		runLogged.Clear();
		runLastPush = "";
		try
		{
			engine.AttachInApp(PresentRunBrowser);
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun", ex);
		}
		runNeedsNavigate = true;
		if (toolHost != null && toolHost.Visible)
		{
			toolHost.CloseCurrent();
		}
		if (runTicker == null)
		{
			runTicker = new Timer { Interval = 1000 };
			runTicker.Tick += delegate { RunTick(); };
		}
		runTicker.Start();
		// A campaign started from the page connects WhatsApp right away; a scheduled one connects by itself.
		if (!engine.IsScheduled)
		{
			try
			{
				engine.Connect();
			}
			catch (Exception ex)
			{
				Utils.LogError("CampaignRun", ex);
			}
		}
		RunTick();
		PushWebState();
	}

	/// <summary>Shows WhatsApp inside the main window while it connects (QR code if needed). Once it is connected the
	/// app comes back to the run page by itself.</summary>
	private void PresentRunBrowser(YajesBrowser browser)
	{
		if (browser == null || browser.IsDisposed)
		{
			return;
		}
		bool alreadyShared = ReferenceEquals(Utils.waSenderBrowser, browser);
		Utils.waSenderBrowser = browser;
		if (alreadyShared && webConnection == "connected")
		{
			// Already connected: no need to show WhatsApp, the run page says it is getting ready.
			return;
		}
		runBrowserShown = true;
		OpenTool(browser, Strings.Browser);
	}

	private bool RunIsFinished(ICampaignRunEngine engine)
	{
		return engine != null && (runCancelled || engine.Status == CampaignStatusEnum.Finish || engine.Monitor.FinishedAt.HasValue);
	}

	/// <summary>The running campaign for the old "is a campaign running" checks (launch, pause and stop buttons).</summary>
	private ICampaignRunEngine ActiveRunningCampaign()
	{
		ICampaignRunEngine engine = activeRun;
		if (engine == null || engine is Form form && form.IsDisposed || RunIsFinished(engine))
		{
			return null;
		}
		return engine;
	}

	private void ReleaseActiveRun()
	{
		ICampaignRunEngine engine = activeRun;
		activeRun = null;
		if (engine == null)
		{
			return;
		}
		try
		{
			if (!(engine is Form form) || !form.IsDisposed)
			{
				engine.Release();
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun", ex);
		}
	}

	// ----- Live progress ---------------------------------------------------------------------------------

	private void RunTick()
	{
		ICampaignRunEngine engine = activeRun;
		if (engine == null || engine is Form form && form.IsDisposed)
		{
			runTicker?.Stop();
			if (engine != null)
			{
				activeRun = null;
				PostRun(new { active = false, lastReportId = runLastReportId });
				PushWebState();
			}
			return;
		}
		if (runNeedsNavigate && webShell != null && webShell.IsReady && (toolHost == null || !toolHost.Visible))
		{
			runNeedsNavigate = false;
			OpenWebPage(runHomeRoute);
		}
		// 1.0.17: signed out in the middle of a campaign: show WhatsApp (QR code) once; when it is signed in again the
		// run continues by itself and the run page comes back (below).
		string wait = engine.WhatsAppWait;
		if (wait == "qr" || wait == "elsewhere")
		{
			if (!runWaitShown && engine.Browser != null && !engine.Browser.IsDisposed)
			{
				runWaitShown = true;
				runBrowserShown = true;
				OpenTool(engine.Browser, Strings.Browser);
			}
		}
		else
		{
			runWaitShown = false;
		}
		if (engine.Connection == InitStatusEnum.Initialised && wait == null)
		{
			if (!runAutoStarted)
			{
				runAutoStarted = true;
				if (!engine.IsScheduled)
				{
					try
					{
						engine.StartSending();
					}
					catch (Exception ex)
					{
						Utils.LogError("CampaignRun", ex);
					}
				}
			}
			if (runBrowserShown)
			{
				runBrowserShown = false;
				if (toolHost != null && toolHost.Visible && toolHost.Current == engine.Browser)
				{
					OpenWebPage(runHomeRoute);
				}
			}
		}
		List<CampaignRunRow> fresh = CollectRunRows(engine);
		object summary = RunSummary(engine);
		string key = Newtonsoft.Json.JsonConvert.SerializeObject(summary);
		if (fresh.Count > 0 || key != runLastPush)
		{
			runLastPush = key;
			PostRun(summary, fresh, runRows.Count - fresh.Count);
		}
		if (RunIsFinished(engine))
		{
			runTicker?.Stop();
			PushWebState();
		}
	}

	private void PostRun(object run, List<CampaignRunRow> rows = null, int rowBase = 0)
	{
		if (webShell == null || !webShell.IsReady)
		{
			return;
		}
		webShell.PostObject(new
		{
			type = "campaign-run",
			run,
			rowBase,
			rows = (rows ?? new List<CampaignRunRow>()).Select(RowView).ToList()
		});
	}

	/// <summary>Adds the recipients finished since the last check to the live table, in the order they finished.</summary>
	private List<CampaignRunRow> CollectRunRows(ICampaignRunEngine engine)
	{
		List<CampaignRunRow> fresh = new List<CampaignRunRow>();
		foreach (CampaignRunTarget target in engine.Targets())
		{
			if (!target.Done || runLogged.Contains(target.Key))
			{
				continue;
			}
			runLogged.Add(target.Key);
			CampaignRunRow row = BuildRunRow(engine, target);
			row.Key = target.Key;
			row.At = DateTime.Now;
			runRows.Add(row);
			fresh.Add(row);
		}
		return fresh;
	}

	private static CampaignRunRow BuildRunRow(ICampaignRunEngine engine, CampaignRunTarget target)
	{
		List<string> texts = engine.Monitor.TextsFor(target.Key);
		string status = target.Done ? target.Status : (engine.Monitor.StopRequested || engine.Connection == InitStatusEnum.Stopped ? "Stopped" : "NotReached");
		string outcome = target.Done ? CampaignRunMonitor.Outcome(status) : "notSent";
		// The old loop marks a recipient as sent even when WhatsApp logged out before anything went out; a recipient
		// with no message prepared for them was not sent to.
		if (outcome == "sent" && texts.Count == 0)
		{
			outcome = "failed";
			status = "NotSent";
		}
		return new CampaignRunRow
		{
			Target = target.Target ?? "",
			Name = target.Name ?? "",
			Sender = target.Sender ?? "",
			Outcome = outcome,
			Reason = status,
			Texts = texts
		};
	}

	private static List<object> RunNotSentTargets(ICampaignRunEngine engine)
	{
		List<object> list = new List<object>();
		if (engine == null || engine.IsGroups)
		{
			return list;
		}
		foreach (CampaignRunTarget target in engine.Targets())
		{
			CampaignRunRow row = BuildRunRow(engine, target);
			// 1.0.23: only temporary failures are offered again (SendLedger.IsTemporaryFailure): never a number that is
			// not on WhatsApp, blocked, invalid or in cooldown.
			if (row.Outcome == "sent" || row.Outcome == "skipped" || !SendLedger.IsTemporaryFailure(row.Reason) || string.IsNullOrWhiteSpace(row.Target))
			{
				continue;
			}
			list.Add(new { target = row.Target, name = row.Name ?? "" });
		}
		return list;
	}

	private static object RowView(CampaignRunRow row)
	{
		string text = row.Texts != null && row.Texts.Count > 0 ? string.Join("\n\n", row.Texts) : "";
		return new
		{
			target = row.Target,
			name = row.Name,
			sender = row.Sender,
			outcome = row.Outcome,
			reason = row.Reason,
			at = row.At.HasValue ? row.At.Value.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) : "",
			text = text.Length > RunRowTextPreview ? text.Substring(0, RunRowTextPreview) + "…" : text
		};
	}

	private object RunSummary(ICampaignRunEngine engine)
	{
		CampaignRunMonitor monitor = engine.Monitor;
		List<CampaignRunTarget> targets = engine.Targets();
		int total = targets.Count;
		int done = runRows.Count;
		int sent = runRows.Count(r => r.Outcome == "sent");
		int failed = runRows.Count(r => r.Outcome == "failed");
		int skipped = runRows.Count(r => r.Outcome == "skipped");
		int remaining = Math.Max(0, total - done);
		string state = RunStateName(engine);
		SingleSettingModel pace = engine.PaceSettings;
		double eta = -1;
		if (state == "running" || state == "paused" || state == "waiting")
		{
			double perItem = 0;
			if (pace != null)
			{
				// What the pace settings promise: the wait after each message plus the longer break every N messages.
				double wait = (pace.delayAfterEveryMessageFrom + pace.delayAfterEveryMessageTo) / 2.0;
				double pause = pace.delayAfterMessages > 0 ? (pace.delayAfterMessagesFrom + pace.delayAfterMessagesTo) / 2.0 / pace.delayAfterMessages : 0;
				perItem = wait + pause + 3;
			}
			double active = monitor.ActiveTime().TotalSeconds;
			if (done >= 3 && active > 0)
			{
				perItem = active / done;
			}
			eta = perItem > 0 ? Math.Round(perItem * remaining) : -1;
		}
		bool showCurrent = state == "running" || state == "paused" || state == "stopping";
		AckCounts ticks = RunTicks(monitor.Id);
		return new
		{
			active = true,
			id = monitor.Id,
			name = engine.CampaignName ?? "",
			kind = engine.IsGroups ? "groups" : "contacts",
			scheduled = engine.IsScheduled,
			connection = RunConnectionName(engine),
			state,
			total,
			done,
			sent,
			failed,
			skipped,
			remaining,
			// 1.0.19: delivered / read ticks so far (null until a message of this campaign is followed).
			tracked = ticks == null ? (int?)null : ticks.Tracked,
			delivered = ticks == null ? (int?)null : ticks.Delivered,
			read = ticks == null ? (int?)null : ticks.Read,
			percent = total > 0 ? (int)Math.Floor(done * 100.0 / total) : 0,
			current = showCurrent && !string.IsNullOrEmpty(monitor.CurrentTarget) ? new { target = monitor.CurrentTarget, name = monitor.CurrentName } : null,
			startedAt = monitor.StartedAt.HasValue ? monitor.StartedAt.Value.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) : "",
			elapsed = (int)monitor.ActiveTime().TotalSeconds,
			eta,
			pace = pace == null ? null : new
			{
				waitFrom = pace.delayAfterEveryMessageFrom,
				waitTo = pace.delayAfterEveryMessageTo,
				pauseEvery = pace.delayAfterMessages,
				pauseFrom = pace.delayAfterMessagesFrom,
				pauseTo = pace.delayAfterMessagesTo
			},
			reportId = monitor.ReportId ?? "",
			check = state == "checking" || (state == "paused" && engine.Checking) ? new { done = engine.CheckedCount, total = engine.CheckTotal } : null,
			problem = engine.Problem ?? "",
			// 1.0.23: why it holds ("paused", "safety", "daily-limit") and the per-account progress.
			hold = engine.Hold ?? "",
			accounts = engine.Accounts().Select(a => new { id = a.Id, name = a.Name, number = a.Number, status = a.Status, sent = a.Sent, remainingToday = a.RemainingToday, failed = a.Failed, delivered = a.Delivered, read = a.Read, pending = a.Pending }).ToList()
		};
	}

	private string runTicksId;

	private DateTime runTicksAt = DateTime.MinValue;

	private AckCounts runTicks;

	/// <summary>Delivered / read counts of the running campaign, read from the database at most every 5 seconds.</summary>
	private AckCounts RunTicks(string campaignId)
	{
		if (string.IsNullOrEmpty(campaignId))
		{
			return null;
		}
		if (campaignId == runTicksId && DateTime.UtcNow - runTicksAt < TimeSpan.FromSeconds(5))
		{
			return runTicks;
		}
		runTicksId = campaignId;
		runTicksAt = DateTime.UtcNow;
		try
		{
			AckCounts counts = SendQueue.Shared.CountAcks(campaignId);
			runTicks = counts.Tracked > 0 ? counts : null;
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun.Ticks", ex);
			runTicks = null;
		}
		return runTicks;
	}

	/// <summary>Highest tick per recipient (key as <see cref="SendQueue.AckTarget"/>) of the running campaign; empty when
	/// nothing is running or the queue cannot be read.</summary>
	private Dictionary<string, int> RunTargetTicks(ICampaignRunEngine engine)
	{
		string campaignId = engine?.Monitor?.Id;
		if (string.IsNullOrEmpty(campaignId))
		{
			return new Dictionary<string, int>();
		}
		try
		{
			return SendQueue.Shared.AcksByTarget(campaignId);
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun.TargetTicks", ex);
			return new Dictionary<string, int>();
		}
	}

	private string RunStateName(ICampaignRunEngine engine)
	{
		if (runCancelled)
		{
			return "cancelled";
		}
		if (engine.PauseHeld && !engine.Monitor.StopRequested && engine.Status != CampaignStatusEnum.Finish && engine.Status != CampaignStatusEnum.Stopped)
		{
			// 1.0.23: paused in any state, also while connecting or checking the numbers.
			return "paused";
		}
		if (engine.Checking && engine.Status == CampaignStatusEnum.NotStarted)
		{
			return engine.Monitor.StopRequested ? "stopping" : "checking";
		}
		switch (engine.Status)
		{
		case CampaignStatusEnum.Running:
			return engine.Monitor.StopRequested ? "stopping" : "running";
		case CampaignStatusEnum.Paused:
			return "paused";
		case CampaignStatusEnum.Finish:
			return engine.Monitor.StopRequested || engine.Connection == InitStatusEnum.Stopped ? "stopped" : "finished";
		case CampaignStatusEnum.Stopped:
			return engine.Monitor.FinishedAt.HasValue ? "stopped" : "stopping";
		default:
			return "waiting";
		}
	}

	private string RunConnectionName(ICampaignRunEngine engine)
	{
		// 1.0.17: waiting for the QR scan / "Use here" / the network, before the start or in the middle.
		string wait = engine.WhatsAppWait;
		if (wait == "qr")
		{
			return "signin";
		}
		if (wait == "elsewhere")
		{
			return "elsewhere";
		}
		if (wait == "offline")
		{
			return "offline";
		}
		switch (engine.Connection)
		{
		case InitStatusEnum.Initialising:
			// The window the run uses is already connected: it is only getting the sending script ready.
			return webConnection == "connected" && engine.Browser != null && !engine.Browser.IsDisposed && ReferenceEquals(engine.Browser, Utils.waSenderBrowser) ? "preparing" : "connecting";
		case InitStatusEnum.Initialised:
			return "connected";
		case InitStatusEnum.Unable:
			return "failed";
		case InitStatusEnum.Stopped:
			return "lost";
		default:
			return "idle";
		}
	}

	// ----- Report ----------------------------------------------------------------------------------------

	private static string CampaignRunDataFolder()
	{
		return Path.GetDirectoryName(ScheduleSettingsFilePath()) ?? Config.GetTempFolderPath();
	}

	/// <summary>Called by RunSingle and RunGroup when a campaign ends (finished or stopped): saves the result in the
	/// app and tells the run page where to open it.</summary>
	internal void SaveCampaignRunReport(ICampaignRunEngine engine)
	{
		if (engine == null)
		{
			return;
		}
		try
		{
			CampaignRunMonitor monitor = engine.Monitor;
			if (engine == activeRun)
			{
				CollectRunRows(engine);
			}
			Dictionary<object, CampaignRunRow> logged = new Dictionary<object, CampaignRunRow>();
			if (engine == activeRun)
			{
				foreach (CampaignRunRow seenRow in runRows)
				{
					if (seenRow.Key != null && !logged.ContainsKey(seenRow.Key))
					{
						logged[seenRow.Key] = seenRow;
					}
				}
			}
			CampaignRunReport report = new CampaignRunReport
			{
				Id = monitor.Id,
				Name = string.IsNullOrWhiteSpace(engine.CampaignName) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : engine.CampaignName,
				Kind = engine.IsGroups ? "groups" : "contacts",
				Scheduled = engine.IsScheduled,
				Stopped = monitor.StopRequested || engine.Connection == InitStatusEnum.Stopped,
				StartedAt = monitor.StartedAt ?? monitor.CreatedAt,
				FinishedAt = monitor.FinishedAt ?? DateTime.Now,
				ActiveSeconds = (int)monitor.ActiveTime().TotalSeconds
			};
			int index = 0;
			foreach (MesageModel message in engine.Templates)
			{
				index++;
				if (message == null)
				{
					continue;
				}
				report.Templates.Add(new CampaignRunTemplate
				{
					Index = index,
					Text = message.longMessage ?? "",
					Files = (message.files ?? new List<FilesModel>()).Where(f => f != null && !string.IsNullOrWhiteSpace(f.filePath)).Select(f => Path.GetFileName(f.filePath)).ToList()
				});
			}
			foreach (CampaignRunTarget target in engine.Targets())
			{
				CampaignRunRow row = logged.TryGetValue(target.Key, out CampaignRunRow seen) ? seen : BuildRunRow(engine, target);
				report.Rows.Add(new CampaignRunRow
				{
					Target = row.Target,
					Name = row.Name,
					Sender = row.Sender,
					Outcome = row.Outcome,
					Reason = row.Reason,
					At = row.At,
					Texts = engine.Monitor.TextsFor(target.Key)
				});
			}
			report.Total = report.Rows.Count;
			report.Sent = report.Rows.Count(r => r.Outcome == "sent");
			report.Failed = report.Rows.Count(r => r.Outcome == "failed");
			report.Skipped = report.Rows.Count(r => r.Outcome == "skipped");
			report.NotSent = report.Rows.Count(r => r.Outcome == "notSent");
			CampaignRunReportStore.Save(CampaignRunDataFolder(), report);
			monitor.ReportId = report.Id;
			runLastReportId = report.Id;
		}
		catch (Exception ex)
		{
			Utils.LogError("CampaignRun.Report", ex);
		}
		if (engine == activeRun)
		{
			RunTick();
		}
	}

	// ----- Commands from the page ------------------------------------------------------------------------

	private static bool IsCampaignRunCommand(string type)
	{
		return type.StartsWith("campaign-run.", StringComparison.Ordinal) || type.StartsWith("campaign-report.", StringComparison.Ordinal);
	}

	private WebCommandResult ExecuteCampaignRunCommand(string type, JObject payload)
	{
		ICampaignRunEngine engine = activeRun;
		if (engine is Form form && form.IsDisposed)
		{
			activeRun = null;
			engine = null;
		}
		switch (type)
		{
		case "campaign-run.state":
			return new WebCommandResult { Data = new { run = engine == null ? (object)new { active = false, lastReportId = runLastReportId } : RunSummary(engine), rows = runRows.Select(RowView).ToList() } };
		case "campaign-run.not-sent":
			// 1.0.20: "Send again to the ones not sent" on the Send page: failed and never reached recipients of the
			// current run. Not on WhatsApp, skipped (block list, safety, interrupted) and sent ones are left out.
			return new WebCommandResult { Data = new { targets = RunNotSentTargets(engine) } };
		case "campaign-run.ticks":
			// ux20: the highest WhatsApp tick per recipient of the running campaign, for the ticks on the live table.
			return new WebCommandResult { Data = new { ticks = RunTargetTicks(engine) } };
		case "campaign-run.connect":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate
				{
					if (activeRun != null)
					{
						activeRun.Connect();
						RunTick();
					}
					else
					{
						OpenWebBrowser();
					}
				}
			};
		case "campaign-run.show-whatsapp":
			return new WebCommandResult
			{
				Data = new { ok = true },
				After = delegate
				{
					YajesBrowser browser = activeRun != null ? activeRun.Browser : null;
					if (browser != null && !browser.IsDisposed)
					{
						OpenTool(browser, Strings.Browser);
					}
					else
					{
						OpenWebBrowser();
					}
				}
			};
		case "campaign-run.start":
			RequireRun(engine).StartSending();
			return RunCommandDone();
		case "campaign-run.pause":
		{
			// 1.0.23: valid in every state of a run that is not over; the answer says whether it really paused.
			ICampaignRunEngine run = RequireRun(engine);
			if (RunIsFinished(run))
			{
				throw new InvalidOperationException(CampaignText("The campaign has already ended.", "انتهت الحملة بالفعل."));
			}
			run.Pause();
			if (!run.PauseHeld)
			{
				throw new InvalidOperationException(CampaignText("The campaign could not be paused right now. Try Stop.", "تعذر الإيقاف المؤقت الآن. جرّب الإيقاف."));
			}
			return RunCommandDone();
		}
		case "campaign-run.skip-check":
			RequireRun(engine).SkipCheck();
			return RunCommandDone();
		case "campaign-run.resume":
		{
			ICampaignRunEngine run = RequireRun(engine);
			if (RunIsFinished(run))
			{
				throw new InvalidOperationException(CampaignText("The campaign has already ended.", "انتهت الحملة بالفعل."));
			}
			run.Resume();
			if (run.PauseHeld)
			{
				throw new InvalidOperationException(CampaignText("The campaign could not be resumed. Try again.", "تعذر استئناف الحملة. حاول مرة أخرى."));
			}
			return RunCommandDone();
		}
		case "campaign-run.stop":
		{
			ICampaignRunEngine run = RequireRun(engine);
			if (run.Status == CampaignStatusEnum.NotStarted && !RunIsFinished(run))
			{
				// Nothing was sent yet: the campaign is simply cancelled, there is no report to keep.
				runCancelled = true;
				run.Monitor.StopRequested = true;
				run.Monitor.Finish();
				ReleaseActiveRun();
				runRows.Clear();
				runLogged.Clear();
				runTicker?.Stop();
				return new WebCommandResult
				{
					Data = new { cancelled = true },
					After = delegate
					{
						PostRun(new { active = false, lastReportId = runLastReportId });
						PushWebState();
					}
				};
			}
			run.Stop();
			return RunCommandDone();
		}
		case "campaign-run.close":
			if (engine != null && !RunIsFinished(engine))
			{
				throw new InvalidOperationException(CampaignText("Stop the campaign before closing it.", "أوقف الحملة قبل إغلاقها."));
			}
			ReleaseActiveRun();
			runRows.Clear();
			runLogged.Clear();
			return new WebCommandResult { Data = new { ok = true }, After = PushWebState };
		case "campaign-report.list":
		{
			List<CampaignRunReport> reports = CampaignRunReportStore.List(CampaignRunDataFolder(), 300);
			CampaignRunReportStore.AddTicks(reports, withRows: false);
			return new WebCommandResult { Data = new { reports } };
		}
		case "campaign-report.get":
		{
			CampaignRunReport report = CampaignRunReportStore.Load(CampaignRunDataFolder(), payload.Value<string>("id") ?? "");
			if (report == null)
			{
				throw new InvalidOperationException(CampaignText("This report is no longer available.", "هذا التقرير لم يعد متاحًا."));
			}
			CampaignRunReportStore.AddTicks(new[] { report }, withRows: true);
			return new WebCommandResult { Data = new { report } };
		}
		case "campaign-report.delete":
			CampaignRunReportStore.Delete(CampaignRunDataFolder(), payload.Value<string>("id") ?? "");
			return new WebCommandResult { Data = new { ok = true } };
		case "campaign-report.export":
			return ExportCampaignRunReport(payload);
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static ICampaignRunEngine RequireRun(ICampaignRunEngine engine)
	{
		if (engine == null)
		{
			throw new InvalidOperationException(CampaignText("No campaign is running.", "لا توجد حملة قيد التشغيل."));
		}
		return engine;
	}

	private WebCommandResult RunCommandDone()
	{
		return new WebCommandResult { Data = new { ok = true }, After = delegate { RunTick(); PushWebState(); } };
	}

	// ----- Export (only when the user asks for a file) ---------------------------------------------------

	private WebCommandResult ExportCampaignRunReport(JObject payload)
	{
		CampaignRunReport report = CampaignRunReportStore.Load(CampaignRunDataFolder(), payload.Value<string>("id") ?? "");
		if (report == null)
		{
			throw new InvalidOperationException(CampaignText("This report is no longer available.", "هذا التقرير لم يعد متاحًا."));
		}
		bool excel = !string.Equals(payload.Value<string>("format"), "csv", StringComparison.OrdinalIgnoreCase);
		string safeName = new string((report.Name ?? "campaign").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c).ToArray()).Trim();
		if (safeName.Length == 0)
		{
			safeName = "campaign";
		}
		using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = CampaignText("Save campaign report", "حفظ تقرير الحملة"),
			Filter = excel ? "Excel (*.xlsx)|*.xlsx" : "CSV (*.csv)|*.csv",
			FileName = safeName + (excel ? ".xlsx" : ".csv"),
			OverwritePrompt = true
		});
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return new WebCommandResult { Data = new { cancelled = true, path = "" } };
		}
		bool rtl = Strings.IsRTL();
		CampaignRunReportStore.AddTicks(new[] { report }, withRows: true);
		string[] headers = rtl
			? new[] { "#", report.Kind == "groups" ? "المجموعة" : "الرقم", "الاسم", "النتيجة", "السبب", "أُرسل من", "الوقت", "الرسالة كما أُرسلت", "التسليم" }
			: new[] { "#", report.Kind == "groups" ? "Group" : "Number", "Name", "Result", "Reason", "Sent from", "Time", "Message as sent", "Delivery" };
		List<string[]> rows = new List<string[]>();
		int n = 0;
		foreach (CampaignRunRow row in report.Rows ?? new List<CampaignRunRow>())
		{
			n++;
			rows.Add(new[]
			{
				n.ToString(),
				row.Target ?? "",
				row.Name ?? "",
				OutcomeText(row.Outcome, rtl),
				ReasonText(row.Reason, rtl),
				row.Sender ?? "",
				row.At.HasValue ? row.At.Value.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) : "",
				row.Texts != null ? string.Join("\n\n", row.Texts) : "",
				TickText(row.Ack, rtl)
			});
		}
		if (excel)
		{
			ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
			using ExcelPackage package = new ExcelPackage();
			ExcelWorksheet sheet = package.Workbook.Worksheets.Add(rtl ? "التقرير" : "Report");
			sheet.View.RightToLeft = rtl;
			for (int c = 0; c < headers.Length; c++)
			{
				sheet.Cells[1, c + 1].Value = headers[c];
				sheet.Cells[1, c + 1].Style.Font.Bold = true;
			}
			for (int r = 0; r < rows.Count; r++)
			{
				for (int c = 0; c < headers.Length; c++)
				{
					// Text, never a formula: numbers keep their leading digits and a message starting with "=" stays text.
					sheet.Cells[r + 2, c + 1].Value = c == 0 ? (object)(r + 1) : rows[r][c];
				}
			}
			sheet.Column(2).Style.Numberformat.Format = "@";
			sheet.Column(8).Style.WrapText = true;
			sheet.Column(8).Width = 70;
			for (int c = 1; c <= 7; c++)
			{
				sheet.Column(c).AutoFit(8, 40);
			}
			sheet.Column(9).AutoFit(8, 20);
			package.SaveAs(new FileInfo(dialog.FileName));
		}
		else
		{
			using StreamWriter writer = new StreamWriter(dialog.FileName, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			writer.WriteLine(string.Join(",", headers.Select(SafeCsv)));
			foreach (string[] row in rows)
			{
				writer.WriteLine(string.Join(",", row.Select(SafeCsv)));
			}
		}
		return new WebCommandResult { Data = new { path = dialog.FileName } };
	}

	private static string SafeCsv(string value)
	{
		string text = value ?? "";
		if (text.Length > 0 && "=+-@".IndexOf(text[0]) >= 0 && !text.All(c => char.IsDigit(c) || c == '+'))
		{
			text = "'" + text;
		}
		return CsvEscape(text);
	}

	private static string TickText(int? ack, bool rtl)
	{
		if (!ack.HasValue || ack.Value < 2)
		{
			return "";
		}
		return ack.Value >= 3 ? (rtl ? "مقروءة" : "Read") : (rtl ? "تم التسليم" : "Delivered");
	}

	private static string OutcomeText(string outcome, bool rtl)
	{
		switch (outcome)
		{
		case "sent":
			return rtl ? "تم الإرسال" : "Sent";
		case "skipped":
			return rtl ? "تم التخطي" : "Skipped";
		case "notSent":
			return rtl ? "لم يُرسل" : "Not sent";
		default:
			return rtl ? "فشل" : "Failed";
		}
	}

	private static string ReasonText(string reason, bool rtl)
	{
		switch (reason ?? "")
		{
		case "Success":
			return "";
		case "LoggedOut":
			return rtl ? "تم تسجيل الخروج من واتساب" : "WhatsApp was logged out";
		case "ContactNotFound":
		case "NotAvailable":
			return rtl ? "الرقم ليس على واتساب" : "Not on WhatsApp";
		case "BlockListed_Ignored":
			return rtl ? "في قائمة الحظر" : "In your block list";
		case "Interrupted":
			return rtl ? "لم يُرسل مرة أخرى: توقف التطبيق أثناء الإرسال لهذا الرقم" : "Not sent again: the app stopped while sending to this one";
		case "SafeMode_Ignored":
			return rtl ? "تم التخطي للأمان (لا محادثة سابقة أو فترة انتظار)" : "Skipped for safety (no earlier chat, or cooling down)";
		case "CantSend_Group_Admin_Only_Or_Removed":
			return rtl ? "المشرفون فقط يرسلون، أو لم تعد في المجموعة" : "Only admins can send, or you are no longer in the group";
		case "GroupNotFound":
			return rtl ? "المجموعة غير موجودة" : "Group not found";
		case "NotSent":
			return rtl ? "واتساب لم يكن جاهزًا" : "WhatsApp was not ready";
		case "Stopped":
			return rtl ? "أُوقفت الحملة قبل الوصول إليه" : "Campaign stopped before this one";
		case "NotReached":
			return rtl ? "لم تصل الحملة إليه" : "Campaign did not reach this one";
		default:
			return rtl ? "تعذر الإرسال" : "Could not send";
		}
	}
}
