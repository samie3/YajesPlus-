using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using YajesPlus.GoogleMaps;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json.Linq;
using WASender;

namespace YajesPlus;

public partial class YajesForm
{
	private static readonly string[] MapsExportHeaders =
	{
		"Business",
		"Category",
		"Phone",
		"Website",
		"Emails",
		"Address",
		"Rating",
		"Reviews",
		"Latitude",
		"Longitude",
		"Google Maps link",
		"Place ID"
	};

	/// <summary>The same columns as <see cref="MapsExportHeaders"/>, in Arabic.</summary>
	private static readonly string[] MapsExportHeadersArabic =
	{
		"النشاط", "التصنيف", "الجوال", "الموقع", "البريد", "العنوان", "التقييم", "المراجعات", "خط العرض", "خط الطول", "رابط Google Maps", "معرّف المكان"
	};

	private readonly Dictionary<string, MapsRunControl> mapsRuns = new Dictionary<string, MapsRunControl>();

	private MapsStore mapsStore;

	private bool mapsEngineEventsHooked;

	private string mapsEngineLastEvent = "";

	private MapsStore MapsDb
	{
		get
		{
			if (mapsStore == null)
			{
				mapsStore = new MapsStore();
			}
			return mapsStore;
		}
	}

	private WebCommandResult ExecuteMapsCommand(string type, JObject payload)
	{
		HookMapsEngineEvents();
		switch (type)
		{
		case "maps-engine-prepare":
			return PrepareMapsEngine();
		case "maps-state":
			return new WebCommandResult { Data = new { state = BuildMapsState() } };
		case "maps-save-job":
			return SaveMapsJob(payload);
		case "maps-delete-job":
			return DeleteMapsJob(payload);
		case "maps-start":
			return StartMapsJob(payload);
		case "maps-pause":
			return StopMapsJob(payload, "pause");
		case "maps-cancel":
			return StopMapsJob(payload, "cancel");
		case "maps-results":
			return new WebCommandResult { Data = MapsResultsPage(payload) };
		case "maps-export":
			return ExportMapsResults(payload);
		case "maps-to-contacts":
			return AddMapsLeadsToContacts(payload);
		case "maps-points":
			return new WebCommandResult { Data = MapsPoints(payload) };
		case "maps-chat-send":
			return SendMapsChat(payload);
		case "maps-chat-open":
			return OpenMapsChat(payload);
		case "maps-schedule-set":
			return SetMapsSchedule(payload);
		default:
			// feat/maps (1.1.0): duplicates, enrichment, whole-city grid and filtered export (YajesForm.MapsPlus.cs).
			if (type.StartsWith("maps-plus-", StringComparison.Ordinal))
			{
				return ExecuteMapsPlusCommand(type, payload);
			}
			throw new InvalidOperationException("Unknown command: " + type);
		}
	}

	private object BuildMapsState()
	{
		MapsStore store = MapsDb;
		bool dailyRunning = MapsDailyRunner.IsRunning();
		List<MapsJob> jobs = store.ListJobs();
		foreach (MapsJob job in jobs)
		{
			if (job.Status == "running" && !dailyRunning && !IsMapsJobActive(job.Id))
			{
				job.Status = string.IsNullOrEmpty(job.ResultsFile) || !File.Exists(job.ResultsFile) ? "failed" : "paused";
				job.LastError = MapsJobRules.Text("The run stopped unexpectedly. Resume to continue from the saved progress.", "توقف التشغيل بشكل غير متوقع. استأنف للمتابعة من التقدم المحفوظ.");
				job.ModifiedAt = MapsStore.Timestamp();
				store.SaveJob(job);
			}
		}
		MapsScheduleState schedule = MapsSchedule.Read(store);
		MapsStats stats = store.GetStats();
		return new
		{
			engine = BuildMapsEngineState(),
			schedule = new { enabled = schedule.Enabled, time = schedule.Time },
			stats = new { places = stats.Places, jobs = stats.Jobs, runs = stats.Runs, lastSeen = stats.LastSeen },
			dailyRunning = dailyRunning,
			jobs = jobs.Select(job => MapsJobToWeb(job)).ToList()
		};
	}

	private WebCommandResult SaveMapsJob(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		MapsJob existing = id.Length > 0 ? MapsDb.GetJob(id) : null;
		if (existing != null && IsMapsJobActive(existing.Id))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Pause or cancel this search before changing it.", "أوقف هذا البحث مؤقتًا أو ألغه قبل تعديله."));
		}
		string scopeBefore = existing == null ? "" : MapsScope(existing);
		MapsJob job = MapsJobRules.FromPayload(payload, existing);
		if (existing != null && scopeBefore != MapsScope(job))
		{
			job.ResultsFile = "";
			job.Status = "idle";
		}
		MapsDb.SaveJob(job);
		return new WebCommandResult { Data = new { id = job.Id, state = BuildMapsState() } };
	}

	private WebCommandResult DeleteMapsJob(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		if (IsMapsJobActive(id))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Pause or cancel this search before deleting it.", "أوقف هذا البحث مؤقتًا أو ألغه قبل حذفه."));
		}
		MapsDb.DeleteJob(id);
		MapsPlusForgetJob(id); // feat/maps (1.1.0)
		return new WebCommandResult { Data = new { state = BuildMapsState() } };
	}

	private WebCommandResult StartMapsJob(JObject payload)
	{
		string id = payload.Value<string>("id") ?? "";
		MapsJob job = MapsDb.GetJob(id);
		if (job == null)
		{
			throw new InvalidOperationException(MapsJobRules.Text("This search no longer exists.", "لم يعد هذا البحث موجودًا."));
		}
		if (!MapsEngineSetup.IsAvailable)
		{
			throw new InvalidOperationException(MapsEngineSetup.MissingText());
		}
		bool resume = (job.Status == "paused" || job.Status == "failed" || job.Status == "cancelled")
			&& !string.IsNullOrEmpty(job.ResultsFile)
			&& File.Exists(job.ResultsFile);
		MapsRunControl control = new MapsRunControl();
		lock (mapsRuns)
		{
			if (mapsRuns.ContainsKey(job.Id))
			{
				throw new InvalidOperationException(MapsJobRules.Text("This search is already running.", "هذا البحث قيد التشغيل بالفعل."));
			}
			mapsRuns[job.Id] = control;
		}
		job.Status = "running";
		job.LastError = string.Empty;
		job.ModifiedAt = MapsStore.Timestamp();
		try
		{
			MapsDb.SaveJob(job);
		}
		catch (Exception)
		{
			lock (mapsRuns)
			{
				mapsRuns.Remove(job.Id);
			}
			throw;
		}
		Task.Run(() => RunMapsJobInBackground(job, control, resume));
		return new WebCommandResult { Data = new { ok = true, resumed = resume, state = BuildMapsState() } };
	}

	private WebCommandResult StopMapsJob(JObject payload, string reason)
	{
		string id = payload.Value<string>("id") ?? "";
		MapsRunControl control;
		bool active;
		lock (mapsRuns)
		{
			active = mapsRuns.TryGetValue(id, out control);
		}
		if (!active)
		{
			throw new InvalidOperationException(MapsJobRules.Text("This search is not running.", "هذا البحث لا يعمل حاليًا."));
		}
		control.Stop(reason);
		return new WebCommandResult { Data = new { ok = true } };
	}

	private void RunMapsJobInBackground(MapsJob job, MapsRunControl control, bool resume)
	{
		MapsRunOutcome outcome;
		try
		{
			outcome = MapsJobRunner.Execute(job, "manual", resume, control, PostMapsSnapshot);
		}
		catch (Exception ex)
		{
			Utils.LogError("GoogleMaps", ex);
			outcome = new MapsRunOutcome { Status = "failed", Error = Strings.IsRTL() ? "تعذر إكمال المهمة. يرجى المحاولة مرة أخرى." : "The job could not be completed. Please try again." };
		}
		finally
		{
			lock (mapsRuns)
			{
				mapsRuns.Remove(job.Id);
			}
		}
		PostMapsFinished(job.Id, outcome);
	}

	private object MapsResultsPage(JObject payload)
	{
		string search = payload.Value<string>("q") ?? "";
		int offset = Math.Max(0, payload.Value<int?>("offset") ?? 0);
		int limit = Math.Min(200, Math.Max(1, payload.Value<int?>("limit") ?? 50));
		int total;
		List<MapsPlaceRow> rows = MapsDb.QueryPlaces(search, offset, limit, out total, payload.Value<string>("jobId") ?? "");
		return new
		{
			total = total,
			offset = offset,
			limit = limit,
			rows = rows.Select(row => MapsRowToWeb(row)).ToList()
		};
	}

	private WebCommandResult ExportMapsResults(JObject payload)
	{
		string search = payload.Value<string>("q") ?? "";
		string jobId = payload.Value<string>("jobId") ?? "";
		List<MapsPlaceRow> rows = MapsDb.QueryAllPlaces(search, jobId);
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("There are no leads to export yet.", "لا توجد نتائج للتصدير بعد."));
		}
		using (SaveFileDialog dialog = DialogHelper.Prepare(new SaveFileDialog
		{
			Title = MapsJobRules.Text("Export Google Maps leads", "تصدير عملاء خرائط Google"),
			Filter = MapsJobRules.Text("CSV file (Excel) (*.csv)|*.csv", "ملف CSV (Excel) (*.csv)|*.csv"),
			FileName = MapsExportName(search, jobId) + ".csv",
			OverwritePrompt = true
		}))
		{
			if (dialog.ShowDialog(this) != DialogResult.OK)
			{
				return new WebCommandResult { Data = new { cancelled = true, path = "", count = 0 } };
			}
			// Only the header row and one row per place: no title, branding or footer rows, so the file opens straight
			// into Excel or Google Sheets as a clean table (UTF-8 with BOM so Arabic shows correctly in Excel).
			using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
			{
				writer.WriteLine(string.Join(",", (Strings.IsRTL() ? MapsExportHeadersArabic : MapsExportHeaders).Select(CsvEscape)));
				foreach (MapsPlaceRow row in rows)
				{
					writer.WriteLine(string.Join(",", MapsExportCells(row).Select(MapsCsvCell).Select(CsvEscape)));
				}
			}
			return new WebCommandResult { Data = new { cancelled = false, path = dialog.FileName, count = rows.Count } };
		}
	}

	/// <summary>
	/// The export's file name (without extension): the search it holds and today's date, such as
	/// "coffee in Riyadh 2026-12-19". With no single search, the names of the searches the list holds.
	/// </summary>
	private string MapsExportName(string search, string jobId)
	{
		string subject = "";
		if (!string.IsNullOrWhiteSpace(jobId))
		{
			MapsJob job = MapsDb.GetJob(jobId);
			if (job != null)
			{
				subject = MapsJobSubject(job);
			}
		}
		if (subject.Length == 0 && !string.IsNullOrWhiteSpace(search))
		{
			subject = search.Trim();
		}
		if (subject.Length == 0)
		{
			try
			{
				Dictionary<string, MapsJob> jobs = MapsDb.ListJobs().GroupBy(job => job.Id).ToDictionary(group => group.Key, group => group.First());
				List<string> names = MapsDb.CountPlacesByJob("")
					.Select(pair => jobs.TryGetValue(pair.Key, out MapsJob job) ? MapsJobSubject(job) : "")
					.Where(name => name.Length > 0)
					.Distinct(StringComparer.OrdinalIgnoreCase)
					.ToList();
				subject = names.Count == 0 ? "" : names.Count <= 3 ? string.Join(" + ", names) : string.Join(" + ", names.Take(2)) + MapsJobRules.Text(" + more", " وغيرها");
			}
			catch (Exception ex)
			{
				Utils.LogError("GoogleMaps", ex);
			}
		}
		if (subject.Length == 0)
		{
			subject = MapsJobRules.Text("Google Maps leads", "عملاء خرائط Google");
		}
		return MapsSafeFileName(subject, 80) + " " + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
	}

	private static string MapsJobSubject(MapsJob job)
	{
		string first = job.Queries.Select(query => (query ?? "").Trim()).FirstOrDefault(query => query.Length > 0) ?? "";
		string name = (job.Name ?? "").Trim();
		return name.Length > 0 ? name : first;
	}

	internal static string MapsSafeFileName(string text, int max)
	{
		HashSet<char> invalid = new HashSet<char>(Path.GetInvalidFileNameChars());
		StringBuilder builder = new StringBuilder();
		foreach (char c in text ?? "")
		{
			builder.Append(invalid.Contains(c) || char.IsControl(c) ? ' ' : c);
		}
		string clean = string.Join(" ", builder.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).Trim().Trim('.', ' ');
		if (clean.Length > max)
		{
			clean = clean.Substring(0, max).Trim().Trim('.', ' ');
		}
		return clean.Length == 0 ? "Google Maps" : clean;
	}

	private object MapsPoints(JObject payload)
	{
		int max = Math.Min(3000, Math.Max(1, payload.Value<int?>("max") ?? 1500));
		List<MapsLivePoint> points = MapsDb.QueryPoints(payload.Value<string>("q") ?? "", payload.Value<string>("jobId") ?? "", max);
		return new { points = points.Select(MapsPointToWeb).ToList() };
	}

	private static object MapsPointToWeb(MapsLivePoint point)
	{
		return new { k = point.Key, t = point.Title, c = point.Category, p = point.Phone, la = Math.Round(point.Lat, 6), lo = Math.Round(point.Lng, 6) };
	}

	// ----- WhatsApp from a lead: in the app, never an outside browser ---------------------------------------------

	private static string MapsChatNumber(JObject payload)
	{
		string digits = MapsDigits(payload.Value<string>("number") ?? "");
		if (digits.Length < 8 || digits.Length > 15)
		{
			throw new InvalidOperationException(MapsJobRules.Text("This number cannot have WhatsApp (toll-free, unified or incomplete).", "لا يمكن أن يكون لهذا الرقم واتساب (رقم مجاني أو موحّد أو ناقص)."));
		}
		return digits;
	}

	private WebView2 MapsChatView()
	{
		if (!string.Equals(webConnection, "connected", StringComparison.Ordinal))
		{
			return null;
		}
		YajesBrowser browser = Utils.waSenderBrowser;
		if (browser == null || browser.IsDisposed)
		{
			return null;
		}
		try
		{
			WebView2 view = Utils.GetActiveWebView(browser);
			return view == null || view.IsDisposed || view.CoreWebView2 == null ? null : view;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static Exception MapsNotConnected()
	{
		return new InvalidOperationException(MapsJobRules.Text("Please connect WhatsApp first.", "يرجى ربط واتساب أولًا."));
	}

	/// <summary>Sends one text message to a lead through the WhatsApp account connected in the app.</summary>
	private WebCommandResult SendMapsChat(JObject payload)
	{
		string number = MapsChatNumber(payload);
		string text = (payload.Value<string>("text") ?? "").Trim();
		string name = (payload.Value<string>("name") ?? "").Trim();
		if (text.Length == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("Write a message first.", "اكتب الرسالة أولًا."));
		}
		if (SendGuardIsPaused())
		{
			throw new InvalidOperationException(MapsJobRules.Text("Sending is paused in the Safety Center.", "الإرسال متوقف في مركز الأمان."));
		}
		if (SendGuardIsBlocked(number))
		{
			throw new InvalidOperationException(MapsJobRules.Text("This number is on your block list in the Safety Center.", "هذا الرقم في قائمة الحظر في مركز الأمان."));
		}
		WebView2 view = MapsChatView();
		if (view == null)
		{
			throw MapsNotConnected();
		}
		return new WebCommandResult
		{
			Async = async () =>
			{
				if (!await WPPHelper.isWPPinjected(view))
				{
					await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
					await Task.Delay(800);
				}
				bool sent = await Task.Run(async () => await WPPHelper.SendMessageSync(view, number, EscapeJsTemplate(text), false, false, null));
				if (!sent)
				{
					throw new InvalidOperationException(MapsJobRules.Text("WhatsApp did not confirm the message was sent. Check the number and try again.", "لم يؤكد واتساب إرسال الرسالة. تحقق من الرقم ثم أعد المحاولة."));
				}
				SendGuardRecord(number, name);
				return new { sent = true, number = number };
			}
		};
	}

	/// <summary>Shows the lead's chat in the app's own WhatsApp window (never an outside browser).</summary>
	private WebCommandResult OpenMapsChat(JObject payload)
	{
		string number = MapsChatNumber(payload);
		if (MapsChatView() == null)
		{
			throw MapsNotConnected();
		}
		return new WebCommandResult
		{
			Data = new { ok = true, number = number },
			After = delegate
			{
				OpenWebBrowser();
				_ = MapsShowChatAsync(number);
			}
		};
	}

	private async Task MapsShowChatAsync(string number)
	{
		try
		{
			WebView2 view = MapsChatView();
			if (view == null)
			{
				return;
			}
			if (!await WPPHelper.isWPPinjected(view))
			{
				await ProjectCommon.injectWapi(view, Config.GetSysFolderPath());
				await Task.Delay(800);
			}
			string chat = number + "@c.us";
			string script = "(async function(){try{if(window.WPP&&WPP.chat&&typeof WPP.chat.openChatBottom==='function'){await WPP.chat.openChatBottom('" + chat + "');return 'ok';}}catch(e){}return 'no';})()";
			string result = await view.CoreWebView2.ExecuteScriptAsync(script);
			if (result == null || result.IndexOf("ok", StringComparison.Ordinal) < 0)
			{
				// Older WhatsApp Web builds: open the chat by its link, still inside the app's WhatsApp window.
				view.CoreWebView2.Navigate("https://web.whatsapp.com/send?phone=" + number);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("GoogleMaps chat", ex);
		}
	}

	private WebCommandResult AddMapsLeadsToContacts(JObject payload)
	{
		List<MapsPlaceRow> rows = MapsDb.QueryAllPlaces(payload.Value<string>("q") ?? "")
			.Where(row => !string.IsNullOrWhiteSpace(row.Phone))
			.ToList();
		if (rows.Count == 0)
		{
			throw new InvalidOperationException(MapsJobRules.Text("There are no leads with phone numbers to add.", "لا توجد نتائج تحتوي على أرقام هواتف لإضافتها."));
		}
		HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (DataGridViewRow row in gridTargets.Rows)
		{
			if (!row.IsNewRow)
			{
				existing.Add(MapsDigits(Convert.ToString(row.Cells[0].Value)));
			}
		}
		int added = 0;
		int landlines = 0;
		foreach (MapsPlaceRow lead in rows)
		{
			string digits = MapsDigits(lead.Phone);
			if (digits.Length == 0 || !existing.Add(digits))
			{
				continue;
			}
			gridTargets.Rows.Add(lead.Phone.Replace("+", "").Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", ""), lead.Title);
			added++;
			string kind = MapsPhoneKind(lead.Phone);
			if (kind == "landline" || kind == "service")
			{
				// 1.0.19: added as before; the page says how many are landlines or service numbers (likely no WhatsApp).
				landlines++;
			}
		}
		RefreshMainScreens();
		PushWebState();
		return new WebCommandResult { Data = new { added = added, landlines = landlines, count = ContactRowCount() } };
	}

	private static string MapsPhoneKind(string phone)
	{
		if (string.IsNullOrWhiteSpace(phone))
		{
			return "";
		}
		try
		{
			return Contacts.PhoneNormalizer.KindName(Contacts.PhoneNormalizer.ClassifyWritten(phone, PhoneRules.CountryCode));
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static string MapsDigits(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		return new string(value.Where(char.IsDigit).ToArray());
	}

	private WebCommandResult SetMapsSchedule(JObject payload)
	{
		bool enabled = payload.Value<bool?>("enabled") ?? false;
		string text = payload.Value<string>("time") ?? "09:00";
		TimeSpan time = TimeSpan.Zero;
		if (enabled && !TimeSpan.TryParseExact(text, @"hh\:mm", CultureInfo.InvariantCulture, out time))
		{
			throw new InvalidOperationException(MapsJobRules.Text("Enter the daily time as HH:mm.", "أدخل وقت التشغيل اليومي بصيغة HH:mm."));
		}
		MapsSchedule.Apply(MapsDb, enabled, time);
		return new WebCommandResult { Data = new { state = BuildMapsState() } };
	}

	/// <summary>The engine part of maps-state (names documented for the WebUI in ENGINE-API.md).</summary>
	private static object BuildMapsEngineState()
	{
		bool ready = MapsEngineSetup.IsReady;
		bool preparing = !ready && MapsEngineSetup.IsPreparing;
		MapsEngineProgress step = MapsEngineSetup.LastProgress;
		long total = MapsEngineInfo.DownloadBytes;
		long received = preparing && step.Phase.Length > 0 ? step.Received : MapsEngineSetup.PartialBytes;
		string phase = ready ? "ready" : preparing ? (step.Phase.Length > 0 && step.Phase != "failed" && step.Phase != "stopped" ? step.Phase : "download") : (MapsEngineSetup.LastError.Length > 0 ? "failed" : "");
		int percent = ready ? 100 : preparing && step.Phase.Length > 0 ? step.Percent : (total > 0 ? (int)Math.Min(100, received * 100 / total) : 0);
		return new
		{
			installed = ready,
			ready = ready,
			available = MapsEngineSetup.IsAvailable,
			preparing = preparing,
			phase = phase,
			percent = percent,
			received = ready ? total : received,
			total = total,
			downloadMb = MapsEngineSetup.DownloadMegabytes,
			installMb = MapsEngineSetup.InstalledMegabytes,
			version = MapsEngine.Version,
			error = ready || preparing ? "" : MapsEngineSetup.LastError
		};
	}

	private WebCommandResult PrepareMapsEngine()
	{
		if (!MapsEngineSetup.IsAvailable)
		{
			throw new InvalidOperationException(MapsEngineSetup.MissingText());
		}
		bool start = !MapsEngineSetup.IsReady && !MapsEngineSetup.IsPreparing;
		if (start)
		{
			Task.Run(() =>
			{
				try
				{
					MapsEngineSetup.EnsureReady(null, null);
				}
				catch (Exception ex)
				{
					Utils.LogError("GoogleMaps", ex);
				}
			});
		}
		return new WebCommandResult { Data = new { started = start, state = BuildMapsState() } };
	}

	private void HookMapsEngineEvents()
	{
		if (mapsEngineEventsHooked)
		{
			return;
		}
		mapsEngineEventsHooked = true;
		MapsEngineSetup.Changed += PostMapsEngineProgress;
	}

	private void PostMapsEngineProgress(MapsEngineProgress step)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		bool final = step.Phase == "ready" || step.Phase == "failed" || step.Phase == "stopped";
		string key = step.Phase + "|" + step.Percent.ToString(CultureInfo.InvariantCulture);
		lock (mapsRuns)
		{
			if (!final && step.Message.Length == 0 && key == mapsEngineLastEvent)
			{
				return;
			}
			mapsEngineLastEvent = key;
		}
		try
		{
			BeginInvoke(new Action(() => PostMapsEvent(new
			{
				type = "maps",
				kind = "engine",
				phase = step.Phase,
				percent = step.Percent,
				received = step.Received,
				total = step.Total,
				ready = step.Phase == "ready",
				preparing = !final,
				message = step.Message,
				error = step.Error
			})));
		}
		catch (InvalidOperationException)
		{
		}
	}

	private void PostMapsSnapshot(MapsRunSnapshot snapshot)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		BeginInvoke(new Action(() => PostMapsEvent(new
		{
			type = "maps",
			kind = "progress",
			jobId = snapshot.JobId,
			status = snapshot.Status,
			phase = snapshot.Phase,
			percent = snapshot.Percent,
			message = snapshot.Message,
			found = snapshot.Found,
			inserted = snapshot.Inserted,
			updated = snapshot.Updated,
			unchanged = snapshot.Unchanged,
			tile = snapshot.Tile, // feat/maps (1.1.0)
			tiles = snapshot.TileCount,
			merged = snapshot.Merged,
			points = (snapshot.Points ?? new List<MapsLivePoint>()).Select(MapsPointToWeb).ToList()
		})));
	}

	private void PostMapsFinished(string jobId, MapsRunOutcome outcome)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		BeginInvoke(new Action(() => PostMapsEvent(new
		{
			type = "maps",
			kind = "finished",
			jobId = jobId,
			status = outcome.Status,
			found = outcome.Found,
			inserted = outcome.Inserted,
			updated = outcome.Updated,
			unchanged = outcome.Unchanged,
			merged = outcome.Merged, // feat/maps (1.1.0)
			enriched = outcome.Enriched,
			error = outcome.Error
		})));
	}

	private void PostMapsEvent(object payload)
	{
		if (webShell != null && webShell.IsReady)
		{
			webShell.PostObject(payload);
		}
	}

	private bool IsMapsJobActive(string id)
	{
		lock (mapsRuns)
		{
			return mapsRuns.ContainsKey(id);
		}
	}

	private static string MapsScope(MapsJob job)
	{
		return string.Join("\n", job.Queries) + "|" + job.Depth.ToString(CultureInfo.InvariantCulture) + "|" + job.Lang + "|" + job.Email.ToString();
	}

	private static object MapsJobToWeb(MapsJob job)
	{
		return new
		{
			id = job.Id,
			name = job.Name,
			queries = string.Join("\n", job.Queries),
			depth = job.Depth,
			lang = job.Lang,
			email = job.Email,
			daily = job.Daily,
			status = job.Status,
			createdAt = job.CreatedAt,
			lastRunAt = job.LastRunAt,
			lastError = job.LastError,
			found = job.LastFound,
			inserted = job.LastNew,
			updated = job.LastUpdated,
			unchanged = job.LastUnchanged
		};
	}

	private static object MapsRowToWeb(MapsPlaceRow row)
	{
		return new
		{
			key = row.Key,
			title = row.Title,
			category = row.Category,
			address = row.Address,
			phone = row.Phone,
			// 1.0.19: mobile / landline / service / invalid / "" (unknown): landlines are flagged before a message is sent.
			phoneKind = MapsPhoneKind(row.Phone),
			website = row.Website,
			emails = row.Emails,
			rating = row.Rating,
			reviews = row.ReviewCount,
			latitude = row.Latitude,
			longitude = row.Longitude,
			link = row.Link,
			placeId = row.PlaceId,
			firstSeen = row.FirstSeen,
			lastSeen = row.LastSeen,
			seenRuns = row.SeenRuns
		};
	}

	private static string[] MapsExportCells(MapsPlaceRow row)
	{
		return new[]
		{
			row.Title,
			row.Category,
			row.Phone,
			row.Website,
			row.Emails,
			row.Address,
			row.Rating,
			row.ReviewCount,
			row.Latitude,
			row.Longitude,
			row.Link,
			row.PlaceId
		};
	}

	private static string MapsCsvCell(string value)
	{
		string text = value ?? "";
		return text.Length > 0 && (text[0] == '=' || text[0] == '@') ? "'" + text : text;
	}
}
