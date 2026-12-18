using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WASender;
using WASender.Models;
using YajesPlus.Reports;

namespace YajesPlus;

/// <summary>
/// Delivery reports (1.1.0, team "reports"): records what happened to every campaign and broadcast message,
/// follows it in WhatsApp Web (ticks and replies), and serves the Reports page, the Home tiles, CSV and Google Sheets.
/// The sending engines call the Reports* hooks below; nothing here sends a message except "Retry failed",
/// which creates an ordinary Broadcast Studio campaign so every safety limit still applies.
/// </summary>
public partial class YajesForm
{
	private static readonly bool reportsCommandsRegistered = RegisterToolCommands("rpt.", (form, type, payload) => form.ExecuteReportsCommand(type, payload));

	private const int ReportsTrackIntervalMs = 60000;

	private const int ReportsTrackBatch = 40;

	private const int ReportsPageSizeMax = 200;

	private ReportsStore reportsStore;

	private bool reportsStoreFailed;

	private System.Windows.Forms.Timer reportsTimer;

	private bool reportsTrackerBusy;

	private long reportsLastTrackTs;

	private readonly Dictionary<string, string> reportsBroadcastRuns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> reportsRetryParents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly ConditionalWeakTable<object, string> reportsEngineRuns = new ConditionalWeakTable<object, string>();

	private static string ReportsText(string en, string ar)
	{
		return Strings.IsRTL() ? ar : en;
	}

	private static long ReportsNow()
	{
		return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
	}

	private static TimeSpan ReportsLocalOffset()
	{
		return TimeZoneInfo.Local.GetUtcOffset(DateTime.Now);
	}

	private ReportsStore ReportsGetStore()
	{
		if (reportsStore != null || reportsStoreFailed)
		{
			return reportsStore;
		}
		try
		{
			reportsStore = new ReportsStore();
		}
		catch (Exception ex)
		{
			reportsStoreFailed = true;
			Utils.LogError("Reports.Store", ex);
		}
		return reportsStore;
	}

	private ReportsStore ReportsRequireStore()
	{
		ReportsStore store = ReportsGetStore();
		if (store == null)
		{
			throw new InvalidOperationException(ReportsText("Reports could not open the app database. Restart Yajes Plus and try again.", "تعذر على التقارير فتح قاعدة بيانات التطبيق. أعد تشغيل ياجس بلس وحاول مجددًا."));
		}
		return store;
	}

	// ----- hooks called by the sending engines ---------------------------------------------------------

	/// <summary>Broadcast Studio: a campaign run starts or resumes.</summary>
	private void ReportsBroadcastStarted(BroadcastCampaign campaign, bool resume)
	{
		try
		{
			if (campaign == null || string.Equals(campaign.Kind, "status", StringComparison.Ordinal))
			{
				return;
			}
			ReportsStore store = ReportsGetStore();
			if (store == null)
			{
				return;
			}
			if (resume)
			{
				if (reportsBroadcastRuns.TryGetValue(campaign.Id, out string open) && store.GetRun(open) != null)
				{
					return;
				}
				ReportRun existing = store.LatestOpenRun("broadcast", campaign.Id);
				if (existing != null)
				{
					reportsBroadcastRuns[campaign.Id] = existing.Id;
					return;
				}
			}
			else if (reportsBroadcastRuns.TryGetValue(campaign.Id, out string previous))
			{
				store.FinishRun(previous, ReportsNow());
			}
			ReportsBroadcastNewRun(store, campaign);
		}
		catch (Exception ex)
		{
			Utils.LogError("Reports.Broadcast", ex);
		}
	}

	private string ReportsBroadcastNewRun(ReportsStore store, BroadcastCampaign campaign)
	{
		reportsRetryParents.TryGetValue(campaign.Id, out string parent);
		ReportRun run = new ReportRun
		{
			Id = ReportsMath.NewRunId(),
			Source = "broadcast",
			CampaignId = campaign.Id,
			Name = campaign.Name ?? "",
			Kind = string.Equals(campaign.Kind, "group", StringComparison.Ordinal) ? "groups" : "numbers",
			Message = campaign.Message ?? "",
			StartedTs = ReportsNow(),
			RetryOf = parent ?? ""
		};
		store.InsertRun(run);
		reportsBroadcastRuns[campaign.Id] = run.Id;
		return run.Id;
	}

	/// <summary>Broadcast Studio: one target was sent, failed or skipped.</summary>
	private void ReportsBroadcastOutcome(BroadcastCampaign campaign, string target, string outcome, string reason)
	{
		try
		{
			if (campaign == null || string.Equals(campaign.Kind, "status", StringComparison.Ordinal))
			{
				return;
			}
			ReportsStore store = ReportsGetStore();
			if (store == null)
			{
				return;
			}
			if (!reportsBroadcastRuns.TryGetValue(campaign.Id, out string runId) || store.GetRun(runId) == null)
			{
				ReportRun open = store.LatestOpenRun("broadcast", campaign.Id);
				runId = open != null ? open.Id : ReportsBroadcastNewRun(store, campaign);
				reportsBroadcastRuns[campaign.Id] = runId;
			}
			bool isGroup = string.Equals(campaign.Kind, "group", StringComparison.Ordinal);
			ReportsInsert(store, runId, target, "", isGroup, outcome, reason);
		}
		catch (Exception ex)
		{
			Utils.LogError("Reports.Broadcast", ex);
		}
	}

	/// <summary>Broadcast Studio: the run reached its last target.</summary>
	private void ReportsBroadcastFinished(BroadcastCampaign campaign)
	{
		try
		{
			if (campaign == null || !reportsBroadcastRuns.TryGetValue(campaign.Id, out string runId))
			{
				return;
			}
			reportsBroadcastRuns.Remove(campaign.Id);
			reportsRetryParents.Remove(campaign.Id);
			ReportsGetStore()?.FinishRun(runId, ReportsNow());
		}
		catch (Exception ex)
		{
			Utils.LogError("Reports.Broadcast", ex);
		}
	}

	/// <summary>
	/// Campaigns page and schedules (RunSingle / RunGroup): one contact or group got its final status.
	/// <paramref name="model"/> is the run's transfer model; one report run is kept per model instance.
	/// </summary>
	internal void ReportsRecordEngineTarget(object model, string campaignName, string target, string name, string statusName, bool isGroup, bool scheduled, IEnumerable<MesageModel> messages)
	{
		try
		{
			if (model == null)
			{
				return;
			}
			ReportsStore store = ReportsGetStore();
			if (store == null)
			{
				return;
			}
			if (!reportsEngineRuns.TryGetValue(model, out string runId))
			{
				string text = "";
				try
				{
					MesageModel first = messages?.FirstOrDefault(item => item != null && !string.IsNullOrWhiteSpace(item.longMessage));
					text = first?.longMessage ?? "";
				}
				catch (Exception)
				{
				}
				ReportRun run = new ReportRun
				{
					Id = ReportsMath.NewRunId(),
					Source = scheduled ? "schedule" : "campaign",
					CampaignId = "",
					Name = string.IsNullOrWhiteSpace(campaignName) ? ReportsText("Campaign", "حملة") : campaignName.Trim(),
					Kind = isGroup ? "groups" : "numbers",
					Message = text,
					StartedTs = ReportsNow()
				};
				store.InsertRun(run);
				runId = run.Id;
				reportsEngineRuns.Add(model, runId);
			}
			ReportsMath.MapEngineStatus(statusName, out string outcome, out string reason);
			ReportsInsert(store, runId, target, name, isGroup, outcome, reason);
		}
		catch (Exception ex)
		{
			Utils.LogError("Reports.Engine", ex);
		}
	}

	private void ReportsInsert(ReportsStore store, string runId, string target, string name, bool isGroup, string outcome, string reason)
	{
		string clean = (target ?? "").Trim();
		ReportMessage row = new ReportMessage
		{
			RunId = runId,
			Target = clean,
			ChatId = ReportsMath.ChatIdFor(clean, isGroup),
			Name = (name ?? "").Trim(),
			IsGroup = isGroup,
			Outcome = ReportsMath.NormalizeOutcome(outcome),
			Reason = reason ?? "",
			SentTs = ReportsNow()
		};
		if (row.Outcome != ReportsMath.OutcomeSent)
		{
			row.Tracking = ReportsMath.TrackingDone;
		}
		store.InsertMessage(row);
		ReportsEnsureTracker();
	}

	// ----- tracking: ticks and replies from WhatsApp Web -------------------------------------------------

	private void ReportsEnsureTracker()
	{
		if (reportsTimer != null || IsDisposed || Disposing)
		{
			return;
		}
		reportsTimer = new System.Windows.Forms.Timer { Interval = ReportsTrackIntervalMs };
		reportsTimer.Tick += ReportsTrackerTick;
		reportsTimer.Start();
		Disposed += (sender, args) =>
		{
			try
			{
				reportsTimer?.Stop();
				reportsTimer?.Dispose();
			}
			catch (Exception)
			{
			}
		};
	}

	private async void ReportsTrackerTick(object sender, EventArgs e)
	{
		await ReportsTrackNowAsync();
	}

	private async Task<int> ReportsTrackNowAsync()
	{
		if (reportsTrackerBusy || IsDisposed || Disposing)
		{
			return 0;
		}
		reportsTrackerBusy = true;
		try
		{
			return await ReportsTrackOnceAsync();
		}
		catch (Exception ex)
		{
			Utils.LogError("Reports.Track", ex);
			return 0;
		}
		finally
		{
			reportsTrackerBusy = false;
		}
	}

	private async Task<int> ReportsTrackOnceAsync()
	{
		ReportsStore store = ReportsGetStore();
		if (store == null)
		{
			return 0;
		}
		long now = ReportsNow();
		List<ReportMessage> active = store.ActiveMessages(500);
		List<ReportMessage> due = new List<ReportMessage>();
		foreach (ReportMessage row in active)
		{
			if (ReportsMath.IsTrackingFinished(row, now) && now - row.SentTs >= ReportsMath.TrackingWindowSeconds)
			{
				row.Tracking = ReportsMath.TrackingDone;
				store.UpdateMessage(row);
				continue;
			}
			if (due.Count < ReportsTrackBatch && ReportsMath.IsDueForCheck(row, now))
			{
				due.Add(row);
			}
		}
		if (due.Count == 0)
		{
			return 0;
		}
		List<WebView2> views = await ReportsReadyViewsAsync();
		if (views.Count == 0)
		{
			// WhatsApp Web is not open: leave the rows as they are and look again later.
			return 0;
		}
		Dictionary<long, ReportsProbe> merged = new Dictionary<long, ReportsProbe>();
		foreach (WebView2 view in views)
		{
			Dictionary<long, ReportsProbe> results = await ReportsProbeAsync(view, due);
			if (results == null)
			{
				continue;
			}
			foreach (KeyValuePair<long, ReportsProbe> pair in results)
			{
				if (!merged.TryGetValue(pair.Key, out ReportsProbe best))
				{
					merged[pair.Key] = pair.Value;
					continue;
				}
				if (!best.Found && pair.Value.Found)
				{
					best.Found = true;
					best.Ack = pair.Value.Ack;
					best.MsgId = pair.Value.MsgId;
				}
				if (pair.Value.ReplyTs > 0 && (best.ReplyTs <= 0 || pair.Value.ReplyTs < best.ReplyTs))
				{
					best.ReplyTs = pair.Value.ReplyTs;
					best.ReplyText = pair.Value.ReplyText;
				}
			}
		}
		if (merged.Count == 0)
		{
			return 0;
		}
		int changed = 0;
		now = ReportsNow();
		foreach (ReportMessage row in due)
		{
			if (!merged.TryGetValue(row.Id, out ReportsProbe probe))
			{
				continue;
			}
			if (ReportsMath.ApplyLookup(row, probe.Found, probe.Ack, probe.MsgId, probe.ReplyTs, probe.ReplyText, now))
			{
				changed++;
			}
			store.UpdateMessage(row);
		}
		reportsLastTrackTs = now;
		return changed;
	}

	private sealed class ReportsProbe
	{
		public bool Found;

		public int? Ack;

		public string MsgId = "";

		public long ReplyTs;

		public string ReplyText = "";
	}

	private async Task<List<WebView2>> ReportsReadyViewsAsync()
	{
		List<WebView2> views = new List<WebView2>();
		foreach (YajesBrowser browser in WebAccountBrowsersSnapshot())
		{
			if (browser == null || browser.IsDisposed)
			{
				continue;
			}
			WebView2 view;
			try
			{
				view = Utils.GetActiveWebView(browser);
			}
			catch (Exception)
			{
				continue;
			}
			if (view == null || view.IsDisposed || view.CoreWebView2 == null || views.Contains(view))
			{
				continue;
			}
			bool injected = false;
			try
			{
				injected = await WPPHelper.isWPPinjected(view);
			}
			catch (Exception)
			{
			}
			if (injected)
			{
				views.Add(view);
			}
		}
		return views;
	}

	/// <summary>
	/// Reads the messages WhatsApp Web holds for each row's chat: our own message sent around the recorded time (its ack is the
	/// tick state) and the first incoming message after it (the reply). In groups only a reply that quotes our message counts.
	/// </summary>
	private async Task<Dictionary<long, ReportsProbe>> ReportsProbeAsync(WebView2 view, List<ReportMessage> rows)
	{
		JArray items = new JArray();
		foreach (ReportMessage row in rows)
		{
			if (string.IsNullOrEmpty(row.ChatId))
			{
				continue;
			}
			items.Add(new JObject
			{
				["k"] = row.Id,
				["c"] = row.ChatId,
				["m"] = row.MsgId ?? "",
				["s"] = row.SentTs,
				["g"] = row.IsGroup,
				["w"] = ReportsMath.ReplyWindowSeconds
			});
		}
		if (items.Count == 0)
		{
			return null;
		}
		string variable = "__yajesRpt" + Guid.NewGuid().ToString("N");
		string script = "(async () => { const out = []; try {"
			+ " const items = " + items.ToString(Formatting.None) + ";"
			+ " const S = window.Store; if (!S || !S.Chat) { window." + variable + " = JSON.stringify({ error: 'no-store' }); return; }"
			+ " const skip = ['e2e_notification','notification','notification_template','gp2','protocol','call_log','revoked','ciphertext','reaction'];"
			+ " const findChat = (id) => { try { if (S.Chat.get) { const c = S.Chat.get(id); if (c) return c; } } catch (e) {} try { return (S.Chat.getModelsArray() || []).find(c => String(c.id) === id) || null; } catch (e) { return null; } };"
			+ " const msgsOf = async (chat, id) => { let list = []; try { list = chat && chat.msgs && chat.msgs.getModelsArray ? chat.msgs.getModelsArray() : []; } catch (e) {}"
			+ " if ((!list || !list.length) && window.WPP && WPP.chat && typeof WPP.chat.getMessages === 'function') { try { list = await WPP.chat.getMessages(id, { count: 40 }); } catch (e) {} }"
			+ " return list || []; };"
			+ " const text = (m) => { const type = m.type || ''; if (type === 'chat') return String(m.body || ''); return String(m.caption || ('[' + type + ']')); };"
			+ " for (const it of items) { const r = { k: it.k, f: false, a: null, i: '', rt: 0, rx: '' };"
			+ " try { const chat = findChat(it.c); let mine = null;"
			+ " if (it.m && S.Msg && typeof S.Msg.get === 'function') { try { mine = S.Msg.get(it.m) || null; } catch (e) {} }"
			+ " const list = await msgsOf(chat, it.c);"
			+ " if (!mine) { let best = 1e12; for (const m of list) { const id = m.id || {}; const t = m.t || 0; if (!id.fromMe || t < it.s - 300 || t > it.s + 120) continue; const d = Math.abs(t - it.s); if (d < best) { best = d; mine = m; } } }"
			+ " if (mine) { r.f = true; r.a = typeof mine.ack === 'number' ? mine.ack : null; const mid = mine.id || {}; r.i = String(mid._serialized || mid || ''); }"
			+ " const key = mine && mine.id ? String(mine.id.id || '') : '';"
			+ " for (const m of list) { const id = m.id || {}; if (id.fromMe) continue; const t = m.t || 0; if (t <= it.s || t > it.s + it.w) continue; if (skip.indexOf(m.type || '') >= 0) continue;"
			+ " if (it.g) { let q = m.quotedStanzaID || ''; if (!q && m.quotedMsg && m.quotedMsg.id) q = m.quotedMsg.id.id || ''; if (!key || String(q) !== key) continue; }"
			+ " if (!r.rt || t < r.rt) { r.rt = t; r.rx = text(m).slice(0, 200); } }"
			+ " } catch (e) {} out.push(r); }"
			+ " window." + variable + " = JSON.stringify(out); } catch (e) { window." + variable + " = JSON.stringify({ error: String(e && e.message || e) }); } })()";
		try
		{
			await ReportsWithTimeout(view.ExecuteScriptAsync(script), 15000);
			for (int attempt = 0; attempt < 60; attempt++)
			{
				await Task.Delay(250);
				if (view.IsDisposed || view.CoreWebView2 == null)
				{
					return null;
				}
				string raw = await ReportsWithTimeout(view.ExecuteScriptAsync("window." + variable), 10000);
				string json = ReportsUnwrapScript(raw);
				if (string.IsNullOrWhiteSpace(json) || json == "null")
				{
					continue;
				}
				JToken token = JToken.Parse(json);
				if (!(token is JArray array))
				{
					return null;
				}
				Dictionary<long, ReportsProbe> results = new Dictionary<long, ReportsProbe>();
				foreach (JObject item in array.OfType<JObject>())
				{
					long key = item.Value<long?>("k") ?? 0;
					if (key <= 0)
					{
						continue;
					}
					results[key] = new ReportsProbe
					{
						Found = item.Value<bool?>("f") ?? false,
						Ack = item["a"] == null || item["a"].Type == JTokenType.Null ? (int?)null : item.Value<int>("a"),
						MsgId = item.Value<string>("i") ?? "",
						ReplyTs = item.Value<long?>("rt") ?? 0,
						ReplyText = item.Value<string>("rx") ?? ""
					};
				}
				return results;
			}
			return null;
		}
		catch (Exception ex)
		{
			Utils.LogError("Reports.Probe", ex);
			return null;
		}
		finally
		{
			try
			{
				if (!view.IsDisposed && view.CoreWebView2 != null)
				{
					await ReportsWithTimeout(view.ExecuteScriptAsync("try { delete window." + variable + "; } catch (e) {}"), 5000);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private static async Task<string> ReportsWithTimeout(Task<string> task, int milliseconds)
	{
		if (await Task.WhenAny(task, Task.Delay(milliseconds)) != task)
		{
			_ = task.ContinueWith(item => { _ = item.Exception; }, TaskScheduler.Default);
			throw new TimeoutException("WhatsApp Web did not answer in time.");
		}
		return await task;
	}

	private static string ReportsUnwrapScript(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "";
		}
		try
		{
			return JsonConvert.DeserializeObject<string>(raw) ?? "";
		}
		catch (Exception)
		{
			return raw;
		}
	}

	// ----- Web UI commands -----------------------------------------------------------------------------

	private WebCommandResult ExecuteReportsCommand(string type, JObject payload)
	{
		payload = payload ?? new JObject();
		ReportsEnsureTracker();
		switch ((type ?? "").ToLowerInvariant())
		{
		case "rpt.runs":
			return new WebCommandResult { Data = ReportsRunsView(payload.Value<int?>("limit") ?? 60) };
		case "rpt.report":
			return new WebCommandResult { Data = ReportsReportView(payload.Value<string>("runId") ?? "") };
		case "rpt.messages":
			return new WebCommandResult { Data = ReportsMessagesView(payload) };
		case "rpt.home":
			return new WebCommandResult { Data = ReportsHomeView() };
		case "rpt.refresh":
		{
			string runId = payload.Value<string>("runId") ?? "";
			return new WebCommandResult
			{
				Async = async () =>
				{
					int changed = await ReportsTrackNowAsync();
					return new { changed, report = runId.Length > 0 ? ReportsReportView(runId) : null };
				}
			};
		}
		case "rpt.export-csv":
			return ReportsExportCsv(payload.Value<string>("runId") ?? "");
		case "rpt.retry-failed":
			return ReportsRetryFailed(payload.Value<string>("runId") ?? "");
		case "rpt.delete-run":
		{
			string runId = payload.Value<string>("runId") ?? "";
			int removed = ReportsRequireStore().DeleteRun(runId);
			return new WebCommandResult { Data = new { deleted = true, removed } };
		}
		default:
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private static object ReportsTotalsView(ReportTotals totals)
	{
		return new
		{
			total = totals.Total,
			sent = totals.Sent,
			delivered = totals.Delivered,
			read = totals.Read,
			replied = totals.Replied,
			failed = totals.Failed,
			skipped = totals.Skipped,
			unknown = totals.Unknown,
			pending = totals.Pending,
			deliveredRate = totals.DeliveredRate,
			readRate = totals.ReadRate,
			repliedRate = totals.RepliedRate,
			failedRate = totals.FailedRate,
			skippedRate = totals.SkippedRate
		};
	}

	private static object ReportsRunView(ReportRun run, int recipients)
	{
		return new
		{
			id = run.Id,
			source = run.Source,
			campaignId = run.CampaignId,
			name = run.Name,
			kind = run.Kind,
			started = run.StartedTs,
			finished = run.FinishedTs,
			retryOf = run.RetryOf,
			recipients
		};
	}

	private object ReportsRunsView(int limit)
	{
		ReportsStore store = ReportsRequireStore();
		List<KeyValuePair<ReportRun, int>> runs = store.ListRuns(Math.Max(1, Math.Min(500, limit)));
		return new
		{
			runs = runs.Where(pair => pair.Value > 0).Select(pair => ReportsRunView(pair.Key, pair.Value)).ToList()
		};
	}

	private object ReportsReportView(string runId)
	{
		ReportsStore store = ReportsRequireStore();
		ReportRun run = store.GetRun(runId);
		if (run == null)
		{
			throw new InvalidOperationException(ReportsText("That report no longer exists. Pick another campaign.", "لم يعد هذا التقرير موجودًا. اختر حملة أخرى."));
		}
		List<ReportMessage> rows = store.MessagesForRun(run.Id);
		ReportTotals totals = ReportsMath.Totals(rows);
		List<ReportBucket> buckets = ReportsMath.Series(rows, ReportsLocalOffset(), out string unit);
		return new
		{
			run = ReportsRunView(run, rows.Count),
			totals = ReportsTotalsView(totals),
			series = new
			{
				unit,
				points = buckets.Select(bucket => new { t = bucket.Start, sent = bucket.Sent, delivered = bucket.Delivered, read = bucket.Read, replied = bucket.Replied, failed = bucket.Failed }).ToList()
			},
			tracking = rows.Count(row => string.Equals(row.Tracking, ReportsMath.TrackingActive, StringComparison.Ordinal)),
			lastChecked = reportsLastTrackTs,
			connected = string.Equals(webConnection, "connected", StringComparison.Ordinal),
			canRetry = totals.Failed > 0
		};
	}

	private object ReportsMessagesView(JObject payload)
	{
		ReportsStore store = ReportsRequireStore();
		string runId = payload.Value<string>("runId") ?? "";
		string status = payload.Value<string>("status") ?? "all";
		string query = payload.Value<string>("q") ?? "";
		int size = Math.Max(10, Math.Min(ReportsPageSizeMax, payload.Value<int?>("size") ?? 100));
		int page = Math.Max(0, payload.Value<int?>("page") ?? 0);
		bool arabic = Strings.IsRTL();
		List<ReportMessage> matched = store.MessagesForRun(runId).Where(row => ReportsMath.MatchesFilter(row, status, query)).ToList();
		int pages = Math.Max(1, (matched.Count + size - 1) / size);
		if (page >= pages)
		{
			page = pages - 1;
		}
		return new
		{
			total = matched.Count,
			page,
			pages,
			size,
			rows = matched.Skip(page * size).Take(size).Select(row => new
			{
				id = row.Id,
				target = row.Target,
				name = row.Name,
				group = row.IsGroup,
				status = ReportsMath.DisplayStatus(row),
				reason = ReportsMath.ReasonText(row.Reason, arabic),
				sent = row.SentTs,
				delivered = row.DeliveredTs,
				read = row.ReadTs,
				replied = row.RepliedTs,
				reply = row.ReplyText,
				ack = row.Ack,
				ackState = row.AckState,
				tracking = row.Tracking
			}).ToList()
		};
	}

	private object ReportsHomeView()
	{
		ReportsStore store = ReportsGetStore();
		if (store == null)
		{
			return new { available = false };
		}
		long now = ReportsNow();
		TimeSpan offset = ReportsLocalOffset();
		DateTime today = DateTime.Now.Date;
		long weekStart = new DateTimeOffset(today.AddDays(-6), offset).ToUnixTimeSeconds();
		List<ReportMessage> week = store.MessagesSince(weekStart);
		List<object> days = new List<object>();
		for (int index = 0; index < 7; index++)
		{
			long start = new DateTimeOffset(today.AddDays(index - 6), offset).ToUnixTimeSeconds();
			long end = start + 86400;
			List<ReportMessage> day = week.Where(row => row.SentTs >= start && row.SentTs < end).ToList();
			ReportTotals totals = ReportsMath.Totals(day);
			days.Add(new { t = start, sent = totals.Sent, delivered = totals.Delivered, read = totals.Read, replied = totals.Replied, failed = totals.Failed });
		}
		object last = null;
		KeyValuePair<ReportRun, int> latest = store.ListRuns(10).FirstOrDefault(pair => pair.Value > 0);
		if (latest.Key != null)
		{
			List<ReportMessage> rows = store.MessagesForRun(latest.Key.Id);
			last = new { run = ReportsRunView(latest.Key, rows.Count), totals = ReportsTotalsView(ReportsMath.Totals(rows)) };
		}
		return new
		{
			available = true,
			now,
			last,
			week = ReportsTotalsView(ReportsMath.Totals(week)),
			days
		};
	}

	// ----- CSV, Google Sheets, retry ---------------------------------------------------------------------

	private List<string> ReportsExportHeader()
	{
		return new List<string>
		{
			ReportsText("Recipient", "المستلم"), ReportsText("Name", "الاسم"), ReportsText("Type", "النوع"), ReportsText("Status", "الحالة"),
			ReportsText("Sent at", "وقت الإرسال"), ReportsText("Delivered at", "وقت التسليم"), ReportsText("Read at", "وقت القراءة"),
			ReportsText("Replied at", "وقت الرد"), ReportsText("Reply", "الرد"), ReportsText("Reason", "السبب"), ReportsText("Ticks", "علامات الصح")
		};
	}

	private static string ReportsStatusLabel(string status)
	{
		switch (status)
		{
		case ReportsMath.StatusDelivered:
			return ReportsText("Delivered", "تم التسليم");
		case ReportsMath.StatusRead:
			return ReportsText("Read", "مقروءة");
		case ReportsMath.StatusReplied:
			return ReportsText("Replied", "تم الرد");
		case ReportsMath.StatusFailed:
			return ReportsText("Failed", "فشل");
		case ReportsMath.StatusSkipped:
			return ReportsText("Skipped", "تم تجاوزه");
		case ReportsMath.StatusUnknown:
			return ReportsText("Unknown", "غير معروف");
		default:
			return ReportsText("Sent", "أُرسل");
		}
	}

	private static string ReportsTicksLabel(ReportMessage row)
	{
		if (!string.Equals(ReportsMath.NormalizeOutcome(row.Outcome), ReportsMath.OutcomeSent, StringComparison.Ordinal))
		{
			return "";
		}
		if (string.Equals(row.AckState, ReportsMath.AckUnknown, StringComparison.Ordinal))
		{
			return ReportsText("Not visible in WhatsApp Web", "غير ظاهرة في واتساب ويب");
		}
		if (!row.Ack.HasValue)
		{
			return ReportsText("Not checked yet", "لم يُتحقق بعد");
		}
		return row.Ack.Value.ToString(CultureInfo.InvariantCulture);
	}

	private List<IList<string>> ReportsExportRows(List<ReportMessage> rows)
	{
		bool arabic = Strings.IsRTL();
		TimeSpan offset = ReportsLocalOffset();
		return rows.Select(row => (IList<string>)new List<string>
		{
			row.Target, row.Name, row.IsGroup ? ReportsText("Group", "مجموعة") : ReportsText("Number", "رقم"),
			ReportsStatusLabel(ReportsMath.DisplayStatus(row)),
			ReportsMath.FormatLocal(row.SentTs, offset), ReportsMath.FormatLocal(row.DeliveredTs, offset), ReportsMath.FormatLocal(row.ReadTs, offset),
			ReportsMath.FormatLocal(row.RepliedTs, offset), row.ReplyText ?? "", ReportsMath.ReasonText(row.Reason, arabic), ReportsTicksLabel(row)
		}).ToList();
	}

	private WebCommandResult ReportsExportCsv(string runId)
	{
		ReportsStore store = ReportsRequireStore();
		ReportRun run = store.GetRun(runId);
		if (run == null)
		{
			throw new InvalidOperationException(ReportsText("That report no longer exists. Pick another campaign.", "لم يعد هذا التقرير موجودًا. اختر حملة أخرى."));
		}
		List<ReportMessage> rows = store.MessagesForRun(run.Id);
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(ReportsText("There is nothing to export yet.", "ما فيه بيانات للتصدير حاليًا."));
		}
		string safeName = new string((run.Name ?? "campaign").Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '-' : ch).ToArray()).Trim();
		if (safeName.Length == 0)
		{
			safeName = "campaign";
		}
		if (safeName.Length > 60)
		{
			safeName = safeName.Substring(0, 60).Trim();
		}
		using SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = ReportsText("Export delivery report", "تصدير تقرير التسليم"),
			Filter = ReportsText("CSV report (*.csv)|*.csv", "تقرير CSV (*.csv)|*.csv"),
			DefaultExt = "csv",
			AddExtension = true,
			OverwritePrompt = true,
			FileName = "delivery-report-" + safeName + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv"
		});
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return new WebCommandResult { Data = new { saved = false } };
		}
		ReportTotals totals = ReportsMath.Totals(rows);
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(ReportsMath.CsvLine(new[] { ReportsText("Campaign", "الحملة"), run.Name }));
		builder.AppendLine(ReportsMath.CsvLine(new[] { ReportsText("Started", "البداية"), ReportsMath.FormatLocal(run.StartedTs, ReportsLocalOffset()) }));
		builder.AppendLine(ReportsMath.CsvLine(new[]
		{
			ReportsText("Sent", "أُرسل"), totals.Sent.ToString(CultureInfo.InvariantCulture),
			ReportsText("Delivered", "تم التسليم"), totals.Delivered.ToString(CultureInfo.InvariantCulture),
			ReportsText("Read", "مقروءة"), totals.Read.ToString(CultureInfo.InvariantCulture),
			ReportsText("Replied", "تم الرد"), totals.Replied.ToString(CultureInfo.InvariantCulture),
			ReportsText("Failed", "فشل"), totals.Failed.ToString(CultureInfo.InvariantCulture),
			ReportsText("Skipped", "تم تجاوزه"), totals.Skipped.ToString(CultureInfo.InvariantCulture)
		}));
		builder.AppendLine();
		builder.AppendLine(ReportsMath.CsvLine(ReportsExportHeader()));
		foreach (IList<string> line in ReportsExportRows(rows))
		{
			builder.AppendLine(ReportsMath.CsvLine(line));
		}
		File.WriteAllText(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
		return new WebCommandResult { Data = new { saved = true, path = dialog.FileName, rows = rows.Count } };
	}

	/// <summary>Rows for the existing Google Sheets export (google.sheets-export with source "delivery" and the run id in "id").</summary>
	private void ReportsSheetData(JObject payload, string stamp, out string title, out string tab, out List<string> header, out List<IList<string>> rows)
	{
		ReportsStore store = ReportsRequireStore();
		string runId = (payload.Value<string>("id") ?? "").Trim();
		ReportRun run = store.GetRun(runId);
		if (run == null)
		{
			throw new InvalidOperationException(ReportsText("That report no longer exists. Pick another campaign.", "لم يعد هذا التقرير موجودًا. اختر حملة أخرى."));
		}
		title = ReportsText("Delivery report: ", "تقرير التسليم: ") + run.Name + " " + stamp;
		tab = ReportsText("Delivery", "التسليم");
		header = ReportsExportHeader();
		rows = ReportsExportRows(store.MessagesForRun(run.Id));
	}

	private WebCommandResult ReportsRetryFailed(string runId)
	{
		ReportsStore store = ReportsRequireStore();
		ReportRun run = store.GetRun(runId);
		if (run == null)
		{
			throw new InvalidOperationException(ReportsText("That report no longer exists. Pick another campaign.", "لم يعد هذا التقرير موجودًا. اختر حملة أخرى."));
		}
		bool groups = string.Equals(run.Kind, "groups", StringComparison.Ordinal);
		List<string> targets = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ReportMessage row in store.MessagesForRun(run.Id))
		{
			if (!string.Equals(ReportsMath.NormalizeOutcome(row.Outcome), ReportsMath.OutcomeFailed, StringComparison.Ordinal))
			{
				continue;
			}
			string target = (row.Target ?? "").Trim();
			if (!groups)
			{
				string digits = new string(target.Where(char.IsDigit).ToArray());
				target = digits.Length == 0 ? "" : "+" + digits;
			}
			if (target.Length > 0 && seen.Add(target))
			{
				targets.Add(target);
			}
		}
		if (targets.Count == 0)
		{
			throw new InvalidOperationException(ReportsText("No failed messages to retry in this report.", "لا توجد رسائل فاشلة لإعادة إرسالها في هذا التقرير."));
		}
		if (targets.Count > BroadcastMaxTargets)
		{
			targets = targets.Take(BroadcastMaxTargets).ToList();
		}
		BroadcastStore broadcast = BroadcastGetStore();
		BroadcastCampaign original = string.Equals(run.Source, "broadcast", StringComparison.Ordinal) ? BroadcastFindCampaign(broadcast, run.CampaignId) : null;
		string message = original != null ? (original.Message ?? "") : (run.Message ?? "");
		BroadcastAttachment attach = null;
		if (original != null && original.Attach != null && !string.IsNullOrEmpty(original.Attach.Base64))
		{
			attach = new BroadcastAttachment { Base64 = original.Attach.Base64, FileName = original.Attach.FileName, Mime = original.Attach.Mime };
		}
		if (string.IsNullOrWhiteSpace(message) && attach == null)
		{
			throw new InvalidOperationException(ReportsText("The original message is no longer available, so it cannot be sent again.", "الرسالة الأصلية لم تعد متاحة، لذا لا يمكن إعادة إرسالها."));
		}
		DateTime now = DateTime.Now;
		string name = ReportsText("Retry: ", "إعادة: ") + (run.Name ?? "");
		if (name.Length > 120)
		{
			name = name.Substring(0, 120).Trim();
		}
		BroadcastCampaign campaign = new BroadcastCampaign
		{
			Id = "bc-" + Guid.NewGuid().ToString("N").Substring(0, 10),
			Name = name,
			Kind = groups ? "group" : "broadcast",
			Message = message,
			Targets = targets,
			Enabled = true,
			Attach = attach,
			Status = BroadcastIdle,
			CreatedAt = BroadcastNowText(),
			Schedule = new BroadcastSchedule
			{
				Mode = "once",
				Date = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
				Time = now.ToString("HH:mm", CultureInfo.InvariantCulture)
			},
			NextRun = now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
		};
		BroadcastLog(campaign, ReportsText("Created from a delivery report to resend ", "أُنشئت من تقرير التسليم لإعادة الإرسال إلى ") + targets.Count.ToString(CultureInfo.InvariantCulture)
			+ ReportsText(" failed messages.", " رسالة فاشلة."));
		broadcast.Campaigns.Add(campaign);
		reportsRetryParents[campaign.Id] = run.Id;
		BroadcastPersist();
		bool started = false;
		if (!broadcastEngineBusy && !BroadcastAnyRunning(broadcast) && !SendGuardIsPaused())
		{
			try
			{
				BroadcastRun(new JObject { ["id"] = campaign.Id });
				started = true;
			}
			catch (InvalidOperationException)
			{
			}
		}
		if (!started)
		{
			BroadcastEnsureStarted();
		}
		return new WebCommandResult
		{
			Data = new
			{
				campaignId = campaign.Id,
				count = targets.Count,
				started,
				textOnly = original == null
			}
		};
	}
}
