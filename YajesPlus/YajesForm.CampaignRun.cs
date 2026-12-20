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

	private bool runNeedsNavigate;

	private bool runCancelled;

	/// <summary>The rows of the live table, the counters and the saved results all come from here (one source).</summary>
	private readonly CampaignRunLedger runLedger = new CampaignRunLedger();

	private string runLastPush = "";

	private string runLastReportId = "";

	private const int RunRowTextPreview = 400;

	// ----- Starting a run --------------------------------------------------------------------------------

	/// <summary>Starts a campaign in the main window's run page. Replaces OpenTool(run window).</summary>
	internal void StartRunInApp(Form engineForm)
	{
		if (!(engineForm is ICampaignRunEngine engine))
		{
			OpenTool(engineForm, engineForm.Text);
			return;
		}
		if (activeRun != null && activeRun != engine && activeRun.Sending)
		{
			// Never replace a run whose loop is still sending: its last message would be lost from the results and the
			// next run would start in the middle of it. The callers already refuse while a campaign runs; this is the
			// last guard.
			Utils.LogError("CampaignRun", new InvalidOperationException("A campaign is still sending; the new one was not started."));
			try
			{
				engine.Release();
			}
			catch (Exception)
			{
			}
			Utils.showError(CampaignText("A campaign is still sending. Wait for it to finish or stop it first.", "توجد حملة قيد الإرسال الآن. انتظر انتهاءها أو أوقفها أولًا."));
			return;
		}
		ReleaseActiveRun();
		activeRun = engine;
		runAutoStarted = false;
		runBrowserShown = false;
		runCancelled = false;
		runLedger.Clear();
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
		// A loop that is still sending is never finished, whatever the status says.
		return engine != null && (runCancelled || !engine.Sending && (engine.Status == CampaignStatusEnum.Finish || engine.Monitor.FinishedAt.HasValue));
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
			OpenWebPage("campaign-run");
		}
		if (engine.Connection == InitStatusEnum.Initialised)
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
					OpenWebPage("campaign-run");
				}
			}
		}
		CollectRunRows(engine);
		PushRunProgress(engine);
		if (RunIsFinished(engine))
		{
			runTicker?.Stop();
			PushWebState();
		}
	}

	/// <summary>Hands the page every row it does not have yet (in order, with the index of the first) together with the
	/// counters computed from the same rows. Rows are marked as handed over only when the page got them, so a row that
	/// finished while the page was busy (or in the same second the campaign ended) still arrives.</summary>
	private void PushRunProgress(ICampaignRunEngine engine)
	{
		List<RunLedgerRow> fresh = runLedger.Unposted(out int rowBase);
		object summary = RunSummary(engine);
		string key = Newtonsoft.Json.JsonConvert.SerializeObject(summary);
		if (fresh.Count == 0 && key == runLastPush)
		{
			return;
		}
		if (PostRun(summary, fresh, rowBase))
		{
			runLastPush = key;
			runLedger.MarkPosted(rowBase, fresh.Count);
		}
	}

	private bool PostRun(object run, List<RunLedgerRow> rows = null, int rowBase = 0)
	{
		if (webShell == null || !webShell.IsReady)
		{
			return false;
		}
		webShell.PostObject(new
		{
			type = "campaign-run",
			run,
			rowBase,
			rows = (rows ?? new List<RunLedgerRow>()).Select(RowView).ToList()
		});
		return true;
	}

	/// <summary>Every recipient as the engine sees it now, with the texts really sent to them.</summary>
	private static List<RunTargetSnapshot> RunSnapshots(ICampaignRunEngine engine)
	{
		return engine.Targets().Select(target => new RunTargetSnapshot
		{
			Key = target.Key,
			Target = target.Target,
			Name = target.Name,
			Sender = target.Sender,
			Done = target.Done,
			Status = target.Status,
			Texts = engine.Monitor.TextsFor(target.Key)
		}).ToList();
	}

	/// <summary>Adds the recipients finished since the last check to the live table, in the order they finished.</summary>
	private void CollectRunRows(ICampaignRunEngine engine)
	{
		runLedger.Collect(RunSnapshots(engine), DateTime.Now);
	}

	private static object RowView(RunLedgerRow row)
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
		// The counters are computed from the very rows the table shows.
		RunCounts counts = runLedger.Counts();
		int total = counts.Total;
		int done = counts.Done;
		int remaining = counts.Remaining;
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
			sent = counts.Sent,
			pending = counts.Pending,
			failed = counts.Failed,
			skipped = counts.Skipped,
			notSent = counts.NotSent,
			remaining,
			percent = counts.Percent,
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
			check = state == "checking" ? new { done = engine.CheckedCount, total = engine.CheckTotal } : null
		};
	}

	private string RunStateName(ICampaignRunEngine engine)
	{
		if (runCancelled)
		{
			return "cancelled";
		}
		if (engine.Checking && engine.Status == CampaignStatusEnum.NotStarted)
		{
			return engine.Monitor.StopRequested ? "stopping" : "checking";
		}
		if (engine.Sending && engine.Status != CampaignStatusEnum.Paused)
		{
			// The loop is sending: running (or stopping), whatever an old status flag says.
			return engine.Monitor.StopRequested ? "stopping" : "running";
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
			bool isActive = engine == activeRun;
			List<RunTargetSnapshot> snapshots = RunSnapshots(engine);
			if (isActive)
			{
				// Rows added here are handed to the page by the RunTick below (PushRunProgress), like any other row.
				runLedger.Collect(snapshots, DateTime.Now);
			}
			bool stopped = monitor.StopRequested || engine.Connection == InitStatusEnum.Stopped;
			CampaignRunReport report = new CampaignRunReport
			{
				Id = monitor.Id,
				Name = string.IsNullOrWhiteSpace(engine.CampaignName) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : engine.CampaignName,
				Kind = engine.IsGroups ? "groups" : "contacts",
				Scheduled = engine.IsScheduled,
				Stopped = stopped,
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
			foreach (RunTargetSnapshot target in snapshots)
			{
				RunLedgerRow row = (isActive ? runLedger.RowFor(target.Key) : null) ?? CampaignRunLedger.BuildRow(target, target.Done, stopped);
				report.Rows.Add(new CampaignRunRow
				{
					Target = row.Target,
					Name = row.Name,
					Sender = row.Sender,
					Outcome = row.Outcome,
					Reason = row.Reason,
					At = row.At,
					Texts = target.Texts
				});
			}
			report.Total = report.Rows.Count;
			report.Sent = report.Rows.Count(r => r.Outcome == CampaignOutcome.Sent);
			report.Pending = report.Rows.Count(r => r.Outcome == CampaignOutcome.Pending);
			report.Failed = report.Rows.Count(r => r.Outcome == CampaignOutcome.Failed);
			report.Skipped = report.Rows.Count(r => r.Outcome == CampaignOutcome.Skipped);
			report.NotSent = report.Rows.Count(r => r.Outcome == CampaignOutcome.NotSent);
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
		{
			// The page reloads everything: rows and counters from the same ledger, in one answer.
			List<RunLedgerRow> all = runLedger.All();
			object current = engine == null ? (object)new { active = false, lastReportId = runLastReportId } : RunSummary(engine);
			if (engine != null)
			{
				runLastPush = Newtonsoft.Json.JsonConvert.SerializeObject(current);
			}
			return new WebCommandResult { Data = new { run = current, rows = all.Select(RowView).ToList() } };
		}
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
			RequireRun(engine).Pause();
			return RunCommandDone();
		case "campaign-run.skip-check":
			RequireRun(engine).SkipCheck();
			return RunCommandDone();
		case "campaign-run.resume":
			RequireRun(engine).Resume();
			return RunCommandDone();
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
				runLedger.Clear();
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
			runLedger.Clear();
			return new WebCommandResult { Data = new { ok = true }, After = PushWebState };
		case "campaign-report.list":
			return new WebCommandResult { Data = new { reports = CampaignRunReportStore.List(CampaignRunDataFolder(), 300) } };
		case "campaign-report.get":
		{
			CampaignRunReport report = CampaignRunReportStore.Load(CampaignRunDataFolder(), payload.Value<string>("id") ?? "");
			if (report == null)
			{
				throw new InvalidOperationException(CampaignText("This report is no longer available.", "هذا التقرير لم يعد متاحًا."));
			}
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
		string[] headers = rtl
			? new[] { "#", report.Kind == "groups" ? "المجموعة" : "الرقم", "الاسم", "النتيجة", "السبب", "أُرسل من", "الوقت", "الرسالة كما أُرسلت" }
			: new[] { "#", report.Kind == "groups" ? "Group" : "Number", "Name", "Result", "Reason", "Sent from", "Time", "Message as sent" };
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
				row.Texts != null ? string.Join("\n\n", row.Texts) : ""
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

	private static string OutcomeText(string outcome, bool rtl)
	{
		switch (outcome)
		{
		case "sent":
			return rtl ? "تم الإرسال" : "Sent";
		case "skipped":
			return rtl ? "تم التخطي" : "Skipped";
		case "pending":
			return rtl ? "بانتظار التأكيد" : "Pending";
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
		case CampaignOutcome.StatusPending:
			return rtl ? "سُلّمت إلى واتساب ولم يؤكد الخادم وصولها بعد (أيقونة الساعة)" : "Handed to WhatsApp, not yet confirmed by its server (clock icon)";
		case CampaignOutcome.StatusUnconfirmed:
			return rtl ? "أُرسلت بالطريقة القديمة ولم يمكن التحقق منها في المحادثة" : "Sent the old way; could not be checked in the chat";
		case CampaignOutcome.StatusNotInChat:
			return rtl ? "لم تظهر الرسالة في محادثة واتساب" : "The message never appeared in the WhatsApp chat";
		case CampaignOutcome.StatusCooldown:
			return rtl ? "تمت مراسلته خلال فترة التهدئة (مركز الأمان)" : "Messaged within the cooldown period (Safety Center)";
		case CampaignOutcome.StatusSafetyPaused:
			return rtl ? "الأتمتة متوقفة مؤقتًا في مركز الأمان" : "Automation is paused in the Safety Center";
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
