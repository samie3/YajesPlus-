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
using YajesPlus.Mac.Sending;
using YajesPlus.Mac.WhatsApp;

namespace YajesPlus.Mac.Bridge;

/// <summary>
/// The Mac side of the web interface's bridge (YajesPlus/WebUI app.js "bridge"; on Windows YajesForm.WebBridge.cs and
/// its partial files). Messages are {id, type, payload, page}; answers are {type: "bridgeResponse", id, ok, data|error},
/// and the same pushes as Windows are sent: "state", "campaign-run", "toast". It covers the bulk send journey of 1.0.20
/// (Send page: numbers box, import, message, review, run in place, send again to the ones not sent), WhatsApp linking
/// and the activation page. Everything else answers "not in the Mac version yet" instead of failing silently.
/// </summary>
public sealed class Router : IDisposable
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

	internal WaSession Session { get; }

	/// <summary>The saved licence's check (started by the app at launch). The main page opens only when it is valid.</summary>
	public Task<bool> LicenseCheck { get; set; } = Task.FromResult(false);

	public string Version { get; set; } = "0.1.0";

	public string WebEngine { get; set; } = "WebKit";

	/// <summary>Pace override for tests.</summary>
	internal SendingPace PaceOverride { get; set; }

	public Router(IAppHost host)
	{
		this.host = host;
		Session = new WaSession();
		Session.Changed += OnSessionChanged;
		Session.AcksReceived += OnAcks;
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
			if (!(ex is InvalidOperationException || ex is ArgumentException))
			{
				MacLog.Error("bridge", ex);
			}
			ReplyError(id, ex is InvalidOperationException || ex is ArgumentException ? ex.Message : T("Something went wrong. Please try again.", "حدث خطأ ما. أعد المحاولة."));
		}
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
			if (MacSettings.Current.WasLinked)
			{
				// 1.0.17 behaviour: connect WhatsApp in the background with the saved session.
				Session.Start();
			}
			_ = Task.Delay(400).ContinueWith(_ => PushWhatsApp(force: true));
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
			return new
			{
				accounts = new[] { new { sessionId = "mac", name = AccountName(), primary = true } },
				multiAccount = false,
				pace = CurrentPace().View(),
				defaultName = (Arabic ? "حملة " : "Campaign ") + DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)
			};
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
			return await TestSend();
		case "open-whatsapp":
		case "campaign-run.connect":
		case "campaign-run.show-whatsapp":
			OpenWhatsApp(type == "campaign-run.show-whatsapp" || payload.Value<bool?>("show") == true);
			return new { ok = true };
		case "whatsapp.disconnect":
			Session.Stop();
			return new { ok = true };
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
		// Read by pages around the Send page; harmless empty answers on the Mac.
		case "google.status":
			return new { connected = false, configured = false };
		case "updates.check":
			return new { available = false, configured = false, current = Version };
		case "getstarted.state":
			return new { };
		case "audience.state":
			return new { lists = new object[0], contacts = new object[0] };
		case "list-accounts":
			return new { accounts = new[] { new { sessionId = "mac", sessionName = AccountName(), name = AccountName(), isDefault = true, connected = Session.IsReady } } };
		case "blocklist.get":
			return new { numbers = new string[0], count = 0 };
		case "campaign-run.ticks":
			return new { ticks = new Dictionary<string, int>() };
		default:
			if (type.StartsWith("campaign-run.", StringComparison.Ordinal) || type.StartsWith("campaign-report.", StringComparison.Ordinal))
			{
				return RunCommand(type, payload);
			}
			throw new InvalidOperationException(NotOnMac);
		}
	}

	private static string AccountName()
	{
		return T("WhatsApp on this Mac", "واتساب على هذا الماك");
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
			counts = new { contacts = 0, groups = 0 },
			contacts = new object[0],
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

	internal sealed class Recipients
	{
		public List<ParsedContact> Contacts = new List<ParsedContact>();

		public int Invalid;

		public int Duplicates;
	}

	/// <summary>The numbers in the Send page's box (recipients.text). The Mac version has no saved contacts yet.</summary>
	internal static Recipients ReadRecipients(JObject payload)
	{
		string text = (payload["recipients"] as JObject)?.Value<string>("text") ?? "";
		if (text.Trim().Length == 0)
		{
			throw new InvalidOperationException(T("Paste or import the numbers first.", "الصق الأرقام أو استوردها أولًا."));
		}
		// WhatsApp ids pasted by mistake are not phone numbers here; they are counted as invalid.
		int ids = WhatsAppIdPattern.Matches(text).Count;
		text = WhatsAppIdPattern.Replace(text, " ");
		ContactParseResult parsed = ContactTextParser.Parse(text, null, MaxNumbers, PhoneRules.CountryCode, PhoneRules.AutoPrefix);
		return new Recipients { Contacts = parsed.Contacts, Invalid = parsed.Invalid + ids + parsed.OverLimit, Duplicates = parsed.Duplicates };
	}

	// ----- Review and start ----------------------------------------------------------------------------

	private object Review(JObject payload)
	{
		Recipients recipients = ReadRecipients(payload);
		MacSettings s = MacSettings.Current;
		SendingPace pace = PaceOverride ?? CurrentPace();
		RunOnce once = new RunOnce();
		int recent = 0;
		int duplicate = recipients.Duplicates;
		int sendable = 0;
		ParsedContact sample = null;
		DateTime now = DateTime.UtcNow;
		foreach (ParsedContact contact in recipients.Contacts)
		{
			if (!once.Add(contact.Number))
			{
				duplicate++;
			}
			else if (s.SkipSent && SentHistory.Shared.SentWithin(contact.Number, s.SkipSentDays, now))
			{
				recent++;
			}
			else
			{
				sendable++;
				sample ??= contact;
			}
		}
		string message = s.Messages[0] ?? "";
		object preview = null;
		if (message.Trim().Length > 0)
		{
			preview = new
			{
				text = sample != null ? MessageVariables.Fill(message, string.IsNullOrWhiteSpace(sample.Name) ? null : sample.Name, sample.Number, null, 1) : MessageVariables.Fill(message, null, "", null, 1),
				to = sample != null ? (string.IsNullOrWhiteSpace(sample.Name) ? sample.Number : sample.Name) : "",
				files = new object[0],
				polls = 0
			};
		}
		return new
		{
			audience = "contacts",
			total = recipients.Contacts.Count + recipients.Duplicates + recipients.Invalid,
			sendable = message.Trim().Length > 0 ? sendable : 0,
			skipped = new { optedOut = 0, duplicate, invalid = recipients.Invalid, recent },
			paused = false,
			messages = 1,
			perRecipient = 1,
			estimateSeconds = pace.EstimateSeconds(sendable),
			pace = pace.View(),
			accounts = new[] { AccountName() },
			preview
		};
	}

	private object StartRun(JObject payload)
	{
		if (string.Equals(payload.Value<string>("when"), "later", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(T("Scheduling is not in the Mac version yet. Choose Send now.", "الجدولة غير متاحة في نسخة الماك بعد. اختر «أرسل الآن»."));
		}
		MacSettings s = MacSettings.Current;
		string message = s.Messages[0] ?? "";
		if (message.Trim().Length == 0)
		{
			throw new InvalidOperationException(T("Write the message first.", "اكتب الرسالة أولًا."));
		}
		Recipients recipients = ReadRecipients(payload);
		lock (runSync)
		{
			if (runner != null && !runner.Run.Finished)
			{
				throw new InvalidOperationException(T("A send is already running. Stop it or wait until it ends.", "هناك إرسال قيد التشغيل. أوقفه أو انتظر حتى ينتهي."));
			}
			DateTime now = DateTime.Now;
			string name = (payload.Value<string>("name") ?? "").Trim();
			CampaignRun run = new CampaignRun
			{
				Id = CampaignRun.NewId(now),
				Name = name.Length > 0 ? name : (Arabic ? "حملة " : "Campaign ") + now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture),
				Message = message,
				Pace = (PaceOverride ?? CurrentPace()).Preset,
				State = "waiting"
			};
			RunOnce once = new RunOnce();
			int sendable = 0;
			foreach (ParsedContact contact in recipients.Contacts)
			{
				if (!once.Add(contact.Number))
				{
					continue;
				}
				RunTarget target = new RunTarget { Index = run.Targets.Count, Target = contact.Number, Name = contact.Name ?? "" };
				if (s.SkipSent && SentHistory.Shared.SentWithin(contact.Number, s.SkipSentDays, DateTime.UtcNow))
				{
					target.State = RunTarget.Done;
					target.Outcome = "skipped";
					target.Reason = "SafeMode_Ignored";
					target.At = DateTime.UtcNow;
				}
				else
				{
					sendable++;
				}
				run.Targets.Add(target);
			}
			if (sendable == 0)
			{
				throw new InvalidOperationException(T("Nobody to send to: every number was skipped.", "لا يوجد من يُرسل إليه: تم تخطي كل الأرقام."));
			}
			rowsLog.Clear();
			rowsPushed = 0;
			foreach (RunTarget skipped in run.Targets.Where(t => t.State == RunTarget.Done))
			{
				rowsLog.Add(skipped);
			}
			finishedRun = null;
			runner = new CampaignRunner(run, Session, PaceOverride ?? CurrentPace(), s.LinkPreview);
			runner.Changed += SchedulePush;
			runner.Start();
		}
		SchedulePush();
		_ = Task.Delay(100).ContinueWith(_ => PushState());
		return new { ok = true, scheduled = false };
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
			scheduled = false,
			connection = Session.RunConnection,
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
			problem = current.Problem ?? ""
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

	// ----- WhatsApp ------------------------------------------------------------------------------------

	private void OpenWhatsApp(bool show)
	{
		Session.Start();
		PushWhatsApp(force: true, open: true);
		if (show)
		{
			Session.Show();
		}
	}

	private void OnSessionChanged()
	{
		if (Session.IsReady && !MacSettings.Current.WasLinked)
		{
			MacSettings.Update(s => s.WasLinked = true);
		}
		PushWhatsApp(force: false);
		if (runner != null)
		{
			SchedulePush();
		}
	}

	/// <summary>Tells the page's WhatsApp panel (mac-shim.js) where WhatsApp is: stage, QR code, error.</summary>
	private void PushWhatsApp(bool force, bool open = false)
	{
		string key = Session.Stage + "|" + (Session.QrImage?.Length ?? 0) + "|" + (Session.QrImage == null ? "" : Session.QrImage.Substring(Math.Max(0, Session.QrImage.Length - 32))) + "|" + Session.ErrorCode;
		bool stateChanged = !lastSessionKey.StartsWith(Session.Stage + "|", StringComparison.Ordinal);
		if (!force && key == lastSessionKey)
		{
			return;
		}
		lastSessionKey = key;
		Post(new
		{
			type = "mac-whatsapp",
			open,
			stage = Session.Stage,
			connection = Session.Connection,
			qr = Session.QrImage,
			error = Session.ErrorCode,
			detail = Session.ErrorDetail,
			running = runner != null && !runner.Run.Finished
		});
		if (stateChanged || force)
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

	private async Task<object> TestSend()
	{
		string message = MacSettings.Current.Messages[0] ?? "";
		if (message.Trim().Length == 0)
		{
			throw new InvalidOperationException(T("Write the message first.", "اكتب الرسالة أولًا."));
		}
		Session.Start();
		if (!Session.IsReady)
		{
			PushWhatsApp(force: true, open: true);
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
			if (!await Session.WaitReadyAsync(cts.Token))
			{
				throw new InvalidOperationException(T("Link WhatsApp first: scan the QR code with your phone.", "اربط واتساب أولًا: امسح رمز QR بهاتفك."));
			}
		}
		string me = await Session.Page.MyNumberAsync();
		if (me.Length == 0)
		{
			throw new InvalidOperationException(T("Your own number could not be read from WhatsApp. Try again in a moment.", "تعذّرت قراءة رقمك من واتساب. أعد المحاولة بعد قليل."));
		}
		string text = MessageVariables.Fill(message, null, me, null, 1);
		WaJsResult.Send result = await Session.Page.SendTextAsync(me, text, MacSettings.Current.LinkPreview);
		if (result.State != WaJsResult.SendState.Sent)
		{
			throw new InvalidOperationException(T("The test message was not sent. Check that WhatsApp is connected and try again.", "لم تُرسل رسالة الاختبار. تأكد من اتصال واتساب ثم أعد المحاولة."));
		}
		return new { ok = true, to = "+" + me };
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
					runner = new CampaignRunner(run, Session, SendingPace.FromPreset(run.Pace), MacSettings.Current.LinkPreview);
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
		Session.Dispose();
	}
}
