using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YajesPlus.Contacts;
using YajesPlus.Mac.Accounts;
using YajesPlus.Mac.Data;
using YajesPlus.Mac.Scheduling;
using YajesPlus.Mac.Sending;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Bridge;

/// <summary>
/// The Mac side of the web interface's bridge (YajesPlus/WebUI app.js "bridge"; on Windows YajesForm.WebBridge.cs and
/// its partial files). Messages are {id, type, payload, page}; answers are {type: "bridgeResponse", id, ok, data|error},
/// and the same pushes as Windows are sent: "state", "campaign-run", "toast". It covers the bulk send journey of 1.0.20
/// (Send page: numbers box, import, message, review, run in place, send again to the ones not sent), WhatsApp linking
/// and the activation page. Everything else answers "not in the Mac version yet" instead of failing silently.
/// 1.0.25 (parity with Windows 1.0.25): several WhatsApp accounts with reroute (Router.Accounts.cs), the central contacts
/// database and saved lists (Router.Contacts.cs), scheduled campaigns that survive a restart (Router.Schedules.cs), the
/// Campaigns and Send pages' audience and message versions (Router.Campaigns.cs), and a plain answer for every Windows-only
/// command (Router.WindowsOnly.cs).
/// </summary>
public sealed partial class Router : IDisposable
{
	public const int MaxNumbers = 100000;

	private static readonly Regex WhatsAppIdPattern = new Regex(@"(?<![\w@])[0-9\u0660-\u0669\u06F0-\u06F9]{5,25}@(lid|uid|c\.us|s\.whatsapp\.net)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private readonly IAppHost host;

	private readonly object runSync = new object();

	private readonly List<RunTarget> rowsLog = new List<RunTarget>();

	private int rowsPushed;

	private CampaignRunner runner;

	private CampaignRun finishedRun;

	private int pushScheduled;

	private string lastSessionKey = "";

	private bool activationBusy;

	internal MacAccounts Accounts { get; }

	internal MacContacts ContactBook { get; }

	internal MacSchedules Schedules { get; }

	/// <summary>The default account's WhatsApp page (the single connection dot, the test send).</summary>
	internal WaSession Session => Accounts.Session(Accounts.Default);

	/// <summary>When this app started (UTC): schedules due before it belong to the catch-up prompt.</summary>
	internal DateTime StartedUtc { get; set; } = DateTime.UtcNow;

	/// <summary>The saved licence's check (started by the app at launch). The main page opens only when it is valid.</summary>
	public Task<bool> LicenseCheck { get; set; } = Task.FromResult(false);

	public string Version { get; set; } = "1.0.25";

	public string WebEngine { get; set; } = "WebKit";

	/// <summary>Pace override for tests.</summary>
	internal SendingPace PaceOverride { get; set; }

	public Router(IAppHost host)
	{
		this.host = host;
		Accounts = new MacAccounts();
		Accounts.Changed += OnAccountsChanged;
		Accounts.AcksReceived += (accountId, acks) => OnAcks(acks);
		ContactBook = new MacContacts();
		Schedules = new MacSchedules();
		RecoverInterruptedRun();
	}

	private static bool Arabic => MacSettings.Current.Arabic;

	private static string T(string en, string ar)
	{
		return Arabic ? ar : en;
	}

	private static string NotOnMac => T("This part of Yajes Plus is not in the Mac version yet. It is coming in a later update.", "هذا الجزء من ياجس بلس غير متاح في نسخة الماك بعد، وسيأتي في تحديث قادم.");

	// ----- Transport -----------------------------------------------------------------------------------

	/// <summary>One message from the page. Never throws; work runs off the calling (UI) thread.</summary>
	public void Handle(string json)
	{
		_ = Task.Run(() => HandleAsync(json));
	}

	internal async Task HandleAsync(string json)
	{
		string id = null;
		try
		{
			JObject message = JObject.Parse(json);
			id = message.Value<string>("id");
			string type = message.Value<string>("type") ?? "";
			string page = message.Value<string>("page") ?? "";
			JObject payload = message["payload"] as JObject ?? new JObject();
			if (type.Length == 0)
			{
				return;
			}
			object data = page.EndsWith("activate.html", StringComparison.OrdinalIgnoreCase)
				? await ActivationCommand(type, payload)
				: await Command(type, payload);
			if (data is NoReply)
			{
				return;
			}
			Reply(id, data ?? new { ok = true });
		}
		catch (Exception ex)
		{
			if (!(ex is InvalidOperationException || ex is ArgumentException) || PlainError(ex) != ex.Message)
			{
				MacLog.Error("bridge", ex);
			}
			ReplyError(id, PlainError(ex));
		}
	}

	// ----- Plain error messages (Windows 1.0.26 plainError / errorToast in WebUI/app.js) ------------------------------

	/// <summary>The same test as app.js TECHNICAL_ERROR: text a non-technical user should never see.</summary>
	private static readonly Regex TechnicalError = new Regex(@"exception|stack ?trace|object reference|null ?reference|nullreference|sqlite|hresult|system\.[a-z]|\bat [A-Z][\w.]+\(|0x[0-9a-f]{6,}|is not a function|cannot read propert|undefined|unexpected token|json|timed? ?out|socket|webview2?|\bnan\b|\(parameter '|sequence contains|collection was modified|index was outside", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	/// <summary>err.generic of i18n-ux26.js.</summary>
	internal static string GenericError => T("That didn't work. Try again; if it keeps happening, restart Yajes Plus.", "لم تنجح العملية. حاول مرة أخرى، وإذا تكرر ذلك أعد تشغيل يجيس بلس.");

	/// <summary>
	/// What the page shows when a command fails, in plain Arabic or English: the app's own message (an
	/// InvalidOperationException / ArgumentException written for the user) when it reads as plain words; otherwise a short
	/// message that says what to do (no internet, busy, could not save, try again / restart), never technical text.
	/// </summary>
	internal static string PlainError(Exception ex)
	{
		Exception inner = ex is AggregateException aggregate && aggregate.InnerExceptions.Count == 1 ? aggregate.InnerExceptions[0] : ex;
		if (inner is System.Net.Http.HttpRequestException || inner is System.Net.Sockets.SocketException || inner is System.Net.WebException)
		{
			return T("No internet connection. Check your connection, then try again.", "لا يوجد اتصال بالإنترنت. تحقّق من الاتصال ثم حاول مرة أخرى.");
		}
		if (inner is TimeoutException || inner is TaskCanceledException)
		{
			return T("Yajes Plus isn't answering. Wait a moment; if it stays like this, restart the app.", "يجيس بلس لا يستجيب. انتظر قليلًا، وإذا استمر ذلك أعد تشغيل التطبيق.");
		}
		if (inner is Microsoft.Data.Sqlite.SqliteException sqlite && (sqlite.SqliteErrorCode == 5 || sqlite.SqliteErrorCode == 6))
		{
			// SQLITE_BUSY / SQLITE_LOCKED: another part of the app is writing the contacts right now.
			return T("Your contacts are busy for a moment. Try again in a few seconds.", "جهات الاتصال مشغولة للحظة. حاول مرة أخرى بعد ثوانٍ.");
		}
		if (inner is UnauthorizedAccessException)
		{
			return T("Yajes Plus is not allowed to write to its data folder. Check the folder's permissions, then try again.", "لا يُسمح لـ Yajes Plus بالكتابة في مجلد بياناته. تحقّق من صلاحيات المجلد ثم حاول مرة أخرى.");
		}
		if (inner is IOException && !(inner is FileNotFoundException) && !(inner is DirectoryNotFoundException))
		{
			return T("Yajes Plus could not save or read a file. Check that the Mac has free space, then try again.", "تعذّر على Yajes Plus حفظ ملف أو قراءته. تأكّد من وجود مساحة فارغة على الماك ثم حاول مرة أخرى.");
		}
		if (inner is InvalidOperationException || inner is ArgumentException)
		{
			string text = (inner.Message ?? "").Trim();
			if (text.Length > 0 && text.Length <= 280 && !TechnicalError.IsMatch(text))
			{
				return text;
			}
		}
		return GenericError;
	}

	private sealed class NoReply
	{
	}

	private void Reply(string id, object data)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}
		Post(new { type = "bridgeResponse", id, ok = true, data });
	}

	private void ReplyError(string id, string error)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}
		Post(new { type = "bridgeResponse", id, ok = false, error });
	}

	public void Post(object message)
	{
		try
		{
			host.Post(JsonConvert.SerializeObject(message));
		}
		catch (Exception ex)
		{
			MacLog.Error("bridge.post", ex);
		}
	}

	public void PushState()
	{
		Post(new { type = "state", state = BuildState() });
	}

	// ----- Activation page (activate.html) -------------------------------------------------------------

	private async Task<object> ActivationCommand(string type, JObject payload)
	{
		switch (type)
		{
		case "ready":
			return new { language = UiLanguage(), version = Version, links = AppLinks.ForWeb() };
		case "set-language":
			SetLanguage(payload.Value<string>("language"));
			return new { language = UiLanguage() };
		case "activate":
		{
			string key = (payload.Value<string>("key") ?? "").Trim();
			if (key.Length == 0)
			{
				return new { ok = false, code = "invalid" };
			}
			if (activationBusy)
			{
				return new { ok = false, code = "busy" };
			}
			activationBusy = true;
			try
			{
				MacLicense.Result result = await Task.Run(() => MacLicense.Activate(key));
				if (result.Valid)
				{
					LicenseCheck = Task.FromResult(true);
					_ = Task.Delay(700).ContinueWith(_ => Post(new { type = "mac-navigate", url = "index.html" }));
					return new { ok = true };
				}
				return new { ok = false, code = result.Code };
			}
			finally
			{
				activationBusy = false;
			}
		}
		case "window-minimize":
			host.Minimize();
			return new { ok = true };
		case "window-close":
			host.Close();
			return new { ok = true };
		case "window-drag":
			return new { ok = true };
		case "open-external":
			host.OpenExternal(payload.Value<string>("url"));
			return new { ok = true };
		default:
			return new { ok = false, code = "unknown" };
		}
	}

	// ----- Main page -----------------------------------------------------------------------------------

	private async Task<object> Command(string type, JObject payload)
	{
		switch (type)
		{
		case "ready":
			if (!await LicenseCheck)
			{
				// Same gate as Windows: no valid activation, no workspace. The activation page takes over.
				Post(new { type = "mac-navigate", url = "activate.html" });
				return new NoReply();
			}
			// 1.0.17 behaviour: connect WhatsApp in the background with the saved session (now every linked account).
			Accounts.ConnectLinked();
			StartScheduler();
			_ = Task.Delay(400).ContinueWith(_ => { PushWhatsApp(force: true); PushAccounts(); });
			return new { state = BuildState() };
		case "get-state":
			return new { state = BuildState() };
		case "set-language":
			SetLanguage(payload.Value<string>("language"));
			_ = Task.Delay(50).ContinueWith(_ => { PushState(); PushWhatsApp(force: true); });
			return new { language = UiLanguage() };
		case "save-message":
		{
			if (payload.Value<string>("audience") == "groups")
			{
				return new { ok = true };
			}
			int variant = Math.Max(0, Math.Min(4, payload.Value<int?>("variant") ?? 0));
			string text = payload.Value<string>("text") ?? "";
			MacSettings.Update(s => s.Messages[variant] = text);
			return new { ok = true };
		}
		case "save-skip-sent":
			MacSettings.Update(s => s.SkipSent = payload.Value<bool?>("enabled") ?? true);
			_ = Task.Delay(50).ContinueWith(_ => PushState());
			return new { ok = true, skipSent = MacSettings.Current.SkipSent, skipSentDays = MacSettings.Current.SkipSentDays };
		case "save-advanced":
			SaveAdvanced(payload);
			_ = Task.Delay(50).ContinueWith(_ => PushState());
			return new { ok = true, advanced = AdvancedView() };
		case "campaign.pace-save":
		{
			string preset = (payload.Value<string>("preset") ?? "").Trim().ToLowerInvariant();
			if (preset != SendingPace.Safe && preset != SendingPace.Normal && preset != SendingPace.Fast)
			{
				throw new InvalidOperationException(T("Choose Careful, Normal or Fast.", "اختر «حذر» أو «عادي» أو «سريع»."));
			}
			MacSettings.Update(s => s.PacePreset = preset);
			return new { pace = CurrentPace().View() };
		}
		case "campaign.launch-info":
			return LaunchInfo(payload);
		case "templates.state":
			return new { customs = new object[0], builtins = new object[0] };
		case "numbers.parse":
			return await Task.Run(() => NumbersParse(payload));
		case "numbers.clipboard":
		{
			string text = host.ReadClipboard() ?? "";
			return new { text = text.Length > 2000000 ? "" : text };
		}
		case "numbers.file":
			return await NumbersFile();
		case "review.campaign":
			return Review(payload);
		case "campaign.start":
			return StartRun(payload);
		case "testsend.send":
			return await TestSend(payload);
		case "open-whatsapp":
		case "campaign-run.connect":
		case "campaign-run.show-whatsapp":
			OpenWhatsApp(payload.Value<string>("id") ?? payload.Value<string>("sessionId"), type == "campaign-run.show-whatsapp" || payload.Value<bool?>("show") == true);
			return new { ok = true };
		case "whatsapp.disconnect":
			(Accounts.Session(payload.Value<string>("id") ?? panelAccount) ?? Session).Stop();
			return new { ok = true };
		case "pause-campaign":
			return RunCommand(runner != null && runner.Run.State == "paused" ? "campaign-run.resume" : "campaign-run.pause", payload);
		case "stop-campaign":
			return RunCommand("campaign-run.stop", payload);
		case "open-folder":
			host.OpenFolder(MacPaths.DataFolder);
			return new { ok = true };
		case "open-external":
			host.OpenExternal(payload.Value<string>("url"));
			return new { ok = true };
		case "window-minimize":
			host.Minimize();
			return new { ok = true };
		case "window-toggle-maximize":
			host.ToggleMaximize();
			return new { ok = true };
		case "window-close":
			host.Close();
			return new { ok = true };
		case "campaign.attach":
		case "campaign.attachment-remove":
		case "campaign.attachment-caption":
			throw new InvalidOperationException(T("Attachments are not in the Mac version yet. Send text for now.", "المرفقات غير متاحة في نسخة الماك بعد. أرسل نصًا حاليًا."));
		case "campaign-run.ticks":
			return new { ticks = new Dictionary<string, int>() };
		default:
			if (type.StartsWith("campaign-run.", StringComparison.Ordinal) || type.StartsWith("campaign-report.", StringComparison.Ordinal))
			{
				return RunCommand(type, payload);
			}
			object handled = AccountCommand(type, payload)
				?? await ContactCommand(type, payload)
				?? ScheduleCommand(type, payload)
				?? WindowsOnlyCommand(type, payload);
			if (handled != null)
			{
				return handled;
			}
			throw new InvalidOperationException(NotOnMac);
		}
	}


	// ----- Settings and state --------------------------------------------------------------------------

	internal static string UiLanguage()
	{
		string language = MacSettings.Current.Language;
		if (language == "ar" || language == "en")
		{
			return language;
		}
		return MacPlatform.SystemPrefersArabic() ? "ar" : "en";
	}

	private static void SetLanguage(string language)
	{
		MacSettings.Update(s => s.Language = language == "ar" ? "ar" : "en");
	}

	private static SendingPace CurrentPace()
	{
		return SendingPace.FromPreset(MacSettings.Current.PacePreset);
	}

	private static object AdvancedView()
	{
		MacSettings s = MacSettings.Current;
		return new
		{
			countryCode = s.CountryCodeDigits,
			autoPrefixLocalNumbers = s.AutoPrefixLocalNumbers,
			skipSent = s.SkipSent,
			skipSentDays = s.SkipSentDays,
			disableLinkPreview = !s.LinkPreview
		};
	}

	private static void SaveAdvanced(JObject payload)
	{
		MacSettings.Update(s =>
		{
			if (payload["countryCode"] != null)
			{
				string digits = new string((payload.Value<string>("countryCode") ?? "").Where(char.IsDigit).ToArray());
				if (digits.Length < 1 || digits.Length > 4)
				{
					throw new InvalidOperationException(T("Write the country code as 1 to 4 digits, for example 966.", "اكتب رمز الدولة من 1 إلى 4 أرقام، مثل 966."));
				}
				s.CountryCode = digits;
			}
			if (payload["autoPrefixLocalNumbers"] != null)
			{
				s.AutoPrefixLocalNumbers = payload.Value<bool>("autoPrefixLocalNumbers");
			}
			if (payload["disableLinkPreview"] != null)
			{
				s.LinkPreview = !payload.Value<bool>("disableLinkPreview");
			}
		});
	}

	private object BuildState()
	{
		MacSettings s = MacSettings.Current;
		return new
		{
			language = UiLanguage(),
			version = Version,
			platform = "mac",
			webview = WebEngine,
			dataFolder = MacPaths.DataFolder,
			license = "",
			connection = Session.Connection,
			connected = Session.IsReady,
			counts = new { contacts = SafeCount(), groups = 0 },
			contacts = StateContacts(),
			groups = new object[0],
			recentChats = new object[0],
			messages = new { contacts = s.Messages, groups = new[] { "", "", "", "", "" } },
			savedButtons = new { },
			savedButtonMeta = new { },
			campaign = new { attachments = new { }, pace = CurrentPace().View() },
			running = runner != null && !runner.Run.Finished,
			interrupted = new object[0],
			advanced = AdvancedView(),
			tools = new object[0],
			links = AppLinks.ForWeb()
		};
	}

	// ----- Numbers -------------------------------------------------------------------------------------

	/// <summary>numbers.parse: the same parser and answer as Windows (YajesForm.Numbers.cs NumbersParse).</summary>
	private static object NumbersParse(JObject payload)
	{
		string text = payload.Value<string>("text") ?? "";
		ContactParseResult parsed = ContactTextParser.Parse(text, null, int.MaxValue, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		return new
		{
			count = parsed.Contacts.Count,
			duplicates = parsed.Duplicates,
			existing = parsed.Existing,
			invalid = parsed.Invalid,
			named = parsed.Contacts.Count(contact => contact.Name.Length > 0),
			numbers = parsed.Contacts.Take(60).Select(contact => new { number = contact.Number, name = contact.Name, kind = PhoneNormalizer.KindName(PhoneNormalizer.Classify(contact.Number)) }).ToList()
		};
	}

	/// <summary>numbers.file: Import file on the Send page. Any file the Windows import reads (Excel, CSV, text, vCard,
	/// JSON) becomes "+number name" lines for the numbers box (YajesForm.Numbers.cs NumbersFromFile).</summary>
	private async Task<object> NumbersFile()
	{
		string path = await host.PickFileAsync(T("Choose a file with phone numbers", "اختر ملفًا فيه أرقام الهواتف"), new[] { "xlsx", "xls", "csv", "txt", "vcf", "json", "tsv" });
		if (string.IsNullOrEmpty(path))
		{
			return new { cancelled = true };
		}
		return await Task.Run(() => ReadNumbersFile(path));
	}

	internal static object ReadNumbersFile(string path)
	{
		ContactFileImportResult result = ContactFileImporter.Import(path, null, MaxNumbers);
		StringBuilder text = new StringBuilder();
		foreach (ImportedContact contact in result.Contacts)
		{
			string number = (contact.Number ?? "").Trim();
			if (number.Length == 0)
			{
				continue;
			}
			string name = string.Join(" ", (contact.Name ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
			if (name.Length > 0 && Regex.IsMatch(name, @"^[\d\s+\-().\u0660-\u0669\u06F0-\u06F9]+$"))
			{
				name = "";
			}
			text.Append(number.IndexOf('@') >= 0 || number.StartsWith("+", StringComparison.Ordinal) ? number : "+" + number);
			if (name.Length > 0)
			{
				text.Append(' ').Append(name);
			}
			text.Append('\n');
		}
		return new
		{
			cancelled = false,
			fileName = Path.GetFileName(path),
			count = result.Contacts.Count,
			invalid = result.Invalid,
			duplicates = result.Duplicates,
			text = text.ToString()
		};
	}

	// ----- The run on the Send page --------------------------------------------------------------------

	private object RunCommand(string type, JObject payload)
	{
		CampaignRunner current = runner;
		switch (type)
		{
		case "campaign-run.state":
			lock (runSync)
			{
				// The page starts its row list over from here, so later pushes continue after these rows.
				SyncRows();
				rowsPushed = rowsLog.Count;
				return new { run = RunSummary(), rows = rowsLog.Select(CampaignRun.Row).ToList() };
			}
		case "campaign-run.not-sent":
		{
			CampaignRun run = current?.Run ?? finishedRun;
			if (run == null)
			{
				return new { targets = new object[0] };
			}
			return new { targets = run.Targets.Where(t => t.CanSendAgain || (t.State == RunTarget.Pending && run.Finished)).Select(t => new { target = t.Target, name = t.Name ?? "" }).ToList() };
		}
		case "campaign-run.pause":
			Require(current).Pause();
			return new { ok = true };
		case "campaign-run.resume":
			Require(current).Resume();
			return new { ok = true };
		case "campaign-run.skip-check":
		case "campaign-run.start":
			return new { ok = true };
		case "campaign-run.stop":
		{
			CampaignRunner run = Require(current);
			bool nothingYet = run.Run.State == "waiting" && run.Run.Targets.All(t => t.State != RunTarget.Done || t.Reason == "SafeMode_Ignored");
			run.Stop();
			if (nothingYet)
			{
				run.Completion.Wait(3000);
				lock (runSync)
				{
					runner = null;
					rowsLog.Clear();
					rowsPushed = 0;
				}
				Post(new { type = "campaign-run", run = new { active = false }, rowBase = 0, rows = new object[0] });
				_ = Task.Delay(50).ContinueWith(_ => PushState());
				return new { cancelled = true };
			}
			return new { ok = true };
		}
		case "campaign-run.close":
			lock (runSync)
			{
				if (current != null && !current.Run.Finished)
				{
					throw new InvalidOperationException(T("Stop the campaign before closing it.", "أوقف الحملة قبل إغلاقها."));
				}
				finishedRun = current?.Run ?? finishedRun;
				runner = null;
				rowsLog.Clear();
				rowsPushed = 0;
			}
			_ = Task.Delay(50).ContinueWith(_ => PushState());
			return new { ok = true };
		case "campaign-report.list":
			return new { reports = CampaignRun.List(300).Where(r => r.Finished).Select(r => r.Report(false)).ToList() };
		case "campaign-report.get":
		{
			string id = payload.Value<string>("id") ?? "";
			CampaignRun run = current != null && current.Run.Id == id ? current.Run : CampaignRun.List(300).FirstOrDefault(r => r.Id == id);
			if (run == null)
			{
				throw new InvalidOperationException(T("This report is no longer available.", "هذا التقرير لم يعد متاحًا."));
			}
			return new { report = run.Report(true) };
		}
		case "campaign-report.export":
			return ExportReport(current, payload);
		case "campaign-report.delete":
		{
			string id = payload.Value<string>("id") ?? "";
			if (Regex.IsMatch(id, @"^mac-[0-9A-Za-z-]+$"))
			{
				File.Delete(Path.Combine(MacPaths.RunsFolder, id + ".json"));
			}
			return new { ok = true };
		}
		default:
			throw new InvalidOperationException(NotOnMac);
		}
	}

	/// <summary>campaign-report.export (Windows YajesForm.CampaignRun.cs ExportCampaignRunReport): every recipient with what
	/// happened, as a CSV file in Downloads (opens in Numbers and Excel). Excel (.xlsx) files are made by the Windows app.</summary>
	private object ExportReport(CampaignRunner current, JObject payload)
	{
		if (!string.Equals(payload.Value<string>("format"), "csv", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(T("The Mac version saves reports as CSV. Choose CSV: it opens in Numbers and Excel.", "نسخة الماك تحفظ التقارير بصيغة CSV. اختر CSV، فهو يفتح في Numbers وExcel."));
		}
		string id = payload.Value<string>("id") ?? "";
		CampaignRun run = current != null && current.Run.Id == id ? current.Run : CampaignRun.List(300).FirstOrDefault(r => r.Id == id);
		if (run == null)
		{
			throw new InvalidOperationException(T("This report is no longer available.", "هذا التقرير لم يعد متاحًا."));
		}
		string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
		string folder = Directory.Exists(downloads) ? downloads : MacPaths.Sub("exports");
		string path = WriteReportCsv(run, folder);
		try
		{
			host.OpenFolder(folder);
		}
		catch (Exception ex)
		{
			MacLog.Error("report.export.open", ex);
		}
		return new { cancelled = false, path };
	}

	internal static string WriteReportCsv(CampaignRun run, string folder)
	{
		Directory.CreateDirectory(folder);
		string safe = new string((run.Name ?? "").Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == '/' || c == ':' ? '-' : c).ToArray()).Trim();
		if (safe.Length == 0)
		{
			safe = "campaign";
		}
		if (safe.Length > 60)
		{
			safe = safe.Substring(0, 60);
		}
		string path = Path.Combine(folder, "yajes-report-" + safe + "-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".csv");
		StringBuilder csv = new StringBuilder(T("number,name,result,reason,time,account,delivered,read", "الرقم,الاسم,النتيجة,السبب,الوقت,الحساب,وصلت,قُرئت") + "\r\n");
		foreach (RunTarget target in run.Targets)
		{
			bool done = target.State == RunTarget.Done;
			string outcome = done ? target.Outcome : (target.State == RunTarget.Sending ? "skipped" : "notSent");
			string reason = done ? target.Reason : (target.State == RunTarget.Sending ? "Interrupted" : "NotReached");
			string at = target.At.HasValue ? target.At.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) : "";
			string delivered = target.Ack.HasValue ? (target.Ack >= 2 ? "1" : "0") : "";
			string read = target.Ack.HasValue ? (target.Ack >= 3 ? "1" : "0") : "";
			csv.Append(CsvCell("+" + (target.Target ?? "").TrimStart('+'))).Append(',').Append(CsvCell(target.Name)).Append(',').Append(CsvCell(OutcomeText(outcome))).Append(',')
				.Append(CsvCell(ReasonText(reason))).Append(',').Append(CsvCell(at)).Append(',').Append(CsvCell(target.SenderName)).Append(',').Append(delivered).Append(',').Append(read).Append("\r\n");
		}
		File.WriteAllText(path, csv.ToString(), new UTF8Encoding(true));
		return path;
	}

	private static string OutcomeText(string outcome)
	{
		switch (outcome)
		{
		case "sent":
			return T("Sent", "أُرسلت");
		case "failed":
			return T("Failed", "فشلت");
		case "skipped":
			return T("Skipped", "تم التخطي");
		default:
			return T("Not sent", "لم تُرسل");
		}
	}

	/// <summary>Why, in plain words (the report page's own texts say the same).</summary>
	private static string ReasonText(string reason)
	{
		switch (reason ?? "")
		{
		case "":
		case "Success":
			return "";
		case "ContactNotFound":
			return T("Not on WhatsApp", "ليس على واتساب");
		case "BlockListed_Ignored":
			return T("Blocked or opted out", "محظور أو ألغى الاشتراك");
		case "SafeMode_Ignored":
			return T("Already sent recently", "أُرسلت له مؤخرًا");
		case "Interrupted":
			return T("The app closed while sending; not sent again", "أُغلق التطبيق أثناء الإرسال؛ لم تُرسل مرة أخرى");
		case "Stopped":
		case "NotReached":
		case "NotSent":
			return T("Not reached (stopped)", "لم يُوصل إليه (تم الإيقاف)");
		case "Failed":
			return T("WhatsApp did not confirm the send", "لم يؤكد واتساب الإرسال");
		default:
			return reason;
		}
	}

	/// <summary>One CSV cell; a cell that starts like a formula is written as text (CSV injection), a phone number keeps its +.</summary>
	internal static string CsvCell(string value)
	{
		string text = value ?? "";
		if (text.Length > 0 && "=+-@".IndexOf(text[0]) >= 0 && !Regex.IsMatch(text, @"^\+[0-9]+$"))
		{
			text = "'" + text;
		}
		return text.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
	}

	private CampaignRunner Require(CampaignRunner current)
	{
		if (current == null)
		{
			throw new InvalidOperationException(T("No campaign is running.", "لا توجد حملة قيد التشغيل."));
		}
		return current;
	}

	private object RunSummary()
	{
		CampaignRunner current = runner;
		if (current == null)
		{
			return new { active = false, lastReportId = finishedRun?.Id ?? "" };
		}
		CampaignRun run = current.Run;
		string state = run.State;
		if (current.StopRequested && !run.Finished && state != "waiting")
		{
			state = "stopping";
		}
		List<RunTarget> done = run.Targets.Where(t => t.State == RunTarget.Done).ToList();
		int total = run.Targets.Count;
		int tracked = run.Targets.Count(t => t.Ack.HasValue);
		bool showCurrent = state == "running" || state == "paused" || state == "stopping";
		RunTarget now = current.Current;
		SendingPace pace = SendingPace.FromPreset(run.Pace);
		return new
		{
			active = true,
			id = run.Id,
			name = run.Name,
			kind = "contacts",
			scheduled = run.ScheduleId.Length > 0,
			connection = current.ShownSession.RunConnection,
			state,
			total,
			done = done.Count,
			sent = done.Count(t => t.Outcome == "sent"),
			failed = done.Count(t => t.Outcome == "failed"),
			skipped = done.Count(t => t.Outcome == "skipped"),
			remaining = total - done.Count,
			tracked = tracked > 0 ? tracked : (int?)null,
			delivered = tracked > 0 ? run.Targets.Count(t => t.Ack >= 2) : (int?)null,
			read = tracked > 0 ? run.Targets.Count(t => t.Ack >= 3) : (int?)null,
			percent = total > 0 ? (int)Math.Floor(done.Count * 100.0 / total) : 0,
			current = showCurrent && now != null ? new { target = now.Target, name = now.Name } : null,
			startedAt = run.StartedAt.HasValue ? run.StartedAt.Value.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) : "",
			elapsed = (int)current.ActiveSeconds,
			eta = run.Finished ? -1 : current.Eta(),
			pace = new { waitFrom = pace.WaitFrom, waitTo = pace.WaitTo, pauseEvery = pace.PauseEvery, pauseFrom = pace.PauseFrom, pauseTo = pace.PauseTo },
			reportId = run.Finished ? run.Id : "",
			check = (object)null,
			problem = current.Problem ?? "",
			accounts = RunAccounts(run)
		};
	}

	/// <summary>Sends the run's progress to the page at most about 5 times a second.</summary>
	private void SchedulePush()
	{
		if (Interlocked.Exchange(ref pushScheduled, 1) == 1)
		{
			return;
		}
		_ = Task.Delay(200).ContinueWith(_ =>
		{
			Interlocked.Exchange(ref pushScheduled, 0);
			PushRun();
		});
	}

	/// <summary>Adds the recipients finished since the last look to the results, in the order they finished (lock runSync).</summary>
	private void SyncRows()
	{
		CampaignRunner current = runner;
		if (current == null)
		{
			return;
		}
		foreach (RunTarget target in current.Run.Targets)
		{
			if (target.State == RunTarget.Done && !rowsLog.Contains(target))
			{
				rowsLog.Add(target);
			}
		}
	}

	internal void PushRun()
	{
		object summary;
		List<object> fresh;
		int rowBase;
		bool finished;
		lock (runSync)
		{
			CampaignRunner current = runner;
			SyncRows();
			rowBase = rowsPushed;
			fresh = rowsLog.Skip(rowsPushed).Select(CampaignRun.Row).ToList();
			rowsPushed = rowsLog.Count;
			summary = RunSummary();
			finished = current != null && current.Run.Finished;
		}
		Post(new { type = "campaign-run", run = summary, rowBase, rows = fresh });
		if (finished)
		{
			PushState();
		}
	}

	private void OnAcks(List<KeyValuePair<string, int>> acks)
	{
		CampaignRunner current = runner;
		if (current != null && current.ApplyAcks(acks))
		{
			SchedulePush();
			return;
		}
		// Ticks for a run that already ended: update its saved file.
		foreach (CampaignRun run in CampaignRun.List(5))
		{
			bool changed = false;
			foreach (KeyValuePair<string, int> ack in acks)
			{
				RunTarget target = run.Targets.FirstOrDefault(t => t.MessageKey == ack.Key);
				if (target != null && (target.Ack ?? 0) < ack.Value)
				{
					target.Ack = ack.Value;
					changed = true;
				}
			}
			if (changed)
			{
				run.Save();
			}
		}
	}

	// ----- After a crash -------------------------------------------------------------------------------

	/// <summary>A run the app was in the middle of when it closed: the recipient being sent to is marked Interrupted (never
	/// sent again), the rest stay not sent, and the run shows as stopped so "Send again to the ones not sent" works.</summary>
	private void RecoverInterruptedRun()
	{
		try
		{
			foreach (CampaignRun run in CampaignRun.List(20).Where(r => !r.Finished))
			{
				foreach (RunTarget target in run.Targets.Where(t => t.State != RunTarget.Done))
				{
					if (target.State == RunTarget.Sending)
					{
						target.Outcome = "skipped";
						target.Reason = "Interrupted";
					}
					else
					{
						target.Outcome = "failed";
						target.Reason = "Stopped";
					}
					target.State = RunTarget.Done;
				}
				run.State = "stopped";
				run.Interrupted = true;
				run.FinishedAt ??= DateTime.UtcNow;
				run.Save();
				MacLog.Write("run", "run " + run.Id + " was interrupted; marked stopped");
				if (runner == null)
				{
					// The newest one shows on the Send page as a stopped run, with "Send again to the ones not sent".
					runner = new CampaignRunner(run, SendersFor(run.Accounts, required: false), SendingPace.FromPreset(run.Pace), MacSettings.Current.LinkPreview);
					rowsLog.AddRange(run.Targets);
				}
			}
		}
		catch (Exception ex)
		{
			MacLog.Error("run.recover", ex);
		}
	}

	public void Dispose()
	{
		try
		{
			runner?.Stop();
			runner?.Completion.Wait(2000);
		}
		catch (Exception)
		{
		}
		StopScheduler();
		Accounts.Dispose();
	}
}
